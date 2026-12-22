using UnityEngine;

[CreateAssetMenu(menuName="九命猫/关卡地牢配置")]
public sealed class CasinoDungeonSettings : ScriptableObject
{
    [Header("普通关卡内的战斗房数量")]
    [Min(1)] public int minimumCombatRooms=1, maximumCombatRooms=2;
    [Header("战斗房尺寸随机倍率")]
    [Range(.5f, 1.2f)] public float minimumRoomScale=.85f, maximumRoomScale=1.1f;
    [Header("拼接尺寸 · 不改变角色和武器参数")]
    public Vector2 roomSize=new Vector2(34,24);
    public Vector2 cellSpacing=new Vector2(44,34);
    [Min(2)] public float corridorWidth=4.5f;
    [Min(.2f)] public float wallHeight=1;
    public Color floor=new Color(.19f,.10f,.23f),wall=new Color(.10f,.08f,.15f);
    [Header("出口房 · 共享预制体，可在 Gym 中打开编辑")]
    public CasinoGachaMachine exitRoomPrefab;
}
