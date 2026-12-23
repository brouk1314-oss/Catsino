using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
[AddComponentMenu("九命猫/CasinoBreakable 可击碎物件")]
public sealed class CasinoBreakable : MonoBehaviour
{
    [Header("击打设置")]
    [Range(1,5)] public int hitsToBreak=1;
    public int HitCount {get; private set;}
    static readonly System.Collections.Generic.HashSet<CasinoBreakable> Seen=new();
    static Material crackMaterial;
    static Texture2D[] crackStages;
    sealed class CrackMark { public Vector3 localPoint, localNormal; public float radius; public readonly MaterialPropertyBlock properties = new MaterialPropertyBlock(); }
    readonly System.Collections.Generic.List<CrackMark> cracks = new();
    MeshFilter[] surfaces;
    float nextRecoveryTime;
    Vector3 shakeOffset;
    Coroutine shake;

    void StopShake(){
        if(shake!=null)StopCoroutine(shake);
        transform.localPosition-=shakeOffset;
        shakeOffset=Vector3.zero;
        shake=null;
    }
    void OnDisable()=>StopShake();
    System.Collections.IEnumerator Shake(Vector3 direction){
        var axis=transform.parent?transform.parent.InverseTransformVector(direction):direction;
        for(float t=0;t<.16f;t+=Time.deltaTime){
            var delta=axis*(.045f*Mathf.Sin(120*t)*(1-t/.16f));
            transform.localPosition+=delta-shakeOffset;
            shakeOffset=delta;
            yield return null;
        }
        transform.localPosition-=shakeOffset;
        shakeOffset=Vector3.zero;
        shake=null;
    }
    void Update(){
        if(HitCount==0||IsBroken||Time.time<nextRecoveryTime)return;
        HitCount--;
        for(int i=0;i<6&&cracks.Count>0;i++)cracks.RemoveAt(cracks.Count-1);
        if(HitCount>0)UpdateCrackStage(Mathf.Clamp(Mathf.CeilToInt(5f*HitCount/Mathf.Clamp(hitsToBreak,1,5)),1,5));
        else cracks.Clear();
        nextRecoveryTime+=1f;
    }
    void LateUpdate(){
        if(cracks.Count==0||!crackMaterial||surfaces==null)return;
        foreach(var mark in cracks){
            Vector3 normal=transform.TransformDirection(mark.localNormal).normalized;
            Vector3 tangent=Vector3.Cross(Mathf.Abs(normal.y)>.85f?Vector3.forward:Vector3.up,normal).normalized;
            Vector3 bitangent=Vector3.Cross(normal,tangent).normalized;
            mark.properties.SetVector("_HitPoint",transform.TransformPoint(mark.localPoint));
            mark.properties.SetVector("_HitNormal",normal);
            mark.properties.SetVector("_HitTangent",tangent);
            mark.properties.SetVector("_HitBitangent",bitangent);
            foreach(var f in surfaces){
                if(!f||!f.sharedMesh||!f.TryGetComponent<MeshRenderer>(out var r)||!r.enabled||!r.gameObject.activeInHierarchy)continue;
                var rp=new RenderParams(crackMaterial){matProps=mark.properties,layer=f.gameObject.layer,shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off};
                for(int j=0;j<f.sharedMesh.subMeshCount;j++)Graphics.RenderMesh(rp,f.sharedMesh,j,f.transform.localToWorldMatrix);
            }
        }
    }
    [Header("破碎效果")]
    [Range(.25f, 4f)] public float severity = 1f;
    [Min(0f)] public float fragmentsPerSquareUnit = .8f;
    [Min(2)] public int minimumFragments = 2;
    [Range(2,72)] public int maximumFragments = 72;
    [Range(0f,1f)] public float fragmentSizeVariation = .65f;
    [Min(0f)] public float fragmentSpawnGap = .1f;
    [Min(0f)] public float directionalSpeed = 5f;
    [Min(0f)] public float scatterSpeed = 2.2f;
    [Min(0f)] public float upwardSpeed = 3f;
    [Min(0f)] public float fragmentMotionSpeedMultiplier = .7f;
    [Min(0f)] public float spinDegreesPerSecond = 320f;
    [Header("碎块材质")]
    public Material[] fragmentMaterials = new Material[0];
    [Min(1f)] public float fragmentTextureZoom = 4f;
    [Range(0f,1f)] public float fragmentTextureRandomOffset = 1f;
    [Range(0f,1f)] public float fragmentTextureRandomOffsetMin = 0f;
    public Vector2 fragmentTextureCenter = new Vector2(.5f,.5f);
    [Range(0f,360f)] public float fragmentTextureDirectionMin = 0f;
    [Range(0f,360f)] public float fragmentTextureDirectionMax = 360f;
    [Min(.1f)] public float fragmentLifetime = 0.5f;
    [FormerlySerializedAs("shrinkTime")]
    [Min(0f)] public float fadeTime = .4f;
    [Range(0f, 1f)] public float bounce = .3f;
    [Header("交互设置")]
    public bool blockMovement = true;

    [Tooltip("碎片现统一生成为立方体；此引用暂不生效，保留供以后使用。")]
    public GameObject fragmentPrefab;
    [Tooltip("可选：外观模型根节点。留空时读取本物件及其子物件。")]
    public Transform visualRoot;

    public Bounds FragmentBounds(Bounds fallback)
    {
        var box = GetComponent<BoxCollider>();
        return box && box.enabled && box.bounds.size.sqrMagnitude > .000001f ? box.bounds : fallback;
    }

    public int FragmentCountFor(Bounds bounds)
    {
        Vector3 size = FragmentBounds(bounds).size;
        float area = 2f * (size.x * size.y + size.y * size.z + size.z * size.x);
        int lower = Mathf.Clamp(minimumFragments, 2, 72);
        int upper = Mathf.Clamp(maximumFragments, lower, 72);
        return Mathf.Clamp(Mathf.RoundToInt(area * Mathf.Max(0f, fragmentsPerSquareUnit)), lower, upper);
    }

    public bool IsBroken { get; private set; }
    static readonly Collider[] Nearby = new Collider[256];

void Reset()
    {
#if UNITY_EDITOR
        var preset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/CasinoBreakableDefaults.prefab");
        var saved = preset ? preset.GetComponent<CasinoBreakable>() : null;
        if (saved)
        {
            var fields = typeof(CasinoBreakable).GetFields(
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
            foreach (var field in fields)
                if (!field.IsStatic && !field.IsInitOnly && field.FieldType.IsValueType &&
                    (field.IsPublic || System.Attribute.IsDefined(field, typeof(SerializeField))))
                    field.SetValue(this, field.GetValue(saved));
        }
#endif
        FitColliderToVisuals();
    }
    public bool CanBeHit(bool hostile) => isActiveAndEnabled && !IsBroken && !hostile;
    public bool Contains(Collider collider) => collider && collider.transform.IsChildOf(transform);

    [ContextMenu("根据外观调整碰撞箱")]
    public void FitColliderToVisuals()
    {
        var obstacle = GetComponent<CasinoObstacle>();
        if (obstacle) { obstacle.FitBox(); return; }
        var box = GetComponent<BoxCollider>();
        if (!box) return;
        var source = visualRoot ? visualRoot : transform;
        bool found = false;
        Bounds local = new Bounds();
        foreach (var renderer in source.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer) continue;
            var bounds = renderer.bounds;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        var p = transform.InverseTransformPoint(bounds.center +
                            Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
                        if (!found) { local = new Bounds(p, Vector3.zero); found = true; }
                        else local.Encapsulate(p);
                    }
        }
        if (found) { box.center = local.center; box.size = Vector3.Max(local.size, Vector3.one * .04f); }
    }

    void AddFixedCrack(int stage){
        var renderers=(visualRoot?visualRoot:transform).GetComponentsInChildren<MeshRenderer>(true);
        if(renderers.Length==0)return;
        Bounds bounds=renderers[0].bounds;
        foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        foreach(var normal in new[]{transform.right,-transform.right,transform.up,-transform.up,transform.forward,-transform.forward}){
            Vector3 n=normal.normalized;
            float extent=Vector3.Dot(bounds.extents,new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z)));
            AddCrack(stage,bounds.center+n*extent,-n);
        }
    }
    void AddCrack(int stage,Vector3 point,Vector3 direction)
    {
        var collider=GetComponent<Collider>();
        var bounds=collider?collider.bounds:new Bounds(transform.position,Vector3.one);
        Vector3 normal=direction.sqrMagnitude>.0001f?-direction.normalized:(point-bounds.center).normalized;
        if(normal.sqrMagnitude<.0001f)normal=transform.forward;
        var mark=new CrackMark{localPoint=transform.InverseTransformPoint(point),localNormal=transform.InverseTransformDirection(normal),radius=Mathf.Clamp(Mathf.Min(bounds.extents.magnitude*.7f,1.25f),.28f,1.25f)};
        mark.properties.SetFloat("_CrackRadius",mark.radius);
        mark.properties.SetFloat("_CrackDepth",.18f);
        cracks.Add(mark);
        UpdateCrackStage(stage);
    }
    void UpdateCrackStage(int stage){
        foreach(var crack in cracks)crack.properties.SetTexture("_CrackTex",crackStages[Mathf.Clamp(stage-1,0,4)]);
    }
    public bool Break(Vector3 hitPoint, Vector3 incomingDirection)
    {
        if (!isActiveAndEnabled || IsBroken) return false;
        StopShake();
        nextRecoveryTime=Time.time+1f;
        if(++HitCount<Mathf.Clamp(hitsToBreak,1,5)){
            if(!crackMaterial)crackMaterial=new Material(Resources.Load<Shader>("BreakableCracks"));
            surfaces??=(visualRoot?visualRoot:transform).GetComponentsInChildren<MeshFilter>(true);
            if(crackStages==null){crackStages=new Texture2D[5];for(int j=0;j<5;j++)crackStages[j]=Resources.Load<Texture2D>("CrackStages/Crack_"+(j+1));}
            int stage=Mathf.Clamp(Mathf.CeilToInt(5f*HitCount/Mathf.Clamp(hitsToBreak,1,5)),1,5);
            AddFixedCrack(stage);
            var axis=Vector3.ProjectOnPlane(incomingDirection,Vector3.up);
            shake=StartCoroutine(Shake(axis.sqrMagnitude>.001f?axis.normalized:Vector3.right));
            return false;
        }
        IsBroken = true;
        if(hitsToBreak>1){
            if(!crackMaterial)crackMaterial=new Material(Resources.Load<Shader>("BreakableCracks"));
            if(crackStages==null){crackStages=new Texture2D[5];for(int j=0;j<5;j++)crackStages[j]=Resources.Load<Texture2D>("CrackStages/Crack_"+(j+1));}
            surfaces??=(visualRoot?visualRoot:transform).GetComponentsInChildren<MeshFilter>(true);
            AddFixedCrack(5);
            StartCoroutine(ShatterAfter(hitPoint,incomingDirection));
            return true;
        }
        return Shatter(hitPoint,incomingDirection);
    }
    System.Collections.IEnumerator ShatterAfter(Vector3 point,Vector3 direction){yield return new WaitForSeconds(.12f);Shatter(point,direction);}
    bool Shatter(Vector3 hitPoint,Vector3 incomingDirection){
        var source = visualRoot ? visualRoot : transform;
        bool found = false;
        Bounds bounds = new Bounds(transform.position + Vector3.up * .5f, Vector3.one);
        Material material = null;
        foreach (var renderer in source.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled || renderer is ParticleSystemRenderer || renderer is TrailRenderer ||
                renderer is LineRenderer) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
            if (!material && renderer.sharedMaterial) material = renderer.sharedMaterial;
        }
        bounds = FragmentBounds(bounds);
        var direction = incomingDirection;
        direction.y = 0f;
        if (direction.sqrMagnitude < .001f) direction = bounds.center - hitPoint;
        direction.y = 0f;
        if (direction.sqrMagnitude < .001f) direction = transform.forward;
        direction.Normalize();

        var debrisObject = new GameObject(name + " - 碎块");
        debrisObject.transform.position = Vector3.zero;
        if (transform.parent) debrisObject.transform.SetParent(transform.parent, true);
        var debris = debrisObject.AddComponent<CasinoBreakableFragments>();
        debris.Create(this, bounds, material, direction);

        foreach (var collider in GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
        Destroy(gameObject);
        return true;
    }

    public static int HitArc(Vector3 origin, Vector3 forward, float reach, bool radial)
    {
        Seen.Clear();
        int count = Physics.OverlapSphereNonAlloc(origin + Vector3.up * .55f, reach, Nearby,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (count == Nearby.Length)
            return HitCandidates(Physics.OverlapSphere(origin + Vector3.up * .55f, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), origin, forward, reach, radial);
        int broken = 0;
        for (int i = 0; i < count; i++) broken += HitCandidate(Nearby[i], origin, forward, reach, radial);
        return broken;
    }

    static int HitCandidates(Collider[] colliders, Vector3 origin, Vector3 forward, float reach, bool radial)
    {
        int broken = 0;
        foreach (var collider in colliders) broken += HitCandidate(collider, origin, forward, reach, radial);
        return broken;
    }

    static int HitCandidate(Collider collider, Vector3 origin, Vector3 forward, float reach, bool radial)
    {
        if (!collider || !collider.enabled) return 0;
        var prop = collider.GetComponentInParent<CasinoBreakable>();
        if (!prop || !prop.CanBeHit(false) || !prop.Contains(collider)) return 0;
        var closest = collider.ClosestPoint(origin + Vector3.up * .55f);
        Vector3 offset = closest - origin;
        offset.y = 0f;
        if (offset.sqrMagnitude > reach * reach) return 0;
        if (!radial && offset.sqrMagnitude > .01f &&
            Vector3.Dot(offset.normalized, new Vector3(forward.x, 0f, forward.z).normalized) <= .15f) return 0;
        if (offset.sqrMagnitude < .001f) offset = prop.transform.position - origin;
        return Seen.Add(prop) && prop.Break(closest, offset) ? 1 : 0;
    }

    public static int HitArea(Vector3 center, float radius, CasinoBreakable direct=null)
    {
        Seen.Clear();
        int count = Physics.OverlapSphereNonAlloc(center + Vector3.up * .5f, radius, Nearby,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Collider[] hits = count == Nearby.Length
            ? Physics.OverlapSphere(center + Vector3.up * .5f, radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) : Nearby;
        if (hits != Nearby) count = hits.Length;
        int broken = 0;
        for (int i = 0; i < count; i++)
        {
            var collider = hits[i];
            if (!collider || !collider.enabled) continue;
            var prop = collider.GetComponentInParent<CasinoBreakable>();
            if (!prop || !prop.CanBeHit(false) || !prop.Contains(collider)) continue;
            if (prop!=direct && Seen.Add(prop) && prop.Break(collider.ClosestPoint(center), prop.transform.position - center)) broken++;
        }
        return broken;
    }
}
