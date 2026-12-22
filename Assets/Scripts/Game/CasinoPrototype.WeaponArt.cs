using UnityEngine;

public sealed partial class CasinoPrototype
{
    Weapon visualWeapon;
    Transform heldModel;
    Animator heldAnimator;
    int? heldAttackTrigger, heldSpecialTrigger;
    CasinoBalance.WeaponTuning executingWeapon;

    CasinoBalance.WeaponTuning Tuning(Weapon weapon) => balance.FindWeapon(WeaponName(weapon));

    Weapon CreateWeapon(int type, int variant, WeaponRarity rarity = WeaponRarity.White)
    {
        var weapon = new Weapon { type = type, variant = variant, rarity = rarity };
        weapon.energy = MaxEnergy(weapon);
        return weapon;
    }

    float MaxEnergy(Weapon weapon) =>
        Mathf.Max(1, (Tuning(weapon)?.maxEnergy ?? 100) * balance.RarityEnergyMultiplier(weapon.rarity));

    static float TunedValue(float original, float? configured) =>
        configured.HasValue && configured.Value >= 0 ? configured.Value : original;

    void SyncHeldModel()
    {
        if (!cat || bag.Count == 0) return;
        Weapon weapon = bag[slot];
        if (visualWeapon == weapon) return;
        visualWeapon = weapon;
        if (heldModel)
        {
            heldModel.gameObject.SetActive(false);
            Destroy(heldModel.gameObject);
        }
        heldModel = null;
        heldAnimator = null;
        heldAttackTrigger = heldSpecialTrigger = null;
        CasinoBalance.WeaponTuning tuning = Tuning(weapon);
        if (tuning == null || !tuning.heldModel) return;
        var mount = new GameObject("手持武器 · " + WeaponName(weapon)).transform;
        mount.SetParent(cat, false);
        mount.localPosition = tuning.holdPosition;
        mount.localRotation = Quaternion.Euler(tuning.holdRotation);
        heldModel = mount;
        GameObject model = Instantiate(tuning.heldModel, mount, false);
        heldAnimator = model.GetComponentInChildren<Animator>(true);
        if (tuning.animatorController)
        {
            if (!heldAnimator) heldAnimator = model.AddComponent<Animator>();
            heldAnimator.runtimeAnimatorController = tuning.animatorController;
        }
        if (heldAnimator && heldAnimator.runtimeAnimatorController)
        {
            heldAnimator.applyRootMotion = false;
            heldAttackTrigger = FindTrigger(heldAnimator, tuning.attackTrigger);
            heldSpecialTrigger = FindTrigger(heldAnimator, tuning.specialTrigger);
        }
    }

    static int? FindTrigger(Animator animator, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == name)
                return parameter.nameHash;
        return null;
    }

    void PlayWeaponAttack(CasinoBalance.WeaponTuning tuning, bool special, AttackDamage damage, Weapon weapon)
    {
        SyncHeldModel();
        int? trigger = special ? heldSpecialTrigger : heldAttackTrigger;
        bool equipped = visualWeapon == weapon;
        if(weaponGym){
            var clip=special?tuning?.specialSound:tuning?.attackSound;
            LabSound(clip,special?1:0);
            labAction=(special?"特殊":"普攻")+(clip?" · 配置音效":" · 提示音")+
                (equipped && heldAnimator && (special?heldSpecialTrigger:heldAttackTrigger).HasValue?" · 动画触发":" · 无触发器");
        }
        if (equipped && heldAnimator && trigger.HasValue) heldAnimator.SetTrigger(trigger.Value);
        if (tuning != null)
        {
            GameObject prefab = special ? tuning.specialEffect : tuning.attackEffect;
            Vector3 origin = equipped && heldModel ? heldModel.position : cat.position + Vector3.up * .48f;
            PlayWeaponEffect(prefab, origin, cat.rotation, tuning.effectLifetime);
        }
        executingWeapon = tuning;
        StartAfterimage();
        recordEcho = Owns(Relic.Afterimage);
        try { ExecuteWeapon(weapon, special, damage); }
        finally { executingWeapon = null; recordEcho = false; }
    }

    void PlayWeaponEffect(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime)
    {
        if (!prefab) return;
        var instance = Instantiate(prefab, position, rotation, actors);
        effects.Add(instance.transform);
        effectEnds.Add(Time.time + Mathf.Max(.01f, lifetime));
    }
}
