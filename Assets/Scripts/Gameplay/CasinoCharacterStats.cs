using System.Collections.Generic;
using UnityEngine;

public enum CasinoStat
{
    MaxHealth, MoveSpeed, DashCapacity, Defense, DodgeChance, Luck,
    MeleeDamage, GunDamage, ElementalDamage, CriticalChance, CriticalDamage,
    Range, AttackSpeed, SummonDamage, ExtraSummons
}

// One runtime instance per controllable character. The balance asset only supplies starting values.
public sealed class CasinoCharacterStats
{
    const int StatCount = (int)CasinoStat.ExtraSummons + 1;
    readonly float[] baseValues = new float[StatCount];
    readonly Dictionary<int, (CasinoStat stat, float flat, float multiplier)> modifiers =
        new Dictionary<int, (CasinoStat, float, float)>();
    int nextModifierId;

    public float Health { get; private set; }
    public float DashStamina { get; private set; }
    public float MaxHealth => Get(CasinoStat.MaxHealth);
    public int DashCapacity => Mathf.FloorToInt(Get(CasinoStat.DashCapacity));

    public float Get(CasinoStat stat)
    {
        float flat = baseValues[(int)stat];
        float multiplier = 1;
        foreach (var modifier in modifiers.Values)
        {
            if (modifier.stat != stat) continue;
            flat += modifier.flat;
            multiplier *= modifier.multiplier;
        }
        float value = flat * multiplier;
        switch (stat)
        {
            case CasinoStat.DodgeChance:
            case CasinoStat.CriticalChance: return Mathf.Clamp01(value);
            case CasinoStat.MaxHealth:
            case CasinoStat.CriticalDamage: return Mathf.Max(1, value);
            case CasinoStat.AttackSpeed: return Mathf.Max(.05f, value);
            case CasinoStat.Luck: return value;
            case CasinoStat.MeleeDamage:
            case CasinoStat.GunDamage:
            case CasinoStat.ElementalDamage:
            case CasinoStat.SummonDamage: return value;
            default: return Mathf.Max(0, value);
        }
    }

    public float WeaponDamageMultiplier(WeaponTags tags, float percentPerPoint)
    {
        float points = 0;
        if ((tags & WeaponTags.Melee) != 0) points += Get(CasinoStat.MeleeDamage);
        if ((tags & WeaponTags.Ranged) != 0) points += Get(CasinoStat.GunDamage);
        if ((tags & WeaponTags.Elemental) != 0) points += Get(CasinoStat.ElementalDamage);
        if ((tags & WeaponTags.Summon) != 0) points += Get(CasinoStat.SummonDamage);
        return Mathf.Max(0, 1 + points * percentPerPoint / 100);
    }

    public void SetBase(CasinoStat stat, float value)
    {
        baseValues[(int)stat] = value;
        ClampCurrent(stat);
    }

    // Additive changes stack first; multiplicative changes apply after that.
    // Keep the returned handle to remove temporary effects when they end.
    public int AddModifier(CasinoStat stat, float flat = 0, float multiplier = 1)
    {
        int id = ++nextModifierId;
        modifiers.Add(id, (stat, flat, Mathf.Max(0, multiplier)));
        ClampCurrent(stat);
        return id;
    }

    public bool RemoveModifier(int id)
    {
        if (!modifiers.TryGetValue(id, out var modifier)) return false;
        modifiers.Remove(id);
        ClampCurrent(modifier.stat);
        return true;
    }

    void ClampCurrent(CasinoStat stat)
    {
        if (stat == CasinoStat.MaxHealth) Health = Mathf.Min(Health, MaxHealth);
        if (stat == CasinoStat.DashCapacity) DashStamina = Mathf.Min(DashStamina, DashCapacity);
    }

    public void Heal(float amount) => Health = Mathf.Min(MaxHealth, Health + Mathf.Max(0, amount));
    public void LoseHealth(float amount) => Health = Mathf.Max(0, Health - Mathf.Max(0, amount));
    public float DamageAfterDefense(float amount) => Mathf.Max(0, amount - Get(CasinoStat.Defense));

    public bool RollDodge() => Roll(Get(CasinoStat.DodgeChance));
    public float RollCriticalDamage(float damage) => RollCriticalDamage(damage, out _);

    public float RollCriticalDamage(float damage, out bool critical)
    {
        critical = Roll(Get(CasinoStat.CriticalChance));
        return critical ? damage * Get(CasinoStat.CriticalDamage) : damage;
    }

    static bool Roll(float chance) => chance >= 1 || (chance > 0 && Random.value < chance);

    public void RefillDash() => DashStamina = DashCapacity;

    public void RecoverDash(float dt, float secondsPerCharge)
    {
        if (secondsPerCharge <= 0) RefillDash();
        else DashStamina = Mathf.Min(DashCapacity, DashStamina + Mathf.Max(0, dt) / secondsPerCharge);
    }

    public bool TrySpendDash()
    {
        if (DashStamina < 1) return false;
        DashStamina -= 1;
        return true;
    }
}
