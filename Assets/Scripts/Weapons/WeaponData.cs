using UnityEngine;

namespace WarHeroes
{
    /// <summary>
    /// 数据干涉武器数据（运行时创建 ScriptableObject 实例，无需美术资源）。
    /// 全部武器共用一套算力、过热与换弹逻辑，参数全部由此配置驱动。
    /// </summary>
    public class WeaponData : ScriptableObject
    {
        public string id;
        public string displayName;
        public string desc;
        public float damage;
        public float fireInterval;
        public int magSize;
        public int reserveAmmo;      // -1 表示无限
        public float reloadTime;
        public float spread;         // 角度
        public int pellets;
        public float bulletSpeed;
        public float bulletLife;
        public float bulletSize = 0.3f;
        public bool automatic;
        public float recoil = 0.6f;
        public float gravity;
        public bool explosive;
        public float explosionRadius;
        public Color bulletColor = Color.white;

        /// <summary>每次开火消耗的进程算力。</summary>
        public float computeCost = 4f;
        /// <summary>仅核心区域（最终关）可调出。</summary>
        public bool finalOnly;

        public static WeaponData Make(string id, string name, string desc, float dmg, float interval, int mag,
            int reserve, float reload, float spread, int pellets, float speed, float life, float size,
            bool auto, Color color, bool explosive = false, float explRadius = 0f, float gravity = 0f,
            float computeCost = 4f, bool finalOnly = false)
        {
            var w = CreateInstance<WeaponData>();
            w.id = id;
            w.displayName = name;
            w.desc = desc;
            w.damage = dmg;
            w.fireInterval = interval;
            w.magSize = mag;
            w.reserveAmmo = reserve;
            w.reloadTime = reload;
            w.spread = spread;
            w.pellets = pellets;
            w.bulletSpeed = speed;
            w.bulletLife = life;
            w.bulletSize = size;
            w.automatic = auto;
            w.bulletColor = color;
            w.explosive = explosive;
            w.explosionRadius = explRadius;
            w.gravity = gravity;
            w.computeCost = computeCost;
            w.finalOnly = finalOnly;
            return w;
        }
    }

    /// <summary>四把数据干涉武器：以算法攻击算法，不发射实弹。</summary>
    public static class WeaponFactory
    {
        public const int Probe = 0;       // 隙光探针
        public const int Shuttle = 1;     // 断序梭
        public const int Resonator = 2;   // 虚隙谐振器
        public const int Origin = 3;      // 溯元刺

        /// <summary>溯元刺的 id，用于判定是否触发结局分支。</summary>
        public const string OriginId = "origin";

        private static WeaponData[] all;

        public static WeaponData[] All()
        {
            if (all != null) return all;
            all = new WeaponData[4];

            // 初始武器：甩出断续光丝，切断数据链路；连续开火会过热
            all[Probe] = WeaponData.Make(
                "probe", "隙光探针", "初始武器 · 甩出断续光丝，切断数据链路",
                12f, 0.15f, 24, -1, 0.9f, 1.4f, 1, 40f, 1.4f, 0.22f, true,
                new Color32(132, 246, 255, 255), false, 0f, 0f, 3.2f);

            // 第一关中途解锁：注入矛盾代码，弹速慢、范围小
            all[Shuttle] = WeaponData.Make(
                "shuttle", "断序梭", "注入矛盾代码，使目标逻辑冲突 · 弹速慢、范围小",
                30f, 0.55f, 8, 60, 1.6f, 0.5f, 1, 16f, 0.62f, 0.34f, false,
                new Color32(196, 164, 255, 255), false, 0f, 0f, 9f);

            // 第三关解锁：震荡底层协议，范围驱散；算力消耗极高、冷却很长
            all[Resonator] = WeaponData.Make(
                "resonator", "虚隙谐振器", "震荡底层协议，范围驱散 · 算力消耗极高、冷却很长",
                46f, 2.6f, 1, 6, 3.2f, 0f, 1, 14f, 2.0f, 0.5f, false,
                new Color32(140, 255, 220, 255), true, 6.5f, 0f, 46f);

            // 最终关：触及规则底层，对主核不造成伤害，触发剧情选择
            all[Origin] = WeaponData.Make(
                "origin", "溯元刺", "触及规则底层，触发剧情选择 · 仅核心区域可用",
                999f, 1.0f, 1, -1, 2.0f, 0f, 1, 60f, 2.0f, 0.5f, false,
                new Color32(255, 255, 255, 255), false, 0f, 0f, 0f, true);

            return all;
        }

        public static WeaponData Get(int index)
        {
            var a = All();
            return a[Mathf.Clamp(index, 0, a.Length - 1)];
        }
    }
}