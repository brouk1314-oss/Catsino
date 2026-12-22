using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Trim the last module instead of stretching its model or UV pattern.
[ExecuteAlways]
public sealed class CasinoCorridorMeshTrim : MonoBehaviour
{
    [SerializeField] List<Mesh> generated=new List<Mesh>();
    struct Vertex
    {
        public Vector3 p,n; public Vector4 tangent; public Vector2 uv,uv2; public Color color;
        public static Vertex Lerp(Vertex a,Vertex b,float t)=>new Vertex {p=Vector3.LerpUnclamped(a.p,b.p,t),n=Vector3.LerpUnclamped(a.n,b.n,t).normalized,tangent=Vector4.LerpUnclamped(a.tangent,b.tangent,t),uv=Vector2.LerpUnclamped(a.uv,b.uv,t),uv2=Vector2.LerpUnclamped(a.uv2,b.uv2,t),color=Color.LerpUnclamped(a.color,b.color,t)};
    }
    public static void Apply(Transform root,float minZ,float maxZ)
    {
        var owner=root.gameObject.AddComponent<CasinoCorridorMeshTrim>();
        var replacements=new Dictionary<MeshFilter,Mesh>();
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if(!filter.sharedMesh)continue;
            var mesh=owner.Trim(filter.sharedMesh,root.worldToLocalMatrix*filter.transform.localToWorldMatrix,minZ,maxZ);
            replacements[filter]=mesh;filter.sharedMesh=mesh;
        }
        foreach(var collider in root.GetComponentsInChildren<Collider>())
        {
            if(collider is MeshCollider mc&&mc.sharedMesh)
            {
                var filter=mc.GetComponent<MeshFilter>();
                if(filter&&replacements.TryGetValue(filter,out var replacement))mc.sharedMesh=replacement;
                else mc.sharedMesh=owner.Trim(mc.sharedMesh,root.worldToLocalMatrix*mc.transform.localToWorldMatrix,minZ,maxZ);
                if(mc.sharedMesh.vertexCount==0)mc.enabled=false;
            }
            else if(collider is BoxCollider box)
            {
                var m=root.worldToLocalMatrix*box.transform.localToWorldMatrix;
                var coeff=new Vector3(m.m20,m.m21,m.m22);int axis=Mathf.Abs(coeff.x)>Mathf.Abs(coeff.y)?0:1;
                if(Mathf.Abs(coeff.z)>Mathf.Abs(coeff[axis]))axis=2;
                if(Mathf.Abs(coeff[(axis+1)%3])>.0001f||Mathf.Abs(coeff[(axis+2)%3])>.0001f)continue;
                float lo=(minZ-m.m23)/coeff[axis],hi=(maxZ-m.m23)/coeff[axis];if(lo>hi){float swap=lo;lo=hi;hi=swap;}
                Vector3 center=box.center,size=box.size;lo=Mathf.Max(lo,center[axis]-size[axis]*.5f);hi=Mathf.Min(hi,center[axis]+size[axis]*.5f);
                if(hi<=lo){box.enabled=false;continue;}center[axis]=(lo+hi)*.5f;size[axis]=hi-lo;box.center=center;box.size=size;
            }
        }
    }
    Mesh Trim(Mesh source,Matrix4x4 matrix,float minZ,float maxZ)
    {
        if(!source.isReadable)throw new System.InvalidOperationException(source.name+" 末端裁切需要模型开启 Read/Write。");
        var positions=source.vertices;var normals=source.normals;var tangents=source.tangents;var uv=source.uv;var uv2=source.uv2;var colors=source.colors;
        var p=new List<Vector3>();var n=new List<Vector3>();var t=new List<Vector4>();var u=new List<Vector2>();var u2=new List<Vector2>();var c=new List<Color>();
        var indices=new List<int>[source.subMeshCount];
        Vertex Read(int index)=>new Vertex {p=positions[index],n=normals.Length==positions.Length?normals[index]:Vector3.up,tangent=tangents.Length==positions.Length?tangents[index]:new Vector4(1,0,0,1),uv=uv.Length==positions.Length?uv[index]:Vector2.zero,uv2=uv2.Length==positions.Length?uv2[index]:Vector2.zero,color=colors.Length==positions.Length?colors[index]:Color.white};
        for(int sub=0;sub<source.subMeshCount;sub++)
        {
            indices[sub]=new List<int>();var triangles=source.GetTriangles(sub);
            for(int i=0;i<triangles.Length;i+=3)
            {
                var polygon=new List<Vertex>{Read(triangles[i]),Read(triangles[i+1]),Read(triangles[i+2])};
                polygon=Clip(polygon,matrix,minZ,true);polygon=Clip(polygon,matrix,maxZ,false);if(polygon.Count<3)continue;
                int start=p.Count;foreach(var v in polygon){p.Add(v.p);n.Add(v.n);t.Add(v.tangent);u.Add(v.uv);u2.Add(v.uv2);c.Add(v.color);}
                for(int j=1;j<polygon.Count-1;j++){indices[sub].Add(start);indices[sub].Add(start+j);indices[sub].Add(start+j+1);}
            }
        }
        var mesh=new Mesh{name=source.name+" (corridor end cut)",indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16,hideFlags=HideFlags.DontSave};
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetTangents(t);mesh.SetUVs(0,u);mesh.SetUVs(1,u2);mesh.SetColors(c);mesh.subMeshCount=indices.Length;
        for(int sub=0;sub<indices.Length;sub++)mesh.SetTriangles(indices[sub],sub,false);
        mesh.RecalculateBounds();generated.Add(mesh);return mesh;
    }
    static List<Vertex> Clip(List<Vertex> input,Matrix4x4 matrix,float plane,bool greater)
    {
        var output=new List<Vertex>();if(input.Count==0)return output;
        Vertex a=input[input.Count-1];float za=matrix.MultiplyPoint3x4(a.p).z;bool insideA=greater?za>=plane-.00001f:za<=plane+.00001f;
        foreach(var b in input)
        {
            float zb=matrix.MultiplyPoint3x4(b.p).z;bool insideB=greater?zb>=plane-.00001f:zb<=plane+.00001f;
            if(insideA!=insideB)output.Add(Vertex.Lerp(a,b,Mathf.Clamp01((plane-za)/(zb-za))));
            if(insideB)output.Add(b);a=b;za=zb;insideA=insideB;
        }
        return output;
    }
    void OnDestroy(){foreach(var mesh in generated)if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}
}
