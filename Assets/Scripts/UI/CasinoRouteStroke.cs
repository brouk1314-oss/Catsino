using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
[AddComponentMenu("九命猫/地图虚线路径")]
public sealed class CasinoRouteStroke : BaseMeshEffect
{
    const int SampleCount = 40;
    [Tooltip("路径在所属楼层的横向弯曲幅度。")]
    public float bend = 20;
    [Min(2)] public float dashLength = 8;
    [Min(1)] public float gapLength = 6;

    readonly Vector2[] samples = new Vector2[SampleCount + 1];
    readonly float[] distances = new float[SampleCount + 1];

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;

        Image image = (Image)graphic;
        Rect rect = image.rectTransform.rect;
        Quaternion rotation = transform.localRotation;
        Vector2 parentRight = Quaternion.Inverse(rotation) * Vector3.right;
        float horizontalDelta = (rotation * Vector3.right).x * rect.width;
        float length = 0;
        distances[0] = 0;
        for (int i = 0; i <= SampleCount; i++)
        {
            float t = i / (float)SampleCount;
            float ease = t * t * (3 - 2 * t);
            float sway = (ease - t) * horizontalDelta * .6f + Mathf.Sin(t * Mathf.PI) * bend;
            samples[i] = new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, t), rect.center.y) + parentRight * sway;
            if (i > 0) length += Vector2.Distance(samples[i - 1], samples[i]);
            distances[i] = length;
        }

        mesh.Clear();
        Sprite sprite = image.overrideSprite;
        Vector4 uv = sprite ? DataUtility.GetOuterUV(sprite) : new Vector4(0, 0, 1, 1);
        Color32 color = image.color;
        float dash = Mathf.Max(2, dashLength);
        float period = dash + Mathf.Max(1, gapLength);
        int sample = 1;
        for (float start = 0; start < length; start += period)
        {
            float end = Mathf.Min(start + dash, length);
            Vector2 a = PointAt(start, ref sample);
            Vector2 b = PointAt(end, ref sample);
            Vector2 direction = (b - a).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * (rect.height * .5f);
            int index = mesh.currentVertCount;
            mesh.AddVert(a - side, color, new Vector2(uv.x, uv.y));
            mesh.AddVert(a + side, color, new Vector2(uv.x, uv.w));
            mesh.AddVert(b + side, color, new Vector2(uv.z, uv.w));
            mesh.AddVert(b - side, color, new Vector2(uv.z, uv.y));
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }
    }

    Vector2 PointAt(float distance, ref int index)
    {
        while (index < SampleCount && distances[index] < distance) index++;
        return Vector2.Lerp(samples[index - 1], samples[index],
            Mathf.InverseLerp(distances[index - 1], distances[index], distance));
    }
}
