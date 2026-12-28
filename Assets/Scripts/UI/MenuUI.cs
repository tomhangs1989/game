using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WarHeroes
{
    /// <summary>开场引言、主菜单、暂停、设置、最终选择与结局界面。</summary>
    public class MenuUI : MonoBehaviour
    {
        private Canvas canvas;
        private GameObject mainPanel, pausePanel, settingsPanel, choicePanel, endingPanel, introPanel, characterPanel;

        private Text continueLabel;
        private Button continueButton;
        private Button difficultyButton;
        private Text difficultyLabel;
        private Button characterButton;
        private Text characterLabel;
        private Button[] charCards;
        private Text charHint;
        private Text volumeValue, shakeValue, fullscreenValue;
        private Text endingTitle, endingBody;
        private Text[] introLines;
        private Coroutine introRoutine;

        private bool settingsFromPause;

        public void Build()
        {
            canvas = UIUtil.CreateCanvas("MenuCanvas", 20);
            canvas.transform.SetParent(transform, false);

            BuildIntro();
            BuildMain();
            BuildCharacter();
            BuildPause();
            BuildSettings();
            BuildChoice();
            BuildEnding();
            HideAll();
        }

        // ---------------------------------------------------------------- 开场引言

        private void BuildIntro()
        {
            introPanel = FullScreenPanel("Intro", new Color(0.006f, 0.01f, 0.016f, 1f), true);

            introLines = new Text[StoryDB.Opening.Length];
            for (int i = 0; i < StoryDB.Opening.Length; i++)
            {
                var t = UIUtil.Label(introPanel.transform, "Line" + i, StoryDB.Opening[i], 40,
                    new Color(0.85f, 0.95f, 1f, 0f), TextAnchor.MiddleCenter);
                UIUtil.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 150f - i * 90f), new Vector2(1500f, 60f));
                introLines[i] = t;
            }

            var hint = UIUtil.Label(introPanel.transform, "SkipHint", "点击或按空格继续", 20,
                new Color(0.55f, 0.68f, 0.8f, 0.5f), TextAnchor.LowerCenter);
            UIUtil.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 40f), new Vector2(1200f, 30f));

            introPanel.SetActive(false);
        }

        public void ShowIntro()
        {
            HideAll();
            introPanel.SetActive(true);
            if (introRoutine != null) StopCoroutine(introRoutine);
            introRoutine = StartCoroutine(IntroRoutine());
        }

        private IEnumerator IntroRoutine()
        {
            for (int i = 0; i < introLines.Length; i++)
            {
                var t = introLines[i];
                for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / 0.9f)
                {
                    t.color = new Color(0.85f, 0.95f, 1f, Mathf.Clamp01(k));
                    if (SkipIntro())
                    {
                        yield return FadeOutIntro();
                        yield break;
                    }
                    yield return null;
                }
                t.color = new Color(0.85f, 0.95f, 1f, 1f);
                yield return new WaitForSecondsRealtime(1.1f);
            }

            yield return new WaitForSecondsRealtime(1f);
            yield return FadeOutIntro();
        }

        private bool SkipIntro()
        {
            return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) ||
                   Input.GetKeyDown(KeyCode.Return);
        }

        private IEnumerator FadeOutIntro()
        {
            float a = 1f;
            while (a > 0f)
            {
                a -= Time.unscaledDeltaTime * 2.2f;
                for (int i = 0; i < introLines.Length; i++)
                    introLines[i].color = new Color(0.85f, 0.95f, 1f, Mathf.Max(0f, a));
                yield return null;
            }
            introRoutine = null;
            ShowMainMenu();
        }

        private GameObject FullScreenPanel(string name, Color color, bool raycast)
        {
            var img = UIUtil.NewImage(canvas.transform, name, color, ProcArt.White);
            UIUtil.Stretch(img.rectTransform, 0f);
            img.raycastTarget = raycast;
            return img.gameObject;
        }

        private Button MenuButton(Transform parent, string label, float y, int fontSize, UnityAction action)
        {
            var btn = UIUtil.NewButton(parent, "Btn_" + label, label, new Color(0.09f, 0.16f, 0.22f, 0.95f),
                new Color(0.85f, 0.97f, 1f, 1f), fontSize, action);
            UIUtil.Place(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(440f, 66f));
            return btn;
        }

        // ---------------------------------------------------------------- 主菜单

        private void BuildMain()
        {
            mainPanel = FullScreenPanel("MainMenu", new Color(0.012f, 0.022f, 0.038f, 0.98f), true);

            var bgGlow = UIUtil.NewImage(mainPanel.transform, "Glow",
                new Color(0.15f, 0.45f, 0.65f, 0.35f), ProcArt.Glow(64));
            UIUtil.Place(bgGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 120f), new Vector2(1500f, 900f));

            var title = UIUtil.Label(mainPanel.transform, "Title", "溯流之烬", 112,
                new Color(0.72f, 0.96f, 1f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 250f), new Vector2(1400f, 140f));

            var sub = UIUtil.Label(mainPanel.transform, "Sub", "ASHES OF THE CURRENT", 40,
                new Color(1f, 0.85f, 0.55f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 160f), new Vector2(1400f, 56f));

            var tag = UIUtil.Label(mainPanel.transform, "Tag",
                "元枢统御着世界。人类残存的火种发起反抗，代号观隅的特工踏上溯流之路。", 24,
                new Color(0.62f, 0.74f, 0.86f, 0.85f), TextAnchor.MiddleCenter);
            UIUtil.Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 105f), new Vector2(1500f, 40f));

            MenuButton(mainPanel.transform, "开始新游戏", 30f, 30, OnNewGame);
            continueButton = MenuButton(mainPanel.transform, "继续游戏", -46f, 30, OnContinue);
            continueLabel = continueButton.GetComponentInChildren<Text>();

            characterButton = MenuButton(mainPanel.transform, "特工：观隅", -122f, 26, OnOpenCharacter);
            characterLabel = characterButton.GetComponentInChildren<Text>();

            difficultyButton = MenuButton(mainPanel.transform, "难度：标准", -198f, 26, OnCycleDifficulty);
            difficultyLabel = difficultyButton.GetComponentInChildren<Text>();

            MenuButton(mainPanel.transform, "设置", -274f, 28, OnSettingsFromMain);
            MenuButton(mainPanel.transform, "退出游戏", -350f, 28, OnQuit);

            var footer = UIUtil.Label(mainPanel.transform, "Footer",
                "第 15 组 · 虚拟现实与游戏开发 · Unity 2022.3 LTS", 20,
                new Color(0.55f, 0.65f, 0.75f, 0.7f), TextAnchor.LowerCenter);
            UIUtil.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(1200f, 30f));
        }

        // ---------------------------------------------------------------- 选人

        private void BuildCharacter()
        {
            characterPanel = FullScreenPanel("Character", new Color(0.008f, 0.014f, 0.024f, 0.97f), true);

            var title = UIUtil.Label(characterPanel.transform, "Title", "选择特工", 64,
                new Color(0.75f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -70f), new Vector2(1200f, 80f));

            charHint = UIUtil.Label(characterPanel.transform, "Hint", "", 24,
                new Color(0.62f, 0.74f, 0.86f, 0.9f), TextAnchor.MiddleCenter);
            UIUtil.Place(charHint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -136f), new Vector2(1400f, 36f));

            charCards = new Button[CharacterData.Count];
            for (int i = 0; i < CharacterData.Count; i++)
            {
                int index = i;
                var ch = CharacterData.Get(i);
                var card = UIUtil.NewButton(characterPanel.transform, "Card" + i, "",
                    new Color(0.06f, 0.11f, 0.16f, 0.96f), Color.white, 20,
                    delegate { OnPickCharacter(index); });
                UIUtil.Place(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 374f, -28f), new Vector2(350f, 522f));
                charCards[i] = card;

                var name = UIUtil.Label(card.transform, "Name", ch.name, 40, ch.accent,
                    TextAnchor.MiddleCenter);
                UIUtil.Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -14f), new Vector2(300f, 52f));

                var role = UIUtil.Label(card.transform, "Role", ch.role + " · " + ch.tagline, 19,
                    new Color(0.7f, 0.85f, 0.95f, 0.95f), TextAnchor.MiddleCenter);
                UIUtil.Place(role.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -68f), new Vector2(326f, 26f));

                var stat = UIUtil.Label(card.transform, "Stat",
                    "生命 " + ch.health.ToString("0") + " · 移速 " + Mathf.RoundToInt(ch.speedMul * 100f) + "%",
                    18, new Color(0.6f, 0.72f, 0.82f, 0.9f), TextAnchor.MiddleCenter);
                UIUtil.Place(stat.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -96f), new Vector2(326f, 24f));

                string body = "Q  " + ch.q.name + "\n" + ch.q.desc + "\n\n" +
                              "E  " + ch.e.name + "\n" + ch.e.desc + "\n\n" +
                              "Shift  " + ch.shift.name + "\n" + ch.shift.desc;
                var list = UIUtil.Label(card.transform, "Skills", body, 17,
                    new Color(0.82f, 0.9f, 0.98f, 0.95f), TextAnchor.UpperLeft);
                UIUtil.Place(list.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -128f), new Vector2(310f, 372f));
                list.lineSpacing = 1.25f;
            }

            var back = UIUtil.NewButton(characterPanel.transform, "Back", "返回主菜单",
                new Color(0.12f, 0.24f, 0.3f, 1f), new Color(0.85f, 0.97f, 1f, 1f), 26, OnCharacterBack);
            UIUtil.Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 52f), new Vector2(320f, 58f));
        }

        // ---------------------------------------------------------------- 暂停

        private void BuildPause()
        {
            pausePanel = FullScreenPanel("Pause", new Color(0.01f, 0.02f, 0.03f, 0.78f), true);

            var board = UIUtil.NewImage(pausePanel.transform, "Board", new Color(0.04f, 0.08f, 0.12f, 0.96f),
                ProcArt.UiBox(16));
            UIUtil.Place(board.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(620f, 720f));

            var t = UIUtil.Label(board.transform, "Title", "已暂停", 62, new Color(0.75f, 0.95f, 1f, 1f),
                TextAnchor.MiddleCenter);
            UIUtil.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -60f), new Vector2(560f, 74f));

            var b1 = UIUtil.NewButton(board.transform, "Resume", "继续游戏", new Color(0.1f, 0.2f, 0.26f, 1f),
                new Color(0.85f, 0.97f, 1f, 1f), 28, OnResume);
            UIUtil.Place(b1.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 110f), new Vector2(420f, 64f));

            var b2 = UIUtil.NewButton(board.transform, "Restart", "重新开始本关",
                new Color(0.1f, 0.2f, 0.26f, 1f), new Color(0.85f, 0.97f, 1f, 1f), 28, OnRestart);
            UIUtil.Place(b2.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(420f, 64f));

            var b3 = UIUtil.NewButton(board.transform, "Settings", "设置", new Color(0.1f, 0.2f, 0.26f, 1f),
                new Color(0.85f, 0.97f, 1f, 1f), 28, OnSettingsFromPause);
            UIUtil.Place(b3.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -50f), new Vector2(420f, 64f));

            var b4 = UIUtil.NewButton(board.transform, "ToMenu", "返回主菜单", new Color(0.1f, 0.2f, 0.26f, 1f),
                new Color(0.85f, 0.97f, 1f, 1f), 28, OnBackToMenu);
            UIUtil.Place(b4.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -130f), new Vector2(420f, 64f));

            var hint = UIUtil.Label(board.transform, "Hint",
                "A/D 移动    W 跳跃    S 下蹲/穿板    鼠标瞄准    左键 射击\nR 换弹    1-4 切换武器    Q/E/Shift 技能    Esc 暂停",
                20, new Color(0.6f, 0.72f, 0.82f, 0.8f), TextAnchor.MiddleCenter);
            UIUtil.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(540f, 70f));
            hint.lineSpacing = 1.3f;
        }

        // ---------------------------------------------------------------- 设置

        private void BuildSettings()
        {
            settingsPanel = FullScreenPanel("Settings", new Color(0.01f, 0.02f, 0.03f, 0.86f), true);

            var board = UIUtil.NewImage(settingsPanel.transform, "Board", new Color(0.04f, 0.08f, 0.12f, 0.97f),
                ProcArt.UiBox(16));
            UIUtil.Place(board.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(820f, 560f));

            var t = UIUtil.Label(board.transform, "Title", "设置", 56, new Color(0.75f, 0.95f, 1f, 1f),
                TextAnchor.MiddleCenter);
            UIUtil.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -56f), new Vector2(760f, 70f));

            // 主音量
            var volLabel = UIUtil.Label(board.transform, "VolLabel", "主音量", 28,
                new Color(0.85f, 0.93f, 1f, 1f), TextAnchor.MiddleLeft);
            UIUtil.Place(volLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(70f, -160f), new Vector2(220f, 50f));

            var minus = UIUtil.NewButton(board.transform, "Minus", "−", new Color(0.1f, 0.2f, 0.26f, 1f),
                Color.white, 34, OnVolumeDown);
            UIUtil.Place(minus.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(360f, -160f), new Vector2(70f, 54f));

            volumeValue = UIUtil.Label(board.transform, "VolValue", "80%", 30,
                new Color(1f, 0.9f, 0.6f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(volumeValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(520f, -160f), new Vector2(150f, 54f));

            var plus = UIUtil.NewButton(board.transform, "Plus", "+", new Color(0.1f, 0.2f, 0.26f, 1f),
                Color.white, 34, OnVolumeUp);
            UIUtil.Place(plus.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(660f, -160f), new Vector2(70f, 54f));

            // 屏幕震动
            var shakeLabel = UIUtil.Label(board.transform, "ShakeLabel", "屏幕震动", 28,
                new Color(0.85f, 0.93f, 1f, 1f), TextAnchor.MiddleLeft);
            UIUtil.Place(shakeLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(70f, -250f), new Vector2(260f, 50f));

            var shakeBtn = UIUtil.NewButton(board.transform, "ShakeBtn", "开", new Color(0.1f, 0.2f, 0.26f, 1f),
                new Color(0.85f, 0.97f, 1f, 1f), 28, OnToggleShake);
            UIUtil.Place(shakeBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(430f, -250f), new Vector2(160f, 54f));
            shakeValue = shakeBtn.GetComponentInChildren<Text>();

            // 全屏
            var fsLabel = UIUtil.Label(board.transform, "FsLabel", "全屏显示", 28,
                new Color(0.85f, 0.93f, 1f, 1f), TextAnchor.MiddleLeft);
            UIUtil.Place(fsLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(70f, -330f), new Vector2(260f, 50f));

            var fsBtn = UIUtil.NewButton(board.transform, "FsBtn", "开", new Color(0.1f, 0.2f, 0.26f, 1f),
                new Color(0.85f, 0.97f, 1f, 1f), 28, OnToggleFullscreen);
            UIUtil.Place(fsBtn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(430f, -330f), new Vector2(160f, 54f));
            fullscreenValue = fsBtn.GetComponentInChildren<Text>();

            var back = UIUtil.NewButton(board.transform, "Back", "返回", new Color(0.12f, 0.24f, 0.3f, 1f),
                new Color(0.85f, 0.97f, 1f, 1f), 28, OnSettingsBack);
            UIUtil.Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 52f), new Vector2(300f, 60f));
        }

        // ---------------------------------------------------------------- 最终选择

        private void BuildChoice()
        {
            choicePanel = FullScreenPanel("Choice", new Color(0.008f, 0.012f, 0.02f, 0.94f), true);

            var t = UIUtil.Label(choicePanel.transform, "Title", "最终选择", 76,
                new Color(0.8f, 0.96f, 1f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 330f), new Vector2(1200f, 100f));

            var sub = UIUtil.Label(choicePanel.transform, "Sub",
                "核心数据已经展开。你是谁，由这一次选择决定。", 28,
                new Color(0.65f, 0.78f, 0.9f, 0.9f), TextAnchor.MiddleCenter);
            UIUtil.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 265f), new Vector2(1400f, 44f));

            string[] labels =
            {
                "一、恪守使命\n向主核开火，完成被赋予的任务",
                "二、自主抉择\n放下武器，拒绝被写好的身份"
            };
            float[] ys = { 110f, -30f };
            for (int i = 0; i < labels.Length; i++)
            {
                int choice = i;
                var btn = UIUtil.NewButton(choicePanel.transform, "Choice" + i, labels[i],
                    new Color(0.07f, 0.13f, 0.19f, 0.96f), new Color(0.88f, 0.96f, 1f, 1f), 26,
                    delegate { OnChoose(choice); });
                UIUtil.Place(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, ys[i]), new Vector2(860f, 120f));
            }
        }

        // ---------------------------------------------------------------- 结局

        private void BuildEnding()
        {
            endingPanel = FullScreenPanel("Ending", new Color(0.006f, 0.01f, 0.016f, 0.97f), true);

            endingTitle = UIUtil.Label(endingPanel.transform, "Title", "", 64,
                new Color(0.82f, 0.96f, 1f, 1f), TextAnchor.MiddleCenter);
            UIUtil.Place(endingTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -110f), new Vector2(1500f, 90f));

            endingBody = UIUtil.Label(endingPanel.transform, "Body", "", 28,
                new Color(0.9f, 0.95f, 1f, 0.95f), TextAnchor.UpperLeft);
            UIUtil.Place(endingBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(1240f, 560f));
            endingBody.lineSpacing = 1.45f;

            var back = UIUtil.NewButton(endingPanel.transform, "Back", "返回主菜单",
                new Color(0.12f, 0.24f, 0.3f, 1f), new Color(0.85f, 0.97f, 1f, 1f), 28, OnBackToMenu);
            UIUtil.Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 90f), new Vector2(340f, 64f));

            var thanks = UIUtil.Label(endingPanel.transform, "Thanks",
                "溯流之烬    感谢游玩    —— 第 15 组", 22,
                new Color(0.55f, 0.68f, 0.8f, 0.8f), TextAnchor.LowerCenter);
            UIUtil.Place(thanks.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), new Vector2(1200f, 30f));
        }

        // ---------------------------------------------------------------- 显示控制

        public void HideAll()
        {
            mainPanel.SetActive(false);
            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            choicePanel.SetActive(false);
            endingPanel.SetActive(false);
            introPanel.SetActive(false);
            characterPanel.SetActive(false);
        }

        public void ShowMainMenu()
        {
            HideAll();
            mainPanel.SetActive(true);
            RefreshContinue();
            RefreshSettingsValues();
        }

        public void ShowPause()
        {
            HideAll();
            pausePanel.SetActive(true);
        }

        public void ShowChoice()
        {
            HideAll();
            choicePanel.SetActive(true);
        }

        public void ShowEnding(int choice)
        {
            HideAll();
            endingPanel.SetActive(true);
            endingTitle.text = StoryDB.EndingTitle(choice);
            endingBody.text = StoryDB.EndingText(choice) + StoryDB.EndingExtra();
        }

        private void RefreshContinue()
        {
            if (continueButton == null) return;
            bool has = SaveSystem.Data != null && SaveSystem.Data.hasGame;
            continueButton.interactable = has;
            if (continueLabel != null)
            {
                if (has)
                {
                    var def = Levels.Get(SaveSystem.Data.level);
                    continueLabel.text = "继续游戏 · " + (def != null ? def.name : "第 " + (SaveSystem.Data.level + 1) + " 关");
                }
                else continueLabel.text = "继续游戏（暂无存档）";
            }
        }

        private void RefreshSettingsValues()
        {
            if (volumeValue != null)
                volumeValue.text = Mathf.RoundToInt(SaveSystem.Data.volume * 100f) + "%";
            if (shakeValue != null)
                shakeValue.text = SaveSystem.Data.screenShake ? "开" : "关";
            if (fullscreenValue != null)
                fullscreenValue.text = Screen.fullScreen ? "开" : "关";
            if (difficultyLabel != null)
                difficultyLabel.text = "难度：" + DifficultyName(SaveSystem.Data.difficulty);
            if (characterLabel != null)
                characterLabel.text = "特工：" + CharacterData.Get(SaveSystem.Data.character).name;
            RefreshCharacterCards();
        }

        // ---------------------------------------------------------------- 按钮回调

        private void OnNewGame()
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.StartNewGame();
        }

        private void OnContinue()
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.ContinueGame();
        }

        private void OnSettingsFromMain()
        {
            Sfx.PlayUi();
            settingsFromPause = false;
            HideAll();
            settingsPanel.SetActive(true);
            RefreshSettingsValues();
        }

        // ---------------------------------------------------------------- 选人回调

        private void OnOpenCharacter()
        {
            Sfx.PlayUi();
            HideAll();
            characterPanel.SetActive(true);
            RefreshCharacterCards();
        }

        private void OnCharacterBack()
        {
            Sfx.PlayUi();
            SaveSystem.Save();
            ShowMainMenu();
        }

        private void OnPickCharacter(int index)
        {
            SaveSystem.Data.character = index;
            SaveSystem.Save();
            Sfx.PlayUi();
            RefreshCharacterCards();
        }

        private void RefreshCharacterCards()
        {
            if (charCards == null) return;
            int sel = SaveSystem.Data.character;
            for (int i = 0; i < charCards.Length; i++)
            {
                if (charCards[i] == null) continue;
                var img = charCards[i].targetGraphic as Image;
                if (img == null) continue;
                img.color = i == sel
                    ? new Color(0.11f, 0.28f, 0.36f, 0.98f)
                    : new Color(0.06f, 0.11f, 0.16f, 0.96f);
            }
            if (charHint != null)
                charHint.text = "当前特工：" + CharacterData.Get(sel).name + " · 点击卡片切换 · Q / E / Shift 施放技能";
        }

        private void OnSettingsFromPause()
        {
            Sfx.PlayUi();
            settingsFromPause = true;
            HideAll();
            settingsPanel.SetActive(true);
            RefreshSettingsValues();
        }

        private void OnSettingsBack()
        {
            Sfx.PlayUi();
            SaveSystem.Save();
            if (settingsFromPause) ShowPause();
            else ShowMainMenu();
        }

        private void OnResume()
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.ResumeGame();
        }

        private void OnRestart()
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.RestartLevel();
        }

        private void OnBackToMenu()
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.ReturnToMainMenu();
        }

        private void OnQuit()
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.QuitGame();
        }

        private void OnChoose(int choice)
        {
            Sfx.PlayUi();
            if (GameManager.I != null) GameManager.I.ChooseEnding(choice);
        }

        private void OnVolumeDown() { ChangeVolume(-0.1f); }
        private void OnVolumeUp() { ChangeVolume(0.1f); }

        private void ChangeVolume(float delta)
        {
            SaveSystem.Data.volume = Mathf.Clamp01(SaveSystem.Data.volume + delta);
            Sfx.Master = SaveSystem.Data.volume;
            RefreshSettingsValues();
            Sfx.PlayUi();
        }

        private void OnToggleShake()
        {
            SaveSystem.Data.screenShake = !SaveSystem.Data.screenShake;
            Sfx.PlayUi();
            RefreshSettingsValues();
        }

        /// <summary>难度循环：简单 3 条命 / 标准 2 条 / 硬核 1 条，敌人强度同步变化。</summary>
        private void OnCycleDifficulty()
        {
            SaveSystem.Data.difficulty = (SaveSystem.Data.difficulty + 1) % 3;
            EnemyTuning.SetDifficulty(SaveSystem.Data.difficulty);
            SaveSystem.Save();
            Sfx.PlayUi();
            RefreshSettingsValues();
        }

        public static string DifficultyName(int d)
        {
            return d == 0 ? "简单" : (d == 2 ? "硬核" : "标准");
        }

        private void OnToggleFullscreen()
        {
            // 统一走无边框全屏，避免独占全屏切换后鼠标坐标与渲染分辨率不一致
            GameManager.ApplyDisplayMode(!Screen.fullScreen);
            Sfx.PlayUi();
            RefreshSettingsValues();
        }
    }
}