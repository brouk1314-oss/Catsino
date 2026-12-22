using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class CasinoDungeonGraph
{
    public enum Kind { Entrance, Combat, Shop, Event, Boss, Exit }
    public sealed class Room
    {
        public Vector2Int cell;
        public Kind kind;
        public Rect bounds;
        public bool cleared;
        public Vector3 Center => new Vector3(bounds.center.x,0,bounds.center.y);
    }
    public readonly List<Room> rooms=new List<Room>();
    public readonly List<(int a,int b)> links=new List<(int,int)>();
    public readonly List<Rect> corridors=new List<Rect>();
    public bool bossLevel;
    static readonly Vector2Int[] Directions={Vector2Int.up,Vector2Int.right,Vector2Int.left,Vector2Int.down};
    public static CasinoDungeonGraph Generate(int seed,Kind service,bool boss,CasinoDungeonSettings settings,int? combatRoomCount=null)
    {
        var random=new System.Random(seed);var map=new CasinoDungeonGraph{bossLevel=boss};
        var occupied=new HashSet<Vector2Int>();
        int Add(Vector2Int cell,Kind kind)
        {
            occupied.Add(cell);
            Vector2 center=Vector2.Scale(cell,new Vector2(Mathf.Max(settings.cellSpacing.x,61),Mathf.Max(settings.cellSpacing.y,46)));
            Vector2 size=settings.roomSize*(kind==Kind.Entrance||kind==Kind.Exit?.58f:1);
            if(kind==Kind.Combat)
            {
                float low=Mathf.Clamp(settings.minimumRoomScale,.5f,1.2f);
                float high=Mathf.Clamp(settings.maximumRoomScale,low,1.2f);
                size=new Vector2(Mathf.Min(size.x*(low+(float)random.NextDouble()*(high-low)),settings.cellSpacing.x-settings.corridorWidth-1),
                    Mathf.Min(size.y*(low+(float)random.NextDouble()*(high-low)),settings.cellSpacing.y-settings.corridorWidth-1));
            }
            map.rooms.Add(new Room{cell=cell,kind=kind,bounds=new Rect(center-size*.5f,size),cleared=kind==Kind.Entrance});
            return map.rooms.Count-1;
        }
        Add(Vector2Int.zero,Kind.Entrance);
        // Entrance and exit occupy two slots. Event maps also reserve one branch.
        int min = Mathf.Max(1, settings.minimumCombatRooms);
        int max = Mathf.Max(min, settings.maximumCombatRooms);
        int battles = service == Kind.Shop ? 0 : boss ? 1 :
            combatRoomCount.HasValue ? Math.Max(1, combatRoomCount.Value) :
            service == Kind.Event ? 1 : random.Next(min, max + 1);
        int previous=0;
        if(service==Kind.Shop)
        {
            previous=Add(Vector2Int.up,Kind.Shop);map.links.Add((0,previous));
        }
        for(int i=0;i<=battles;i++)
        {
            var choices=new List<Vector2Int>();
            foreach(var dir in Directions)if(!occupied.Contains(map.rooms[previous].cell+dir))choices.Add(dir);
            // If a random walk closes in on itself, continue from another free frontier.
            if(choices.Count==0)
            {
                previous=map.rooms.FindLastIndex(r=>Array.Exists(Directions,d=>!occupied.Contains(r.cell+d)));
                foreach(var dir in Directions)if(!occupied.Contains(map.rooms[previous].cell+dir))choices.Add(dir);
            }
            var next=map.rooms[previous].cell+choices[random.Next(choices.Count)];
            int index=Add(next,i==battles?Kind.Exit:boss?Kind.Boss:Kind.Combat);
            map.links.Add((previous,index));previous=index;
        }
        if(!boss&&service==Kind.Event)
        {
            var options=new List<(int,Vector2Int)>();
            for(int i=1;i<map.rooms.Count-1;i++)foreach(var dir in Directions)
                if(!occupied.Contains(map.rooms[i].cell+dir))options.Add((i,map.rooms[i].cell+dir));
            var pick=options[random.Next(options.Count)];map.links.Add((pick.Item1,Add(pick.Item2,service)));
        }
        map.RebuildCorridors(settings.corridorWidth);
        return map;
    }
    public void RebuildCorridors(float width)
    {
        corridors.Clear();
        foreach(var link in links)
        {
            var a=rooms[link.a];var b=rooms[link.b];float half=width*.5f;
            corridors.Add(a.cell.x==b.cell.x
                ?Rect.MinMaxRect(a.bounds.center.x-half,(a.Center.z<b.Center.z?a.bounds.yMax:b.bounds.yMax)-1,a.bounds.center.x+half,(a.Center.z<b.Center.z?b.bounds.yMin:a.bounds.yMin)+1)
                :Rect.MinMaxRect((a.Center.x<b.Center.x?a.bounds.xMax:b.bounds.xMax)-1,a.bounds.center.y-half,(a.Center.x<b.Center.x?b.bounds.xMin:a.bounds.xMin)+1,a.bounds.center.y+half));
        }
    }
    public bool BattlesCleared => rooms.TrueForAll(r=>(r.kind!=Kind.Combat&&r.kind!=Kind.Boss)||r.cleared);
    public bool Contains(Vector3 p) => rooms.Exists(r=>r.bounds.Contains(new Vector2(p.x,p.z)))||corridors.Exists(r=>r.Contains(new Vector2(p.x,p.z)));
    public Vector3 Clamp(Vector3 p)
    {
        Vector2 point=new Vector2(p.x,p.z),best=point;float distance=float.PositiveInfinity;
        void Check(Rect r)
        {
            Vector2 candidate=new Vector2(Mathf.Clamp(point.x,r.xMin+.35f,r.xMax-.35f),Mathf.Clamp(point.y,r.yMin+.35f,r.yMax-.35f));
            float d=(point-candidate).sqrMagnitude;if(d<distance){distance=d;best=candidate;}
        }
        foreach(var r in rooms)Check(r.bounds);foreach(var r in corridors)Check(r);
        return new Vector3(best.x,0,best.y);
    }
}
