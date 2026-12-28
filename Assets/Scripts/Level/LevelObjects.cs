using UnityEngine;

namespace WarHeroes
{
    public class Checkpoint : MonoBehaviour
    {
        public int index;
        private SpriteRenderer pole;
        private SpriteRenderer glow;
        private bool active;

        public void Setup(int index, SpriteRenderer pole, SpriteRenderer glow)
        {
            this.index = index;
            this.pole = pole;
            this.glow = glow;
        }

        public void ForceActive()
        {
            active = true;
            if (pole != null) pole.color = new Color32(70, 220, 255, 255);
            if (glow != null)
            {
                glow.color = new Color(0.35f, 0.95f, 1f, 0.95f);
                glow.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            }
        }

        void Update()
        {
            if (active || GameManager.I == null || GameManager.I.Player == null) return;
            var p = GameManager.I.Player;
            if (p.Dead) return;
            Vector3 d = p.transform.position - transform.position;
            if (Mathf.Abs(d.x) < 1.1f && Mathf.Abs(d.y) < 2f)
            {
                ForceActive();
                GameManager.I.SetCheckpoint(index, transform.position + Vector3.up * 0.05f);
                if (GameManager.I.Hud != null) GameManager.I.Hud.Toast("存档成功");
                Fx.Ring(transform.position + Vector3.up * 1.55f, 1.8f, new Color(0.4f, 1f, 1f, 0.9f), 0.45f);
                Sfx.PlayPickup();
            }
        }
    }

    public class GoalZone : MonoBehaviour
    {
        private SpriteRenderer glow;
        private float t;
        private bool used;

        public void Setup(SpriteRenderer glow)
        {
            this.glow = glow;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (glow != null)
            {
                float a = 0.35f + Mathf.Abs(Mathf.Sin(t * 2.2f)) * 0.45f;
                Color c = glow.color;
                c.a = a;
                glow.color = c;
            }

            if (used || GameManager.I == null || GameManager.I.Player == null) return;
            var p = GameManager.I.Player;
            if (p.Dead) return;
            if (Mathf.Abs(p.transform.position.x - transform.position.x) < 1.4f && !p.Dead)
            {
                // 守将未击破、关卡未结算时返回 false，玩家离开再回来仍能触发
                if (GameManager.I.OnGoalReached()) used = true;
            }
        }
    }

    public class PickupItem : MonoBehaviour
    {
        private PickupKind kind;
        private int weaponIndex;
        private SpriteRenderer sr;
        private SpriteRenderer icon;
        private float baseY;
        private float t;
        private bool taken;

        public void Setup(PickupKind kind, int weaponIndex, SpriteRenderer sr, SpriteRenderer icon)
        {
            this.kind = kind;
            this.weaponIndex = weaponIndex;
            this.sr = sr;
            this.icon = icon;
            baseY = transform.position.y;
        }

        void Update()
        {
            if (taken) return;
            t += Time.deltaTime;
            transform.position = new Vector3(transform.position.x, baseY + Mathf.Sin(t * 2.4f) * 0.09f, 0f);
            if (icon != null)
                icon.transform.localScale = Vector3.one * (0.5f + Mathf.Abs(Mathf.Sin(t * 2f)) * 0.12f);

            if (GameManager.I == null || GameManager.I.Player == null || !GameManager.I.InputActive) return;
            var p = GameManager.I.Player;
            if (p.Dead) return;

            // 走近即自动拾取
            float d = Vector2.Distance(p.transform.position + Vector3.up * 0.6f, transform.position);
            if (d < 1.5f) Collect();
        }

        private void Collect()
        {
            if (taken || GameManager.I == null) return;
            taken = true;
            var pc = GameManager.I.PlayerCombat;
            var p = GameManager.I.Player;

            if (kind == PickupKind.Weapon)
            {
                if (pc != null && !pc.IsUnlocked(weaponIndex))
                {
                    GameManager.I.UnlockWeapon(weaponIndex, true);
                    GameManager.I.Hud.Toast("获得武器：" + WeaponFactory.Get(weaponIndex).displayName);
                }
                else if (pc != null)
                {
                    pc.AddAmmo(weaponIndex, 40);
                    GameManager.I.Hud.Toast("弹药补给 +40");
                }
            }
            else if (kind == PickupKind.Health)
            {
                if (p != null) p.health.Heal(45f);
                GameManager.I.Hud.Toast("维修包：生命值 +45");
            }
            else if (kind == PickupKind.Shard)
            {
                GameManager.I.CollectShard(weaponIndex);
            }
            else
            {
                if (pc != null) pc.AddHealthAmmoAll(60);
                GameManager.I.Hud.Toast("弹药箱：各武器 +60");
            }

            Fx.Ring(transform.position, 1.6f, new Color(1f, 0.9f, 0.5f, 0.9f), 0.35f);
            Fx.Burst(transform.position, new Color(1f, 0.9f, 0.5f, 1f), 10, 5f, 0.4f, 0.22f);
            Sfx.PlayPickup();
            Destroy(gameObject);
        }
    }

    public class Hazard : MonoBehaviour
    {
        private float cooldown;

        void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (cooldown > 0f || other == null) return;
            var tm = other.GetComponent<TeamMember>();
            if (tm == null || tm.team != Team.Player) return;
            var h = other.GetComponent<Health>();
            if (h == null) return;
            h.TakeDamage(16f, transform.position);
            cooldown = 0.7f;
        }
    }

    /// <summary>移动平台 / 升降台：会载着站在上面的玩家一起移动。</summary>
    public class MovingPlatform : MonoBehaviour
    {
        private Rigidbody2D rb;
        private Vector2 pointA, pointB, size;
        private float speed = 1.5f, len = 1f, t;

        public void Setup(Vector2 a, Vector2 b, float moveSpeed, Vector2 platSize)
        {
            pointA = a;
            pointB = b;
            speed = Mathf.Max(0.15f, moveSpeed);
            size = platSize;
            len = Mathf.Max(0.05f, Vector2.Distance(a, b));

            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var c = gameObject.AddComponent<BoxCollider2D>();
            c.size = platSize;

            // 标记为可站立地面：否则玩家踩在移动平台上时落地检测失败，会跳不起来
            gameObject.AddComponent<GroundMarker>();

            transform.position = a;
        }

        void FixedUpdate()
        {
            t += speed * Time.fixedDeltaTime / len;
            Vector2 target = Vector2.Lerp(pointA, pointB, Mathf.PingPong(t, 1f));
            Vector2 delta = target - (Vector2)transform.position;
            rb.MovePosition(target);

            var p = GameManager.I != null ? GameManager.I.Player : null;
            if (p != null && !p.Dead && IsRiding(p))
                p.transform.position += (Vector3)delta;
        }

        private bool IsRiding(PlayerController p)
        {
            float top = transform.position.y + size.y * 0.5f;
            float dy = p.transform.position.y - top;
            return dy > -0.3f && dy < 0.4f &&
                   Mathf.Abs(p.transform.position.x - transform.position.x) < size.x * 0.5f + 0.35f;
        }
    }

    /// <summary>定时激光栅栏：开启时伤害玩家，关闭时可安全通过。</summary>
    public class LaserGate : MonoBehaviour
    {
        private SpriteRenderer beam;
        private float phase, timer, dmgCd;
        private bool on;

        private const float OnTime = 1.9f;
        private const float OffTime = 1.5f;
        private const float WarnTime = 0.45f;

        private static readonly Color OnColor = new Color(1f, 0.22f, 0.18f, 0.95f);
        private static readonly Color WarnColor = new Color(1f, 0.65f, 0.2f, 0.75f);
        private static readonly Color OffColor = new Color(1f, 0.3f, 0.25f, 0.1f);

        public void Setup(SpriteRenderer beam, float phase)
        {
            this.beam = beam;
            this.phase = phase;
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (dmgCd > 0f) dmgCd -= Time.deltaTime;

            float cycle = OnTime + OffTime;
            float t = Mathf.Repeat(timer + phase, cycle);
            on = t < OnTime;

            if (beam == null) return;
            if (on) beam.color = OnColor;
            else if (Mathf.Repeat(t - OnTime, cycle) < WarnTime) beam.color = WarnColor;
            else beam.color = OffColor;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!on || dmgCd > 0f || other == null) return;
            var tm = other.GetComponent<TeamMember>();
            if (tm == null || tm.team != Team.Player) return;
            var h = other.GetComponent<Health>();
            if (h == null) return;
            h.TakeDamage(14f, transform.position);
            dmgCd = 0.8f;
        }
    }
}