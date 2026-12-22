using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class CasinoBreakableFragments : MonoBehaviour
{
    Transform[] pieces;
    Vector3[] velocities;
    Vector3[] angular;
    Material[] fadeMaterials;
    Color[] fadeColors;
    float[] floorOffsets;
    bool[] bounced;
    bool[] settled;
    readonly List<Mesh> ownedMeshes = new List<Mesh>();
    Material ownedInterior;
    readonly List<Material> ownedPatchMaterials = new List<Material>();
    float age, lifetime, fadeTime, bounce, floor;
    static readonly Vector3 Gravity = Vector3.down * 17f;

public void Create(CasinoBreakable source, Bounds bounds, Material sourceMaterial, Vector3 away)
    {
        bounds = source.FragmentBounds(bounds);
        var materialPool = new List<Material>();
        if (source.fragmentMaterials != null)
            foreach (var candidate in source.fragmentMaterials) if (candidate) materialPool.Add(candidate);
        int requested = Mathf.Min(72, Mathf.Max(source.FragmentCountFor(bounds), materialPool.Count));
        float volume = Mathf.Max(.000001f, bounds.size.x * bounds.size.y * bounds.size.z);
        float smallestAxis = Mathf.Min(bounds.size.x, Mathf.Min(bounds.size.y, bounds.size.z));
        float cubeEdge = Mathf.Min(Mathf.Pow(volume / requested, 1f / 3f) * .65f,
            Mathf.Max(.01f, smallestAxis * .8f));
        cubeEdge = Mathf.Max(.01f, cubeEdge);
        float variation = Mathf.Clamp01(source.fragmentSizeVariation) * .8f;

        var objects = new List<GameObject>(requested);
        for (int i = 0; i < requested; i++)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var collider = part.GetComponent<Collider>();
            if (collider) Destroy(collider);
            if (sourceMaterial) part.GetComponent<Renderer>().sharedMaterial = sourceMaterial;
            part.transform.position = bounds.center;
            part.transform.rotation = UnityEngine.Random.rotation;
            part.transform.localScale = Vector3.one * cubeEdge *
                UnityEngine.Random.Range(1f - variation, 1f + variation);

            var renderer = part.GetComponent<Renderer>();
            Bounds visible = renderer.bounds;
            float fitInside = Mathf.Min(1f,
                bounds.size.x * .9f / Mathf.Max(.0001f, visible.size.x),
                bounds.size.y * .9f / Mathf.Max(.0001f, visible.size.y),
                bounds.size.z * .9f / Mathf.Max(.0001f, visible.size.z));
            if (fitInside < 1f)
            {
                part.transform.localScale *= fitInside;
                visible = renderer.bounds;
            }
            Vector3 margin = Vector3.Min(visible.extents, bounds.extents * .9f);
            Vector3 centerOffset = visible.center - part.transform.position;
            part.transform.position = new Vector3(
                UnityEngine.Random.Range(bounds.min.x + margin.x, bounds.max.x - margin.x),
                UnityEngine.Random.Range(bounds.min.y + margin.y, bounds.max.y - margin.y),
                UnityEngine.Random.Range(bounds.min.z + margin.z, bounds.max.z - margin.z)) - centerOffset;
            objects.Add(part);
        }
        SpaceFragments(objects, source.fragmentSpawnGap);

        pieces = new Transform[objects.Count];
        velocities = new Vector3[objects.Count];
        angular = new Vector3[objects.Count];
        fadeMaterials = new Material[objects.Count];
        fadeColors = new Color[objects.Count];
        floorOffsets = new float[objects.Count];
        bounced = new bool[objects.Count];
        settled = new bool[objects.Count];
        lifetime = Mathf.Max(.1f, source.fragmentLifetime);
        fadeTime = Mathf.Clamp(source.fadeTime, 0f, lifetime);
        bounce = source.bounce;
        floor = bounds.min.y;
        for (int i = 0; i < objects.Count; i++)
        {
            var part = objects[i];
            part.name = "Fragment " + (i + 1);
            part.transform.SetParent(transform, true);
            pieces[i] = part.transform;
            Material selectedForPiece = null;
            if (materialPool.Count > 0)
            {
                if (i % materialPool.Count == 0) Shuffle(materialPool);
                selectedForPiece = materialPool[i % materialPool.Count];
            }
            fadeMaterials[i] = ApplyFragmentMaterial(source, part, false, sourceMaterial, selectedForPiece);
            if (fadeMaterials[i])
            {
                fadeColors[i] = ReadColor(fadeMaterials[i]);
                if (fadeTime > 0f) MakeTransparent(fadeMaterials[i]);
            }
            var renderer = part.GetComponent<Renderer>();
            floorOffsets[i] = renderer ? part.transform.position.y - renderer.bounds.min.y : .15f;
            Vector3 scatter = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f,
                UnityEngine.Random.Range(-1f, 1f)).normalized;
            velocities[i] = (away * source.directionalSpeed +
                scatter * source.scatterSpeed +
                Vector3.up * source.upwardSpeed * UnityEngine.Random.Range(.7f, 1.35f)) *
                source.severity * Mathf.Max(0f, source.fragmentMotionSpeedMultiplier);
            angular[i] = UnityEngine.Random.onUnitSphere * source.spinDegreesPerSecond * source.severity;
        }
    }

static void SpaceFragments(List<GameObject> objects, float gap)
    {
        if (gap <= 0f || objects.Count < 2) return;
        var radii = new float[objects.Count];
        for (int i = 0; i < objects.Count; i++)
            radii[i] = objects[i].transform.localScale.x * .8660254f;
        for (int pass = 0; pass < 96; pass++)
        {
            float largestCorrection = 0f;
            for (int i = 0; i < objects.Count; i++)
                for (int j = i + 1; j < objects.Count; j++)
                {
                    Transform left = objects[i].transform, right = objects[j].transform;
                    Vector3 delta = right.position - left.position;
                    float distance = delta.magnitude;
                    float required = radii[i] + radii[j] + gap;
                    if (distance >= required - .0001f) continue;
                    Vector3 direction = distance > .00001f ? delta / distance : UnityEngine.Random.onUnitSphere;
                    float correction = (required - distance) * .5f + .0001f;
                    left.position -= direction * correction;
                    right.position += direction * correction;
                    largestCorrection = Mathf.Max(largestCorrection, correction);
                }
            if (largestCorrection < .0005f) break;
        }
    }


    static void Shuffle(List<Material> materials)
    {
        for (int i = materials.Count - 1; i > 0; i--)
        {
            int other = UnityEngine.Random.Range(0, i + 1);
            Material swap = materials[i];
            materials[i] = materials[other];
            materials[other] = swap;
        }
    }

    Material ApplyFragmentMaterial(CasinoBreakable source, GameObject part, bool modelFragments, Material sourceMaterial, Material selectedForPiece)
    {
        Material selected = selectedForPiece ? selectedForPiece : sourceMaterial;
        if (!selected)
        {
            var firstRenderer = part.GetComponentInChildren<Renderer>(true);
            if (firstRenderer) selected = firstRenderer.sharedMaterial;
        }
        if (!selected) return null;

        // Model fragments use source UVs, which may occupy only a tiny part of an atlas.
        // Normalize this fragment's UV footprint so one sampled patch fills the fragment.
        if (modelFragments && selected.mainTexture)
        {
            var filter = part.GetComponent<MeshFilter>();
            if (filter && filter.sharedMesh)
            {
                var mesh = filter.sharedMesh;
                var uv = mesh.uv;
                if (uv != null && uv.Length == mesh.vertexCount && uv.Length > 0)
                {
                    Vector2 minimum = uv[0], maximum = uv[0];
                    for (int i = 1; i < uv.Length; i++)
                    {
                        minimum = Vector2.Min(minimum, uv[i]);
                        maximum = Vector2.Max(maximum, uv[i]);
                    }
                    Vector2 span = maximum - minimum;
                    for (int i = 0; i < uv.Length; i++)
                        uv[i] = new Vector2(span.x > .00001f ? (uv[i].x - minimum.x) / span.x : .5f,
                            span.y > .00001f ? (uv[i].y - minimum.y) / span.y : .5f);
                    mesh.uv = uv;
                }
            }
        }

        Material patch = new Material(selected);
        patch.name = selected.name + " Fragment Patch";
        ownedPatchMaterials.Add(patch);
        if (selected.mainTexture)
        {
            float size = 1f / Mathf.Max(1f, source.fragmentTextureZoom);
            Vector2 scale = selected.mainTextureScale;
            Vector2 offset = selected.mainTextureOffset;
            Vector2 center = new Vector2(Mathf.Clamp01(source.fragmentTextureCenter.x),
                Mathf.Clamp01(source.fragmentTextureCenter.y));
            Vector2 origin = new Vector2(Mathf.Clamp(center.x - size * .5f, 0f, 1f - size),
                Mathf.Clamp(center.y - size * .5f, 0f, 1f - size));
            float minimumAngle = Mathf.Min(source.fragmentTextureDirectionMin, source.fragmentTextureDirectionMax);
            float maximumAngle = Mathf.Max(source.fragmentTextureDirectionMin, source.fragmentTextureDirectionMax);
            float angle = UnityEngine.Random.Range(minimumAngle, maximumAngle) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float limit = 1f - size;
            if (Mathf.Abs(direction.x) < .00001f) direction.x = UnityEngine.Random.value < .5f ? -1f : 1f;
            if (Mathf.Abs(direction.y) < .00001f) direction.y = UnityEngine.Random.value < .5f ? -1f : 1f;
            // Reflect directions that would immediately leave the texture window.
            if ((direction.x > 0f && origin.x >= limit - .00001f) ||
                (direction.x < 0f && origin.x <= .00001f)) direction.x = -direction.x;
            if ((direction.y > 0f && origin.y >= limit - .00001f) ||
                (direction.y < 0f && origin.y <= .00001f)) direction.y = -direction.y;
            float reachX = direction.x > 0f ? limit - origin.x : origin.x;
            float reachY = direction.y > 0f ? limit - origin.y : origin.y;
            float minimumOffset = Mathf.Clamp01(Mathf.Min(source.fragmentTextureRandomOffsetMin, source.fragmentTextureRandomOffset));
            float maximumOffset = Mathf.Clamp01(Mathf.Max(source.fragmentTextureRandomOffsetMin, source.fragmentTextureRandomOffset));
            Vector2 patchOrigin = new Vector2(
                origin.x + Mathf.Sign(direction.x) * reachX * UnityEngine.Random.Range(minimumOffset, maximumOffset),
                origin.y + Mathf.Sign(direction.y) * reachY * UnityEngine.Random.Range(minimumOffset, maximumOffset));
            patchOrigin.x = Mathf.Clamp(patchOrigin.x, 0f, limit);
            patchOrigin.y = Mathf.Clamp(patchOrigin.y, 0f, limit);
            patch.mainTextureScale = scale * size;
            patch.mainTextureOffset = offset + Vector2.Scale(scale, patchOrigin);
        }

        foreach (var targetRenderer in part.GetComponentsInChildren<Renderer>(true))
        {
            var slots = targetRenderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++) slots[i] = patch;
            targetRenderer.sharedMaterials = slots;
        }
        return patch;
    }

    static Color ReadColor(Material material)
    {
        if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
        if (material.HasProperty("_Color")) return material.GetColor("_Color");
        return Color.white;
    }

    static void SetOpacity(Material material, Color original, float opacity)
    {
        original.a *= Mathf.Clamp01(opacity);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", original);
        if (material.HasProperty("_Color")) material.SetColor("_Color", original);
    }

    static void MakeTransparent(Material material)
    {
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        else if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 2f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_AlphaToMask")) material.SetFloat("_AlphaToMask", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
    }

void Update()
    {
        if (pieces == null) return;
        float dt = Mathf.Min(Time.deltaTime, .05f);
        age += dt;
        if (age >= lifetime) { Destroy(gameObject); return; }
        float opacity = fadeTime > 0f ? Mathf.Clamp01((lifetime - age) / fadeTime) : 1f;
        for (int i = 0; i < pieces.Length; i++)
        {
            if (!pieces[i]) continue;
            if (!settled[i])
            {
                velocities[i] += Gravity * dt;
                var next = pieces[i].position + velocities[i] * dt;
                float bottom = floor + floorOffsets[i];
                if (next.y <= bottom && velocities[i].y < 0f)
                {
                    next.y = bottom;
                    if (!bounced[i] && bounce > .001f)
                    {
                        bounced[i] = true;
                        velocities[i].y = -velocities[i].y * bounce;
                        velocities[i].x *= .78f;
                        velocities[i].z *= .78f;
                    }
                    else
                    {
                        settled[i] = true;
                        velocities[i] = Vector3.zero;
                        angular[i] = Vector3.zero;
                    }
                }
                pieces[i].position = next;
                if (!settled[i]) pieces[i].Rotate(angular[i] * dt, Space.World);
            }
            if (fadeMaterials[i] && fadeTime > 0f)
                SetOpacity(fadeMaterials[i], fadeColors[i], opacity);
        }
    }

    void OnDestroy()
    {
        foreach (var mesh in ownedMeshes) if (mesh) Destroy(mesh);
        foreach (var patch in ownedPatchMaterials) if (patch) Destroy(patch);
        if (ownedInterior) Destroy(ownedInterior);
    }
}
