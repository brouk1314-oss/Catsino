using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CasinoGymGallery : MonoBehaviour
{
    public GameObject[] props;
    enum Mode { Enemy, Break, Door, Machine, Chest, Orb, Gear, Display }
    [System.Serializable]
    class Item {
        public GameObject source, obj;
        public string title;
        public Vector3 pos;
        public Mode mode;
        public int count;
        public float pulse;
    }
    [SerializeField,HideInInspector] List<Item> items=new();
    [SerializeField] Transform player;
    Camera cam;
    Item near;
    CasinoCameraFraming framing;
    Transform marker;
    readonly Color[] colors={new Color(.3f,.8f,1),new Color(1,.65f,.2f),new Color(.75f,.45f,1)};
    public Material floor,trim;
    void Start(){
        cam=Camera.main;
        framing=cam.GetComponent<CasinoCameraFraming>();
        framing.ResetZoom();
        foreach(var i in items){
            if(!i.obj){ if(i.source)ResetItem(i); continue; }
            i.pos=i.obj.transform.position;
            i.pos.y=0;
            Setup(i);
        }
        marker=new GameObject("附近互动标记").transform;
        marker.SetParent(transform);
        var label=marker.gameObject.AddComponent<TextMesh>();
        label.text="E";label.fontSize=64;label.characterSize=.075f;label.anchor=TextAnchor.MiddleCenter;label.color=Color.yellow;
        Follow();
    }
#if UNITY_EDITOR
    public void Bake(){
        if(items.Count>0)return;
        var art=GameObject.Find("美术资源（拖入模型或 Prefab）").transform;
        var gear=GameObject.Find("武器调试 · 共享数值与资源").transform;
        foreach(var g in gameObject.scene.GetRootGameObjects())
            if(g.GetComponent<Canvas>()||g.GetComponent<CasinoGachaMachine>()||g.GetComponent<CasinoGachaOrb>()||g.GetComponent<CasinoUiSettings>())g.SetActive(false);
        art.gameObject.SetActive(false);gear.gameObject.SetActive(false);
        Tile(Vector3.down*.11f,new Vector3(54,.2f,56),floor);
        for(int row=-4;row<=4;row++)Tile(new Vector3(0,0,row*6),new Vector3(51,.008f,.045f),trim);
        player=Instantiate(art.Find("主角猫").gameObject,transform).transform;
        player.position=Vector3.zero;player.gameObject.SetActive(true);
        for(int i=0;i<7;i++)Add(art.GetChild(i+2).gameObject,Mode.Enemy,(i-3)*6,9);
        for(int i=9;i<art.childCount;i++)Add(art.GetChild(i).gameObject,Mode.Display,(i-11.5f)*6,16);
        for(int i=0;i<gear.childCount;i++)Add(gear.GetChild(i).gameObject,Mode.Gear,(i%10-4.5f)*5,-9-7*(i/10));
        int index=0,environment=0;
        foreach(var g in props){
            if(g.GetComponentInChildren<CasinoBreakable>(true))Add(g,Mode.Break,(index++-3)*6,3);
            else if(g.GetComponent<CasinoGachaMachine>())Add(g,Mode.Machine,0,-3,"扭蛋机");
            else if(g.GetComponent<CasinoRelicChest>())Add(g,Mode.Chest,7,-3,"遗物宝箱");
            else if(g.GetComponent<CasinoGachaOrb>())Add(g,Mode.Orb,13,-3,"光球");
            else if(g.name=="CombatDoor")Add(g,Mode.Door,-7,-3,"战斗门");
            else if(g.name=="CoverBox"||g.name=="ObstacleBox")Add(g,Mode.Display,g.name=="CoverBox"?-14:-20,-3);
            else Add(g,Mode.Display,-21+7*environment++,23);
        }

    }
    void Tile(Vector3 p,Vector3 size,Material mat){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="展示台";
        g.transform.SetParent(transform);g.transform.position=p;g.transform.localScale=size;
        DestroyImmediate(g.GetComponent<Collider>());g.GetComponent<Renderer>().sharedMaterial=mat;
    }
    void Add(GameObject source,Mode mode,float x,float z,string title=null){
        var item=new Item{source=source,mode=mode,pos=new Vector3(x,0,z),title=title??source.name.Replace("cat_unity_Furniture","").Replace("-Vending_Machine_01","自动售货机").Replace("-Chair_Suite","座椅").Replace("_planter_All_06","盆栽").Replace("BreakableChair","木椅").Replace("BreakableBox","木箱").Replace("BreakableCrate","板条箱").Replace("Crimson_Straight","直线地毯").Replace("Crimson_Corner","转角地毯")};
        items.Add(item);
        item.obj=UnityEditor.EditorUtility.IsPersistent(source)?(GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(source,transform):Instantiate(source,transform);
        item.obj.name=item.title;item.obj.SetActive(true);
        Position(item);
    }
#endif
    void ResetItem(Item i){
        if(!i.source)return;
        if(i.obj){i.obj.SetActive(false);Destroy(i.obj);}
        i.count=0;i.pulse=0;
        i.obj=Instantiate(i.source,transform);i.obj.SetActive(true);
        Position(i);Setup(i);
    }
    void Setup(Item i){
        if(i.mode==Mode.Machine){
            var m=i.obj.GetComponent<CasinoGachaMachine>();m.Place(i.pos,Vector3.forward,new Vector2(6,6),cam);m.SetAvailable(true);
        }
        if(i.mode==Mode.Chest)i.obj.GetComponent<CasinoRelicChest>().Configure(0,null,"★","展示遗物","仅供试用",null,()=>{});
    }
    void Position(Item i){
        var t=i.obj.transform;t.position=i.pos+Vector3.up*.02f;
        if(i.mode==Mode.Door){t.localScale=new Vector3(4,3,.4f);t.position=i.pos+Vector3.up*1.52f;}
        if(i.mode==Mode.Gear){t.position+=Vector3.up;t.localScale*=1.5f;}
        if(i.mode==Mode.Orb)t.position+=Vector3.up;
        if(i.mode==Mode.Display&&i.pos.z<20)t.position+=Vector3.up*.45f;
    }
    void Use(Item i){
        if(!i.obj||!i.obj.activeSelf){ResetItem(i);return;}
        var t=i.obj.transform;
        switch(i.mode){
            case Mode.Break:
                var prop=i.obj.GetComponentInChildren<CasinoBreakable>();
                if(!prop||prop.IsBroken)ResetItem(i);
                else prop.Break(t.position+Vector3.up*.5f,(i.pos-player.position).normalized);
                break;
            case Mode.Door:t.position=i.pos+Vector3.up*(++i.count%2==1?-1.6f:1.52f);break;
            case Mode.Machine:
                var m=i.obj.GetComponent<CasinoGachaMachine>();
                if(m.CurrentState==CasinoGachaMachine.State.Ready)m.Activate(new Sprite[3],colors,cam);
                else if(m.CurrentState==CasinoGachaMachine.State.Offering)m.Consume();
                else if(m.CurrentState==CasinoGachaMachine.State.Consumed)ResetItem(i);
                break;
            case Mode.Chest:
                var chest=i.obj.GetComponent<CasinoRelicChest>();
                if(chest.CanOpen)chest.OpenChest();else if(chest.HasRelic)chest.Take();else ResetItem(i);break;
            case Mode.Enemy:
                i.pulse=.35f;if(++i.count>=3)i.obj.SetActive(false);break;
            default:t.Rotate(Vector3.up,90,Space.World);i.pulse=.5f;break;
        }
    }
    void Follow(){
        framing.Follow(player.position);
        if(marker){
            marker.gameObject.SetActive(near!=null);
            if(near!=null)marker.SetPositionAndRotation(near.pos+Vector3.up*3.3f,cam.transform.rotation);
        }
    }
    void Update(){
        var k=Keyboard.current;
        if(k==null)return;
        var d=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0)).normalized;
        d=Quaternion.Euler(0,framing.orbitAngles.y,0)*d;
        var p=player.position+d*Time.deltaTime*(k.leftShiftKey.isPressed?13:7);
        foreach(var door in items)
            if(door.mode==Mode.Door&&door.count%2==0&&Mathf.Abs(p.x-door.pos.x)<2.3f&&Mathf.Abs(p.z-door.pos.z)<.55f)
                p.z=door.pos.z+(player.position.z>=door.pos.z?.56f:-.56f);
        player.position=new Vector3(Mathf.Clamp(p.x,-26,26),0,Mathf.Clamp(p.z,-20,26));
        if(d!=Vector3.zero)player.forward=d;
        near=null;float best=2.5f;
        foreach(var i in items){
            float dist=Vector3.Distance(i.pos,player.position);
            if(dist<best){near=i;best=dist;}
            if(i.obj&&i.pulse>0){i.pulse=Mathf.Max(0,i.pulse-Time.deltaTime);
                i.obj.transform.position=i.pos+Vector3.up*(((i.mode==Mode.Orb||i.mode==Mode.Gear)?1.02f:i.mode==Mode.Display&&i.pos.z<20?.47f:.02f)+Mathf.Sin(i.pulse*Mathf.PI/(i.mode==Mode.Enemy?.35f:.5f))*.65f);}
        }
        if(near!=null&&k.eKey.wasPressedThisFrame)Use(near);
        if(k.rKey.wasPressedThisFrame)foreach(var i in items)ResetItem(i);
    }
    void LateUpdate(){Follow();}
}