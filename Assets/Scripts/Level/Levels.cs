using UnityEngine;

namespace WarHeroes
{
    /// <summary>
    /// 四关关卡数据：外围渗透 — 校验追踪 — 协议深层 — 主核反转。
    /// 坐标单位：1 单位 = 1 米，地面顶部 y = 2。
    /// </summary>
    public static class Levels
    {
        public const int Count = 4;

        private static LevelDef[] cache;

        public static LevelDef[] All()
        {
            if (cache != null) return cache;
            cache = new LevelDef[Count];
            cache[0] = Level0();
            cache[1] = Level1();
            cache[2] = Level2();
            cache[3] = Level3();
            for (int i = 0; i < Count; i++)
            {
                cache[i].intro = StoryDB.Intro(i);
                cache[i].outro = StoryDB.Outro(i);
            }
            return cache;
        }

        public static LevelDef Get(int index)
        {
            var all = All();
            return all[Mathf.Clamp(index, 0, all.Length - 1)];
        }

        // 第一关 · 外围渗透：初始隙光探针，途中解锁断序梭，引入枢卫壁垒
        private static LevelDef Level0()
        {
            var l = new LevelDef("第一关 · 外围渗透", "数据链外围", 0, 96f, 18f);
            l.StartAt(3f, 2.1f);
            l.objective = "切断外围数据链，向校验节点推进";

            l.Ground(0f, 40f);
            l.Ground(44f, 52f);
            l.Vent(24f, 11f);     // 长管道：补给压在管道下，要蹲着钻过去拿
            l.Vent(86f, 4f);      // 终点前的最后一道低头路
            l.Laser(36f, 3.2f, 0f);

            l.Plat(10f, 4.2f, 4f);
            l.Plat(18f, 5.4f, 4f);
            l.Plat(48f, 4.4f, 5f);
            l.Plat(58f, 6.0f, 4f);
            l.Plat(70f, 4.0f, 4f);

            // 流窜AI：逸流杂体（成群）
            l.Enemy(EnemyType.Drift, 20f, 5.5f);
            l.Enemy(EnemyType.Drift, 26f, 6.5f);
            l.Enemy(EnemyType.Drift, 78f, 6.0f);

            // 枢卫：基础枢卫巡逻，中途引入壁垒
            l.Enemy(EnemyType.Sentry, 52f, 2.9f);
            l.Enemy(EnemyType.Sentry, 82f, 2.9f);
            l.Enemy(EnemyType.Bulwark, 64f, 3.0f);

            // 精英守将：击破后才能开启终点通道
            l.Elite(EnemyType.Sentry, 77f, 2.9f, "巡守 · 外环哨将");

            l.Checkpoint(46f, 2.05f);
            l.Checkpoint(72f, 2.05f);

            l.WeaponPickup(WeaponFactory.Shuttle, 32f, 2.3f);
            l.HealthPickup(60f, 2.3f);
            l.AmmoPickup(74f, 2.3f);

            // 记忆碎片 ×3：平台上方 / 管道内 / 高台
            l.MemoryShard(12f, 4.9f);
            l.MemoryShard(32f, 2.6f);
            l.MemoryShard(72f, 4.7f);

            l.Goal(92f, 2f);
            return l;
        }

        // 第二关 · 校验追踪：锁序涡团、溯源侦流与枢卫讯炮
        private static LevelDef Level1()
        {
            var l = new LevelDef("第二关 · 校验追踪", "校验节点", 1, 112f, 18f);
            l.StartAt(3f, 2.1f);
            l.objective = "穿过校验节点，摆脱拉扯、追踪与远程压制";

            l.Ground(0f, 26f);
            l.Ground(31f, 22f);
            l.Ground(58f, 20f);
            l.Ground(84f, 28f);
            l.Vent(20f, 4f);
            l.Vent(58f, 4f);      // 讯炮射界下的爬行段
            l.Laser(50f, 3.2f, 0.6f);

            l.Mover(78f, 4.0f, 2.2f, false, 6f, 1.6f);
            l.Plat(12f, 4.2f, 5f);
            l.Plat(38f, 4.2f, 5f);
            l.Plat(66f, 6.0f, 5f);
            l.Plat(94f, 4.6f, 6f);
            l.Plat(91f, 4.0f, 2.4f);

            // 流窜AI：涡团拉扯、侦流追踪
            l.Enemy(EnemyType.Vortex, 36f, 5.0f);
            l.Enemy(EnemyType.Vortex, 74f, 5.5f);
            l.Enemy(EnemyType.Tracker, 16f, 7f);
            l.Enemy(EnemyType.Tracker, 62f, 7.5f);
            l.Enemy(EnemyType.Drift, 92f, 6.5f);

            // 枢卫：讯炮定点压制
            l.Enemy(EnemyType.Cannon, 46f, 2.4f);
            l.Enemy(EnemyType.Cannon, 100f, 2.4f);
            l.Enemy(EnemyType.Sentry, 56f, 2.9f);
            l.Enemy(EnemyType.Sentry, 88f, 2.9f);

            // 精英守将
            l.Elite(EnemyType.Bulwark, 96f, 3.0f, "坼壁 · 校验守将");

            l.Checkpoint(32f, 2.05f);
            l.Checkpoint(86f, 2.05f);

            l.AmmoPickup(50f, 2.3f);
            l.HealthPickup(74f, 2.3f);

            // 记忆碎片 ×3
            l.MemoryShard(16f, 4.9f);
            l.MemoryShard(60f, 2.6f);
            l.MemoryShard(96f, 5.3f);

            l.Goal(108f, 2f);
            return l;
        }

        // 第三关 · 协议深层：解锁虚隙谐振器，混编敌群与精英歧变核絮
        private static LevelDef Level2()
        {
            var l = new LevelDef("第三关 · 协议深层", "协议深层", 2, 124f, 18f);
            l.StartAt(3f, 2.1f);
            l.objective = "深入协议深层，用谐振器清开混编敌群";

            l.Ground(0f, 30f);
            l.Ground(34f, 18f);
            l.Ground(56f, 26f);
            l.Ground(86f, 38f);
            l.Vent(24f, 4f);
            l.Vent(70f, 5f);      // 涡团活动区里的爬行段
            l.Vent(86f, 5f);      // 弹药补给压在管道下
            l.Laser(44f, 3.2f, 1.1f);
            l.Mover(47.5f, 2.6f, 2.4f, true, 3.6f, 1.4f);

            l.Plat(14f, 4.4f, 5f);
            l.Plat(40f, 6.0f, 5f);
            l.Plat(62f, 4.6f, 5f);
            l.Plat(94f, 6.4f, 6f);

            l.Spike(20f, 3f);
            l.Spike(60f, 3f);
            l.Spike(96f, 4f);

            // 混编：流窜AI + 枢卫
            l.Enemy(EnemyType.Drift, 12f, 5.5f);
            l.Enemy(EnemyType.Tracker, 44f, 7f);
            l.Enemy(EnemyType.Vortex, 70f, 6f);
            l.Enemy(EnemyType.Drift, 100f, 6.5f);
            l.Enemy(EnemyType.Cannon, 38f, 2.4f);
            l.Enemy(EnemyType.Cannon, 76f, 2.4f);
            l.Enemy(EnemyType.Sentry, 48f, 2.9f);
            l.Enemy(EnemyType.Sentry, 106f, 2.9f);
            l.Enemy(EnemyType.Bulwark, 66f, 3.0f);

            // 精英：歧变核絮
            l.Enemy(EnemyType.Cluster, 84f, 6.5f);
            l.Enemy(EnemyType.Cluster, 112f, 7f);

            // 精英守将
            l.Elite(EnemyType.Cannon, 104f, 2.4f, "鸣霆 · 协议守将");

            l.Checkpoint(36f, 2.05f);
            l.Checkpoint(88f, 2.05f);

            l.WeaponPickup(WeaponFactory.Resonator, 72f, 2.3f);
            l.HealthPickup(42f, 2.3f);
            l.AmmoPickup(90f, 2.3f);

            // 记忆碎片 ×3
            l.MemoryShard(16f, 4.9f);
            l.MemoryShard(72f, 2.6f);
            l.MemoryShard(96f, 6.9f);

            l.Goal(120f, 2f);
            return l;
        }

        // 第四关 · 主核反转：前段清理枢卫联核，后段进入主核战斗与剧情阶段
        private static LevelDef Level3()
        {
            var l = new LevelDef("第四关 · 主核反转", "主核机房", 3, 64f, 18f);
            l.StartAt(4f, 2.1f);
            l.objective = "清理机房外层防线，抵近元枢主核";

            l.Ground(0f, 64f);
            l.Plat(10f, 4.6f, 7f);
            l.Plat(55f, 4.6f, 6f);
            l.Plat(26f, 6.4f, 8f);

            // 机房管道夹层：必须低头穿过，正面硬冲会被卡住
            l.Vent(36f, 4f);
            l.Vent(48f, 5f);

            l.Checkpoint(5f, 2.05f);

            // 机房外层：枢卫联核（三机同步）
            l.Enemy(EnemyType.Linked, 20f, 5.0f);
            l.Enemy(EnemyType.Linked, 34f, 5.5f);
            l.Enemy(EnemyType.Bulwark, 27f, 3.0f);

            // 记忆碎片 ×3：必须在清理防线后爬到高台/钻进管道
            l.MemoryShard(13f, 5.0f);
            l.MemoryShard(29f, 6.8f);
            l.MemoryShard(50f, 2.6f);

            l.hasGoal = false;
            l.coreArea = true;
            l.boss = true;
            l.bossPos = new Vector2(44f, 6.4f);
            l.goalX = 62f;
            return l;
        }
    }
}