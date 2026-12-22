using UnityEngine;

[CreateAssetMenu(menuName = "九命猫/V0.3 流程配置")]
public sealed class CasinoRunSettings : ScriptableObject
{
    [Header("地图 · 战斗、事件、商店权重")]
    public Vector3 nodeWeights = new Vector3(65, 20, 15);
    [Range(0, 1)] public float eliteChance = .15f;
    [Header("金币与商店 · 原型占位数值")]
    [Min(0)] public int startingGold = 30, enemyGold = 2, battleGold = 10, bossGold = 100;
    [Min(1)] public int rerollBaseCost = 10, shopWeaponCost = 30, shopRelicCost = 45;
    [Min(0)] public int eventGold = 15;
    [Min(0)] public float eventHealthCost = 10;
    [Header("老虎机效果 · 百分比使用小数")]
    public float damageBuff = .25f, defenseBuff = 4, speedBuff = .2f, criticalBuff = .1f, goldBuff = .25f;
    public float damageDebuff = .2f, speedDebuff = .2f, bloodDebtPerSecond = 1, rangeDebuff = .2f;
    [InspectorName("Energy Cost Debuff")] public float wearDebuff = .5f;
    public float stillDamagePerSecond = .15f, stillDamageLimit = .65f;
    public float fireInterval = 5, fireWarning = 1, fireDuration = 2, fireRadius = 1.7f, fireDamage = 8;
    [Header("永久成长与难度 · 原型占位数值")]
    [Min(1)] public int scorePerPoint = 100, skillBaseCost = 2, skillMaxLevel = 10, difficultyCount = 3;
    public float healthPerSkill = 5, damagePointsPerSkill = 2;
    public float difficultyHealthStep = .25f, difficultyGoldStep = .2f, difficultyRerollStep = .25f;

}
