using UnityEngine;

[CreateAssetMenu(menuName = "九命猫/美术资源配置")]
public sealed class CasinoArt : ScriptableObject
{
    public const string ResourceName = "CasinoArt";

    [Header("UI · 留空沿用场景界面")]
    [Tooltip("包含 CasinoChoiceCanvas 的完整 Canvas Prefab。保留面板、按钮、HUD 等组件引用。")]
    public CasinoChoiceCanvas interfacePrefab;
    [Tooltip("包含 CasinoUiSettings 的 Prefab，统一设置字体、皮肤、颜色和跳字。")]
    public CasinoUiSettings interfaceSettings;

    [Header("场景 · 地牢模块（单位立方体，中心原点，按生成尺寸缩放）")]
    public GameObject roomFloor;
    public GameObject corridorFloor;
    public GameObject wall;
    public GameObject corridorRail;
    public GameObject combatDoor;
    public GameObject shopCounter;
    public GameObject eventAltar;
    [Tooltip("走廊模块、全局灯光、后处理与默认场景材质。正式局和房间工作台共用。")]
    public CasinoEnvironmentStyle environmentStyle;
    [Tooltip("留空沿用 Resources/CasinoRooms。替换房型保留 CasinoRoomLayout 和出生点。")]
    public CasinoRoomLayout[] roomLayouts;

    [Header("场景 · 整体赌场模型")]
    [Tooltip("模型原点为竞技场中心。可活动区域约 20 × 14 米，地面高度为 0。")]
    public GameObject arena;

    [Header("角色 · 根节点放在脚底，朝向本地 +Z")]
    public GameObject cat;
    public GameObject cards;
    public GameObject dice;
    public GameObject chip;
    public GameObject scale;
    public GameObject guard;
    public GameObject bruiser;
    public GameObject rouletteDemon;

    [Header("特效 · 预警与命中建议使用直径 1 的平面模型")]
    public GameObject summoningCircle;
    public GameObject familiar;
    public GameObject playerProjectile;
    public GameObject enemyProjectile;
    public GameObject attackWarning;
    public GameObject hitEffect;
}
