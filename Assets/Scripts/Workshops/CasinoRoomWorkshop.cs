using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class CasinoRoomWorkshop : MonoBehaviour
{
    public CasinoRoomLayout room;
    public Transform content;
    public string roomId = "Room_001";
    public CasinoRoomLayout publishedRoom;
    public Camera previewCamera;
    public GameObject authoringGuides;
    public Transform sharedPreview;
    Transform walker;

    void Start()
    {
#if UNITY_EDITOR
        string mode = UnityEditor.SessionState.GetString("CasinoRoomWorkshop.PlayMode", "");
        UnityEditor.SessionState.EraseString("CasinoRoomWorkshop.PlayMode");
        if (mode.Length > 0)
        {
            var template = publishedRoom;
            enabled = false;
            var prototype = new GameObject("房间拼接测试").AddComponent<CasinoPrototype>();
            prototype.BeginRoomWorkshopTest(mode == "current" ? template : null);
            return;
        }
#endif
        if (!room) return;
        if (authoringGuides) authoringGuides.SetActive(false);
        var shell = room.GetComponent<CasinoRoomShell>();
        if (shell) shell.OpenAllDoors();
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "尺寸参考与试走角色（仅运行时）";
        Destroy(player.GetComponent<Collider>());
        walker = player.transform;
        walker.localScale = new Vector3(.7f, 1, .7f);
        walker.position = Spawn + Vector3.up;
    }

    Vector3 Spawn => room && room.playerSpawn ? room.playerSpawn.position : Vector3.zero;
    void Update()
    {
        if (!walker || Keyboard.current == null) return;
        var keys = Keyboard.current;
        if (keys.rKey.wasPressedThisFrame) walker.position = Spawn + Vector3.up;
        Vector2 input = new Vector2((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
            (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
        Vector3 right = Vector3.ProjectOnPlane(previewCamera.transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(previewCamera.transform.up, Vector3.up).normalized;
        Vector3 feet = walker.position - Vector3.up;
        Vector3 target = feet + (right * input.x + forward * input.y).normalized * (keys.leftShiftKey.isPressed ? 10 : 6) * Time.deltaTime;
        Vector3 local = room.transform.InverseTransformPoint(target);
        local.x = Mathf.Clamp(local.x, -17*room.SizeFactor+.6f, 17*room.SizeFactor-.6f);
        local.z = Mathf.Clamp(local.z, -12*room.SizeFactor+.6f, 12*room.SizeFactor-.6f);
        target = room.transform.TransformPoint(local);
        walker.position = CasinoRoomCollision.Move(feet, target) + Vector3.up;
    }

    void OnGUI()
    {
        GUI.Box(new Rect(12, 12, 580, 76), "房间工作台 · 试走");
        GUI.Label(new Rect(24, 38, 550, 44), "WASD 移动 · Shift 加速 · R 回出生点\n退出 Play 后再添加物件；运行中的修改不会保存。");
    }
}
