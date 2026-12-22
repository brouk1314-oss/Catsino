using UnityEngine;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class CasinoCharacterStage : MonoBehaviour
{
    [System.NonSerialized] public int slot;
    [System.NonSerialized] public GameObject source;
    [System.NonSerialized] public float angle;
    [System.NonSerialized] public bool spin;
    [System.NonSerialized] public Transform display;
    [System.NonSerialized] public float height;
    [System.NonSerialized] public bool ready;

    void Update()
    {
        if (!ready)
        {
            var art = Resources.Load<CasinoArt>(CasinoArt.ResourceName);
            Show(0, art ? art.cat : null);
        }
    }

    void OnDisable()
    {
        Clear();
        ready = false;
    }

    void Clear()
    {
        if (!display) return;
        if (Application.IsPlaying(gameObject)) Destroy(display.gameObject);
        else DestroyImmediate(display.gameObject);
        display = null;
    }

    public void Show(int i, GameObject model)
    {
        if (ready && display && i == slot && model == source) return;
        Clear();
        slot = i;
        source = model;
        ready = true;
        display = new GameObject("角色预览（临时）").transform;
        display.SetParent(transform,false);
        var pivot = new GameObject("尺寸适配").transform;
        pivot.SetParent(display,false);
        if (model)
        {
            var clone=Instantiate(model,pivot,false);
            if (clone.TryGetComponent<CasinoGachaMachine>(out var machine))
            {
                if (machine.exitMarker) machine.exitMarker.gameObject.SetActive(false);
                if (machine.promptRoot) machine.promptRoot.gameObject.SetActive(false);
            }
        }
        else Sample(pivot,i);
        var renderers = pivot.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            height = bounds.size.y;
            float scale = 2.35f / Mathf.Max(.01f,height,bounds.size.x,bounds.size.z);
            pivot.localScale = Vector3.one * scale;
            pivot.localPosition = (transform.position - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z))*scale;
        }
        else height = 0;
        foreach (var t in display.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
        Rotate(angle);
    }

    public void Rotate(float degrees)
    {
        angle = degrees;
        if (display) display.localRotation = Quaternion.Euler(0,degrees,0);
    }

    static void Sample(Transform root,int i)
    {
        void Part(string label,Vector3 pos,Vector3 size,Color color,PrimitiveType type=PrimitiveType.Cube)
        {
            var part=GameObject.CreatePrimitive(type);
            part.name=label;
            part.transform.SetParent(root,false);
            part.transform.localPosition=pos;
            part.transform.localScale=size;
            part.GetComponent<Collider>().enabled=false;
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",color);
            props.SetColor("_Color",color);
            part.GetComponent<Renderer>().SetPropertyBlock(props);
        }
        if (i==8)
        {
            var c=Color.gray*.35f;
            Part("身体",Vector3.zero,new Vector3(.38f,.24f,.53f),c);
            foreach(int side in new[]{-1,1}) Part("耳",new Vector3(side*.14f,.16f,.15f),new Vector3(.13f,.13f,.12f),c);
            Part("尾巴",new Vector3(0,-.05f,-.4f),new Vector3(.055f,.045f,.28f),c);
            return;
        }
        float d=i==7?2.5f:i==6?1.45f:.85f;
        var gold=new Color(1,.68f,.16f);
        var color=i==0?Color.cyan:i==3?gold:i==2?Color.white:i==4||i==7?new Color(.6f,.23f,.84f):new Color(.8f,.12f,.16f);
        Part("身体",Vector3.up*d*.5f,Vector3.one*d,color);
        Part("面部",new Vector3(0,d*.74f,d*.51f),new Vector3(d*.63f,.15f,.03f),gold);
        if(i==7) Part("轮盘",Vector3.up*2.52f,new Vector3(2.9f,.15f,2.9f),gold,PrimitiveType.Cylinder);
    }
}
