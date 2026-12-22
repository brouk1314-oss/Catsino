using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    static string RarityName(int index) => T("rarity." + index);
    static readonly Color[] RarityColors =
    {
        new Color(.96f, .96f, .94f), new Color(.47f, .94f, .56f),
        new Color(.42f, .73f, 1), new Color(1, .63f, .25f)
    };

    float lastPlayerAttackAt;

    static Color WeaponRarityColor(WeaponRarity rarity) => RarityColors[(int)rarity];

    string ColoredWeaponName(Weapon weapon)
    {
        string color = ColorUtility.ToHtmlStringRGB(WeaponRarityColor(weapon.rarity));
        return "<color=#" + color + ">" + T("weapon.withRarity", RarityName((int)weapon.rarity), WeaponDisplayName(weapon)) + "</color>";
    }

    void ResetRewards()
    {
        relics.Clear();
        relicSources.Clear();
        if (combatHud) combatHud.ClearStatuses();
        frenzyUntil = frenzyPenaltyUntil = frenzyReadyAt = 0;
        lastPlayerAttackAt = Time.time;
    }

}
