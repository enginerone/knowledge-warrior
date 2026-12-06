using TMPro;
using UnityEngine;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Keeps an individual TMP_Text component synchronized with <see cref="UITypography.CurrentMode"/>
    /// whenever the user toggles between Normal and Large text in Settings.
    /// </summary>
    public class UITextScaler : MonoBehaviour
    {
        private TMP_Text _text;
        private float _designSize = 20f;
        private bool _autoSize = true;
        private float _customDesignMin = -1f;
        private bool _configured;

        public void Configure(TMP_Text text, float designSize, bool autoSize = true, float customDesignMin = -1f)
        {
            _text = text;
            _designSize = designSize;
            _autoSize = autoSize;
            _customDesignMin = customDesignMin;
            _configured = true;
            Apply();
        }

        private void OnEnable()
        {
            UITypography.OnTextSizeChanged += Apply;
            if (_configured) Apply();
        }

        private void OnDisable()
        {
            UITypography.OnTextSizeChanged -= Apply;
        }

        public void Apply()
        {
            if (!_configured) return;
            if (_text == null) _text = GetComponent<TMP_Text>();
            if (_text == null) return;

            float scaledMax = UITypography.Size(_designSize);
            _text.fontSize = scaledMax;
            _text.enableAutoSizing = _autoSize;
            if (_autoSize)
            {
                _text.fontSizeMax = scaledMax;
                _text.fontSizeMin = _customDesignMin > 0f
                    ? Mathf.Min(scaledMax, Mathf.Max(18f, Mathf.Round(_customDesignMin * UITypography.Scale)))
                    : UITypography.AutoMin(scaledMax);
            }
        }
    }
}
