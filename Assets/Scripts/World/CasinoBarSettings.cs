using UnityEngine;
[CreateAssetMenu(menuName="九命猫/小酒吧与魔法师")]
public sealed class CasinoBarSettings : ScriptableObject
{
    [Min(1)] public int relicCost=45;
    [Min(1)] public int magicianEntryCost=20;
    [Range(0,1)] public float foodHealFraction=.25f;
}
