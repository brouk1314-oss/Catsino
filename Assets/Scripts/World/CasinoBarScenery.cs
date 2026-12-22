using UnityEngine;
using UnityEngine.UI;
public sealed partial class CasinoPrototype
{
    Text BarSign(string name,string words,Vector3 position,Vector2 size,Transform parent,float scale=.018f)
    {
        var obj=new GameObject(name,typeof(RectTransform),typeof(Canvas));
        obj.transform.SetParent(parent,false);obj.transform.position=position;
        obj.transform.rotation=view.transform.rotation;obj.transform.localScale=Vector3.one*scale;
        obj.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var rect=obj.GetComponent<RectTransform>();rect.sizeDelta=size;
        var labelObject=new GameObject("Label",typeof(RectTransform),typeof(Text));
        labelObject.transform.SetParent(obj.transform,false);
        var text=labelObject.GetComponent<Text>();text.font=MenuFont();text.fontSize=28;text.text=words;
        text.color=new Color(1,.86f,.53f);text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;
        text.rectTransform.sizeDelta=size;return text;
    }
    void BuildCasinoBar(CasinoDungeonGraph.Room room,Transform parent)
    {
        InitializeBarVisit(room.Center);
        Vector3 c=room.Center;
        Color wine=new Color(.24f,.07f,.14f),teal=new Color(.08f,.38f,.31f),wood=new Color(.22f,.12f,.1f);
        Box("Bar - Burgundy Carpet",c+new Vector3(0,.015f,0),new Vector3(8,.04f,room.bounds.height-2),wine,parent);
        foreach(int side in new[]{-1,1})
        {
            Box("Bar - Gold Border",c+new Vector3(side*4,.045f,0),new Vector3(.12f,.035f,room.bounds.height-2),Gold,parent);
            Box("Bar - Lounge Sofa",c+new Vector3(side*10,.45f,-8),new Vector3(3,.9f,2),teal,parent);
            Box("Bar - Sofa Back",c+new Vector3(side*10,.9f,-9),new Vector3(3,1.4f,.5f),teal,parent);
            Box("Bar - Lounge Table",c+new Vector3(side*10,.42f,-5.5f),new Vector3(1.4f,.84f,1.4f),wood,parent);
        }
        DungeonArtBox("Shop Counter",c+new Vector3(0,.65f,7),new Vector3(8,1.3f,1.6f),wood,parent);
        Box("Bar - Counter Felt",c+new Vector3(0,1.34f,7),new Vector3(8.1f,.1f,1.7f),teal,parent);
        for(int i=0;i<3;i++)
        {
            Vector3 food=c+new Vector3(-2+i*2,1.44f,6.7f);
            Shape(PrimitiveType.Cylinder,"Bar - Food Plate",food,new Vector3(.8f,.035f,.8f),new Color(.95f,.89f,.74f),parent);
            Shape(PrimitiveType.Sphere,"Bar - Cat Supper",food+Vector3.up*.12f,new Vector3(.5f,.2f,.3f),new Color(.88f,.46f,.2f),parent);
        }
        BuildBarPerson(c+new Vector3(0,0,8.5f),parent,false);
        BarSign("Bar - Host Sign","老板 · 吃点东西再出发吧",c+new Vector3(0,2.5f,9),new Vector2(480,60),parent);
        for(int i=0;i<5;i++)
        {
            Vector3 p=c+new Vector3(-12+i*6,.65f,2);
            Box("Bar - Relic Display "+(i+1),p,new Vector3(2,1.3f,2),wood,parent);
            Box("Bar - Display Gold Rim",p+Vector3.up*.7f,new Vector3(2.1f,.08f,2.1f),Gold,parent);
            var item=Shape(i%2==0?PrimitiveType.Sphere:PrimitiveType.Cube,"Bar Relic "+barVisit.stock[i],p+Vector3.up*1.2f,
                Vector3.one*.65f,Color.Lerp(Purple,Gold,i*.2f),parent);
            item.rotation=Quaternion.Euler(20,i*37,25);barItems[i]=item;
            barItemTags[i]=BarSign("Relic Price "+i,"",p+Vector3.up*2,new Vector2(240,100),parent,.012f);
        }
        Vector3 wizard=c+new Vector3(10,0,-5);
        BuildBarPerson(wizard,parent,true);
        Box("Wizard - Dice Table",wizard+new Vector3(-1.6f,.65f,1),new Vector3(2,1.3f,2),teal,parent);
        barDie=Box("Wizard - Fortune Die",wizard+new Vector3(-1.6f,1.65f,1),Vector3.one*.6f,new Color(.95f,.89f,.76f),parent);
        foreach(int side in new[]{-1,1})foreach(int pip in new[]{-1,1})
            Shape(PrimitiveType.Sphere,"Die Pip",new Vector3(side*.15f,.305f,pip*.15f),Vector3.one*.065f,Purple,barDie);
        BarSign("Wizard - Nameplate","魔法师\n免费进阶 · 幸运骰子",wizard+Vector3.up*3.2f,new Vector2(380,100),parent,.016f);
        for(int side=-1;side<=1;side+=2)
        {
            var light=new GameObject("Bar - Warm Lamp").AddComponent<Light>();
            light.transform.SetParent(parent,false);light.transform.position=c+new Vector3(side*7,3,5);
            light.type=LightType.Point;light.color=new Color(1,.72f,.35f);light.range=14;light.intensity=3;
            Box("Bar - Lamp",c+new Vector3(side*7,2.5f,5),Vector3.one*.5f,Gold,parent);
        }
        BarSign("Bar - Tavern Sign","猫 息 小 酒 吧\n老板请客 · 进门回复25%生命",c+new Vector3(0,4.5f,10),new Vector2(650,130),parent,.022f);
        RefreshBarStock();
    }
    void BuildBarPerson(Vector3 position,Transform parent,bool wizard)
    {
        var person=new GameObject(wizard?"Bar - Magician":"Bar - Bartender").transform;
        person.SetParent(parent,false);person.position=position;
        Color cloth=wizard?Purple:new Color(.16f,.36f,.27f);
        Shape(PrimitiveType.Capsule,"Body",new Vector3(0,.8f,0),new Vector3(.8f,.85f,.7f),cloth,person);
        Shape(PrimitiveType.Sphere,"Head",new Vector3(0,1.8f,0),Vector3.one*.65f,new Color(.8f,.61f,.44f),person);
        if(wizard)
        {
            Shape(PrimitiveType.Cylinder,"Hat Brim",new Vector3(0,2.15f,0),new Vector3(1,.05f,1),Purple,person);
            for(int n=0;n<4;n++)Shape(PrimitiveType.Cylinder,"Pointed Hat",new Vector3(0,2.25f+n*.16f,0),new Vector3(.62f-n*.14f,.1f,.62f-n*.14f),Purple,person);
            Box("Hat - Gold Star",new Vector3(0,2.4f,-.28f),Vector3.one*.18f,Gold,person);
        }
        else
        {
            Box("Apron",new Vector3(0,.8f,-.37f),new Vector3(.5f,.8f,.06f),new Color(.9f,.83f,.68f),person);
            Box("Chef Hat",new Vector3(0,2.2f,0),new Vector3(.7f,.35f,.6f),new Color(.95f,.9f,.78f),person);
        }
    }
}
