using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[DisallowMultipleComponent]
public sealed class CasinoRoomClearBanner : MonoBehaviour
{
    [SerializeField] Image flash;
    [SerializeField] Text label;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0.01f)] float appearDuration = .36f;
    [SerializeField, Min(0f)] float holdDuration = 1f;
    [SerializeField, Min(0.01f)] float shrinkDuration = .24f;
    [SerializeField, Min(0.01f)] float flashDuration = .24f;

    [Header("Motion and flash")]
    [SerializeField, Range(0f, 1f)] float flashOpacity = .85f;
    [SerializeField, Range(0f, 4f)] float overshoot = 2.2f;
    [SerializeField, Min(0f)] float swayDegrees = 3f;
    [SerializeField, Min(0f)] float swayFrequency = 1.1f;

    float elapsed;
    bool playing;
    Vector3 labelScale;
    Quaternion labelRotation;
    Color labelColor, flashColor;

    void OnEnable()
    {
        Font.textureRebuilt += OnFontTextureRebuilt;
        if (label) CasinoPixelText.ApplyPointSampling(label.font);
    }

    void OnDisable() => Font.textureRebuilt -= OnFontTextureRebuilt;

    void OnFontTextureRebuilt(Font font)
    {
        if (label && font == label.font) CasinoPixelText.ApplyPointSampling(font);
    }

    public bool Play()
    {
        if (!enabled || !label || (transform.parent && !transform.parent.gameObject.activeInHierarchy)) return false;
        if (playing) Hide();

        labelScale = label.rectTransform.localScale;
        labelRotation = label.rectTransform.localRotation;
        labelColor = label.color;
        if (flash) flashColor = flash.color;
        playing = true;
        elapsed = 0f;
        ApplyPose();
        gameObject.SetActive(true);
        return true;
    }

    public bool Advance(float deltaTime)
    {
        elapsed += deltaTime;
        if (!isActiveAndEnabled || !label || elapsed >= appearDuration + holdDuration + shrinkDuration)
        {
            Hide();
            return true;
        }

        ApplyPose();
        return false;
    }

    void ApplyPose()
    {
        float entry = Mathf.Clamp01(elapsed / appearDuration);
        float exit = Mathf.Clamp01((elapsed - appearDuration - holdDuration) / shrinkDuration);
        float back = entry - 1f;
        float bounce = 1f + (overshoot + 1f) * back * back * back + overshoot * back * back;
        float scale = Mathf.LerpUnclamped(.18f, 1f, bounce) * (1f - exit * exit);
        float sway = Mathf.Sin(elapsed * swayFrequency * 2f * Mathf.PI) * swayDegrees * entry * (1f - exit);
        label.rectTransform.localScale = labelScale * scale;
        label.rectTransform.localRotation = labelRotation * Quaternion.Euler(0f, 0f, sway);
        SetOpacity(label, labelColor, Mathf.SmoothStep(0f, 1f, entry) * (1f - exit * exit));

        float fade = 1f - Mathf.Clamp01(elapsed / flashDuration);
        if (flash)
        {
            Color tint = flashColor;
            tint.a = flashOpacity * fade * fade;
            flash.color = tint;
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        if (!playing) return;

        playing = false;
        if (label)
        {
            label.rectTransform.localScale = labelScale;
            label.rectTransform.localRotation = labelRotation;
            label.color = labelColor;
        }
        if (flash) flash.color = flashColor;
    }

    static void SetOpacity(Graphic graphic, Color color, float opacity)
    {
        color.a *= opacity;
        graphic.color = color;
    }
}
