using System;
using System.Collections.Generic;

// One chapter: four combat tiers, shop, four combat tiers, shop, boss, end.
public sealed class CasinoMapGraph
{
    public enum Reward { Gacha, Relic, Gold, Essence }
    public sealed class Room
    {
        public int tier, lane, type;
        public bool elite;
        public Reward reward;
    }
    public readonly List<Room> rooms = new List<Room>();
    public readonly List<(int from, int to)> edges = new List<(int, int)>();
    public const int TierCount = 8;
    public const int LastTier = 12;
    public static CasinoMapGraph Generate(int seed, double battleWeight, double eventWeight, double shopWeight, double eliteChance)
    {
        var random = new Random(seed);
        var map = new CasinoMapGraph();
        map.rooms.Add(new Room { tier = 0, type = 0 });
        var previous = new List<int> { 0 };
        Reward[][] rewards = {
            new[]{Reward.Gacha,Reward.Relic},
            new[]{Reward.Gold,Reward.Relic,Reward.Gacha},
            new[]{Reward.Essence,Reward.Gold},
            new[]{Reward.Relic,Reward.Essence,Reward.Relic},
            null,
            new[]{Reward.Gacha,Reward.Relic},
            new[]{Reward.Gacha,Reward.Relic},
            new[]{Reward.Gold,Reward.Relic,Reward.Gacha},
            new[]{Reward.Essence,Reward.Gold},
            null, null, null
        };
        for(int tier=1;tier<=LastTier;tier++)
        {
            var row=new List<int>();
            var rewardRow=rewards[tier-1];
            // Each combat tier independently offers two or three room choices.
            int count=rewardRow==null?1:random.Next(2,4);
            for(int lane=0;lane<count;lane++)
            {
                row.Add(map.rooms.Count);
                map.rooms.Add(new Room { tier=tier,lane=lane,
                    type=tier==5||tier==10?3:tier==11?4:tier==12?6:1,
                    reward=rewardRow==null?Reward.Gacha:rewardRow[lane % rewardRow.Length] });
            }
            // Adjacent lanes split/merge without crossings. Every choice reaches the next shop.
            for(int i=0;i<previous.Count;i++)
            {
                int start=i*count/previous.Count;
                int end=((i+1)*count+previous.Count-1)/previous.Count-1;
                for(int j=start;j<=end;j++)map.edges.Add((previous[i],row[j]));
            }
            previous=row;
        }
        return map;
    }
}
