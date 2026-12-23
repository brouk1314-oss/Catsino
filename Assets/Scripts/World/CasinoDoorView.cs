using UnityEngine;

public sealed class CasinoDoorView : MonoBehaviour
{
    CasinoDoorWorkshop.Profile data;
    Transform[] leaves;
    float progress;
    bool locked;
    public int room;

    // Local +Z points out of the room. Sweep against the inner face.
    public Vector3 SweepExit(Vector3 from, Vector3 to)
    {
        if(!locked)return to;
        Vector3 normal=transform.forward;
        float travel=Vector3.Dot(to-from,normal);
        if(travel<=0)return to;
        float clearance=Vector3.Dot(transform.position-from,normal)-.35f-data.depth*.5f;
        if(travel<=clearance)return to;
        Vector3 contact=Vector3.Lerp(from,to,Mathf.Clamp01(clearance/travel));
        if(Mathf.Abs(Vector3.Dot(contact-transform.position,transform.right))>transform.localScale.x*.5f+.35f)return to;
        if(progress<1f)Pose(1f);
        return to-normal*(travel-Mathf.Max(0,clearance));
    }
    public void Build(CasinoDoorWorkshop.Profile profile,float width,GameObject fallback)
    {
        data=profile;
        transform.localScale=new Vector3(width,data.height,data.depth);
        Part(data.frame);
        Part(data.ornament);
        int count=data.motion==CasinoDoorWorkshop.Motion.双侧滑动?2:1;
        leaves=new Transform[count];
        for(int i=0;i<count;i++){
            var leaf=Part(data.leaf?data.leaf:fallback);
            if(leaf) leaf.localScale=new Vector3(1f/count,1,1);
            leaves[i]=leaf;
        }
        Pose(0);
    }
    Transform Part(GameObject prefab)
    {
        if(!prefab)return null;
        var part=Instantiate(prefab,transform,false);
        part.transform.localPosition=Vector3.zero;
        foreach(var c in part.GetComponentsInChildren<Collider>(true)) c.enabled=false;
        return part.transform;
    }
    public void SetLocked(bool value){
        locked=value;
        if(data.motion==CasinoDoorWorkshop.Motion.瞬间 || (value?data.closeTime:data.openTime)<=0)Pose(value?1:0);
    }
    void Update(){Step(Time.deltaTime);}
    public void Step(float dt){
        float end=locked?1:0;
        if(progress==end)return;
        float duration=locked?data.closeTime:data.openTime;
        Pose(duration<=0?end:Mathf.MoveTowards(progress,end,dt/duration));
    }
    public void Pose(float value){
        progress=Mathf.Clamp01(value);
        float offset=1-Mathf.SmoothStep(0,1,progress);
        for(int i=0;i<leaves.Length;i++){
            Transform leaf=leaves[i];
            if(!leaf)continue;
            leaf.gameObject.SetActive(progress>0);
            leaf.localPosition=leaves.Length==1?Vector3.down*offset:
                Vector3.right*((i==0?-1:1)*(.25f+.5f*offset));
        }
    }
}