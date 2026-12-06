using System;
using KnowledgeWarrior.Audio;
using KnowledgeWarrior.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// 3-step onboarding walkthrough shown automatically to brand-new warriors on their first
    /// login and replayable anytime from Settings.
    /// </summary>
    public class OnboardingModal : MonoBehaviour
    {
        private const string OnboardingPrefPrefix = "kw_onboarding_done_";

        private static readonly Color BackdropColor = new(0.01f, 0.02f, 0.07f, 0.96f);
        private static readonly Color PanelColor = new(0.04f, 0.06f, 0.16f, 0.98f);
        private static readonly Color CardColor = new(0.08f, 0.11f, 0.26f, 0.96f);
        private static readonly Color SubButtonColor = new(0.14f, 0.19f, 0.38f, 1f);
        private static readonly Color TrackColor = new(0.09f, 0.13f, 0.28f, 1f);
        private static readonly Color BorderColor = new(0.30f, 0.88f, 1f, 0.45f);
        private static readonly Color Cyan = new(0.30f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new(1f, 0.82f, 0.30f, 1f);
        private static readonly Color Green = new(0.24f, 0.90f, 0.63f, 1f);
        private static readonly Color TextMain = new(0.93f, 0.95f, 1f, 1f);
        private static readonly Color TextSoft = new(0.76f, 0.82f, 0.96f, 1f);
        private static readonly Color TextMuted = new(0.55f, 0.61f, 0.82f, 1f);
        private static readonly Color DarkText = new(0.05f, 0.07f, 0.19f, 1f);

        private struct StepContent
        {
            public string title;
            public string body;
            public Color accent;
        }

        private static readonly StepContent[] Steps =
        {
            new()
            {
                title = "WELCOME, KNOWLEDGE WARRIOR",
                body =
                    "• Choose from 8 Computer Science and IT Subject Biomes.\n\n" +
                    "• Start at Level 1 in every subject and advance sequentially up to Level 100 across Beginner, Intermediate, Advanced, and Expert badges.\n\n" +
                    "• Questions align directly with your subject level and never repeat once answered.",
                accent = Cyan
            },
            new()
            {
                title = "YOUR ATTACK AND DEFEND TURNS",
                body =
                    "• Watch the turn banner at the top of the screen before answering.\n\n" +
                    "• On YOUR ATTACK turns, correct answers strike the monster and build Critical Hit streak combos.\n\n" +
                    "• On DEFEND turns, correct answers raise your Arcane Shield to block incoming monster damage.",
                accent = Gold
            },
            new()
            {
                title = "COINS, CHECKPOINTS, AND CLOUD RANKS",
                body =
                    "• Defeat 3 Subject Monsters and 1 Biome Boss per expedition to earn Coins, Subject XP, and Global Leaderboard Rank.\n\n" +
                    "• Stage progress saves automatically so you can switch subjects anytime using the bottom navigation bar.",
                accent = Green
            }
        };

        public static OnboardingModal Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private CanvasGroup _modalGroup;
        private Image _windowBorder;
        private Image _topBar;
        private TMP_Text _stepCounterText;
        private TMP_Text _stepTitleText;
        private TMP_Text _stepBodyText;
        private readonly Image[] _progressBars = new Image[3];
        private Button _prevButton;
        private Button _nextButton;
        private TMP_Text _nextButtonLabel;
        private Image _nextButtonBg;
        private int _stepIndex;

        public static OnboardingModal EnsureOnCanvas(Canvas canvas)
        {
            var existing = canvas.GetComponentInChildren<OnboardingModal>(true);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("OnboardingModal", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(canvas.transform, false);
            var modal = go.AddComponent<OnboardingModal>();
            Instance = modal;
            modal.BuildRuntimeUI();
            return modal;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static bool HasCompletedOnboarding(string username)
        {
            string key = BuildPrefKey(username);
            return PlayerPrefs.GetInt(key, 0) == 1;
        }

        public static bool ShouldShowForCurrentWarrior()
        {
            if (OfflinePracticeManager.IsOfflinePracticeMode) return false;
            var p = ProgressManager.Current;
            bool isBrandNew = p.totalXp == 0 && p.battlesWon == 0 && p.battlesLost == 0;
            return isBrandNew && !HasCompletedOnboarding(p.playerName);
        }

        private static void MarkCompleted()
        {
            string key = BuildPrefKey(ProgressManager.Current.playerName);
            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }

        private static string BuildPrefKey(string username)
        {
            string clean = string.IsNullOrWhiteSpace(username) ? "warrior" : username.Trim().ToLowerInvariant();
            return OnboardingPrefPrefix + clean;
        }

        public void Show(bool forceReplay = false)
        {
            if (_modalGroup == null) BuildRuntimeUI();
            if (!forceReplay && !ShouldShowForCurrentWarrior()) return;

            _stepIndex = 0;
            RefreshStep();
            transform.SetAsLastSibling();
            ModalFx.Present(_modalGroup, true);
        }

        public void Hide()
        {
            if (_modalGroup == null) return;
            ModalFx.Present(_modalGroup, false);
        }

        private void RefreshStep()
        {
            var step = Steps[_stepIndex];
            _stepCounterText.text = $"STEP {_stepIndex + 1} OF {Steps.Length}";
            _stepTitleText.text = step.title;
            _stepTitleText.color = step.accent;
            _stepBodyText.text = step.body;

            if (_windowBorder != null) _windowBorder.color = new Color(step.accent.r, step.accent.g, step.accent.b, 0.55f);
            if (_topBar != null) _topBar.color = step.accent;

            for (int i = 0; i < _progressBars.Length; i++)
            {
                if (_progressBars[i] == null) continue;
                _progressBars[i].color = i <= _stepIndex ? step.accent : TrackColor;
            }

            if (_prevButton != null)
            {
                _prevButton.interactable = _stepIndex > 0;
            }

            bool isLast = _stepIndex >= Steps.Length - 1;
            if (_nextButtonLabel != null)
            {
                _nextButtonLabel.text = isLast ? "START PLAYING" : "NEXT STEP";
            }
            if (_nextButtonBg != null)
            {
                _nextButtonBg.color = isLast ? Green : Cyan;
            }
        }

        private void OnSkipClicked()
        {
            HapticFeedbackManager.PlayLightTap();
            BattleAudioManager.Instance?.PlayButtonClick();
            MarkCompleted();
            Hide();
        }

        private void OnPrevClicked()
        {
            if (_stepIndex <= 0) return;
            HapticFeedbackManager.PlayLightTap();
            BattleAudioManager.Instance?.PlayButtonClick();
            _stepIndex--;
            RefreshStep();
        }

        private void OnNextClicked()
        {
            HapticFeedbackManager.PlayLightTap();
            BattleAudioManager.Instance?.PlayButtonClick();
            if (_stepIndex >= Steps.Length - 1)
            {
                MarkCompleted();
                Hide();
                return;
            }
            _stepIndex++;
            RefreshStep();
        }

        private void BuildRuntimeUI()
        {
            var rt = (RectTransform)transform;
            Stretch(rt);

            var backdrop = CreateImage("Backdrop", rt, BackdropColor);
            Stretch(backdrop.rectTransform);
            _modalGroup = backdrop.gameObject.AddComponent<CanvasGroup>();

            _windowBorder = CreateImage("OnboardingWindowBorder", backdrop.rectTransform, BorderColor);
            Place(_windowBorder.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1020f, 1480f));

            var window = CreateImage("OnboardingWindowFill", _windowBorder.rectTransform, PanelColor).rectTransform;
            Stretch(window, 2f, 2f, 2f, 2f);

            _topBar = CreateImage("TopBannerBar", window, Cyan);
            Place(_topBar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 8f));

            var skipBtn = CreateButton("SkipGuideBtn", window, SubButtonColor,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(260f, 76f), "SKIP GUIDE", 19f, TextSoft, out _);
            skipBtn.onClick.AddListener(OnSkipClicked);

            var logoFrame = CreateImage("BrandLogoFrame", window, new Color(Gold.r, Gold.g, Gold.b, 0.65f));
            Place(logoFrame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -110f), new Vector2(160f, 160f));
            var logoImg = CreateImage("BrandLogo", logoFrame.rectTransform, Color.white);
            Stretch(logoImg.rectTransform, 4f, 4f, 4f, 4f);
            logoImg.sprite = UISprites.BrandLogo;
            logoImg.preserveAspect = true;

            _stepCounterText = CreateText("StepCounter", window, "STEP 1 OF 3", 19f, TextMuted, TextAlignmentOptions.Center, true,
                r => Place(r, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(860f, 44f)));

            for (int i = 0; i < 3; i++)
            {
                var bar = CreateImage($"ProgressBar_{i}", window, TrackColor);
                float x = (i - 1) * 290f;
                Place(bar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(x, -346f), new Vector2(266f, 14f));
                _progressBars[i] = bar;
            }

            var contentCard = CreateImage("StepCard", window, CardColor).rectTransform;
            Place(contentCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -388f), new Vector2(948f, 920f));

            _stepTitleText = CreateText("StepTitle", contentCard, string.Empty, 32f, Cyan, TextAlignmentOptions.Top, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(-60f, 130f)));
            _stepTitleText.textWrappingMode = TextWrappingModes.Normal;

            _stepBodyText = CreateText("StepBody", contentCard, string.Empty, 24f, TextSoft, TextAlignmentOptions.TopLeft, false, r =>
            {
                r.anchorMin = new Vector2(0f, 0f);
                r.anchorMax = new Vector2(1f, 1f);
                r.offsetMin = new Vector2(36f, 32f);
                r.offsetMax = new Vector2(-36f, -180f);
            });
            _stepBodyText.lineSpacing = 10f;
            _stepBodyText.textWrappingMode = TextWrappingModes.Normal;

            _prevButton = CreateButton("PrevStepBtn", window, SubButtonColor,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(36f, 34f), new Vector2(320f, 96f), "PREVIOUS", 22f, TextMain, out _);
            _prevButton.onClick.AddListener(OnPrevClicked);

            _nextButton = CreateButton("NextStepBtn", window, Cyan,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-36f, 34f), new Vector2(580f, 96f), "NEXT STEP", 24f, DarkText, out _nextButtonLabel);
            _nextButtonBg = _nextButton.GetComponent<Image>();
            _nextButton.onClick.AddListener(OnNextClicked);

            ModalFx.Dress(_modalGroup, UIPalette.Cyan);
            ModalFx.DecorateByName((RectTransform)_modalGroup.transform, UIPalette.Cyan, false, "StepCard");
            RefreshStep();
            Hide();
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static TMP_Text CreateText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align, bool bold, Action<RectTransform> layout)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.overflowMode = TextOverflowModes.Truncate;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            UITypography.Bind(t, size, autoSize: true);
            layout?.Invoke((RectTransform)go.transform);
            return t;
        }

        private static Button CreateButton(string name, Transform parent, Color bgColor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size,
            string label, float fontSize, Color textColor, out TMP_Text labelText)
        {
            var img = CreateImage(name, parent, bgColor);
            Place(img.rectTransform, anchorMin, anchorMax, pivot, pos, size);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            img.gameObject.AddComponent<ButtonFX>();
            labelText = CreateText("Label", img.rectTransform, label, fontSize, textColor, TextAlignmentOptions.Center, true,
                r => Stretch(r, 16f, 16f, 6f, 6f));
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            return btn;
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt) => Stretch(rt, 0f, 0f, 0f, 0f);

        private static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
