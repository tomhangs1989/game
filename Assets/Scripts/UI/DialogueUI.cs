using UnityEngine;
using UnityEngine.UI;

namespace WarHeroes
{
    /// <summary>剧情对话界面：逐字显示，空格/回车继续。</summary>
    public class DialogueUI : MonoBehaviour
    {
        private Canvas canvas;
        private GameObject panel;
        private Text speakerText, bodyText, hintText;

        private Dialogue dialogue;
        private int lineIndex;
        private string fullText = "";
        private float charTimer;
        private int visibleChars;
        private System.Action onDone;
        private bool playing;

        public bool Playing { get { return playing; } }

        public void Build()
        {
            canvas = UIUtil.CreateCanvas("DialogueCanvas", 15);
            canvas.transform.SetParent(transform, false);

            panel = new GameObject("Panel", typeof(RectTransform));
            var prt = panel.GetComponent<RectTransform>();
            prt.SetParent(canvas.transform, false);
            UIUtil.Place(prt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 42f),
                new Vector2(1600f, 250f));

            var frame = UIUtil.NewImage(prt, "Frame", new Color(0.35f, 0.9f, 1f, 0.45f), ProcArt.UiBox(18));
            UIUtil.Stretch(frame.rectTransform, -4f);

            var bg = UIUtil.NewImage(prt, "Bg", new Color(0.015f, 0.04f, 0.07f, 0.96f), ProcArt.UiBox(16));
            UIUtil.Stretch(bg.rectTransform, 0f);

            var accent = UIUtil.NewImage(prt, "Accent", new Color(0.3f, 0.9f, 1f, 0.9f), ProcArt.UiBox(4));
            UIUtil.Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, 0f), new Vector2(6f, 190f));

            speakerText = UIUtil.Label(prt, "Speaker", "", 30, new Color(0.45f, 0.95f, 1f, 1f), TextAnchor.UpperLeft);
            UIUtil.Place(speakerText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -30f), new Vector2(600f, 40f));

            bodyText = UIUtil.Label(prt, "Body", "", 30, new Color(0.92f, 0.96f, 1f, 1f), TextAnchor.UpperLeft);
            UIUtil.Place(bodyText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -78f), new Vector2(1500f, 130f));
            bodyText.lineSpacing = 1.25f;

            hintText = UIUtil.Label(prt, "Hint", "空格 / 回车 继续", 20,
                new Color(0.6f, 0.75f, 0.85f, 0.7f), TextAnchor.LowerRight);
            UIUtil.Place(hintText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-32f, 18f), new Vector2(400f, 28f));

            panel.SetActive(false);
        }

        public void Play(Dialogue d, System.Action done)
        {
            if (d == null || d.Count == 0)
            {
                if (done != null) done();
                return;
            }
            dialogue = d;
            onDone = done;
            lineIndex = 0;
            playing = true;
            panel.SetActive(true);
            ShowLine();
        }

        public void Stop()
        {
            playing = false;
            dialogue = null;
            onDone = null;
            if (panel != null) panel.SetActive(false);
        }

        public void SkipAll()
        {
            if (!playing) return;
            visibleChars = fullText.Length;
            bodyText.text = fullText;
            Finish();
        }

        private void ShowLine()
        {
            if (dialogue == null || lineIndex >= dialogue.Count)
            {
                Finish();
                return;
            }
            var line = dialogue.lines[lineIndex];
            speakerText.text = line.speaker;
            fullText = line.text;
            bodyText.text = "";
            visibleChars = 0;
            charTimer = 0f;
        }

        private void Finish()
        {
            playing = false;
            panel.SetActive(false);
            var cb = onDone;
            onDone = null;
            dialogue = null;
            if (cb != null) cb();
        }

        void Update()
        {
            if (!playing) return;

            if (visibleChars < fullText.Length)
            {
                charTimer += Time.unscaledDeltaTime * 52f;
                int add = Mathf.FloorToInt(charTimer);
                if (add > 0)
                {
                    charTimer -= add;
                    visibleChars = Mathf.Min(fullText.Length, visibleChars + add);
                    bodyText.text = fullText.Substring(0, visibleChars);
                }
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0))
            {
                if (visibleChars < fullText.Length)
                {
                    visibleChars = fullText.Length;
                    bodyText.text = fullText;
                }
                else
                {
                    lineIndex++;
                    if (lineIndex >= dialogue.Count) Finish();
                    else ShowLine();
                }
            }
        }
    }
}