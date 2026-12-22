using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("九命猫/关卡房间小地图")]
public sealed class CasinoDungeonMinimap : MaskableGraphic
{
    [SerializeField] Color roomColor=new Color(.4f,.3f,.65f),clearedColor=new Color(.25f,.65f,.48f);
    [SerializeField] Color shopColor=new Color(1,.7f,.2f),eventColor=new Color(.3f,.65f,1),bossColor=new Color(.95f,.2f,.3f);
    CasinoDungeonGraph map;int current;
    public void SetMap(CasinoDungeonGraph value,int room)
    {
        map=value;current=room;gameObject.SetActive(map!=null);raycastTarget=false;SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(map==null)return;Rect area=GetPixelAdjustedRect();
        Quad(vh,area,new Color(.035f,.025f,.065f,.9f));
        Rect bounds=map.rooms[0].bounds;
        foreach(var r in map.rooms){bounds.xMin=Mathf.Min(bounds.xMin,r.bounds.xMin);bounds.xMax=Mathf.Max(bounds.xMax,r.bounds.xMax);bounds.yMin=Mathf.Min(bounds.yMin,r.bounds.yMin);bounds.yMax=Mathf.Max(bounds.yMax,r.bounds.yMax);}
        float scale=Mathf.Min((area.width-20)/bounds.width,(area.height-20)/bounds.height);
        Vector2 P(Vector2 point)=>area.center+(point-bounds.center)*scale;
        foreach(var link in map.links)Line(vh,P(map.rooms[link.a].bounds.center),P(map.rooms[link.b].bounds.center),2,new Color(.65f,.65f,.75f));
        for(int i=0;i<map.rooms.Count;i++)
        {
            var r=map.rooms[i];Vector2 center=P(r.bounds.center),size=r.bounds.size*scale;
            if(i==current)Quad(vh,new Rect(center-size*.5f-Vector2.one*2,size+Vector2.one*4),Color.white);
            Color tint=r.cleared?clearedColor:r.kind==CasinoDungeonGraph.Kind.Shop?shopColor:r.kind==CasinoDungeonGraph.Kind.Event?eventColor:r.kind==CasinoDungeonGraph.Kind.Boss?bossColor:roomColor;
            Quad(vh,new Rect(center-size*.5f,size),tint);
            if(r.kind==CasinoDungeonGraph.Kind.Entrance||r.kind==CasinoDungeonGraph.Kind.Exit)
                Quad(vh,new Rect(center-Vector2.one*2,Vector2.one*4),Color.white);
        }
    }
    static void Quad(VertexHelper vh,Rect r,Color c)
    {
        int n=vh.currentVertCount;vh.AddVert(new Vector3(r.xMin,r.yMin,0),c,Vector2.zero);vh.AddVert(new Vector3(r.xMin,r.yMax,0),c,Vector2.zero);
        vh.AddVert(new Vector3(r.xMax,r.yMax,0),c,Vector2.zero);vh.AddVert(new Vector3(r.xMax,r.yMin,0),c,Vector2.zero);
        vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n+2,n+3,n);
    }
    static void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c)
    {
        Vector2 p=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int n=vh.currentVertCount;
        vh.AddVert(a-p,c,Vector2.zero);vh.AddVert(a+p,c,Vector2.zero);vh.AddVert(b+p,c,Vector2.zero);vh.AddVert(b-p,c,Vector2.zero);
        vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n+2,n+3,n);
    }
}
