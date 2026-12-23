using System.Collections;
using UnityEngine;

namespace WarHeroes
{
    /// <summary>
    /// 最终 Boss「元枢主核」：没有血条，分战斗阶段与剧情阶段。
    /// 战斗阶段持续召唤流窜AI与枢卫，并间歇释放数据干扰场压制武器充能；
    /// 剧情阶段停止围攻，把真相一次性传给观隅，再由溯元刺触发结局选择。
    /// </summary>
    public class BossArcZero : MonoBehaviour
    {
        public static BossArcZero I;

        /// <summary>战斗阶段时长（秒）。</summary>
        public const float BattleDuration = 66f;

        public SpriteRenderer sr;

        private SpriteRenderer halo;
        private float homeY;
        private float bobT;
        private float battleTime;
        private bool started;
        private bool storyPhase;
        private bool choiceTriggered;
        private PlayerController player;

        private System.Action onStoryPhase;
        private System.Action onChoiceReady;

        public int Phase { get { return storyPhase ? 2 : 1; } }
        public bool StoryPhase { get { return storyPhase; } }
        public float BattleProgress { get { return Mathf.Clamp01(battleTime / BattleDuration); } }

        public static BossArcZero Create(Vector3 pos, Transform parent,
            System.Action onStoryPhase, System.Action onChoiceReady)
        {
            var go = new GameObject("Boss_OriginCore");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var haloGo = new GameObject("Halo");
            haloGo.transform.SetParent(go.transform, false);
            var halo = haloGo.AddComponent<SpriteRenderer>();
            halo.sprite = ProcArt.Ring(128);
            halo.color = new Color(0.4f, 0.85f, 1f, 0.35f);
            halo.sortingOrder = Order.Enemy - 1;
            haloGo.transform.localScale = new Vector3(1.35f, 1.35f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProcArt.Core();
            sr.sortingOrder = Order.Enemy + 1;

            var tm = go.AddComponent<TeamMember>();
            tm.team = Team.Enemy;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(5f, 5f);

            var boss = go.AddComponent<BossArcZero>();
            boss.sr = sr;
            boss.halo = halo;
            boss.homeY = pos.y;
            boss.onStoryPhase = onStoryPhase;
            boss.onChoiceReady = onChoiceReady;
            I = boss;
            return boss;
        }

        public void Begin()
        {
            if (started) return;
            started = true;
            Sfx.PlayAlarm();
            StartCoroutine(BattleLoop());
        }

        void Update()
        {
            if (!started) return;
            player = GameManager.I != null ? GameManager.I.Player : null;

            // 悬停与光带流转
            bobT += Time.deltaTime;
            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, homeY + Mathf.Sin(bobT * 0.9f) * 0.28f, Time.deltaTime * 3f);
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, bobT * (storyPhase ? 4f : 14f));

            if (halo != null)
            {
                float a = 0.22f + Mathf.Abs(Mathf.Sin(bobT * (storyPhase ? 0.7f : 1.8f))) * 0.28f;
                halo.color = new Color(0.4f, 0.85f, 1f, a);
            }

            if (storyPhase) return;

            // 战斗阶段计时：没有血条，压力全部来自召来的单位与干扰场
            if (GameManager.I != null && GameManager.I.InputActive)
                battleTime += Time.deltaTime;

            if (battleTime >= BattleDuration) EnterStoryPhase();
        }

        private IEnumerator BattleLoop()
        {
            yield return new WaitForSeconds(1.6f);
            while (!storyPhase)
            {
                if (GameManager.I == null || !GameManager.I.InputActive)
                {
                    yield return null;
                    continue;
                }
                yield return StartCoroutine(SummonWave());
                yield return new WaitForSeconds(2.4f);
                if (storyPhase) break;
                yield return StartCoroutine(DisturbField());
                yield return new WaitForSeconds(2.2f);
            }
        }

        private IEnumerator SummonWave()
        {
            for (int i = 0; i < 3; i++)
            {
                EnemyType type = i == 0 ? EnemyType.Drift
                    : (i == 1 ? EnemyType.Tracker : EnemyType.Sentry);
                float x = ClampArenaX(transform.position.x + Random.Range(-7f, 7f));
                float y = type == EnemyType.Sentry ? 2.9f : Random.Range(4.5f, 8.5f);
                Vector2 spawn = new Vector2(x, y);
                Fx.Flash(spawn, 1.8f, new Color(0.5f, 0.92f, 1f, 1f));
                EnemyFactory.Create(type, spawn, transform.parent);
                if (GameManager.I != null) GameManager.I.RegisterEnemySpawn();
                Sfx.PlayAlarm();
                yield return new WaitForSeconds(0.24f);
            }
        }

        /// <summary>大范围数据干扰场：压制观隅的武器充能。</summary>
        private IEnumerator DisturbField()
        {
            if (GameManager.I != null && GameManager.I.Hud != null)
                GameManager.I.Hud.Toast("数据干扰场 · 武器充能受到压制");

            for (int i = 0; i < 4; i++)
            {
                Fx.Ring(transform.position, 6f + i * 2f, new Color(0.55f, 0.85f, 1f, 0.5f), 0.55f);
            }

            SetPlayerChargeSuppressed(true);
            float t = 0f;
            while (t < 4.5f && !storyPhase)
            {
                t += Time.deltaTime;
                yield return null;
            }
            SetPlayerChargeSuppressed(false);
        }

        private void SetPlayerChargeSuppressed(bool value)
        {
            var p = GameManager.I != null ? GameManager.I.Player : null;
            if (p != null && p.combat != null) p.combat.SetChargeSuppressed(value);
        }

        private void EnterStoryPhase()
        {
            if (storyPhase) return;
            storyPhase = true;
            SetPlayerChargeSuppressed(false);
            if (CameraRig.I != null) CameraRig.I.Shake(0.5f);
            Fx.Flash(transform.position, 9f, new Color(0.7f, 0.95f, 1f, 1f));
            if (onStoryPhase != null) onStoryPhase();
        }

        /// <summary>被武器命中：只有溯元刺能触发结局分支，其余武器对主核不造成伤害。</summary>
        public void OnProjectileHit(string weaponId)
        {
            if (!storyPhase || choiceTriggered) return;
            if (weaponId != WeaponFactory.OriginId) return;
            choiceTriggered = true;
            Fx.Flash(transform.position, 10f, Color.white);
            for (int i = 0; i < 6; i++)
                Fx.Ring(transform.position, 4f + i * 1.6f, new Color(1f, 1f, 1f, 0.75f), 0.5f);
            Sfx.PlayAlarm();
            if (CameraRig.I != null) CameraRig.I.Shake(0.6f);
            if (onChoiceReady != null) onChoiceReady();
        }

        private float ClampArenaX(float x)
        {
            Rect b = GameManager.I != null ? GameManager.I.LevelBounds : new Rect(0, 0, 60, 20);
            return Mathf.Clamp(x, b.xMin + 5f, b.xMax - 5f);
        }
    }
}