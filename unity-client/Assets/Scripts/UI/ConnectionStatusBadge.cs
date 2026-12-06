using KnowledgeWarrior.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Non-blocking top-right status pill showing live connection state:
    /// ONLINE, SYNCING..., OFFLINE MODE, SIGNAL READY, or OFFLINE.
    /// </summary>
    public class ConnectionStatusBadge : MonoBehaviour
    {
        private static readonly Color PanelColor = new(0.04f, 0.06f, 0.16f, 0.94f);
        private static readonly Color OnlineGreen = new(0.24f, 0.90f, 0.63f, 1f);
        private static readonly Color SyncingGold = new(1f, 0.82f, 0.30f, 1f);
        private static readonly Color OfflineModeOrange = new(1f, 0.62f, 0.28f, 1f);
        private static readonly Color SignalReadyCyan = new(0.30f, 0.88f, 1f, 1f);
        private static readonly Color DisconnectedRed = new(1f, 0.38f, 0.48f, 1f);

        public static ConnectionStatusBadge Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        private Image _borderImage;
        private Image _dotImage;
        private TMP_Text _statusLabel;
        private float _nextRefreshTime;
        private float _pulsePhase;
        private bool _shouldPulse;

        public static ConnectionStatusBadge EnsureOnCanvas(Canvas canvas)
        {
            if (canvas == null) return null;
            Transform safeArea = canvas.transform.Find("SafeArea");
            if (safeArea == null) safeArea = canvas.transform;
            var existing = safeArea.GetComponentInChildren<ConnectionStatusBadge>(true);
            if (existing != null)
            {
                Instance = existing;
                existing.RefreshStatus();
                return existing;
            }

            var go = new GameObject("ConnectionStatusBadge", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(safeArea, false);
            var badge = go.AddComponent<ConnectionStatusBadge>();
            Instance = badge;
            badge.BuildRuntimeUI();
            badge.RefreshStatus();
            return badge;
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
            OfflinePracticeManager.OnOfflinePracticeModeChanged += HandleOfflineModeChanged;
            if (SyncManager.Instance != null)
            {
                SyncManager.Instance.OnOnlineAvailabilityChanged += HandleOnlineAvailabilityChanged;
                SyncManager.Instance.OnOnlineSignalRestored += RefreshStatus;
                SyncManager.Instance.OnSyncStarted += RefreshStatus;
                SyncManager.Instance.OnSyncFinished += HandleSyncFinished;
            }
            RefreshStatus();
        }

        private void OnDisable()
        {
            OfflinePracticeManager.OnOfflinePracticeModeChanged -= HandleOfflineModeChanged;
            if (SyncManager.Instance != null)
            {
                SyncManager.Instance.OnOnlineAvailabilityChanged -= HandleOnlineAvailabilityChanged;
                SyncManager.Instance.OnOnlineSignalRestored -= RefreshStatus;
                SyncManager.Instance.OnSyncStarted -= RefreshStatus;
                SyncManager.Instance.OnSyncFinished -= HandleSyncFinished;
            }
        }

        private void HandleOfflineModeChanged(bool _) => RefreshStatus();
        private void HandleOnlineAvailabilityChanged(bool _, string __) => RefreshStatus();
        private void HandleSyncFinished(bool _) => RefreshStatus();

        private void Update()
        {
            if (Time.unscaledTime >= _nextRefreshTime)
            {
                _nextRefreshTime = Time.unscaledTime + 0.25f;
                RefreshStatus();
            }

            if (_shouldPulse && _dotImage != null)
            {
                _pulsePhase += Time.unscaledDeltaTime * 5f;
                var c = _dotImage.color;
                c.a = Mathf.Lerp(0.35f, 1f, 0.5f + 0.5f * Mathf.Sin(_pulsePhase));
                _dotImage.color = c;
            }
        }

        public void RefreshStatus()
        {
            if (_statusLabel == null || _dotImage == null || _borderImage == null) return;

            var sync = SyncManager.Instance;
            var auth = AuthManager.Instance;
            bool isOfflinePractice = OfflinePracticeManager.IsOfflinePracticeMode;

            Color stateColor;
            string stateText;
            _shouldPulse = false;

            if (isOfflinePractice)
            {
                bool signalReady = sync != null && sync.IsServerConnected;
                if (signalReady)
                {
                    stateColor = SignalReadyCyan;
                    stateText = "SIGNAL READY";
                    _shouldPulse = true;
                }
                else
                {
                    stateColor = OfflineModeOrange;
                    stateText = "OFFLINE MODE";
                }
            }
            else if ((sync != null && sync.IsSyncing) || (auth != null && auth.IsBusy))
            {
                stateColor = SyncingGold;
                stateText = "SYNCING...";
                _shouldPulse = true;
            }
            else if (sync != null && sync.IsOnline && sync.IsServerConnected)
            {
                stateColor = OnlineGreen;
                stateText = "ONLINE";
            }
            else if (sync != null && sync.IsOnline)
            {
                stateColor = SyncingGold;
                stateText = "CONNECTING";
                _shouldPulse = true;
            }
            else
            {
                stateColor = DisconnectedRed;
                stateText = "OFFLINE";
            }

            _statusLabel.text = stateText;
            _statusLabel.color = stateColor;
            _borderImage.color = new Color(stateColor.r, stateColor.g, stateColor.b, 0.50f);
            if (!_shouldPulse)
            {
                _dotImage.color = stateColor;
            }
            else
            {
                _dotImage.color = new Color(stateColor.r, stateColor.g, stateColor.b, _dotImage.color.a);
            }
        }

        private void BuildRuntimeUI()
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-20f, -12f);
            rt.sizeDelta = new Vector2(260f, 62f);

            _borderImage = gameObject.AddComponent<Image>();
            _borderImage.color = new Color(OnlineGreen.r, OnlineGreen.g, OnlineGreen.b, 0.50f);
            _borderImage.raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.layer = LayerMask.NameToLayer("UI");
            fillGo.transform.SetParent(rt, false);
            var fillRt = (RectTransform)fillGo.transform;
            Stretch(fillRt, 2f, 2f, 2f, 2f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = PanelColor;
            fillImg.raycastTarget = false;

            var dotGo = new GameObject("StatusDot", typeof(RectTransform));
            dotGo.layer = LayerMask.NameToLayer("UI");
            dotGo.transform.SetParent(fillRt, false);
            var dotRt = (RectTransform)dotGo.transform;
            dotRt.anchorMin = new Vector2(0f, 0.5f);
            dotRt.anchorMax = new Vector2(0f, 0.5f);
            dotRt.pivot = new Vector2(0f, 0.5f);
            dotRt.anchoredPosition = new Vector2(14f, 0f);
            dotRt.sizeDelta = new Vector2(18f, 18f);
            _dotImage = dotGo.AddComponent<Image>();
            _dotImage.sprite = UISprites.Radial;
            _dotImage.color = OnlineGreen;
            _dotImage.raycastTarget = false;

            var labelGo = new GameObject("StatusLabel", typeof(RectTransform));
            labelGo.layer = LayerMask.NameToLayer("UI");
            labelGo.transform.SetParent(fillRt, false);
            var labelRt = (RectTransform)labelGo.transform;
            Stretch(labelRt, 40f, 12f, 4f, 4f);

            _statusLabel = labelGo.AddComponent<TextMeshProUGUI>();
            _statusLabel.text = "ONLINE";
            _statusLabel.color = OnlineGreen;
            _statusLabel.alignment = TextAlignmentOptions.MidlineLeft;
            _statusLabel.fontStyle = FontStyles.Bold;
            _statusLabel.overflowMode = TextOverflowModes.Truncate;
            _statusLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _statusLabel.raycastTarget = false;
            UITypography.Bind(_statusLabel, 17f, autoSize: true);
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
