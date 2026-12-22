using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[DisallowMultipleComponent]
[AddComponentMenu("九命猫/生物描边")]
public sealed class CasinoCreatureOutline : MonoBehaviour
{
    const string HullName = "生物描边网格";
    static readonly int CenterId = Shader.PropertyToID("_OutlineCenter");
    static readonly int UseNormalsId = Shader.PropertyToID("_OutlineUseNormals");

    [SerializeField] Material outlineMaterial;

    [SerializeField, Tooltip("可排除眼睛、布扣等细小内部装饰，保留身体外轮廓描边。")]
    Renderer[] excludedRenderers = System.Array.Empty<Renderer>();

    readonly List<(Renderer source, Renderer hull)> hulls = new List<(Renderer, Renderer)>();
    bool dirty;
    int childSignature;
    Color ruleColor;
    float ruleAmount, ruleWidth;
    MaterialPropertyBlock ruleProperties;

    // Instance properties keep room-rule highlights independent of shared materials.
    public void SetRuleHighlight(Color color, float amount, float width = 4)
    {
        ruleColor = color;
        ruleAmount = Mathf.Clamp01(amount);
        ruleWidth = width;
        ApplyRuleHighlight();
    }

    void ApplyRuleHighlight()
    {
        if (ruleProperties == null) ruleProperties = new MaterialPropertyBlock();
        foreach (var (_, hull) in hulls)
        {
            if (!hull || !hull.sharedMaterial) continue;
            hull.GetPropertyBlock(ruleProperties);
            Material material = hull.sharedMaterial;
            ruleProperties.SetColor("_OutlineColor", Color.Lerp(material.GetColor("_OutlineColor"), ruleColor, ruleAmount));
            ruleProperties.SetFloat("_OutlineWidth", Mathf.Lerp(material.GetFloat("_OutlineWidth"), ruleWidth, ruleAmount));
            hull.SetPropertyBlock(ruleProperties);
        }
    }

    void OnEnable() => dirty = true;
    void OnValidate() => dirty = true;
    void OnDisable() => RemoveHulls();

    void OnTransformChildrenChanged()
    {
        int signature = 0;
        foreach (Transform child in transform)
            if (child.name != HullName) signature = unchecked(signature * 31 + child.GetInstanceID());
        if (signature != childSignature) dirty = true;
        childSignature = signature;
    }

    void LateUpdate()
    {
        if (dirty) Rebuild();
        foreach (var (source, hull) in hulls)
        {
            if (!source || !hull) continue;
            hull.enabled = source.enabled && !source.forceRenderingOff && source.shadowCastingMode != ShadowCastingMode.ShadowsOnly;
            if (hull.enabled && source is SkinnedMeshRenderer skin && skin.sharedMesh && hull is SkinnedMeshRenderer outlineSkin)
                for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++)
                    outlineSkin.SetBlendShapeWeight(i, skin.GetBlendShapeWeight(i));
        }
    }

    void Rebuild()
    {
        RemoveHulls();
        if ((GymSilhouette.IsPlayer(transform) || GetComponentInParent<CasinoGachaMachine>()) && GymSilhouette.SharedInk)
        {
            dirty = false;
            return;
        }
        Material material = outlineMaterial ? outlineMaterial : Resources.Load<Material>("CasinoCreatureOutline");
        if (material)
        {
            foreach (MeshRenderer source in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (source.name == HullName || IsExcluded(source) || !source.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh) continue;
                GameObject hull = CreateHull(source);
                hull.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                Bind(source, hull.AddComponent<MeshRenderer>(), filter.sharedMesh, material, false);
            }
            foreach (SkinnedMeshRenderer source in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (source.name == HullName || IsExcluded(source) || !source.sharedMesh) continue;
                var hull = CreateHull(source).AddComponent<SkinnedMeshRenderer>();
                hull.sharedMesh = source.sharedMesh;
                hull.rootBone = source.rootBone;
                hull.bones = source.bones;
                hull.quality = source.quality;
                hull.localBounds = source.localBounds;
                hull.updateWhenOffscreen = source.updateWhenOffscreen;
                Bind(source, hull, source.sharedMesh, material, true);
            }
        }
        dirty = false;
        ApplyRuleHighlight();
    }

    bool IsExcluded(Renderer source) => excludedRenderers != null && System.Array.IndexOf(excludedRenderers, source) >= 0;

    static GameObject CreateHull(Renderer source)
    {
        var hull = new GameObject(HullName)
        {
            hideFlags = HideFlags.HideAndDontSave,
            layer = source.gameObject.layer
        };
        hull.transform.SetParent(source.transform, false);
        return hull;
    }

    void Bind(Renderer source, Renderer hull, Mesh mesh, Material material, bool useNormals)
    {
        var materials = new Material[mesh.subMeshCount];
        for (int i = 0; i < materials.Length; i++) materials[i] = material;
        hull.sharedMaterials = materials;
        hull.shadowCastingMode = ShadowCastingMode.Off;
        hull.receiveShadows = false;
        hull.lightProbeUsage = LightProbeUsage.Off;
        hull.reflectionProbeUsage = ReflectionProbeUsage.Off;
        var properties = new MaterialPropertyBlock();
        properties.SetVector(CenterId, mesh.bounds.center);
        properties.SetFloat(UseNormalsId, useNormals ? 1f : 0f);
        hull.SetPropertyBlock(properties);
        hulls.Add((source, hull));
    }

    void RemoveHulls()
    {
        foreach (var (_, hull) in hulls)
        {
            if (!hull) continue;
            hull.enabled = false;
            if (Application.IsPlaying(gameObject)) Destroy(hull.gameObject);
            else DestroyImmediate(hull.gameObject);
        }
        hulls.Clear();
    }
}
