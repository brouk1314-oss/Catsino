using UnityEngine;

public sealed class CasinoDoorWorkshop : ScriptableObject
{
    public enum Motion { 升降, 双侧滑动, 瞬间 }
    [System.Serializable]
    public class Profile
    {
        public GameObject frame, leaf, ornament;
        public Motion motion;
        [Min(.1f)] public float height=2, depth=.5f;
        [Min(0)] public float closeTime=.25f, openTime=.35f;
        [Min(0)] public float inset=1.2f;
        [Min(.1f)] public float radius=6;

        public bool CanStart(Rect bounds, Vector3 point, Vector3 center, bool boss)
        {
            if(boss) return Vector3.Distance(point,center)<radius;
            float margin=Mathf.Min(inset,Mathf.Min(bounds.width,bounds.height)*.45f);
            return Mathf.Abs(point.x-bounds.center.x)<=bounds.width*.5f-margin &&
                   Mathf.Abs(point.z-bounds.center.y)<=bounds.height*.5f-margin;
        }
    }
    public Profile combat=new Profile(), boss=new Profile(), shop=new Profile(), other=new Profile();
    public Profile For(CasinoDungeonGraph.Kind kind)
    {
        switch(kind){
            case CasinoDungeonGraph.Kind.Combat:return combat;
            case CasinoDungeonGraph.Kind.Boss:return boss;
            case CasinoDungeonGraph.Kind.Shop:return shop;
            default:return other;
        }
    }
}
