using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public sealed partial class CasinoPrototype
{
    bool IsChapterServiceExit => dungeon!=null && (dungeon.bossLevel || dungeon.rooms.Exists(r=>r.kind==CasinoDungeonGraph.Kind.Shop));
    Vector3 ChapterExitCenter => dungeon.rooms.Find(r=>r.kind==CasinoDungeonGraph.Kind.Exit).Center;
    void BuildChapterExit(CasinoDungeonGraph.Room room,Transform parent)
    {
        Vector3 c=room.Center;
        Box("Chapter Exit - Carpet",c+Vector3.up*.025f,new Vector3(5,.05f,5),new Color(.1f,.35f,.3f),parent);
        foreach(int side in new[]{-1,1})
            Box("Chapter Exit - Gold Pillar",c+new Vector3(side*2,1.4f,0),new Vector3(.35f,2.8f,.35f),Gold,parent);
        Box("Chapter Exit - Arch",c+Vector3.up*2.9f,new Vector3(4.4f,.3f,.4f),Gold,parent);
    }
    bool chapterRewardGranted;
    string chapterMessage;
    float chapterMessageUntil;
    bool chapterMessagePending;
    void ChapterNotice(string text)
    {
        chapterMessage=text;
        chapterMessagePending=phase==Phase.Fight||phase==Phase.Clear||phase==Phase.Reels;
        chapterMessageUntil=chapterMessagePending?0:Time.time+4;
    }
    void VisitChapterShop(CasinoDungeonGraph.Room room)
    {
        if(room.cleared)return;
        room.cleared=true; // Mark before applying so re-entry cannot grant another heal.
        float before=PlayerStats.Health;
        PlayerStats.Heal(PlayerStats.MaxHealth*BarSettings.foodHealFraction);
        PlayerStats.RefillDash();
        Flash(cat.position,3,new Color(.3f,.95f,.65f),.8f);
        ChapterNotice("老板端来食物 · 回复 "+(PlayerStats.Health-before).ToString("0.#")+" 生命\n每间小酒吧招待一次，回复最大生命值的25%");
    }
    void GrantChapterReward()
    {
        if(boss || !routeMap || dungeon==null || chapterRewardGranted || !dungeon.BattlesCleared ||
            !dungeon.rooms.Exists(r=>r.kind==CasinoDungeonGraph.Kind.Combat))return;
        chapterRewardGranted=true;
        switch(routeMap.CurrentReward)
        {
            case CasinoMapGraph.Reward.Gold:
                GainGold(runSettings.battleGold);ChapterNotice("金币房 · 额外金币已获得");break;
            case CasinoMapGraph.Reward.Essence:
                PlayerStats.AddModifier(CasinoStat.MeleeDamage,1);
                PlayerStats.AddModifier(CasinoStat.GunDamage,1);
                PlayerStats.AddModifier(CasinoStat.ElementalDamage,1);
                PlayerStats.AddModifier(CasinoStat.SummonDamage,1);
                ChapterNotice("属性精华 · 四类伤害属性各 +1");break;
            case CasinoMapGraph.Reward.Relic:
                PrepareChapterRelic();
                break;
        }
    }
    void BuildChapterShop(CasinoDungeonGraph.Room room,Transform parent) => BuildCasinoBar(room,parent);
    void DrawChapterWorldMessage()
    {
        if(phase!=Phase.Explore||!cat)return;
        if(chapterMessagePending){chapterMessagePending=false;chapterMessageUntil=Time.time+4;}
        bool shop=dungeon!=null && dungeon.rooms.Exists(r=>r.kind==CasinoDungeonGraph.Kind.Shop&&r.bounds.Contains(new Vector2(cat.position.x,cat.position.z)));
        bool exit=IsChapterServiceExit && InExitRoom && dungeon.BattlesCleared;
        string text=exit ? (Vector3.Distance(cat.position,ChapterExitCenter)<3 ? "按 E "+(dungeon.bossLevel?"完成第一章":"继续旅程") : "靠近金色拱门，按 E 继续") : Time.time<chapterMessageUntil?chapterMessage:shop?BarPrompt():null;
        if(string.IsNullOrEmpty(text))return;
        GUI.matrix=Matrix4x4.identity;
        FitLabel(new Rect(Screen.width*.2f,Screen.height*.13f,Screen.width*.6f,64),text,label);
    }
}
