using System.Collections.Generic;
using UnityEngine;

namespace WarHeroes
{
    [System.Serializable]
    public class DialogueLine
    {
        public string speaker;
        public string text;

        public DialogueLine(string speaker, string text)
        {
            this.speaker = speaker;
            this.text = text;
        }
    }

    public class Dialogue
    {
        public readonly List<DialogueLine> lines = new List<DialogueLine>();

        public Dialogue Add(string speaker, string text)
        {
            lines.Add(new DialogueLine(speaker, text));
            return this;
        }

        public int Count { get { return lines.Count; } }
    }

    public class Block
    {
        public float x, y, w, h;
        public bool oneWay;
        /// <summary>低矮通道（管道），渲染成吊挂结构而不是地砖。</summary>
        public bool vent;

        public Block(float x, float y, float w, float h, bool oneWay, bool vent = false)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.h = h;
            this.oneWay = oneWay;
            this.vent = vent;
        }
    }

    public enum PickupKind { Weapon, Health, Ammo, Shard }

    public class PickupDef
    {
        public PickupKind kind;
        public int weaponIndex;
        public float x, y;

        public PickupDef(PickupKind kind, int weaponIndex, float x, float y)
        {
            this.kind = kind;
            this.weaponIndex = weaponIndex;
            this.x = x;
            this.y = y;
        }
    }

    public class SpawnDef
    {
        public EnemyType type;
        public float x, y;

        public SpawnDef(EnemyType type, float x, float y)
        {
            this.type = type;
            this.x = x;
            this.y = y;
        }
    }

    public class HazardDef
    {
        public float x, y, w;
        public HazardDef(float x, float y, float w)
        {
            this.x = x;
            this.y = y;
            this.w = w;
        }
    }

    public class MoverDef
    {
        public float x, y, w, dist, speed;
        public bool vertical;

        public MoverDef(float x, float y, float w, bool vertical, float dist, float speed)
        {
            this.x = x;
            this.y = y;
            this.w = w;
            this.vertical = vertical;
            this.dist = dist;
            this.speed = speed;
        }
    }

    public class LaserDef
    {
        public float x, h, phase;

        public LaserDef(float x, float h, float phase)
        {
            this.x = x;
            this.h = h;
            this.phase = phase;
        }
    }

    public class LevelDef
    {
        public string name = "";
        public string subtitle = "";
        public int theme;
        public float width = 100f;
        public float height = 18f;
        public Vector2 start = new Vector2(3f, 2.6f);

        public readonly List<Block> blocks = new List<Block>();
        public readonly List<SpawnDef> spawns = new List<SpawnDef>();
        public readonly List<Vector2> checkpoints = new List<Vector2>();
        public readonly List<PickupDef> pickups = new List<PickupDef>();
        public readonly List<HazardDef> hazards = new List<HazardDef>();
        public readonly List<MoverDef> movers = new List<MoverDef>();
        public readonly List<LaserDef> lasers = new List<LaserDef>();

        private bool accessFixed;

        public float goalX;
        public float goalY = 2f;
        public bool hasGoal = true;

        public bool boss;
        public Vector2 bossPos;

        /// <summary>精英守将：前三关各一只，击破后通道才开启。</summary>
        public bool eliteBoss;
        public EnemyType eliteType;
        public Vector2 elitePos;
        public string eliteName = "";

        /// <summary>核心区域：溯元刺只能在这里调出。</summary>
        public bool coreArea;

        public Dialogue intro;
        public Dialogue outro;
        public string objective = "";

        public LevelDef(string name, string subtitle, int theme, float width, float height)
        {
            this.name = name;
            this.subtitle = subtitle;
            this.theme = theme;
            this.width = width;
            this.height = height;
        }

        /// <summary>实心地面，顶部为 topY，向下延伸 8 米（保证镜头不会看到地下空腔）。</summary>
        public void Ground(float x, float w, float topY = 2f)
        {
            blocks.Add(new Block(x, topY - 8f, w, 8f, false));
        }

        /// <summary>实心墙体/高台。</summary>
        public void Wall(float x, float y, float w, float h)
        {
            blocks.Add(new Block(x, y, w, h, false));
        }

        /// <summary>可穿越薄板（下方可跳上，按 S 可下穿）。</summary>
        public void Plat(float x, float y, float w)
        {
            blocks.Add(new Block(x, Mathf.Min(y, 6.4f), w, 0.35f, true));
        }

        // 与 PlayerController 的跳跃参数保持一致
        private const float MoveSpeedX = 7.2f;
        private const float JumpSpeedY = 15.2f;
        private const float GravityY = 33.35f;   // 9.81 × gravityScale 3.4

        /// <summary>
        /// 检查每块平台是否真的跳得上去：从地面直接上，或借附近已有的平台起跳。
        /// 只有当所有已有表面都够不到时，才在左前方补一块矮一级的踏脚台。
        /// </summary>
        public void EnsurePlatformAccess()
        {
            if (accessFixed) return;
            accessFixed = true;

            var plats = new List<Block>();
            var solids = new List<Block>();
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i].oneWay) plats.Add(blocks[i]);
                else solids.Add(blocks[i]);
            }

            int n = plats.Count;
            var reached = new bool[n];

            // 1) 从地面（实体块顶面）起跳
            for (int i = 0; i < n; i++)
            {
                for (int s = 0; s < solids.Count; s++)
                {
                    if (!CanJumpFrom(plats[i], solids[s])) continue;
                    reached[i] = true;
                    break;
                }
            }

            // 2) 平台之间传递
            bool propagate = true;
            int guard = 0;
            while (propagate && guard++ < 30)
            {
                propagate = false;
                for (int i = 0; i < n; i++)
                {
                    if (reached[i]) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (!reached[j] || i == j) continue;
                        if (!CanJumpFrom(plats[i], plats[j])) continue;
                        reached[i] = true;
                        propagate = true;
                        break;
                    }
                }
            }

            // 3) 仍然够不到的平台：在左前方补一块矮踏脚台
            for (int i = 0; i < n; i++)
            {
                if (reached[i]) continue;
                float topY = plats[i].y + plats[i].h;
                float stepTop = Mathf.Clamp(topY - 1.9f, 3.2f, 4.6f);
                blocks.Add(new Block(plats[i].x - 4.0f, stepTop - 0.35f, 2.2f, 0.35f, true));
                reached[i] = true;
            }
        }

        /// <summary>
        /// 能否从表面 from 起跳落到平台 plat 上：竖直高差和水平助跑距离都要够得着。
        /// 注意不能直接从平台正下方起跳（薄板是实体碰撞），必须从侧面助跑。
        /// </summary>
        private static bool CanJumpFrom(Block plat, Block from)
        {
            float rise = (plat.y + plat.h) - (from.y + from.h);
            float dMin, dMax;
            if (!JumpRange(rise, out dMin, out dMax)) return false;

            // 从左侧助跑：起跳点落在平台左边缘前 dMin ~ dMax 之间
            if (OverlapX(from.x, from.x + from.w, plat.x - dMax, plat.x - dMin)) return true;
            // 从右侧助跑
            if (OverlapX(from.x, from.x + from.w,
                    plat.x + plat.w + dMin, plat.x + plat.w + dMax)) return true;
            return false;
        }

        /// <summary>脚底要抬升 rise 时，起跳点到平台边缘允许的水平距离区间。</summary>
        private static bool JumpRange(float rise, out float dMin, out float dMax)
        {
            dMin = 0f;
            dMax = -1f;
            if (rise < -0.2f || rise > 3.05f) return false;
            float disc = JumpSpeedY * JumpSpeedY - 2f * GravityY * Mathf.Max(0f, rise);
            if (disc <= 0f) return false;
            float t1 = (JumpSpeedY - Mathf.Sqrt(disc)) / GravityY;
            float t2 = (JumpSpeedY + Mathf.Sqrt(disc)) / GravityY;
            dMin = MoveSpeedX * t1;
            dMax = MoveSpeedX * t2;
            return true;
        }

        private static bool OverlapX(float aMin, float aMax, float bMin, float bMax)
        {
            return aMin <= bMax && bMin <= aMax;
        }

        public void Enemy(EnemyType type, float x, float y)
        {
            spawns.Add(new SpawnDef(type, x, y));
        }

        /// <summary>低矮通道：上方压到 3.2，必须按住 S 下蹲才能通过。</summary>
        /// <summary>低矮通道：底面 3.2，与地面净空 1.2 米，站着过不去，必须按 S 下蹲。</summary>
        public void Vent(float x, float w)
        {
            blocks.Add(new Block(x, 3.2f, w, 1.6f, false, true));
        }

        /// <summary>移动平台 / 升降台：从 (x,y) 起沿竖直或水平方向往返 dist。</summary>
        public void Mover(float x, float y, float w, bool vertical, float dist, float speed)
        {
            movers.Add(new MoverDef(x, y, w, vertical, dist, speed));
        }

        /// <summary>定时激光栅栏：竖立在 x，从地面向上 h 高，phase 为初相位（秒）。</summary>
        public void Laser(float x, float h, float phase)
        {
            lasers.Add(new LaserDef(x, h, phase));
        }

        public void Checkpoint(float x, float y)
        {
            checkpoints.Add(new Vector2(x, y));
        }

        public void WeaponPickup(int weaponIndex, float x, float y)
        {
            pickups.Add(new PickupDef(PickupKind.Weapon, weaponIndex, x, y));
        }

        public void HealthPickup(float x, float y)
        {
            pickups.Add(new PickupDef(PickupKind.Health, 0, x, y));
        }

        public void AmmoPickup(float x, float y)
        {
            pickups.Add(new PickupDef(PickupKind.Ammo, 0, x, y));
        }

        public void Spike(float x, float w, float topY = 2f)
        {
            hazards.Add(new HazardDef(x, topY, w));
        }

        /// <summary>记忆碎片：每关 3 个，收集进度写入存档。</summary>
        public void MemoryShard(float x, float y)
        {
            int idx = 0;
            for (int i = 0; i < pickups.Count; i++)
                if (pickups[i].kind == PickupKind.Shard) idx++;
            pickups.Add(new PickupDef(PickupKind.Shard, idx, x, y));
        }

        public LevelDef StartAt(float x, float y)
        {
            start = new Vector2(x, y);
            return this;
        }

        public LevelDef Goal(float x, float y)
        {
            goalX = x;
            goalY = y;
            hasGoal = true;
            return this;
        }

        /// <summary>设置本关的精英守将（血量约 3 倍，专属名字条）。</summary>
        public LevelDef Elite(EnemyType type, float x, float y, string name)
        {
            eliteBoss = true;
            eliteType = type;
            elitePos = new Vector2(x, y);
            eliteName = name;
            return this;
        }

        public Rect Bounds
        {
            get { return new Rect(0f, 0f, width, height); }
        }
    }
}