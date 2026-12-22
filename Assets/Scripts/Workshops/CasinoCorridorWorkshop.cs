using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CasinoCorridorWorkshop : MonoBehaviour
{
    public GameObject module;
    public GameObject sourcePrefab;
    [Min(1)] public float moduleLength = 2;
    [Min(1)] public float moduleWidth = 4.5f;
    [Min(2)] public float testLength = 12;
    public bool preserveModuleProportions;
    public Transform assemblyPreview;
    public Transform lightingPreview;
    public Camera previewCamera;
    Transform walker;
    CasinoEnvironmentStyle testStyle;
    public Transform Walker => walker;
    public float ActualWidth => Resources.Load<CasinoDungeonSettings>("CasinoDungeonSettings")?.corridorWidth ?? 4.5f;
    public Vector3 Spawn => new Vector3(0,0,-Mathf.Max(2,testLength) * .5f + .8f);

    void Start()
    {
        var art = Resources.Load<CasinoArt>(CasinoArt.ResourceName);
        if (!module || !art || !art.environmentStyle) return;
        testStyle = Instantiate(art.environmentStyle);
        testStyle.corridorTile = module;
        testStyle.corridorTileLength = moduleLength;
        testStyle.corridorTileWidth = moduleWidth;
        testStyle.preserveCorridorTileProportions=preserveModuleProportions;
        if (assemblyPreview) assemblyPreview.gameObject.SetActive(false);
        if (lightingPreview) lightingPreview.gameObject.SetActive(false);
        var live = new GameObject("当前草稿的正式拼接试走").transform;
        live.SetParent(transform,false);
        testStyle.BuildCorridor(new Rect(-ActualWidth*.5f,-testLength*.5f,ActualWidth,testLength),live,true);
        module.SetActive(false);
        testStyle.CreateLighting(live,previewCamera);
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "走廊试走角色（仅运行时）";
        Destroy(player.GetComponent<Collider>());
        walker = player.transform;
        walker.SetParent(transform,false);
        walker.localScale = new Vector3(.7f,1,.7f);
        walker.position = Spawn + Vector3.up;
    }

    public Vector3 ResolveMove(Vector3 from, Vector3 target)
    {
        target.x = Mathf.Clamp(target.x,-ActualWidth*.5f+.36f,ActualWidth*.5f-.36f);
        target.z = Mathf.Clamp(target.z,-testLength*.5f+.36f,testLength*.5f-.36f);
        target.y = 0;
        return CasinoRoomCollision.Move(from,target);
    }

    void Update()
    {
        if (!walker || Keyboard.current == null || !previewCamera) return;
        var keys = Keyboard.current;
        if (keys.rKey.wasPressedThisFrame) walker.position = Spawn + Vector3.up;
        Vector2 input = new Vector2((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),
            (keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
        Vector3 right = Vector3.ProjectOnPlane(previewCamera.transform.right,Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(previewCamera.transform.up,Vector3.up).normalized;
        Vector3 feet = walker.position-Vector3.up;
        walker.position = ResolveMove(feet,feet+(right*input.x+forward*input.y).normalized*(keys.leftShiftKey.isPressed?10:6)*Time.deltaTime)+Vector3.up;
    }

    void OnGUI()
    {
        GUI.Box(new Rect(12,12,610,76),"走廊工作台 · 当前草稿拼接试走");
        GUI.Label(new Rect(24,38,585,44),"WASD 移动 · Shift 加速 · R 回起点\n退出 Play 后编辑。试走不发布；保存并应用后，正式地图使用这份走廊。");
    }
    void OnDestroy() { if(testStyle) Destroy(testStyle); }
}
