using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class CasinoCombatHud : MonoBehaviour
{
    [Serializable]
    public sealed class IconDefinition
    {
        public string key;
        public Sprite sprite;
        public string placeholder;
    }

    [Header("血条")]
    [SerializeField] Image healthFill;
    [SerializeField] Text healthText;
    [Header("效果与武器槽")]
    [SerializeField] CasinoHudEffectSlot[] statusSlots;
    [SerializeField] CasinoHudEffectSlot[] reelSlots;
    [SerializeField] CasinoHudEffectSlot[] weaponSlots;
    [Header("图标 · 可直接替换 Sprite")]
    [SerializeField] IconDefinition[] icons = Array.Empty<IconDefinition>();
    [SerializeField] Color positive = new Color(.22f, .48f, .38f);
    [SerializeField] Color negative = new Color(.58f, .17f, .24f);
    [SerializeField] Color neutral = new Color(.27f, .2f, .38f);
    [SerializeField] Color selectedWeapon = new Color(.65f, .4f, .17f);
    [Header("悬浮窗口")]
    [SerializeField] RectTransform tooltip;
    [SerializeField] Text tooltipTitle, tooltipBody;
    [SerializeField] Vector2 tooltipOffset = new Vector2(18, -18);
    [SerializeField, Min(160)] float tooltipWidth = 460;
    [SerializeField, Min(0)] float tooltipPadding = 16, tooltipSectionGap = 10;
    [SerializeField] Color tooltipNumberColor = new Color(.47f, 1, .6f);

    [Header("金币 UI · 共用 Prefab，可在金币UI调试场景中调整")]
    [SerializeField] CasinoGoldCounter goldCounter;
    [SerializeField] CasinoGoldCounter goldCounterPrefab;
    [SerializeField] bool showGoldCounter = true;
    public void SetGoldCounterEnabled(bool enabled) => showGoldCounter = enabled;
    public void Gold(int amount,bool pickup=false)
    {
        if(!showGoldCounter)return;
        if(!goldCounter)goldCounter=GetComponentInChildren<CasinoGoldCounter>(true);
        if(!goldCounter)goldCounter=goldCounterPrefab?Instantiate(goldCounterPrefab,transform,false):CasinoGoldCounter.Create(transform,healthText?healthText.font:null);
        if(goldCounter)goldCounter.SetFallbackFont(healthText?healthText.font:null);
        if(goldCounter)goldCounter.Present(amount,pickup);
    }

    CasinoHudEffectSlot hovered;
    int statusIndex;

    bool routePresentation;

    public void SetRoutePresentation(bool onRoute, bool hasDungeonMap)
    {
        if (routePresentation != onRoute)
        {
            routePresentation = onRoute;
            transform.SetAsFirstSibling();
        }
        foreach (var weapon in weaponSlots)
            if (weapon && weapon.gameObject.activeSelf != !onRoute) weapon.gameObject.SetActive(!onRoute);
        var minimap = GetComponentInChildren<CasinoDungeonMinimap>(true);
        if (minimap && minimap.gameObject.activeSelf != (!onRoute && hasDungeonMap))
            minimap.gameObject.SetActive(!onRoute && hasDungeonMap);
    }

    public CasinoHudEffectSlot[] WeaponSlots => weaponSlots;
    public IconDefinition IconFor(string key) => Array.Find(icons, entry => entry != null && entry.key == key);

    public string HighlightNumber(float value) => "<color=#" + ColorUtility.ToHtmlStringRGB(tooltipNumberColor) + ">" +
        value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "</color>";

    public void ClearStatuses()
    {
        statusIndex = 0;
        foreach (var slot in statusSlots) if (slot) slot.gameObject.SetActive(false);
        HideTooltip(hovered);
    }

    public void Begin(float health, float maximum)
    {
        SetFill(healthFill, maximum > 0 ? health / maximum : 0);
        if(healthText)healthText.text = Mathf.CeilToInt(health) + "/" + maximum.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        statusIndex = 0;
    }

    public void AddStatus(string key, string title, string description, bool debuff = false)
    {
        if (statusIndex >= statusSlots.Length) return;
        var slot=statusSlots[statusIndex++];
        if(slot)slot.Present(this, key, title, description, debuff ? negative : positive);
    }

    public void Reel(int column, string key, string title, string description, bool active, Color color)
    {
        if(column<0||column>=reelSlots.Length||!reelSlots[column])return;
        reelSlots[column].Present(this, key, title, description, neutral);
        reelSlots[column].SetPlaceholderColor(color);
        var placeholder = reelSlots[column].GetComponentInChildren<Text>(true);
        if (placeholder) placeholder.text = IconFor(key)?.placeholder ?? (key == "empty" ? "?" : (column == 0 ? "+" : column == 1 ? "-" : "!"));
    }

    public void Weapon(int index, string key, string title, string description, float energy, bool selected, Sprite weaponIcon = null)
    {
        if(index>=0&&index<weaponSlots.Length&&weaponSlots[index])weaponSlots[index].Present(this, key, title, description, selected ? selectedWeapon : neutral, energy, weaponIcon);
    }

    public void End()
    {
        for (int i = statusIndex; i < statusSlots.Length; i++) statusSlots[i].gameObject.SetActive(false);
        if (hovered && !hovered.gameObject.activeInHierarchy) HideTooltip(hovered);
        PositionTooltip();
    }

    internal static void SetFill(Image image, float amount)
    {
        if (!image) return;
        amount = Mathf.Clamp01(amount);
        image.fillAmount = amount;
        image.enabled = amount > 0;
        RectTransform rect = image.rectTransform;
        rect.anchorMax = new Vector2(amount, rect.anchorMax.y);
    }

    public void ShowTooltip(CasinoHudEffectSlot slot)
    {
        if(!slot)return;
        hovered = slot;
        RefreshTooltip(slot);
    }

    public void RefreshTooltip(CasinoHudEffectSlot slot)
    {
        if (hovered != slot || !tooltip) return;
        if(!tooltipTitle||!tooltipBody)return;
        tooltipTitle.text = slot.Title;
        tooltipBody.text = slot.Description;
        float width = Mathf.Min(tooltipWidth, ((RectTransform)transform).rect.width - 16);
        tooltip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        float innerWidth = Mathf.Max(1, width - tooltipPadding * 2);
        tooltipTitle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, innerWidth);
        tooltipBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, innerWidth);
        float titleHeight = Mathf.Ceil(tooltipTitle.preferredHeight);
        float bodyHeight = Mathf.Ceil(tooltipBody.preferredHeight);
        tooltipTitle.rectTransform.anchoredPosition = new Vector2(tooltipPadding, -tooltipPadding);
        tooltipTitle.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, titleHeight);
        tooltipBody.rectTransform.anchoredPosition = new Vector2(tooltipPadding, -tooltipPadding - titleHeight - tooltipSectionGap);
        tooltipBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bodyHeight);
        tooltip.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(100, tooltipPadding * 2 + titleHeight + tooltipSectionGap + bodyHeight));
        tooltip.SetAsLastSibling();
        tooltip.gameObject.SetActive(true);
        PositionTooltip();
    }

    public void HideTooltip(CasinoHudEffectSlot slot)
    {
        if (hovered != slot) return;
        hovered = null;
        if (tooltip) tooltip.gameObject.SetActive(false);
    }

    void OnEnable() { hovered = null; if (tooltip) tooltip.gameObject.SetActive(false); if (Application.IsPlaying(gameObject)) ClearStatuses(); }
    void OnDisable() { hovered = null; if (tooltip) tooltip.gameObject.SetActive(false); }

    void PositionTooltip()
    {
        if (!Application.IsPlaying(gameObject) || !hovered || !tooltip || Mouse.current == null) return;
        var root = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Mouse.current.position.ReadValue(), null, out Vector2 point)) return;
        Vector2 cursor = point;
        point += tooltipOffset;
        if (point.x + tooltip.rect.width > root.rect.xMax - 8)
            point.x = cursor.x - tooltip.rect.width - Mathf.Abs(tooltipOffset.x);
        if (point.y - tooltip.rect.height < root.rect.yMin + 8)
        {
            float bottom = cursor.y + Mathf.Abs(tooltipOffset.y);
            if (hovered.transform is RectTransform slotRect)
            {
                Vector3 slotTop = root.InverseTransformPoint(slotRect.TransformPoint(new Vector3(0, slotRect.rect.yMax, 0)));
                bottom = Mathf.Max(bottom, slotTop.y + 8);
            }
            point.y = bottom + tooltip.rect.height;
        }
        point.x = Mathf.Clamp(point.x, root.rect.xMin + 8, root.rect.xMax - tooltip.rect.width - 8);
        point.y = Mathf.Clamp(point.y, root.rect.yMin + tooltip.rect.height + 8, root.rect.yMax - 8);
        tooltip.anchoredPosition = point;
    }
}
