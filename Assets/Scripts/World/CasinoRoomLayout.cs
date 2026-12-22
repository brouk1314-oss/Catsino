using UnityEngine;

[DisallowMultipleComponent]
public sealed class CasinoRoomLayout : MonoBehaviour
{
    public enum SizePreset { Medium, Small, Large }
    [HideInInspector] public SizePreset sizePreset;
    public float SizeFactor => sizePreset==SizePreset.Small?.75f:sizePreset==SizePreset.Large?1.5f:1f;
    public Vector2 Dimensions => new Vector2(34,24)*SizeFactor;
    public const string PoolPath = "CasinoRooms";

    [Tooltip("显示在战斗界面和 Gym 的房型名称。")]
    public string roomName;
    [Tooltip("Optional text catalog key for the display name.")]
    public string roomNameKey;
    [Tooltip("主角出生点。留空时使用默认入口。")]
    public Transform playerSpawn;
    [Tooltip("敌人可用的出生点。建议每个房型至少提供 7 个。")]
    public Transform[] enemySpawns;

    public string DisplayName => !string.IsNullOrWhiteSpace(roomNameKey) && Application.isPlaying
        ? CasinoText.T(roomNameKey) : string.IsNullOrWhiteSpace(roomName) ? gameObject.name : roomName;

    void OnDrawGizmosSelected()
    {
        if (playerSpawn)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(playerSpawn.position, .4f);
        }
        if (enemySpawns == null) return;
        Gizmos.color = Color.red;
        foreach (Transform point in enemySpawns)
            if (point) Gizmos.DrawWireSphere(point.position, .35f);
    }
}
