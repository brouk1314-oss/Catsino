using UnityEngine;
using UnityEngine.EventSystems;

public sealed class CasinoRelicChestHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public CasinoRelicChest chest;
    public void OnPointerEnter(PointerEventData eventData) { if (chest) chest.ShowTooltip(true); }
    public void OnPointerExit(PointerEventData eventData) { if (chest) chest.ShowTooltip(false); }
}
