using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CasinoHitFeedback : MonoBehaviour
{
    sealed class Surface
    {
        public Renderer renderer;
        public Material[] materials;
        public MaterialPropertyBlock properties;
        public MaterialPropertyBlock[] submeshProperties;
    }

    static readonly int HitColor = Shader.PropertyToID("_HitColor");
    readonly List<Surface> surfaces = new List<Surface>();
    Material flashMaterial;
    Vector3 restPosition;
    float startedAt, flashDuration, shakeDuration, shakeDistance;
    bool playing;
    float ruleShake;

    public void SetRuleShake(float amount) => ruleShake = Mathf.Max(0, amount);

    Vector3 RuleOffset() => new Vector3(Mathf.Sin(Time.time * 91), 0, Mathf.Sin(Time.time * 113)) * ruleShake;

    void Awake()
    {
        restPosition = transform.localPosition;
        flashMaterial = Resources.Load<Material>("CasinoHitFlash");
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "生物描边网格" || renderer is ParticleSystemRenderer || renderer is TrailRenderer) continue;
            var surface = new Surface { renderer = renderer };
            surfaces.Add(surface);
        }
    }

    public void Play(Color color, float flashSeconds, float shakeSeconds = 0, float shakeAmount = 0)
    {
        if (!enabled) return;
        if (playing) Restore();
        startedAt = Time.time;
        flashDuration = Mathf.Max(.01f, flashSeconds);
        shakeDuration = Mathf.Max(0, shakeSeconds);
        shakeDistance = Mathf.Max(0, shakeAmount);
        playing = true;
        foreach (Surface surface in surfaces)
        {
            if (!surface.renderer || !flashMaterial) continue;
            surface.materials = surface.renderer.sharedMaterials;
            surface.properties = new MaterialPropertyBlock();
            surface.renderer.GetPropertyBlock(surface.properties);
            surface.submeshProperties = new MaterialPropertyBlock[surface.materials.Length];
            var materialSlots = new Material[surface.materials.Length];
            var tint = new MaterialPropertyBlock();
            tint.SetColor(HitColor, color);
            for (int i = 0; i < materialSlots.Length; i++)
            {
                materialSlots[i] = flashMaterial;
                surface.submeshProperties[i] = new MaterialPropertyBlock();
                surface.renderer.GetPropertyBlock(surface.submeshProperties[i], i);
            }
            surface.renderer.sharedMaterials = materialSlots;
            surface.renderer.SetPropertyBlock(tint);
            for (int i = 0; i < materialSlots.Length; i++) surface.renderer.SetPropertyBlock(tint, i);
        }
    }

    void LateUpdate()
    {
        if (!playing) { transform.localPosition = restPosition + RuleOffset(); return; }
        float age = Time.time - startedAt;
        if (age >= flashDuration) RestoreSurfaces();
        float fade = shakeDuration > 0 ? Mathf.Clamp01(1 - age / shakeDuration) : 0;
        transform.localPosition = restPosition + new Vector3(Mathf.Sin(age * 110), 0, Mathf.Cos(age * 93)) *
            (shakeDistance * fade) + RuleOffset();
        if (age >= Mathf.Max(flashDuration, shakeDuration)) Restore();
    }

    void OnDisable() { if (playing) Restore(); }

    void Restore()
    {
        RestoreSurfaces();
        transform.localPosition = restPosition;
        playing = false;
    }

    void RestoreSurfaces()
    {
        foreach (Surface surface in surfaces)
        {
            if (!surface.renderer || surface.materials == null) continue;
            surface.renderer.sharedMaterials = surface.materials;
            surface.renderer.SetPropertyBlock(surface.properties);
            for (int i = 0; i < surface.submeshProperties.Length; i++)
                surface.renderer.SetPropertyBlock(surface.submeshProperties[i], i);
            surface.materials = null;
        }
    }
}
