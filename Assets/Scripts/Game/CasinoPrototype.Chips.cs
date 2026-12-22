using System.Collections.Generic;
using UnityEngine;
using static CasinoText;

public sealed partial class CasinoPrototype
{
    sealed class ChipEffect
    {
        public Vector3 position, direction, destination;
        public CasinoBalance.WeaponTuning source;
        public CasinoWeaponMechanics config;
        public Transform body;
        public float nextAt, endsAt;
        public AttackDamage damage;
        public int count, fired;
        public bool radial, fixedOrigin;
    }

    readonly List<ChipEffect> chipEffects = new List<ChipEffect>();
    float doubledUntil;

    void ResetChips()
    {
        chipEffects.Clear();
        doubledUntil = 0;
    }

    void UseChipUtility(Weapon weapon, CasinoWeaponMechanics config)
    {
        if (weapon.variant == 0)
        {
            if (weapon.contracts < config.maxContracts && PayChipHealth(config.healthCost))
                weapon.contracts++;
            return;
        }
        if (weapon.lastChipDamage <= 0 || weapon.copiedChipDamage > 0) return;
        float roll = Random.Range(config.copyMultiplier.x, config.copyMultiplier.y);
        weapon.copiedChipDamage = weapon.lastChipDamage * roll;
        weapon.lastChipDamage = 0;
        Flash(cat.position, 1.5f, new Color(.28f, .64f, 1f), .35f);
        if (roll >= 1) doubledUntil = Time.time + .85f;
    }

    bool PayChipHealth(float amount)
    {
        if (PlayerStats.Health <= amount) return false;
        PlayerStats.LoseHealth(amount);
        return true;
    }

    void ExecuteChip(Weapon weapon, bool special, AttackDamage damage)
    {
        var config = Mechanics(weapon);
        Vector3 origin = cat.position;
        Vector3 direction = cat.forward;
        var source = executingWeapon;
        if (weapon.variant == 2)
        {
            float fraction = Mathf.Clamp01(specialCharge / Mathf.Max(.01f, config.chargeTime));
            int count = special ? Mathf.Max(1, Mathf.CeilToInt(config.allInBarrageCount * Mathf.Lerp(.35f, 1, fraction))) : config.allInBurstCount;
            if (recordEcho) RecordAfterimageAttack(() => StartChipBurst(origin, direction, source, config, damage, special, count, true));
            StartChipBurst(origin, direction, source, config, damage, special, count, false);
            return;
        }
        if (special)
        {
            Vector3 destination = LimitPlayer(origin + direction * config.chipThrowDistance) + Vector3.up * .2f;
            if (recordEcho) RecordAfterimageAttack(() => ThrowChipZone(origin, destination, source, config, damage));
            ThrowChipZone(origin, destination, source, config, damage);
            return;
        }
        if (weapon.variant == 0)
        {
            damage *= 1 + weapon.contracts * config.contractDamagePerStack;
        }
        if (weapon.variant == 1)
        {
            damage += weapon.copiedChipDamage;
            weapon.copiedChipDamage = 0;
            weapon.lastChipDamage = 0;
        }
        AttackDamage shotDamage = damage;
        if (recordEcho) RecordAfterimageAttack(() => FireChip(weapon, origin, direction, source, config, shotDamage, true));
        FireChip(weapon, origin, direction, source, config, shotDamage, false);
    }

    void StartChipBurst(Vector3 origin, Vector3 direction, CasinoBalance.WeaponTuning source, CasinoWeaponMechanics config,
        AttackDamage damage, bool radial, int count, bool echo)
    {
        chipEffects.Add(new ChipEffect
        {
            position = origin, direction = direction, source = source, config = config,
            damage = damage / 23, radial = radial, count = count, fixedOrigin = echo
        });
    }

    void ThrowChipZone(Vector3 origin, Vector3 destination, CasinoBalance.WeaponTuning source,
        CasinoWeaponMechanics config, AttackDamage damage)
    {
        var body = Effect(source?.deployedModel, PrimitiveType.Cylinder, "契约筹码旋刃",
            origin + Vector3.up * .2f, new Vector3(2, .12f, 2), Vector3.one, Gold);
        chipEffects.Add(new ChipEffect
        {
            body = body, source = source, config = config, destination = destination,
            damage = damage * config.chipZoneDamageScale
        });
    }

    void FireChip(Weapon weapon, Vector3 origin, Vector3 direction, CasinoBalance.WeaponTuning source,
        CasinoWeaponMechanics config, AttackDamage damage, bool echo)
    {
        Shot shot = Fire(origin + direction * .6f, direction, config.chipSpeed, damage, false,
            source: source, recordForAfterimage: false);
        TintChip(shot, config);
        shot.chipEcho = echo;
        if (weapon.variant >= 0) shot.chipOwner = weapon;
        if (weapon.variant == 0) shot.chipHits = new HashSet<Enemy>();
        if (weapon.variant == 1 && !echo) shot.chipSequence = ++weapon.chipSequence;
    }

    static void TintChip(Shot shot, CasinoWeaponMechanics config)
    {
        if (config.chipColors == null || config.chipColors.Length == 0) return;
        Color color = config.chipColors[Random.Range(0, config.chipColors.Length)];
        var tint = new MaterialPropertyBlock();
        foreach (Renderer renderer in shot.body.GetComponentsInChildren<Renderer>())
        {
            renderer.GetPropertyBlock(tint);
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_Color", color);
            renderer.SetPropertyBlock(tint);
        }
    }

    bool ResolveChipHit(Shot shot, Enemy enemy)
    {
        float dealt = HitEnemy(enemy, shot.damage, shot.source, shot.velocity);
        Weapon weapon = shot.chipOwner;
        if (weapon.variant == 1)
        {
            if (!shot.chipEcho && weapon.chipSequence == shot.chipSequence) weapon.lastChipDamage = dealt;
            return true;
        }
        var config = shot.source?.mechanics ?? defaultMechanics;
        if (!shot.chipEcho && dealt > 0) Heal(config.healthCost * config.healFractionPerHit);
        shot.chipHits.Add(enemy);
        if (shot.chipHits.Count >= config.vampiricTargets) return true;
        Enemy next = Nearest(enemy.body.position, config.bounceRange, shot.chipHits);
        if (next == null) return true;
        Vector3 offset = next.body.position - enemy.body.position;
        offset.y = 0;
        shot.body.position = enemy.body.position + Vector3.up * .48f;
        shot.velocity = offset.normalized * shot.velocity.magnitude;
        shot.life = 1.65f;
        return false;
    }

    void UpdateChipEffects(float dt)
    {
        for (int i = chipEffects.Count - 1; i >= 0; i--)
        {
            ChipEffect effect = chipEffects[i];
            var config = effect.config;
            if (effect.body)
            {
                effect.body.Rotate(0, 540 * dt, 0);
                if (effect.endsAt == 0)
                {
                    effect.body.position = Vector3.MoveTowards(effect.body.position, effect.destination, config.chipSpeed * dt);
                    if (effect.body.position != effect.destination) continue;
                    effect.endsAt = Time.time + config.chipZoneDuration;
                }
                if (Time.time >= effect.endsAt)
                {
                    Destroy(effect.body.gameObject);
                    chipEffects.RemoveAt(i);
                }
                else if (Time.time >= effect.nextAt)
                {
                    effect.nextAt = Time.time + config.chipZoneInterval / PlayerStats.Get(CasinoStat.AttackSpeed);
                    float radius = config.chipZoneRadius * PlayerStats.Get(CasinoStat.Range) * (effect.source?.rangeMultiplier ?? 1) * RangeRuleMultiplier;
                    Vector3 center = effect.destination;
                    center.y = 0;
                    Flash(center, radius * 2, Gold, .16f);
                    for (int j = enemies.Count - 1; j >= 0; j--)
                        if (Vector3.Distance(enemies[j].body.position, center) <= radius)
                            HitEnemy(enemies[j], effect.damage * (1 + ExtraSummons(effect.source)), effect.source,
                                enemies[j].body.position - center);
                }
                continue;
            }
            if (Time.time < effect.nextAt) continue;
            Vector3 origin = effect.radial && !effect.fixedOrigin ? cat.position : effect.position;
            float angle = effect.radial ? 137.5f * effect.fired : Random.Range(-config.allInSpread, config.allInSpread) * .5f;
            Vector3 direction = Quaternion.Euler(0, angle, 0) * effect.direction;
            float roll = Random.Range(Mathf.RoundToInt(config.chipDamage.x), Mathf.RoundToInt(config.chipDamage.y) + 1);
            TintChip(Fire(origin, direction, config.chipSpeed, roll * effect.damage, false, source: effect.source), config);
            effect.nextAt = Time.time + (effect.radial ? config.allInBarrageInterval : config.allInBurstInterval);
            if (++effect.fired >= effect.count) chipEffects.RemoveAt(i);
        }
    }
}
