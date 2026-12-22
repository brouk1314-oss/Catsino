using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    enum WizardPage { Menu, Weapon, Predict, Rolling, Result }
    CasinoBarVisit barVisit;
    CasinoBarSettings barSettings;
    Vector3 barCenter;
    Transform barDie;
    readonly Transform[] barItems=new Transform[5];
    readonly Text[] barItemTags=new Text[5];
    WizardPage wizardPage;
    bool wizardOdd;
    float wizardRollUntil;
    string wizardMessage;
    int focusedBarItem=-1;
    CasinoBarSettings BarSettings
    {
        get
        {
            if(!barSettings)barSettings=Resources.Load<CasinoBarSettings>("CasinoBarSettings");
            if(!barSettings)barSettings=ScriptableObject.CreateInstance<CasinoBarSettings>();
            return barSettings;
        }
    }
    bool InBarRoom => dungeon!=null&&cat&&dungeon.rooms.Exists(r=>r.kind==CasinoDungeonGraph.Kind.Shop&&r.bounds.Contains(new Vector2(cat.position.x,cat.position.z)));
    const int MaximumBarQuality=(int)WeaponRarity.Orange;
    void ResetBarVisit()
    {
        barVisit=null;barDie=null;wizardMessage=null;focusedBarItem=-1;
        System.Array.Clear(barItems,0,5);System.Array.Clear(barItemTags,0,5);
    }
    void InitializeBarVisit(Vector3 center)
    {
        barCenter=center;
        barVisit=new CasinoBarVisit(Random.Range(0,int.MaxValue),System.Enum.GetValues(typeof(Relic)).Length,i=>Owns((Relic)i));
        wizardPage=WizardPage.Menu;wizardMessage=null;
    }
    string BarPrompt()
    {
        if(barVisit==null)return null;
        if(Vector3.Distance(cat.position,barCenter+new Vector3(10,0,-5))<3)
            return "按 E 与魔法师交谈 · 免费进阶 / 猜奇偶";
        for(int i=0;i<barVisit.stock.Length;i++)
            if(Vector3.Distance(cat.position,barCenter+new Vector3(-12+i*6,0,2))<3)
                return "按 E 查看遗物 · "+RelicName((Relic)barVisit.stock[i]);
        if(Vector3.Distance(cat.position,barCenter+new Vector3(0,0,5.5f))<3.2f)
            return "按 E 与老板交谈 · 查看五件遗物";
        return "赌场小酒吧 · 老板已备好吃的\n靠近遗物或魔法师，按 E 交互";
    }
    void UpdateBarInteraction(bool pressed)
    {
        if(!pressed||barVisit==null)return;
        if(Vector3.Distance(cat.position,barCenter+new Vector3(10,0,-5))<3)
        {wizardPage=WizardPage.Menu;phase=Phase.Magician;return;}
        focusedBarItem=-1;
        for(int i=0;i<barVisit.stock.Length;i++)
            if(Vector3.Distance(cat.position,barCenter+new Vector3(-12+i*6,0,2))<3)
            {focusedBarItem=i;phase=Phase.Shop;return;}
        if(Vector3.Distance(cat.position,barCenter+new Vector3(0,0,5.5f))<3.2f)phase=Phase.Shop;
    }
    void RefreshBarStock()
    {
        if(barVisit==null)return;
        for(int i=0;i<barVisit.stock.Length;i++)
        {
            bool owned=Owns((Relic)barVisit.stock[i]);
            if(barItems[i])barItems[i].gameObject.SetActive(!barVisit.sold[i]);
            if(barItemTags[i])barItemTags[i].text=RelicName((Relic)barVisit.stock[i])+"\n"+
                (barVisit.sold[i]?"已售出":owned?"已拥有":BarSettings.relicCost+" 金币");
        }
    }
    bool BuyBarRelic(int index)
    {
        if(barVisit==null||index<0||index>=barVisit.stock.Length)return false;
        var relic=(Relic)barVisit.stock[index];
        if(!barVisit.Buy(index,Owns(relic),BarSettings.relicCost,ref gold))return false;
        AcquireRelic(relic,RelicSource.BarPurchase);RefreshBarStock();
        ChapterNotice("获得遗物 · "+RelicName(relic));return true;
    }
    void DrawBarShop()
    {
        Title("赌场小酒吧 · 老板的藏品");
        string detail=focusedBarItem>=0?RelicName((Relic)barVisit.stock[focusedBarItem])+"："+RelicDescription((Relic)barVisit.stock[focusedBarItem]):
            "老板：吃点东西再上路吧。每次到访招待一次，回复25%生命。";
        Describe("金币 "+gold+" · 本次展示5件遗物 · 已售不补货\n"+detail);
        for(int i=0;i<barVisit.stock.Length;i++)
        {
            var relic=(Relic)barVisit.stock[i];
            string state=barVisit.sold[i]?"已售出":Owns(relic)?"已拥有":BarSettings.relicCost+" 金币";
            if(Choice(RelicName(relic)+" · "+state,!barVisit.sold[i]&&!Owns(relic)&&gold>=BarSettings.relicCost))
                BuyBarRelic(i);
        }
        if(Choice("离开柜台，回到酒吧"))phase=Phase.Explore;
    }
    bool FreeBarUpgrade(int index)
    {
        if(barVisit==null||index<0||index>=bag.Count)return false;
        var weapon=bag[index];int quality=(int)weapon.rarity;
        if(!barVisit.FreeUpgrade(ref quality,MaximumBarQuality))return false;
        ApplyBarQuality(weapon,quality);
        wizardMessage="免费进阶完成 · "+WeaponDisplayName(weapon)+" → "+RarityName(quality);
        return true;
    }
    void ApplyBarQuality(Weapon weapon,int quality)
    {
        float fraction=weapon.energy/Mathf.Max(.01f,MaxEnergy(weapon));
        weapon.rarity=(WeaponRarity)quality;weapon.energy=MaxEnergy(weapon)*fraction;
        visualWeapon=null;
        Flash(cat.position,2.4f,WeaponRarityColor(weapon.rarity),.65f);
    }
    bool BeginBarWager(int index)
    {
        if(barVisit==null||index<0||index>=bag.Count)return false;
        if(!barVisit.BeginWager(index,(int)bag[index].rarity,MaximumBarQuality,BarSettings.magicianEntryCost,ref gold))return false;
        wizardPage=WizardPage.Predict;return true;
    }
    void ResolveBarDie(int die)
    {
        var weapon=bag[barVisit.weaponIndex];int quality=(int)weapon.rarity;
        if(!barVisit.Resolve(wizardOdd,die,ref quality,MaximumBarQuality,false))return;
        ApplyBarQuality(weapon,quality);
        wizardMessage="骰子 "+die+" · "+(die%2==1?"奇数":"偶数")+"\n"+
            (barVisit.lastWon?"猜中了！品质 +1 → "+RarityName(quality):"没猜中。保留 "+RarityName(quality)+"，本次赌博结束。");
        if(barDie)barDie.rotation=Quaternion.Euler(die*90,die*60,0);
        wizardPage=WizardPage.Result;
    }
    void CloseWizard()
    {
        if(barVisit!=null)barVisit.StopWager();
        phase=Phase.Explore;wizardPage=WizardPage.Menu;
    }
    void DrawBarMagician()
    {
        Title("酒吧魔法师 · 幸运骰子");
        if(barVisit==null){if(Choice("返回"))phase=Phase.Explore;return;}
        if(wizardPage==WizardPage.Rolling)
        {
            if(barDie)barDie.Rotate(310*Time.unscaledDeltaTime,440*Time.unscaledDeltaTime,190*Time.unscaledDeltaTime);
            if(Time.unscaledTime>=wizardRollUntil)ResolveBarDie(Random.Range(1,7));
            else {Describe("你选择了"+(wizardOdd?"奇数":"偶数")+" · 魔法师正在掷骰子……");return;}
        }
        bool eligible=bag.Exists(w=>(int)w.rarity<MaximumBarQuality);
        if(wizardPage==WizardPage.Menu)
        {
            Describe("金币 "+gold+" · 免费进阶 "+(barVisit.freeUpgradeUsed?"已使用":"可选择一把武器 +1 品质")+"\n"+
                "赌博 "+(barVisit.wagerUsed?"本次已使用":BarSettings.magicianEntryCost+" 金币 / 本次见面限一局")+"\n"+
                (wizardMessage??"成功 +1 品质，可继续猜；失败保留已获得品质。最高橙色。"));
            for(int i=0;i<bag.Count;i++)
                if(Choice("免费进阶 · "+ColoredWeaponName(bag[i]),!barVisit.freeUpgradeUsed&&(int)bag[i].rarity<MaximumBarQuality))FreeBarUpgrade(i);
            if(Choice("付费猜奇偶 · 选择武器",!barVisit.wagerUsed&&eligible&&gold>=BarSettings.magicianEntryCost))wizardPage=WizardPage.Weapon;
            if(Choice("回到酒吧"))CloseWizard();
        }
        else if(wizardPage==WizardPage.Weapon)
        {
            Describe("选择一把武器，支付 "+BarSettings.magicianEntryCost+" 金币开始本次赌博。\n成功后继续猜不再收费；关闭或失败后，本次见面不可重开。");
            for(int i=0;i<bag.Count;i++)
                if(Choice(ColoredWeaponName(bag[i])+" · "+BarSettings.magicianEntryCost+" 金币",(int)bag[i].rarity<MaximumBarQuality&&gold>=BarSettings.magicianEntryCost))BeginBarWager(i);
            if(Choice("返回，不付费"))wizardPage=WizardPage.Menu;
        }
        else if(wizardPage==WizardPage.Predict)
        {
            Describe(ColoredWeaponName(bag[barVisit.weaponIndex])+"\n猜一枚六面骰子的奇偶，各有50%概率。已连胜 "+barVisit.wins+" 次。\n继续无需额外金币；赌输保留当前品质。");
            if(Choice("猜奇数 · 1 / 3 / 5")){wizardOdd=true;wizardRollUntil=Time.unscaledTime+.85f;wizardPage=WizardPage.Rolling;}
            if(Choice("猜偶数 · 2 / 4 / 6")){wizardOdd=false;wizardRollUntil=Time.unscaledTime+.85f;wizardPage=WizardPage.Rolling;}
            if(Choice("收手，结束本次赌博")){barVisit.StopWager();wizardPage=WizardPage.Menu;}
        }
        else if(wizardPage==WizardPage.Result)
        {
            Describe(wizardMessage+"\n"+ColoredWeaponName(bag[barVisit.weaponIndex])+
                ((int)bag[barVisit.weaponIndex].rarity>=MaximumBarQuality?" · 已达到最高品质":""));
            if(barVisit.wagerActive&&Choice("继续猜奇偶 · 免费"))wizardPage=WizardPage.Predict;
            if(Choice("收手，保留当前品质")){barVisit.StopWager();wizardPage=WizardPage.Menu;}
        }
    }
}
