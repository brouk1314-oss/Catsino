using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Canvas))]
public sealed class CasinoPixelText : MonoBehaviour
{
    Font font;

    void OnEnable()
    {
        Font.textureRebuilt += OnFontTextureRebuilt;
        UseFont(Resources.Load<Font>(CasinoText.DefaultFont));
    }

    void OnDisable() => Font.textureRebuilt -= OnFontTextureRebuilt;

    public void UseFont(Font value)
    {
        font = value;
        ApplyPointSampling(font);
    }

    void OnFontTextureRebuilt(Font rebuilt)
    {
        if (rebuilt == font) ApplyPointSampling(font);
    }

    internal static void ApplyPointSampling(Font font)
    {
        if (!font || !font.material) return;
        Texture atlas = font.material.mainTexture;
        if (atlas && atlas.filterMode != FilterMode.Point) atlas.filterMode = FilterMode.Point;
    }
}
