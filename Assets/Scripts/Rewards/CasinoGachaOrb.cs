using UnityEngine;

[AddComponentMenu("九命猫/武器扭蛋光球")]
public sealed class CasinoGachaOrb : MonoBehaviour
{
    public Renderer glow;
    public Transform billboard;
    public SpriteRenderer icon;
    [Min(0)] public float hoverHeight=.12f,hoverSpeed=2.5f;
    [Min(.01f)] public float iconSize=1.2f;
    public int OfferIndex {get;private set;}
    public bool Landed {get;private set;}
    Vector3 origin,destination;
    float elapsed,delay,duration,arc;
    Color tint;
    Camera cameraView;
    bool launched;
    MaterialPropertyBlock properties;

    public void Launch(int index,Sprite sprite,Vector3 from,Vector3 to,float travelTime,float launchDelay,float height,Color color,Camera camera)
    {
        OfferIndex=index;origin=from;destination=to;duration=Mathf.Max(.1f,travelTime);delay=launchDelay;arc=height;
        tint=color;cameraView=camera;elapsed=0;Landed=false;launched=true;transform.position=from;
        if(icon)
        {
            icon.sprite=sprite;icon.enabled=sprite;
            if(sprite) icon.transform.localScale=Vector3.one*(iconSize/Mathf.Max(.01f,Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y)));
        }
        Advance(0);
    }
    void Update(){if(Application.isPlaying)Advance(Time.deltaTime);}
    public void Advance(float dt)
    {
        if(!launched)return;
        elapsed+=dt;float t=Mathf.Clamp01((elapsed-delay)/duration);Landed=elapsed>=delay+duration;
        transform.position=Vector3.Lerp(origin,destination,t)+Vector3.up*(4*arc*t*(1-t));
        if(Landed)transform.position+=Vector3.up*(Mathf.Sin((elapsed+OfferIndex)*hoverSpeed)*hoverHeight);
        float scale=elapsed<delay?0:Mathf.Lerp(.15f,1,t);transform.localScale=Vector3.one*scale;
        if(glow)
        {
            properties??=new MaterialPropertyBlock();glow.GetPropertyBlock(properties);
            properties.SetColor("_GlowColor",tint);properties.SetFloat("_GlowIntensity",Mathf.Lerp(.08f,.85f,t));glow.SetPropertyBlock(properties);
        }
        if(cameraView&&billboard)billboard.rotation=cameraView.transform.rotation;
    }
}
