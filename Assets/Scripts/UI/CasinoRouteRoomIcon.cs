using UnityEngine;
using UnityEngine.UI;

// Editable placeholder room thumbnails; assigning a Sprite still uses the normal Image renderer.
public sealed class CasinoRouteRoomIcon : Image
{
    [SerializeField] int roomShape;
    [SerializeField] CasinoRouteMap.RoomType roomType;
    bool current;
    public void Present(CasinoRouteMap.RoomType type,bool selected,int shape)
    {roomType=type;current=selected;roomShape=shape%3;SetVerticesDirty();}
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        if(sprite){base.OnPopulateMesh(vh);return;}
        vh.Clear();Rect r=GetPixelAdjustedRect();
        Vector2 P(float x,float y)=>new Vector2(Mathf.Lerp(r.xMin,r.xMax,x),Mathf.Lerp(r.yMin,r.yMax,y));
        Color dark=color*.55f;dark.a=color.a;
        Quad(vh,P(.12f,.29f),P(.12f,.68f),P(.88f,.68f),P(.88f,.29f),dark);
        Quad(vh,P(.12f,.45f),P(.12f,.85f),P(.88f,.85f),P(.88f,.45f),color);
        Color rim=current?Color.white:Color.Lerp(color,Color.white,.35f);
        Line(vh,P(.12f,.45f),P(.12f,.85f),3,rim);Line(vh,P(.12f,.85f),P(.88f,.85f),3,rim);Line(vh,P(.88f,.85f),P(.88f,.45f),3,rim);
        float notch=roomShape==0?.5f:roomShape==1?.3f:.7f;
        Line(vh,P(.12f,.45f),P(notch-.09f,.45f),3,rim);Line(vh,P(notch+.09f,.45f),P(.88f,.45f),3,rim);
        Color ink=Color.white;
        if(roomType==CasinoRouteMap.RoomType.Shop)
        {
            for(int i=0;i<16;i++){float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;Triangle(vh,P(.5f,.66f),P(.5f+Mathf.Cos(a)*.105f,.66f+Mathf.Sin(a)*.14f),P(.5f+Mathf.Cos(b)*.105f,.66f+Mathf.Sin(b)*.14f),new Color(1,.75f,.2f));}
        }
        else if(roomType==CasinoRouteMap.RoomType.Event)
        {Line(vh,P(.43f,.76f),P(.58f,.76f),3,ink);Line(vh,P(.58f,.76f),P(.5f,.63f),3,ink);Line(vh,P(.5f,.56f),P(.5f,.54f),3,ink);}
        else if(roomType==CasinoRouteMap.RoomType.Entrance||roomType==CasinoRouteMap.RoomType.End)
        {Line(vh,P(.4f,.56f),P(.4f,.78f),3,ink);Line(vh,P(.4f,.78f),P(.6f,.78f),3,ink);Line(vh,P(.6f,.78f),P(.6f,.56f),3,ink);}
        else
        {Line(vh,P(.4f,.54f),P(.6f,.79f),4,ink);Line(vh,P(.4f,.79f),P(.6f,.54f),4,roomType==CasinoRouteMap.RoomType.Boss?Color.red:ink);}
        if(current)Triangle(vh,P(.42f,.98f),P(.5f,.87f),P(.58f,.98f),Color.white);
    }
    static void Triangle(VertexHelper h,Vector2 a,Vector2 b,Vector2 c,Color tint)
    {int n=h.currentVertCount;h.AddVert(a,tint,Vector2.zero);h.AddVert(b,tint,Vector2.zero);h.AddVert(c,tint,Vector2.zero);h.AddTriangle(n,n+1,n+2);}
    static void Quad(VertexHelper h,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
    {Triangle(h,a,b,c,tint);Triangle(h,a,c,d,tint);}
    static void Line(VertexHelper h,Vector2 a,Vector2 b,float width,Color tint)
    {Vector2 d=b-a,p=new Vector2(-d.y,d.x).normalized*width*.5f;Quad(h,a-p,a+p,b+p,b-p,tint);}
}
