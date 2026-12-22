using UnityEngine;

[DisallowMultipleComponent]
public sealed class CasinoGymTuning : MonoBehaviour
{
    [Tooltip("Gym 开战时自动装备这些遗物。")]
    public CasinoPrototype.Relic[] startingRelics = System.Array.Empty<CasinoPrototype.Relic>();
}
