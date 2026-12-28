using UnityEngine;

namespace WarHeroes
{
    /// <summary>8 类敌人：4 类流窜AI（抽象型）与 4 类枢卫机械单元（具象型）。</summary>
    public enum EnemyType
    {
        Drift,     // 逸流杂体
        Vortex,    // 锁序涡团
        Tracker,   // 溯源侦流
        Cluster,   // 歧变核絮
        Sentry,    // 基础枢卫
        Bulwark,   // 枢卫壁垒
        Cannon,    // 枢卫讯炮
        Linked     // 枢卫联核
    }

    /// <summary>全局难度系数：只作用于敌人，玩家武器与伤害不受影响。</summary>
    public static class EnemyTuning
    {
        /// <summary>敌人血量倍率。</summary>
        public static float Health = 1.25f;
        /// <summary>敌人伤害（弹丸与接触）倍率。</summary>
        public static float Damage = 1.3f;

        /// <summary>设置难度：0 简单 / 1 标准 / 2 硬核。</summary>
        public static void SetDifficulty(int level)
        {
            switch (level)
            {
                case 0:
                    Health = 0.85f;
                    Damage = 0.8f;
                    break;
                case 2:
                    Health = 1.65f;
                    Damage = 1.75f;
                    break;
                default:
                    Health = 1.25f;
                    Damage = 1.3f;
                    break;
            }
        }
    }

    /// <summary>敌人基类：负责受伤、死亡、接触伤害与通用更新。</summary>
    public abstract class EnemyBase : MonoBehaviour
    {
        public Health health;
        public SpriteRenderer sr;
        public int scoreValue = 100;
        public float contactDamage;
        public float contactRange = 1.0f;

        public bool Dead { get; protected set; }

        protected PlayerController player;
        protected float animT;
        protected float contactCooldown;

        private float stunTimer;
        private Vector2 knockVel;

        public bool Stunned { get { return stunTimer > 0f; } }

        /// <summary>被控制技能命中：暂停思考、攻击与接触伤害。</summary>
        public void Stun(float duration)
        {
            if (Dead || duration <= 0f) return;
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        /// <summary>击退：给一段惯性速度，同时短暂定身。</summary>
        public void Push(Vector2 velocity, float duration)
        {
            if (Dead) return;
            knockVel = velocity;
            stunTimer = Mathf.Max(stunTimer, duration);
        }

        public static PlayerController ActivePlayer
        {
            get { return GameManager.I != null ? GameManager.I.Player : null; }
        }

        protected void SetupInternal(float hp, int score, float contact)
        {
            health = GetComponent<Health>();
            if (health == null) health = gameObject.AddComponent<Health>();
            sr = GetComponent<SpriteRenderer>();
            health.Setup(hp * EnemyTuning.Health);
            health.Died += OnHealthDied;
            scoreValue = score;
            contactDamage = contact * EnemyTuning.Damage;
        }

        private void OnHealthDied(Health h)
        {
            Die();
        }

        protected virtual void Update()
        {
            if (Dead) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            animT += dt;
            player = ActivePlayer;

            bool active = GameManager.I == null || GameManager.I.InputActive;
            if (!active) return;

            // 定身：只处理击退惯性，不思考也不造成接触伤害
            if (stunTimer > 0f)
            {
                stunTimer -= dt;
                if (knockVel.sqrMagnitude > 0.01f)
                {
                    transform.position += (Vector3)(knockVel * dt);
                    knockVel = Vector2.Lerp(knockVel, Vector2.zero, dt * 3.2f);
                }
                return;
            }

            Think(dt);
            ApplyContactDamage(dt);
        }

        protected abstract void Think(float dt);

        private void ApplyContactDamage(float dt)
        {
            if (contactDamage <= 0f || player == null || player.Dead) return;
            if (contactCooldown > 0f)
            {
                contactCooldown -= dt;
                return;
            }
            Vector2 pc = (Vector2)player.transform.position + new Vector2(0f, 0.75f);
            if (Vector2.Distance(pc, transform.position) <= contactRange)
            {
                player.health.TakeDamage(contactDamage, pc);
                contactCooldown = 0.85f;
            }
        }

        protected virtual void Die()
        {
            if (Dead) return;
            Dead = true;
            Vector2 pos = transform.position;
            Fx.Burst(pos, new Color(1f, 0.75f, 0.35f, 1f), 14, 8f, 0.55f, 0.3f);
            Fx.Ring(pos, 1.6f, new Color(1f, 0.85f, 0.6f, 0.9f), 0.28f);
            Fx.Flash(pos, 1.4f, new Color(1f, 0.6f, 0.3f, 1f));
            Sfx.PlayEnemyDie();
            if (CameraRig.I != null) CameraRig.I.Shake(0.12f);
            if (GameManager.I != null) GameManager.I.OnEnemyKilled(this);
            Destroy(gameObject);
        }

        public float DistanceToPlayer()
        {
            if (player == null) return 999f;
            return Vector2.Distance(transform.position, player.transform.position + Vector3.up * 0.75f);
        }

        public bool CanSeePlayer(float maxDistance)
        {
            if (player == null) return false;
            if (DistanceToPlayer() > maxDistance) return false;
            return !PhysicsHelp.LineBlocked(transform.position,
                (Vector2)player.transform.position + new Vector2(0f, 0.75f), gameObject);
        }

        public Vector2 ShootOrigin
        {
            get { return (Vector2)transform.position; }
        }
    }

    public static class EnemyFactory
    {
        public static EnemyBase Create(EnemyType type, Vector3 pos, Transform parent)
        {
            var go = new GameObject("Enemy_" + type);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = Order.Enemy;

            var tm = go.AddComponent<TeamMember>();
            tm.team = Team.Enemy;

            var health = go.AddComponent<Health>();

            switch (type)
            {
                case EnemyType.Drift:
                {
                    sr.sprite = ProcArt.Drift();
                    var col = go.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.55f;
                    var e = go.AddComponent<EnemyDrift>();
                    e.Setup(hp: 24f, score: 60, contact: 6f);
                    return e;
                }
                case EnemyType.Vortex:
                {
                    sr.sprite = ProcArt.Vortex();
                    var col = go.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.85f;
                    var e = go.AddComponent<EnemyVortex>();
                    e.Setup(hp: 48f, score: 90, contact: 4f);
                    return e;
                }
                case EnemyType.Tracker:
                {
                    sr.sprite = ProcArt.Tracker();
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.35f, 0.45f);
                    var e = go.AddComponent<EnemyTracker>();
                    e.Setup(hp: 30f, score: 80, contact: 5f);
                    return e;
                }
                case EnemyType.Cluster:
                {
                    sr.sprite = ProcArt.Cluster();
                    var col = go.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.75f;
                    var e = go.AddComponent<EnemyCluster>();
                    e.Setup(hp: 120f, score: 220, contact: 10f);
                    return e;
                }
                case EnemyType.Sentry:
                {
                    sr.sprite = ProcArt.Sentry();
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.2f, 1.7f);
                    var e = go.AddComponent<EnemySentry>();
                    e.Setup(hp: 80f, score: 150, contact: 8f);
                    return e;
                }
                case EnemyType.Bulwark:
                {
                    sr.sprite = ProcArt.Bulwark();
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.6f, 1.9f);
                    var e = go.AddComponent<EnemyBulwark>();
                    e.Setup(hp: 160f, score: 240, contact: 12f);
                    return e;
                }
                case EnemyType.Cannon:
                {
                    sr.sprite = ProcArt.CannonBase();
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.25f, 0.8f);
                    var e = go.AddComponent<EnemyCannon>();
                    e.Setup(hp: 70f, score: 160, contact: 0f);
                    return e;
                }
                default:
                {
                    sr.sprite = ProcArt.Linked();
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.5f, 1.3f);
                    var e = go.AddComponent<EnemyLinkedCore>();
                    e.Setup(hp: 150f, score: 260, contact: 8f);
                    return e;
                }
            }
        }
    }

    /// <summary>精英/Boss 级别敌人头顶的红色血条。</summary>
    public class EnemyHealthBar : MonoBehaviour
    {
        private Health health;
        private Transform fillT;
        private const float Width = 1.7f;

        public static void Attach(Health h, float yOffset)
        {
            if (h == null) return;
            var go = new GameObject("HpBar");
            go.transform.SetParent(h.transform, false);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);
            var bar = go.AddComponent<EnemyHealthBar>();
            bar.health = h;
            bar.Build();
        }

        private void Build()
        {
            var bg = new GameObject("Bg").AddComponent<SpriteRenderer>();
            bg.sprite = ProcArt.White;
            bg.color = new Color(0.04f, 0.03f, 0.05f, 0.9f);
            bg.sortingOrder = Order.Fx;
            bg.transform.SetParent(transform, false);
            bg.transform.localScale = new Vector3(Width + 0.1f, 0.18f, 1f);

            var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
            fill.sprite = ProcArt.White;
            fill.color = new Color(1f, 0.22f, 0.2f, 1f);
            fill.sortingOrder = Order.Fx + 1;
            fill.transform.SetParent(transform, false);
            fillT = fill.transform;
            fillT.localScale = new Vector3(Width, 0.11f, 1f);
        }

        void Update()
        {
            if (health == null || fillT == null) return;
            float r = Mathf.Clamp01(health.Ratio);
            if (r <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }
            fillT.localScale = new Vector3(Width * r, 0.11f, 1f);
            fillT.localPosition = new Vector3(-Width * (1f - r) * 0.5f, 0f, -0.02f);
        }
    }

    /// <summary>精英守将标记：专属名字条，击破前关卡通道不开启。</summary>
    public class EliteBoss : MonoBehaviour
    {
        public EnemyBase enemy;
        public string displayName = "精英守将";

        public void Setup(EnemyBase owner, string name)
        {
            enemy = owner;
            displayName = name;
        }

        public bool Alive { get { return enemy != null && !enemy.Dead; } }
    }
}