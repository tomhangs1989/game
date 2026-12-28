using System.Collections.Generic;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>标记物体所属阵营，供子弹判定敌我。</summary>
    public class TeamMember : MonoBehaviour
    {
        public Team team = Team.Enemy;
    }

    public class Projectile : MonoBehaviour
    {
        public SpriteRenderer sr;
        public Vector2 velocity;
        public float damage;
        public float life;
        public float radius = 0.12f;
        public float gravity;
        public bool explosive;
        public float explosionRadius;
        public Color color;
        public Team team;
        public string weaponId = "";
        public bool Active { get; private set; }

        private ProjectileManager owner;

        public void Bind(ProjectileManager mgr)
        {
            owner = mgr;
        }

        public void Launch(Vector2 pos, Vector2 dir, float speed, float dmg, float lifeTime, Team t, Color c,
            float size, bool expl, float explRadius, float grav)
        {
            transform.position = pos;
            velocity = dir.normalized * speed;
            // 敌方弹丸统一按难度系数加成，玩家武器不受影响
            damage = t == Team.Enemy ? dmg * EnemyTuning.Damage : dmg;
            life = lifeTime;
            team = t;
            color = c;
            radius = size * 0.5f;
            explosive = expl;
            explosionRadius = explRadius;
            gravity = grav;
            Active = true;
            gameObject.SetActive(true);
            sr.color = c;
            transform.localScale = Vector3.one * size;
            transform.rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
        }

        public void Despawn()
        {
            Active = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!Active) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            velocity += new Vector2(0f, -gravity * dt);
            Vector2 step = velocity * dt;
            transform.position += (Vector3)step;
            if (velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Euler(0f, 0f,
                    Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);

            life -= dt;
            if (life <= 0f)
            {
                if (explosive) Detonate();
                else Despawn();
                return;
            }

            Vector2 pos = transform.position;
            var cols = Physics2D.OverlapCircleAll(pos, radius);
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;

                // 先判定命中单位（敌人/玩家的碰撞体是 trigger，不会被物理阻挡）
                var tm = c.GetComponentInParent<TeamMember>();
                if (tm != null && tm.team != team)
                {
                    // 元枢主核没有血条：其他武器只被吸收，溯元刺才触发剧情分支
                    var core = tm.GetComponentInParent<BossArcZero>();
                    if (core != null)
                    {
                        core.OnProjectileHit(weaponId);
                        Fx.Impact(pos, color);
                        Despawn();
                        return;
                    }

                    if (explosive)
                    {
                        Detonate();
                    }
                    else
                    {
                        var h = tm.GetComponent<Health>();
                        if (h != null) h.TakeDamage(damage, pos);
                        Fx.Impact(pos, color);
                        Sfx.PlayHit();
                        Despawn();
                    }
                    return;
                }

                if (c.GetComponent<GroundMarker>() != null)
                {
                    if (explosive) Detonate();
                    else
                    {
                        Fx.Impact(pos, color);
                        Despawn();
                    }
                    return;
                }
            }

            // 掉出关卡
            if (pos.y < -12f && owner != null && owner.OnOutOfBounds != null) owner.OnOutOfBounds(pos);
        }

        private void Detonate()
        {
            Combat.Explode(transform.position, explosionRadius, damage, team);
            Despawn();
        }
    }

    public class ProjectileManager : MonoBehaviour
    {
        public static ProjectileManager I;

        private readonly List<Projectile> pool = new List<Projectile>();
        private readonly List<Projectile> active = new List<Projectile>();
        private Transform root;

        public System.Action<Vector2> OnOutOfBounds;

        void Awake()
        {
            I = this;
            var go = new GameObject("Bullets");
            go.transform.SetParent(transform, false);
            root = go.transform;
        }

        public Projectile Fire(Vector2 pos, Vector2 dir, float speed, float damage, float life, Team team,
            Color color, float size, bool explosive = false, float explosionRadius = 0f, float gravity = 0f,
            string weaponId = "")
        {
            Projectile p = null;
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].Active) { p = pool[i]; break; }
            }
            if (p == null)
            {
                var go = new GameObject("bullet");
                go.transform.SetParent(root, false);
                p = go.AddComponent<Projectile>();
                p.sr = go.AddComponent<SpriteRenderer>();
                p.sr.sprite = ProcArt.Bullet(Color.white, 10);
                p.sr.sortingOrder = Order.Bullet;
                p.Bind(this);
                pool.Add(p);
            }
            active.Remove(p);
            active.Add(p);
            p.weaponId = weaponId;
            p.Launch(pos, dir, speed, damage, life, team, color, size, explosive, explosionRadius, gravity);
            return p;
        }

        public void ClearAll()
        {
            for (int i = 0; i < pool.Count; i++)
                if (pool[i].Active) pool[i].Despawn();
            active.Clear();
        }

        /// <summary>清空场上所有敌方弹丸（壁垒弹反技能）。</summary>
        public void ClearEnemy()
        {
            for (int i = 0; i < active.Count; i++)
            {
                var p = active[i];
                if (p == null || !p.Active || p.team != Team.Enemy) continue;
                Fx.Impact(p.transform.position, p.color);
                p.Despawn();
            }
            active.Clear();
        }

        /// <summary>敌人简易射击：朝目标方向发射。</summary>
        public void EnemyShot(Vector2 from, Vector2 target, float speed, float damage, Color color, float size = 0.28f)
        {
            Vector2 dir = target - from;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
            Fire(from, dir.normalized, speed, damage, 3f, Team.Enemy, color, size);
        }
    }

    public static class Combat
    {
        public static void Explode(Vector2 pos, float radius, float damage, Team source, bool visual = true)
        {
            if (visual) Fx.Explosion(pos, radius, new Color(1f, 0.82f, 0.35f, 1f), new Color(1f, 0.45f, 0.2f, 1f));

            var cols = Physics2D.OverlapCircleAll(pos, radius);
            var done = new HashSet<Health>();
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                var tm = c.GetComponentInParent<TeamMember>();
                if (tm == null || tm.team == source) continue;
                var h = tm.GetComponent<Health>();
                if (h == null || done.Contains(h)) continue;
                done.Add(h);
                float d = Vector2.Distance(pos, h.transform.position);
                float falloff = Mathf.Clamp01(1f - d / Mathf.Max(0.01f, radius));
                h.TakeDamage(damage * (0.45f + 0.55f * falloff), pos);
            }
        }

        public static void DamageArea(Vector2 pos, float radius, float damage, Team source)
        {
            var cols = Physics2D.OverlapCircleAll(pos, radius);
            var done = new HashSet<Health>();
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                var tm = c.GetComponentInParent<TeamMember>();
                if (tm == null || tm.team == source) continue;
                var h = tm.GetComponent<Health>();
                if (h == null || done.Contains(h)) continue;
                done.Add(h);
                h.TakeDamage(damage, pos);
            }
        }
    }
}