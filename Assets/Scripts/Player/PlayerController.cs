using UnityEngine;

namespace WarHeroes
{
    /// <summary>主角控制器：A/D 移动、W 跳跃、S 下蹲（可下穿薄板）、左键射击。</summary>
    public class PlayerController : MonoBehaviour
    {
        public Rigidbody2D body;
        public BoxCollider2D box;
        public Transform bodyT;
        public SpriteRenderer bodySr;
        public Transform gunT;
        public SpriteRenderer gunSr;
        public SpriteRenderer glowSr;
        public Health health;
        public PlayerCombat combat;

        public float moveSpeed = 7.2f;
        public float crouchSpeed = 3.4f;
        public float jumpSpeed = 15.2f;
        public float gravityScale = 3.4f;

        public int Facing { get; private set; }
        public Vector2 AimDir { get; private set; }
        public bool Grounded { get; private set; }
        public bool Crouching { get; private set; }
        public bool InputEnabled = true;
        public bool Dead { get; private set; }

        private float coyote;
        private float jumpBuffer;
        private float invuln;
        private float bobT;
        private float recoil;
        private float slowTimer;
        private float speedBuff;
        private float speedBuffTimer;
        private Collider2D groundCol;
        private Vector3 bodyBasePos;
        private SpriteRenderer[] allRenderers;

        public Vector3 MuzzlePos
        {
            get
            {
                if (gunT == null)
                    return transform.position + new Vector3(0.78f * Facing, Crouching ? 0.45f : 1.02f, 0f);
                return gunT.position + gunT.right * 0.46f;
            }
        }

        public static PlayerController Create(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.4f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.62f, 1.5f);
            bc.offset = new Vector2(0f, 0.75f);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(go.transform, false);
            bodyGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = ProcArt.PlayerBody();
            bodySr.sortingOrder = Order.Player;

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            glowGo.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = ProcArt.Glow(64);
            glowSr.color = new Color(0.32f, 0.9f, 1f, 0.22f);
            glowSr.sortingOrder = Order.Player - 1;

            var gunGo = new GameObject("Gun");
            gunGo.transform.SetParent(go.transform, false);
            gunGo.transform.localPosition = new Vector3(0.26f, 1.0f, 0f);
            var gunSr = gunGo.AddComponent<SpriteRenderer>();
            gunSr.sprite = ProcArt.PlayerGun();
            gunSr.sortingOrder = Order.Player + 1;

            var tm = go.AddComponent<TeamMember>();
            tm.team = Team.Player;

            var hp = go.AddComponent<Health>();
            hp.Setup(100f);

            var pc = go.AddComponent<PlayerController>();
            pc.body = rb;
            pc.box = bc;
            pc.bodyT = bodyGo.transform;
            pc.bodySr = bodySr;
            pc.gunT = gunGo.transform;
            pc.gunSr = gunSr;
            pc.glowSr = glowSr;
            pc.health = hp;
            pc.bodyBasePos = bodyGo.transform.localPosition;
            pc.allRenderers = go.GetComponentsInChildren<SpriteRenderer>();
            pc.AimDir = Vector2.right;
            return pc;
        }

        void Start()
        {
            if (combat == null) combat = gameObject.GetComponent<PlayerCombat>();
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
        }

        private void OnDamaged(Health h, float amount, Vector2 point)
        {
            invuln = 0.9f;
            health.invulnerable = true;
            if (GameManager.I != null) GameManager.I.RegisterPlayerHit();
            Sfx.PlayHurt();
            Fx.Burst(point, new Color(1f, 0.4f, 0.35f, 1f), 8, 4f, 0.35f, 0.22f);
            if (CameraRig.I != null) CameraRig.I.Shake(0.3f);
            if (GameManager.I != null) GameManager.I.Hud.FlashDamage();
            body.velocity = new Vector2(-Facing * 4f, 3f);
        }

        private void OnDied(Health h)
        {
            Dead = true;
            InputEnabled = false;
            Fx.Explosion(transform.position + Vector3.up * 0.8f, 2.4f, new Color(0.9f, 0.95f, 1f, 1f),
                new Color(0.3f, 0.9f, 1f, 1f));
            if (GameManager.I != null) GameManager.I.OnPlayerDied();
        }

        public void Teleport(Vector3 pos)
        {
            transform.position = pos;
            body.velocity = Vector2.zero;
            body.position = pos;
            invuln = 1.2f;
            health.invulnerable = true;
            Dead = false;
            InputEnabled = true;
            foreach (var r in allRenderers) if (r != null) r.enabled = true;
        }

        public void ReviveFull()
        {
            health.Setup(health.max);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool canAct = InputEnabled && !Dead && GameManager.I != null && GameManager.I.InputActive;

            bool groundedNow = CheckGround(out groundCol);
            if (groundedNow) coyote = 0.12f;
            else coyote -= dt;
            Grounded = groundedNow;

            if (jumpBuffer > 0f) jumpBuffer -= dt;
            if (slowTimer > 0f) slowTimer -= dt;
            if (speedBuffTimer > 0f)
            {
                speedBuffTimer -= dt;
                if (speedBuffTimer <= 0f) speedBuff = 0f;
            }
            if (invuln > 0f)
            {
                invuln -= dt;
                float a = Mathf.PingPong(Time.unscaledTime * 12f, 1f) * 0.6f + 0.4f;
                for (int i = 0; i < allRenderers.Length; i++)
                {
                    if (allRenderers[i] == null) continue;
                    Color c = allRenderers[i].color;
                    c.a = a;
                    allRenderers[i].color = c;
                }
                if (invuln <= 0f)
                {
                    health.invulnerable = false;
                    for (int i = 0; i < allRenderers.Length; i++)
                    {
                        if (allRenderers[i] == null) continue;
                        Color c = allRenderers[i].color;
                        c.a = 1f;
                        allRenderers[i].color = c;
                    }
                }
            }

            if (!canAct)
            {
                SetCrouch(false);
                UpdateVisuals(dt, false, 0f);
                return;
            }

            // ---- 动作输入 ----
            if (InputMap.Up) jumpBuffer = 0.13f;

            bool wantCrouch = InputMap.Down && Grounded;
            if (wantCrouch && !Crouching)
            {
                var ow = groundCol != null ? groundCol.GetComponent<OneWayPlatform>() : null;
                if (ow != null)
                {
                    ow.Drop(0.42f);
                    transform.position += Vector3.down * 0.08f;
                    coyote = 0f;
                    Grounded = false;
                    wantCrouch = false;
                }
            }
            SetCrouch(wantCrouch || CeilingBlocked());

            // 头顶有东西时不能站起（低矮通道里保持下蹲）

            if (jumpBuffer > 0f && coyote > 0f && !Crouching)
            {
                jumpBuffer = 0f;
                coyote = 0f;
                Vector2 v = body.velocity;
                v.y = jumpSpeed;
                body.velocity = v;
                Grounded = false;
                Sfx.PlayJump();
                Fx.Burst(transform.position + Vector3.up * 0.1f, new Color(0.6f, 0.9f, 1f, 1f), 5, 2.5f, 0.3f, 0.2f);
            }

            float h = canAct ? InputMap.Horizontal : 0f;
            if (canAct) UpdateAim();

            UpdateVisuals(dt, Mathf.Abs(h) > 0.01f && Grounded, h);
        }

        /// <summary>鼠标决定朝向与射击角度。</summary>
        private void UpdateAim()
        {
            var cam = CameraRig.I != null ? CameraRig.I.cam : Camera.main;
            if (cam == null) return;

            Vector3 screen = Input.mousePosition;
            // 鼠标坐标按当前渲染分辨率钳制，防止分辨率切换瞬间坐标越界导致瞄准跳变
            screen.x = Mathf.Clamp(screen.x, 0f, Mathf.Max(1f, Screen.width - 1f));
            screen.y = Mathf.Clamp(screen.y, 0f, Mathf.Max(1f, Screen.height - 1f));
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, Crouching ? 0.5f : 1.0f);
            Vector2 d = new Vector2(world.x - origin.x, world.y - origin.y);
            if (d.sqrMagnitude < 0.0004f) return;

            AimDir = d.normalized;
            if (Mathf.Abs(d.x) > 0.08f) Facing = d.x > 0f ? 1 : -1;
        }

        private bool CeilingBlocked()
        {
            if (!Crouching) return false;
            var hits = Physics2D.OverlapBoxAll((Vector2)transform.position + new Vector2(0f, 0.95f),
                new Vector2(0.5f, 0.85f), 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i];
                if (c == null || c == box || c.isTrigger) continue;
                if (c.GetComponent<GroundMarker>() != null) return true;
            }
            return false;
        }

        private void SetCrouch(bool value)
        {
            if (Crouching == value) return;
            Crouching = value;
            if (value)
            {
                box.size = new Vector2(0.62f, 0.95f);
                box.offset = new Vector2(0f, 0.475f);
                bodyT.localScale = new Vector3(1f, 0.66f, 1f);
                bodyT.localPosition = new Vector3(0f, 0.48f, 0f);
            }
            else
            {
                box.size = new Vector2(0.62f, 1.5f);
                box.offset = new Vector2(0f, 0.75f);
                bodyT.localScale = Vector3.one;
                bodyT.localPosition = bodyBasePos;
            }
        }

        private void UpdateVisuals(float dt, bool moving, float h)
        {
            bodySr.flipX = Facing < 0;
            gunT.localScale = Vector3.one;
            float ang = Mathf.Atan2(AimDir.y, AimDir.x) * Mathf.Rad2Deg;
            gunT.rotation = Quaternion.Euler(0f, 0f, ang);
            if (gunSr != null) gunSr.flipY = AimDir.x < 0f;

            if (moving)
            {
                bobT += dt * 11f;
                float bob = Mathf.Abs(Mathf.Sin(bobT)) * 0.07f;
                bodyT.localPosition = new Vector3(bodyT.localPosition.x,
                    (Crouching ? 0.48f : bodyBasePos.y) + bob, 0f);
            }
            else
            {
                bobT = 0f;
            }

            if (recoil > 0f) recoil = Mathf.Max(0f, recoil - dt * 6f);

            float gunY = Crouching ? 0.45f : 1.0f;
            float kick = recoil * 0.1f;
            gunT.localPosition = new Vector3(0.26f - kick * AimDir.x, gunY - kick * AimDir.y, 0f);
        }

        public void PlayRecoil()
        {
            recoil = 1f;
        }

        /// <summary>被流窜AI侵蚀 / 涡团拉扯：短时间内移动速度下降。</summary>
        public void ApplySlow(float duration)
        {
            slowTimer = Mathf.Max(slowTimer, duration);
        }

        /// <summary>清除减速（短距跃迁等位移技能用）。</summary>
        public void ClearSlow()
        {
            slowTimer = 0f;
        }

        /// <summary>临时加速：bonus 为比例（0.4 = +40%）。</summary>
        public void AddSpeedBuff(float bonus, float duration)
        {
            speedBuff = Mathf.Max(speedBuff, bonus);
            speedBuffTimer = Mathf.Max(speedBuffTimer, duration);
        }

        /// <summary>按角色主色调整机体光晕，让四名特工在场景里一眼可辨。</summary>
        public void SetAccent(Color c)
        {
            if (glowSr != null) glowSr.color = new Color(c.r, c.g, c.b, 0.26f);
        }

        /// <summary>进入无敌状态（闪烁提示由 Update 里的 invuln 处理）。</summary>
        public void SetInvuln(float duration)
        {
            if (duration <= 0f) return;
            invuln = Mathf.Max(invuln, duration);
            if (health != null) health.invulnerable = true;
        }

        /// <summary>
        /// 位移冲刺：沿 dir 移动 distance，途中遇到实心地形就提前停下，不会穿墙。
        /// </summary>
        public void Dash(Vector2 dir, float distance, float invulnTime)
        {
            if (Dead || distance <= 0f) return;
            Vector2 d = dir.sqrMagnitude > 0.0001f ? dir.normalized : new Vector2(Facing, 0f);

            Vector2 start = (Vector2)transform.position + new Vector2(0f, 0.75f);
            float allowed = distance;
            var hits = Physics2D.RaycastAll(start, d, distance);
            for (int i = 0; i < hits.Length; i++)
            {
                var c = hits[i].collider;
                if (c == null || c == box || c.isTrigger) continue;
                if (c.GetComponent<GroundMarker>() != null || c.GetComponent<OneWayPlatform>() != null)
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, hits[i].distance - 0.45f));
            }

            Vector3 delta = (Vector3)(d * allowed);
            transform.position += delta;
            body.position = transform.position;
            body.velocity = new Vector2(d.x * 5f, Mathf.Min(body.velocity.y, 1f));

            if (invulnTime > 0f) SetInvuln(invulnTime);
            Fx.Burst(transform.position + Vector3.up * 0.75f, new Color(0.6f, 0.95f, 1f, 0.9f), 8, 4f, 0.3f, 0.2f);
        }

        private bool CheckGround(out Collider2D col)
        {
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.07f);
            return PhysicsHelp.GroundBox(center, new Vector2(0.52f, 0.14f), out col);
        }

        void FixedUpdate()
        {
            if (Dead) return;
            bool canAct = InputEnabled && GameManager.I != null && GameManager.I.InputActive;
            float h = canAct ? InputMap.Horizontal : 0f;
            float speed = Crouching ? crouchSpeed : moveSpeed;
            speed *= 1f + speedBuff;
            if (slowTimer > 0f) speed *= 0.6f;
            float target = h * speed;
            float accel = Grounded ? 70f : 34f;
            Vector2 v = body.velocity;
            v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);
            v.y = Mathf.Max(v.y, -28f);
            body.velocity = v;
            body.gravityScale = v.y < -0.5f ? gravityScale * 1.2f : gravityScale;
        }
    }
}