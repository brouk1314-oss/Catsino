using System.Collections.Generic;
using UnityEngine;

public sealed partial class CasinoPrototype
{
    CasinoRelicChest relicChest;
    Relic pendingChapterRelic;
    bool chapterRelicPending;

    void BuildRelicChest(CasinoDungeonGraph.Room room, Transform parent)
    {
        if (!routeMap || routeMap.CurrentReward != CasinoMapGraph.Reward.Relic ||
            !dungeon.rooms.Exists(r => r.kind == CasinoDungeonGraph.Kind.Combat) || !exitMachine) return;
        var source = Resources.Load<CasinoRelicChest>("CasinoRelicChest");
        if (!source) { Debug.LogError("Missing CasinoRelicChest prefab."); return; }
        relicChest = Instantiate(source, parent, false);
        relicChest.name = "Exit Room - Relic Chest";
        Vector3 side = exitMachine.transform.right * Mathf.Min(3.6f, room.bounds.width * .25f);
        relicChest.transform.position = exitMachine.transform.position + side;
        relicChest.transform.rotation = exitMachine.transform.rotation;
    }

    void PrepareChapterRelic()
    {
        var pool = new List<Relic>();
        foreach (Relic relic in System.Enum.GetValues(typeof(Relic)))
            if (!Owns(relic)) pool.Add(relic);
        if (pool.Count == 0 || !relicChest)
        {
            GainGold(runSettings.battleGold);
            ChapterNotice("All relics owned - received gold instead.");
            return;
        }
        pendingChapterRelic = pool[Random.Range(0, pool.Count)];
        chapterRelicPending = true;
        string key = "relic." + pendingChapterRelic.ToString().ToLowerInvariant();
        var definition = combatHud ? combatHud.IconFor(key) : null;
        relicChest.Configure((int)pendingChapterRelic,
            definition != null ? definition.sprite : null,
            definition != null ? definition.placeholder : "?",
            RelicName(pendingChapterRelic), RelicDescription(pendingChapterRelic),
            MenuFont(), TakeChapterRelic);
        ChapterNotice("Relic chest is ready in the exit room.");
    }

    void TakeChapterRelic()
    {
        if (!chapterRelicPending) return;
        chapterRelicPending = false;
        if (AcquireRelic(pendingChapterRelic, RelicSource.LevelReward))
            ChapterNotice("Relic acquired: " + RelicName(pendingChapterRelic) + "\n" + RelicDescription(pendingChapterRelic));
    }
}
