using UnityEngine;

namespace WarHeroes
{
    // ================================================================ 流窜AI（抽象型）

    /// <summary>逸流杂体：基础小怪，清理微小异常。贴身侵蚀，降低移动速度。</summary>
    public class EnemyDrift : EnemyBase
    {
        private float wave;
        private float seed;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 0.8f;
            seed = Random.value * 6f;
        }

        protected override void Think(float dt)
        {
            wave += dt;
            Vector3 pos = transform.position;
            if (player == null || player.Dead)
            {
                pos.x += Mathf.Sin(wave * 0.9f + seed) * 0.6f * dt;
                transform.position = pos;
                return;
            }

            Vector3 target = player.transform.position + Vector3.up * 0.75f;
            Vector3 d = target - pos;
            float dist = d.magnitude;
            if (dist > 0.9f) pos += d.normalized * 2.7f * dt;
            pos.y += Mathf.Sin(wave * 3.4f + seed) * 0.9f * dt;
            transform.position = pos;

            if (dist < 1.3f) player.ApplySlow(0.6f);

            // 只做轻微晃动，不改 scale（保持默认 1）
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(wave * 2.4f + seed) * 9f);
        }
    }

    /// <summary>锁序涡团：封锁区域数据通路。涡旋拉扯玩家，并压制武器充能。</summary>
    public class EnemyVortex : EnemyBase
    {
        private float t;
        private float homeY;
        private float seed;
        private bool suppressing;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 1.1f;
            homeY = transform.position.y;
            seed = Random.value * 6f;
        }

        protected override void Think(float dt)
        {
            t += dt;
            Vector3 pos = transform.position;
            pos.y = homeY + Mathf.Sin(t * 1.2f + seed) * 0.35f;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, t * 46f);

            bool inRange = false;
            if (player != null && !player.Dead)
            {
                Vector2 center = transform.position;
                Vector2 pc = (Vector2)player.transform.position + new Vector2(0f, 0.75f);
                float dist = Vector2.Distance(center, pc);
                if (dist < 7f)
                {
                    inRange = true;
                    // 把人往中心拽，同时压制武器充能
                    Vector2 pull = (center - pc).normalized;
                    if (player.body != null) player.body.velocity += pull * 10f * dt;
                    if (dist < 1.8f) player.ApplySlow(0.4f);
                }
            }

            if (inRange != suppressing)
            {
                suppressing = inRange;
                if (player != null && player.combat != null) player.combat.SetChargeSuppressed(inRange);
            }
        }

        void OnDestroy()
        {
            if (suppressing && player != null && player.combat != null)
                player.combat.SetChargeSuppressed(false);
        }
    }

    /// <summary>溯源侦流：追踪异常进程。贴身扫描，暴露玩家位置。</summary>
    public class EnemyTracker : EnemyBase
    {
        private float scanTimer = 3.2f;
        private float seed;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 0.85f;
            seed = Random.value * 6f;
        }

        protected override void Think(float dt)
        {
            if (player == null || player.Dead) return;

            Vector3 pos = transform.position;
            Vector3 target = player.transform.position + new Vector3(0f, 1f, 0f);
            Vector3 d = target - pos;
            float dist = d.magnitude;
            if (dist > 0.6f) pos += d.normalized * 5.2f * dt;
            pos.y += Mathf.Sin(animT * 5f + seed) * 0.25f * dt;
            transform.position = pos;

            if (Mathf.Abs(d.x) > 0.05f && sr != null) sr.flipX = d.x < 0f;

            // 周期性扫描：把坐标共享给附近的枢卫
            scanTimer -= dt;
            if (scanTimer <= 0f)
            {
                scanTimer = 3.6f;
                Fx.Ring(transform.position, 3.2f, new Color(0.4f, 0.95f, 1f, 0.8f), 0.4f);
            }
        }
    }

    /// <summary>歧变核絮：精英，自发聚合的异常集群。喷射碎片数据弹，伤害高。</summary>
    public class EnemyCluster : EnemyBase
    {
        private float cooldown = 1.6f;
        private int burstLeft;
        private float burstTimer;
        private float seed;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 1.1f;
            seed = Random.value * 6f;
            EnemyHealthBar.Attach(health, 1.5f);
        }

        protected override void Think(float dt)
        {
            if (player == null || player.Dead) return;

            Vector3 pos = transform.position;
            Vector3 target = player.transform.position + Vector3.up * 2.4f;
            Vector3 d = target - pos;
            if (d.magnitude > 5.5f) pos += d.normalized * 2.2f * dt;
            else if (d.magnitude < 3.2f) pos -= d.normalized * 1.6f * dt;
            pos.y += Mathf.Sin(animT * 1.6f + seed) * 0.5f * dt;
            transform.position = pos;

            if (burstLeft > 0)
            {
                burstTimer -= dt;
                if (burstTimer <= 0f)
                {
                    burstTimer = 0.14f;
                    burstLeft--;
                    Vector2 origin = transform.position;
                    Vector2 aim = (Vector2)player.transform.position + new Vector2(0f, 0.75f);
                    ProjectileManager.I.EnemyShot(origin, aim, 12f, 9f, new Color32(255, 96, 120, 255), 0.34f);
                    Fx.Muzzle(origin, (aim - origin).normalized);
                }
            }
            else
            {
                cooldown -= dt;
                if (cooldown <= 0f && CanSeePlayer(15f))
                {
                    cooldown = 2.3f;
                    burstLeft = 3;
                    burstTimer = 0f;
                    Sfx.PlayAlarm();
                }
            }
        }
    }

    // ================================================================ 枢卫机械单元（具象型）

    /// <summary>基础枢卫：标准防御单位，按路线巡逻，单发数据脉冲。</summary>
    public class EnemySentry : EnemyBase
    {
        private float homeX;
        private float dir = 1f;
        private float cooldown = 1.6f;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            homeX = transform.position.x;
            contactRange = 0.9f;
        }

        protected override void Think(float dt)
        {
            Vector3 pos = transform.position;

            if (player != null && !player.Dead && DistanceToPlayer() < 15f)
            {
                float dx = player.transform.position.x - pos.x;
                if (sr != null) sr.flipX = dx < 0f;

                cooldown -= dt;
                if (cooldown <= 0f && CanSeePlayer(16f))
                {
                    cooldown = 1.9f;
                    Vector2 origin = (Vector2)transform.position + new Vector2(0.35f * Mathf.Sign(dx), 0.9f);
                    Vector2 target = (Vector2)player.transform.position + new Vector2(0f, 0.75f);
                    ProjectileManager.I.EnemyShot(origin, target, 15f, 9f,
                        new Color32(120, 220, 255, 255), 0.3f);
                    Fx.Muzzle(origin, (target - origin).normalized);
                }
            }
            else
            {
                // 沿路线巡逻
                pos.x += dir * 1.5f * dt;
                if (Mathf.Abs(pos.x - homeX) > 4.5f)
                {
                    dir = -dir;
                    pos.x = Mathf.Clamp(pos.x, homeX - 4.5f, homeX + 4.5f);
                }
                if (sr != null) sr.flipX = dir < 0f;
            }

            SnapToGround(ref pos);
            transform.position = pos;
        }

        private void SnapToGround(ref Vector3 pos)
        {
            var hit = Physics2D.Raycast(new Vector2(pos.x, pos.y + 0.6f), Vector2.down, 4f);
            if (hit.collider != null && hit.collider.GetComponent<GroundMarker>() != null)
                pos.y = hit.point.y + 0.87f;
        }
    }

    /// <summary>枢卫壁垒：正面封锁，慢速冲撞。正面屏障免疫，需要绕后打侧面。</summary>
    public class EnemyBulwark : EnemyBase
    {
        private int facing = -1;
        private float turnTimer;
        private SpriteRenderer shieldSr;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 1.3f;

            var go = new GameObject("Shield");
            go.transform.SetParent(transform, false);
            shieldSr = go.AddComponent<SpriteRenderer>();
            shieldSr.sprite = ProcArt.White;
            shieldSr.color = new Color(0.45f, 0.9f, 1f, 0.28f);
            shieldSr.sortingOrder = Order.Enemy + 1;
            // 用绘制尺寸而不是放大 transform，物体默认 scale 保持 1
            shieldSr.drawMode = SpriteDrawMode.Tiled;
            shieldSr.tileMode = SpriteTileMode.Continuous;
            shieldSr.size = new Vector2(0.32f, 2f);
            go.transform.localPosition = new Vector3(-1.05f, 0.05f, 0f);
        }

        protected override void Think(float dt)
        {
            bool shielded = false;
            Vector3 pos = transform.position;

            if (player != null && !player.Dead)
            {
                float dx = player.transform.position.x - pos.x;
                turnTimer -= dt;
                if (turnTimer <= 0f && Mathf.Abs(dx) > 0.4f)
                {
                    turnTimer = 2.6f;
                    facing = dx > 0f ? 1 : -1;
                }

                // 缓慢逼近，把人堵在通道里
                if (Mathf.Abs(dx) > 2.2f)
                    pos.x = Mathf.MoveTowards(pos.x, player.transform.position.x, 1.5f * dt);

                // 正面屏障：玩家在正面一侧时免疫伤害
                shielded = Mathf.Abs(dx) < 8f && Mathf.Sign(dx) == facing;
            }

            if (sr != null) sr.flipX = facing < 0;
            if (shieldSr != null)
            {
                shieldSr.enabled = shielded;
                shieldSr.transform.localPosition = new Vector3(1.05f * facing, 0.05f, 0f);
            }
            health.invulnerable = shielded;

            SnapToGround(ref pos);
            transform.position = pos;
        }

        private void SnapToGround(ref Vector3 pos)
        {
            var hit = Physics2D.Raycast(new Vector2(pos.x, pos.y + 0.6f), Vector2.down, 4f);
            if (hit.collider != null && hit.collider.GetComponent<GroundMarker>() != null)
                pos.y = hit.point.y + 0.97f;
        }
    }

    /// <summary>枢卫讯炮：定点远程压制。连续多发数据弹，预警范围大，从不移动。</summary>
    public class EnemyCannon : EnemyBase
    {
        private Transform barrel;
        private SpriteRenderer barrelSr;
        private float cooldown = 1.4f;
        private float burstTimer;
        private int burstLeft;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 0f;

            var go = new GameObject("Barrel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.12f, 0.18f, 0f);
            barrelSr = go.AddComponent<SpriteRenderer>();
            barrelSr.sprite = ProcArt.CannonGun();
            barrelSr.sortingOrder = Order.Enemy + 1;
            barrel = go.transform;
        }

        protected override void Think(float dt)
        {
            if (player == null || barrel == null) return;

            Vector2 origin = (Vector2)transform.position + new Vector2(0.1f, 0.18f);
            Vector2 target = (Vector2)player.transform.position + new Vector2(0f, 0.75f);
            Vector2 d = target - origin;
            barrel.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            barrelSr.flipY = d.x < 0f;

            if (burstLeft > 0)
            {
                burstTimer -= dt;
                if (burstTimer <= 0f)
                {
                    burstTimer = 0.12f;
                    burstLeft--;
                    ProjectileManager.I.EnemyShot(origin, target, 17f, 8f,
                        new Color32(120, 220, 255, 255), 0.32f);
                    Fx.Muzzle(origin, d.normalized);
                }
            }
            else if (CanSeePlayer(21f))
            {
                cooldown -= dt;
                if (cooldown <= 0f)
                {
                    cooldown = 2.6f;
                    burstLeft = 5;
                    burstTimer = 0f;
                    Sfx.PlayAlarm();
                }
            }
        }
    }

    /// <summary>枢卫联核：精英，多机同步协同。三方向同时开火，封锁走位。</summary>
    public class EnemyLinkedCore : EnemyBase
    {
        private float homeY;
        private float cooldown = 1.5f;
        private float seed;

        public void Setup(float hp, int score, float contact)
        {
            SetupInternal(hp, score, contact);
            contactRange = 1.3f;
            homeY = transform.position.y;
            seed = Random.value * 6f;
            EnemyHealthBar.Attach(health, 1.6f);

            // 三台小型机体由数据链相连
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Unit" + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(i == 0 ? -0.95f : 0.95f, i == 0 ? 0.5f : -0.5f, 0f);
                go.transform.localScale = Vector3.one * 0.85f;
                var usr = go.AddComponent<SpriteRenderer>();
                usr.sprite = ProcArt.Linked();
                usr.sortingOrder = Order.Enemy;
            }
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Link" + i);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 27f : -27f);
                var lsr = go.AddComponent<SpriteRenderer>();
                lsr.sprite = ProcArt.White;
                lsr.color = new Color(0.5f, 0.95f, 1f, 0.45f);
                lsr.sortingOrder = Order.Enemy - 1;
                lsr.drawMode = SpriteDrawMode.Tiled;
                lsr.tileMode = SpriteTileMode.Continuous;
                lsr.size = new Vector2(2f, 0.08f);
            }
        }

        protected override void Think(float dt)
        {
            Vector3 pos = transform.position;
            pos.y = homeY + Mathf.Sin(animT * 1.4f + seed) * 0.4f;
            transform.position = pos;

            if (player == null || player.Dead) return;

            cooldown -= dt;
            if (cooldown > 0f || !CanSeePlayer(18f)) return;

            cooldown = 2.8f;
            Vector2 origin = transform.position;
            Vector2 aim = ((Vector2)player.transform.position + new Vector2(0f, 0.75f) - origin).normalized;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, i * 18f) * aim;
                ProjectileManager.I.Fire(origin, dir, 16f, 10f, 3f, Team.Enemy,
                    new Color32(120, 230, 255, 255), 0.32f);
            }
            Fx.Flash(origin, 1.4f, new Color(0.5f, 0.95f, 1f, 1f));
            Sfx.Shoot("cannon");
        }
    }
}