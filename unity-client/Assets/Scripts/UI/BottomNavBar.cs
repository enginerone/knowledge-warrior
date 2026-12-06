using System;
using KnowledgeWarrior.Audio;
using KnowledgeWarrior.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Persistent thumb-reachable bottom navigation bar inside SafeArea with three
    /// equal-width tabs: Subject Lobbies, Leaderboard (or Rank), and Settings.
    /// </summary>
    public class BottomNavBar : MonoBehaviour
    {
        private static readonly Color BorderColor = new(0.30f, 0.88f, 1f, 0.42f);
        private static readonly Color PanelColor = new(0.04f, 0.06f, 0.16f, 0.96f);
        private static readonly Color TabFillColor = new(0.08f, 0.11f, 0.26f, 0.96f);
        private static readonly Color Gold = new(1f, 0.82f, 0.30f, 1f);
        private static readonly Color Cyan = new(0.30f, 0.88f, 1f, 1f);
        private static readonly Color Violet = new(0.68f, 0.50f, 1f, 1f);

        public static BottomNavBar Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private Action _onLobbiesClicked;
        private Action _onLeaderboardClicked;
        private Action _onSettingsClicked;
        private TMP_Text _leaderboardLabel;

        public static BottomNavBar EnsureOnCanvas(
            Canvas canvas,
            Action onLobbiesClicked,
            Action onLeaderboardClicked,
            Action onSettingsClicked)
        {
            if (canvas == null) return null;
            Transform safeArea = canvas.transform.Find("SafeArea");
            if (safeArea == null) safeArea = canvas.transform;
            var existing = safeArea.GetComponentInChildren<BottomNavBar>(true);
            if (existing != null)
            {
                Instance = existing;
                existing.BindCallbacks(onLobbiesClicked, onLeaderboardClicked, onSettingsClicked);
                existing.RefreshRank();
                return existing;
            }

            var go = new GameObject("BottomNavBar", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(safeArea, false);
            var bar = go.AddComponent<BottomNavBar>();
            Instance = bar;
            bar.BindCallbacks(onLobbiesClicked, onLeaderboardClicked, onSettingsClicked);
            bar.BuildRuntimeUI();
            bar.RefreshRank();
            return bar;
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
            if (SyncManager.Instance != null) SyncManager.Instance.OnSyncFinished += HandleSyncFinished;
            if (AuthManager.Instance != null) AuthManager.Instance.OnAuthStateChanged += RefreshRank;
        }

        private void OnDisable()
        {
            if (SyncManager.Instance != null) SyncManager.Instance.OnSyncFinished -= HandleSyncFinished;
            if (AuthManager.Instance != null) AuthManager.Instance.OnAuthStateChanged -= RefreshRank;
        }

        private void HandleSyncFinished(bool _) => RefreshRank();

        public void BindCallbacks(Action onLobbiesClicked, Action onLeaderboardClicked, Action onSettingsClicked)
        {
            _onLobbiesClicked = onLobbiesClicked;
            _onLeaderboardClicked = onLeaderboardClicked;
            _onSettingsClicked = onSettingsClicked;
        }

        public void RefreshRank()
        {
            if (_leaderboardLabel == null) return;
            int rank = ProgressManager.Current.globalRank;
            _leaderboardLabel.text = rank > 0 ? $"RANK #{rank}" : "LEADERBOARD";
        }

        private void BuildRuntimeUI()
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(20f, PortraitLayoutController.BottomNavBarBottom);
            rt.offsetMax = new Vector2(-20f, PortraitLayoutController.BottomNavBarBottom + PortraitLayoutController.BottomNavBarHeight);

            var borderImg = gameObject.AddComponent<Image>();
            borderImg.color = BorderColor;
            borderImg.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.layer = LayerMask.NameToLayer("UI");
            fillGo.transform.SetParent(rt, false);
            var fillRt = (RectTransform)fillGo.transform;
            Stretch(fillRt, 2f, 2f, 2f, 2f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = PanelColor;
            UIDecorator.DecoratePanel(fillRt, Cyan, 18f, 0.08f);

            var rowGo = new GameObject("Tabs", typeof(RectTransform));
            rowGo.layer = LayerMask.NameToLayer("UI");
            rowGo.transform.SetParent(fillRt, false);
            var rowRt = (RectTransform)rowGo.transform;
            Stretch(rowRt);

            var layout = rowGo.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            CreateNavButton("NavLobbiesBtn", rowRt, "SUBJECT LOBBIES", Gold, () =>
            {
                HapticFeedbackManager.PlayLightTap();
                _onLobbiesClicked?.Invoke();
            });

            _leaderboardLabel = CreateNavButton("NavLeaderboardBtn", rowRt, "LEADERBOARD", Cyan, () =>
            {
                HapticFeedbackManager.PlayLightTap();
                BattleAudioManager.Instance?.PlayButtonClick();
                _onLeaderboardClicked?.Invoke();
            });

            CreateNavButton("NavSettingsBtn", rowRt, "SETTINGS", Violet, () =>
            {
                HapticFeedbackManager.PlayLightTap();
                _onSettingsClicked?.Invoke();
            });
        }

        private static TMP_Text CreateNavButton(string name, Transform parent, string labelText, Color accent, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = TabFillColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            go.AddComponent<ButtonFX>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.layer = LayerMask.NameToLayer("UI");
            textGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)textGo.transform, 10f, 10f, 4f, 4f);

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text = labelText;
            tmp.color = accent;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            UITypography.Bind(tmp, 19f, autoSize: true);
            return tmp;
        }

        private static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
