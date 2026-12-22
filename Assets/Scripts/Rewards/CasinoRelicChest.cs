using System;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Nine Lives/Relic Chest")]
public sealed class CasinoRelicChest : MonoBehaviour
{
    public enum ChestState { Locked, Ready, Opening, Open, Closing, Consumed }
    [Header("Editable chest art")]
    public Transform chestVisual;
    public Transform lidPivot;
    public Renderer interiorGlow;
    public Light glowLight;
    [Header("Editable reward panel")]
    public RectTransform panelRoot;
    public CanvasGroup panelGroup;
    public Image iconImage;
    public Text iconFallback;
    public RectTransform tooltipRoot;
    public Text tooltipTitle;
    public Text tooltipBody;
    public Button takeButton;
    public Button leaveButton;
    [Header("Relic icons in enum order")]
    public Sprite[] relicIcons = new Sprite[7];
    [Header("Timing and interaction")]
    [Min(.1f)] public float interactionDistance = 2.5f;
    [Min(.1f)] public float openDuration = .58f;
    [Min(.1f)] public float closeDuration = .35f;
    [Min(.1f)] public float panelDuration = .42f;
    [Min(.1f)] public float glowFadeDuration = .7f;
    [Min(0f)] public float glowIntensity = 2.7f;
    public Color glowColor = new Color(1f, .68f, .23f);
    public ChestState State { get; private set; }
    public bool PanelOpen => State == ChestState.Opening || State == ChestState.Open;
    public bool CanOpen => State == ChestState.Ready;
    public bool HasRelic => State != ChestState.Locked && State != ChestState.Consumed;
    public string RelicTitle { get; private set; }

    Action takeReward;
    Vector3 visualRest;
    float elapsed;
    float glowAmount;
    MaterialPropertyBlock glowProperties;

    void Awake()
    {
        visualRest = chestVisual ? chestVisual.localScale : Vector3.one;
        if (panelRoot) panelRoot.gameObject.SetActive(false);
        if (tooltipRoot) tooltipRoot.gameObject.SetActive(false);
        if (takeButton) takeButton.onClick.AddListener(Take);
        if (leaveButton) leaveButton.onClick.AddListener(Leave);
        ApplyArt(0f, 0f);
    }

    public void Configure(int relicIndex, Sprite icon, string fallback, string title, string description, Font font, Action onTake)
    {
        if (visualRest == Vector3.zero && chestVisual) visualRest = chestVisual.localScale;
        takeReward = onTake;
        RelicTitle = title;
        if (!icon && relicIcons != null && relicIndex >= 0 && relicIndex < relicIcons.Length)
            icon = relicIcons[relicIndex];
        if (iconImage) { iconImage.sprite = icon; iconImage.enabled = icon; }
        if (iconFallback) { iconFallback.text = icon ? "" : fallback; iconFallback.gameObject.SetActive(!icon); }
        if (tooltipTitle) tooltipTitle.text = title;
        if (tooltipBody) tooltipBody.text = description;
        if (font)
            foreach (var text in GetComponentsInChildren<Text>(true)) text.font = font;
        State = ChestState.Ready;
        elapsed = 0f;
        ApplyArt(0f, 0f);
    }

    public void OpenChest()
    {
        if (!CanOpen) return;
        State = ChestState.Opening;
        elapsed = 0f;
        if (panelRoot) panelRoot.gameObject.SetActive(true);
        if (tooltipRoot) tooltipRoot.gameObject.SetActive(false);
        ApplyPanel(0f);
    }

    public void PreviewClosed()
    {
        State = ChestState.Ready; elapsed = 0f;
        if (panelRoot) panelRoot.gameObject.SetActive(false);
        if (tooltipRoot) tooltipRoot.gameObject.SetActive(false);
        ApplyArt(0f, 0f);
    }

    public void Leave()
    {
        if (!PanelOpen) return;
        State = ChestState.Closing;
        elapsed = 0f;
        if (tooltipRoot) tooltipRoot.gameObject.SetActive(false);
    }

    public void Take()
    {
        if (!PanelOpen) return;
        takeReward?.Invoke();
        State = ChestState.Consumed;
        elapsed = 0f;
        if (panelRoot) panelRoot.gameObject.SetActive(false);
        if (tooltipRoot) tooltipRoot.gameObject.SetActive(false);
    }

    public void ShowTooltip(bool show)
    {
        if (tooltipRoot) tooltipRoot.gameObject.SetActive(show && PanelOpen);
    }

    void Update()
    {
        if (Application.isPlaying) Advance(Time.unscaledDeltaTime);
    }

    public void Advance(float dt)
    {
        elapsed += Mathf.Max(0f, dt);
        float lid = 0f;
        float panel = 0f;
        float glow = 0f;
        switch (State)
        {
            case ChestState.Opening:
                float t = Mathf.Clamp01(elapsed / Mathf.Max(.1f, openDuration));
                lid = EaseOutBack(t);
                glow = t;
                panel = Mathf.Clamp01((elapsed - openDuration * .52f) / Mathf.Max(.1f, panelDuration));
                if (t >= 1f && panel >= 1f) { State = ChestState.Open; elapsed = 0f; }
                break;
            case ChestState.Open:
                lid = 1f; panel = 1f; glow = 1f;
                break;
            case ChestState.Closing:
                float c = Mathf.Clamp01(elapsed / Mathf.Max(.1f, closeDuration));
                lid = 1f - Smooth(c);
                panel = 1f - Smooth(Mathf.Clamp01(elapsed / Mathf.Max(.1f, panelDuration)));
                glow = lid;
                if (c >= 1f && panel <= 0f)
                {
                    State = ChestState.Ready; elapsed = 0f;
                    if (panelRoot) panelRoot.gameObject.SetActive(false);
                }
                break;
            case ChestState.Consumed:
                lid = 1f;
                glow = 1f - Smooth(Mathf.Clamp01(elapsed / Mathf.Max(.1f, glowFadeDuration)));
                break;
        }
        ApplyArt(lid, glow);
        ApplyPanel(panel);
    }

    static float Smooth(float t) => t * t * (3f - 2f * t);
    static float EaseOutBack(float t)
    {
        float x = t - 1f;
        return 1f + 2.7f * x * x * x + 1.7f * x * x;
    }

    void ApplyArt(float lid, float glow)
    {
        if (lidPivot) lidPivot.localRotation = Quaternion.Euler(-105f * lid, 0f, 0f);
        if (chestVisual)
        {
            float bounce = Mathf.Sin(Mathf.Min(1f, lid) * Mathf.PI * 4f) * (1f - Mathf.Min(1f, lid)) * .13f;
            chestVisual.localScale = Vector3.Scale(visualRest,
                new Vector3(1f + bounce, 1f - bounce * .65f, 1f + bounce));
        }
        glowAmount = glow;
        if (glowLight) { glowLight.enabled = glow > .002f; glowLight.color = glowColor; glowLight.intensity = glowIntensity * glow; }
        if (interiorGlow)
        {
            if (glowProperties == null) glowProperties = new MaterialPropertyBlock();
            glowProperties.SetColor("_BaseColor", new Color(glowColor.r * glow, glowColor.g * glow, glowColor.b * glow, glow));
            interiorGlow.SetPropertyBlock(glowProperties);
            interiorGlow.enabled = glow > .002f;
        }
    }

    void ApplyPanel(float progress)
    {
        if (!panelRoot || !panelRoot.gameObject.activeSelf) return;
        float t = Smooth(Mathf.Clamp01(progress));
        float bounce = progress > .7f ? Mathf.Sin((progress - .7f) / .3f * Mathf.PI) * .08f : 0f;
        panelRoot.localScale = Vector3.one * Mathf.Lerp(.38f, 1f, t) * (1f + bounce);
        panelRoot.anchoredPosition = new Vector2(Mathf.Lerp(320f, -24f, t), -210f);
        if (panelGroup) { panelGroup.alpha = t; panelGroup.interactable = t > .95f && State == ChestState.Open; panelGroup.blocksRaycasts = panelGroup.interactable; }
    }
}
