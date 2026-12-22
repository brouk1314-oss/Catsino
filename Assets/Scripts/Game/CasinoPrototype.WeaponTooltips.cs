using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    // Describe the implemented attacks using the same tuning and damage calculation as combat.
    // Reading a tooltip never rolls a critical hit, spends Energy or changes attack state.
    string WeaponTooltipDescription(Weapon weapon)
    {
        var tuning = Tuning(weapon);
        var m = Mechanics(weapon);
        string N(float value) => combatHud.HighlightNumber(value);
        float R(float value) => value * PlayerStats.Get(CasinoStat.Range) * (tuning?.rangeMultiplier ?? 1) * RangeRuleMultiplier;
        float primary = WeaponDamageBeforeCritical(weapon,
            TunedValue(weapon.type == 4 ? 39 : weapon.type == 0 ? 27 : 23, tuning?.baseDamage), tuning);
        float special = primary * 1.65f;
        float charged = primary * (1 + 1.25f);
        float speed = Mathf.Max(.01f, PlayerStats.Get(CasinoStat.AttackSpeed));
        int extra = ExtraSummons(tuning);
        string light, heavy;
        bool specialStats = true;

        switch (weapon.type, weapon.variant)
        {
            case (0, -1):
                light = T("hud.attack.sword.light", N(primary), N(R(m.slashRange)));
                heavy = T("hud.attack.sword.special", N(m.lungeDistance), N(special), N(R(m.specialSlashRange)));
                break;
            case (0, 0):
                light = T("hud.attack.long.light", N(primary), N(R(m.longSwordRange)));
                heavy = T("hud.attack.none"); specialStats = false;
                break;
            case (0, 1):
                light = T("hud.attack.shield.light", N(primary), N(charged), N(1.25f), N(m.lungeDistance));
                heavy = T("hud.attack.shield.special", N(special), N(m.shieldTargets), N(m.shieldBlockArc));
                break;
            case (0, 2):
                light = T("hud.attack.gunblade.light", N(primary * m.gunbladeDamage),
                    N(charged * m.gunbladeDamage), N(1.25f), N(m.lungeDistance));
                heavy = T("hud.attack.gunblade.special", N(special), N(R(m.gunbladeSpecialRange)), N(m.gunbladePush));
                break;
            case (0, 3):
                light = T("hud.attack.sword.light", N(primary), N(R(m.slashRange)));
                heavy = T("hud.attack.void.special", N(m.voidPullRange), N(360), N(special),
                    N(special * (1 + m.chargeTime)), N(m.chargeTime), N(R(m.specialSlashRange)), N(m.voidPush));
                break;
            case (1, -1):
                light = T("hud.attack.pistol.light", N(primary));
                heavy = T("hud.attack.gun.special", N(m.scatterCount), N(special));
                break;
            case (1, 0):
                light = T("hud.attack.auto.light", N(primary), N(m.scatterChance * 100), N(m.scatterCount));
                heavy = T("hud.attack.auto.special", N(special), N(m.scatterChance * 100), N(m.scatterCount));
                break;
            case (1, 1):
                light = T("hud.attack.rifle.light", N(primary));
                heavy = T("hud.attack.shotgun.special", N(m.scatterCount), N(special));
                break;
            case (1, 2):
                light = T("hud.attack.magnetic.light", N(primary), N(m.recoil));
                heavy = T("hud.attack.magnetic.special", N(m.chargeTime), N(special * m.magneticChargeMultiplier),
                    N(special * (m.magneticChargeMultiplier + m.chargeTime)), N(m.magneticAimRange));
                break;
            case (2, -1):
                light = T("hud.attack.staff.light", N(primary));
                heavy = T("hud.attack.staff.special", N(m.scatterCount), N(special));
                break;
            case (2, 0):
                light = T("hud.attack.lightning.light", N(primary), N(m.lightningAimRange), N(m.chainLightningChance * 100),
                    N(m.lightningExtraTargets), N(primary * m.chainDamageScale));
                heavy = T("hud.attack.lightning.special", N(m.lightningDuration), N(special * m.lightningDamageScale),
                    N(m.lightningInterval / speed), N(1 + extra));
                break;
            case (2, 1):
                light = T("hud.attack.dark.light", N(m.darkOrbCount + extra),
                    N(m.darkOrbCount + extra + Mathf.FloorToInt(m.chargeTime * m.darkOrbsPerChargeSecond)),
                    N(primary * m.darkOrbDamageScale), N(charged * m.darkOrbDamageScale),
                    N(m.chargeTime), N(charged), N(R(m.largeOrbRadius)));
                heavy = T("hud.attack.dark.special", N(special), N(R(m.largeOrbRadius)));
                break;
            case (2, 2):
                light = T("hud.attack.holy.light", N(primary), N(primary * m.holyStrikeDamageScale),
                    N(m.holyMagazine), N(m.reloadTime));
                heavy = T("hud.attack.holy.special", N(m.chargeTime), N(m.holyDuration), N(special * m.holyDamageScale),
                    N(m.holyInterval / speed), N(1 + extra));
                break;
            case (3, -1):
                light = T("hud.attack.chip.light", N(primary));
                heavy = T("hud.attack.chip.special", N(m.chipZoneDuration), N(R(m.chipZoneRadius)),
                    N(special * m.chipZoneDamageScale * (1 + extra)), N(m.chipZoneInterval / speed));
                break;
            case (3, 0):
                light = T("hud.attack.vampiric.light", N(m.healthCost),
                    N(primary * (1 + weapon.contracts * m.contractDamagePerStack)),
                    N(m.vampiricTargets), N(m.healthCost * m.healFractionPerHit));
                heavy = T("hud.attack.vampiric.special", N(m.chargeTime), N(m.healthCost),
                    N(m.contractDamagePerStack * 100), N(m.maxContracts), N(weapon.contracts));
                specialStats = false;
                break;
            case (3, 1):
                light = T("hud.attack.cardsharp.light", N(primary + weapon.copiedChipDamage));
                heavy = T("hud.attack.cardsharp.special", N(m.copyMultiplier.x * 100), N(m.copyMultiplier.y * 100), N(100));
                specialStats = false;
                break;
            case (3, 2):
                light = T("hud.attack.allin.light", N(m.allInBurstCount), N(Mathf.RoundToInt(m.chipDamage.x) * primary / 23),
                    N(Mathf.RoundToInt(m.chipDamage.y) * primary / 23));
                heavy = T("hud.attack.allin.special", N(m.chargeTime),
                    N(Mathf.Max(1, Mathf.CeilToInt(m.allInBarrageCount * .35f))), N(Mathf.Max(1, m.allInBarrageCount)),
                    N(Mathf.RoundToInt(m.chipDamage.x) * special / 23), N(Mathf.RoundToInt(m.chipDamage.y) * special / 23));
                break;
            case (4, -1):
                light = T("hud.attack.orb.light", N(primary), N(R(m.flameReach)), N(m.fireOrbMagazine), N(m.reloadTime));
                heavy = T("hud.attack.orb.special", N(special), N(R(m.specialSlashRange)));
                break;
            case (4, 0):
                light = T("hud.attack.dragon.light", N(primary), N(Mathf.Max(.01f, R(m.meteorRadius))));
                heavy = T("hud.attack.dragon.special", N(special), N(Mathf.Max(.01f, R(m.meteorRadius))));
                break;
            case (4, 1):
                light = T("hud.attack.cerberus.light", N(primary), N(R(m.sawReach)), N(m.cerberusFireballs + extra),
                    N(WeaponDamageBeforeCritical(weapon, m.cerberusFireballDamage, tuning)));
                heavy = T("hud.attack.cerberus.special", N(special), N(R(m.specialSlashRange)));
                break;
            default:
                light = T("hud.attack.sword.light", N(primary), N(R(m.slashRange)));
                heavy = T("hud.attack.none"); specialStats = false;
                break;
        }

        if (weapon.type == 4)
            light += "\n" + T("hud.attack.companion", N(WeaponDamageBeforeCritical(weapon, m.companionDamage, tuning)),
                N(m.companionInterval * (tuning?.intervalMultiplier ?? 1) / WeaponAttackSpeed(weapon)),
                N(m.companionWear * (tuning?.wearMultiplier ?? 1)), N(weapon.variant == 1 ? 1 : 1 + extra));
        return T("hud.weapon.light") + "\n" + light + "\n" + WeaponTooltipAttackStats(weapon, false) +
            "\n\n" + T("hud.weapon.special") + "\n" + heavy +
            (specialStats ? "\n" + WeaponTooltipAttackStats(weapon, true) : "");
    }

    string WeaponTooltipAttackStats(Weapon weapon, bool special)
    {
        var tuning = Tuning(weapon);
        float interval = TunedValue(AttackInterval(weapon, special), special ? tuning?.specialInterval : tuning?.primaryInterval);
        interval = Mathf.Max(.01f, interval * (tuning?.intervalMultiplier ?? 1) / WeaponAttackSpeed(weapon));
        if (special && Is(weapon, 2, 0)) interval = Mathf.Max(interval, Mechanics(weapon).lightningDuration);
        if (special && Is(weapon, 2, 2)) interval = Mathf.Max(interval, Mechanics(weapon).holyDuration);
        float cost = TunedValue(Wear(weapon, special), special ? tuning?.specialWear : tuning?.primaryWear) *
            (tuning?.wearMultiplier ?? 1) * (ActiveDebuff == 1 ? 1 + runSettings.wearDebuff : 1);
        string energy = combatHud.HighlightNumber(cost);
        if (special && Is(weapon, 3, 2))
        {
            float minimum = Mathf.Min(weapon.energy, Mathf.Max(Mechanics(weapon).allInMinimumWear,
                TunedValue(Wear(weapon, true), tuning?.specialWear)));
            float multiplier = (tuning?.wearMultiplier ?? 1) * (ActiveDebuff == 1 ? 1 + runSettings.wearDebuff : 1);
            energy = combatHud.HighlightNumber(Mathf.Min(weapon.energy, minimum * multiplier)) + "-" +
                combatHud.HighlightNumber(weapon.energy);
        }
        return T("hud.weapon.attackStats", combatHud.HighlightNumber(interval), energy);
    }
}
