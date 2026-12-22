using System.Collections.Generic;
using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    readonly List<(int type, int variant)> gymWeapons = new List<(int, int)>();
    readonly int[] gymSlots = { 0, 1, 4 };
    bool gym;
    CasinoGymTuning gymTuning;
    int gymEnemy, gymRule;

    void DrawGym()
    {
        if (gymWeapons.Count == 0)
        {
            for (int type = 0; type < Weapons.Length; type++) gymWeapons.Add((type, -1));
            for (int type = 0; type < VariantNames.Length; type++)
                for (int variant = 0; variant < VariantNames[type].Length; variant++)
                    gymWeapons.Add((type, variant));
        }

        Title(T("gym.title"));
        Describe(T("gym.help"));
        for (int i = 0; i < gymSlots.Length; i++)
        {
            var entry = gymWeapons[gymSlots[i]];
            string name = WeaponDisplayName(entry.type, entry.variant);
            Cycle(T("gym.weapon", i + 1, name), ref gymSlots[i], gymWeapons.Count);
        }

        int normalCount = (int)Kind.Roulette;
        string enemyName = gymEnemy == 0 ? T("gym.allEnemies") : T("enemy." + (gymEnemy - 1));
        Cycle(T("gym.enemy", enemyName), ref gymEnemy, normalCount + 2);
        Cycle(T("gym.rule", gymRule == 0 ? T("common.none") : RoomRuleText(gymRule - 1)), ref gymRule, Rules.Length + 1);
        string roomName = gymEnemy > normalCount ? T("room.boss") :
            gymRoom == 0 || roomPool.Count == 0 ? T("common.random") : roomPool[gymRoom - 1].DisplayName;
        Cycle(T("gym.room", roomName), ref gymRoom, roomPool.Count + 1, gymEnemy <= normalCount && roomPool.Count > 0);

        if (!Choice(T("gym.start"))) return;
        bag.Clear();
        foreach (int index in gymSlots)
        {
            var entry = gymWeapons[index];
            bag.Add(CreateWeapon(entry.type, entry.variant));
        }
        rule = gymRule - 1;
        if (gymTuning && gymTuning.startingRelics != null)
            foreach (Relic relic in gymTuning.startingRelics) AcquireRelic(relic, RelicSource.Training);
        StartFight(gymEnemy == normalCount + 1, gymEncounter: true);
    }

    void Cycle(string text, ref int index, int count, bool enabled = true)
    {
        if (Choice(T("common.previous"), enabled)) index = (index + count - 1) % count;
        Describe(text);
        if (Choice(T("common.next"), enabled)) index = (index + 1) % count;
    }

    void SpawnGymEnemies()
    {
        if(weaponGym){
            var dummy=GameObject.Find("测试木偶").transform;
            dummy.position=new Vector3(0,0,1.6f);
            var model=dummy.Find("木偶模型");
            if(!model.TryGetComponent<CasinoHitFeedback>(out var feedback))
                feedback=model.gameObject.AddComponent<CasinoHitFeedback>();
            enemies.Add(new Enemy{body=dummy,kind=Kind.Chip,hp=1000000,feedback=feedback});
            return;
        }
        if (gymEnemy > 0)
        {
            Spawn((Kind)(gymEnemy - 1), EnemySpawn(0, 1));
            return;
        }
        for (int i = 0; i < (int)Kind.Roulette; i++)
            Spawn((Kind)i, EnemySpawn(i, (int)Kind.Roulette));
    }
}
