using UnityEngine;

[AddComponentMenu("九命猫/界面设置")]
public sealed class CasinoUiSettings : MonoBehaviour
{
    [Header("字体和皮肤")]
    public GUISkin skin;
    public Font font;
    [Tooltip("Editable JSON text catalog. Entries override the shared English defaults.")]
    public TextAsset textCatalog;
    [Range(12, 40)] public int headingSize = 30;
    [Range(10, 28)] public int textSize = 19;
    [Range(10, 28)] public int buttonSize = 19;
    public Color textColor = Color.white;

    [Header("老虎机动画")]
    [Min(.05f)] public float reelSpinDuration=3;

    [Header("伤害跳字")]
    [Min(1)] public int damageNumberSize = 22;
    [Min(1)] public float criticalNumberScale = 1.8f;
    public Color damageNumberColor = Color.white;
    public Color criticalNumberColor = new Color(1f, .88f, .18f);
    public Color lowPowerDamageNumberColor = new Color(.55f, .55f, .55f);
    [Range(.05f, 1f), Tooltip("零能量伤害跳字的动画速度。0.8 表示正常速度的 80%。")]
    public float lowPowerDamageNumberSpeed = .8f;
    [Min(.1f)] public float damageNumberLifetime = .8f;
    [Min(0)] public float damageNumberTravel = 42f;
    [Min(0)] public float damageNumberArcHeight = 38f;

    [Header("面板和状态条")]
    public Color menuBackground = new Color(.058f, .033f, .085f, .98f);
    public Color hudBackground = new Color(.06f, .03f, .08f, .94f);
    public Color accent = new Color(1f, .69f, .24f);
    public Color health = new Color(.87f, .19f, .24f);

    [Header("布局偏移 · 正值向右、向下")]
    public Vector2 menuOffset;
    public Vector2 healthOffset;
    public Vector2 reelsOffset;
    public Vector2 weaponsOffset;
    public Vector2 bossOffset;
}
