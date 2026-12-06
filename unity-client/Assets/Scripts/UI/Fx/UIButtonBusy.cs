using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Controls a loading state for buttons that wait on backend network calls:
    /// disables double-taps, displays a busy label, and pulses alpha smoothly.
    /// </summary>
    public class UIButtonBusy : MonoBehaviour
    {
        private Button _button;
        private TMP_Text _label;
        private CanvasGroup _group;
        private string _idleText;
        private bool _isBusy;
        private float _phase;

        public static void SetBusy(
            Button button,
            TMP_Text label,
            bool busy,
            string busyText = null,
            string idleTextOverride = null)
        {
            if (button == null) return;
            if (!button.TryGetComponent<UIButtonBusy>(out var controller))
            {
                controller = button.gameObject.AddComponent<UIButtonBusy>();
            }
            controller.Apply(button, label, busy, busyText, idleTextOverride);
        }

        private void Apply(Button button, TMP_Text label, bool busy, string busyText, string idleTextOverride)
        {
            _button = button;
            _label = label != null ? label : button.GetComponentInChildren<TMP_Text>(true);
            if (!button.TryGetComponent<CanvasGroup>(out _group))
            {
                _group = button.gameObject.AddComponent<CanvasGroup>();
            }

            if (busy)
            {
                if (!_isBusy && _label != null)
                {
                    _idleText = _label.text;
                }
                _isBusy = true;
                _phase = 0f;
                if (_button != null) _button.interactable = false;
                if (_label != null && !string.IsNullOrWhiteSpace(busyText))
                {
                    _label.text = busyText;
                }
                if (_group != null) _group.alpha = 0.78f;
            }
            else
            {
                _isBusy = false;
                if (_button != null) _button.interactable = true;
                if (_label != null)
                {
                    if (!string.IsNullOrWhiteSpace(idleTextOverride))
                    {
                        _label.text = idleTextOverride;
                    }
                    else if (!string.IsNullOrWhiteSpace(_idleText))
                    {
                        _label.text = _idleText;
                    }
                }
                _idleText = null;
                if (_group != null) _group.alpha = 1f;
            }
        }

        private void OnDisable()
        {
            if (_group != null) _group.alpha = 1f;
        }

        private void Update()
        {
            if (!_isBusy || _group == null) return;
            _phase += Time.unscaledDeltaTime * 4.5f;
            _group.alpha = Mathf.Lerp(0.58f, 0.86f, 0.5f + 0.5f * Mathf.Sin(_phase));
        }
    }
}
