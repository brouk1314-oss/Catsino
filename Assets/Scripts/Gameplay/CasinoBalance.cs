using UnityEngine;

public enum WeaponRarity { White, Green, Blue, Orange }
[System.Flags]
public enum WeaponTags { None = 0, Melee = 1, Ranged = 2, Elemental = 4, Summon = 8 }

public sealed class CasinoBalance : ScriptableObject
{
    public const string ResourceName = "CasinoBalance";

    public enum NormalEnemy
    {
        [InspectorName("扑克牌堆")] Cards = 0,
        [InspectorName("六面骰子")] Dice = 1,
        [InspectorName("筹码怪")] Chip = 2,
        [InspectorName("天平")] Scale = 3,
        [InspectorName("普通赌场看守")] Guard = 4,
        [InspectorName("重型赌场看守")] Bruiser = 5
    }

    public enum EnemySpawnMode
    {
        [InspectorName("随机抽取")] Random,
        [InspectorName("按名单顺序")] InOrder
    }

    [System.Serializable]
    public struct EnemyEntry
    {
        public NormalEnemy type;
    }

    [System.Serializable]
    public sealed class FloorEncounter
    {
        [Min(1)] public int enemyCount = 3;
        [Min(0)] public int extraEnemies = 2;
        public EnemySpawnMode spawnMode;
        public EnemyEntry[] enemies;
    }

    [System.Serializable]
    public sealed class WeaponTuning
    {
        public string weapon;
        public WeaponTags tags;
        [Header("武器数值")]
        [Min(-1), Tooltip("-1 使用原始伤害。")] public float baseDamage = -1;
        [UnityEngine.Serialization.FormerlySerializedAs("maxDurability")]
        [Min(1)] public float maxEnergy = 100;
        [Min(-1), Tooltip("-1 使用该武器原来的攻击间隔。")] public float primaryInterval = -1, specialInterval = -1;
        [Min(-1), InspectorName("Primary Energy Cost"), Tooltip("-1 使用该武器原来的能量消耗。")] public float primaryWear = -1;
        [Min(-1), InspectorName("Special Energy Cost")] public float specialWear = -1;
        [Min(0)] public float damageMultiplier = 1;
        [Min(0), InspectorName("Energy Cost Multiplier")] public float wearMultiplier = 1;
        [Min(.05f)] public float intervalMultiplier = 1;
        [Min(0)] public float rangeMultiplier = 1;
        [Min(.05f)] public float projectileSpeedMultiplier = 1;
        [Header("武器机制")]
        public CasinoWeaponMechanics mechanics = new CasinoWeaponMechanics();

        [Header("模型与动画")]
        public Sprite icon;
        public GameObject heldModel;
        public Vector3 holdPosition = new Vector3(.48f, .55f, .32f);
        public Vector3 holdRotation;
        public RuntimeAnimatorController animatorController;
        public AudioClip attackSound, specialSound, hitSound;
        public string attackTrigger = "Attack";
        public string specialTrigger = "Special";

        [Header("效果资源")]
        public GameObject projectileModel;
        public GameObject deployedModel;
        public GameObject companionModel;
        public GameObject attackEffect;
        public GameObject specialEffect;
        public GameObject hitEffect;
        [Min(.01f)] public float effectLifetime = 1;
    }

    [Header("玩家")]
    [Min(1)] public float startingHealth = 100;
    [Min(0)] public float moveSpeed = 5.7f;
    [Min(0)] public float dashSpeed = 19;
    [Min(.01f)] public float dashDuration = .19f;
    [Min(0)] public float dashCooldown = 1.05f;
    [Min(0)] public int dashCapacity = 2;
    [Min(0)] public float defense;
    [Range(0, 1)] public float dodgeChance;
    [Tooltip("每点幸运使下一次抽出的玩家增益强度提高 1%。")]
    public float luck;
    [Min(0)] public float meleeDamage = 1;
    [Min(0)] public float gunDamage = 1;
    [Min(0)] public float elementalDamage = 1;
    public float summonDamagePoints;
    [Min(0)] public int extraSummons;
    [Range(0, 1)] public float criticalChance;
    [Min(1)] public float criticalDamage = 1.5f;
    [Min(0)] public float attackRange = 1;
    [Min(.05f)] public float attackSpeed = 1;

    [Header("受击反馈")]
    public Color playerHitColor = new Color(1, .05f, .04f);
    public Color enemyHitColor = Color.white;
    [Min(.01f)] public float playerHitFlashDuration = .18f, enemyHitFlashDuration = .12f;
    [Min(0)] public float playerHitShakeDuration = .14f, playerHitShakeDistance = .045f;
    [Min(0)] public float playerHitInvulnerability = .5f;
    [Min(0)] public float enemyHitPushDistance = .25f;
    [Min(.01f)] public float enemyHitPushDuration = .1f;

    [Header("Energy")]
    [Min(0), InspectorName("Spare Energy Recovery Per Second")] public float spareRecoveryPerSecond = 13;
    [Min(0), InspectorName("Boosted Energy Recovery Per Second")] public float boostedRecoveryPerSecond = 21;
    [Range(0, 1), InspectorName("Empty Energy Damage Multiplier")] public float brokenDamageMultiplier = .23f;
    [Range(.01f, 1f), Tooltip("能量为 0 时的攻击速度倍率。0.2 表示正常攻速的 20%。")]
    public float lowPowerAttackSpeedMultiplier = .2f;

    [Header("老虎机房间规则")]
    [Min(0)] public float piercingDashDamage = 20, piercingDashRadius = .65f;
    [Min(0)] public float enemyDamageFreeSeconds = 5, mouseSummonSeconds = 5;
    [Min(.1f)] public float mouseMoveSpeed = 12;
    [Min(.05f)] public float mouseBiteInterval = .18f;
    [Min(.1f)] public float mouseBiteRange = .7f;
    [Min(0)] public float mouseBiteDamage = 5;

    [Header("Build 遗物")]
    [Min(0)] public float frenzyDuration = 4, frenzyPenaltyDuration = 3, frenzyCooldown = 15;
    [Min(0)] public float frenzyMultiplier = 1.75f, frenzyPenaltyMultiplier = .2f;
    [Min(.01f)] public float tempoRampSeconds = 3;
    [Min(.05f)] public float tempoStartMultiplier = .4f, tempoEndMultiplier = 2;
    [Min(.01f)] public float elementalBurstThreshold = 60;
    [Min(0)] public float elementalBurstDamage = 35, elementalBurstRadius = 2.5f, elementalBurstCooldown = 3;
    [Min(.01f)] public float afterimageDelay = .5f, afterimageLifetime = .5f;
    [Min(0)] public float postDashSpeedBonus = .35f, postDashSpeedDuration = 1;

    [Header("敌人与轮盘")]
    [Min(0), Tooltip("正式局每个非首领战斗房，在逐层配置之外额外生成的敌人数。")]
    public int globalEnemyCountBonus = 3;
    [Min(0), Tooltip("所有非首领敌人在原有血量之外获得的额外血量。")]
    public float globalEnemyHealthBonus = 100;
    [Min(1)] public float normalHealth = 42;
    [Min(0)] public float healthPerRoom = 4;
    [Min(1)] public float bruiserHealth = 105;
    [Min(1)] public float bossHealth = 450;
    [Min(.1f)] public float bossSpinInterval = 30;

    [Header("正式局逐层刷怪")]
    [Tooltip("从第 1 层开始依序配置。缺少配置的楼层沿用原有刷怪规则。")]
    public FloorEncounter[] floorEncounters;

    [Header("武器 · 倍率 1 使用当前原型数值")]
    public WeaponTuning[] weapons;

    [Header("武器品质")]
    [Tooltip("X 绿色，Y 蓝色，Z 橙色的伤害倍率。白色固定为 1。")]
    public Vector3 rarityDamageMultipliers = new Vector3(1.12f, 1.25f, 1.45f);
    [Tooltip("X 绿色，Y 蓝色，Z 橙色的能量上限倍率。白色固定为 1。")]
    [UnityEngine.Serialization.FormerlySerializedAs("rarityDurabilityMultipliers")]
    public Vector3 rarityEnergyMultipliers = new Vector3(1.15f, 1.3f, 1.5f);
    [Tooltip("每点匹配标签的伤害属性提供的百分比加成。")]
    [Min(0)] public float damagePercentPerPoint = 1;

    [Header("遗物效果")]
    [Min(1)] public float springFistDamageMultiplier = 1.8f;

    public float RarityDamageMultiplier(WeaponRarity rarity) =>
        rarity == WeaponRarity.White ? 1 : Mathf.Max(0, rarityDamageMultipliers[(int)rarity - 1]);

    public float RarityEnergyMultiplier(WeaponRarity rarity) =>
        rarity == WeaponRarity.White ? 1 : Mathf.Max(0, rarityEnergyMultipliers[(int)rarity - 1]);

    public FloorEncounter EncounterAt(int clearedRooms) =>
        floorEncounters != null && clearedRooms >= 0 && clearedRooms < floorEncounters.Length
            ? floorEncounters[clearedRooms] : null;

    public CasinoCharacterStats CreateCharacterStats()
    {
        var stats = new CasinoCharacterStats();
        stats.SetBase(CasinoStat.MaxHealth, startingHealth);
        stats.SetBase(CasinoStat.MoveSpeed, moveSpeed);
        stats.SetBase(CasinoStat.DashCapacity, dashCapacity);
        stats.SetBase(CasinoStat.Defense, defense);
        stats.SetBase(CasinoStat.DodgeChance, dodgeChance);
        stats.SetBase(CasinoStat.Luck, luck);
        stats.SetBase(CasinoStat.MeleeDamage, (meleeDamage - 1) * 100);
        stats.SetBase(CasinoStat.GunDamage, (gunDamage - 1) * 100);
        stats.SetBase(CasinoStat.ElementalDamage, (elementalDamage - 1) * 100);
        stats.SetBase(CasinoStat.SummonDamage, summonDamagePoints);
        stats.SetBase(CasinoStat.ExtraSummons, extraSummons);
        stats.SetBase(CasinoStat.CriticalChance, criticalChance);
        stats.SetBase(CasinoStat.CriticalDamage, criticalDamage);
        stats.SetBase(CasinoStat.Range, attackRange);
        stats.SetBase(CasinoStat.AttackSpeed, attackSpeed);
        stats.Heal(stats.MaxHealth);
        stats.RefillDash();
        return stats;
    }

    public WeaponTuning FindWeapon(string weaponName)
    {
        if (weapons == null) return null;
        foreach (WeaponTuning tuning in weapons)
            if (tuning != null && tuning.weapon == weaponName) return tuning;
        return null;
    }
}
