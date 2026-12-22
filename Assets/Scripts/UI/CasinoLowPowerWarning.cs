using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CasinoLowPowerWarning : MonoBehaviour
{
    [SerializeField] Text label;
    [SerializeField] Outline glow;
    [SerializeField, Min(0)] float heightAbovePlayer = 1.7f;
    [SerializeField] Vector2 screenOffset = new Vector2(0, 12);
    [SerializeField, Min(.1f)] float flashesPerSecond = 2.5f;
    [SerializeField, Range(0, 1)] float minimumOpacity = .18f;
    [SerializeField] Color glowColor = new Color(1, .04f, .02f, .65f);

    Color textColor;
    bool captured;
    float startedAt;

    public void Present(Transform player, Camera camera, bool lowPower)
    {
        bool visible = enabled && label && player && camera && lowPower;
        Vector3 screen = visible ? camera.WorldToScreenPoint(player.position + Vector3.up * heightAbovePlayer) : Vector3.zero;
        visible &= screen.z > 0;
        if (gameObject.activeSelf != visible)
        {
            gameObject.SetActive(visible);
            if (visible) startedAt = Time.unscaledTime;
        }
        if (!visible) return;

        if (!captured)
        {
            textColor = label.color;
            captured = true;
        }
        var parent = transform.parent as RectTransform;
        if (parent && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
            (Vector2)screen + screenOffset, null, out Vector2 point))
            ((RectTransform)transform).anchoredPosition = point;

        ApplyPulse(Time.unscaledTime-startedAt);
    }
    void ApplyPulse(float seconds)
    {
        if(!captured){textColor=label.color;captured=true;}
        float pulse=.5f+.5f*Mathf.Cos(seconds*flashesPerSecond*Mathf.PI*2);
        Color color=textColor;color.a*=Mathf.Lerp(minimumOpacity,1,pulse);label.color=color;
        if(glow){Color tint=glowColor;tint.a*=pulse;glow.effectColor=tint;}
    }
    public void Preview(float seconds)
    {
        gameObject.SetActive(true);
        if(label)ApplyPulse(seconds);
    }
    public void StopPreview()
    {
        if(captured&&label)label.color=textColor;
        if(glow)glow.effectColor=glowColor;
        captured=false;gameObject.SetActive(false);
    }
}
