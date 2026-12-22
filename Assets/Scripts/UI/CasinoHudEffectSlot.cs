using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class CasinoHudEffectSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] Image frame, icon, energyFill;
    [SerializeField] Text placeholder;
    [Header("武器名称 · 可在场景中编辑字体与排版")]
    [SerializeField] Text weaponName;
    CasinoCombatHud hud;
    public string Title { get; private set; }
    public string Description { get; private set; }

    public void Present(CasinoCombatHud owner, string key, string title, string description, Color color, float energy = -1, Sprite overrideIcon = null)
    {
        hud = owner;
        Title = title;
        Description = description;
        var art = owner.IconFor(key);
        if (frame) frame.color = color;
        if (icon)
        {
            icon.sprite = overrideIcon ? overrideIcon : art?.sprite;
            icon.gameObject.SetActive(icon.sprite);
        }
        if (placeholder)
        {
            placeholder.text = art?.placeholder ?? "?";
            placeholder.gameObject.SetActive(!icon || !icon.sprite);
        }
        if (weaponName) weaponName.text = title;
        CasinoCombatHud.SetFill(energyFill, energy);
        gameObject.SetActive(true);
        owner.RefreshTooltip(this);
    }

    public void SetPlaceholderColor(Color color) { if (placeholder) placeholder.color = color; }

    public void OnPointerEnter(PointerEventData eventData) => hud?.ShowTooltip(this);
    public void OnPointerExit(PointerEventData eventData) => hud?.HideTooltip(this);
    void OnDisable() => hud?.HideTooltip(this);
}
