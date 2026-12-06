using System;
using KnowledgeWarrior.Progress;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Full-screen Registration -> Login -> Forgot Password (Email OTP) authentication gate.
    ///
    /// Flow:
    ///   1. Every new user starts on the Registration Page (Unique Username + Real Email + Password).
    ///   2. After successful registration in PostgreSQL, automatically proceeds to the Login Page.
    ///   3. On the Login Page, authenticates Username + Password against the database record.
    ///   4. Forgot Password sends a 6-digit OTP to their email, verifies the OTP, and updates the password.
    /// </summary>
    public class AuthGateModal : MonoBehaviour
    {
        public enum AuthPage { Register, Login, ForgotPassword }

        private static readonly Color BackdropColor = new(0.03f, 0.04f, 0.11f, 1f);
        private static readonly Color PanelColor = new(0.05f, 0.07f, 0.18f, 1f);
        private static readonly Color InputBgColor = new(0.03f, 0.04f, 0.12f, 0.98f);
        private static readonly Color BorderColor = new(0.30f, 0.88f, 1f, 0.42f);
        private static readonly Color Cyan = new(0.30f, 0.88f, 1f, 1f);
        private static readonly Color Violet = new(0.61f, 0.42f, 1f, 1f);
        private static readonly Color Gold = new(1f, 0.82f, 0.30f, 1f);
        private static readonly Color Green = new(0.24f, 0.90f, 0.63f, 1f);
        private static readonly Color Red = new(1f, 0.36f, 0.48f, 1f);
        private static readonly Color TextMain = new(0.93f, 0.95f, 1f, 1f);
        private static readonly Color TextSoft = new(0.75f, 0.80f, 0.96f, 1f);
        private static readonly Color TextMuted = new(0.55f, 0.61f, 0.82f, 1f);
        private static readonly Color DarkText = new(0.05f, 0.07f, 0.19f, 1f);

        private CanvasGroup _modalGroup;
        private TMP_Text _headerSubtitle;
        private TMP_Text _feedbackText;

        // Tab buttons
        private Image _regTabBg;
        private TMP_Text _regTabLabel;
        private Image _loginTabBg;
        private TMP_Text _loginTabLabel;

        // Page roots
        private GameObject _registerPageRoot;
        private GameObject _loginPageRoot;
        private GameObject _forgotPageRoot;

        // Register inputs
        private TMP_InputField _regUsernameInput;
        private TMP_InputField _regEmailInput;
        private TMP_InputField _regPasswordInput;

        // Login inputs
        private TMP_InputField _loginUsernameInput;
        private TMP_InputField _loginPasswordInput;

        // Forgot Password (Email OTP) inputs
        private TMP_InputField _forgotEmailInput;
        private TMP_InputField _forgotOtpInput;
        private TMP_InputField _forgotNewPasswordInput;
        private Button _openInboxPreviewBtn;
        private TMP_InputField _serverUrlInput;

        // Action buttons with server loading states
        private Button _regSubmitBtn;
        private TMP_Text _regSubmitLabel;
        private Button _loginSubmitBtn;
        private TMP_Text _loginSubmitLabel;
        private Button _sendOtpBtn;
        private TMP_Text _sendOtpLabel;
        private Button _verifyOtpBtn;
        private TMP_Text _verifyOtpLabel;
        private Button _savePassBtn;
        private TMP_Text _savePassLabel;

        private Action _onLoginSuccess;

        public static AuthGateModal EnsureOnCanvas(Canvas canvas, Action onLoginSuccess)
        {
            var existing = canvas.GetComponentInChildren<AuthGateModal>(true);
            if (existing != null)
            {
                existing._onLoginSuccess = onLoginSuccess;
                return existing;
            }

            var go = new GameObject("AuthGateModal", typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(canvas.transform, false);
            var modal = go.AddComponent<AuthGateModal>();
            modal._onLoginSuccess = onLoginSuccess;
            modal.BuildRuntimeUI();
            return modal;
        }

        public void Show(AuthPage initialPage = AuthPage.Register, string statusMessage = null)
        {
            if (_modalGroup == null) BuildRuntimeUI();
            if (_serverUrlInput != null)
            {
                _serverUrlInput.text = SyncManager.Instance != null
                    ? SyncManager.Instance.EffectiveApiBaseUrl
                    : SyncManager.ResolveApiBaseUrl();
            }
            transform.SetAsLastSibling();
            ModalFx.Present(_modalGroup, true);
            if (_loginUsernameInput != null &&
                string.IsNullOrWhiteSpace(_loginUsernameInput.text) &&
                AuthManager.Instance != null &&
                !string.IsNullOrWhiteSpace(AuthManager.Instance.AuthenticatedUsername))
            {
                _loginUsernameInput.text = AuthManager.Instance.AuthenticatedUsername;
            }
            SwitchPage(initialPage, clearFeedback: string.IsNullOrWhiteSpace(statusMessage));
            if (!string.IsNullOrWhiteSpace(statusMessage) && _feedbackText != null)
            {
                _feedbackText.color = Gold;
                _feedbackText.text = statusMessage;
            }
        }

        private void OnEnable()
        {
            SyncManager.OnApiBaseUrlChanged += HandleApiBaseUrlChanged;
        }

        private void OnDisable()
        {
            SyncManager.OnApiBaseUrlChanged -= HandleApiBaseUrlChanged;
        }

        private void HandleApiBaseUrlChanged(string updatedUrl)
        {
            if (_serverUrlInput != null && !string.IsNullOrWhiteSpace(updatedUrl))
            {
                _serverUrlInput.SetTextWithoutNotify(updatedUrl);
            }
        }

        public void Hide()
        {
            if (_modalGroup == null) return;
            ModalFx.Present(_modalGroup, false);
        }

        public void SwitchPage(AuthPage page, bool clearFeedback = true)
        {
            if (clearFeedback && _feedbackText != null)
            {
                _feedbackText.text = string.Empty;
            }

            _registerPageRoot.SetActive(page == AuthPage.Register);
            _loginPageRoot.SetActive(page == AuthPage.Login);
            _forgotPageRoot.SetActive(page == AuthPage.ForgotPassword);

            if (_regTabBg != null && _loginTabBg != null)
            {
                bool isReg = page == AuthPage.Register;
                bool isLogin = page == AuthPage.Login;
                _regTabBg.color = isReg ? Cyan : InputBgColor;
                _regTabLabel.color = isReg ? DarkText : TextSoft;
                _loginTabBg.color = isLogin ? Cyan : InputBgColor;
                _loginTabLabel.color = isLogin ? DarkText : TextSoft;
            }

            switch (page)
            {
                case AuthPage.Register:
                    _headerSubtitle.text = "Create your warrior account with a unique username and a Gmail address for password recovery.";
                    break;
                case AuthPage.Login:
                    _headerSubtitle.text = "Sign in with your registered username and password.";
                    break;
                case AuthPage.ForgotPassword:
                    _headerSubtitle.text = "Receive a 6-digit code by email, then choose a new password.";
                    break;
            }
        }

        private void OnRegisterSubmit()
        {
            ApplyServerUrlIfEdited();
            if (AuthManager.Instance == null || AuthManager.Instance.IsBusy) return;

            string user = _regUsernameInput.text;
            string email = _regEmailInput.text;
            string pass = _regPasswordInput.text;

            SetFeedback("Creating your warrior account...", TextSoft);
            UIButtonBusy.SetBusy(_regSubmitBtn, _regSubmitLabel, true, "CREATING ACCOUNT...");

            AuthManager.Instance.Register(user, email, pass, (success, msg) =>
            {
                UIButtonBusy.SetBusy(_regSubmitBtn, _regSubmitLabel, false, idleTextOverride: "CREATE ACCOUNT");
                if (!success)
                {
                    SetFeedback(msg, Red);
                    return;
                }

                // Proceed directly to the Login Page after successful registration!
                _loginUsernameInput.text = user.Trim();
                _loginPasswordInput.text = string.Empty;
                _regPasswordInput.text = string.Empty;
                SwitchPage(AuthPage.Login, clearFeedback: false);
                SetFeedback(msg, Green);
            });
        }

        private void OnRegUsernameEdited(string rawUsername)
        {
            if (string.IsNullOrWhiteSpace(rawUsername) || AuthManager.Instance == null || AuthManager.Instance.IsBusy)
            {
                return;
            }

            ApplyServerUrlIfEdited();
            AuthManager.Instance.CheckUsernameAvailability(rawUsername, (available, message) =>
            {
                if (_registerPageRoot != null && _registerPageRoot.activeSelf && !string.IsNullOrWhiteSpace(message))
                {
                    SetFeedback(message, available ? Green : Red);
                }
            });
        }

        private void OnRegEmailEdited(string rawEmail)
        {
            if (string.IsNullOrWhiteSpace(rawEmail)) return;
            if (!AuthManager.ValidateGmailAddress(rawEmail, forForgotPassword: false, out _, out string err))
            {
                SetFeedback(err, Red);
                return;
            }

            if (AuthManager.Instance == null || AuthManager.Instance.IsBusy)
            {
                return;
            }

            ApplyServerUrlIfEdited();
            AuthManager.Instance.CheckEmailAvailability(rawEmail, (available, message) =>
            {
                if (_registerPageRoot != null && _registerPageRoot.activeSelf && !string.IsNullOrWhiteSpace(message))
                {
                    SetFeedback(message, available ? Green : Red);
                }
            });
        }

        private void OnLoginSubmit()
        {
            ApplyServerUrlIfEdited();
            if (AuthManager.Instance == null) return;

            string user = _loginUsernameInput.text;
            string pass = _loginPasswordInput.text;

            SetFeedback("Signing in to your account...", TextSoft);
            UIButtonBusy.SetBusy(_loginSubmitBtn, _loginSubmitLabel, true, "SIGNING IN...");

            AuthManager.Instance.Login(user, pass, (success, msg) =>
            {
                UIButtonBusy.SetBusy(_loginSubmitBtn, _loginSubmitLabel, false, idleTextOverride: "SIGN IN");
                if (!success)
                {
                    SetFeedback(msg, Red);
                    return;
                }

                _loginPasswordInput.text = string.Empty;
                SetFeedback(msg, Green);
                Hide();
                _onLoginSuccess?.Invoke();
            });
        }

        private void OnSendOtpClicked()
        {
            ApplyServerUrlIfEdited();
            if (AuthManager.Instance == null || AuthManager.Instance.IsBusy) return;
            string email = _forgotEmailInput.text;
            if (_openInboxPreviewBtn != null) _openInboxPreviewBtn.gameObject.SetActive(false);

            SetFeedback("Sending 6-digit verification OTP to your email...", TextSoft);
            UIButtonBusy.SetBusy(_sendOtpBtn, _sendOtpLabel, true, "SENDING CODE...");
            AuthManager.Instance.RequestPasswordResetOtp(email, (success, msg) =>
            {
                UIButtonBusy.SetBusy(_sendOtpBtn, _sendOtpLabel, false, idleTextOverride: "SEND OTP CODE");
                SetFeedback(msg, success ? Gold : Red);
                if (success &&
                    SyncManager.IsLocalDevelopmentEnvironment &&
                    _openInboxPreviewBtn != null &&
                    !string.IsNullOrWhiteSpace(AuthManager.Instance.LastOtpPreviewUrl))
                {
                    _openInboxPreviewBtn.gameObject.SetActive(true);
                }
            });
        }

        private void OnVerifyOtpOnlyClicked()
        {
            ApplyServerUrlIfEdited();
            if (AuthManager.Instance == null || AuthManager.Instance.IsBusy) return;
            SetFeedback("Verifying 6-digit OTP code...", TextSoft);
            UIButtonBusy.SetBusy(_verifyOtpBtn, _verifyOtpLabel, true, "VERIFYING...");
            AuthManager.Instance.VerifyPasswordResetOtp(_forgotEmailInput.text, _forgotOtpInput.text, (success, msg) =>
            {
                UIButtonBusy.SetBusy(_verifyOtpBtn, _verifyOtpLabel, false, idleTextOverride: "VERIFY CODE");
                SetFeedback(msg, success ? Green : Red);
            });
        }

        private void OnResetPasswordSubmit()
        {
            ApplyServerUrlIfEdited();
            if (AuthManager.Instance == null || AuthManager.Instance.IsBusy) return;
            string email = _forgotEmailInput.text;
            string otp = _forgotOtpInput.text;
            string newPass = _forgotNewPasswordInput.text;

            SetFeedback("Verifying OTP and updating your password...", TextSoft);
            UIButtonBusy.SetBusy(_savePassBtn, _savePassLabel, true, "UPDATING PASSWORD...");
            AuthManager.Instance.ResetPasswordWithOtp(email, otp, newPass, (success, msg, resolvedUsername) =>
            {
                UIButtonBusy.SetBusy(_savePassBtn, _savePassLabel, false, idleTextOverride: "CHANGE PASSWORD");
                if (!success)
                {
                    SetFeedback(msg, Red);
                    return;
                }

                if (!string.IsNullOrWhiteSpace(resolvedUsername))
                {
                    _loginUsernameInput.text = resolvedUsername;
                }
                _loginPasswordInput.text = string.Empty;
                _forgotOtpInput.text = string.Empty;
                _forgotNewPasswordInput.text = string.Empty;
                if (_openInboxPreviewBtn != null) _openInboxPreviewBtn.gameObject.SetActive(false);

                SwitchPage(AuthPage.Login, clearFeedback: false);
                SetFeedback(msg, Green);
            });
        }

        private void ApplyServerUrlIfEdited()
        {
            if (_serverUrlInput != null && !string.IsNullOrWhiteSpace(_serverUrlInput.text))
            {
                SyncManager.SetCustomApiBaseUrl(_serverUrlInput.text);
            }
        }

        private void SetFeedback(string message, Color color)
        {
            if (_feedbackText == null) return;
            _feedbackText.color = color;
            _feedbackText.text = message;
        }

        private void BuildRuntimeUI()
        {
            var rt = (RectTransform)transform;
            Stretch(rt);

            var backdrop = CreateImage("Backdrop", rt, BackdropColor);
            Stretch(backdrop.rectTransform);
            _modalGroup = backdrop.gameObject.AddComponent<CanvasGroup>();

            bool showDevBar = SyncManager.IsLocalDevelopmentEnvironment;
            float cardBottom = showDevBar ? 190f : 40f;

            var cardBorder = CreateImage("AuthCardBorder", backdrop.rectTransform, BorderColor);
            Stretch(cardBorder.rectTransform, 28, 28, 70, cardBottom);

            var card = CreateImage("AuthCardFill", cardBorder.rectTransform, PanelColor).rectTransform;
            Stretch(card, 2, 2, 2, 2);
            UIDecorator.DecoratePanel(card, Cyan, 32f, 0.10f);

            var content = CreateScrollContent(card);

            BuildBrandHeader(content);
            BuildTabRow(content);

            _feedbackText = CreateText("FeedbackText", content, string.Empty, FeedbackSize, Green, TextAlignmentOptions.Center, true, true);
            SetMinHeight(_feedbackText.gameObject, 72f);

            BuildRegisterPage(content);
            BuildLoginPage(content);
            BuildForgotPage(content);

            if (showDevBar) BuildDevServerBar(backdrop.rectTransform);

            ModalFx.Dress(_modalGroup, UIPalette.Cyan);
            SwitchPage(AuthPage.Register);
            _modalGroup.alpha = 0f;
            _modalGroup.interactable = false;
            _modalGroup.blocksRaycasts = false;
        }

        private const float TitleSize = 36f;
        private const float SubtitleSize = 22f;
        private const float FeedbackSize = 21f;
        private const float LabelSize = 18f;
        private const float InputSize = 23f;
        private const float ButtonSize = 24f;
        private const float InputHeight = 100f;
        private const float ButtonHeight = 112f;

        private void BuildBrandHeader(RectTransform content)
        {
            var logoHost = CreateContainer("LogoHost", content);
            SetMinHeight(logoHost.gameObject, 170f);
            var logoFrame = CreateImage("BrandLogoFrame", logoHost, new Color(Gold.r, Gold.g, Gold.b, 0.65f));
            Place(logoFrame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150));
            var logoImg = CreateImage("BrandLogo", logoFrame.rectTransform, Color.white);
            Stretch(logoImg.rectTransform, 3, 3, 3, 3);
            logoImg.sprite = UISprites.BrandLogo;
            logoImg.preserveAspect = true;

            CreateText("BrandTitle", content, "KNOWLEDGE WARRIOR", TitleSize, Gold, TextAlignmentOptions.Center, true);
            _headerSubtitle = CreateText("HeaderSubtitle", content, string.Empty, SubtitleSize, TextSoft, TextAlignmentOptions.Center, false);
            SetMinHeight(_headerSubtitle.gameObject, 96f);
        }

        private void BuildTabRow(RectTransform content)
        {
            var row = CreateRow("TabRow", content, 14f);
            SetMinHeight(row.gameObject, 88f);

            var regTabBtn = CreateButton("TabRegister", row, Cyan, "REGISTER", ButtonSize, DarkText, 88f, out _regTabLabel);
            _regTabBg = regTabBtn.GetComponent<Image>();
            regTabBtn.onClick.AddListener(() => SwitchPage(AuthPage.Register));

            var loginTabBtn = CreateButton("TabLogin", row, InputBgColor, "LOGIN", ButtonSize, TextSoft, 88f, out _loginTabLabel);
            _loginTabBg = loginTabBtn.GetComponent<Image>();
            loginTabBtn.onClick.AddListener(() => SwitchPage(AuthPage.Login));
        }

        private void BuildRegisterPage(RectTransform content)
        {
            var page = CreateColumn("RegisterPage", content, 12f);
            _registerPageRoot = page.gameObject;

            CreateLabel(page, "USERNAME (MUST BE UNIQUE)");
            _regUsernameInput = CreateInputField("RegUsername", page, "Enter a unique username", TMP_InputField.ContentType.Standard);
            _regUsernameInput.characterLimit = 30;
            _regUsernameInput.onEndEdit.AddListener(OnRegUsernameEdited);

            CreateLabel(page, "GMAIL ADDRESS (USED FOR PASSWORD RESET)");
            _regEmailInput = CreateInputField("RegEmail", page, "Enter your valid Gmail address", TMP_InputField.ContentType.EmailAddress);
            _regEmailInput.onEndEdit.AddListener(OnRegEmailEdited);

            CreateLabel(page, "PASSWORD (AT LEAST 6 CHARACTERS)");
            _regPasswordInput = CreatePasswordField("RegPassword", page, "Create a strong password");

            AddSpacer(page, 8f);
            _regSubmitBtn = CreateButton("RegisterSubmitBtn", page, Cyan, "CREATE ACCOUNT", ButtonSize, DarkText, ButtonHeight, out _regSubmitLabel);
            _regSubmitBtn.onClick.AddListener(OnRegisterSubmit);

            var haveAccount = CreateButton("HaveAccountBtn", page, Color.clear, "ALREADY HAVE AN ACCOUNT? LOGIN", LabelSize, Cyan, 80f, out _);
            haveAccount.onClick.AddListener(() => SwitchPage(AuthPage.Login));
        }

        private void BuildLoginPage(RectTransform content)
        {
            var page = CreateColumn("LoginPage", content, 12f);
            _loginPageRoot = page.gameObject;

            CreateLabel(page, "USERNAME");
            _loginUsernameInput = CreateInputField("LoginUsername", page, "Enter your registered username", TMP_InputField.ContentType.Standard);

            CreateLabel(page, "PASSWORD");
            _loginPasswordInput = CreatePasswordField("LoginPassword", page, "Enter your password");

            AddSpacer(page, 8f);
            _loginSubmitBtn = CreateButton("LoginSubmitBtn", page, Green, "SIGN IN", ButtonSize, DarkText, ButtonHeight, out _loginSubmitLabel);
            _loginSubmitBtn.onClick.AddListener(OnLoginSubmit);

            var forgot = CreateButton("ForgotPasswordBtn", page, Color.clear, "FORGOT PASSWORD?", LabelSize, Violet, 80f, out _);
            forgot.onClick.AddListener(() =>
            {
                if (!string.IsNullOrWhiteSpace(_regEmailInput.text) && string.IsNullOrWhiteSpace(_forgotEmailInput.text))
                {
                    _forgotEmailInput.text = _regEmailInput.text;
                }
                SwitchPage(AuthPage.ForgotPassword);
            });

            var needAccount = CreateButton("NeedAccountBtn", page, Color.clear, "NEW WARRIOR? CREATE AN ACCOUNT", LabelSize, Cyan, 80f, out _);
            needAccount.onClick.AddListener(() => SwitchPage(AuthPage.Register));
        }

        private void BuildForgotPage(RectTransform content)
        {
            var page = CreateColumn("ForgotPasswordPage", content, 12f);
            _forgotPageRoot = page.gameObject;

            CreateLabel(page, "STEP 1: REGISTERED GMAIL ADDRESS");
            _forgotEmailInput = CreateInputField("ForgotEmail", page, "Enter your registered Gmail address", TMP_InputField.ContentType.EmailAddress);
            _sendOtpBtn = CreateButton("SendOtpBtn", page, Gold, "SEND OTP CODE", ButtonSize, DarkText, 92f, out _sendOtpLabel);
            _sendOtpBtn.onClick.AddListener(OnSendOtpClicked);

            CreateLabel(page, "STEP 2: 6-DIGIT CODE FROM YOUR EMAIL");
            _forgotOtpInput = CreateInputField("ForgotOtp", page, "Enter the 6-digit code", TMP_InputField.ContentType.IntegerNumber);
            _forgotOtpInput.characterLimit = 6;
            _verifyOtpBtn = CreateButton("VerifyOtpBtn", page, Cyan, "VERIFY CODE", ButtonSize, DarkText, 92f, out _verifyOtpLabel);
            _verifyOtpBtn.onClick.AddListener(OnVerifyOtpOnlyClicked);

            CreateLabel(page, "STEP 3: NEW PASSWORD (DIFFERENT FROM BEFORE)");
            _forgotNewPasswordInput = CreatePasswordField("ForgotNewPass", page, "Enter your new password");

            AddSpacer(page, 8f);
            _savePassBtn = CreateButton("SaveNewPassBtn", page, Green, "CHANGE PASSWORD", ButtonSize, DarkText, ButtonHeight, out _savePassLabel);
            _savePassBtn.onClick.AddListener(OnResetPasswordSubmit);

            if (SyncManager.IsLocalDevelopmentEnvironment)
            {
                _openInboxPreviewBtn = CreateButton("OpenEmailInboxBtn", page, Violet, "OPEN LOCAL TEST INBOX (DEVELOPMENT ONLY)", LabelSize, DarkText, 80f, out _);
                _openInboxPreviewBtn.onClick.AddListener(() =>
                {
                    if (AuthManager.Instance != null && !string.IsNullOrWhiteSpace(AuthManager.Instance.LastOtpPreviewUrl))
                    {
                        Application.OpenURL(AuthManager.Instance.LastOtpPreviewUrl);
                    }
                });
                _openInboxPreviewBtn.gameObject.SetActive(false);
            }

            var back = CreateButton("BackToLoginBtn", page, Color.clear, "BACK TO LOGIN", LabelSize, Cyan, 80f, out _);
            back.onClick.AddListener(() => SwitchPage(AuthPage.Login));
        }

        private void BuildDevServerBar(RectTransform parent)
        {
            var bar = CreateImage("ServerUrlBar", parent, PanelColor).rectTransform;
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.offsetMin = new Vector2(28, 40);
            bar.offsetMax = new Vector2(-28, 170);

            var column = CreateColumn("ServerUrlColumn", bar, 6f);
            Stretch(column, 20, 20, 10, 10);
            CreateText("ServerUrlLabel", column, "API SERVER", LabelSize, TextMuted, TextAlignmentOptions.MidlineLeft, true);
            _serverUrlInput = CreateInputField("ServerUrlInput", column, SyncManager.DefaultLocalApiUrl, TMP_InputField.ContentType.Standard, 76f);
            _serverUrlInput.text = SyncManager.Instance != null
                ? SyncManager.Instance.EffectiveApiBaseUrl
                : SyncManager.ResolveApiBaseUrl();
            _serverUrlInput.onEndEdit.AddListener(val => SyncManager.SetCustomApiBaseUrl(val));
        }

        private static RectTransform CreateScrollContent(RectTransform card)
        {
            var scrollGo = new GameObject("AuthScroll", typeof(RectTransform));
            scrollGo.layer = LayerMask.NameToLayer("UI");
            scrollGo.transform.SetParent(card, false);
            Stretch((RectTransform)scrollGo.transform, 0, 0, 0, 0);

            var viewport = CreateImage("Viewport", scrollGo.transform, new Color(0, 0, 0, 0.004f));
            Stretch(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateColumn("Content", viewport.rectTransform, 14f);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(36, 36, 36, 48);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            return content;
        }

        private static RectTransform CreateColumn(string name, Transform parent, float spacing)
        {
            var rt = CreateContainer(name, parent);
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rt;
        }

        private static RectTransform CreateRow(string name, Transform parent, float spacing)
        {
            var rt = CreateContainer(name, parent);
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return rt;
        }

        private static RectTransform CreateContainer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void SetMinHeight(GameObject go, float height)
        {
            if (!go.TryGetComponent<LayoutElement>(out var element))
            {
                element = go.AddComponent<LayoutElement>();
            }
            element.minHeight = height;
            element.preferredHeight = height;
        }

        private static void AddSpacer(Transform parent, float height)
        {
            var spacer = CreateContainer("Spacer", parent);
            SetMinHeight(spacer.gameObject, height);
        }

        private static void CreateLabel(Transform parent, string text)
        {
            var label = CreateText("Label", parent, text, LabelSize, TextMuted, TextAlignmentOptions.BottomLeft, true);
            SetMinHeight(label.gameObject, 44f);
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
            TextAlignmentOptions align, bool bold, bool autoSize = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            UITypography.Bind(t, size, autoSize: autoSize);
            return t;
        }

        private static Button CreateButton(string name, Transform parent, Color bgColor, string label, float fontSize,
            Color textColor, float height, out TMP_Text labelText)
        {
            var img = CreateImage(name, parent, bgColor);
            SetMinHeight(img.gameObject, height);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (bgColor.a > 0.01f) img.gameObject.AddComponent<ButtonFX>();
            else UITapPadding.Expand(img, 8f, 8f);
            labelText = CreateText("Label", img.rectTransform, label, fontSize, textColor, TextAlignmentOptions.Center, true, true);
            Stretch(labelText.rectTransform, 12, 12, 4, 4);
            return btn;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, string placeholder,
            TMP_InputField.ContentType contentType, float height = InputHeight, float rightPadding = 24f)
        {
            var border = CreateImage(name + "Border", parent, BorderColor);
            SetMinHeight(border.gameObject, height);

            var bg = CreateImage(name, border.rectTransform, InputBgColor);
            Stretch(bg.rectTransform, 2, 2, 2, 2);

            var textArea = CreateContainer("TextArea", bg.rectTransform);
            Stretch(textArea, 24, rightPadding, 8, 8);

            var placeholderTxt = CreateText("Placeholder", textArea, placeholder, InputSize, TextMuted, TextAlignmentOptions.MidlineLeft, false);
            Stretch(placeholderTxt.rectTransform);
            placeholderTxt.fontStyle = FontStyles.Italic;
            var inputTxt = CreateText("Text", textArea, string.Empty, InputSize, TextMain, TextAlignmentOptions.MidlineLeft, false);
            Stretch(inputTxt.rectTransform);

            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = textArea;
            input.textComponent = inputTxt;
            input.placeholder = placeholderTxt;
            input.contentType = contentType;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 64;
            return input;
        }

        private static TMP_InputField CreatePasswordField(string name, Transform parent, string placeholder)
        {
            var input = CreateInputField(name, parent, placeholder, TMP_InputField.ContentType.Password, InputHeight, 170f);

            var toggleImg = CreateImage("ShowHideToggle", input.transform, new Color(Cyan.r, Cyan.g, Cyan.b, 0.16f));
            var toggleRt = toggleImg.rectTransform;
            toggleRt.anchorMin = new Vector2(1, 0);
            toggleRt.anchorMax = new Vector2(1, 1);
            toggleRt.pivot = new Vector2(1, 0.5f);
            toggleRt.offsetMin = new Vector2(-150, 10);
            toggleRt.offsetMax = new Vector2(-10, -10);
            var toggleBtn = toggleImg.gameObject.AddComponent<Button>();
            toggleBtn.targetGraphic = toggleImg;
            UITapPadding.Expand(toggleImg, 8f, 8f);
            var toggleLabel = CreateText("Label", toggleRt, "SHOW", LabelSize, Cyan, TextAlignmentOptions.Center, true);
            Stretch(toggleLabel.rectTransform);

            toggleBtn.onClick.AddListener(() =>
            {
                bool hidden = input.contentType == TMP_InputField.ContentType.Password;
                input.contentType = hidden ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
                toggleLabel.text = hidden ? "HIDE" : "SHOW";
                input.ForceLabelUpdate();
            });
            return input;
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt) => Stretch(rt, 0, 0, 0, 0);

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
