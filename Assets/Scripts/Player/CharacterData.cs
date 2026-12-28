using UnityEngine;

namespace WarHeroes
{
    /// <summary>技能效果类型：用「枚举 + 参数」描述，避免为每个技能单独写一个类。</summary>
    public enum SkillKind
    {
        FreeCompute,   // 一段时间内开火不消耗算力
        StunAround,    // 范围内敌人定身，并回复算力
        DashForward,   // 朝准星方向冲刺
        StunNearby,    // 范围内敌人瘫痪
        StunNearest,   // 最近的敌人长时间瘫痪
        Backstep,      // 向后撤离并清除减速
        Shield,        // 护盾吸收伤害
        Deflect,       // 短暂无敌并清空敌方弹丸
        Stomp,         // 范围击退 + 伤害
        PhaseWalk,     // 无敌 + 加速
        Decoy,         // 无敌 + 短时加速
        BlinkCharges   // 多段冲刺（充能）
    }

    /// <summary>单个技能：名称、说明、冷却与效果参数。</summary>
    public class SkillDef
    {
        public readonly string name;
        public readonly string desc;
        public readonly SkillKind kind;
        /// <summary>冷却秒数；多段冲刺时为单段充能时间。</summary>
        public readonly float cooldown;
        /// <summary>主要持续时间（无敌 / 护盾 / 定身 / 加速）。</summary>
        public readonly float duration;
        /// <summary>作用半径（米）。</summary>
        public readonly float radius;
        /// <summary>冲刺距离（米）。</summary>
        public readonly float distance;
        /// <summary>数值：护盾量 / 回复算力 / 伤害 / 加速比例。</summary>
        public readonly float amount;
        /// <summary>附加持续时间（残影的加速时长）。</summary>
        public readonly float buffDuration;
        /// <summary>充能段数。</summary>
        public readonly int charges;

        public SkillDef(string name, string desc, SkillKind kind, float cooldown,
            float duration = 0f, float radius = 0f, float distance = 0f, float amount = 0f,
            float buffDuration = 0f, int charges = 1)
        {
            this.name = name;
            this.desc = desc;
            this.kind = kind;
            this.cooldown = cooldown;
            this.duration = duration;
            this.radius = radius;
            this.distance = distance;
            this.amount = amount;
            this.buffDuration = buffDuration;
            this.charges = Mathf.Max(1, charges);
        }

        public bool MultiCharge { get { return charges > 1; } }
    }

    /// <summary>一名可选特工：定位、生命与移速倍率、Q/E/Shift 三个技能。</summary>
    public class CharacterDef
    {
        public readonly int index;
        public readonly string name;
        public readonly string role;
        public readonly string tagline;
        public readonly Color accent;
        public readonly float health;
        public readonly float speedMul;
        public readonly SkillDef q;
        public readonly SkillDef e;
        public readonly SkillDef shift;

        public CharacterDef(int index, string name, string role, string tagline, Color accent,
            float health, float speedMul, SkillDef q, SkillDef e, SkillDef shift)
        {
            this.index = index;
            this.name = name;
            this.role = role;
            this.tagline = tagline;
            this.accent = accent;
            this.health = health;
            this.speedMul = speedMul;
            this.q = q;
            this.e = e;
            this.shift = shift;
        }

        /// <summary>slot：0 = Q / 1 = E / 2 = Shift。</summary>
        public SkillDef Get(int slot)
        {
            return slot == 0 ? q : (slot == 1 ? e : shift);
        }

        public static string SlotKey(int slot)
        {
            return slot == 0 ? "Q" : (slot == 1 ? "E" : "Shift");
        }
    }

    /// <summary>
    /// 四名特工的数据表。技能数值集中在这里，改平衡只动这一处。
    /// </summary>
    public static class CharacterData
    {
        public const int Count = 4;

        private static CharacterDef[] all;

        public static CharacterDef[] All()
        {
            if (all != null) return all;
            all = new CharacterDef[Count];

            // 观隅：均衡型，主线特工，攻守兼备
            all[0] = new CharacterDef(0, "观隅", "均衡", "主线特工 · 攻守兼备", new Color(0.35f, 0.9f, 1f), 100f, 1f,
                new SkillDef("断点预判", "3 秒内开火\n不消耗算力", SkillKind.FreeCompute, 14f, duration: 3f),
                new SkillDef("数据虹吸", "8 米内敌人定身 1.5 秒\n并回复 40 算力", SkillKind.StunAround, 18f,
                    duration: 1.5f, radius: 8f, amount: 40f),
                new SkillDef("相位闪现", "朝准星方向前冲 3 米\n附带 0.25 秒无敌", SkillKind.DashForward, 6f,
                    duration: 0.25f, distance: 3.2f));

            // 织：控制型，靠瘫痪压制火力
            all[1] = new CharacterDef(1, "织", "控制", "数据编织者 · 瘫痪压制", new Color(0.72f, 0.6f, 1f), 95f, 1.02f,
                new SkillDef("干扰投放", "5 米内敌人\n瘫痪 3 秒", SkillKind.StunNearby, 13f,
                    duration: 3f, radius: 5f),
                new SkillDef("逻辑重写", "7 米内最近的敌人\n瘫痪 8 秒", SkillKind.StunNearest, 22f,
                    duration: 8f, radius: 7f),
                new SkillDef("短距跃迁", "向后撤离 2.5 米\n并清除减速", SkillKind.Backstep, 5f,
                    distance: 2.5f));

            // 断章：重装型，血厚，护盾与弹反抗压
            all[2] = new CharacterDef(2, "断章", "重装", "断章型躯体 · 正面抗压", new Color(1f, 0.78f, 0.45f), 130f, 0.96f,
                new SkillDef("力场护盾", "吸收 60 点伤害\n持续 6 秒", SkillKind.Shield, 16f,
                    duration: 6f, amount: 60f),
                new SkillDef("壁垒弹反", "1.2 秒无敌\n并清空敌方弹丸", SkillKind.Deflect, 18f,
                    duration: 1.2f),
                new SkillDef("重踏", "4 米内击退敌人\n并造成 25 伤害", SkillKind.Stomp, 9f,
                    radius: 4f, amount: 25f));

            // 流萤：敏捷型，血薄但位移与加速强
            all[3] = new CharacterDef(3, "流萤", "敏捷", "流萤型躯体 · 高速折线", new Color(0.55f, 1f, 0.75f), 88f, 1.08f,
                new SkillDef("虚化穿透", "2 秒无敌\n移速 +40%", SkillKind.PhaseWalk, 16f,
                    duration: 2f, amount: 0.4f),
                new SkillDef("残影诱骗", "1.5 秒无敌\n3 秒内移速 +30%", SkillKind.Decoy, 15f,
                    duration: 1.5f, amount: 0.3f, buffDuration: 3f),
                new SkillDef("三段闪现", "3 段充能\n每段前冲 2 米", SkillKind.BlinkCharges, 4f,
                    duration: 0.18f, distance: 2f, charges: 3));

            return all;
        }

        public static CharacterDef Get(int index)
        {
            var list = All();
            return list[Mathf.Clamp(index, 0, list.Length - 1)];
        }
    }
}