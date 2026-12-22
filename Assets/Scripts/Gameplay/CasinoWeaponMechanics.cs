using System;
using UnityEngine;

[Serializable]
public sealed class CasinoWeaponMechanics
{
    [Header("近战")]
    [Min(0)] public float slashRange = 2.1f, specialSlashRange = 3.3f, longSwordRange = 7.5f;
    [Min(0)] public float lungeDistance = 2.1f, gunbladeDamage = 2, gunbladePush = 2.5f, gunbladeSpecialRange = 2.4f;
    [Min(0)] public float voidPullRange = 7, voidPullSpeed = 4, voidPush = 2.8f;
    [Min(0)] public float chargedLungeThreshold = .15f;
    [Header("剑盾")]
    [Min(1)] public int shieldTargets = 3;
    [Min(0)] public float shieldSpeed = 17, shieldAimRange = 9, shieldBounceRange = 8;
    [Range(0, 360)] public float shieldBlockArc = 100;
    [Min(0)] public float shieldOrbitSpeed = 120, shieldMissDistance = 3;

    [Header("枪械与法杖")]
    [Range(0, 1)] public float scatterChance = .025f, chainLightningChance = .12f;
    [Min(1)] public int scatterCount = 5;
    [Min(0)] public int lightningExtraTargets = 2;
    [Min(0)] public float recoil = .28f, chargeTime = 1.25f, reloadTime = 1.1f;
    [Min(1)] public int holyMagazine = 10, fireOrbMagazine = 8;
    [Min(.01f)] public float lightningDuration = 10, holyDuration = 15;
    [Min(.01f)] public float lightningInterval = .72f, holyInterval = .38f;
    [Min(0)] public float lightningDamageScale = .5f, holyDamageScale = .45f, emitterRange = 18;
    [Min(0)] public float lightningAimRange = 12, chainDamageScale = .7f, holyStrikeDamageScale = .25f;
    [Min(0)] public float magneticAimRange = 14, magneticChargeMultiplier = 2;
    [Min(0)] public float gunProjectileSpeed = 22, staffProjectileSpeed = 12, staffHoming = 1.4f, holyHoming = 4;
    [Min(1)] public int darkOrbCount = 3;
    [Min(0)] public float darkOrbsPerChargeSecond = 3, darkOrbDamageScale = .36f;
    [Min(0)] public float darkOrbSpeed = 11, darkOrbHoming = 3.8f, darkOrbAimRange = 10;
    [Min(0)] public float largeOrbSpeed = 10, largeOrbRadius = 2.2f, largeOrbHoming = 2.5f;

    [Header("契约筹码")]
    public Color[] chipColors = { new Color(1, .7f, .25f), new Color(.9f, .22f, .28f), new Color(.3f, .68f, 1) };
    [Min(.01f)] public float chipSpeed = 12, chipZoneDuration = 4, chipZoneInterval = .35f;
    [Min(0)] public float chipZoneRadius = 2.6f, chipThrowDistance = 8, chipZoneDamageScale = .35f;
    [Min(0)] public float healthCost = 4, healFractionPerHit = .5f, contractDamagePerStack = .25f, bounceRange = 8;
    [Min(1)] public int vampiricTargets = 3, maxContracts = 3;
    public Vector2 copyMultiplier = new Vector2(.5f, 1.5f);
    public Vector2 chipDamage = new Vector2(1, 10);
    [Min(1)] public int allInBurstCount = 6, allInBarrageCount = 36;
    [Min(.01f)] public float allInBurstInterval = .045f, allInBarrageInterval = .035f;
    [Min(0)] public float allInSpread = 55;
    [Min(0), InspectorName("All In Minimum Energy Cost")] public float allInMinimumWear = 35;

    [Header("僚机")]
    [Min(0)] public float companionDamage = 10;
    [Min(0), InspectorName("Companion Energy Cost")] public float companionWear = 4;
    [Min(0)] public float fireOrbRange = 6, closeCompanionRange = 2.3f, companionDistance = 1.2f;
    [Min(.01f)] public float companionInterval = .8f;
    [Min(1)] public int cerberusFireballs = 3;
    [Min(0)] public float cerberusFireballDamage = 8;
    [Min(0)] public float flameReach = 2.65f, sawReach = 2.1f, meteorSpeed = 10, meteorRadius = 2.4f;
    [Min(0)] public float companionProjectileSpeed = 12, companionProjectileHoming = 1.4f;
}
