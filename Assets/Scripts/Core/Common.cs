using UnityEngine;

namespace WarHeroes
{
    public enum Team { Player, Enemy }

    public static class Order
    {
        public const int BgFar = -60;
        public const int BgMid = -50;
        public const int BgNear = -40;
        public const int Terrain = -10;
        public const int Pickup = 0;
        public const int Enemy = 2;
        public const int Player = 4;
        public const int Bullet = 8;
        public const int Fx = 12;
        public const int Fore = 20;
    }

    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 point);
        bool Alive { get; }
    }

    /// <summary>生命值组件：敌人、玩家通用。</summary>
    public class Health : MonoBehaviour, IDamageable
    {
        public float max = 100f;
        public float Current { get; private set; }
        public bool invulnerable;
        /// <summary>护盾：优先于生命承受伤害（力场护盾等技能）。</summary>
        public float shield;

        public event System.Action<Health, float, Vector2> Damaged;
        public event System.Action<Health> Died;

        private SpriteRenderer sr;
        private Color baseColor;
        private float flashTimer;

        public bool Alive { get { return Current > 0f; } }
        public float Ratio { get { return max <= 0f ? 0f : Mathf.Clamp01(Current / max); } }

        void Awake()
        {
            if (Current <= 0f) Current = max;
            sr = GetComponent<SpriteRenderer>();
            if (sr != null) baseColor = sr.color;
        }

        public void Setup(float maxHp)
        {
            max = maxHp;
            Current = maxHp;
            shield = 0f;
        }

        public void SetRenderers(Color baseCol)
        {
            baseColor = baseCol;
        }

        public void TakeDamage(float amount, Vector2 point)
        {
            if (!Alive || invulnerable || amount <= 0f) return;

            // 护盾先吃伤害：被完全吸收时不算受击，也不触发受伤反馈
            if (shield > 0f)
            {
                float absorbed = Mathf.Min(shield, amount);
                shield -= absorbed;
                amount -= absorbed;
                flashTimer = 0.09f;
                if (amount <= 0f) return;
            }

            Current = Mathf.Max(0f, Current - amount);
            flashTimer = 0.09f;
            if (Damaged != null) Damaged(this, amount, point);
            if (Current <= 0f && Died != null) Died(this);
        }

        public void Heal(float amount)
        {
            Current = Mathf.Min(max, Current + amount);
        }

        void Update()
        {
            if (sr == null) return;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                sr.color = Color.Lerp(baseColor, Color.white, 0.85f);
                if (flashTimer <= 0f) sr.color = baseColor;
            }
        }
    }

    /// <summary>标记实心地形，供子弹/敌人寻路/落地检测使用。</summary>
    public class GroundMarker : MonoBehaviour { }

    /// <summary>单向平台：可按 S 下穿。</summary>
    public class OneWayPlatform : MonoBehaviour
    {
        private Collider2D col;
        private float timer;

        void Awake()
        {
            col = GetComponent<Collider2D>();
        }

        public void Drop(float duration)
        {
            if (col == null) return;
            col.enabled = false;
            timer = Mathf.Max(timer, duration);
        }

        void Update()
        {
            if (timer > 0f)
            {
                timer -= Time.deltaTime;
                if (timer <= 0f && col != null) col.enabled = true;
            }
        }
    }

    public static class PhysicsHelp
    {
        public static bool GroundBox(Vector2 center, Vector2 size, out Collider2D hit)
        {
            hit = null;
            var cols = Physics2D.OverlapBoxAll(center, size, 0f);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                if (c.GetComponent<GroundMarker>() != null || c.GetComponent<OneWayPlatform>() != null)
                {
                    hit = c;
                    return true;
                }
            }
            return false;
        }

        public static bool LineBlocked(Vector2 a, Vector2 b, GameObject ignore)
        {
            Vector2 d = b - a;
            float dist = d.magnitude;
            if (dist < 0.01f) return false;
            var hits = Physics2D.RaycastAll(a, d / dist, dist);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i].collider;
                if (h == null) continue;
                if (ignore != null && h.transform.IsChildOf(ignore.transform)) continue;
                if (h.GetComponent<GroundMarker>() != null) return true;
            }
            return false;
        }
    }
}