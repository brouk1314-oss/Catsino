using System;
using System.Collections.Generic;
using UnityEngine;

// A visual-only route. The dungeon supplies the actual connected door directions.
[DisallowMultipleComponent]
public sealed class CasinoCarpetRoute : MonoBehaviour
{
    static Material defaultRedMaterial;
    public static Material DefaultRedMaterial
    {
        get
        {
            if(!defaultRedMaterial)
            {
                var shader=Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                defaultRedMaterial=new Material(shader);
                defaultRedMaterial.color=new Color(.72f,.055f,.09f,1f);
                if(defaultRedMaterial.HasProperty("_BaseColor")) defaultRedMaterial.SetColor("_BaseColor",defaultRedMaterial.color);
            }
            return defaultRedMaterial;
        }
    }
    public Material straightMaterial, cornerMaterial;
    [Min(0)] public float cornerSize, seamGap;
    public float straightYaw, cornerYaw;
    public enum Pattern { 红金菱纹, 蓝银方纹, 翡翠金环, 纯色 }
    public Pattern pattern;
    public GameObject straightModel;
    public GameObject cornerModel;
    public Material fallbackMaterial;
    [Min(.2f)] public float width=4f;
    [Min(0)] public float floorOffset=.025f;
    public bool enabledInGame=true;
    public static readonly Vector2Int[] Directions={Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right};
    public static void Build(CasinoCarpetRoute settings,Transform parent,Vector2Int[] connected,Vector2 dimensions)
    {
        if(!settings||!settings.enabledInGame||connected==null||connected.Length<2)return;
        var root=new GameObject("引导地毯（按实际出入口生成）").transform;root.SetParent(parent,false);
        float x=dimensions.x*.5f,z=dimensions.y*.5f,y=Mathf.Max(.025f,settings.floorOffset);
        Vector3 Point(Vector2Int d)=>new Vector3(d.x*x,y,d.y*z);
        float width=Mathf.Clamp(settings.width,.2f,Mathf.Min(x,z)*2);
        var dirs=new List<Vector2Int>();
        foreach(var d in connected)if(Array.IndexOf(Directions,d)>=0&&!dirs.Contains(d))dirs.Add(d);
        if(dirs.Count<2)return;
        bool crimson=settings.pattern==Pattern.红金菱纹 && (!settings.fallbackMaterial||settings.fallbackMaterial.name=="DefaultRedCarpet"||settings.fallbackMaterial==DefaultRedMaterial);
        var straight=settings.straightModel;
        var elbow=settings.cornerModel;
        if(crimson){
            if(!straight)straight=Resources.Load<GameObject>("CarpetSamples/Crimson_Straight");
            if(!elbow)elbow=Resources.Load<GameObject>("CarpetSamples/Crimson_Corner");
        }
        void Leg(Vector3 a,Vector3 b)
        {
            var delta=b-a;
            if(delta.sqrMagnitude<.000001f)return;
            var rot=Quaternion.LookRotation(delta);
            for(float start=0;start<delta.magnitude-.0001f;start+=width){
                float len=Mathf.Min(width,delta.magnitude-start);
                Piece(false,a+delta.normalized*(start+len*.5f),width,len,rot);
            }
        }
        if(dirs.Count==2 && dirs[0]==-dirs[1]) { Leg(Point(dirs[0]),Point(dirs[1]));return; }
        bool bend=dirs.Count==2;
        float side=bend?Mathf.Clamp(settings.cornerSize>0?settings.cornerSize:width,.2f,2*Mathf.Min(x,z)):width;
        foreach(var d in dirs)
        {
            float end=Mathf.Min(side*.5f+Mathf.Max(0,settings.seamGap),d.x==0?z:x);
            Leg(new Vector3(d.x*end,y,d.y*end),Point(d));
        }
        var sum=dirs[0]+dirs[1];
        float angle=bend?Mathf.Atan2(sum.x,sum.y)*Mathf.Rad2Deg-45:0;
        Piece(bend,new Vector3(0,y,0),side,side,Quaternion.Euler(0,angle,0));

        void Piece(bool corner,Vector3 pos,float w,float length,Quaternion rotation)
        {
            var holder=new GameObject(corner?"90° 转角":"直线段").transform;
            holder.SetParent(root,false);holder.localPosition=pos;holder.localRotation=rotation;
            var model=corner?elbow:straight;
            var mat=corner?settings.cornerMaterial:settings.straightMaterial;
            if(!model)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name=corner?"默认转角地毯":"默认直线地毯";
                go.transform.SetParent(holder,false);go.transform.localScale=new Vector3(w,.01f,length);
                var renderer=go.GetComponent<Renderer>();
                var sample=!mat && settings.pattern!=Pattern.纯色 && (!settings.fallbackMaterial||settings.fallbackMaterial==DefaultRedMaterial||settings.fallbackMaterial.name=="DefaultRedCarpet")
                    ? Resources.Load<Material>("CarpetSamples/"+new[]{"Crimson","Sapphire","Jade"}[(int)settings.pattern]+(corner?"_Corner":"_Straight")) : null;
                renderer.sharedMaterial=mat?mat:sample?sample:settings.fallbackMaterial?settings.fallbackMaterial:DefaultRedMaterial;
                if(sample){
                    if(corner)go.transform.localRotation=Quaternion.Euler(0,180,0);
                    else {
                        var block=new MaterialPropertyBlock();
                        block.SetVector("_BaseMap_ST",new Vector4(1,length/w,0,Mathf.Ceil(length/w)-length/w));
                        renderer.SetPropertyBlock(block);
                    }
                }
            }
            else
            {
                var fit=new GameObject("模型适配").transform;fit.SetParent(holder,false);
                var art=Instantiate(model,fit,false);
                art.transform.localRotation=Quaternion.Euler(0,corner?settings.cornerYaw:settings.straightYaw,0)*art.transform.localRotation;
                var bounds=new Bounds();bool first=true;
                foreach(var r in art.GetComponentsInChildren<Renderer>(true))
                {
                    if(mat)r.sharedMaterials=Array.ConvertAll(r.sharedMaterials,_=>mat);
                    var m=fit.worldToLocalMatrix*r.localToWorldMatrix;
                    var b=r.localBounds;
                    for(int i=0;i<8;i++){
                        var v=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                        if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
                    }
                }
                fit.localScale=new Vector3(w/Mathf.Max(.0001f,bounds.size.x),1,w/Mathf.Max(.0001f,bounds.size.z));
                fit.localPosition=-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),fit.localScale);
                if(length<w-.0001f){
                    fit.localPosition+=Vector3.forward*((w-length)*.5f);
                    foreach(var filter in fit.GetComponentsInChildren<MeshFilter>(true))
                        if(filter.sharedMesh)Trim(filter,holder,length*.5f);
                }
            }
            foreach(var c in holder.GetComponentsInChildren<Collider>(true)){c.enabled=false;if(Application.isPlaying)Destroy(c);else DestroyImmediate(c);}
        }
    }

    static void Trim(MeshFilter filter,Transform holder,float limit)
    {
        var source=filter.sharedMesh;
        if(!source.isReadable){Debug.LogError("地毯末段裁切需要开启 Read/Write",source);filter.gameObject.SetActive(false);return;}
        var m=holder.worldToLocalMatrix*filter.transform.localToWorldMatrix;
        var v=source.vertices;var uv=source.uv;var normals=source.normals;
        var points=new List<Vector3>();var coords=new List<Vector2>();var ns=new List<Vector3>();
        var mesh=new Mesh{name="地毯末段",indexFormat=source.indexFormat};
        var groups=new List<int[]>();
        for(int sub=0;sub<source.subMeshCount;sub++){
            var ids=source.GetTriangles(sub);var tris=new List<int>();
            for(int i=0;i<ids.Length;i+=3){
                int first=points.Count;
                for(int j=0;j<3;j++){
                    int a=ids[i+j],b=ids[i+(j+1)%3];
                    float da=m.MultiplyPoint3x4(v[a]).z-limit,db=m.MultiplyPoint3x4(v[b]).z-limit;
                    void Add(float t){
                        points.Add(Vector3.Lerp(v[a],v[b],t));
                        if(uv.Length==v.Length)coords.Add(Vector2.Lerp(uv[a],uv[b],t));
                        if(normals.Length==v.Length)ns.Add(Vector3.Lerp(normals[a],normals[b],t).normalized);
                    }
                    if(da<=0)Add(0);
                    if(da*db<0)Add(da/(da-db));
                }
                for(int k=first+2;k<points.Count;k++){tris.Add(first);tris.Add(k-1);tris.Add(k);}
            }
            groups.Add(tris.ToArray());
        }
        mesh.SetVertices(points);mesh.SetUVs(0,coords);mesh.subMeshCount=groups.Count;
        for(int i=0;i<groups.Count;i++)mesh.SetTriangles(groups[i],i);
        if(ns.Count>0)mesh.SetNormals(ns);else mesh.RecalculateNormals();
        if(coords.Count>0)mesh.RecalculateTangents();
        filter.sharedMesh=mesh;
        filter.gameObject.AddComponent<CarpetTrimOwner>().owned=mesh;
    }
}