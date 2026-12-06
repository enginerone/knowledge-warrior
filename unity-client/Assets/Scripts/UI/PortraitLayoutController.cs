using KnowledgeWarrior.Combat;
using KnowledgeWarrior.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KnowledgeWarrior.UI
{
    /// <summary>
    /// Applies the 1080x1920 Portrait layout to the active camera, side-by-side upper arena fighters,
    /// CanvasScaler, Battle HUD, and 1x4 vertically stacked Answer Deck at runtime so existing scenes
    /// render accurately in Portrait even before regenerating Assets/Scenes/Battle.unity.
    /// </summary>
    public static class PortraitLayoutController
    {
        public const float ArenaGroundY = 1.05f;
        public const float HeroX = -1.45f;
        public const float EnemyX = 1.45f;
        public const float PortraitLungeDistance = 1.65f;
        public const float PortraitOrthoSize = 5.6f;

        public const float TopBarHeight = 70f;
        public const float HudTopOffset = 88f;
        public const float HudWidth = 510f;
        public const float HudHeight = 186f;
        public const float CoinHudTopOffset = 284f;
        public const float CoinHudHeight = 58f;
        public const float BottomNavBarBottom = 12f;
        public const float BottomNavBarHeight = 88f;
        public const float QuestionPanelBottomOffset = 112f;
        public const float QuestionPanelHeight = 920f;
        public const float AnswerCardHeight = 112f;
        public const float AnswerGap = 12f;
        public const float AnswerDeckHeight = 4f * AnswerCardHeight + 3f * AnswerGap;
        public const float QuestionFontMax = 42f;
        public const float QuestionFontMin = 26f;
        public const float ResultCardWidth = 980f;
        public const float ResultCardHeight = 920f;
        public const float BannerHeight = 210f;

        public static void ApplyPortraitArenaAndHud(
            BattleUI ui,
            CombatUnit player,
            CombatUnit enemy,
            GameObject backgroundObject)
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.orientation = ScreenOrientation.Portrait;

            var cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                cam.orthographicSize = PortraitOrthoSize;
                cam.transform.position = new Vector3(0f, 0f, -10f);
            }

            if (backgroundObject != null)
            {
                var fitter = backgroundObject.GetComponent<BackgroundFitter>();
                var sr = backgroundObject.GetComponent<SpriteRenderer>();
                if (fitter != null)
                {
                    bool isPortraitBg = sr != null && sr.sprite != null && sr.sprite.bounds.size.y > sr.sprite.bounds.size.x;
                    fitter.ConfigureGround(
                        isPortraitBg ? ThemeManager.PaintedPortraitGroundRatio : ThemeManager.ProceduralGroundRatio,
                        ArenaGroundY);
                }
            }

            if (player != null)
            {
                player.SetArenaPlacement(new Vector3(HeroX, ArenaGroundY, 0f), PortraitLungeDistance);
            }
            if (enemy != null)
            {
                enemy.SetArenaPlacement(new Vector3(EnemyX, ArenaGroundY, 0f), PortraitLungeDistance);
            }

            if (ui == null) return;

            var canvas = ui.GetComponent<Canvas>();
            var scaler = ui.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            Transform root = canvas != null ? canvas.transform : ui.transform;
            Transform safe = root.Find("SafeArea");
            if (safe != null)
            {
                ApplyTopBarAndFighterHuds(safe);
                ApplyQuestionDeck(safe);
            }

            ApplyBannerAndResult(root);
        }

        private static void ApplyTopBarAndFighterHuds(Transform safe)
        {
            DisableLegacyHudButton(safe, "BiomeSelectHudButton");
            DisableLegacyHudButton(safe, "LeaderboardHudButton");
            DisableLegacyHudButton(safe, "SettingsHudButton");

            if (safe.Find("StagePill") is RectTransform stagePill)
            {
                stagePill.anchorMin = new Vector2(0f, 1f);
                stagePill.anchorMax = new Vector2(1f, 1f);
                stagePill.pivot = new Vector2(0.5f, 1f);
                stagePill.offsetMin = new Vector2(20f, -74f);
                stagePill.offsetMax = new Vector2(-292f, -12f);
                ApplyAutoSize(stagePill.GetComponentInChildren<TMP_Text>(true), 20f);
            }

            if (safe.Find("StreakText") is RectTransform streakRt)
            {
                Place(streakRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -CoinHudTopOffset), new Vector2(460f, CoinHudHeight));
                var streakTxt = streakRt.GetComponent<TMP_Text>();
                if (streakTxt != null) UITypography.Bind(streakTxt, 26f, autoSize: false);
            }

            if (safe.Find("PlayerHUD") is RectTransform playerHud)
            {
                Place(playerHud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(20f, -HudTopOffset), new Vector2(HudWidth, HudHeight));

                Transform fill = playerHud.Find("Fill");
                if (fill == null) fill = playerHud;
                if (fill.Find("Name") is RectTransform pName)
                {
                    Place(pName, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(16f, -12f), new Vector2(296f, 52f));
                    var pNameTxt = pName.GetComponent<TMP_Text>();
                    if (pNameTxt != null) pNameTxt.textWrappingMode = TextWrappingModes.NoWrap;
                    ApplyAutoSize(pNameTxt, 25f);
                }
                if (fill.Find("Level") is RectTransform pLv)
                {
                    Place(pLv, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                        new Vector2(-16f, -12f), new Vector2(176f, 52f));
                    var pLvTxt = pLv.GetComponent<TMP_Text>();
                    if (pLvTxt != null) pLvTxt.textWrappingMode = TextWrappingModes.NoWrap;
                    ApplyAutoSize(pLvTxt, 22f);
                }
                if (fill.Find("HPTrack") is RectTransform hpTrack)
                {
                    hpTrack.anchorMin = new Vector2(0f, 1f);
                    hpTrack.anchorMax = new Vector2(1f, 1f);
                    hpTrack.pivot = new Vector2(0.5f, 1f);
                    hpTrack.offsetMin = new Vector2(16f, -70f - 44f);
                    hpTrack.offsetMax = new Vector2(-16f, -70f);
                    ApplyAutoSize(hpTrack.Find("HPText")?.GetComponent<TMP_Text>(), 17f);
                }
                if (fill.Find("XPTrack") is RectTransform xpTrack)
                {
                    xpTrack.anchorMin = new Vector2(0f, 1f);
                    xpTrack.anchorMax = new Vector2(1f, 1f);
                    xpTrack.pivot = new Vector2(0.5f, 1f);
                    xpTrack.offsetMin = new Vector2(16f, -172f - 12f);
                    xpTrack.offsetMax = new Vector2(-16f, -172f);
                }
                if (fill.Find("XPText") is RectTransform xpTxt)
                {
                    Place(xpTxt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                        new Vector2(-16f, -124f), new Vector2(478f, 40f));
                    ApplyAutoSize(xpTxt.GetComponent<TMP_Text>(), 17f);
                }
            }

            EnsureCoinHud(safe);

            if (safe.Find("EnemyHUD") is RectTransform enemyHud)
            {
                Place(enemyHud, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-20f, -HudTopOffset), new Vector2(HudWidth, HudHeight));

                Transform fill = enemyHud.Find("Fill");
                if (fill == null) fill = enemyHud;
                if (fill.Find("BossTag") is RectTransform bossTag)
                {
                    Place(bossTag, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(16f, -14f), new Vector2(120f, 44f));
                    ApplyAutoSize(bossTag.Find("Label")?.GetComponent<TMP_Text>(), 19f);
                }
                if (fill.Find("Name") is RectTransform eName)
                {
                    Place(eName, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                        new Vector2(-16f, -12f), new Vector2(340f, 52f));
                    ApplyAutoSize(eName.GetComponent<TMP_Text>(), 24f);
                }
                if (fill.Find("HPTrack") is RectTransform eHpTrack)
                {
                    eHpTrack.anchorMin = new Vector2(0f, 1f);
                    eHpTrack.anchorMax = new Vector2(1f, 1f);
                    eHpTrack.pivot = new Vector2(0.5f, 1f);
                    eHpTrack.offsetMin = new Vector2(16f, -70f - 44f);
                    eHpTrack.offsetMax = new Vector2(-16f, -70f);
                    ApplyAutoSize(eHpTrack.Find("HPText")?.GetComponent<TMP_Text>(), 17f);
                }
            }
        }

        private static void ApplyQuestionDeck(Transform safe)
        {
            if (safe.Find("QuestionPanel") is not RectTransform qPanel) return;

            qPanel.anchorMin = new Vector2(0f, 0f);
            qPanel.anchorMax = new Vector2(1f, 0f);
            qPanel.pivot = new Vector2(0.5f, 0f);
            qPanel.offsetMin = new Vector2(20f, QuestionPanelBottomOffset);
            qPanel.offsetMax = new Vector2(-20f, QuestionPanelBottomOffset + QuestionPanelHeight);

            Transform fill = qPanel.Find("Fill");
            if (fill == null) fill = qPanel;

            if (fill.Find("TurnBadge") is RectTransform badge)
            {
                Place(badge, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(22f, -16f), new Vector2(268f, 58f));
                ApplyAutoSize(badge.GetComponentInChildren<TMP_Text>(true), 24f);
            }

            if (fill.Find("TurnHint") is RectTransform hint)
            {
                hint.anchorMin = new Vector2(0f, 1f);
                hint.anchorMax = new Vector2(1f, 1f);
                hint.pivot = new Vector2(0.5f, 1f);
                hint.offsetMin = new Vector2(304f, -74f);
                hint.offsetMax = new Vector2(-22f, -16f);
                ApplyAutoSize(hint.GetComponent<TMP_Text>(), 21f);
            }

            if (fill.Find("TopicText") is RectTransform topic)
            {
                Place(topic, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -80f), new Vector2(-44f, 38f));
                var t = topic.GetComponent<TMP_Text>();
                if (t != null) t.alignment = TextAlignmentOptions.MidlineLeft;
                ApplyAutoSize(t, 19f);
            }

            if (fill.Find("QuestionText") is RectTransform qText)
            {
                qText.anchorMin = new Vector2(0f, 1f);
                qText.anchorMax = new Vector2(1f, 1f);
                qText.pivot = new Vector2(0.5f, 1f);
                qText.offsetMin = new Vector2(22f, -388f);
                qText.offsetMax = new Vector2(-22f, -122f);
                var t = qText.GetComponent<TMP_Text>();
                if (t != null)
                {
                    UITypography.Bind(t, 30f, autoSize: true, customDesignMin: 20f);
                }
            }

            if (fill.Find("Answers") is RectTransform grid)
            {
                grid.anchorMin = new Vector2(0f, 0f);
                grid.anchorMax = new Vector2(1f, 0f);
                grid.pivot = new Vector2(0.5f, 0f);
                grid.offsetMin = new Vector2(22f, 18f);
                grid.offsetMax = new Vector2(-22f, 18f + AnswerDeckHeight);

                const float cardHeight = AnswerCardHeight;
                const float gap = AnswerGap;
                for (int i = 0; i < grid.childCount && i < 4; i++)
                {
                    if (grid.GetChild(i) is not RectTransform ansRt) continue;
                    float topOffset = -i * (cardHeight + gap);
                    ansRt.anchorMin = new Vector2(0f, 1f);
                    ansRt.anchorMax = new Vector2(1f, 1f);
                    ansRt.pivot = new Vector2(0.5f, 1f);
                    ansRt.offsetMin = new Vector2(0f, topOffset - cardHeight);
                    ansRt.offsetMax = new Vector2(0f, topOffset);
                    ansRt.GetComponent<AnswerButton>()?.ApplyTypography();
                }
            }

            if (fill.Find("Feedback") is RectTransform fb)
            {
                fb.anchorMin = new Vector2(0f, 1f);
                fb.anchorMax = new Vector2(1f, 1f);
                fb.pivot = new Vector2(0.5f, 1f);
                fb.offsetMin = new Vector2(12f, -410f);
                fb.offsetMax = new Vector2(-12f, -10f);

                if (fb.Find("Title") is RectTransform fbTitle)
                {
                    fbTitle.anchorMin = new Vector2(0f, 1f);
                    fbTitle.anchorMax = new Vector2(1f, 1f);
                    fbTitle.pivot = new Vector2(0.5f, 1f);
                    fbTitle.offsetMin = new Vector2(22f, -74f);
                    fbTitle.offsetMax = new Vector2(-22f, -14f);
                    ApplyAutoSize(fbTitle.GetComponent<TMP_Text>(), 32f);
                }

                if (fb.Find("Explanation") is RectTransform fbBody)
                {
                    fbBody.anchorMin = new Vector2(0f, 0f);
                    fbBody.anchorMax = new Vector2(1f, 1f);
                    fbBody.offsetMin = new Vector2(22f, 108f);
                    fbBody.offsetMax = new Vector2(-22f, -80f);
                    ApplyAutoSize(fbBody.GetComponent<TMP_Text>(), 24f);
                }

                if (fb.Find("ContinueButton") is RectTransform contBtn)
                {
                    Place(contBtn, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0f, 14f), new Vector2(460f, 82f));
                    ApplyAutoSize(contBtn.GetComponentInChildren<TMP_Text>(true), 26f);
                }
            }
        }

        private static void ApplyBannerAndResult(Transform root)
        {
            if (root.Find("Banner") is RectTransform banner)
            {
                banner.anchorMin = new Vector2(0f, 0.5f);
                banner.anchorMax = new Vector2(1f, 0.5f);
                banner.pivot = new Vector2(0.5f, 0.5f);
                banner.anchoredPosition = new Vector2(0f, 380f);
                banner.sizeDelta = new Vector2(0f, BannerHeight);

                if (banner.Find("Title") is RectTransform bTitle && bTitle.GetComponent<TMP_Text>() is TMP_Text bt)
                {
                    bTitle.anchorMin = new Vector2(0f, 1f);
                    bTitle.anchorMax = new Vector2(1f, 1f);
                    bTitle.pivot = new Vector2(0.5f, 1f);
                    bTitle.offsetMin = new Vector2(32f, -120f);
                    bTitle.offsetMax = new Vector2(-32f, -14f);
                    bt.textWrappingMode = TextWrappingModes.NoWrap;
                    bt.overflowMode = TextOverflowModes.Truncate;
                    UITypography.Bind(bt, 46f, autoSize: true, customDesignMin: 20f);
                }
                if (banner.Find("Subtitle") is RectTransform bSub && bSub.GetComponent<TMP_Text>() is TMP_Text bs)
                {
                    bSub.anchorMin = new Vector2(0f, 0f);
                    bSub.anchorMax = new Vector2(1f, 0f);
                    bSub.pivot = new Vector2(0.5f, 0f);
                    bSub.offsetMin = new Vector2(32f, 14f);
                    bSub.offsetMax = new Vector2(-32f, 78f);
                    bs.textWrappingMode = TextWrappingModes.NoWrap;
                    bs.overflowMode = TextOverflowModes.Truncate;
                    UITypography.Bind(bs, 24f, autoSize: true, customDesignMin: 16f);
                }
            }

            if (root.Find("Result") is RectTransform result && result.Find("Card") is RectTransform card)
            {
                Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(ResultCardWidth, ResultCardHeight));

                Transform fill = card.Find("Fill");
                if (fill == null) fill = card;

                if (fill.Find("Accent") is RectTransform accentRt)
                {
                    Place(accentRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -22f), new Vector2(200f, 10f));
                }

                if (fill.Find("Title") is RectTransform rTitle && rTitle.GetComponent<TMP_Text>() is TMP_Text rtTitle)
                {
                    rTitle.anchorMin = new Vector2(0f, 1f);
                    rTitle.anchorMax = new Vector2(1f, 1f);
                    rTitle.pivot = new Vector2(0.5f, 1f);
                    rTitle.offsetMin = new Vector2(36f, -142f);
                    rTitle.offsetMax = new Vector2(-36f, -44f);
                    rtTitle.characterSpacing = 2f;
                    rtTitle.textWrappingMode = TextWrappingModes.NoWrap;
                    rtTitle.overflowMode = TextOverflowModes.Truncate;
                    UITypography.Bind(rtTitle, 44f, autoSize: true, customDesignMin: 18f);
                }

                if (fill.Find("Body") is RectTransform rBody && rBody.GetComponent<TMP_Text>() is TMP_Text rtBody)
                {
                    rBody.anchorMin = Vector2.zero;
                    rBody.anchorMax = Vector2.one;
                    rBody.pivot = new Vector2(0.5f, 0.5f);
                    rBody.offsetMin = new Vector2(44f, 156f);
                    rBody.offsetMax = new Vector2(-44f, -158f);
                    rtBody.lineSpacing = 8f;
                    rtBody.textWrappingMode = TextWrappingModes.Normal;
                    rtBody.overflowMode = TextOverflowModes.Truncate;
                    UITypography.Bind(rtBody, 24f, autoSize: true, customDesignMin: 16f);
                }

                if (fill.Find("ResultButton") is RectTransform rBtn)
                {
                    Place(rBtn, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0f, 34f), new Vector2(860f, 92f));
                    if (rBtn.Find("Label") is RectTransform lblRt && lblRt.GetComponent<TMP_Text>() is TMP_Text btnLbl)
                    {
                        lblRt.anchorMin = Vector2.zero;
                        lblRt.anchorMax = Vector2.one;
                        lblRt.pivot = new Vector2(0.5f, 0.5f);
                        lblRt.offsetMin = new Vector2(24f, 8f);
                        lblRt.offsetMax = new Vector2(-24f, -8f);
                        btnLbl.characterSpacing = 1.5f;
                        btnLbl.textWrappingMode = TextWrappingModes.NoWrap;
                        btnLbl.overflowMode = TextOverflowModes.Truncate;
                        UITypography.Bind(btnLbl, 24f, autoSize: true, customDesignMin: 15f);
                    }
                }
            }
        }

        private static void ApplyAutoSize(TMP_Text text, float designMax)
        {
            if (text == null) return;
            UITypography.Bind(text, designMax, autoSize: true);
        }

        private static void DisableLegacyHudButton(Transform safe, string childName)
        {
            var t = safe.Find(childName);
            if (t != null) t.gameObject.SetActive(false);
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static RectTransform EnsureCoinHud(Transform safe)
        {
            TMP_Text unused = null;
            return EnsureCoinHud(safe, ref unused);
        }

        /// <summary>
        /// Ensures the dedicated CoinHUD container exists beneath PlayerHUD, assigns the coin icon sprite,
        /// and binds <paramref name="coinText"/> if not yet assigned.
        /// </summary>
        public static RectTransform EnsureCoinHud(Transform safe, ref TMP_Text coinText)
        {
            if (safe == null) return null;

            RectTransform coinHud = safe.Find("CoinHUD") as RectTransform;
            if (coinHud == null)
            {
                var hudTemplate = safe.Find("PlayerHUD")?.GetComponent<Image>();
                var xpFont = safe.Find("PlayerHUD/Fill/XPText")?.GetComponent<TMP_Text>()?.font;

                var borderGo = new GameObject("CoinHUD", typeof(RectTransform));
                borderGo.layer = safe.gameObject.layer;
                borderGo.transform.SetParent(safe, false);
                coinHud = (RectTransform)borderGo.transform;

                var borderImg = borderGo.AddComponent<Image>();
                if (hudTemplate != null && hudTemplate.sprite != null)
                {
                    borderImg.sprite = hudTemplate.sprite;
                    borderImg.type = hudTemplate.type;
                }
                borderImg.pixelsPerUnitMultiplier = 1.8f;
                borderImg.color = new Color(1f, 0.82f, 0.30f, 0.48f);
                borderImg.raycastTarget = false;

                var fillGo = new GameObject("Fill", typeof(RectTransform));
                fillGo.layer = safe.gameObject.layer;
                fillGo.transform.SetParent(coinHud, false);
                var fillRt = (RectTransform)fillGo.transform;
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = Vector2.one;
                fillRt.pivot = new Vector2(0.5f, 0.5f);
                fillRt.offsetMin = new Vector2(2f, 2f);
                fillRt.offsetMax = new Vector2(-2f, -2f);

                var fillImg = fillGo.AddComponent<Image>();
                if (hudTemplate != null && hudTemplate.sprite != null)
                {
                    fillImg.sprite = hudTemplate.sprite;
                    fillImg.type = hudTemplate.type;
                }
                fillImg.pixelsPerUnitMultiplier = 1.8f;
                fillImg.color = new Color(0.04f, 0.06f, 0.16f, 0.90f);
                fillImg.raycastTarget = false;

                var iconGo = new GameObject("CoinIcon", typeof(RectTransform));
                iconGo.layer = safe.gameObject.layer;
                iconGo.transform.SetParent(fillRt, false);
                var iconRt = (RectTransform)iconGo.transform;
                Place(iconRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, 0f), new Vector2(38f, 38f));
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = UISprites.Coin;
                iconImg.color = Color.white;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                var textGo = new GameObject("CoinText", typeof(RectTransform));
                textGo.layer = safe.gameObject.layer;
                textGo.transform.SetParent(fillRt, false);
                var textRt = (RectTransform)textGo.transform;
                textRt.anchorMin = Vector2.zero;
                textRt.anchorMax = Vector2.one;
                textRt.pivot = new Vector2(0.5f, 0.5f);
                textRt.offsetMin = new Vector2(58f, 4f);
                textRt.offsetMax = new Vector2(-12f, -4f);

                var tmp = textGo.AddComponent<TextMeshProUGUI>();
                if (xpFont != null) tmp.font = xpFont;
                tmp.text = "0 COINS";
                tmp.color = UIPalette.Gold;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                ApplyAutoSize(tmp, 20f);
                tmp.raycastTarget = false;
            }

            Place(coinHud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -CoinHudTopOffset), new Vector2(270f, CoinHudHeight));

            RectTransform fill = coinHud.Find("Fill") as RectTransform;
            if (fill == null) fill = coinHud;
            if (fill.Find("CoinIcon") is RectTransform iconTransform && iconTransform.GetComponent<Image>() is Image icon)
            {
                Place(iconTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f, 0f), new Vector2(38f, 38f));
                icon.sprite = UISprites.Coin;
                icon.color = Color.white;
                icon.preserveAspect = true;
            }

            if (fill.Find("CoinText") is RectTransform txtTransform && txtTransform.GetComponent<TMP_Text>() is TMP_Text txt)
            {
                ApplyAutoSize(txt, 20f);
                txt.color = UIPalette.Gold;
                txt.alignment = TextAlignmentOptions.MidlineLeft;
                if (coinText == null) coinText = txt;
            }

            return fill;
        }
    }
}
