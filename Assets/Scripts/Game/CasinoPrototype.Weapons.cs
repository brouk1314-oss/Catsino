using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class CasinoPrototype
{
    static readonly string[][] VariantNames =
    {
        new[] { "真的很长的剑", "剑盾", "双刃枪剑", "黑洞剑" },
        new[] { "冲锋手枪", "万能钥匙", "电磁风暴" },
        new[] { "雷电法杖", "黑魔法杖", "圣光法杖" },
        new[] { "吸血筹码", "老千筹码", "梭哈筹码" },
        new[] { "小恶魔龙", "三头地狱犬" }
    };

    sealed class WeaponEmitter
    {
        public Transform body;
        public float expires, nextShot;
        public AttackDamage damage;
        public bool lightning;
        public CasinoBalance.WeaponTuning source;
    }

    readonly List<WeaponEmitter> emitters = new List<WeaponEmitter>();
    sealed class ShieldFlight
    {
        public Transform body;
        public Vector3 origin, heading;
        public Enemy target;
        public CasinoBalance.WeaponTuning source;
        public AttackDamage damage;
        public bool echo;
        public readonly HashSet<Enemy> hits = new HashSet<Enemy>();
    }

    readonly List<ShieldFlight> shieldFlights = new List<ShieldFlight>();
    ShieldFlight flyingShield;
    Transform rouletteRing;
    float specialCharge, rouletteTime, rouletteSpin, rouletteEffectUntil;
    int rouletteEffect, bankedPoints;
    string rouletteMessage;
    static readonly CasinoWeaponMechanics defaultMechanics = new CasinoWeaponMechanics();
    CasinoWeaponMechanics Mechanics(Weapon w) => Tuning(w)?.mechanics ?? defaultMechanics;
    int ExtraSummons(CasinoBalance.WeaponTuning tuning) =>
        tuning != null && (tuning.tags & WeaponTags.Summon) != 0
            ? Mathf.Clamp(Mathf.FloorToInt(PlayerStats.Get(CasinoStat.ExtraSummons)), 0, 20) : 0;

    static bool Is(Weapon w, int type, int variant) => w.type == type && w.variant == variant;

    bool UsesLeftCharge(Weapon w) => Is(w, 0, 1) || Is(w, 0, 2) || Is(w, 2, 1);

    void ResetWeaponRoom()
    {
        emitters.Clear();
        ResetChips();
        rouletteRing = null;
        flyingShield = null;
        shieldFlights.Clear();
        specialCharge = rouletteSpin = rouletteEffectUntil = 0;
        rouletteTime = balance.bossSpinInterval;
        rouletteMessage = "";
        foreach (Weapon w in bag)
        {
            w.rounds = 0;
            w.reloadAt = w.orbitAt = w.specialAt = 0;
            w.orbit = null;
            w.extraOrbits.Clear();
        }
        if (!boss) return;

        rouletteRing = new GameObject("轮盘魔 · 转动外圈").transform;
        rouletteRing.SetParent(actors, false);
        rouletteRing.position = CombatCenter;
        for (int i = 0; i < 36; i++)
        {
            float angle = i * Mathf.PI / 18;
            Box("轮盘格", new Vector3(Mathf.Cos(angle) * 6.5f, .035f, Mathf.Sin(angle) * 6.5f),
                new Vector3(.54f, .045f, .54f), i % 3 == 0 ? Gold : i % 2 == 0 ? Red : Purple, rouletteRing);
        }
    }

    void HandleWeaponInput(Mouse mouse, float dt, bool still)
    {
        Weapon w = bag[slot];
        var config = Mechanics(w);
        bool leftCharge = UsesLeftCharge(w);
        if (leftCharge && mouse.leftButton.isPressed) charge += dt;
        bool rightCharge = Is(w, 0, 3) || Is(w, 1, 2) || Is(w, 2, 2) || Is(w, 3, 0) || Is(w, 3, 2);
        if (rightCharge && mouse.rightButton.isPressed)
        {
            specialCharge += dt;
            if (Is(w, 0, 3))
                foreach (Enemy enemy in enemies)
                    if (enemy.kind != Kind.Roulette && Vector3.Distance(enemy.body.position, cat.position) < config.voidPullRange)
                        enemy.body.position = Vector3.MoveTowards(enemy.body.position, cat.position, dt * config.voidPullSpeed);
        }
        bool special = rightCharge ? mouse.rightButton.wasReleasedThisFrame && specialCharge > 0 :
            Is(w, 1, 1) ? mouse.rightButton.isPressed : mouse.rightButton.wasPressedThisFrame;
        if (special && !Is(w, 0, 0) && !(Is(w, 0, 1) && flyingShield != null) &&
            (!(Is(w, 2, 2) || Is(w, 3, 0)) || specialCharge >= config.chargeTime) && Time.time >= w.specialAt)
        {
            if (Is(w, 3, 0) || Is(w, 3, 1)) UseChipUtility(w, config);
            else Attack(true, still);
        }
        if (!mouse.rightButton.isPressed) specialCharge = 0;

        bool automatic = !Is(w, 1, -1) && w.type != 3;
        bool primary = leftCharge ? mouse.leftButton.wasReleasedThisFrame && charge > 0 :
            automatic ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame;
        if (primary && Time.time >= w.nextAttackAt && CheckMagazine(w)) Attack(false, still);
        if (!mouse.leftButton.isPressed) charge = 0;
        if (mouse.leftButton.wasReleasedThisFrame) ReleaseCerberus(w);
    }

    void ReleaseCerberus(Weapon w)
    {
        if (!Is(w, 4, 1) || w.rounds == 0) return;
        w.rounds = 0;
        var tuning = Tuning(w);
        var config = Mechanics(w);
        Spread(config.cerberusFireballs + ExtraSummons(tuning), config.companionProjectileSpeed,
            WeaponPower(w, config.cerberusFireballDamage, tuning), source: tuning);
    }

    bool CheckMagazine(Weapon w)
    {
        var config = Mechanics(w);
        int capacity = Is(w, 2, 2) ? config.holyMagazine : Is(w, 4, -1) ? config.fireOrbMagazine : 0;
        if (capacity == 0) return true;
        if (w.reloadAt > Time.time) return false;
        if (++w.rounds >= capacity)
        {
            w.rounds = 0;
            w.reloadAt = Time.time + config.reloadTime;
        }
        return true;
    }

    static float Wear(Weapon w, bool special)
    {
        if (Is(w, 1, 2)) return special ? 40 : 5;
        if (Is(w, 1, 1) && special) return 26;
        if (!special && (Is(w, 1, 0) || Is(w, 2, 2) || Is(w, 4, -1))) return 5;
        return special ? 22 : 9;
    }

    static float AttackInterval(Weapon w, bool special)
    {
        if (special) return Is(w, 1, 1) ? .33f : .8f;
        if (Is(w, 1, 2)) return .085f;
        if (Is(w, 1, 0) || Is(w, 2, 2) || Is(w, 4, -1)) return .13f;
        if (Is(w, 4, 1)) return .16f;
        return w.type == 4 ? .56f : .29f;
    }

    void ExecuteWeapon(Weapon w, bool special, AttackDamage damage)
    {
        var config = Mechanics(w);
        switch (w.type)
        {
            case 0: ExecuteSword(w, special, damage); break;
            case 1: ExecuteGun(w, special, damage); break;
            case 2: ExecuteStaff(w, special, damage); break;
            case 3: ExecuteChip(w, special, damage); break;
            case 4:
                if (w.variant == 0) Fire(cat.position, cat.forward, config.meteorSpeed, damage, false, config.meteorRadius);
                else
                {
                    Slash(special ? config.specialSlashRange : w.variant < 0 ? config.flameReach : config.sawReach, damage, false);
                    if (w.variant == 1 && !special) w.rounds = 1;
                }
                break;
        }
    }

    void ExecuteSword(Weapon w, bool special, AttackDamage damage)
    {
        var config = Mechanics(w);
        if (special && w.variant == 1)
        {
            Vector3 origin = cat.position;
            Vector3 direction = cat.forward;
            var source = executingWeapon;
            Enemy target = AimTarget(origin, config.shieldAimRange);
            if (recordEcho) RecordAfterimageAttack(() => ThrowShield(origin, direction, damage, source, target, true));
            flyingShield = ThrowShield(origin, direction, damage, source, target, false);
            return;
        }
        if (special && w.variant < 0 || !special && charge > config.chargedLungeThreshold && (w.variant == 1 || w.variant == 2))
            cat.position = MovePlayerThroughMap(cat.position, cat.position + cat.forward * config.lungeDistance);

        if (w.variant == 0) Slash(config.longSwordRange, damage, false);
        else if (special && w.variant == 2) Slash(config.gunbladeSpecialRange, damage, false, config.gunbladePush);
        else if (special && w.variant == 3) Slash(config.specialSlashRange, damage * (1 + Mathf.Min(specialCharge, config.chargeTime)), true, config.voidPush);
        else Slash(special ? config.specialSlashRange : config.slashRange, w.variant == 2 ? damage * config.gunbladeDamage : damage, false);
    }

    void ExecuteGun(Weapon w, bool special, AttackDamage damage)
    {
        var config = Mechanics(w);
        if (Is(w, 1, 2) && special)
        {
            Enemy target = AimTarget(cat.position, config.magneticAimRange);
            if (target != null) Strike(target, damage * (config.magneticChargeMultiplier + Mathf.Min(specialCharge, config.chargeTime)));
            return;
        }
        if (Is(w, 1, 2)) cat.position = MovePlayerThroughMap(cat.position, cat.position - cat.forward * config.recoil);
        int count = Is(w, 1, 0) ? (Random.value < config.scatterChance ? config.scatterCount : 1) : special ? config.scatterCount : 1;
        Spread(count, config.gunProjectileSpeed, damage);
    }

    void ExecuteStaff(Weapon w, bool special, AttackDamage damage)
    {
        var config = Mechanics(w);
        if (w.variant == 0)
        {
            if (special) { DeployEmitter(w, config.lightningDuration, damage, true); return; }
            Enemy target = AimTarget(cat.position, config.lightningAimRange);
            if (target != null) Strike(target, damage);
            if (Random.value < config.chainLightningChance)
            {
                var others = enemies.FindAll(e => e != target);
                for (int i = 0; i < config.lightningExtraTargets && others.Count > 0; i++)
                {
                    int index = Random.Range(0, others.Count);
                    Strike(others[index], damage * config.chainDamageScale);
                    others.RemoveAt(index);
                }
            }
            return;
        }
        if (w.variant == 1)
        {
            if (!special) FireDarkOrbs(config.darkOrbCount + ExtraSummons(executingWeapon) +
                Mathf.FloorToInt(Mathf.Min(charge, config.chargeTime) * config.darkOrbsPerChargeSecond), damage * config.darkOrbDamageScale, config);
            if (special || charge >= config.chargeTime)
                Fire(cat.position, cat.forward, config.largeOrbSpeed, damage, false, config.largeOrbRadius, config.largeOrbHoming);
            return;
        }
        if (w.variant == 2)
        {
            if (special) { DeployEmitter(w, config.holyDuration, damage, false); return; }
            Enemy target = AimTarget(cat.position, config.lightningAimRange);
            if (target != null) Strike(target, damage * config.holyStrikeDamageScale);
        }
        Spread(special ? config.scatterCount : 1, config.staffProjectileSpeed, damage, w.variant == 2 ? config.holyHoming : config.staffHoming);
    }

    void DeployEmitter(Weapon w, float duration, AttackDamage damage, bool lightning)
    {
        w.specialAt = Time.time + duration;
        Vector3 origin = cat.position;
        var source = executingWeapon;
        if (recordEcho) RecordAfterimageAttack(() => SpawnEmitter(origin, duration, damage, lightning, source));
        SpawnEmitter(origin, duration, damage, lightning, source);
    }

    void SpawnEmitter(Vector3 origin, float duration, AttackDamage damage, bool lightning, CasinoBalance.WeaponTuning source)
    {
        var body = Effect(source?.deployedModel, PrimitiveType.Cube, lightning ? "雷电炮塔" : "圣光法阵",
            origin + Vector3.up * .08f, lightning ? new Vector3(.45f, .9f, .45f) : new Vector3(1.8f, .06f, 1.8f),
            Vector3.one, lightning ? Purple : Gold);
        emitters.Add(new WeaponEmitter { body = body, expires = Time.time + duration, damage = damage,
            lightning = lightning, source = source });
    }

    void FireDarkOrbs(int count, AttackDamage damage, CasinoWeaponMechanics config)
    {
        var assigned = new HashSet<Enemy>();
        for (int i = 0; i < count; i++)
        {
            Enemy target = Nearest(cat.position, config.darkOrbAimRange, assigned);
            Vector3 direction = Quaternion.Euler(0, (i - (count - 1) * .5f) * 12, 0) * cat.forward;
            if (target != null)
            {
                assigned.Add(target);
                Vector3 offset = target.body.position - cat.position;
                if (offset.sqrMagnitude > .01f) direction = offset.normalized;
            }
            Fire(cat.position + direction * .6f, direction, config.darkOrbSpeed, damage, false, 0, config.darkOrbHoming);
        }
    }

    void Slash(float reach, AttackDamage damage, bool radial, float knockback = 0)
    {
        reach *= PlayerStats.Get(CasinoStat.Range) * (executingWeapon?.rangeMultiplier ?? 1) * RangeRuleMultiplier;
        Vector3 origin = cat.position;
        Vector3 forward = cat.forward;
        var source = executingWeapon;
        if (recordEcho) RecordAfterimageAttack(() => SlashAt(origin, forward, reach, damage, radial, knockback, source));
        SlashAt(origin, forward, reach, damage, radial, knockback, source);
    }

    void SlashAt(Vector3 origin, Vector3 forward, float reach, AttackDamage damage, bool radial,
        float knockback, CasinoBalance.WeaponTuning source)
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = enemies[i];
            Vector3 offset = enemy.body.position - origin;
            float radius = enemy.kind == Kind.Roulette ? 1.1f : .35f;
            if (offset.magnitude > reach + radius) continue;
            if (!radial && offset.sqrMagnitude > .01f && Vector3.Dot(offset.normalized, forward) <= .15f) continue;
            HitEnemy(enemy, damage, source, offset);
            if (knockback > 0 && enemy.hp > 0 && enemy.kind != Kind.Roulette)
                enemy.body.position = CasinoRoomCollision.Move(enemy.body.position, Clamp(enemy.body.position + offset.normalized * knockback), enemy: true);
        }
        CasinoBreakable.HitArc(origin,forward,reach,radial);
        Flash(origin + forward * (radial ? 0 : reach * .5f), radial ? reach * 2 : reach, Gold, .13f);
    }

    void Spread(int count, float velocity, AttackDamage damage, float homing = 0, CasinoBalance.WeaponTuning source = null)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 heading = Quaternion.Euler(0, (i - (count - 1) * .5f) * 12, 0) * cat.forward;
            Fire(cat.position + cat.forward * .6f, heading, velocity, count > 1 ? damage * .55f : damage, false, 0, homing, source);
        }
    }

    Enemy AimTarget(Vector3 origin, float range)
    {
        Enemy result = null;
        float best = .65f;
        foreach (Enemy enemy in enemies)
        {
            Vector3 delta = enemy.body.position - origin;
            if (delta.sqrMagnitude > range * range) continue;
            float value = Vector3.Dot(cat.forward, delta.normalized) - delta.magnitude * .01f;
            if (value <= best) continue;
            best = value;
            result = enemy;
        }
        return result;
    }

    Enemy Nearest(Vector3 origin, float range, HashSet<Enemy> excluded = null)
    {
        Enemy result = null;
        float best = range * range;
        foreach (Enemy enemy in enemies)
        {
            if (excluded != null && excluded.Contains(enemy)) continue;
            float distance = (enemy.body.position - origin).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            result = enemy;
        }
        return result;
    }

    void Strike(Enemy enemy, AttackDamage damage, CasinoBalance.WeaponTuning source = null)
    {
        source ??= executingWeapon;
        if (recordEcho) RecordAfterimageAttack(() => { if (enemies.Contains(enemy)) Strike(enemy, damage, source); });
        if (source == null || !source.hitEffect) Flash(enemy.body.position, 1.25f, Gold, .15f);
        HitEnemy(enemy, damage, source);
    }

    void SteerShot(Shot shot, Vector3 origin, float dt)
    {
        if (shot.homing <= 0) return;
        Enemy target = null;
        float best = .25f;
        Vector3 forward = shot.velocity.normalized;
        foreach (Enemy enemy in enemies)
        {
            Vector3 offset = enemy.body.position - origin;
            offset.y = 0;
            if (offset.sqrMagnitude > 64) continue;
            float score = Vector3.Dot(forward, offset.normalized) - offset.magnitude * .035f;
            if (score <= best) continue;
            best = score;
            target = enemy;
        }
        if (target == null) return;
        Vector3 desired = target.body.position - origin;
        desired.y = 0;
        float magnitude = shot.velocity.magnitude;
        shot.velocity = Vector3.RotateTowards(shot.velocity, desired.normalized * magnitude, shot.homing * dt, 0);
        if (shot.velocity.sqrMagnitude > 0) shot.body.rotation = Quaternion.LookRotation(shot.velocity);
    }

    void UpdateWeaponEffects(float dt)
    {
        UpdateFlyingShield(dt);
        for (int i = emitters.Count - 1; i >= 0; i--)
        {
            WeaponEmitter emitter = emitters[i];
            if (Time.time >= emitter.expires)
            {
                Destroy(emitter.body.gameObject);
                emitters.RemoveAt(i);
                continue;
            }
            var config = emitter.source?.mechanics ?? defaultMechanics;
            Enemy target = Nearest(emitter.body.position, config.emitterRange);
            if (target == null || Time.time < emitter.nextShot) continue;
            emitter.nextShot = Time.time + (emitter.lightning ? config.lightningInterval : config.holyInterval) / PlayerStats.Get(CasinoStat.AttackSpeed);
            int count = 1 + ExtraSummons(emitter.source);
            var assigned = new HashSet<Enemy>();
            for (int j = 0; j < count && target != null; j++)
            {
                assigned.Add(target);
                if (emitter.lightning) Strike(target, emitter.damage * config.lightningDamageScale, emitter.source);
                else
                {
                    Vector3 direction = target.body.position - emitter.body.position;
                    direction.y = 0;
                    Fire(emitter.body.position, direction.normalized, 14, emitter.damage * config.holyDamageScale, false, 0, 5, emitter.source, ignoreObstacles: true);
                }
                target = Nearest(emitter.body.position, config.emitterRange, assigned);
            }
        }
        UpdateChipEffects(dt);
        for (int i = 0; i < bag.Count; i++)
        {
            Weapon w = bag[i];
            bool shieldCompanion = Is(w, 0, 1);
            if (w.type != 4 && !shieldCompanion) continue;
            CasinoBalance.WeaponTuning tuning = Tuning(w);
            var config = Mechanics(w);
            if (!w.orbit)
            {
                w.orbit = Effect(tuning?.companionModel ?? (shieldCompanion ? tuning?.projectileModel : null), PrimitiveType.Cube, WeaponName(w),
                    cat.position, Vector3.one * .4f, Vector3.one, w.variant < 0 ? Gold : Red);
                if (!shieldCompanion) w.orbit.gameObject.AddComponent<CasinoCreatureOutline>();
            }
            bool active = shieldCompanion ? flyingShield == null : i != slot && !multiHandActive;
            w.orbit.gameObject.SetActive(active);
            int extraCount = !shieldCompanion && w.variant != 1 ? ExtraSummons(tuning) : 0;
            while (w.extraOrbits.Count < extraCount)
            {
                Transform orbit = Effect(tuning?.companionModel, PrimitiveType.Cube, WeaponName(w),
                    cat.position, Vector3.one * .4f, Vector3.one, Gold);
                orbit.gameObject.AddComponent<CasinoCreatureOutline>();
                w.extraOrbits.Add(orbit);
            }
            while (w.extraOrbits.Count > extraCount)
            {
                int last = w.extraOrbits.Count - 1;
                Destroy(w.extraOrbits[last].gameObject);
                w.extraOrbits.RemoveAt(last);
            }
            foreach (Transform orbit in w.extraOrbits) orbit.gameObject.SetActive(active);
            if (!active) continue;
            float angle = Time.time * 3;
            Vector3 offset = w.variant == 1 ? -cat.forward : new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            if (shieldCompanion) offset = ShieldDirection(config);
            w.orbit.position = cat.position + offset * config.companionDistance + Vector3.up * .6f;
            if (shieldCompanion) continue;
            for (int j = 0; j < extraCount; j++)
                w.extraOrbits[j].position = cat.position +
                    Quaternion.Euler(0, (j + 1) * 360f / (extraCount + 1), 0) * offset * config.companionDistance + Vector3.up * .6f;
            float reach = w.variant < 0 ? config.fireOrbRange : config.closeCompanionRange;
            Enemy target = Nearest(w.orbit.position, reach);
            if (target == null || Time.time < w.orbitAt) continue;
            w.orbitAt = Time.time + config.companionInterval * (tuning?.intervalMultiplier ?? 1) / WeaponAttackSpeed(w);
            AttackDamage damage = WeaponPower(w, config.companionDamage, tuning);
            w.energy = weaponGym ? MaxEnergy(w) : Mathf.Max(0, w.energy - config.companionWear * (tuning?.wearMultiplier ?? 1));
            CompanionAttack(w, w.orbit, target, damage, tuning, config);
            foreach (Transform orbit in w.extraOrbits)
            {
                target = Nearest(orbit.position, reach);
                if (target != null) CompanionAttack(w, orbit, target, damage, tuning, config);
            }
        }
    }

    void CompanionAttack(Weapon weapon, Transform orbit, Enemy target, AttackDamage damage, CasinoBalance.WeaponTuning tuning, CasinoWeaponMechanics config)
    {
        if (weapon.variant >= 0) Strike(target, damage, tuning);
        else
        {
            Vector3 direction = target.body.position - orbit.position;
            direction.y = 0;
            Fire(orbit.position, direction.normalized, config.companionProjectileSpeed, damage, false, 0, config.companionProjectileHoming, tuning);
        }
    }

    static Vector3 ShieldDirection(CasinoWeaponMechanics config) =>
        Quaternion.Euler(0, Time.time * config.shieldOrbitSpeed, 0) * Vector3.forward;

    bool BlockWithWeaponShield(Vector3 origin)
    {
        if (flyingShield != null) return false;
        Weapon weapon = bag.Find(w => Is(w, 0, 1));
        if (weapon == null) return false;
        Vector3 direction = origin - cat.position;
        direction.y = 0;
        var config = Mechanics(weapon);
        Vector3 shieldDirection = ShieldDirection(config);
        if (config.shieldBlockArc <= 0 || direction.sqrMagnitude < .001f ||
            Vector3.Angle(direction, shieldDirection) > config.shieldBlockArc * .5f)
            return false;
        Flash(cat.position + shieldDirection, 1.25f, Gold, .13f);
        return true;
    }

    void UpdateFlyingShield(float dt)
    {
        for (int i = shieldFlights.Count - 1; i >= 0; i--)
        {
            ShieldFlight flight = shieldFlights[i];
            if (!AdvanceShield(flight, dt)) continue;
            Destroy(flight.body.gameObject);
            if (flyingShield == flight) flyingShield = null;
            shieldFlights.RemoveAt(i);
        }
    }

    ShieldFlight ThrowShield(Vector3 origin, Vector3 direction, AttackDamage damage,
        CasinoBalance.WeaponTuning source, Enemy target, bool echo)
    {
        var flight = new ShieldFlight
        {
            body = Effect(source?.projectileModel, PrimitiveType.Cube, "飞盾", origin + Vector3.up * .55f,
                new Vector3(.55f, .22f, .55f), Vector3.one, Gold),
            origin = origin, heading = direction, damage = damage, source = source, target = target, echo = echo
        };
        shieldFlights.Add(flight);
        return flight;
    }

    bool AdvanceShield(ShieldFlight flight, float dt)
    {
        var config = flight.source?.mechanics ?? defaultMechanics;
        if (flight.target != null && !enemies.Contains(flight.target))
            flight.target = Nearest(flight.body.position, config.shieldBounceRange, flight.hits);
        Vector3 home = flight.echo ? flight.origin : cat.position;
        Vector3 destination = (flight.target != null ? flight.target.body.position : home) + Vector3.up * .55f;
        bool outbound = flight.target == null && flight.heading != Vector3.zero;
        if (outbound) destination += flight.heading * config.shieldMissDistance;
        flight.body.position = Vector3.MoveTowards(flight.body.position, destination,
            config.shieldSpeed * Mathf.Max(.05f, flight.source?.projectileSpeedMultiplier ?? 1) * dt);
        if (Vector3.Distance(flight.body.position, destination) > .12f) return false;
        flight.heading = Vector3.zero;
        if (outbound) return false;
        if (flight.target == null) return true;
        flight.hits.Add(flight.target);
        Strike(flight.target, flight.damage, flight.source);
        flight.target = flight.hits.Count < config.shieldTargets
            ? Nearest(flight.body.position, config.shieldBounceRange, flight.hits) : null;
        return false;
    }

    Vector3 MovePlayerThroughMap(Vector3 from, Vector3 target)
    {
        if(dungeon==null)return CasinoRoomCollision.Move(from,LimitPlayer(target));
        int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,target)/.25f));
        Vector3 step=(target-from)/count;
        for(int i=0;i<count;i++)
        {
            Vector3 next=CasinoRoomCollision.Move(from,dungeon.Clamp(from+step));
            if(dungeonCombatRoom>=0)
                foreach(var gate in dungeonDoors)
                    if(gate && gate.room==dungeonCombatRoom)next=gate.SweepExit(from,next);
            from=dungeon.Clamp(next);
        }
        return from;
    }

    Vector3 LimitPlayer(Vector3 position) => boss ? CombatCenter + Vector3.ClampMagnitude(Clamp(position) - CombatCenter, 6.25f) : Clamp(position);

    AttackDamage WeaponPower(Weapon weapon, float baseDamage, CasinoBalance.WeaponTuning tuning)
        => RollAttackDamage(WeaponDamageBeforeCritical(weapon, baseDamage, tuning), weapon.energy <= 0);

    float WeaponDamageBeforeCritical(Weapon weapon, float baseDamage, CasinoBalance.WeaponTuning tuning)
    {
        WeaponTags tags = tuning?.tags ?? (weapon.type == 0 ? WeaponTags.Melee :
            weapon.type == 2 ? WeaponTags.Elemental : WeaponTags.Ranged);
        float damage = baseDamage * PlayerStats.WeaponDamageMultiplier(tags, balance.damagePercentPerPoint) * (tuning?.damageMultiplier ?? 1) *
            balance.RarityDamageMultiplier(weapon.rarity) *
            (weapon.energy > 0 ? 1 : balance.brokenDamageMultiplier) * FrenzyMultiplier();
        return damage * DamageRuleMultiplier;
    }

    void UpdateRoulette(float dt)
    {
        if (!boss || !rouletteRing) return;
        rouletteTime -= dt;
        if (rouletteTime <= 0 && rouletteSpin <= 0)
        {
            rouletteTime = balance.bossSpinInterval;
            rouletteSpin = 1.5f;
        }
        if (rouletteSpin <= 0) return;
        rouletteRing.Rotate(0, rouletteSpin * 220 * dt, 0, Space.Self);
        rouletteSpin -= dt;
        if (rouletteSpin > 0) return;
        rouletteEffect = Random.Range(0, 3);
        rouletteEffectUntil = Time.time + 8;
        rouletteMessage = rouletteEffect == 0 ? "boss.gold" :
            rouletteEffect == 1 ? "boss.red" : "boss.purple";
        if (rouletteEffect != 1) return;
        for (int i = 0; i < 16; i++)
            Fire(CombatCenter, Quaternion.Euler(0, 22.5f * i, 0) * Vector3.forward, 6.5f, 9, true);
    }
}
