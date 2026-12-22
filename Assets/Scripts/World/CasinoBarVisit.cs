using System;
using System.Collections.Generic;

// State lives for one physical visit, independent of opening/closing a conversation.
public sealed class CasinoBarVisit
{
    public readonly int[] stock;
    public readonly bool[] sold;
    public bool freeUpgradeUsed {get;private set;}
    public bool wagerUsed {get;private set;}
    public bool wagerActive {get;private set;}
    public int weaponIndex {get;private set;}=-1;
    public int baseQuality {get;private set;}
    public int wins {get;private set;}
    public int lastDie {get;private set;}
    public bool lastWon {get;private set;}
    public CasinoBarVisit(int seed,int relicCount,Func<int,bool> owned)
    {
        var random=new Random(seed);
        var available=new List<int>();var alreadyOwned=new List<int>();
        for(int i=0;i<relicCount;i++)(owned(i)?alreadyOwned:available).Add(i);
        Action<List<int>> shuffle=list=>{for(int i=list.Count-1;i>0;i--){int j=random.Next(i+1);int v=list[i];list[i]=list[j];list[j]=v;}};
        shuffle(available);shuffle(alreadyOwned);available.AddRange(alreadyOwned);
        stock=available.GetRange(0,Math.Min(5,available.Count)).ToArray();sold=new bool[stock.Length];
    }
    public bool Buy(int slot,bool owned,int cost,ref int gold)
    {
        if(slot<0||slot>=stock.Length||sold[slot]||owned||gold<cost||cost<1)return false;
        gold-=cost;sold[slot]=true;return true;
    }
    public bool FreeUpgrade(ref int quality,int maximum)
    {
        if(freeUpgradeUsed||wagerActive||quality>=maximum)return false;
        quality++;freeUpgradeUsed=true;return true;
    }
    public bool BeginWager(int index,int quality,int maximum,int cost,ref int gold)
    {
        if(wagerUsed||wagerActive||index<0||quality>=maximum||cost<1||gold<cost)return false;
        gold-=cost;wagerUsed=wagerActive=true;weaponIndex=index;baseQuality=quality;wins=0;lastDie=0;
        return true;
    }
    public bool Resolve(bool odd,int die,ref int quality,int maximum,bool rollback)
    {
        if(!wagerActive||die<1||die>6||quality>=maximum)return false;
        lastDie=die;lastWon=(die%2==1)==odd;
        if(lastWon){quality++;wins++;if(quality>=maximum)wagerActive=false;}
        else {if(rollback)quality=baseQuality;wagerActive=false;}
        return true;
    }
    public void StopWager(){wagerActive=false;}
}
