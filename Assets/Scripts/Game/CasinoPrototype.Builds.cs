using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

public sealed partial class CasinoPrototype
{
    public enum Relic { SpringFist, Frenzy, Tempo, ElementalBurst, Afterimage, MultiHand, DashRush }

    readonly HashSet<Relic> relics = new HashSet<Relic>();
    enum RelicSource { LevelReward, BarPurchase, Training }
    readonly Dictionary<Relic, RelicSource> relicSources = new Dictionary<Relic, RelicSource>();

    bool AcquireRelic(Relic relic, RelicSource source)
    {
        if (!Enum.IsDefined(typeof(Relic), relic) || (source == RelicSource.Training && !gym) || !relics.Add(relic)) return false;
        relicSources[relic] = source;
        if (source != RelicSource.Training) Discover("relic." + relic);
        return true;
    }

    string RelicSourceDescription(Relic relic)
    {
        RelicSource source;
        return relicSources.TryGetValue(relic, out source) ? CasinoText.T("hud.relic.source", CasinoText.T("relic.source." + source.ToString().ToLowerInvariant())) : "";
    }
    readonly HashSet<Enemy> dashTargets = new HashSet<Enemy>();
    readonly List<Vector3> elementalBursts = new List<Vector3>();
    readonly Dictionary<Weapon, float> multiHandNextAttack = new Dictionary<Weapon, float>();
    readonly Queue<(float at, Vector3 position, Quaternion rotation)> echoPoses = new Queue<(float, Vector3, Quaternion)>();
    readonly Queue<(float at, Action replay)> echoAttacks = new Queue<(float, Action)>();
    readonly Queue<(float start, float end)> echoWindows = new Queue<(float, float)>();
    (float at, Vector3 position, Quaternion rotation) echoPose;
    Transform afterimage;
    Transform mouseHelperModel;
    bool recordEcho, multiHandActive;
    float dashBoostUntil;
    float frenzyUntil, frenzyPenaltyUntil, frenzyReadyAt;
    float tempoStartedAt, tempoLastAttackAt, tempoPreviousInterval;

    bool Owns(Relic relic) => relics.Contains(relic);
    static string RelicName(Relic relic) => CasinoText.T("relic." + relic.ToString().ToLowerInvariant());

    void ResetBuildRoom()
    {
        dashTargets.Clear();
        elementalBursts.Clear();
        multiHandNextAttack.Clear();
        multiHandActive = recordEcho = false;
        echoAttacks.Clear();
        echoPoses.Clear();
        echoWindows.Clear();
        afterimage = null;
        dashBoostUntil = 0;
        tempoLastAttackAt = float.NegativeInfinity;
        tempoPreviousInterval = 0;
    }

    void PierceDash(Vector3 from, Vector3 to)
    {
        float damage = balance.piercingDashDamage * FrenzyMultiplier();
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = enemies[i];
            if (SegmentDistance(enemy.body.position, from, to) > balance.piercingDashRadius || !dashTargets.Add(enemy))
                continue;
            HitEnemy(enemy, damage, hitDirection: to - from);
            DashRuleImpact(enemy, to - from);
        }
    }

    Transform SpawnMouseHelper()
    {
        Color black = new Color(.025f, .025f, .03f);
        GameObject prefab = VisualSource("召唤帮手", art ? art.familiar : null);
        var mouse = new GameObject("黑色撕咬鼠").transform;
        mouse.SetParent(actors, false);
        mouse.localPosition = Sigil + Vector3.up * .25f;
        mouseHelperModel = new GameObject("黑鼠模型").transform;
        mouseHelperModel.SetParent(mouse, false);
        if (!AddVisual(prefab, mouseHelperModel))
        {
            Box("身体", Vector3.zero, new Vector3(.38f, .24f, .53f), black, mouseHelperModel);
            Box("左耳", new Vector3(-.14f, .16f, .15f), new Vector3(.13f, .13f, .12f), black, mouseHelperModel);
            Box("右耳", new Vector3(.14f, .16f, .15f), new Vector3(.13f, .13f, .12f), black, mouseHelperModel);
            Box("尾巴", new Vector3(0, -.05f, -.4f), new Vector3(.055f, .045f, .28f), black, mouseHelperModel);
        }
        // Tint instance renderers, including imported models, without editing shared materials.
        var properties = new MaterialPropertyBlock();
        foreach (Renderer renderer in mouseHelperModel.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.name == "生物描边网格" || renderer is ParticleSystemRenderer || renderer is TrailRenderer) continue;
            for (int i = 0; i < renderer.sharedMaterials.Length; i++)
            {
                renderer.GetPropertyBlock(properties, i);
                properties.SetColor("_BaseColor", black);
                properties.SetColor("_Color", black);
                properties.SetColor("_EmissionColor", Color.black);
                renderer.SetPropertyBlock(properties, i);
            }
        }
        mouseHelperModel.gameObject.AddComponent<CasinoCreatureOutline>();
        helperAt = Time.time;
        return mouse;
    }

    void UpdateMouseHelper(float dt)
    {
        if (!helper) return;
        Enemy target = Nearest(helper.position, 1000);
        if (target == null)
        {
            if (mouseHelperModel) mouseHelperModel.localPosition = Vector3.zero;
            return;
        }
        Vector3 destination = target.body.position;
        destination.y = helper.position.y;
        Vector3 direction = destination - helper.position;
        float distance = direction.magnitude;
        float reach = Mathf.Max(.1f, balance.mouseBiteRange);
        if (distance > .001f)
        {
            helper.rotation = Quaternion.LookRotation(direction / distance);
            float step = Mathf.Min(Mathf.Max(0, distance - reach), Mathf.Max(0, dt) * balance.mouseMoveSpeed);
            helper.position += direction / distance * step;
            distance -= step;
        }
        if (distance <= reach + .001f && Time.time >= helperAt)
        {
            helperAt = Time.time + Mathf.Max(.05f, balance.mouseBiteInterval);
            HitEnemy(target, new AttackDamage(balance.mouseBiteDamage, false), hitDirection: direction);
        }
        if (mouseHelperModel)
        {
            float bite = Mathf.Clamp01((helperAt - Time.time) / Mathf.Max(.05f, balance.mouseBiteInterval));
            mouseHelperModel.localPosition = new Vector3(0,
                distance > reach ? Mathf.Abs(Mathf.Sin(Time.time * 38)) * .025f : 0,
                Mathf.Sin(bite * Mathf.PI) * .11f);
        }
    }

    float FrenzyMultiplier()
    {
        if (Time.time < frenzyUntil) return balance.frenzyMultiplier;
        return Time.time < frenzyPenaltyUntil ? balance.frenzyPenaltyMultiplier : 1f;
    }

    float AttackSpeed()
    {
        float speed = PlayerStats.Get(CasinoStat.AttackSpeed);
        if (Owns(Relic.Tempo))
            speed *= Mathf.Lerp(balance.tempoStartMultiplier, balance.tempoEndMultiplier,
                Mathf.Clamp01((Time.time - tempoStartedAt) / balance.tempoRampSeconds));
        return Mathf.Max(.05f, speed);
    }

    float WeaponAttackSpeed(Weapon weapon) => AttackSpeed() *
        (weapon.energy <= 0 ? Mathf.Clamp(balance.lowPowerAttackSpeedMultiplier, .01f, 1f) : 1f);

    void UpdateBuildInput(Keyboard keys, bool still)
    {
        if (keys != null && keys.qKey.wasPressedThisFrame && Owns(Relic.Frenzy) && Time.time >= frenzyReadyAt)
        {
            frenzyUntil = Time.time + balance.frenzyDuration;
            frenzyPenaltyUntil = frenzyUntil + balance.frenzyPenaltyDuration;
            frenzyReadyAt = frenzyPenaltyUntil + balance.frenzyCooldown;
        }

        if (keys != null && keys.eKey.wasPressedThisFrame && !InExitRoom && !InBarRoom && Owns(Relic.MultiHand) && !multiHandActive &&
            bag.Exists(CanUseMultiHand))
        {
            multiHandActive = true;
            multiHandNextAttack.Clear();
            charge = specialCharge = 0;
        }
        if (!multiHandActive) return;

        foreach (Weapon weapon in bag)
        {
            if (!CanUseMultiHand(weapon)) continue;
            if (multiHandNextAttack.TryGetValue(weapon, out float ready) && Time.time < ready) continue;
            if (!CheckMagazine(weapon)) continue;
            float interval = AttackWith(weapon, false, still, multiHand: true);
            multiHandNextAttack[weapon] = Time.time + interval;
            if (enemies.Count == 0) break;
        }
        if (bag.Exists(CanUseMultiHand)) return;

        multiHandActive = false;
        if (bag.Exists(weapon => weapon.energy > 0)) return;
        Weapon refill = bag[Random.Range(0, bag.Count)];
        refill.energy = MaxEnergy(refill);
    }

    bool CanUseMultiHand(Weapon weapon) =>
        weapon.energy > 0 && (!Is(weapon, 3, 0) || PlayerStats.Health > Mechanics(weapon).healthCost);

    void TrackElementalBurst(Enemy enemy, float dealt, CasinoBalance.WeaponTuning source)
    {
        if (!Owns(Relic.ElementalBurst) || dealt <= 0 || source == null ||
            (source.tags & WeaponTags.Elemental) == 0 || Time.time < enemy.elementalBurstReadyAt) return;
        enemy.elementalDamage += dealt;
        if (enemy.elementalDamage < balance.elementalBurstThreshold) return;
        enemy.elementalDamage = 0;
        enemy.elementalBurstReadyAt = Time.time + balance.elementalBurstCooldown;
        elementalBursts.Add(enemy.body.position);
    }

    void UpdateBuildEffects()
    {
        UpdateAfterimage();
        foreach (Vector3 center in elementalBursts)
        {
            Flash(center, balance.elementalBurstRadius * 2, Purple, .22f);
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (Vector3.Distance(center, enemies[i].body.position) <= balance.elementalBurstRadius)
                    HitEnemy(enemies[i], balance.elementalBurstDamage * FrenzyMultiplier(),
                        hitDirection: enemies[i].body.position - center);
        }
        elementalBursts.Clear();
    }

    void StartAfterimage()
    {
        if (!Owns(Relic.Afterimage)) return;
        float start = Time.time + balance.afterimageDelay;
        echoWindows.Enqueue((start, start + balance.afterimageLifetime));
    }

    void RecordAfterimageAttack(Action replay)
    {
        if (recordEcho) echoAttacks.Enqueue((Time.time + balance.afterimageDelay, replay));
    }

    void UpdateAfterimage()
    {
        if (!Owns(Relic.Afterimage)) return;
        float now = Time.time;
        echoPoses.Enqueue((now, cat.position, cat.rotation));
        while (echoPoses.Count > 0 && echoPoses.Peek().at <= now - balance.afterimageDelay)
            echoPose = echoPoses.Dequeue();
        while (echoAttacks.Count > 0 && echoAttacks.Peek().at <= now)
            echoAttacks.Dequeue().replay();

        while (echoWindows.Count > 0 && echoWindows.Peek().end <= now)
            echoWindows.Dequeue();
        bool visible = echoWindows.Count > 0 && echoWindows.Peek().start <= now;
        if (visible && !afterimage)
        {
            afterimage = Effect(VisualSource("主角猫", art ? art.cat : null), PrimitiveType.Cube, "残影",
                echoPose.position, new Vector3(.75f, .7f, .75f), Vector3.one, Purple);
            afterimage.gameObject.AddComponent<CasinoCreatureOutline>();
            var tint = new MaterialPropertyBlock();
            Color color = new Color(.48f, .29f, .86f);
            foreach (Renderer renderer in afterimage.GetComponentsInChildren<Renderer>())
            {
                renderer.GetPropertyBlock(tint);
                tint.SetColor("_BaseColor", color);
                tint.SetColor("_Color", color);
                renderer.SetPropertyBlock(tint);
            }
        }
        if (!afterimage) return;
        afterimage.gameObject.SetActive(visible);
        if (visible) afterimage.SetPositionAndRotation(echoPose.position, echoPose.rotation);
    }
}
