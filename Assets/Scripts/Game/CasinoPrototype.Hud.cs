using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    CasinoCombatHud combatHud;

    void UpdateCombatHud()
    {
        if (!combatHud) return;
        bool visible = (phase == Phase.Fight || phase == Phase.Clear || phase == Phase.Reels || phase == Phase.Explore || phase == Phase.Route || phase == Phase.Shop || phase == Phase.Magician) && !developerMenu && PlayerStats != null;
        combatHud.gameObject.SetActive(visible);
        if (!visible) return;
        combatHud.SetRoutePresentation(phase == Phase.Route, dungeonMap && dungeon != null);

        combatHud.Begin(PlayerStats.Health, PlayerStats.MaxHealth);
        combatHud.Gold(gold);
        for (int i = 0; i < 3; i++)
        {
            int effect = i == 0 ? buff : i == 1 ? debuff : ActiveRule;
            bool spinning = phase == Phase.Reels && i == updatedColumn && Time.unscaledTime < reelsEndAt;
            int preview = spinning ? (int)(Time.unscaledTime * 12) % (i == 0 ? BuffCount : i == 1 ? Debuffs.Length : Rules.Length) : effect;
            string key = "hud.reel." + i + "." + preview;
            string title = preview < 0 ? T(ReelNames[i]) : T(key);
            string detail = preview < 0 ? T("hud.effect.empty") : spinning ? T("reel.spinning", T(ReelNames[i])) : ReelDescription(i);
            if (boss) detail = T("reel.bossHelp");
            Color color = choiceCanvas.ReelColor(i);
            combatHud.Reel(i, preview < 0 ? "empty" : key, title, detail, !boss && preview >= 0, color);
        }

        foreach (Relic relic in System.Enum.GetValues(typeof(Relic)))
        {
            if (!Owns(relic)) continue;
            string key = "relic." + relic.ToString().ToLowerInvariant();
            bool penalty = relic == Relic.Frenzy && Time.time >= frenzyUntil && Time.time < frenzyPenaltyUntil;
            combatHud.AddStatus(key, RelicName(relic), RelicDescription(relic) + "\n" + RelicSourceDescription(relic), penalty);
        }
        if (bag.Count > 0)
        {
            Weapon weapon = bag[slot];
            if (weapon.energy <= 0)
                combatHud.AddStatus("lowpower", T("hud.effect.lowpower"), T("hud.effect.lowpower.body",
                    balance.lowPowerAttackSpeedMultiplier * 100, balance.brokenDamageMultiplier * 100), true);
            if (weapon.contracts > 0)
                combatHud.AddStatus("contract", T("hud.effect.contract"), T("hud.effect.contract.body", weapon.contracts,
                    weapon.contracts * Mechanics(weapon).contractDamagePerStack * 100));
            if (weapon.copiedChipDamage > 0)
                combatHud.AddStatus("copy", T("hud.effect.copy"), T("hud.effect.copy.body", weapon.copiedChipDamage));
            if (bag.Exists(w => Is(w, 0, 1)))
                combatHud.AddStatus("shield", T("hud.effect.weaponshield"), T("hud.effect.weaponshield.body",
                    Mechanics(bag.Find(w => Is(w, 0, 1))).shieldBlockArc));
        }
        if (Time.time < dashBoostUntil)
            combatHud.AddStatus("dashrush", T("hud.effect.dashrush"), T("hud.effect.dashrush.body",
                balance.postDashSpeedBonus * 100, dashBoostUntil - Time.time));

        if (phase != Phase.Route) for (int i = 0; i < 3; i++)
        {
            if (i >= bag.Count)
                combatHud.Weapon(i, "empty", T("hud.weapon.empty"), T("hud.weapon.empty.body"), 0, false);
            else
            {
                Weapon weapon = bag[i];
                combatHud.Weapon(i, "weapon." + weapon.type, WeaponDisplayName(weapon),
                    WeaponTooltipDescription(weapon), weapon.energy / MaxEnergy(weapon), i == slot, Tuning(weapon)?.icon);
            }
        }
        combatHud.End();
    }

    string ReelDescription(int column)
    {
        if (column == 0) return BuffText();
        if (column == 1) return DebuffText();
        return ActiveRule switch
        {
            0 => T("hud.rule.fire", runSettings.fireInterval, runSettings.fireWarning, runSettings.fireDuration, runSettings.fireDamage),
            1 => T("hud.rule.still", runSettings.stillDamagePerSecond * 100, runSettings.stillDamageLimit * 100),
            2 => T("hud.rule.dash", balance.piercingDashDamage),
            3 => T("hud.rule.shield", balance.enemyDamageFreeSeconds),
            4 => T("hud.rule.mouse", balance.mouseSummonSeconds, balance.mouseBiteDamage, balance.mouseBiteInterval),
            5 => T("hud.rule.rage"),
            _ => T("hud.effect.empty")
        };
    }

    string RelicDescription(Relic relic) => relic switch
    {
        Relic.SpringFist => T("hud.relic.spring", balance.springFistDamageMultiplier),
        Relic.Frenzy => T("hud.relic.frenzy", balance.frenzyMultiplier, balance.frenzyDuration,
            balance.frenzyPenaltyMultiplier * 100, balance.frenzyPenaltyDuration, Mathf.Max(0, frenzyReadyAt - Time.time)),
        Relic.Tempo => T("hud.relic.tempo", balance.tempoStartMultiplier * 100, balance.tempoEndMultiplier * 100, balance.tempoRampSeconds),
        Relic.ElementalBurst => T("hud.relic.elemental", balance.elementalBurstThreshold, balance.elementalBurstDamage,
            balance.elementalBurstRadius, balance.elementalBurstCooldown),
        Relic.Afterimage => T("hud.relic.echo", balance.afterimageDelay, balance.afterimageLifetime),
        Relic.MultiHand => T(multiHandActive ? "hud.relic.multi.active" : "hud.relic.multi"),
        Relic.DashRush => T("hud.relic.dash", balance.postDashSpeedBonus * 100, balance.postDashSpeedDuration),
        _ => ""
    };
}
