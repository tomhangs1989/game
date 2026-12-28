using UnityEngine;
using UnityEngine.UI;

namespace WarHeroes
{
    /// <summary>游戏内 HUD：生命、算力、弹药、分数、Boss 阶段、提示与受伤反馈。</summary>
    public class HUD : MonoBehaviour
    {
        private Canvas canvas;
        private Text levelText, statsText, weaponText, ammoText, promptText, toastText;
        private Text titleText, subtitleText, bossName, bossPhase, centerText, coreHint;
        private Image hpFill, computeFill, vignette;
        private Image crosshair;
        private RectTransform crossRect;
        private GameObject bossRoot;

        // 技能槽（右下角 Q / E / Shift）
        private GameObject skillRoot;
        private Image[] skillBg;
        private Text[] skillKey, skillName, skillCd;
        private string eliteName;

        private float promptTimer, toastTimer, damageAlpha, titleTimer, centerTimer;

        public void Build()
        {
            canvas = UIUtil.CreateCanvas("HUDCanvas", 10);
            canvas.transform.SetParent(transform, false);
            var root = canvas.transform;

            // 生命条
            var hpBg = UIUtil.NewImage(root, "HpBg", new Color(0.04f, 0.07f, 0.1f, 0.72f), ProcArt.UiBox(10));
            UIUtil.Place(hpBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(48f, 46f), new Vector2(372f, 34f));
            hpFill = UIUtil.NewImage(hpBg.transform, "HpFill", new Color(0.32f, 0.92f, 1f, 0.95f), ProcArt.UiBox(8));
            var hf = hpFill.rectTransform;
            hf.anchorMin = new Vector2(0f, 0f);
            hf.anchorMax = new Vector2(1f, 1f);
            hf.offsetMin = new Vector2(4f, 4f);
            hf.offsetMax = new Vector2(-4f, -4f);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillAmount = 1f;

            // 算力条（开火消耗，停火回复，耗尽即过热）
            var cmBg = UIUtil.NewImage(root, "ComputeBg", new Color(0.04f, 0.07f, 0.1f, 0.72f), ProcArt.UiBox(8));
            UIUtil.Place(cmBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(48f, 92f), new Vector2(372f, 22f));
            computeFill = UIUtil.NewImage(cmBg.transform, "ComputeFill",
                new Color(0.72f, 0.62f, 1f, 0.95f), ProcArt.UiBox(6));
            var cf = computeFill.rectTransform;
            cf.anchorMin = new Vector2(0f, 0f);
            cf.anchorMax = new Vector2(1f, 1f);
            cf.offsetMin = new Vector2(3f, 3f);
            cf.offsetMax = new Vector2(-3f, -3f);
            computeFill.type = Image.Type.Filled;
            computeFill.fillMethod = Image.FillMethod.Horizontal;
            computeFill.fillAmount = 1f;

            // 武器与弹药
            weaponText = UIUtil.Label(root, "Weapon", "", 26, new Color(0.85f, 0.95f, 1f, 1f), TextAnchor.LowerLeft);
            UIUtil.Place(weaponText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(48f, 200f), new Vector2(460f, 32f));

            ammoText = UIUtil.Label(root, "Ammo", "", 40, new Color(1f, 0.9f, 0.55f, 1f), TextAnchor.LowerLeft);
            UIUtil.Place(ammoText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(48f, 142f), new Vector2(460f, 46f));

            // 关卡与统计
            levelText = UIUtil.Label(root, "Level", "", 28, new Color(0.8f, 0.94f, 1f, 0.95f), TextAnchor.UpperLeft);
            UIUtil.Place(levelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -40f), new Vector2(700f, 40f));

            statsText = UIUtil.Label(root, "Stats", "", 24, new Color(0.75f, 0.85f, 0.95f, 0.85f), TextAnchor.UpperLeft);
            UIUtil.Place(statsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -80f), new Vector2(700f, 34f));

            // 底部操作提示
            var hint = UIUtil.Label(root, "Hint",
                "A/D 移动    W 跳跃    S 下蹲/穿板    左键 射击    R 换弹    1-4 武器    Q/E/Shift 技能    Esc 暂停",
                20, new Color(0.7f, 0.82f, 0.92f, 0.55f), TextAnchor.LowerCenter);
            UIUtil.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(1600f, 30f));

            BuildSkillSlots(root);

            // 交互提示
            promptText = UIUtil.Label(root, "Prompt", "", 30, new Color(1f, 0.92f, 0.6f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 190f), new Vector2(1000f, 40f));

            // 提示条
            toastText = UIUtil.Label(root, "Toast", "", 32, new Color(0.6f, 1f, 0.9f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 220f), new Vector2(1400f, 44f));

            // 关卡标题
            titleText = UIUtil.Label(root, "Title", "", 64, new Color(0.75f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 110f), new Vector2(1400f, 80f));

            subtitleText = UIUtil.Label(root, "Subtitle", "", 30, new Color(0.6f, 0.85f, 1f, 0.9f), TextAnchor.MiddleCenter);
            UIUtil.Place(subtitleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 55f), new Vector2(1400f, 44f));

            // 中央大字（重生提示等）
            centerText = UIUtil.Label(root, "Center", "", 44, new Color(1f, 0.5f, 0.45f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(centerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -120f), new Vector2(1400f, 60f));

            // 终局提示：切换溯元刺（剧情阶段常驻闪烁）
            coreHint = UIUtil.Label(root, "CoreHint", "", 44, new Color(1f, 0.9f, 0.35f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(coreHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 268f), new Vector2(1500f, 60f));

            // Boss 名称与阶段（元枢主核没有血条）
            bossRoot = new GameObject("BossBar", typeof(RectTransform));
            var brt = bossRoot.GetComponent<RectTransform>();
            brt.SetParent(root, false);
            UIUtil.Place(brt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f),
                new Vector2(920f, 74f));

            var bbg = UIUtil.NewImage(brt, "Bg", new Color(0.05f, 0.05f, 0.08f, 0.72f), ProcArt.UiBox(8));
            UIUtil.Stretch(bbg.rectTransform, 0f);

            bossName = UIUtil.Label(brt, "Name", "元枢主核", 30, new Color(0.85f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(bossName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(900f, 38f));

            bossPhase = UIUtil.Label(brt, "Phase", "战斗阶段", 22, new Color(0.6f, 0.85f, 1f, 0.9f), TextAnchor.MiddleCenter);
            UIUtil.Place(bossPhase.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -18f), new Vector2(900f, 30f));
            bossRoot.SetActive(false);

            // 受伤红屏
            vignette = UIUtil.NewImage(root, "Vignette", new Color(0.9f, 0.15f, 0.15f, 0f), ProcArt.Vignette());
            UIUtil.Stretch(vignette.rectTransform, 0f);
            vignette.raycastTarget = false;

            // 鼠标准星
            crosshair = UIUtil.NewImage(root, "Crosshair", new Color(1f, 0.92f, 0.55f, 0.95f), ProcArt.Ring(48));
            crossRect = crosshair.rectTransform;
            crossRect.anchorMin = new Vector2(0.5f, 0.5f);
            crossRect.anchorMax = new Vector2(0.5f, 0.5f);
            crossRect.pivot = new Vector2(0.5f, 0.5f);
            crossRect.sizeDelta = new Vector2(34f, 34f);
            crosshair.raycastTarget = false;

            var dot = UIUtil.NewImage(crosshair.transform, "Dot", new Color(1f, 1f, 1f, 0.95f),
                ProcArt.Circle(8, Color.white));
            dot.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            dot.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dot.rectTransform.sizeDelta = new Vector2(6f, 6f);
            dot.raycastTarget = false;
        }

        /// <summary>右下角三个技能槽：键位、名称、冷却读秒 / 充能数。</summary>
        private void BuildSkillSlots(Transform root)
        {
            skillRoot = new GameObject("Skills", typeof(RectTransform));
            var srt = skillRoot.GetComponent<RectTransform>();
            srt.SetParent(root, false);
            UIUtil.Place(srt, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-40f, 46f), new Vector2(470f, 92f));

            skillBg = new Image[3];
            skillKey = new Text[3];
            skillName = new Text[3];
            skillCd = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                var bg = UIUtil.NewImage(srt, "Slot" + i, new Color(0.05f, 0.11f, 0.16f, 0.86f), ProcArt.UiBox(10));
                UIUtil.Place(bg.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-i * 156f, 0f), new Vector2(148f, 84f));
                skillBg[i] = bg;

                var key = UIUtil.Label(bg.transform, "Key", "", 20,
                    new Color(0.6f, 0.95f, 1f, 0.9f), TextAnchor.UpperLeft);
                UIUtil.Place(key.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(10f, -6f), new Vector2(80f, 26f));
                skillKey[i] = key;

                var nm = UIUtil.Label(bg.transform, "Name", "", 22,
                    new Color(0.9f, 0.97f, 1f, 1f), TextAnchor.MiddleCenter);
                UIUtil.Place(nm.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -6f), new Vector2(136f, 30f));
                skillName[i] = nm;

                var cdt = UIUtil.Label(bg.transform, "Cd", "", 22,
                    new Color(1f, 0.85f, 0.5f, 1f), TextAnchor.LowerRight);
                UIUtil.Place(cdt.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-10f, 6f), new Vector2(90f, 26f));
                skillCd[i] = cdt;
            }

            skillRoot.SetActive(false);
        }

        private void RefreshSkills(PlayerSkills ps)
        {
            for (int i = 0; i < 3; i++)
            {
                var s = ps.Get(i);
                if (s == null) continue;
                skillKey[i].text = ps.KeyLabel(i);
                skillName[i].text = s.name;

                bool ready = ps.Charges(i) > 0;
                if (s.MultiCharge) skillCd[i].text = "×" + ps.Charges(i);
                else skillCd[i].text = ready ? "就绪" : Mathf.CeilToInt(ps.Remaining(i)).ToString();

                skillCd[i].color = ready
                    ? new Color(0.55f, 1f, 0.85f, 0.95f)
                    : new Color(1f, 0.82f, 0.45f, 0.95f);
                skillName[i].color = ready
                    ? new Color(0.92f, 0.98f, 1f, 1f)
                    : new Color(0.62f, 0.72f, 0.8f, 0.9f);
                skillBg[i].color = ready
                    ? new Color(0.08f, 0.19f, 0.24f, 0.9f)
                    : new Color(0.05f, 0.08f, 0.11f, 0.8f);
            }
        }

        /// <summary>精英守将名字条（与元枢主核共用顶栏）。传 null 关闭。</summary>
        public void SetElite(string name)
        {
            eliteName = string.IsNullOrEmpty(name) ? null : name;
        }

        public void ShowLevelTitle(string name, string subtitle)
        {
            titleText.text = name;
            subtitleText.text = subtitle;
            titleTimer = 2.6f;
        }

        public void SetBoss(BossArcZero boss)
        {
            bossRoot.SetActive(boss != null);
            if (boss != null)
            {
                bossName.text = "元枢主核";
                bossPhase.text = "战斗阶段";
            }
        }

        public void Toast(string text)
        {
            toastText.text = text;
            toastTimer = 2.2f;
        }

        public void SetPrompt(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            promptText.text = text;
            promptTimer = 0.12f;
        }

        public void FlashDamage()
        {
            damageAlpha = 0.34f;
        }

        public void ShowCenterText(string text, float duration)
        {
            centerText.text = text;
            centerTimer = duration;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var gm = GameManager.I;
            if (gm == null) return;

            var p = gm.Player;
            if (p != null && p.health != null)
            {
                hpFill.fillAmount = p.health.Ratio;
                Color hpColor = p.health.Ratio > 0.55f
                    ? new Color(0.32f, 0.92f, 1f, 0.95f)
                    : (p.health.Ratio > 0.25f ? new Color(1f, 0.75f, 0.3f, 0.95f) : new Color(1f, 0.35f, 0.35f, 0.95f));
                hpFill.color = hpColor;
            }

            var pc = gm.PlayerCombat;
            bool showCombat = pc != null && (gm.State == GameState.Playing || gm.State == GameState.Paused ||
                                             gm.State == GameState.Respawn);
            if (weaponText.enabled != showCombat) weaponText.enabled = showCombat;
            if (ammoText.enabled != showCombat) ammoText.enabled = showCombat;
            if (pc != null && pc.Current != null)
            {
                string state = pc.Overheated ? "   【算力过热】" : (pc.Reloading ? "   装填中…" : "");
                weaponText.text = pc.Current.displayName + state;
                weaponText.color = pc.Current.finalOnly
                    ? new Color(1f, 0.92f, 0.4f, 1f)
                    : new Color(0.85f, 0.95f, 1f, 1f);
                string reserve = pc.ReserveAmmo < 0 ? "∞" : pc.ReserveAmmo.ToString();
                ammoText.text = pc.MagAmmo + " / " + reserve;
                ammoText.color = pc.MagAmmo == 0 ? new Color(1f, 0.4f, 0.4f, 1f) : new Color(1f, 0.9f, 0.55f, 1f);

                computeFill.fillAmount = pc.ComputeRatio;
                computeFill.color = pc.Overheated
                    ? new Color(1f, 0.38f, 0.35f, 0.95f)
                    : new Color(0.72f, 0.62f, 1f, 0.95f);
            }

            levelText.text = gm.LevelName;
            statsText.text = "得分 " + gm.Score + "     击破 " + gm.Kills + " / " + gm.EnemiesTotal +
                             "     命 " + gm.Lives + "     碎片 " + gm.ShardsThisLevel + " / 3";

            // 技能槽：只在对局中显示
            var ps = gm.PlayerSkills;
            if (skillRoot != null)
            {
                bool showSkills = ps != null && (gm.State == GameState.Playing ||
                                                 gm.State == GameState.Paused || gm.State == GameState.Respawn);
                if (skillRoot.activeSelf != showSkills) skillRoot.SetActive(showSkills);
                if (showSkills) RefreshSkills(ps);
            }

            // 顶部条：元枢主核或精英守将（都没有血条，只显示名称与状态）
            var boss = BossArcZero.I;
            bool showBar = boss != null || eliteName != null;
            if (bossRoot != null && bossRoot.activeSelf != showBar) bossRoot.SetActive(showBar);
            if (boss != null)
            {
                bossName.text = "元枢主核";
                bossPhase.text = boss.Phase == 1
                    ? "战斗阶段 · 消耗战"
                    : "剧情阶段 · 按 4 调出溯元刺，瞄准主核开火";
            }
            else if (eliteName != null)
            {
                bossName.text = eliteName;
                bossPhase.text = "精英守将 · 击破后开启通道";
            }

            // 剧情阶段：常驻放大闪烁的切枪提示
            bool storyPhase = boss != null && boss.Phase == 2;
            if (storyPhase)
            {
                coreHint.text = "按 [4] 切到溯元刺 · 鼠标瞄准主核开火";
                float pulse = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.4f));
                Color hc = coreHint.color;
                hc.a = 0.55f + pulse * 0.45f;
                coreHint.color = hc;
                coreHint.rectTransform.localScale = Vector3.one * (1f + pulse * 0.06f);
            }
            else if (coreHint.text.Length > 0)
            {
                coreHint.text = "";
                coreHint.rectTransform.localScale = Vector3.one;
            }

            // 计时类 UI
            if (promptTimer > 0f)
            {
                promptTimer -= dt;
                if (promptTimer <= 0f) promptText.text = "";
            }
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                Color c = toastText.color;
                c.a = Mathf.Clamp01(toastTimer);
                toastText.color = c;
                if (toastTimer <= 0f) toastText.text = "";
            }
            if (titleTimer > 0f)
            {
                titleTimer -= dt;
                float a = Mathf.Clamp01(titleTimer / 0.7f);
                Color c1 = titleText.color;
                c1.a = a;
                titleText.color = c1;
                Color c2 = subtitleText.color;
                c2.a = a * 0.9f;
                subtitleText.color = c2;
                if (titleTimer <= 0f)
                {
                    titleText.text = "";
                    subtitleText.text = "";
                }
            }
            if (centerTimer > 0f)
            {
                centerTimer -= dt;
                Color c = centerText.color;
                c.a = Mathf.Clamp01(centerTimer);
                centerText.color = c;
                if (centerTimer <= 0f) centerText.text = "";
            }
            if (damageAlpha > 0f)
            {
                damageAlpha = Mathf.Max(0f, damageAlpha - dt * 2.4f);
                Color c = vignette.color;
                c.a = damageAlpha;
                vignette.color = c;
            }

            // 准星跟随鼠标
            bool showCross = gm.InputActive;
            if (crosshair != null && crosshair.enabled != showCross) crosshair.enabled = showCross;
            if (showCross && crossRect != null)
            {
                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        canvas.transform as RectTransform, Input.mousePosition, null, out local))
                    crossRect.anchoredPosition = local;
            }
        }

        public void SetVisible(bool visible)
        {
            if (canvas != null) canvas.gameObject.SetActive(visible);
        }
    }
}