using UnityEngine;
using UnityEngine.UI;

public sealed class CasinoGachaWeaponNamePopup : MonoBehaviour
{
    [SerializeField] Text weaponName;
    public Text WeaponName => weaponName;
    public void Bind(Text target) => weaponName = target;
    public void Show(string name)
    {
        if (!weaponName || string.IsNullOrEmpty(name)) { Hide(); return; }
        if (weaponName.text != name) weaponName.text = name;
        if (!gameObject.activeSelf) gameObject.SetActive(true);
    }
    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
    public void Preview() => Show("Blue Pistol");
}