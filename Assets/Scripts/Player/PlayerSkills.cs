using UnityEngine;

namespace WarHeroes
{
    /// <summary>
    /// 主角技能系统：Q / E / Shift 三个槽，冷却与效果全部由 CharacterData 定义。
    /// 冷却按「充能段」统一处理：普通技能只有 1 段，多段冲刺有 N 段。
    /// </summary>
    public class PlayerSkills : MonoBehaviour
    {
        private CharacterDef def;
        private PlayerController player;
        private PlayerCombat combat;

        private float[] cd;
        private int[] charges;
        private float shieldTimer;

        public CharacterDef Character { get { return def; } }
        public int SlotCount { get { return 3; } }

        public void Init(CharacterDef character, PlayerController owner)
        {
            def = character;
            player = owner;
            combat = owner != null ? owner.combat : null;
            if (combat == null && owner != null) combat = owner.GetComponent<PlayerCombat>();

            cd = new float[3];
            charges = new int[3];
            for (int i = 0; i < 3; i++)
                charges[i] = def != null ? def.Get(i).charges : 1;
            shieldTimer = 0f;
        }

        public SkillDef Get(int slot)
        {
            return def != null ? def.Get(slot) : null;
        }

        /// <summary>当前槽剩余冷却（充能中时为距下一段的秒数）。</summary>
        public float Remaining(int slot)
        {
            return cd != null && slot >= 0 && slot < 3 ? cd[slot] : 0f;
        }

        public int Charges(int slot)
        {
            return charges != null && slot >= 0 && slot < 3 ? charges[slot] : 0;
        }

        public bool Ready(int slot)
        {
            return Charges(slot) > 0;
        }

        public string KeyLabel(int slot)
        {
            return CharacterDef.SlotKey(slot);
        }

        void Update()
        {
            if (def == null || player == null || cd == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 冷却 / 充能回复
            for (int i = 0; i < 3; i++)
            {
                var s = def.Get(i);
                if (charges[i] >= s.charges) continue;
                cd[i] -= dt;
                if (cd[i] <= 0f)
                {
                    charges[i]++;
                    cd[i] = charges[i] < s.charges ? s.cooldown : 0f;
                }
            }

            // 护盾到期：把剩余吸收量清掉
            if (shieldTimer > 0f)
            {
                shieldTimer -= dt;
                if (shieldTimer <= 0f && player.health != null) player.health.shield = 0f;
            }
            if (player.Dead && player.health != null && player.health.shield > 0f)
            {
                player.health.shield = 0f;
                shieldTimer = 0f;
            }

            var gm = GameManager.I;
            if (gm == null || !gm.InputActive || player.Dead) return;

            if (InputMap.Skill1) Use(0);
            if (InputMap.Skill2) Use(1);
            if (InputMap.Skill3) Use(2);
        }

        private void Use(int slot)
        {
            var s = def.Get(slot);
            if (s == null || charges[slot] <= 0) return;

            charges[slot]--;
            cd[slot] = s.cooldown;
            Execute(s);
            Sfx.PlayUi();
        }

        // ---------------------------------------------------------------- 效果

        private void Execute(SkillDef s)
        {
            Vector2 aim = player.AimDir.sqrMagnitude > 0.01f
                ? player.AimDir.normalized
                : new Vector2(player.Facing, 0f);
            Vector2 center = (Vector2)player.transform.position + new Vector2(0f, 0.75f);

            switch (s.kind)
            {
                case SkillKind.FreeCompute:
                    if (combat != null) combat.BeginFreeFire(s.duration);
                    Fx.Ring(center, 1.8f, new Color(0.45f, 0.95f, 1f, 0.85f), 0.4f);
                    Toast(s.name + " · 算力消耗解除");
                    break;

                case SkillKind.StunAround:
                {
                    int n = StunArea(center, s.radius, s.duration);
                    if (combat != null) combat.AddCompute(s.amount);
                    Fx.Ring(center, s.radius, new Color(0.72f, 0.6f, 1f, 0.55f), 0.5f);
                    Toast(s.name + " · 瘫痪 " + n + " 个目标，算力 +" + Mathf.RoundToInt(s.amount));
                    break;
                }

                case SkillKind.DashForward:
                    player.Dash(aim, s.distance, s.duration);
                    Fx.Directional(center, aim, new Color(0.5f, 0.95f, 1f, 1f), 10, 8f);
                    break;

                case SkillKind.StunNearby:
                {
                    int n = StunArea(center, s.radius, s.duration);
                    Fx.Ring(center, s.radius, new Color(0.72f, 0.6f, 1f, 0.6f), 0.5f);
                    Toast(s.name + " · 瘫痪 " + n + " 个目标");
                    break;
                }

                case SkillKind.StunNearest:
                {
                    var target = NearestEnemy(center, s.radius);
                    if (target != null)
                    {
                        target.Stun(s.duration);
                        Fx.Ring(target.transform.position, 1.6f, new Color(0.72f, 0.6f, 1f, 0.9f), 0.45f);
                        Toast(s.name + " · " + Mathf.RoundToInt(s.duration) + " 秒逻辑改写");
                    }
                    else Toast(s.name + " · 范围内没有目标");
                    break;
                }

                case SkillKind.Backstep:
                    player.Dash(new Vector2(-player.Facing, 0f), s.distance, 0.2f);
                    player.ClearSlow();
                    Fx.Burst(center, new Color(0.6f, 0.9f, 1f, 1f), 8, 4f, 0.3f, 0.2f);
                    break;

                case SkillKind.Shield:
                    if (player.health != null) player.health.shield = s.amount;
                    shieldTimer = s.duration;
                    Fx.Ring(center, 1.7f, new Color(1f, 0.82f, 0.45f, 0.85f), 0.45f);
                    Toast(s.name + " · 吸收 " + Mathf.RoundToInt(s.amount) + " 伤害");
                    break;

                case SkillKind.Deflect:
                    player.SetInvuln(s.duration);
                    if (ProjectileManager.I != null) ProjectileManager.I.ClearEnemy();
                    Fx.Ring(center, 2.4f, new Color(1f, 0.9f, 0.55f, 0.9f), 0.35f);
                    Fx.Flash(center, 2.2f, new Color(1f, 0.88f, 0.5f, 1f));
                    Toast(s.name + " · 弹丸已清空");
                    break;

                case SkillKind.Stomp:
                    Stomp(center, s.radius, s.amount);
                    break;

                case SkillKind.PhaseWalk:
                    player.SetInvuln(s.duration);
                    player.AddSpeedBuff(s.amount, s.duration);
                    Fx.Flash(center, 1.8f, new Color(0.55f, 1f, 0.75f, 1f));
                    Toast(s.name + " · 虚化 " + s.duration.ToString("0.#") + " 秒");
                    break;

                case SkillKind.Decoy:
                    player.SetInvuln(s.duration);
                    player.AddSpeedBuff(s.amount, Mathf.Max(s.buffDuration, s.duration));
                    Fx.Flash(center, 2f, new Color(0.6f, 1f, 0.8f, 1f));
                    Fx.Ring(center, 2.2f, new Color(0.6f, 1f, 0.8f, 0.7f), 0.4f);
                    Toast(s.name + " · 残影偏移");
                    break;

                case SkillKind.BlinkCharges:
                    player.Dash(aim, s.distance, s.duration);
                    Fx.Directional(center, aim, new Color(0.6f, 1f, 0.8f, 1f), 8, 7f);
                    break;
            }
        }

        private int StunArea(Vector2 center, float radius, float duration)
        {
            var enemies = Object.FindObjectsOfType<EnemyBase>();
            int n = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || e.Dead) continue;
                if (Vector2.Distance(center, e.transform.position) > radius) continue;
                e.Stun(duration);
                Fx.Ring(e.transform.position, 1.3f, new Color(0.72f, 0.6f, 1f, 0.8f), 0.32f);
                n++;
            }
            return n;
        }

        private EnemyBase NearestEnemy(Vector2 center, float radius)
        {
            var enemies = Object.FindObjectsOfType<EnemyBase>();
            EnemyBase best = null;
            float bestDist = radius;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || e.Dead) continue;
                float d = Vector2.Distance(center, e.transform.position);
                if (d >= bestDist) continue;
                bestDist = d;
                best = e;
            }
            return best;
        }

        private void Stomp(Vector2 center, float radius, float damage)
        {
            var enemies = Object.FindObjectsOfType<EnemyBase>();
            int n = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null || e.Dead) continue;
                Vector2 p = e.transform.position;
                if (Vector2.Distance(center, p) > radius) continue;
                Vector2 dir = p - center;
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.up;
                e.Push(dir * 9f, 0.45f);
                if (e.health != null) e.health.TakeDamage(damage, p);
                n++;
            }
            Fx.Ring(center, radius, new Color(1f, 0.78f, 0.45f, 0.7f), 0.4f);
            Fx.Burst(center, new Color(1f, 0.85f, 0.5f, 1f), 12, 6f, 0.4f, 0.26f);
            if (CameraRig.I != null) CameraRig.I.Shake(0.25f);
            Toast(n > 0 ? "重踏 · 击退 " + n + " 个目标" : "重踏 · 未命中目标");
        }

        private void Toast(string text)
        {
            if (GameManager.I != null && GameManager.I.Hud != null) GameManager.I.Hud.Toast(text);
        }
    }
}