using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
[AddComponentMenu("Nine Lives/CasinoObstacle")]
public sealed class CasinoObstacle : MonoBehaviour
{
    [Header("Movement")]
    public bool blockPlayer=true;
    public bool blockEnemies=true;
    [Header("Projectiles")]
    public bool blockPlayerProjectiles=true;
    public bool blockEnemyProjectiles=true;
    [Tooltip("Empty means all colliders below this object. Triggers never block.")]
    public Collider[] collisionShapes=System.Array.Empty<Collider>();

    public bool Includes(Collider shape)
    {
        if(!isActiveAndEnabled||!shape||!shape.enabled||shape.isTrigger)return false;
        return collisionShapes==null||collisionShapes.Length==0||System.Array.IndexOf(collisionShapes,shape)>=0;
    }
    [ContextMenu("Fit Box Collider To Visuals")]
    public void FitBox()
    {
        var box=GetComponent<BoxCollider>();if(!box)return;
        bool any=false;var bounds=new Bounds();
        foreach(var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if(renderer is ParticleSystemRenderer||renderer is TrailRenderer||renderer is LineRenderer)continue;
            var b=renderer.bounds;
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
            {
                var point=transform.InverseTransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                if(!any){bounds=new Bounds(point,Vector3.zero);any=true;}else bounds.Encapsulate(point);
            }
        }
        if(any){box.center=bounds.center;box.size=Vector3.Max(bounds.size,Vector3.one*.02f);}
    }
}
