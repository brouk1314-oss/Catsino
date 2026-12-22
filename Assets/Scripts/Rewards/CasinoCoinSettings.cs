using UnityEngine;

[CreateAssetMenu(menuName="九命猫/金币掉落配置")]
public sealed class CasinoCoinSettings : ScriptableObject
{
    [System.Serializable]
    public sealed class EnemyDrop
    {
        public string enemy;
        [Range(.1f,.99f), Tooltip("金额每增加1，权重乘以此比例；越接近1，大额掉落越常见。")]
        public float amountWeightRatio;
        public EnemyDrop(string name,float ratio){enemy=name;amountWeightRatio=ratio;}
    }
    [Header("每只怪物总额固定在11到31之间；各金额权重严格递减")]
    public EnemyDrop[] enemies={
        new EnemyDrop("扑克牌堆",.70f),new EnemyDrop("六面骰子",.73f),
        new EnemyDrop("筹码",.78f),new EnemyDrop("天平",.76f),
        new EnemyDrop("羸弱赌场看守",.72f),new EnemyDrop("良子赌场看守",.82f),
        new EnemyDrop("轮盘魔",.90f)
    };
    [Header("金币表现 · 留空使用金色硬币")]
    public GameObject coinPrefab;
    [Min(.1f)] public float scatterRadius=2.6f;
    [Min(.1f)] public float flightSeconds=.6f;
    [Min(.1f)] public float arcHeight=2.3f;
    [Min(.2f)] public float magnetRadius=3.2f;
    [Min(1)] public float magnetAcceleration=35f;
    [Min(1)] public float maximumMagnetSpeed=20f;
    [Min(.1f)] public float collectDistance=.45f;

    public double Weight(int enemyType,int amount)
    {
        if(amount<11||amount>31)return 0;
        float ratio=enemies!=null&&enemyType>=0&&enemyType<enemies.Length&&enemies[enemyType]!=null?
            enemies[enemyType].amountWeightRatio:.75f;
        return System.Math.Pow(Mathf.Clamp(ratio,.1f,.99f),amount-11);
    }
    public int RollAmount(int enemyType,double roll)
    {
        double total=0;for(int n=11;n<=31;n++)total+=Weight(enemyType,n);
        double pick=System.Math.Max(0,System.Math.Min(.999999999999,roll))*total;
        for(int n=11;n<=31;n++){pick-=Weight(enemyType,n);if(pick<0)return n;}
        return 31;
    }
}
