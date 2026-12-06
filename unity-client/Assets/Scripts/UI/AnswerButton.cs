using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>One of the four multiple-choice buttons (A/B/C/D).</summary>
    [RequireComponent(typeof(Button))]
    public class AnswerButton : MonoBehaviour
    {
        public enum VisualState { Normal, Correct, Wrong, Dimmed }

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image letterBadge;
        [SerializeField] private TMP_Text letterText;
        [SerializeField] private TMP_Text label;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Colors")]
        [SerializeField] private Color normalColor = new(0.11f, 0.14f, 0.32f, 0.96f);
        [SerializeField] private Color badgeColor = new(0.30f, 0.88f, 1f, 1f);
        [SerializeField] private Color correctColor = new(0.17f, 0.80f, 0.60f, 1f);
        [SerializeField] private Color wrongColor = new(1f, 0.36f, 0.48f, 1f);

        private int _index;
        private Action<int> _onClick;
        private Coroutine _popRoutine;
        private Image _ring;
        private ShineSweep _shine;
        private Image _statusBadge;
        private TMP_Text _statusLabel;
        private VisualState _currentState = VisualState.Normal;

        public Button Button => button;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            button.onClick.AddListener(() => _onClick?.Invoke(_index));

            var rect = (RectTransform)transform;
            _ring = UIDecorator.AddRing(rect, RingColor(VisualState.Normal));
            _shine = UIDecorator.AddShine(rect, 0.30f, false, 4f, 8f);
            if (letterBadge != null) UIDecorator.AddGloss((RectTransform)letterBadge.transform, 0.35f, 0.18f, 0.55f);
            EnsureStatusBadge();
        }

        private void OnEnable()
        {
            UIAccessibility.OnAccessibilityChanged += RefreshStateColors;
        }

        private void OnDisable()
        {
            UIAccessibility.OnAccessibilityChanged -= RefreshStateColors;
        }

        private void RefreshStateColors()
        {
            if (_currentState is VisualState.Correct or VisualState.Wrong)
            {
                ApplyStateVisuals(_currentState, animate: false);
            }
        }

        private static Color RingColor(VisualState state) => state switch
        {
            VisualState.Correct => UIPalette.WithAlpha(Color.white, 0.9f),
            VisualState.Wrong => UIPalette.WithAlpha(Color.white, 0.9f),
            VisualState.Dimmed => UIPalette.WithAlpha(UIPalette.Cyan, 0.12f),
            _ => UIPalette.WithAlpha(UIPalette.Cyan, 0.45f),
        };

        /// <summary>Applies phone-readable sizing to the letter badge, status badge, and answer label.</summary>
        public void ApplyTypography()
        {
            EnsureStatusBadge();
            if (letterBadge != null)
            {
                var badgeRt = (RectTransform)letterBadge.transform;
                badgeRt.sizeDelta = new Vector2(76f, 76f);
                badgeRt.anchoredPosition = new Vector2(18f, 0f);
            }
            if (letterText != null)
            {
                UITypography.Bind(letterText, 30f, autoSize: false);
            }
            if (label != null)
            {
                var labelRt = (RectTransform)label.transform;
                float rightPad = _statusBadge != null && _statusBadge.gameObject.activeSelf ? -172f : -20f;
                labelRt.offsetMin = new Vector2(112f, 8f);
                labelRt.offsetMax = new Vector2(rightPad, -8f);
                UITypography.Bind(label, 27f, autoSize: true, customDesignMin: 18f);
            }
            if (_statusLabel != null)
            {
                UITypography.Bind(_statusLabel, 18f, autoSize: true);
            }
        }

        private void EnsureStatusBadge()
        {
            if (_statusBadge != null) return;
            var existing = transform.Find("StatusBadge");
            if (existing != null)
            {
                _statusBadge = existing.GetComponent<Image>();
                _statusLabel = existing.GetComponentInChildren<TMP_Text>(true);
                return;
            }

            var go = new GameObject("StatusBadge", typeof(RectTransform));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-16f, 0f);
            rt.sizeDelta = new Vector2(144f, 52f);

            _statusBadge = go.AddComponent<Image>();
            _statusBadge.color = Color.white;
            _statusBadge.raycastTarget = false;

            var lblGo = new GameObject("StatusLabel", typeof(RectTransform));
            lblGo.layer = gameObject.layer;
            lblGo.transform.SetParent(rt, false);
            var lblRt = (RectTransform)lblGo.transform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.pivot = new Vector2(0.5f, 0.5f);
            lblRt.offsetMin = new Vector2(8f, 4f);
            lblRt.offsetMax = new Vector2(-8f, -4f);

            _statusLabel = lblGo.AddComponent<TextMeshProUGUI>();
            _statusLabel.text = string.Empty;
            _statusLabel.alignment = TextAlignmentOptions.Center;
            _statusLabel.fontStyle = FontStyles.Bold;
            _statusLabel.overflowMode = TextOverflowModes.Truncate;
            _statusLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _statusLabel.raycastTarget = false;
            UITypography.Bind(_statusLabel, 18f, autoSize: true);

            go.SetActive(false);
        }

        public void Bind(int index, Action<int> onClick)
        {
            _index = index;
            _onClick = onClick;
        }

        public void SetContent(string letter, string text)
        {
            if (letterText != null) letterText.text = letter;
            if (label != null) label.text = text;
            SetState(VisualState.Normal);
        }

        public void SetInteractable(bool value) => button.interactable = value;

        public void SetState(VisualState state)
        {
            _currentState = state;
            ApplyStateVisuals(state, animate: true);
        }

        private void ApplyStateVisuals(VisualState state, bool animate)
        {
            EnsureStatusBadge();
            Color bg = normalColor, badge = badgeColor;
            float alpha = 1f;
            switch (state)
            {
                case VisualState.Correct:
                    bg = UIAccessibility.CorrectColor;
                    badge = Color.white;
                    break;
                case VisualState.Wrong:
                    bg = UIAccessibility.WrongColor;
                    badge = Color.white;
                    break;
                case VisualState.Dimmed:
                    alpha = 0.45f;
                    break;
            }
            if (background != null) background.color = bg;
            if (letterBadge != null) letterBadge.color = badge;
            if (letterText != null) letterText.color = state is VisualState.Correct or VisualState.Wrong ? bg : new Color(0.05f, 0.07f, 0.18f);
            if (canvasGroup != null) canvasGroup.alpha = alpha;
            if (_ring != null) _ring.color = RingColor(state);

            bool showStatus = state is VisualState.Correct or VisualState.Wrong;
            if (_statusBadge != null)
            {
                _statusBadge.gameObject.SetActive(showStatus);
                if (showStatus)
                {
                    _statusBadge.color = new Color(0.04f, 0.06f, 0.16f, 0.94f);
                    if (_statusLabel != null)
                    {
                        _statusLabel.text = state == VisualState.Correct ? "CORRECT" : "WRONG";
                        _statusLabel.color = state == VisualState.Correct ? Color.white : bg;
                    }
                }
            }
            if (label != null)
            {
                var labelRt = (RectTransform)label.transform;
                labelRt.offsetMin = new Vector2(112f, 8f);
                labelRt.offsetMax = new Vector2(showStatus ? -172f : -20f, -8f);
            }

            if (!animate) return;
            if (state is VisualState.Correct or VisualState.Wrong) Punch();
            if (state == VisualState.Correct)
            {
                _shine?.Trigger();
                UIBurst.Sparks((RectTransform)transform, bg, 16, 560f);
            }
            else if (state == VisualState.Wrong)
            {
                UIMotion.Shake((RectTransform)transform, 20f, 0.42f);
            }
        }

        /// <summary>Staggered pop-in when a new question appears.</summary>
        public void PopIn(float delay)
        {
            if (_popRoutine != null) StopCoroutine(_popRoutine);
            _popRoutine = StartCoroutine(PopRoutine(delay));
        }

        private void Punch()
        {
            if (_popRoutine != null) StopCoroutine(_popRoutine);
            _popRoutine = StartCoroutine(PunchRoutine());
        }

        private IEnumerator PopRoutine(float delay)
        {
            var rt = (RectTransform)transform;
            rt.localScale = Vector3.one * 0.85f;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            yield return new WaitForSecondsRealtime(delay);

            float t = 0f;
            const float duration = 0.22f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, EaseOutBack(k));
                if (canvasGroup != null) canvasGroup.alpha = k;
                yield return null;
            }
            rt.localScale = Vector3.one;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
        }

        private IEnumerator PunchRoutine()
        {
            var rt = (RectTransform)transform;
            float t = 0f;
            const float duration = 0.25f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
