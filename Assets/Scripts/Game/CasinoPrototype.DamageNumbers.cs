using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed partial class CasinoPrototype
{
    readonly struct AttackDamage
    {
        public readonly float Amount;
        public readonly bool Critical;
        public readonly bool LowPower;

        public AttackDamage(float amount, bool critical, bool lowPower = false)
        {
            Amount = amount;
            Critical = critical;
            LowPower = lowPower;
        }

        public static implicit operator AttackDamage(float amount) => new AttackDamage(amount, false);
        public static AttackDamage operator *(AttackDamage hit, float scale) => new AttackDamage(hit.Amount * scale, hit.Critical, hit.LowPower);
        public static AttackDamage operator *(float scale, AttackDamage hit) => hit * scale;
        public static AttackDamage operator /(AttackDamage hit, float divisor) => new AttackDamage(hit.Amount / divisor, hit.Critical, hit.LowPower);
        public static AttackDamage operator +(AttackDamage hit, float amount) => new AttackDamage(hit.Amount + amount, hit.Critical, hit.LowPower);
    }

    struct DamageNumber
    {
        public Vector3 Origin;
        public Vector2 Direction;
        public GUIContent Content;
        public float StartTime, EndTime;
        public bool Critical, LowPower;
    }

    readonly List<DamageNumber> damageNumbers = new List<DamageNumber>();
    readonly System.Random damageNumberRandom = new System.Random();
    GUIStyle damageNumberStyle;

    AttackDamage RollAttackDamage(float damage, bool lowPower = false)
    {
        float criticalChance = PlayerStats.Get(CasinoStat.CriticalChance) +
            (ActiveBuff == 3 ? runSettings.criticalBuff : 0);
        bool critical = UnityEngine.Random.value < Mathf.Clamp01(criticalChance);
        float amount = critical ? damage * PlayerStats.Get(CasinoStat.CriticalDamage) : damage;
        return new AttackDamage(amount, critical, lowPower);
    }

    void AddDamageNumber(Enemy enemy, float dealt, bool critical, bool lowPower)
    {
        float angle = (float)damageNumberRandom.NextDouble() * 2f * Mathf.PI;
        float height = enemy.kind == Kind.Roulette ? 1.8f : 1f;
        damageNumbers.Add(new DamageNumber
        {
            Origin = enemy.body.position + Vector3.up * height,
            Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
            Content = new GUIContent(Mathf.Max(.1f, dealt).ToString("0.#", CultureInfo.InvariantCulture) +
                (critical ? "!!" : "")),
            StartTime = Time.time,
            EndTime = Time.time + ui.damageNumberLifetime /
                (lowPower ? Mathf.Clamp(ui.lowPowerDamageNumberSpeed, .05f, 1f) : 1f),
            Critical = critical,
            LowPower = lowPower
        });
    }

    void DrawDamageNumbers(float scale)
    {
        if (Event.current.type != EventType.Repaint || damageNumbers.Count == 0 || !view) return;

        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        damageNumberStyle ??= new GUIStyle
        {
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Overflow
        };
        damageNumberStyle.font = MenuFont();
        int baseSize = Mathf.Max(1, Mathf.RoundToInt(ui.damageNumberSize * scale));
        float now = Time.time;
        foreach (DamageNumber number in damageNumbers)
        {
            Vector3 screen = view.WorldToScreenPoint(number.Origin);
            if (screen.z <= 0) continue;

            float t = Mathf.InverseLerp(number.StartTime, number.EndTime, now);
            CasinoDamageNumberMotion.Evaluate(ui,t,number.Direction,out Vector2 offset,out float opacity);
            float x = screen.x + offset.x * scale;
            float y = Screen.height - screen.y + offset.y * scale;

            damageNumberStyle.fontSize = number.Critical ? Mathf.RoundToInt(baseSize * ui.criticalNumberScale) : baseSize;
            Vector2 size = damageNumberStyle.CalcSize(number.Content);
            Rect rect = new Rect(Mathf.Round(x - size.x * .5f), Mathf.Round(y - size.y * .5f),
                Mathf.Ceil(size.x), Mathf.Ceil(size.y));
            Color color = number.LowPower ? ui.lowPowerDamageNumberColor :
                number.Critical ? ui.criticalNumberColor : ui.damageNumberColor;
            color.a *= opacity;
            damageNumberStyle.normal.textColor = new Color(0f, 0f, 0f, color.a * .9f);
            int shadowOffset = Mathf.Max(1, Mathf.RoundToInt(scale));
            GUI.Label(new Rect(rect.x + shadowOffset, rect.y + shadowOffset, rect.width, rect.height),
                number.Content, damageNumberStyle);
            damageNumberStyle.normal.textColor = color;
            GUI.Label(rect, number.Content, damageNumberStyle);
        }
        GUI.matrix = previousMatrix;
    }
}
