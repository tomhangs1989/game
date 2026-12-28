using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WarHeroes
{
    public enum GameState { Menu, Playing, Paused, Dialogue, Respawn, Transition, Choice, Ending }

    /// <summary>游戏总控：流程、关卡切换、存档、UI 与系统装配。</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public GameState State { get; private set; }
        public PlayerController Player { get; private set; }
        public PlayerCombat PlayerCombat { get; private set; }
        public PlayerSkills PlayerSkills { get; private set; }
        public HUD Hud { get; private set; }
        public MenuUI Menu { get; private set; }
        public DialogueUI Dialogue { get; private set; }
        public CameraRig Rig { get; private set; }
        public Background Bg { get; private set; }

        public int LevelIndex { get; private set; }
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int EnemiesTotal { get; private set; }
        public int EnemiesAlive { get; private set; }
        public string LevelName { get; private set; }
        public string CurrentObjective { get; private set; }
        public Rect LevelBounds { get; private set; }

        public bool InputActive { get { return State == GameState.Playing; } }

        /// <summary>溯元刺只在核心区域（最终关主核机房）可调出。</summary>
        public bool FinalWeaponAllowed { get { return currentLevel != null && currentLevel.coreArea; } }

        private Transform worldRoot;
        private LevelDef currentLevel;
        private int checkpointIndex;
        /// <summary>本关精英守将；存活时终点通道不开启。</summary>
        private EliteBoss eliteBoss;

        /// <summary>每关可用生命数，随难度变化：简单 3 / 标准 2 / 硬核 1。</summary>
        public int LivesPerLevel
        {
            get { return SaveSystem.Data.difficulty == 0 ? 3 : (SaveSystem.Data.difficulty == 2 ? 1 : 2); }
        }

        /// <summary>当前剩余生命；归零时本关从头开始。</summary>
        public int Lives { get; private set; }

        /// <summary>本关已收集的记忆碎片。</summary>
        public int ShardsThisLevel { get; private set; }
        /// <summary>本关受击次数（评级用）。</summary>
        public int HitsTaken { get; private set; }
        /// <summary>全程是否没有击杀任何流窜AI。</summary>
        public bool PacifistNoKill { get; private set; }

        private float levelStartTime;
        /// <summary>最近一关的结算评级。</summary>
        public string LastGrade { get; private set; }
        private Vector3 respawnPos;
        private bool levelCompleting;

        /// <summary>无边框全屏铺满桌面真实分辨率；窗口模式也不超过桌面可用区域。</summary>
        public static void ApplyDisplayMode(bool full)
        {
#if !UNITY_EDITOR
            int w = Mathf.Max(640, Display.main.systemWidth);
            int h = Mathf.Max(360, Display.main.systemHeight);
            if (full)
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(Mathf.RoundToInt(w * 0.72f), Mathf.RoundToInt(h * 0.72f),
                    FullScreenMode.Windowed);
#endif
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            // 显示模式必须在启动时校正：工程默认窗口 1920x1080，
            // 若显示器更小或系统缩放大于 100%，窗口会超出桌面，鼠标坐标只覆盖一部分，
            // 表现就是"准星只能滑到半屏、上面点不到"。
            ApplyDisplayMode(Screen.fullScreen);
            SaveSystem.Load();
            EnemyTuning.SetDifficulty(SaveSystem.Data.difficulty);

            EnsureEventSystem();

            var systems = new GameObject("Systems");
            systems.transform.SetParent(transform, false);
            systems.AddComponent<Sfx>();
            systems.AddComponent<Fx>();
            systems.AddComponent<ProjectileManager>();

            var camGo = new GameObject("CameraRig");
            Rig = camGo.AddComponent<CameraRig>();
            Rig.Init();

            var bgGo = new GameObject("Background");
            Bg = bgGo.AddComponent<Background>();

            var hudGo = new GameObject("HUD");
            Hud = hudGo.AddComponent<HUD>();
            Hud.Build();
            Hud.SetVisible(false);

            var menuGo = new GameObject("MenuUI");
            Menu = menuGo.AddComponent<MenuUI>();
            Menu.Build();

            var dlgGo = new GameObject("DialogueUI");
            Dialogue = dlgGo.AddComponent<DialogueUI>();
            Dialogue.Build();

            LevelName = "";
            CurrentObjective = "";
            State = GameState.Menu;
            Time.timeScale = 1f;
            Menu.ShowIntro();
        }

        private void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // ---------------------------------------------------------------- 流程

        public void StartNewGame()
        {
            SaveSystem.ClearProgress();
            SaveSystem.Data.unlockedMask = 1;
            Score = 0;
            Kills = 0;
            checkpointIndex = 0;
            PacifistNoKill = true;
            LoadLevel(0);
        }

        public void ContinueGame()
        {
            if (!SaveSystem.Data.hasGame) return;
            Score = SaveSystem.Data.score;
            Kills = 0;
            LoadLevel(SaveSystem.Data.level);
        }

        public void LoadLevel(int index)
        {
            index = Mathf.Clamp(index, 0, Levels.Count - 1);
            LevelIndex = index;
            var def = Levels.Get(index);
            currentLevel = def;
            LevelName = def.name;
            CurrentObjective = def.objective;
            LevelBounds = def.Bounds;
            levelCompleting = false;
            Lives = LivesPerLevel;
            HitsTaken = 0;
            levelStartTime = Time.unscaledTime;
            ShardsThisLevel = 0;
            for (int i = 0; i < 3; i++)
                if ((SaveSystem.Data.shardMask & (1 << (index * 3 + i))) != 0) ShardsThisLevel++;
            Time.timeScale = 1f;
            if (Dialogue != null) Dialogue.Stop();

            if (worldRoot != null) Destroy(worldRoot.gameObject);
            if (ProjectileManager.I != null) ProjectileManager.I.ClearAll();
            BossArcZero.I = null;

            worldRoot = new GameObject("[World]").transform;

            eliteBoss = LevelBuilder.Build(def, worldRoot);
            EnemiesTotal = def.spawns.Count + (def.eliteBoss ? 1 : 0);
            EnemiesAlive = EnemiesTotal;
            Kills = 0;

            Bg.Setup(def.theme, def.width, def.height);
            Rig.SetTheme(def.theme);
            Rig.SetBounds(0f, -6f, def.width, def.height);

            Vector3 startPos = new Vector3(def.start.x, def.start.y, 0f);
            checkpointIndex = 0;
            if (SaveSystem.Data.checkpoint > 0 && def.checkpoints.Count > 0)
            {
                int ci = Mathf.Clamp(SaveSystem.Data.checkpoint, 0, def.checkpoints.Count - 1);
                var cp = def.checkpoints[ci];
                startPos = new Vector3(cp.x, cp.y + 0.15f, 0f);
                checkpointIndex = ci;
            }
            respawnPos = startPos;

            Player = PlayerController.Create(startPos, worldRoot);
            PlayerCombat = Player.gameObject.AddComponent<PlayerCombat>();
            PlayerCombat.Init(Player);
            Player.combat = PlayerCombat;

            // 应用所选特工：生命、移速、机体光色与三个技能
            var character = CharacterData.Get(SaveSystem.Data.character);
            Player.health.Setup(character.health);
            Player.moveSpeed = 7.2f * character.speedMul;
            Player.crouchSpeed = 3.4f * character.speedMul;
            Player.SetAccent(character.accent);
            PlayerSkills = Player.gameObject.AddComponent<PlayerSkills>();
            PlayerSkills.Init(character, Player);

            ApplyUnlocks(index);
            Rig.SetTarget(Player);

            Hud.SetVisible(true);
            Hud.SetBoss(null);
            Hud.SetElite(eliteBoss != null ? def.eliteName : null);
            Hud.ShowLevelTitle(def.name, def.subtitle);
            Menu.HideAll();

            SaveSystem.Data.level = index;
            SaveSystem.Data.score = Score;
            SaveSystem.Data.hasGame = true;
            SaveSystem.Save();

            PlayDialogue(def.intro, delegate
            {
                if (def.boss) SpawnBoss(def);
            });
        }

        private void ApplyUnlocks(int level)
        {
            int mask = SaveSystem.Data.unlockedMask;
            // 隙光探针为初始武器；断序梭第一关中途拾取；虚隙谐振器第三关；溯元刺仅核心区域
            int upTo = level >= 2 ? 2 : (level >= 1 ? 1 : 0);
            mask |= 1;
            for (int i = 1; i <= upTo; i++) mask |= 1 << i;
            mask &= ~(1 << WeaponFactory.Origin);
            SaveSystem.Data.unlockedMask = mask;
            if (PlayerCombat == null) return;
            for (int i = 0; i < 4; i++)
                if ((mask & (1 << i)) != 0) PlayerCombat.UnlockWeapon(i, false);
        }

        public void UnlockWeapon(int index, bool switchTo)
        {
            SaveSystem.Data.unlockedMask |= 1 << index;
            if (PlayerCombat != null) PlayerCombat.UnlockWeapon(index, switchTo);
            SaveSystem.Save();
        }

        /// <summary>战斗阶段召唤的单位计入击破统计。</summary>
        public void RegisterEnemySpawn()
        {
            EnemiesTotal++;
            EnemiesAlive++;
        }

        private void SpawnBoss(LevelDef def)
        {
            var boss = BossArcZero.Create(new Vector3(def.bossPos.x, def.bossPos.y, 0f), worldRoot,
                BeginBossStoryPhase, OnFinalChoiceTriggered);
            Hud.SetBoss(boss);
            // 溯元刺只在核心区域可调出
            if (PlayerCombat != null)
            {
                PlayerCombat.UnlockWeapon(WeaponFactory.Origin, false);
                Hud.Toast("溯元刺已接入 · 按 4 切换");
            }
            boss.Begin();
        }

        /// <summary>战斗阶段结束：围攻停止，进入剧情阶段（真相回放）。</summary>
        public void BeginBossStoryPhase()
        {
            if (State == GameState.Choice || State == GameState.Ending) return;

            var enemies = Object.FindObjectsOfType<EnemyBase>();
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i] != null) Destroy(enemies[i].gameObject);
            EnemiesAlive = 0;
            if (ProjectileManager.I != null) ProjectileManager.I.ClearAll();
            if (PlayerCombat != null) PlayerCombat.SetChargeSuppressed(false);

            var truth = StoryDB.Truth();
            if (TotalShards >= Levels.Count * 3) StoryDB.AppendFullMemory(truth);

            PlayDialogue(truth, delegate
            {
                Hud.Toast("按 4 切到溯元刺 · 用鼠标瞄准主核开火");
                Hud.ShowCenterText("溯元刺 · 已就绪", 2.4f);
            });
        }

        /// <summary>溯元刺命中主核：进入双结局选择。</summary>
        public void OnFinalChoiceTriggered()
        {
            if (State == GameState.Choice || State == GameState.Ending) return;
            Score += 2000;
            Hud.SetBoss(null);
            SaveSystem.Data.bestScore = Mathf.Max(SaveSystem.Data.bestScore, Score);
            SaveSystem.Save();
            State = GameState.Choice;
            if (Player != null) Player.InputEnabled = false;
            Time.timeScale = 1f;
            Menu.ShowChoice();
        }

        public void ChooseEnding(int choice)
        {
            choice = choice == 1 ? 1 : 0;
            State = GameState.Ending;
            SaveSystem.Data.ending = choice;
            SaveSystem.Data.bestScore = Mathf.Max(SaveSystem.Data.bestScore, Score);
            SaveSystem.Data.hasGame = false;
            SaveSystem.Save();
            Menu.ShowEnding(choice);
            Hud.SetVisible(false);
        }

        public bool OnGoalReached()
        {
            if (levelCompleting || State != GameState.Playing || currentLevel == null) return false;

            // 精英守将未击破：通道锁死
            if (eliteBoss != null && eliteBoss.Alive)
            {
                Hud.Toast("精英守将仍在运行 · 击破后才能开启通道");
                Hud.ShowCenterText("通道被守将锁死", 1.4f);
                return false;
            }

            levelCompleting = true;

            // 关卡评级：击破率 + 受击次数 + 用时
            float killRate = EnemiesTotal > 0 ? (float)Kills / EnemiesTotal : 1f;
            float secs = Time.unscaledTime - levelStartTime;
            string grade = "B";
            if (killRate >= 0.95f && HitsTaken <= 3 && secs <= 150f) grade = "S";
            else if (killRate >= 0.8f && HitsTaken <= 8) grade = "A";
            LastGrade = grade;
            int bonus = grade == "S" ? 800 : (grade == "A" ? 400 : 150);
            Score += bonus;
            Hud.ShowCenterText("评级 " + grade + "    +" + bonus, 2.2f);

            PlayDialogue(currentLevel.outro, delegate { StartCoroutine(NextLevelRoutine()); });
            return true;
        }

        private IEnumerator NextLevelRoutine()
        {
            State = GameState.Transition;
            Hud.ShowCenterText("通道开启……", 1.2f);
            yield return new WaitForSecondsRealtime(1.2f);
            int next = LevelIndex + 1;
            if (next < Levels.Count)
            {
                SaveSystem.Data.level = next;
                SaveSystem.Data.checkpoint = 0;
                SaveSystem.Data.score = Score;
                SaveSystem.Data.hasGame = true;
                SaveSystem.Save();
                LoadLevel(next);
            }
        }

        private void PlayDialogue(Dialogue d, System.Action after)
        {
            if (d == null || d.Count == 0)
            {
                State = GameState.Playing;
                if (after != null) after();
                return;
            }
            State = GameState.Dialogue;
            Time.timeScale = 0f;
            if (Player != null) Player.InputEnabled = false;

            Dialogue.Play(d, delegate
            {
                Time.timeScale = 1f;
                if (Player != null && !Player.Dead) Player.InputEnabled = true;
                State = GameState.Playing;
                if (after != null) after();
            });
        }

        public void OnPlayerDied()
        {
            if (State == GameState.Respawn) return;
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            State = GameState.Respawn;
            Lives = Mathf.Max(0, Lives - 1);

            if (Lives <= 0)
            {
                // 生命耗尽：本关从头开始（回关卡起点、生命重置）
                Hud.ShowCenterText("生命耗尽 · 本关从头开始", 2f);
                yield return new WaitForSecondsRealtime(2f);
                Time.timeScale = 1f;
                State = GameState.Playing;
                RestartLevel();
                yield break;
            }

            Hud.ShowCenterText("等待复活… 剩余生命 " + Lives, 1.6f);
            yield return new WaitForSecondsRealtime(1.6f);
            if (Player == null) yield break;
            if (ProjectileManager.I != null) ProjectileManager.I.ClearAll();
            Player.ReviveFull();
            Player.Teleport(respawnPos);
            Score = Mathf.Max(0, Score - 30);
            Time.timeScale = 1f;
            State = GameState.Playing;
        }

        /// <summary>受击计数（评级用）。</summary>
        public void RegisterPlayerHit()
        {
            HitsTaken++;
        }

        /// <summary>全流程已收集的记忆碎片（共 12 个）。</summary>
        public int TotalShards
        {
            get
            {
                int n = 0;
                int total = Levels.Count * 3;
                for (int i = 0; i < total; i++)
                    if ((SaveSystem.Data.shardMask & (1 << i)) != 0) n++;
                return n;
            }
        }

        /// <summary>拾取记忆碎片：每关 3 个，重复拾取不再计数。</summary>
        public void CollectShard(int index)
        {
            int bit = LevelIndex * 3 + Mathf.Clamp(index, 0, 2);
            if ((SaveSystem.Data.shardMask & (1 << bit)) != 0) return;
            SaveSystem.Data.shardMask |= 1 << bit;
            ShardsThisLevel++;
            Score += 150;
            SaveSystem.Save();
            Sfx.PlayUi();
            if (Hud != null) Hud.Toast("记忆碎片 " + ShardsThisLevel + " / 3");
        }

        public void SetCheckpoint(int index, Vector3 pos)
        {
            checkpointIndex = Mathf.Max(checkpointIndex, index);
            respawnPos = pos;
            SaveSystem.Data.level = LevelIndex;
            SaveSystem.Data.checkpoint = checkpointIndex;
            SaveSystem.Data.score = Score;
            SaveSystem.Data.hasGame = true;
            SaveSystem.Save();
            Hud.Toast("检查点已记录");
        }

        public void OnEnemyKilled(EnemyBase e)
        {
            // 流窜AI 是“觉醒的同类”，击杀后失去无杀评价
            if (e is EnemyDrift || e is EnemyVortex || e is EnemyTracker || e is EnemyCluster)
                PacifistNoKill = false;
            Score += e != null ? e.scoreValue : 0;
            Kills++;
            EnemiesAlive = Mathf.Max(0, EnemiesAlive - 1);
        }

        // ---------------------------------------------------------------- 暂停 / 菜单

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                Time.timeScale = 0f;
                if (Player != null) Player.InputEnabled = false;
                Menu.ShowPause();
            }
            else if (State == GameState.Paused)
            {
                ResumeGame();
            }
        }

        public void ResumeGame()
        {
            Menu.HideAll();
            Time.timeScale = 1f;
            State = GameState.Playing;
            if (Player != null) Player.InputEnabled = true;
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            Menu.HideAll();
            SaveSystem.Data.checkpoint = 0;
            checkpointIndex = 0;
            LoadLevel(LevelIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (Dialogue != null) Dialogue.Stop();
            State = GameState.Menu;
            Hud.SetVisible(false);
            Hud.SetBoss(null);
            if (worldRoot != null) Destroy(worldRoot.gameObject);
            worldRoot = null;
            Player = null;
            PlayerCombat = null;
            PlayerSkills = null;
            eliteBoss = null;
            BossArcZero.I = null;
            if (ProjectileManager.I != null) ProjectileManager.I.ClearAll();
            Menu.HideAll();
            Menu.ShowMainMenu();
            SaveSystem.Save();
        }

        public void QuitGame()
        {
            SaveSystem.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            // 精英守将击破：解除通道封锁
            if (eliteBoss != null && !eliteBoss.Alive)
            {
                eliteBoss = null;
                if (Hud != null)
                {
                    Hud.SetElite(null);
                    Hud.Toast("精英守将已击破 · 通道开启");
                    Hud.ShowCenterText("通道已解锁", 1.4f);
                }
            }

            if (InputMap.Pause && (State == GameState.Playing || State == GameState.Paused))
                TogglePause();

            if (State == GameState.Playing && Player != null && !Player.Dead &&
                Player.transform.position.y < -5f)
            {
                Player.health.TakeDamage(999f, Player.transform.position);
            }

            bool wantCursor = State == GameState.Menu || State == GameState.Paused ||
                              State == GameState.Choice || State == GameState.Ending;
            if (Cursor.visible != wantCursor) Cursor.visible = wantCursor;
        }
    }
}