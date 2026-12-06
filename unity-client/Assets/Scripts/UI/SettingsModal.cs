using System;
using KnowledgeWarrior.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// In-game Settings overlay allowing players to adjust Display and Accessibility
    /// (Normal/Large text size, colour-blind palette, replayable onboarding guide),
    /// Haptic Feedback, Background Music, and Sound Effects. All button labels are text-only.
    /// </summary>
    public class SettingsModal : MonoBehaviour
    {
        private static readonly Color BackdropColor = new(0.01f, 0.02f, 0.07f, 0.94f);
        private static readonly Color PanelColor = new(0.04f, 0.06f, 0.16f, 0.98f);
        private static readonly Color CardColor = new(0.08f, 0.11f, 0.26f, 0.96f);
        private static readonly Color SubButtonColor = new(0.12f, 0.16f, 0.35f, 0.96f);
        private static readonly Color TrackColor = new(0.02f, 0.03f, 0.09f, 0.96f);
        private static readonly Color BorderColor = new(0.30f, 0.88f, 1f, 0.40f);
        private static readonly Color Cyan = new(0.30f, 0.88f, 1f, 1f);
        private static readonly Color Violet = new(0.61f, 0.42f, 1f, 1f);
        private static readonly Color Gold = new(1f, 0.82f, 0.30f, 1f);
        private static readonly Color Green = new(0.24f, 0.90f, 0.63f, 1f);
        private static readonly Color Red = new(1f, 0.36f, 0.48f, 1f);
        private static readonly Color TextMain = new(0.93f, 0.95f, 1f, 1f);
        private static readonly Color TextSoft = new(0.75f, 0.80f, 0.96f, 1f);
        private static readonly Color TextMuted = new(0.55f, 0.61f, 0.82f, 1f);
        private static readonly Color DarkText = new(0.05f, 0.07f, 0.19f, 1f);

        public static SettingsModal Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private CanvasGroup _modalGroup;

        private TMP_Text _textSizeStatusLabel;
        private Image _normalTextBtnBg;
        private TMP_Text _normalTextBtnLabel;
        private Image _largeTextBtnBg;
        private TMP_Text _largeTextBtnLabel;

        private TMP_Text _colorBlindStatusLabel;
        private Image _colorBlindToggleBg;
        private TMP_Text _colorBlindToggleLabel;

        private TMP_Text _hapticsStatusLabel;
        private Image _hapticsToggleBg;
        private TMP_Text _hapticsToggleLabel;

        private TMP_Text _musicStatusLabel;
        private Slider _musicSlider;
        private Image _musicToggleBg;
        private TMP_Text _musicToggleLabel;

        private TMP_Text _sfxStatusLabel;
        private Slider _sfxSlider;
        private Image _sfxToggleBg;
        private TMP_Text _sfxToggleLabel;

        private Image _muteAllBg;
        private TMP_Text _muteAllLabel;
        private bool _suppressSliderCallback;

        public static SettingsModal EnsureOnCanvas(Canvas canvas)
        {
            var existing = canvas.GetComponentInChildren<SettingsModal>(true);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("SettingsModal", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(canvas.transform, false);
            var modal = go.AddComponent<SettingsModal>();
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

        private void OnEnable()
        {
            BattleAudioManager.EnsureInstance();
            if (BattleAudioManager.Instance != null)
            {
                BattleAudioManager.Instance.OnAudioSettingsChanged += RefreshAllControls;
            }
            UITypography.OnTextSizeChanged += RefreshAllControls;
            UIAccessibility.OnAccessibilityChanged += RefreshAllControls;
            HapticFeedbackManager.OnHapticsChanged += RefreshAllControls;
        }

        private void OnDisable()
        {
            if (BattleAudioManager.Instance != null)
            {
                BattleAudioManager.Instance.OnAudioSettingsChanged -= RefreshAllControls;
            }
            UITypography.OnTextSizeChanged -= RefreshAllControls;
            UIAccessibility.OnAccessibilityChanged -= RefreshAllControls;
            HapticFeedbackManager.OnHapticsChanged -= RefreshAllControls;
        }

        public void Show()
        {
            if (_modalGroup == null) BuildRuntimeUI();
            BattleAudioManager.EnsureInstance();
            BattleAudioManager.Instance?.PlayButtonClick();

            RefreshAllControls();
            transform.SetAsLastSibling();

            ModalFx.Present(_modalGroup, true);
        }

        public void Hide()
        {
            if (_modalGroup == null) return;
            ModalFx.Present(_modalGroup, false);
        }

        private void RefreshAllControls()
        {
            RefreshDisplayAndAccessibilityControls();
            RefreshHapticsControls();
            RefreshAudioControls();
        }

        private void RefreshDisplayAndAccessibilityControls()
        {
            bool isLarge = UITypography.CurrentMode == TextSizeMode.Large;
            if (_textSizeStatusLabel != null)
            {
                _textSizeStatusLabel.text = isLarge ? "LARGE TEXT" : "NORMAL TEXT";
                _textSizeStatusLabel.color = isLarge ? Cyan : Gold;
            }
            if (_normalTextBtnBg != null && _normalTextBtnLabel != null)
            {
                _normalTextBtnBg.color = !isLarge ? Cyan : SubButtonColor;
                _normalTextBtnLabel.color = !isLarge ? DarkText : TextSoft;
            }
            if (_largeTextBtnBg != null && _largeTextBtnLabel != null)
            {
                _largeTextBtnBg.color = isLarge ? Cyan : SubButtonColor;
                _largeTextBtnLabel.color = isLarge ? DarkText : TextSoft;
            }

            bool cbOn = UIAccessibility.ColorBlindSafeMode;
            if (_colorBlindStatusLabel != null)
            {
                _colorBlindStatusLabel.text = cbOn ? "COLOR-BLIND PALETTE ON" : "STANDARD PALETTE";
                _colorBlindStatusLabel.color = cbOn ? Green : TextSoft;
            }
            if (_colorBlindToggleBg != null && _colorBlindToggleLabel != null)
            {
                _colorBlindToggleBg.color = cbOn ? Green : SubButtonColor;
                _colorBlindToggleLabel.color = cbOn ? DarkText : TextMain;
                _colorBlindToggleLabel.text = cbOn ? "TURN COLOR-BLIND MODE OFF" : "TURN COLOR-BLIND MODE ON";
            }
        }

        private void RefreshHapticsControls()
        {
            bool enabled = HapticFeedbackManager.HapticsEnabled;
            if (_hapticsStatusLabel != null)
            {
                _hapticsStatusLabel.text = enabled ? "HAPTICS ON" : "HAPTICS OFF";
                _hapticsStatusLabel.color = enabled ? Green : Red;
            }
            if (_hapticsToggleBg != null && _hapticsToggleLabel != null)
            {
                _hapticsToggleBg.color = enabled ? SubButtonColor : Green;
                _hapticsToggleLabel.color = enabled ? TextMain : DarkText;
                _hapticsToggleLabel.text = enabled ? "TURN HAPTICS OFF" : "TURN HAPTICS ON";
            }
        }

        private void RefreshAudioControls()
        {
            var audio = BattleAudioManager.Instance;
            if (audio == null || _musicStatusLabel == null) return;

            _suppressSliderCallback = true;

            int musicPct = Mathf.RoundToInt(audio.MusicVolume * 100f);
            _musicStatusLabel.text = audio.MusicEnabled ? $"MUSIC ON ({musicPct}%)" : "MUSIC OFF";
            _musicStatusLabel.color = audio.MusicEnabled ? Green : Red;
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(audio.MusicVolume);
            if (_musicToggleBg != null) _musicToggleBg.color = audio.MusicEnabled ? SubButtonColor : Green;
            if (_musicToggleLabel != null)
            {
                _musicToggleLabel.text = audio.MusicEnabled ? "TURN MUSIC OFF" : "TURN MUSIC ON";
                _musicToggleLabel.color = audio.MusicEnabled ? TextMain : DarkText;
            }

            int sfxPct = Mathf.RoundToInt(audio.SfxVolume * 100f);
            _sfxStatusLabel.text = audio.SfxEnabled ? $"SOUND ON ({sfxPct}%)" : "SOUND OFF";
            _sfxStatusLabel.color = audio.SfxEnabled ? Green : Red;
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
            if (_sfxToggleBg != null) _sfxToggleBg.color = audio.SfxEnabled ? SubButtonColor : Cyan;
            if (_sfxToggleLabel != null)
            {
                _sfxToggleLabel.text = audio.SfxEnabled ? "TURN SOUND EFFECTS OFF" : "TURN SOUND EFFECTS ON";
                _sfxToggleLabel.color = audio.SfxEnabled ? TextMain : DarkText;
            }

            if (_muteAllBg != null && _muteAllLabel != null)
            {
                bool allMuted = audio.IsMuted;
                _muteAllBg.color = allMuted ? Green : Red;
                _muteAllLabel.text = allMuted ? "UNMUTE ALL AUDIO" : "MUTE ALL AUDIO";
                _muteAllLabel.color = allMuted ? DarkText : TextMain;
            }

            _suppressSliderCallback = false;
        }

        private void BuildRuntimeUI()
        {
            var rt = (RectTransform)transform;
            Stretch(rt);

            var backdrop = CreateImage("Backdrop", rt, BackdropColor);
            Stretch(backdrop.rectTransform);
            _modalGroup = backdrop.gameObject.AddComponent<CanvasGroup>();

            var windowBorder = CreateImage("SettingsWindowBorder", backdrop.rectTransform, BorderColor);
            Place(windowBorder.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 1820f));

            var window = CreateImage("SettingsWindowFill", windowBorder.rectTransform, PanelColor).rectTransform;
            Stretch(window, 2f, 2f, 2f, 2f);

            var accentTop = CreateImage("AccentBar", window, Cyan);
            Place(accentTop.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 8f));

            CreateText("HeaderTitle", window, "GAME SETTINGS", 32f, Gold, TextAlignmentOptions.MidlineLeft, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(640f, 80f)));

            var closeBtn = CreateButton("CloseSettingsBtn", window, Red,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -24f), new Vector2(240f, 76f), "CLOSE", 21f, TextMain, out _);
            closeBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.PlayButtonClick();
                Hide();
            });

            CreateText("Subtitle", window,
                "Adjust text size, colour-blind cues, haptics, and audio levels. All settings save automatically.",
                19f, TextSoft, TextAlignmentOptions.TopLeft, false,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -112f), new Vector2(960f, 96f)));

            var scrollContent = BuildScrollContent(window);
            BuildDisplayCard(scrollContent);
            BuildHapticsCard(scrollContent);
            BuildMusicCard(scrollContent);
            BuildSfxCard(scrollContent);

            BuildFooterButtons(window);

            ModalFx.Dress(_modalGroup, UIPalette.Violet);
            ModalFx.DecorateByName((RectTransform)_modalGroup.transform, UIPalette.Violet, true,
                "DisplaySettingsCard", "HapticsSettingsCard", "MusicSettingsCard", "SfxSettingsCard");
            Hide();
        }

        private static RectTransform BuildScrollContent(RectTransform window)
        {
            var viewportGo = new GameObject("SettingsScroll", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.layer = LayerMask.NameToLayer("UI");
            var viewport = (RectTransform)viewportGo.transform;
            viewport.SetParent(window, false);
            Stretch(viewport, 20f, 20f, 214f, 142f);

            var contentGo = new GameObject("SettingsContent", typeof(RectTransform));
            contentGo.layer = LayerMask.NameToLayer("UI");
            var content = (RectTransform)contentGo.transform;
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 24);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewportGo.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        private void BuildDisplayCard(RectTransform parent)
        {
            var card = CreateCard("DisplaySettingsCard", parent, 540f);

            CreateText("DisplayTitle", card, "DISPLAY AND ACCESSIBILITY", 23f, Cyan, TextAlignmentOptions.MidlineLeft, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -20f), new Vector2(540f, 56f)));

            _textSizeStatusLabel = CreateText("TextSizeStatus", card, "LARGE TEXT", 20f, Cyan, TextAlignmentOptions.MidlineRight, true,
                r => Place(r, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(340f, 56f)));

            CreateText("DisplayDesc", card,
                "Switch between Normal and Large mobile text, enable a high-contrast colour-blind answer palette, or replay the game guide.",
                18f, TextMuted, TextAlignmentOptions.TopLeft, false,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -84f), new Vector2(904f, 108f)));

            var normalBtn = CreateButton("TextSizeNormalBtn", card, SubButtonColor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -206f), new Vector2(438f, 84f), "NORMAL TEXT", 20f, TextSoft, out _normalTextBtnLabel);
            _normalTextBtnBg = normalBtn.GetComponent<Image>();
            normalBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.PlayButtonClick();
                UITypography.SetMode(TextSizeMode.Normal);
            });

            var largeBtn = CreateButton("TextSizeLargeBtn", card, Cyan,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -206f), new Vector2(438f, 84f), "LARGE TEXT", 20f, DarkText, out _largeTextBtnLabel);
            _largeTextBtnBg = largeBtn.GetComponent<Image>();
            largeBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.PlayButtonClick();
                UITypography.SetMode(TextSizeMode.Large);
            });

            _colorBlindStatusLabel = CreateText("ColorBlindStatus", card, "STANDARD PALETTE", 18f, TextSoft, TextAlignmentOptions.MidlineLeft, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -304f), new Vector2(904f, 40f)));

            var cbToggleBtn = CreateButton("ColorBlindToggleBtn", card, SubButtonColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -348f), new Vector2(904f, 82f), "TURN COLOR-BLIND MODE ON", 20f, TextMain, out _colorBlindToggleLabel);
            _colorBlindToggleBg = cbToggleBtn.GetComponent<Image>();
            cbToggleBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.PlayButtonClick();
                UIAccessibility.ToggleColorBlindSafeMode();
            });

            var replayGuideBtn = CreateButton("ReplayGuideBtn", card, SubButtonColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -442f), new Vector2(904f, 80f), "VIEW HOW TO PLAY GUIDE", 20f, Gold, out _);
            replayGuideBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                if (BattleAudioManager.Instance != null) BattleAudioManager.Instance.PlayButtonClick();
                Hide();
                if (OnboardingModal.Instance != null) OnboardingModal.Instance.Show(forceReplay: true);
            });
        }

        private void BuildHapticsCard(RectTransform parent)
        {
            var card = CreateCard("HapticsSettingsCard", parent, 340f);

            CreateText("HapticsTitle", card, "HAPTIC FEEDBACK", 23f, Cyan, TextAlignmentOptions.MidlineLeft, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -20f), new Vector2(540f, 56f)));

            _hapticsStatusLabel = CreateText("HapticsStatus", card, "HAPTICS ON", 20f, Green, TextAlignmentOptions.MidlineRight, true,
                r => Place(r, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(340f, 56f)));

            CreateText("HapticsDesc", card,
                "Gentle mobile vibration pulses when tapping tabs or answering questions correctly or incorrectly.",
                18f, TextMuted, TextAlignmentOptions.TopLeft, false,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -84f), new Vector2(904f, 108f)));

            var toggleBtn = CreateButton("HapticsToggleBtn", card, SubButtonColor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -214f), new Vector2(592f, 96f), "TURN HAPTICS OFF", 21f, TextMain, out _hapticsToggleLabel);
            _hapticsToggleBg = toggleBtn.GetComponent<Image>();
            toggleBtn.onClick.AddListener(() =>
            {
                BattleAudioManager.Instance?.PlayButtonClick();
                HapticFeedbackManager.ToggleHaptics();
                if (HapticFeedbackManager.HapticsEnabled)
                {
                    HapticFeedbackManager.PlayLightTap();
                }
            });

            var testBtn = CreateButton("HapticsTestBtn", card, SubButtonColor,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -214f), new Vector2(292f, 96f), "TEST HAPTICS", 20f, Cyan, out _);
            testBtn.onClick.AddListener(() =>
            {
                BattleAudioManager.Instance?.PlayButtonClick();
                if (!HapticFeedbackManager.HapticsEnabled)
                {
                    HapticFeedbackManager.SetHapticsEnabled(true);
                }
                HapticFeedbackManager.PlayCorrectAnswer();
            });
        }

        private void BuildMusicCard(RectTransform parent)
        {
            var card = CreateCard("MusicSettingsCard", parent, 560f);

            CreateText("MusicTitle", card, "BACKGROUND MUSIC", 23f, Cyan, TextAlignmentOptions.MidlineLeft, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -20f), new Vector2(540f, 56f)));

            _musicStatusLabel = CreateText("MusicStatus", card, "MUSIC ON", 20f, Green, TextAlignmentOptions.MidlineRight, true,
                r => Place(r, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(340f, 56f)));

            CreateText("MusicDesc", card,
                "Calm biome-matched harp and marimba melodies filtered above 215 Hz so phone speakers never vibrate.",
                18f, TextMuted, TextAlignmentOptions.TopLeft, false,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -84f), new Vector2(904f, 130f)));

            _musicSlider = CreateVolumeSlider("MusicVolumeSlider", card, new Vector2(0f, -232f), Cyan);
            _musicSlider.onValueChanged.AddListener(val =>
            {
                if (_suppressSliderCallback) return;
                BattleAudioManager.Instance?.SetMusicVolume(val);
            });

            var quietBtn = CreateButton("MusicPresetQuiet", card, SubButtonColor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -324f), new Vector2(296f, 84f), "QUIET LEVEL", 18f, TextSoft, out _);
            quietBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.SetMusicVolume(0.10f);
                BattleAudioManager.Instance?.PlayButtonClick();
            });

            var balancedBtn = CreateButton("MusicPresetBalanced", card, SubButtonColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -324f), new Vector2(296f, 84f), "BALANCED LEVEL", 18f, Gold, out _);
            balancedBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.SetMusicVolume(BattleAudioManager.DefaultMusicVolume);
                BattleAudioManager.Instance?.PlayButtonClick();
            });

            var fullBtn = CreateButton("MusicPresetFull", card, SubButtonColor,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -324f), new Vector2(296f, 84f), "LOUDER LEVEL", 18f, TextSoft, out _);
            fullBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.SetMusicVolume(0.32f);
                BattleAudioManager.Instance?.PlayButtonClick();
            });

            var toggleBtn = CreateButton("MusicToggleBtn", card, SubButtonColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -430f), new Vector2(904f, 96f), "TURN MUSIC OFF", 22f, TextMain, out _musicToggleLabel);
            _musicToggleBg = toggleBtn.GetComponent<Image>();
            toggleBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.ToggleMusic();
                BattleAudioManager.Instance?.PlayButtonClick();
            });
        }

        private void BuildSfxCard(RectTransform parent)
        {
            var card = CreateCard("SfxSettingsCard", parent, 560f);

            CreateText("SfxTitle", card, "SOUND EFFECTS", 23f, Cyan, TextAlignmentOptions.MidlineLeft, true,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -20f), new Vector2(540f, 56f)));

            _sfxStatusLabel = CreateText("SfxStatus", card, "SOUND ON", 20f, Green, TextAlignmentOptions.MidlineRight, true,
                r => Place(r, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), new Vector2(340f, 56f)));

            CreateText("SfxDesc", card,
                "Soft crystal chimes and gentle combat percussion cues without harsh static or low-frequency buzz.",
                18f, TextMuted, TextAlignmentOptions.TopLeft, false,
                r => Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -84f), new Vector2(904f, 130f)));

            _sfxSlider = CreateVolumeSlider("SfxVolumeSlider", card, new Vector2(0f, -232f), Violet);
            _sfxSlider.onValueChanged.AddListener(val =>
            {
                if (_suppressSliderCallback) return;
                BattleAudioManager.Instance?.SetSfxVolume(val);
            });

            var softBtn = CreateButton("SfxPresetSoft", card, SubButtonColor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -324f), new Vector2(296f, 84f), "SOFT LEVEL", 18f, TextSoft, out _);
            softBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.SetSfxVolume(0.24f);
                BattleAudioManager.Instance?.PlayButtonClick();
            });

            var stdBtn = CreateButton("SfxPresetStandard", card, SubButtonColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -324f), new Vector2(296f, 84f), "STANDARD LEVEL", 18f, Gold, out _);
            stdBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.SetSfxVolume(BattleAudioManager.DefaultSfxVolume);
                BattleAudioManager.Instance?.PlayButtonClick();
            });

            var previewBtn = CreateButton("SfxTestBtn", card, SubButtonColor,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -324f), new Vector2(296f, 84f), "TEST SOUND", 18f, Cyan, out _);
            previewBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                if (BattleAudioManager.Instance != null)
                {
                    if (!BattleAudioManager.Instance.SfxEnabled)
                    {
                        BattleAudioManager.Instance.SetSfxEnabled(true);
                    }
                    BattleAudioManager.Instance.PlayHeroAttack(false);
                }
            });

            var toggleBtn = CreateButton("SfxToggleBtn", card, SubButtonColor,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -430f), new Vector2(904f, 96f), "TURN SOUND EFFECTS OFF", 22f, TextMain, out _sfxToggleLabel);
            _sfxToggleBg = toggleBtn.GetComponent<Image>();
            toggleBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                bool wasEnabled = BattleAudioManager.Instance != null && BattleAudioManager.Instance.SfxEnabled;
                BattleAudioManager.Instance?.ToggleSfx();
                if (!wasEnabled)
                {
                    BattleAudioManager.Instance?.PlayButtonClick();
                }
            });
        }

        private void BuildFooterButtons(RectTransform window)
        {
            var muteAllBtn = CreateButton("MuteAllAudioBtn", window, Red,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 24f), new Vector2(470f, 96f), "MUTE ALL AUDIO", 21f, TextMain, out _muteAllLabel);
            _muteAllBg = muteAllBtn.GetComponent<Image>();
            muteAllBtn.onClick.AddListener(() =>
            {
                HapticFeedbackManager.PlayLightTap();
                if (BattleAudioManager.Instance == null) return;
                bool shouldEnable = BattleAudioManager.Instance.IsMuted;
                BattleAudioManager.Instance.SetAllAudioEnabled(shouldEnable);
                if (shouldEnable)
                {
                    BattleAudioManager.Instance.PlayButtonClick();
                }
            });

            var resetBtn = CreateButton("ResetAllDefaultsBtn", window, Cyan,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-28f, 24f), new Vector2(470f, 96f), "RESET ALL DEFAULTS", 21f, DarkText, out _);
            resetBtn.onClick.AddListener(() =>
            {
                BattleAudioManager.Instance?.ResetToDefaults();
                UITypography.ResetToDefault();
                UIAccessibility.ResetToDefault();
                HapticFeedbackManager.ResetToDefault();
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.PlayButtonClick();
            });
        }

        private static RectTransform CreateCard(string name, RectTransform parent, float height)
        {
            var card = CreateImage(name, parent, CardColor).rectTransform;
            var layout = card.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            return card;
        }

        private static Slider CreateVolumeSlider(string name, RectTransform parent, Vector2 anchoredPos, Color fillColor)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            root.transform.SetParent(parent, false);
            var rootRt = (RectTransform)root.transform;
            Place(rootRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), anchoredPos, new Vector2(904f, 64f));

            var bg = CreateImage("Background", rootRt, TrackColor);
            Place(bg.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 28f));

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.layer = LayerMask.NameToLayer("UI");
            fillArea.transform.SetParent(rootRt, false);
            var fillAreaRt = (RectTransform)fillArea.transform;
            Stretch(fillAreaRt, 0f, 0f, 12f, 12f);

            var fill = CreateImage("Fill", fillAreaRt, fillColor);
            Stretch(fill.rectTransform);

            var handleSlideArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleSlideArea.layer = LayerMask.NameToLayer("UI");
            handleSlideArea.transform.SetParent(rootRt, false);
            var handleAreaRt = (RectTransform)handleSlideArea.transform;
            Stretch(handleAreaRt, 18f, 18f, 0f, 0f);

            var handle = CreateImage("Handle", handleAreaRt, TextMain);
            handle.rectTransform.sizeDelta = new Vector2(44f, 60f);

            var slider = root.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            return slider;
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
