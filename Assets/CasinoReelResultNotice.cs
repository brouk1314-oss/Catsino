using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public sealed class CasinoReelResultNotice : MonoBehaviour
{
    [SerializeField] Text message;
    [SerializeField] CanvasGroup group;
    [Min(0f)] public float appearSeconds = .18f;
    [Min(0f)] public float holdSeconds = 1.7f;
    [Min(.01f)] public float shrinkSeconds = .45f;
    [Range(0f, .3f)] public float breathAmount = .045f;
    [Range(0f, 15f)] public float swayDegrees = 2.2f;
    [Min(0f)] public float breathSpeed = 4f;
    float elapsed;
    bool playing;
    Vector3 originalScale = Vector3.one;
    Quaternion originalRotation = Quaternion.identity;
    public bool Finished => !playing;
    public Text Message => message;
    public void Show(string value)
    {
        if (!message || !group) return;
        originalScale = transform.localScale;
        originalRotation = transform.localRotation;
        message.text = value;
        elapsed = 0;
        playing = true;
        gameObject.SetActive(true);
        Apply();
    }
    public void Preview() => Show("Floor Fire (Avoid flames on the ground.)");
    public void PreviewStatic()
    {
        if(!message||!group)return;
        playing=false;
        message.text="Floor Fire (Avoid flames on the ground.)";
        group.alpha=1;
        gameObject.SetActive(true);
    }
    public void Step(float dt)
    {
        if (!playing) return;
        elapsed += Mathf.Max(0, dt);
        Apply();
        if (elapsed >= appearSeconds + holdSeconds + shrinkSeconds) Hide();
    }
    void Update()
    {
        if (Application.isPlaying) Step(Time.unscaledDeltaTime);
    }
    void Apply()
    {
        float fadeIn = appearSeconds > 0 ? Mathf.Clamp01(elapsed / appearSeconds) : 1;
        float exit = Mathf.Clamp01((elapsed - appearSeconds - holdSeconds) / Mathf.Max(.01f, shrinkSeconds));
        float breathe = 1 + Mathf.Sin(elapsed * breathSpeed) * breathAmount;
        transform.localScale = originalScale * (fadeIn * breathe * (1 - exit));
        transform.localRotation = originalRotation * Quaternion.Euler(0, 0, Mathf.Sin(elapsed * breathSpeed * .7f) * swayDegrees * (1 - exit));
        group.alpha = fadeIn * (1 - exit);
    }
    public void Hide()
    {
        playing = false;
        transform.localScale = originalScale;
        transform.localRotation = originalRotation;
        if (group) group.alpha = 0;
        gameObject.SetActive(false);
    }
    public void SetReferences(Text target, CanvasGroup canvasGroup)
    {
        message = target;
        group = canvasGroup;
    }
}