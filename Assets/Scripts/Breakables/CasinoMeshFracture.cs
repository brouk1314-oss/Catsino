using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Builds closed, shallow pieces from the actual visible triangles of a prop.
// Outer faces keep the source mesh UV and material; fresh cut faces use one flat material.
public static class CasinoMeshFracture
{
    struct Vertex
    {
        public Vector3 position, normal;
        public Vector2 uv;
        public Color color;
    }
    struct Triangle
    {
        public Vertex a, b, c;
        public int material;
        public Vector3 Center => (a.position + b.position + c.position) / 3f;
    }
    sealed class Builder
    {
        public readonly List<Vector3> positions = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<Color> colors = new List<Color>();
        public readonly List<int>[] indices;
        public Builder(int materialCount)
        {
            indices = new List<int>[materialCount];
            for (int i = 0; i < materialCount; i++) indices[i] = new List<int>();
        }
        public void Face(Vertex a, Vertex b, Vertex c, int material, Vector3 pivot, bool flat)
        {
            int start = positions.Count;
            Vector3 normal = Vector3.Cross(b.position - a.position, c.position - a.position).normalized;
            positions.Add(a.position - pivot); positions.Add(b.position - pivot); positions.Add(c.position - pivot);
            normals.Add(flat ? normal : a.normal); normals.Add(flat ? normal : b.normal); normals.Add(flat ? normal : c.normal);
            uvs.Add(a.uv); uvs.Add(b.uv); uvs.Add(c.uv);
            colors.Add(a.color); colors.Add(b.color); colors.Add(c.color);
            indices[material].Add(start); indices[material].Add(start + 1); indices[material].Add(start + 2);
        }
        public Mesh Finish()
        {
            var mesh = new Mesh { name = "Fractured Model Piece" };
            if (positions.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(positions); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetColors(colors);
            mesh.subMeshCount = indices.Length;
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i, false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public static List<GameObject> Build(CasinoBreakable source, Bounds bounds, int count, Material interior)
    {
        var triangles = new List<Triangle>();
        var materials = new List<Material>();
        var root = source.visualRoot ? source.visualRoot : source.transform;
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy || !filter.sharedMesh) continue;
            Append(filter.sharedMesh, renderer, filter.transform, triangles, materials);
        }
        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || !renderer.sharedMesh) continue;
            var baked = new Mesh();
            try { renderer.BakeMesh(baked); Append(baked, renderer, renderer.transform, triangles, materials); }
            finally { UnityEngine.Object.Destroy(baked); }
        }
        var pieces = new List<GameObject>();
        if (triangles.Count == 0) return pieces;
        while (triangles.Count < count) triangles = Subdivide(triangles);
        count = Mathf.Min(count, triangles.Count);
        int interiorIndex = materials.Count;
        materials.Add(interior);

        // Farthest triangle centroids are stable seeds and guarantee a visible piece per seed.
        var seedIndices = new int[count];
        var used = new bool[triangles.Count];
        seedIndices[0] = UnityEngine.Random.Range(0, triangles.Count);
        used[seedIndices[0]] = true;
        for (int seed = 1; seed < count; seed++)
        {
            float best = -1f; int chosen = -1;
            for (int i = 0; i < triangles.Count; i++)
            {
                if (used[i]) continue;
                float closest = float.MaxValue;
                for (int j = 0; j < seed; j++)
                    closest = Mathf.Min(closest, (triangles[i].Center - triangles[seedIndices[j]].Center).sqrMagnitude);
                if (closest > best) { best = closest; chosen = i; }
            }
            seedIndices[seed] = chosen;
            used[chosen] = true;
        }
        float variation = Mathf.Clamp01(source.fragmentSizeVariation);
        var seedWeights = new float[count];
        for (int i = 0; i < count; i++)
            seedWeights[i] = Mathf.Lerp(1f, UnityEngine.Random.Range(.35f, 1.65f), variation);
        var groups = new List<Triangle>[count];
        for (int i = 0; i < count; i++) groups[i] = new List<Triangle>();
        for (int i = 0; i < triangles.Count; i++)
        {
            int region = 0;
            float nearest = float.MaxValue;
            for (int j = 0; j < count; j++)
            {
                float weight = seedWeights[j];
                float distance = (triangles[i].Center - triangles[seedIndices[j]].Center).sqrMagnitude / (weight * weight);
                if (distance < nearest) { nearest = distance; region = j; }
            }
            for (int j = 0; j < count; j++) if (seedIndices[j] == i) { region = j; break; }
            groups[region].Add(triangles[i]);
        }

        float minExtent = Mathf.Min(bounds.size.x, Mathf.Min(bounds.size.y, bounds.size.z));
        float depth = Mathf.Clamp(minExtent * .14f, .025f, .55f);
        for (int i = 0; i < count; i++)
        {
            if (groups[i].Count == 0) continue;
            Vector3 pivot = Vector3.zero;
            foreach (var tri in groups[i]) pivot += tri.Center;
            pivot /= groups[i].Count;
            var builder = new Builder(materials.Count);
            foreach (var tri in groups[i])
            {
                var a = tri.a; var b = tri.b; var c = tri.c;
                var normal = Vector3.Cross(b.position - a.position, c.position - a.position).normalized;
                var inward = (bounds.center - tri.Center).normalized;
                if (inward.sqrMagnitude < .01f || Vector3.Dot(inward, normal) > -.1f) inward = -normal;
                inward *= depth;
                var ai = a; ai.position += inward;
                var bi = b; bi.position += inward;
                var ci = c; ci.position += inward;
                builder.Face(a,b,c,tri.material,pivot,false);
                builder.Face(ai,ci,bi,interiorIndex,pivot,true);
                builder.Face(a,ai,bi,interiorIndex,pivot,true);
                builder.Face(a,bi,b,interiorIndex,pivot,true);
                builder.Face(b,bi,ci,interiorIndex,pivot,true);
                builder.Face(b,ci,c,interiorIndex,pivot,true);
                builder.Face(c,ci,ai,interiorIndex,pivot,true);
                builder.Face(c,ai,a,interiorIndex,pivot,true);
            }
            var go = new GameObject("Model Fragment " + (i + 1));
            go.transform.SetParent(source.transform.parent, true);
            go.transform.position = pivot;
            go.AddComponent<MeshFilter>().sharedMesh = builder.Finish();
            go.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            pieces.Add(go);
        }
        return pieces;
    }


    static Vertex Midpoint(Vertex a, Vertex b)
    {
        return new Vertex
        {
            position = (a.position + b.position) * .5f,
            normal = (a.normal + b.normal).normalized,
            uv = (a.uv + b.uv) * .5f,
            color = Color.Lerp(a.color, b.color, .5f)
        };
    }

    static List<Triangle> Subdivide(List<Triangle> input)
    {
        var result = new List<Triangle>(input.Count * 4);
        foreach (var tri in input)
        {
            Vertex ab = Midpoint(tri.a, tri.b);
            Vertex bc = Midpoint(tri.b, tri.c);
            Vertex ca = Midpoint(tri.c, tri.a);
            result.Add(new Triangle { a = tri.a, b = ab, c = ca, material = tri.material });
            result.Add(new Triangle { a = ab, b = tri.b, c = bc, material = tri.material });
            result.Add(new Triangle { a = ca, b = bc, c = tri.c, material = tri.material });
            result.Add(new Triangle { a = ab, b = bc, c = ca, material = tri.material });
        }
        return result;
    }

    static void Append(Mesh mesh, Renderer renderer, Transform source,
        List<Triangle> output, List<Material> materials)
    {
        using (var array = Mesh.AcquireReadOnlyMeshData(mesh))
        {
            var data = array[0];
            var streams = new Dictionary<int,byte[]>();
            var vertices = new Vertex[data.vertexCount];
            bool hasNormal = data.HasVertexAttribute(VertexAttribute.Normal);
            bool hasUv = data.HasVertexAttribute(VertexAttribute.TexCoord0);
            bool hasColor = data.HasVertexAttribute(VertexAttribute.Color);
            Matrix4x4 normalMatrix = source.localToWorldMatrix.inverse.transpose;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i].position = source.TransformPoint(Read3(data, streams, VertexAttribute.Position, i));
                vertices[i].normal = hasNormal ?
                    normalMatrix.MultiplyVector(Read3(data, streams, VertexAttribute.Normal, i)).normalized : Vector3.zero;
                if (hasUv) vertices[i].uv = Read2(data, streams, VertexAttribute.TexCoord0, i);
                vertices[i].color = hasColor ? ReadColor(data, streams, i) : Color.white;
            }
            byte[] raw = data.GetIndexData<byte>().ToArray();
            int indexBytes = data.indexFormat == IndexFormat.UInt16 ? 2 : 4;
            var sourceMaterials = renderer.sharedMaterials;
            for (int submesh = 0; submesh < data.subMeshCount; submesh++)
            {
                var desc = data.GetSubMesh(submesh);
                if (desc.topology != MeshTopology.Triangles) continue;
                Material material = sourceMaterials.Length > submesh ? sourceMaterials[submesh] : renderer.sharedMaterial;
                int materialIndex = materials.IndexOf(material);
                if (materialIndex < 0) { materialIndex = materials.Count; materials.Add(material); }
                for (int j = 0; j + 2 < desc.indexCount; j += 3)
                {
                    int a = Index(raw, (desc.indexStart+j)*indexBytes, indexBytes) + desc.baseVertex;
                    int b = Index(raw, (desc.indexStart+j+1)*indexBytes, indexBytes) + desc.baseVertex;
                    int c = Index(raw, (desc.indexStart+j+2)*indexBytes, indexBytes) + desc.baseVertex;
                    if (a < 0 || b < 0 || c < 0 || a >= vertices.Length || b >= vertices.Length || c >= vertices.Length) continue;
                    var tri = new Triangle { a=vertices[a], b=vertices[b], c=vertices[c], material=materialIndex };
                    if (!hasNormal)
                    {
                        var n = Vector3.Cross(tri.b.position-tri.a.position,tri.c.position-tri.a.position).normalized;
                        tri.a.normal=tri.b.normal=tri.c.normal=n;
                    }
                    output.Add(tri);
                }
            }
        }
    }

    static int Index(byte[] raw, int offset, int bytes)
    {
        return bytes == 2 ? BitConverter.ToUInt16(raw,offset) : (int)BitConverter.ToUInt32(raw,offset);
    }

    static byte[] Stream(Mesh.MeshData data, Dictionary<int,byte[]> cache, VertexAttribute attribute)
    {
        int stream = data.GetVertexAttributeStream(attribute);
        if (!cache.TryGetValue(stream,out var raw))
        {
            raw = data.GetVertexData<byte>(stream).ToArray();
            cache[stream] = raw;
        }
        return raw;
    }

    static Vector3 Read3(Mesh.MeshData data, Dictionary<int,byte[]> cache, VertexAttribute attribute, int index)
    {
        int stream = data.GetVertexAttributeStream(attribute);
        int offset = index * data.GetVertexBufferStride(stream) + data.GetVertexAttributeOffset(attribute);
        var raw = Stream(data,cache,attribute);
        var format = data.GetVertexAttributeFormat(attribute);
        int step = ComponentBytes(format);
        int dimension = data.GetVertexAttributeDimension(attribute);
        return new Vector3(Read(raw,offset,format),
            dimension > 1 ? Read(raw,offset+step,format) : 0f,
            dimension > 2 ? Read(raw,offset+step*2,format) : 0f);
    }

    static Vector2 Read2(Mesh.MeshData data, Dictionary<int,byte[]> cache, VertexAttribute attribute, int index)
    {
        int stream = data.GetVertexAttributeStream(attribute);
        int offset = index * data.GetVertexBufferStride(stream) + data.GetVertexAttributeOffset(attribute);
        var raw = Stream(data,cache,attribute);
        var format = data.GetVertexAttributeFormat(attribute);
        return new Vector2(Read(raw,offset,format),
            data.GetVertexAttributeDimension(attribute)>1 ? Read(raw,offset+ComponentBytes(format),format) : 0f);
    }

    static Color ReadColor(Mesh.MeshData data, Dictionary<int,byte[]> cache, int index)
    {
        var attribute=VertexAttribute.Color;
        int stream=data.GetVertexAttributeStream(attribute);
        int offset=index*data.GetVertexBufferStride(stream)+data.GetVertexAttributeOffset(attribute);
        var raw=Stream(data,cache,attribute);
        var format=data.GetVertexAttributeFormat(attribute);
        int step=ComponentBytes(format);
        int dimension=data.GetVertexAttributeDimension(attribute);
        return new Color(Read(raw,offset,format),dimension>1?Read(raw,offset+step,format):1f,
            dimension>2?Read(raw,offset+2*step,format):1f,dimension>3?Read(raw,offset+3*step,format):1f);
    }

    static int ComponentBytes(VertexAttributeFormat format)
    {
        return format==VertexAttributeFormat.Float32||format==VertexAttributeFormat.UInt32||
            format==VertexAttributeFormat.SInt32 ? 4 :
            format==VertexAttributeFormat.Float16||format==VertexAttributeFormat.UNorm16||
            format==VertexAttributeFormat.SNorm16||format==VertexAttributeFormat.UInt16||
            format==VertexAttributeFormat.SInt16 ? 2 : 1;
    }

    static float Read(byte[] raw,int offset,VertexAttributeFormat format)
    {
        switch(format)
        {
            case VertexAttributeFormat.Float32:return BitConverter.ToSingle(raw,offset);
            case VertexAttributeFormat.Float16:
                ushort half=BitConverter.ToUInt16(raw,offset);
                float sign=(half&0x8000)!=0?-1f:1f;
                int exponent=(half>>10)&31;int mantissa=half&1023;
                if(exponent==0)return sign*mantissa*Mathf.Pow(2f,-24f);
                if(exponent==31)return sign*65504f;
                return sign*(1f+mantissa/1024f)*Mathf.Pow(2f,exponent-15);
            case VertexAttributeFormat.UNorm8:return raw[offset]/255f;
            case VertexAttributeFormat.SNorm8:return Mathf.Max(-1f,(sbyte)raw[offset]/127f);
            case VertexAttributeFormat.UNorm16:return BitConverter.ToUInt16(raw,offset)/65535f;
            case VertexAttributeFormat.SNorm16:return Mathf.Max(-1f,BitConverter.ToInt16(raw,offset)/32767f);
            case VertexAttributeFormat.UInt8:return raw[offset];
            case VertexAttributeFormat.SInt8:return (sbyte)raw[offset];
            case VertexAttributeFormat.UInt16:return BitConverter.ToUInt16(raw,offset);
            case VertexAttributeFormat.SInt16:return BitConverter.ToInt16(raw,offset);
            case VertexAttributeFormat.UInt32:return BitConverter.ToUInt32(raw,offset);
            case VertexAttributeFormat.SInt32:return BitConverter.ToInt32(raw,offset);
            default:return 0f;
        }
    }
}
