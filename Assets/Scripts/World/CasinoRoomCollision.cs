using UnityEngine;

public static class CasinoRoomCollision
{
    static readonly RaycastHit[] Hits=new RaycastHit[128];
    static bool Participates(Collider collider,bool enemy,bool projectile)
    {
        if(!collider||!collider.enabled||collider.isTrigger)return false;
        var breakable=collider.GetComponentInParent<CasinoBreakable>();
        if(projectile&&breakable&&breakable.CanBeHit(enemy)&&breakable.Contains(collider))return true;
        var obstacle=collider.GetComponentInParent<CasinoObstacle>();
        if(obstacle)
            return obstacle.Includes(collider)&&(projectile?(enemy?obstacle.blockEnemyProjectiles:obstacle.blockPlayerProjectiles):(enemy?obstacle.blockEnemies:obstacle.blockPlayer));
        if(breakable&&breakable.isActiveAndEnabled&&!breakable.IsBroken&&breakable.Contains(collider))return breakable.blockMovement;
        return collider.GetComponentInParent<CasinoRoomLayout>()||collider.GetComponentInParent<CasinoCorridorGeometry>();
    }
    public static Vector3 Move(Vector3 from,Vector3 to,float radius=.35f,bool enemy=false)
    {
        Vector3 remaining=to-from;remaining.y=0;
        for(int pass=0;pass<3&&remaining.sqrMagnitude>.000001f;pass++)
        {
            float distance=remaining.magnitude;Vector3 direction=remaining/distance;
            int count=Physics.CapsuleCastNonAlloc(from+Vector3.up*(radius+.04f),from+Vector3.up,radius,direction,Hits,distance+.02f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            var hits=count==Hits.Length?Physics.CapsuleCastAll(from+Vector3.up*(radius+.04f),from+Vector3.up,radius,direction,distance+.02f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):Hits;
            if(hits!=Hits)count=hits.Length;
            float nearest=distance+.02f;Vector3 normal=Vector3.zero;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if(!Participates(hit.collider,enemy,false)||hit.normal.y>.6f)continue;
                if(hit.distance<nearest){nearest=hit.distance;normal=hit.normal;}
            }
            if(normal==Vector3.zero){from+=remaining;break;}
            float travel=Mathf.Max(0,nearest-.025f);from+=direction*travel;
            remaining=Vector3.ProjectOnPlane(remaining-direction*travel,normal);remaining.y=0;
        }
        return new Vector3(from.x,to.y,from.z);
    }
    public static bool ClipShot(Vector3 from,ref Vector3 to,bool hostile,out CasinoBreakable direct)
    {
        direct=null;
        Vector3 delta=to-from;float distance=delta.magnitude;if(distance<.00001f)return false;
        bool blocked=false;float nearest=distance;UnityEngine.RaycastHit nearestHit=default;
        int count=Physics.SphereCastNonAlloc(from,.075f,delta/distance,Hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        var hits=count==Hits.Length?Physics.SphereCastAll(from,.075f,delta/distance,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):Hits;
        if(hits!=Hits)count=hits.Length;
        for(int i=0;i<count;i++){var hit=hits[i];if(Participates(hit.collider,hostile,true)&&hit.distance<nearest){nearest=hit.distance;nearestHit=hit;blocked=true;}}
        if(blocked)
        {
            var breakable=nearestHit.collider?nearestHit.collider.GetComponentInParent<CasinoBreakable>():null;
            if(breakable&&breakable.CanBeHit(hostile)){direct=breakable;breakable.Break(nearestHit.point,delta/distance);}
            to=from+delta/distance*Mathf.Max(0,nearest-.005f);
        }
        return blocked;
    }
}
