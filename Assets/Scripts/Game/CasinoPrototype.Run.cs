using System;
using System.Collections.Generic;
using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    CasinoRunSettings runSettings;
    int gold, difficulty, updatedColumn, rerollCount, codexPage;
    bool runSettled, rewardFromShop;
    float stillTime, nextFireAt, fireStartsAt, fireEndsAt, fireHitAt;
    Transform fireArea;
    int ActiveBuff => boss ? -1 : buff;
    int ActiveDebuff => boss ? -1 : debuff;
    int ActiveRule => boss ? -1 : developerRoomRule != NormalDeveloperRule ? developerRoomRule : rule;
    bool RuleRaging => phase == Phase.Fight && ActiveRule == 5 && Time.time < rageUntil;
    float DamageRuleMultiplier => Mathf.Max(0, 1 + (ActiveBuff == 0 ? runSettings.damageBuff : 0) -
        (ActiveDebuff == 0 ? runSettings.damageDebuff : 0));
    float RangeRuleMultiplier => Mathf.Max(.05f, 1 - (ActiveDebuff == 4 ? runSettings.rangeDebuff : 0));

    void ResetColumns()
    {
        buff = debuff = rule = -1;
        // A new run starts empty; each cleared combat room rolls just the next column.
        reel = 0;
        updatedColumn = -1;
        rerollCount = 0;
        reelsEndAt = 0;
        reelResultShown = false;
        if (reelResultNotice) reelResultNotice.Hide();
        rageDamage = rageUntil = 0;
        shield = false;
    }

    void RestoreCombatResources()
    {
        PlayerStats.Heal(PlayerStats.MaxHealth);
        foreach (Weapon weapon in bag) weapon.energy = MaxEnergy(weapon);
    }

    void BeginChapter()
    {
        RestoreCombatResources();
        ResetColumns();
        if (routeMap) routeMap.ResetMap();
        Route();
    }

    void RollColumn(int column)
    {
        if (column == 0)
            buff = UnityEngine.Random.Range(0, BuffCount);
        else if (column == 1) debuff = UnityEngine.Random.Range(0, Debuffs.Length);
        else rule = UnityEngine.Random.Range(0, Rules.Length);
    }

    string BuffText()
    {
        if (buff < 0) return T("common.inactive");
        return buff switch
        {
            0 => T("buff.damage", runSettings.damageBuff * 100),
            1 => T("buff.speed", runSettings.speedBuff * 100),
            2 => T("buff.defense", runSettings.defenseBuff),
            3 => T("buff.critical", runSettings.criticalBuff * 100),
            _ => T("buff.gold", runSettings.goldBuff * 100)
        };
    }

    string DebuffText()
    {
        if (debuff < 0) return T("common.inactive");
        float amount = debuff switch
        {
            0 => runSettings.damageDebuff * 100,
            1 => runSettings.wearDebuff * 100,
            2 => runSettings.speedDebuff * 100,
            3 => runSettings.bloodDebtPerSecond,
            _ => runSettings.rangeDebuff * 100
        };
        return T(Debuffs[debuff], amount);
    }

    string ReelResultEnglish()
    {
        string[] buffs = {
            "Damage Boost (Deal more damage.)",
            "Swift Steps (Move faster.)",
            "Tough Hide (Take less damage.)",
            "Lucky Strike (Critical hits become stronger.)",
            "Gold Rush (Gain more gold.)"
        };
        string[] debuffs = {
            "Weakness (Deal less damage.)",
            "Weapon Wear (Weapons lose energy faster.)",
            "Heavy Steps (Move slower.)",
            "Blood Debt (Lose health over time.)",
            "Short Reach (Attack range is reduced.)"
        };
        string[] rules = {
            "Floor Fire (Avoid flames on the ground.)",
            "Stillness (Standing still increases damage.)",
            "Piercing Dash (Dash through enemies to hurt them.)",
            "Guardian Shield (Avoid damage to gain protection.)",
            "Mouse Swarm (Mice enter the room periodically.)",
            "Rage (The room grows more dangerous over time.)"
        };
        if (updatedColumn == 0 && buff >= 0 && buff < buffs.Length) return buffs[buff];
        if (updatedColumn == 1 && debuff >= 0 && debuff < debuffs.Length) return debuffs[debuff];
        if (updatedColumn == 2 && rule >= 0 && rule < rules.Length) return rules[rule];
        return "No Effect (Nothing changed this room.)";
    }

    void StartReelAnimation() => reelsEndAt = Time.unscaledTime + ReelPreviewSeconds;

    int RerollCost()
    {
        double cost = runSettings.rerollBaseCost * (1 + difficulty * runSettings.difficultyRerollStep) *
            Math.Pow(2, Math.Min(31, rerollCount));
        return (int)Math.Min(int.MaxValue, Math.Ceiling(cost));
    }

    void GainGold(int amount)
    {
        if (gym) return;
        double gain = Math.Max(0, amount) * (1 + difficulty * runSettings.difficultyGoldStep) *
            (ActiveBuff == 4 ? 1 + runSettings.goldBuff : 1);
        gold = (int)Math.Min(int.MaxValue, gold + Math.Ceiling(gain));
    }

    void ResetRoomRules()
    {
        stillTime = 0;
        fireArea = null;
        // Show the first cue immediately in a developer-selected fire room.
        // Ordinary slot rules retain their configured initial interval.
        nextFireAt = Time.time + (developerRoomRule == 0 ? 0 : Mathf.Max(.1f, runSettings.fireInterval));
        fireStartsAt = fireEndsAt = fireHitAt = 0;
    }

    void UpdateRoomRules(float dt)
    {
        if (ActiveDebuff == 3) PlayerStats.LoseHealth(Mathf.Max(0, runSettings.bloodDebtPerSecond) * dt);
        if (ActiveRule != 0) return;
        if (!fireArea && Time.time >= nextFireAt)
        {
            Vector3 center = LimitPlayer(cat.position + UnityEngine.Random.insideUnitSphere * 2);
            center.y = 0;
            fireArea = Disc(center, runSettings.fireRadius * 2, Gold, null);
            fireStartsAt = Time.time + Mathf.Max(0, runSettings.fireWarning);
            fireEndsAt = fireStartsAt + Mathf.Max(.1f, runSettings.fireDuration);
            CreateFireVisuals();
        }
        if (!fireArea) return;
        if (Time.time >= fireEndsAt)
        {
            Destroy(fireArea.gameObject);
            fireArea = null;
            nextFireAt = Time.time + Mathf.Max(.1f, runSettings.fireInterval);
        }
        else if (Time.time >= fireStartsAt && Time.time >= fireHitAt)
        {
            fireHitAt = Time.time + .5f;
            Flash(fireArea.position, runSettings.fireRadius * 2, Red, .3f);
            if (Vector3.Distance(cat.position, fireArea.position) <= runSettings.fireRadius)
                Hurt(runSettings.fireDamage, fireArea.position);
        }
    }

    void EnterShop()
    {
        if(barVisit==null)InitializeBarVisit(Vector3.zero);
        phase=Phase.Shop;
    }
    void DrawShop() => DrawBarShop();

    void FinishWeaponReward()
    {
        foreach (Weapon weapon in bag) Discover("weapon." + weapon.type + "." + weapon.variant);
        if (rewardFromShop)
        {
            rewardFromShop = false;
            phase = Phase.Shop;
        }
        else if (gachaRewardPending) FinishGachaReward();
        else if (dungeon != null) CompleteDungeonLevel();
        else if (boss) { phase = Phase.Won; BankScore(); }
        else Route();
    }

    void RemoveWeaponVisuals(Weapon weapon)
    {
        if (weapon.orbit) Destroy(weapon.orbit.gameObject);
        foreach (Transform orbit in weapon.extraOrbits)
            if (orbit) Destroy(orbit.gameObject);
    }

    const string PointsKey = "NineLivesPrototype.Points";
    const string DiscoveryKey = "NineLivesPrototype.Discoveries";
    void Discover(string id)
    {
        var discovered = new HashSet<string>(PlayerPrefs.GetString(DiscoveryKey).Split('|'));
        if (!discovered.Add(id)) return;
        PlayerPrefs.SetString(DiscoveryKey, string.Join("|", discovered));
        PlayerPrefs.Save();
    }

    void ApplyPermanentSkills()
    {
        PlayerStats.AddModifier(CasinoStat.MaxHealth, runSettings.healthPerSkill * PlayerPrefs.GetInt("NineLivesPrototype.Skill.Health"));
        foreach (CasinoStat stat in new[] { CasinoStat.MeleeDamage, CasinoStat.GunDamage, CasinoStat.ElementalDamage, CasinoStat.SummonDamage })
            PlayerStats.AddModifier(stat, runSettings.damagePointsPerSkill * PlayerPrefs.GetInt("NineLivesPrototype.Skill.Damage"));
        PlayerStats.Heal(PlayerStats.MaxHealth);
    }

    void DrawHome()
    {
        Title(T("home.title"));
        Describe(T("home.help", PlayerPrefs.GetInt(PointsKey), difficulty + 1));
        if (Choice(T("home.start")))
        {
            PlayerStats = balance.CreateCharacterStats();
            ApplyPermanentSkills();
            ResetColumns();
            phase = Phase.Loadout;
        }
        if (Choice(T("home.difficulty", difficulty + 1)))
            difficulty = (difficulty + 1) % Mathf.Max(1, Math.Min(runSettings.difficultyCount, PlayerPrefs.GetInt("NineLivesPrototype.DifficultyUnlocked", 1)));
        if (Choice(T("home.skills"))) phase = Phase.Skills;
        if (Choice(T("home.codex"))) { codexPage = 0; phase = Phase.Codex; }
        if (Choice(T("dev.rules"))) OpenDeveloperMenu(chooseRule: true);
    }

    void DrawSkills()
    {
        Title(T("home.skills"));
        int points = PlayerPrefs.GetInt(PointsKey);
        Describe(T("skills.help", points));
        foreach (string skill in new[] { "Health", "Damage" })
        {
            string key = "NineLivesPrototype.Skill." + skill;
            int level = PlayerPrefs.GetInt(key);
            int cost = Math.Max(1, runSettings.skillBaseCost) * (level + 1);
            if (!Choice(T("skills." + skill.ToLowerInvariant(), level, cost), level < runSettings.skillMaxLevel && points >= cost)) continue;
            PlayerPrefs.SetInt(PointsKey, points - cost);
            PlayerPrefs.SetInt(key, level + 1);
            PlayerPrefs.Save();
        }
        if (Choice(T("common.close"))) phase = Phase.Home;
    }

    void DrawCodex()
    {
        Title(T("home.codex"));
        var ids = new List<(string id, string title)>();
        for (int type = 0; type < Weapons.Length; type++)
            for (int variant = -1; variant < VariantNames[type].Length; variant++)
                ids.Add(("weapon." + type + "." + variant, WeaponDisplayName(type, variant)));
        foreach (Relic relic in Enum.GetValues(typeof(Relic))) ids.Add(("relic." + relic, RelicName(relic)));
        ids.Add(("character.cat", T("codex.cat")));
        ids.Add(("challenge.risk", T("codex.risk")));
        ids.Add(("challenge.elite", T("codex.elite")));
        ids.Add(("challenge.boss", T("codex.boss")));
        var discovered = new HashSet<string>(PlayerPrefs.GetString(DiscoveryKey).Split('|'));
        const int pageSize = 5;
        int pages = (ids.Count + pageSize - 1) / pageSize;
        string text = T("codex.help", codexPage + 1, pages);
        for (int i = codexPage * pageSize; i < Math.Min(ids.Count, (codexPage + 1) * pageSize); i++)
            text += "\n" + T(discovered.Contains(ids[i].id) ? "codex.found" : "codex.locked", ids[i].title);
        Describe(text);
        if (Choice(T("common.previous"), codexPage > 0)) codexPage--;
        if (Choice(T("common.next"), codexPage < pages - 1)) codexPage++;
        if (Choice(T("common.close"))) phase = Phase.Home;
    }
}
