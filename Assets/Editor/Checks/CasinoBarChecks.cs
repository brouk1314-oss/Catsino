using System;
using System.Linq;
using UnityEditor;

public static class CasinoBarChecks
{
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    [MenuItem("Tools/NinelifeCat/工具/验证小酒吧与魔法师")]
    public static string Run()
    {
        for(int seed=0;seed<100;seed++)
        {
            var shop=new CasinoBarVisit(seed,7,i=>false);
            Require(shop.stock.Length==5&&shop.stock.Distinct().Count()==5,"Must stock five unique relics");
        }
        var v=new CasinoBarVisit(1,7,i=>false);
        int coins=100,quality=0;
        Require(v.Buy(0,false,45,ref coins)&&coins==55,"Purchase cost");
        Require(!v.Buy(0,false,45,ref coins)&&coins==55,"Cannot buy twice");
        Require(!v.Buy(1,true,45,ref coins)&&coins==55,"Cannot buy an owned relic");
        coins=0;Require(!v.Buy(1,false,45,ref coins)&&!v.sold[1],"Insufficient gold");
        Require(v.FreeUpgrade(ref quality,3)&&quality==1,"Free upgrade");
        Require(!v.FreeUpgrade(ref quality,3)&&quality==1,"Only one free upgrade");
        coins=100;
        Require(v.BeginWager(0,quality,3,20,ref coins)&&coins==80,"Pay entry once");
        Require(v.Resolve(true,3,ref quality,3,false)&&quality==2&&v.wagerActive,"Win permits continuation");
        Require(v.Resolve(true,2,ref quality,3,false)&&quality==2&&!v.wagerActive,"Loss keeps earlier winnings");
        Require(!v.BeginWager(0,quality,3,20,ref coins)&&coins==80,"Cannot restart same encounter");
        var next=new CasinoBarVisit(2,7,i=>false);
        quality=3;Require(!next.FreeUpgrade(ref quality,3)&&!next.freeUpgradeUsed,"Max quality preserves free use");
        Require(!next.BeginWager(0,quality,3,20,ref coins)&&coins==80&&!next.wagerUsed,"No charge at maximum");
        quality=0;coins=19;
        Require(!next.BeginWager(0,quality,3,20,ref coins)&&!next.wagerUsed,"Insufficient funds preserves wager");
        coins=20;Require(next.BeginWager(0,quality,3,20,ref coins),"Next visit restores wager");
        Require(next.Resolve(false,6,ref quality,3,false)&&quality==1,"Even succeeds");
        next.StopWager();Require(!next.wagerActive&&quality==1,"Cash out retains quality");
        var capped=new CasinoBarVisit(3,7,i=>false);
        coins=20;quality=2;capped.BeginWager(0,quality,3,20,ref coins);
        capped.Resolve(true,1,ref quality,3,false);
        Require(quality==3&&!capped.wagerActive,"Stop at orange");
        var owned=new CasinoBarVisit(4,7,i=>i<4);
        Require(owned.stock.Take(3).All(i=>i>=4),"Prioritize unowned relics");
        return "Passed: stock, purchases, funds, free use, odd/even, continuation, loss retention, visit limits, maximum quality.";
    }
}
