using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class CasinoPrototype
{
    static readonly Color RuleBlue = new Color(.12f, .42f, 1f);
    readonly List<Material> ruleMaterials = new List<Material>();
    readonly List<GameObject> ruleObjects = new List<GameObject>();
    readonly List<(Renderer renderer, int slot, MaterialPropertyBlock original)> rageEyes =
        new List<(Renderer, int, MaterialPropertyBlock)>();
    MaterialPropertyBlock eyeTint;
    CasinoCreatureOutline rulePlayerOutline;
    readonly Dictionary<Transform, (CasinoCreatureOutline outline, bool added)> ruleWeaponOutlines =
        new Dictionary<Transform, (CasinoCreatureOutline, bool)>();
    Transform ruleShield, summonVisual;
    LineRenderer summonRing, fireRing;
    ParticleSystem fireParticles, summonParticles;
    TrailRenderer dashRuleTrail, rageRuleTrail;
    Material shieldRuleMaterial, summonRuleMaterial, fireRuleMaterial;
    float stillGlow;
    Vector3 ruleLastPosition;
    bool eyesRed;

    Material RuleMaterial(Color color, float mode = 0)
    {
        Material template = Resources.Load<Material>("CasinoRuleGlow");
        if (!template) return null;
        var material = new Material(template) { name = "房间规则 · 发光" };
        material.SetColor("_Tint", color);
        material.SetFloat("_Mode", mode);
        ruleMaterials.Add(material);
        return material;
    }

    Transform RuleRoot(string title, Transform parent, Vector3 localPosition)
    {
        var root = new GameObject(title).transform;
        ruleObjects.Add(root.gameObject);
        root.SetParent(parent, false);
        root.localPosition = localPosition;
        return root;
    }

    LineRenderer RuleRing(Transform parent, float radius, Material material, float width = .055f)
    {
        var line = RuleRoot("发光圆环", parent, Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 80;
        line.widthMultiplier = width;
        line.sharedMaterial = material;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2 / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
        }
        return line;
    }

    ParticleSystem RuleParticles(Transform parent, Material material, Color color, float radius,
        float rate, float speed, float size, float lifetime)
    {
        var particles = RuleRoot("规则粒子", parent, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.maxParticles = 160;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .55f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .45f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.rateOverTime = rate;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        shape.rotation = new Vector3(-90, 0, 0);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.y = speed;
        var fade = particles.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(color, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .15f), new GradientAlphaKey(0, 1) });
        fade.color = gradient;
        var scale = particles.sizeOverLifetime;
        scale.enabled = true;
        scale.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        particles.Play();
        return particles;
    }

    TrailRenderer RuleTrail(Color color, float width, float duration)
    {
        var trail = RuleRoot("规则移动拖尾", cat, Vector3.up * .5f).gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = RuleMaterial(color * 1.8f);
        trail.time = duration;
        trail.minVertexDistance = .045f;
        trail.widthCurve = AnimationCurve.Linear(0, width, 1, 0);
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0);
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.emitting = false;
        return trail;
    }

    void InitializeRuleVisuals()
    {
        ruleLastPosition = cat.position;
        if (ActiveRule == 1)
            rulePlayerOutline = playerHitFeedback.GetComponentInChildren<CasinoCreatureOutline>(true);
        if (ActiveRule == 2) dashRuleTrail = RuleTrail(Gold, .65f, .22f);
        if (ActiveRule == 3)
        {
            ruleShield = Shape(PrimitiveType.Sphere, "房间规则 · 淡蓝护盾", Vector3.zero, Vector3.one, Color.white, cat);
            ruleObjects.Add(ruleShield.gameObject);
            ruleShield.localPosition = Vector3.up * .6f;
            shieldRuleMaterial = RuleMaterial(new Color(.25f, .7f, 1, .35f), 2);
            ruleShield.GetComponent<Renderer>().sharedMaterial = shieldRuleMaterial;
            ruleShield.gameObject.SetActive(false);
        }
        if (ActiveRule == 4)
        {
            summonVisual = RuleRoot("房间规则 · 蓝色召唤阵", actors, Sigil + Vector3.up * .05f);
            sigil = summonVisual;
            if (!AddVisual(VisualSource("召唤阵", art ? art.summoningCircle : null), summonVisual))
            {
                summonRuleMaterial = RuleMaterial(RuleBlue * 2);
                summonRing = RuleRing(summonVisual, 1.15f, summonRuleMaterial);
                RuleRing(summonVisual, .88f, summonRuleMaterial, .025f);
                for (int i = 0; i < 6; i++)
                {
                    var mark = RuleRoot("召唤符文", summonVisual, Vector3.zero);
                    mark.localRotation = Quaternion.Euler(0, i * 60, 0);
                    var line = mark.gameObject.AddComponent<LineRenderer>();
                    line.useWorldSpace = false;
                    line.sharedMaterial = summonRuleMaterial;
                    line.widthMultiplier = .045f;
                    line.positionCount = 3;
                    line.SetPositions(new[] { new Vector3(-.11f, 0, .95f), new Vector3(0, 0, 1.09f), new Vector3(.11f, 0, .95f) });
                }
                summonParticles = RuleParticles(summonVisual, RuleMaterial(RuleBlue, 1), RuleBlue, 1.05f, 14, .3f, .09f, .8f);
            }
        }
        if (ActiveRule == 5)
        {
            rageRuleTrail = RuleTrail(new Color(1, .08f, .04f), .55f, .3f);
            CacheRageEyes();
        }
    }

    void CreateFireVisuals()
    {
        // Disc geometry is scaled; use an unscaled child frame for world-size particles/rings.
        var root = RuleRoot("房间规则 · 火焰", fireArea, Vector3.zero);
        Vector3 scale = fireArea.lossyScale;
        root.localScale = new Vector3(1 / scale.x, 1 / scale.y, 1 / scale.z);
        root.position = fireArea.position + Vector3.up * .05f;
        fireRuleMaterial = GetFireRuleMaterial();
        fireArea.GetComponent<Renderer>().sharedMaterial = fireRuleMaterial;
        fireRing = RuleRing(root, runSettings.fireRadius, fireRuleMaterial, .09f);
        fireParticles = RuleParticles(root, GetFireParticleMaterial(), new Color(1, .32f, .015f),
            runSettings.fireRadius * .9f, 55, .7f, .65f, .8f);
        var main = fireParticles.main;
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(.3f, .55f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(.65f, 1.15f);
        main.startSizeZ = 1;
        fireParticles.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.VerticalBillboard;
        fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    Material fireParticleMaterial;
    Material GetFireRuleMaterial() => fireRuleMaterial ? fireRuleMaterial :
        fireRuleMaterial = RuleMaterial(new Color(1, .35f, .025f, .35f));
    Material GetFireParticleMaterial() => fireParticleMaterial ? fireParticleMaterial :
        fireParticleMaterial = RuleMaterial(new Color(3, 2, .5f), 3);

    Material dashParticleMaterial;
    void DashRuleImpact(Enemy enemy, Vector3 heading)
    {
        Vector3 direction = heading.sqrMagnitude > .00001f ? heading.normalized : cat.forward;
        // Preserve hit feedback but give this rule a clearly visible shove.
        enemy.pushVelocity = direction * 9;
        enemy.pushUntil = Time.time + .18f;
        if (!dashParticleMaterial) dashParticleMaterial = RuleMaterial(Gold * 2, 1);
        var root = RuleRoot("穿透冲刺 · 金色撞击", actors, enemy.body.position + Vector3.up * .45f);
        var sparks = RuleParticles(root, dashParticleMaterial, Gold, .25f, 0, 2.5f, .14f, .35f);
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        sparks.Emit(22);
        Destroy(root.gameObject, .65f);
    }

    void CacheRageEyes()
    {
        foreach (Renderer renderer in playerHitFeedback.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "生物描边网格") continue;
            Material[] slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                string id = (renderer.name + " " + (slots[i] ? slots[i].name : "")).ToLowerInvariant();
                if (!id.Contains("eye") && !id.Contains("glass") && !id.Contains("眼") && !id.Contains("镜片")) continue;
                var original = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(original, i);
                rageEyes.Add((renderer, i, original));
            }
        }
    }

    void SetRageEyes(bool active)
    {
        if (!active && !eyesRed) return;
        if (eyeTint == null) eyeTint = new MaterialPropertyBlock();
        eyesRed = active;
        foreach (var (renderer, index, original) in rageEyes)
        {
            if (!renderer) continue;
            if (!active) { renderer.SetPropertyBlock(original, index); continue; }
            renderer.GetPropertyBlock(eyeTint, index);
            eyeTint.SetColor("_BaseColor", new Color(1, .025f, .015f));
            eyeTint.SetColor("_Color", new Color(1, .025f, .015f));
            eyeTint.SetColor("_EmissionColor", new Color(3, .02f, .01f));
            renderer.SetPropertyBlock(eyeTint, index);
        }
    }

    void UpdateRuleVisuals()
    {
        if (!cat) return;
        bool fighting = phase == Phase.Fight;
        float dt = Time.deltaTime;
        bool moving = (cat.position - ruleLastPosition).sqrMagnitude > .000001f;
        ruleLastPosition = cat.position;
        float target = fighting && ActiveRule == 1 && dashLeft <= 0 && !moving
            ? Mathf.Clamp01(stillTime * runSettings.stillDamagePerSecond / Mathf.Max(.001f, runSettings.stillDamageLimit)) : 0;
        stillGlow = Mathf.MoveTowards(stillGlow, target, dt * (target < stillGlow ? 8 : 2));
        if (rulePlayerOutline) rulePlayerOutline.SetRuleHighlight(Color.white * 2.5f, stillGlow, 4.5f);
        if (playerHitFeedback) playerHitFeedback.SetRuleShake(stillGlow * .018f);
        if (dashRuleTrail) dashRuleTrail.emitting = fighting && ActiveRule == 2 && dashLeft > 0;
        if (ruleShield)
        {
            ruleShield.gameObject.SetActive(fighting && ActiveRule == 3 && shield);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 2.8f);
            ruleShield.localScale = Vector3.one * (1.85f + pulse * .055f);
            shieldRuleMaterial.SetColor("_Tint", new Color(.3f, .72f, 1, .3f + pulse * .14f));
        }
        if (summonVisual)
        {
            summonVisual.gameObject.SetActive(fighting && ActiveRule == 4 && !helper);
            if (summonRuleMaterial) summonRuleMaterial.SetColor("_Tint", RuleBlue * (1.5f + .8f * Mathf.Sin(Time.time * 7)));
            summonVisual.localRotation = Quaternion.Euler(0, Time.time * 15, 0);
        }
        if (fireArea && fireRing)
        {
            bool burning = fighting && Time.time >= fireStartsAt && Time.time < fireEndsAt;
            fireRing.widthMultiplier = burning ? .12f : .065f + Mathf.Sin(Time.time * 16) * .02f;
            fireRuleMaterial.SetColor("_Tint", burning ? new Color(1.8f, .22f, .015f, .65f) : new Color(1, .5f, .04f, .35f));
            if (burning && !fireParticles.isPlaying) fireParticles.Play();
            if (!burning && fireParticles.isPlaying) fireParticles.Stop();
        }
        bool raging = RuleRaging;
        SetRageEyes(raging);
        if (rageRuleTrail) rageRuleTrail.emitting = raging && moving;
        if (ActiveRule == 5)
        {
            HighlightRuleWeapon(heldModel, raging);
            foreach (Weapon weapon in bag)
            {
                HighlightRuleWeapon(weapon.orbit, raging);
                foreach (Transform orbit in weapon.extraOrbits) HighlightRuleWeapon(orbit, raging);
            }
        }
    }

    void HighlightRuleWeapon(Transform root, bool raging)
    {
        if (!root) return;
        if (!ruleWeaponOutlines.TryGetValue(root, out var entry))
        {
            var outline = root.GetComponent<CasinoCreatureOutline>();
            bool added = !outline;
            if (added) outline = root.gameObject.AddComponent<CasinoCreatureOutline>();
            entry = (outline, added);
            ruleWeaponOutlines.Add(root, entry);
        }
        if (entry.added) entry.outline.enabled = raging;
        entry.outline.SetRuleHighlight(new Color(3, .025f, .015f), raging ? 1 : 0, 4);
    }

    void ClearRuleVisuals()
    {
        if (rulePlayerOutline) rulePlayerOutline.SetRuleHighlight(Color.white, 0);
        if (playerHitFeedback) playerHitFeedback.SetRuleShake(0);
        foreach (var obj in ruleObjects) if (obj) { obj.SetActive(false); Destroy(obj); }
        ruleObjects.Clear();
        SetRageEyes(false);
        rageEyes.Clear();
        foreach (Material material in ruleMaterials) if (material) Destroy(material);
        ruleMaterials.Clear();
        ruleWeaponOutlines.Clear();
        rulePlayerOutline = null;
        ruleShield = summonVisual = null;
        summonRing = fireRing = null;
        fireParticles = summonParticles = null;
        dashRuleTrail = rageRuleTrail = null;
        shieldRuleMaterial = summonRuleMaterial = fireRuleMaterial = fireParticleMaterial = dashParticleMaterial = null;
        stillGlow = 0;
    }
}
