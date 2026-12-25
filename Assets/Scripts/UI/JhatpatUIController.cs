using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Jhatpat
{
    /// <summary>
    /// Complete 1-to-1 uGUI + TextMeshPro interface matching Jhatpat Rush:
    /// Comic Home Menu, Info Modals (Objectives/Powerups/Controls), Rider Setup,
    /// In-Race HUD (Minimap, Radial Powerup Slot, Animated Turn Chevrons, Speedometer, Touch),
    /// Pause Overlay, and Results Overlay.
    /// </summary>
    public class JhatpatUIController : MonoBehaviour
    {
        private JhatpatGameController _game;

        private Canvas _canvas;
        private TMP_FontAsset _fontBangers;
        private TMP_FontAsset _fontChakraSemi;
        private TMP_FontAsset _fontChakraBold;

        // Loaded UI sprites
        private Sprite _spCircle, _spCheck, _spVig, _spMenuGrad, _spSetupBg;
        private Sprite _spFlag, _spBolt, _spGamepad, _spPlay, _spArrow, _spCamera, _spRestart, _spPause, _spChevron;
        private readonly Dictionary<PowerupKind, Sprite> _spIcons = new Dictionary<PowerupKind, Sprite>();

        // Palette constants matching CSS :root & #menu/#setup
        private static readonly Color ColInk     = JhatpatMath.HexSrgb("#14161a");
        private static readonly Color ColMenuInk = JhatpatMath.HexSrgb("#1d0b33");
        private static readonly Color ColCream   = JhatpatMath.HexSrgb("#fdf6e2");
        private static readonly Color ColMenuCr  = JhatpatMath.HexSrgb("#fff6e2");
        private static readonly Color ColPink    = JhatpatMath.HexSrgb("#d81e62");
        private static readonly Color ColHotPink = JhatpatMath.HexSrgb("#ff3d7f");
        private static readonly Color ColYel     = JhatpatMath.HexSrgb("#fbe169");
        private static readonly Color ColGold    = JhatpatMath.HexSrgb("#ffd21f");
        private static readonly Color ColGoldBar = JhatpatMath.HexSrgb("#f5c52b");
        private static readonly Color ColCheck   = JhatpatMath.HexSrgb("#0c8a5b");
        private static readonly Color ColSwOff   = JhatpatMath.HexSrgb("#8d7a86");
        private static readonly Color ColPanel   = new Color(16f / 255f, 17f / 255f, 20f / 255f, 0.91f);
        private static readonly Color ColScrim   = new Color(11f / 255f, 16f / 255f, 32f / 255f, 0.77f);
        private static readonly Color ColMuted   = JhatpatMath.HexSrgb("#5d5a50");

        // Top-level panels
        private UnityEngine.UI.Image _vigImg;
        private GameObject _menuRoot, _setupRoot, _hudRoot, _infoRoot, _pauseRoot, _resRoot;

        // Info dialog refs
        private RectTransform _infoCardRect;
        private TMP_Text _infoTitle;
        private Transform _infoBodyParent;

        // Setup refs
        private TMP_InputField _nameInput;
        private TMP_Text _nameLenText;
        private GameObject _routeBox;
        private readonly List<(UnityEngine.UI.Image bg, TMP_Text label, GameObject check)> _brandCards = new List<(UnityEngine.UI.Image, TMP_Text, GameObject)>();
        private readonly List<(UnityEngine.UI.Image bg, TMP_Text label, TMP_Text sub, GameObject check)> _routeCards = new List<(UnityEngine.UI.Image, TMP_Text, TMP_Text, GameObject)>();
        private readonly List<(UnityEngine.UI.Image bg, TMP_Text label, TMP_Text sub, GameObject check)> _modeCards = new List<(UnityEngine.UI.Image, TMP_Text, TMP_Text, GameObject)>();
        private UnityEngine.UI.Image _dayNight0Bg, _dayNight1Bg;
        private TMP_Text _dayNight0Txt, _dayNight1Txt;
        private UnityEngine.UI.Image _swTrafBg, _swMusicBg;
        private RectTransform _swTrafKnob, _swMusicKnob;
        private TMP_Text _swTrafTxt, _swMusicTxt;
        private ScrollRect _setupScroll;

        // HUD refs
        private GameObject _topPanel;
        private UnityEngine.UI.Image _topIconImg;
        private TMP_Text _topText;
        private TMP_Text _countText;
        private GameObject _shoutPanel;
        private TMP_Text _shoutText;
        private GameObject _labPanel;
        private TMP_Text _labText;
        private GameObject _turnPanel;
        private TMP_Text _turnText;
        private readonly UnityEngine.UI.Image[] _turnChevs = new UnityEngine.UI.Image[3];
        private RectTransform _turnChevGroup;
        private bool _turnRight;

        private GameObject _infoHudRoot;
        private TMP_Text _i1, _i2, _i3, _i4, _i5, _i6, _i7, _i8;
        private GameObject _slotRoot;
        private UnityEngine.UI.Image _slotRing;
        private UnityEngine.UI.Image _slotIcon;
        private UnityEngine.UI.RawImage _minimapImg;
        private TMP_Text _kmhText;
        private RectTransform _spdRect;
        private GameObject _statsPanel;
        private TMP_Text _statsText;
        private RectTransform _pauseBtnRect;
        private GameObject _touchRoot;

        // Pause refs
        private TMP_Text _pSoundTxt, _pCamTxt, _pZoomTxt, _pGlowTxt, _pStatsTxt;
        private CanvasGroup _pSoundCg;

        // Results refs
        private TMP_Text _r1Text, _r2Text;
        private Transform _r3Parent;

        public bool IsInfoDialogOpen => _infoRoot != null && _infoRoot.activeSelf;
        public bool IsResultsOpen => _resRoot != null && _resRoot.activeSelf;

        private static Sprite LoadSprite(string name)
        {
            var tex = Resources.Load<Texture2D>("Textures/" + name);
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void LoadFontsAndSprites()
        {
            _fontBangers    = Resources.Load<TMP_FontAsset>("Fonts/BangersSDF") ?? TMP_Settings.defaultFontAsset;
            _fontChakraSemi = Resources.Load<TMP_FontAsset>("Fonts/ChakraSemiBoldSDF") ?? TMP_Settings.defaultFontAsset;
            _fontChakraBold = Resources.Load<TMP_FontAsset>("Fonts/ChakraBoldSDF") ?? _fontChakraSemi;

            _spCircle   = LoadSprite("ui_circle");
            _spCheck    = LoadSprite("ui_check");
            _spVig      = LoadSprite("ui_vignette");
            _spMenuGrad = LoadSprite("ui_menu_grad");
            _spSetupBg  = LoadSprite("ui_setup_bg");
            _spFlag     = LoadSprite("ui_flag");
            _spBolt     = LoadSprite("ui_bolt");
            _spGamepad  = LoadSprite("ui_gamepad");
            _spPlay     = LoadSprite("ui_play");
            _spArrow    = LoadSprite("ui_arrow");
            _spCamera   = LoadSprite("ui_camera");
            _spRestart  = LoadSprite("ui_restart");
            _spPause    = LoadSprite("ui_pause");
            _spChevron  = LoadSprite("ui_chevron");

            _spIcons[PowerupKind.Wings] = LoadSprite("icon_wings");
            _spIcons[PowerupKind.Bomb]  = LoadSprite("icon_bomb");
            _spIcons[PowerupKind.Kaapi] = LoadSprite("icon_kaapi");
        }

        public void BuildAndBind(JhatpatGameController game)
        {
            _game = game;
            LoadFontsAndSprites();
            EnsureEventSystem();

            // Root Canvas (Screen Space - Overlay so HUD sits cleanly on top of both MainCam and PosterCam)
            var cGo = new GameObject("JhatpatCanvas");
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            cGo.AddComponent<GraphicRaycaster>();

            BuildVignette(cGo.transform);
            BuildRaceHud(cGo.transform);
            BuildHomeMenu(cGo.transform);
            BuildSetupScreen(cGo.transform);
            BuildInfoModal(cGo.transform);
            BuildPauseModal(cGo.transform);
            BuildResultsModal(cGo.transform);

            SyncSetupUI();
            RefreshPauseLabels();
        }

        private static void EnsureEventSystem()
        {
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                var old = es.GetComponent<StandaloneInputModule>();
                if (old != null) Destroy(old);
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void Update()
        {
            // Animate turn indicator chevrons (matching @keyframes tk { 50% { opacity: .25 } } 0.6s)
            if (_turnPanel != null && _turnPanel.activeSelf)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < 3; i++)
                {
                    float delay = _turnRight ? i * 0.1f : (2 - i) * 0.1f;
                    float phase = ((t - delay) / 0.6f) % 1f;
                    if (phase < 0f) phase += 1f;
                    float wave = 1f - Mathf.Abs(phase * 2f - 1f);
                    float a = Mathf.Lerp(1f, 0.25f, wave);
                    Color c = ColGold; c.a = a;
                    _turnChevs[i].color = c;
                }
            }
        }

        /* ==================== UI Builder Helpers ==================== */

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        private static UnityEngine.UI.Image CreateImage(string name, Transform parent, Color col, Sprite sprite = null, bool raycast = false)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = col;
            if (sprite != null) img.sprite = sprite;
            img.raycastTarget = raycast;
            return img;
        }

        private TMP_Text CreateText(string name, Transform parent, string text, float size, Color col, bool bangers = false, bool bold = false, bool italic = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var rt = CreateRect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bangers ? _fontBangers : (bold ? _fontChakraBold : _fontChakraSemi);
            t.text = text;
            t.fontSize = size;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            if (italic) t.fontStyle = FontStyles.Italic;
            return t;
        }

        private UnityEngine.UI.Button CreateComicActionButton(string name, Transform parent, string label, Color bg, Color fg, Sprite leftIcon, Sprite rightIcon, float width, float height, Action onClick)
        {
            var holder = CreateRect(name, parent);
            holder.sizeDelta = new Vector2(width, height);

            // Hard ink drop shadow (+5, -5)
            var sh = CreateImage("Shadow", holder, ColMenuInk);
            Stretch(sh.rectTransform, 5, -5, -5, 5);
            sh.gameObject.AddComponent<SkewGraphic>().skewXDegrees = -7f;

            // Thick dark ink border
            var border = CreateImage("Border", holder, ColMenuInk);
            Stretch(border.rectTransform);
            border.gameObject.AddComponent<SkewGraphic>().skewXDegrees = -7f;

            // Inner fill (clickable button)
            var fill = CreateImage("Fill", holder, bg, null, true);
            Stretch(fill.rectTransform, 3, 3, 3, 3);
            fill.gameObject.AddComponent<SkewGraphic>().skewXDegrees = -7f;

            var btn = fill.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = fill;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            // Content row
            var row = CreateRect("Row", fill.transform);
            Stretch(row, 22, 0, 22, 0);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 14f;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;

            if (leftIcon != null)
            {
                var ic = CreateImage("LeftIcon", row, fg, leftIcon);
                ic.rectTransform.sizeDelta = new Vector2(24, 24);
            }

            var txt = CreateText("Label", row, label, 30f, fg, bangers: true, italic: true, align: rightIcon != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
            var le = txt.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = rightIcon != null ? 1f : 0f;
            le.preferredHeight = height - 8f;
            if (rightIcon == null) txt.rectTransform.sizeDelta = new Vector2(width - 90f, height - 8f);

            if (rightIcon != null)
            {
                var ic2 = CreateImage("RightIcon", row, fg, rightIcon);
                ic2.rectTransform.sizeDelta = new Vector2(24, 24);
            }

            return btn;
        }

        /* ==================== 1. Vignette ==================== */

        private void BuildVignette(Transform parent)
        {
            _vigImg = CreateImage("Vignette", parent, Color.white, _spVig, false);
            Stretch(_vigImg.rectTransform);
            _vigImg.gameObject.SetActive(false);
        }

        public void SetVignetteAlpha(float a)
        {
            if (_vigImg != null) _vigImg.color = new Color(1f, 1f, 1f, a);
        }

        /* ==================== 2. Home Menu ==================== */

        private void BuildHomeMenu(Transform parent)
        {
            var rt = CreateRect("MenuScreen", parent);
            Stretch(rt);
            _menuRoot = rt.gameObject;

            // Golden left diagonal gradient
            var grad = CreateImage("MenuGrad", rt, Color.white, _spMenuGrad, false);
            Stretch(grad.rectTransform);

            // Top-left nav bar (#1d0b33)
            var navRt = CreateRect("NavBar", rt);
            navRt.anchorMin = new Vector2(0f, 1f);
            navRt.anchorMax = new Vector2(0f, 1f);
            navRt.pivot = new Vector2(0f, 1f);
            navRt.anchoredPosition = new Vector2(76f, -24f);
            var navImg = navRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            navImg.color = ColMenuInk;
            var navH = navRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            navH.spacing = 0f;
            navH.childControlWidth = true;
            navH.childControlHeight = true;
            navH.childForceExpandWidth = false;
            navH.childForceExpandHeight = false;
            var navFitter = navRt.gameObject.AddComponent<ContentSizeFitter>();
            navFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            navFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            int navCount = 0;
            void AddNavBtn(string key, string label, Sprite icon)
            {
                if (navCount++ > 0)
                {
                    var sep = CreateImage("Sep_" + key, navRt, new Color(1f, 1f, 1f, 0.2f));
                    var sepLe = sep.gameObject.AddComponent<LayoutElement>();
                    sepLe.preferredWidth = 1f; sepLe.preferredHeight = 48f;
                }
                var bg = CreateImage("Nav_" + key, navRt, ColMenuInk, null, true);
                var le = bg.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 48f;
                var h = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(18, 18, 0, 0);
                h.spacing = 9f;
                h.childAlignment = TextAnchor.MiddleCenter;
                h.childControlWidth = true;
                h.childControlHeight = true;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = false;

                var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = bg;
                var cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.3f, 0.6f, 0.9f, 1f);
                cb.pressedColor = ColPink;
                btn.colors = cb;
                btn.onClick.AddListener(() => OpenInfoDialog(key));

                var ic = CreateImage("Icon", bg.transform, ColMenuCr, icon);
                ic.preserveAspect = true;
                ic.rectTransform.sizeDelta = new Vector2(22f, 22f);
                var icLe = ic.gameObject.AddComponent<LayoutElement>();
                icLe.preferredWidth = 22f; icLe.preferredHeight = 22f;
                icLe.minWidth = 22f; icLe.minHeight = 22f;

                var t = CreateText("Txt", bg.transform, label, 21f, ColMenuCr, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                var tLe = t.gameObject.AddComponent<LayoutElement>();
                tLe.preferredHeight = 44f;
            }

            AddNavBtn("obj", "Objectives", _spFlag);
            AddNavBtn("pow", "Powerups", _spBolt);
            AddNavBtn("con", "Controls", _spGamepad);
            AddNavBtn("dlg", "Dialogues", _spPlay);

            // Left-aligned hero stack
            var stack = CreateRect("HeroStack", rt);
            stack.anchorMin = new Vector2(0f, 0.5f);
            stack.anchorMax = new Vector2(0f, 0.5f);
            stack.pivot = new Vector2(0f, 0.5f);
            stack.anchoredPosition = new Vector2(76f, -14f);
            stack.sizeDelta = new Vector2(460f, 470f);

            // Tilted stacked comic title: "Jhatpat" (cream) + "Rush" (pink)
            var titleBox = CreateRect("TitleLogo", stack);
            titleBox.anchorMin = new Vector2(0f, 1f);
            titleBox.anchorMax = new Vector2(0f, 1f);
            titleBox.pivot = new Vector2(0f, 1f);
            titleBox.anchoredPosition = new Vector2(0f, 0f);
            titleBox.sizeDelta = new Vector2(450f, 228f);
            titleBox.localRotation = Quaternion.Euler(0f, 0f, 5f); // CSS rotate(-5deg)

            void MakeTitleWord(string word, Vector2 pos, Color fillCol)
            {
                // Hard offset drop shadow
                var sh = CreateText(word + "_Sh", titleBox, word, 114f, ColMenuInk, bangers: true, italic: true);
                sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = sh.rectTransform.pivot = new Vector2(0f, 1f);
                sh.rectTransform.anchoredPosition = pos + new Vector2(6f, -7f);
                sh.rectTransform.sizeDelta = new Vector2(450f, 118f);
                sh.outlineWidth = 0.28f;
                sh.outlineColor = ColMenuInk;

                var main = CreateText(word, titleBox, word, 114f, fillCol, bangers: true, italic: true);
                main.rectTransform.anchorMin = main.rectTransform.anchorMax = main.rectTransform.pivot = new Vector2(0f, 1f);
                main.rectTransform.anchoredPosition = pos;
                main.rectTransform.sizeDelta = new Vector2(450f, 118f);
                main.outlineWidth = 0.28f;
                main.outlineColor = ColMenuInk;
            }
            MakeTitleWord("Jhatpat", new Vector2(0f, 0f), ColMenuCr);
            MakeTitleWord("Rush",    new Vector2(44f, -104f), ColHotPink);

            // Tagline
            var tag = CreateText("Tagline", stack, "Grab it. Guard it. Get it there.", 27f, ColMenuInk, bangers: true, italic: true);
            tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = tag.rectTransform.pivot = new Vector2(0f, 1f);
            tag.rectTransform.anchoredPosition = new Vector2(4f, -242f);
            tag.rectTransform.sizeDelta = new Vector2(440f, 38f);

            // Primary CTA: Race against bots
            var bPlay = CreateComicActionButton("PlayBtn", stack, "Race against bots", ColPink, Color.white, _spPlay, _spArrow, 400f, 66f, () => _game.OpenSetup());
            var bPlayRt = (RectTransform)bPlay.transform.parent;
            bPlayRt.anchorMin = bPlayRt.anchorMax = bPlayRt.pivot = new Vector2(0f, 1f);
            bPlayRt.anchoredPosition = new Vector2(4f, -296f);

            // Secondary CTA: Quick race
            var bQuick = CreateComicActionButton("QuickBtn", stack, "Quick race", ColMenuCr, ColMenuInk, _spBolt, null, 400f, 66f, () => _game.StartRace());
            var bQuickRt = (RectTransform)bQuick.transform.parent;
            bQuickRt.anchorMin = bQuickRt.anchorMax = bQuickRt.pivot = new Vector2(0f, 1f);
            bQuickRt.anchoredPosition = new Vector2(4f, -378f);
        }

        /* ==================== 3. Rider Setup Screen ==================== */

        private void BuildSetupScreen(Transform parent)
        {
            var rt = CreateRect("SetupScreen", parent);
            Stretch(rt);
            _setupRoot = rt.gameObject;

            var bg = CreateImage("HalftoneBg", rt, Color.white, _spSetupBg, true);
            Stretch(bg.rectTransform);
            bg.preserveAspect = false;

            // Back button top-left
            var backHolder = CreateRect("BackBtn", rt);
            backHolder.anchorMin = backHolder.anchorMax = backHolder.pivot = new Vector2(0f, 1f);
            backHolder.anchoredPosition = new Vector2(32f, -24f);
            backHolder.sizeDelta = new Vector2(96f, 44f);
            var backImg = CreateImage("Bg", backHolder, ColMenuInk, null, true);
            Stretch(backImg.rectTransform);
            backImg.gameObject.AddComponent<SkewGraphic>().skewXDegrees = -7f;
            var backBtn = backImg.gameObject.AddComponent<UnityEngine.UI.Button>();
            backBtn.targetGraphic = backImg;
            backBtn.onClick.AddListener(() => _game.CloseSetup());
            var backTxt = CreateText("Txt", backImg.transform, "Back", 21f, ColMenuCr, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(backTxt.rectTransform);

            // ScrollRect container
            var scrollGo = CreateRect("SetupScroll", rt);
            Stretch(scrollGo, 0, 0, 0, 0);
            _setupScroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            _setupScroll.horizontal = false;
            _setupScroll.vertical = true;
            _setupScroll.scrollSensitivity = 36f;

            var vp = CreateRect("Viewport", scrollGo);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            _setupScroll.viewport = vp;

            var content = CreateRect("Content", vp);
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(680f, 0f);
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(16, 16, 22, 36);
            vl.spacing = 10f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandHeight = false;
            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _setupScroll.content = content;

            // Ensure Back button stays above scroll viewport
            backHolder.SetAsLastSibling();

            // Heading: "Pick your rider"
            var h2 = CreateText("Heading", content, "Pick your <color=#b3124c>rider</color>", 56f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            h2.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            RectTransform MakeHeaderRow(string title, out TMP_Text rightTxt)
            {
                var r = CreateRect("Hdr_" + title, content);
                r.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
                var hl = r.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.childAlignment = TextAnchor.MiddleCenter;
                hl.childControlWidth = true;
                hl.childControlHeight = true;
                hl.childForceExpandWidth = false;

                var lt = CreateText("Title", r, title, 25f, ColMenuInk, bangers: true, italic: true);
                lt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                rightTxt = CreateText("Right", r, "", 16f, ColMenuInk, bold: false, align: TextAlignmentOptions.MidlineRight);
                rightTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 120f;
                return r;
            }

            // Rider Name
            MakeHeaderRow("Rider name", out _nameLenText);
            var inpBg = CreateImage("NameInputBg", content, ColMenuInk);
            inpBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;
            var inpInner = CreateImage("Inner", inpBg.transform, ColMenuCr, null, true);
            Stretch(inpInner.rectTransform, 3, 3, 3, 3);
            var textArea = CreateRect("TextArea", inpInner.transform);
            Stretch(textArea, 12, 4, 12, 4);
            textArea.gameObject.AddComponent<RectMask2D>();
            var phTxt = CreateText("Placeholder", textArea, "Your name", 21f, new Color(0.11f, 0.04f, 0.2f, 0.45f), bold: true, align: TextAlignmentOptions.Center);
            Stretch(phTxt.rectTransform);
            var valTxt = CreateText("Text", textArea, "", 21f, ColMenuInk, bold: true, align: TextAlignmentOptions.Center);
            Stretch(valTxt.rectTransform);

            _nameInput = inpInner.gameObject.AddComponent<TMP_InputField>();
            _nameInput.textViewport = textArea;
            _nameInput.textComponent = valTxt;
            _nameInput.placeholder = phTxt;
            _nameInput.characterLimit = 14;
            _nameInput.onValueChanged.AddListener(v =>
            {
                _game.Setup.name = v;
                _nameLenText.text = $"{v.Length} / 14";
                _game.SaveSetup();
            });
            _nameInput.onSubmit.AddListener(_ => _game.StartRace());

            // Delivery Crew (3x2 grid)
            MakeHeaderRow("Delivery crew", out _);
            var brandGrid = CreateRect("BrandsGrid", content);
            brandGrid.gameObject.AddComponent<LayoutElement>().preferredHeight = 292f;
            var glB = brandGrid.gameObject.AddComponent<GridLayoutGroup>();
            glB.cellSize = new Vector2(208f, 140f);
            glB.spacing = new Vector2(12f, 12f);
            glB.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glB.constraintCount = 3;

            _brandCards.Clear();
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var border = CreateImage("Crew_" + i, brandGrid, ColMenuInk);
                var bgCard = CreateImage("Card", border.transform, ColMenuCr, null, true);
                Stretch(bgCard.rectTransform, 3, 3, 3, 3);
                var btn = bgCard.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = bgCard;
                btn.onClick.AddListener(() => { _game.Setup.brand = idx; SyncSetupUI(); });

                var rawRt = CreateRect("Portrait", bgCard.transform);
                rawRt.anchorMin = new Vector2(0, 1); rawRt.anchorMax = new Vector2(1, 1); rawRt.pivot = new Vector2(0.5f, 1);
                rawRt.anchoredPosition = Vector2.zero;
                rawRt.sizeDelta = new Vector2(0, 96f);
                var raw = rawRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                raw.texture = _game.CrewPortraits[i];
                raw.raycastTarget = false;

                var lbl = CreateText("Name", bgCard.transform, JhatpatConfig.Crews[i].BrandName, 22f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                lbl.rectTransform.anchorMin = new Vector2(0, 0); lbl.rectTransform.anchorMax = new Vector2(1, 0); lbl.rectTransform.pivot = new Vector2(0.5f, 0);
                lbl.rectTransform.anchoredPosition = new Vector2(0, 4f);
                lbl.rectTransform.sizeDelta = new Vector2(0, 32f);

                var chk = CreateImage("Check", bgCard.transform, Color.white, _spCheck);
                chk.rectTransform.anchorMin = chk.rectTransform.anchorMax = chk.rectTransform.pivot = new Vector2(1, 1);
                chk.rectTransform.anchoredPosition = new Vector2(-6, -6);
                chk.rectTransform.sizeDelta = new Vector2(26, 26);

                _brandCards.Add((bgCard, lbl, chk.gameObject));
            }

            // Mode header + Night/Day segmented toggle
            var modeHdr = CreateRect("ModeHeader", content);
            modeHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var mhl = modeHdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            mhl.childAlignment = TextAnchor.MiddleCenter;
            mhl.childControlWidth = true;
            mhl.childControlHeight = true;
            mhl.childForceExpandWidth = false;
            var modeLbl = CreateText("ModeLbl", modeHdr, "Mode", 25f, ColMenuInk, bangers: true, italic: true);
            modeLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var segOuter = CreateImage("DayNightSeg", modeHdr, ColMenuInk);
            segOuter.gameObject.AddComponent<LayoutElement>().preferredWidth = 148f;
            var segRow = CreateRect("SegRow", segOuter.transform);
            Stretch(segRow, 3, 3, 3, 3);
            var shl = segRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            shl.childControlWidth = true; shl.childControlHeight = true; shl.childForceExpandWidth = true;

            (_dayNight0Bg, _dayNight0Txt) = MakeSegBtn("Night", segRow, () => { _game.Setup.day = 0; SyncSetupUI(); });
            (_dayNight1Bg, _dayNight1Txt) = MakeSegBtn("Day",   segRow, () => { _game.Setup.day = 1; SyncSetupUI(); });

            // Modes (Race / Keep-away)
            var modesRow = CreateRect("ModesGrid", content);
            modesRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            var mgl = modesRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mgl.spacing = 12f; mgl.childControlWidth = true; mgl.childControlHeight = true; mgl.childForceExpandWidth = true;

            _modeCards.Clear();
            void AddModeCard(bool isKeep, string title, string desc)
            {
                var border = CreateImage("Mode_" + title, modesRow, ColMenuInk);
                var card = CreateImage("Card", border.transform, ColMenuCr, null, true);
                Stretch(card.rectTransform, 3, 3, 3, 3);
                var btn = card.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = card;
                btn.onClick.AddListener(() => { _game.Setup.keep = isKeep; SyncSetupUI(); });

                var t = CreateText("Title", card.transform, title, 24f, ColMenuInk, bangers: true, italic: true);
                t.rectTransform.anchorMin = new Vector2(0, 1); t.rectTransform.anchorMax = new Vector2(1, 1); t.rectTransform.pivot = new Vector2(0, 1);
                t.rectTransform.offsetMin = new Vector2(14, -36); t.rectTransform.offsetMax = new Vector2(-42, -8);

                var s = CreateText("Sub", card.transform, desc, 14f, ColMenuInk, bold: false);
                s.rectTransform.anchorMin = new Vector2(0, 0); s.rectTransform.anchorMax = new Vector2(1, 1); s.rectTransform.pivot = new Vector2(0, 1);
                s.rectTransform.offsetMin = new Vector2(14, 6); s.rectTransform.offsetMax = new Vector2(-42, -36);

                var chk = CreateImage("Check", card.transform, Color.white, _spCheck);
                chk.rectTransform.anchorMin = chk.rectTransform.anchorMax = chk.rectTransform.pivot = new Vector2(1, 1);
                chk.rectTransform.anchoredPosition = new Vector2(-7, -7);
                chk.rectTransform.sizeDelta = new Vector2(26, 26);

                _modeCards.Add((card, t, s, chk.gameObject));
            }
            AddModeCard(false, "Race",      "Grab the parcel and deliver it first");
            AddModeCard(true,  "Keep-away", "Hold the parcel longest in 2:30");

            // Bengaluru Route Box (hidden when Keep-away)
            var rbRt = CreateRect("RouteBox", content);
            var rbV = rbRt.gameObject.AddComponent<VerticalLayoutGroup>();
            rbV.spacing = 8f; rbV.childControlWidth = true; rbV.childControlHeight = true;
            _routeBox = rbRt.gameObject;

            var rHdr = CreateText("RouteHdr", rbRt, "Bengaluru route", 25f, ColMenuInk, bangers: true, italic: true);
            rHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            var rGrid = CreateRect("RoutesGrid", rbRt);
            rGrid.gameObject.AddComponent<LayoutElement>().preferredHeight = 178f;
            var rhl = rGrid.gameObject.AddComponent<HorizontalLayoutGroup>();
            rhl.spacing = 12f; rhl.childControlWidth = true; rhl.childControlHeight = true; rhl.childForceExpandWidth = true;

            _routeCards.Clear();
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var def = JhatpatConfig.Routes[i];
                var border = CreateImage("Route_" + i, rGrid, ColMenuInk);
                var card = CreateImage("Card", border.transform, ColMenuCr, null, true);
                Stretch(card.rectTransform, 3, 3, 3, 3);
                var btn = card.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = card;
                btn.onClick.AddListener(() => { _game.Setup.route = idx; SyncSetupUI(); });

                var rawRt = CreateRect("MapPreview", card.transform);
                rawRt.anchorMin = new Vector2(0, 1); rawRt.anchorMax = new Vector2(1, 1); rawRt.pivot = new Vector2(0.5f, 1);
                rawRt.anchoredPosition = Vector2.zero; rawRt.sizeDelta = new Vector2(0, 110f);
                var raw = rawRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                raw.texture = _game.RoutePreviews[i];
                raw.raycastTarget = false;

                var lbl = CreateText("Name", card.transform, def.Name, 21f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                lbl.rectTransform.anchorMin = new Vector2(0, 0); lbl.rectTransform.anchorMax = new Vector2(1, 0); lbl.rectTransform.pivot = new Vector2(0.5f, 0);
                lbl.rectTransform.anchoredPosition = new Vector2(0, 26f); lbl.rectTransform.sizeDelta = new Vector2(0, 28f);

                var sub = CreateText("Sub", card.transform, $"{def.Goal / 1000f:0} km to {def.Dest}", 13f, ColMenuInk, bold: false, align: TextAlignmentOptions.Center);
                sub.rectTransform.anchorMin = new Vector2(0, 0); sub.rectTransform.anchorMax = new Vector2(1, 0); sub.rectTransform.pivot = new Vector2(0.5f, 0);
                sub.rectTransform.anchoredPosition = new Vector2(0, 6f); sub.rectTransform.sizeDelta = new Vector2(0, 20f);

                var chk = CreateImage("Check", card.transform, Color.white, _spCheck);
                chk.rectTransform.anchorMin = chk.rectTransform.anchorMax = chk.rectTransform.pivot = new Vector2(1, 1);
                chk.rectTransform.anchoredPosition = new Vector2(-6, -6); chk.rectTransform.sizeDelta = new Vector2(26, 26);

                _routeCards.Add((card, lbl, sub, chk.gameObject));
            }

            // Traffic & Music Switches
            (_swTrafBg, _swTrafKnob, _swTrafTxt) = MakeSwitchRow("Traffic", content, () => { _game.Setup.trafOn = !_game.Setup.trafOn; SyncSetupUI(); });
            (_swMusicBg, _swMusicKnob, _swMusicTxt) = MakeSwitchRow("Music", content, () => { _game.Setup.musicOn = !_game.Setup.musicOn; SyncSetupUI(); _game.OnMusicPrefChanged(); });

            // Spacer + Start race CTA
            var spacer = CreateRect("Spacer", content);
            spacer.gameObject.AddComponent<LayoutElement>().preferredHeight = 8f;

            var goBtn = CreateComicActionButton("StartRaceBtn", content, "Start race", ColPink, Color.white, null, _spFlag, 640f, 66f, () => _game.StartRace());
            var goLe = goBtn.transform.parent.gameObject.AddComponent<LayoutElement>();
            goLe.preferredHeight = 66f;
        }

        private (UnityEngine.UI.Image, TMP_Text) MakeSegBtn(string label, Transform parent, Action onClick)
        {
            var bg = CreateImage("Seg_" + label, parent, ColMenuCr, null, true);
            var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txt = CreateText("Txt", bg.transform, label, 16f, ColMenuInk, bold: true, align: TextAlignmentOptions.Center);
            Stretch(txt.rectTransform);
            return (bg, txt);
        }

        private (UnityEngine.UI.Image, RectTransform, TMP_Text) MakeSwitchRow(string label, Transform parent, Action onToggle)
        {
            var r = CreateRect("SwRow_" + label, parent);
            r.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var hl = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;

            var lt = CreateText("Lbl", r, label, 25f, ColMenuInk, bangers: true, italic: true);
            lt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var swOuter = CreateImage("SwBorder", r, ColMenuInk);
            var sle = swOuter.gameObject.AddComponent<LayoutElement>();
            sle.preferredWidth = 84f; sle.preferredHeight = 40f;

            var swBg = CreateImage("SwBg", swOuter.transform, ColCheck, null, true);
            Stretch(swBg.rectTransform, 3, 3, 3, 3);
            var btn = swBg.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = swBg;
            btn.onClick.AddListener(() => onToggle?.Invoke());

            var swTxt = CreateText("SwTxt", swBg.transform, "On", 17f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.MidlineLeft);
            Stretch(swTxt.rectTransform, 10, 0, 10, 0);

            var knob = CreateImage("Knob", swBg.transform, Color.white, _spCircle);
            knob.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            knob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            knob.rectTransform.pivot = new Vector2(0f, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(28f, 28f);

            return (swBg, knob.rectTransform, swTxt);
        }

        public void SyncSetupUI()
        {
            var s = _game.Setup;
            if (_nameInput != null && _nameInput.text != s.name) _nameInput.SetTextWithoutNotify(s.name);
            if (_nameLenText != null) _nameLenText.text = $"{(s.name ?? "").Length} / 14";

            for (int i = 0; i < _brandCards.Count; i++)
            {
                bool sel = i == s.brand;
                _brandCards[i].bg.color = sel ? ColMenuInk : ColMenuCr;
                _brandCards[i].label.color = sel ? ColGold : ColMenuInk;
                _brandCards[i].check.SetActive(sel);
            }
            for (int i = 0; i < _routeCards.Count; i++)
            {
                bool sel = i == s.route;
                _routeCards[i].bg.color = sel ? ColMenuInk : ColMenuCr;
                _routeCards[i].label.color = sel ? ColGold : ColMenuInk;
                _routeCards[i].sub.color = sel ? Color.white : ColMenuInk;
                _routeCards[i].check.SetActive(sel);
            }
            for (int i = 0; i < _modeCards.Count; i++)
            {
                bool sel = (i == 1) == s.keep;
                _modeCards[i].bg.color = sel ? ColMenuInk : ColMenuCr;
                _modeCards[i].label.color = sel ? ColGold : ColMenuInk;
                _modeCards[i].sub.color = sel ? Color.white : ColMenuInk;
                _modeCards[i].check.SetActive(sel);
            }

            _dayNight0Bg.color = s.day == 0 ? ColMenuInk : ColMenuCr;
            _dayNight0Txt.color = s.day == 0 ? ColGold : ColMenuInk;
            _dayNight1Bg.color = s.day == 1 ? ColMenuInk : ColMenuCr;
            _dayNight1Txt.color = s.day == 1 ? ColGold : ColMenuInk;

            void ApplySw(UnityEngine.UI.Image bg, RectTransform knob, TMP_Text txt, bool on)
            {
                bg.color = on ? ColCheck : ColSwOff;
                txt.text = on ? "On" : "Off";
                txt.alignment = on ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
                knob.anchoredPosition = new Vector2(on ? 46f : 3f, 0f);
            }
            ApplySw(_swTrafBg, _swTrafKnob, _swTrafTxt, s.trafOn);
            ApplySw(_swMusicBg, _swMusicKnob, _swMusicTxt, s.musicOn);

            _routeBox.SetActive(!s.keep);
            _game.SaveSetup();
        }

        /* ==================== 4. In-Race HUD ==================== */

        private void BuildRaceHud(Transform parent)
        {
            var rt = CreateRect("RaceHud", parent);
            Stretch(rt);
            _hudRoot = rt.gameObject;

            // Top notification toast (#top)
            var topImg = CreateImage("TopBanner", rt, ColPanel);
            var topRt = topImg.rectTransform;
            topRt.anchorMin = topRt.anchorMax = new Vector2(0.5f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -38f);
            var topHl = topRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHl.padding = new RectOffset(14, 14, 10, 10);
            topHl.spacing = 12f;
            topHl.childAlignment = TextAnchor.MiddleCenter;
            topHl.childControlWidth = true; topHl.childControlHeight = true;
            var topFitter = topRt.gameObject.AddComponent<ContentSizeFitter>();
            topFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            topFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _topPanel = topRt.gameObject;

            _topIconImg = CreateImage("ItemIcon", topRt, Color.white);
            var tiLe = _topIconImg.gameObject.AddComponent<LayoutElement>();
            tiLe.preferredWidth = 42f; tiLe.preferredHeight = 42f;
            _topIconImg.gameObject.SetActive(false);

            _topText = CreateText("TopText", topRt, "", 16f, Color.white, align: TextAlignmentOptions.Center);
            var ttLe = _topText.gameObject.AddComponent<LayoutElement>();
            ttLe.preferredWidth = -1f;
            _topPanel.SetActive(false);

            // Countdown (#count)
            _countText = CreateText("Countdown", rt, "", 84f, ColGold, bold: true, align: TextAlignmentOptions.Center);
            _countText.rectTransform.anchorMin = _countText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _countText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _countText.rectTransform.anchoredPosition = new Vector2(0f, -110f);
            _countText.rectTransform.sizeDelta = new Vector2(360f, 100f);
            _countText.outlineWidth = 0.14f;
            _countText.outlineColor = new Color(0, 0, 0, 0.55f);

            // Shout banner (#shout)
            var shImg = CreateImage("Shout", rt, ColPanel);
            shImg.rectTransform.anchorMin = shImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            shImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            shImg.rectTransform.anchoredPosition = new Vector2(0f, -138f);
            var shHl = shImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            shHl.padding = new RectOffset(14, 14, 9, 9);
            shImg.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            shImg.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _shoutText = CreateText("Txt", shImg.transform, "", 20f, Color.white, bold: true, align: TextAlignmentOptions.Center);
            _shoutPanel = shImg.gameObject;
            _shoutPanel.SetActive(false);

            // Sharp Turn Indicator (#turn)
            var turnImg = CreateImage("TurnIndicator", rt, ColPanel);
            turnImg.rectTransform.anchorMin = turnImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            turnImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            turnImg.rectTransform.anchoredPosition = new Vector2(0f, -182f);
            var tHl = turnImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHl.padding = new RectOffset(14, 14, 8, 8);
            tHl.spacing = 8f;
            tHl.childAlignment = TextAnchor.MiddleCenter;
            tHl.childControlWidth = true; tHl.childControlHeight = false;
            var tFit = turnImg.gameObject.AddComponent<ContentSizeFitter>();
            tFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            tFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _turnPanel = turnImg.gameObject;

            var chevRt = CreateRect("Chevrons", turnImg.transform);
            chevRt.sizeDelta = new Vector2(56, 22);
            var cHl = chevRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            cHl.spacing = 2f; cHl.childAlignment = TextAnchor.MiddleCenter;
            cHl.childControlWidth = false; cHl.childControlHeight = false;
            _turnChevGroup = chevRt;
            for (int i = 0; i < 3; i++)
            {
                _turnChevs[i] = CreateImage("Chev_" + i, chevRt, ColGold, _spChevron);
                _turnChevs[i].rectTransform.sizeDelta = new Vector2(18, 18);
            }

            _turnText = CreateText("TurnTxt", turnImg.transform, "Right turn", 17f, Color.white, bold: true, align: TextAlignmentOptions.Center);
            _turnText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            _turnPanel.SetActive(false);

            // Floating world-projected Pickup label (#lab)
            var labImg = CreateImage("PickupLabel", rt, ColPanel);
            labImg.rectTransform.anchorMin = labImg.rectTransform.anchorMax = Vector2.zero;
            labImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            var lHl = labImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            lHl.padding = new RectOffset(9, 9, 4, 4);
            var lFit = labImg.gameObject.AddComponent<ContentSizeFitter>();
            lFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            lFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _labText = CreateText("Txt", labImg.transform, "", 15f, Color.white, align: TextAlignmentOptions.Center);
            _labPanel = labImg.gameObject;
            _labPanel.SetActive(false);

            // Top-right Race Info Panel (#info)
            var infoRt = CreateRect("InfoPanel", rt);
            infoRt.anchorMin = infoRt.anchorMax = infoRt.pivot = new Vector2(1f, 1f);
            infoRt.anchoredPosition = new Vector2(-28f, -18f);
            infoRt.sizeDelta = new Vector2(282f, 165f);
            var infoVl = infoRt.gameObject.AddComponent<VerticalLayoutGroup>();
            infoVl.spacing = 10f; infoVl.childControlWidth = true; infoVl.childControlHeight = true; infoVl.childForceExpandHeight = false;
            _infoHudRoot = infoRt.gameObject;

            var card1 = CreateImage("Card1", infoRt, ColPanel);
            var c1Vl = card1.gameObject.AddComponent<VerticalLayoutGroup>();
            c1Vl.padding = new RectOffset(12, 12, 9, 9); c1Vl.spacing = 4f;
            c1Vl.childControlWidth = true; c1Vl.childControlHeight = true;

            _i1 = CreateText("i1", card1.transform, "Find the parcel", 13f, new Color(0.86f, 0.86f, 0.9f, 1f));
            _i1.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
            _i2 = CreateText("i2", card1.transform, "Unclaimed", 18f, Color.white, bold: true);
            _i2.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            var div = CreateImage("Div", card1.transform, new Color(1, 1, 1, 0.18f));
            div.gameObject.AddComponent<LayoutElement>().preferredHeight = 1f;

            void AddStatRow(Transform p, out TMP_Text kTxt, out TMP_Text vTxt, string defK)
            {
                var rr = CreateRect("Row", p);
                rr.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
                var rl = rr.gameObject.AddComponent<HorizontalLayoutGroup>();
                rl.childControlWidth = true; rl.childControlHeight = true;
                kTxt = CreateText("K", rr, defK, 14f, Color.white);
                kTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                vTxt = CreateText("V", rr, "", 15f, Color.white, bold: true, align: TextAlignmentOptions.MidlineRight);
            }
            AddStatRow(card1.transform, out _i3, out _i4, "Parcel");
            AddStatRow(card1.transform, out _i8, out _i5, "Delivery");

            var card2 = CreateImage("Card2", infoRt, ColPanel);
            var c2Vl = card2.gameObject.AddComponent<VerticalLayoutGroup>();
            c2Vl.padding = new RectOffset(12, 12, 8, 8);
            c2Vl.childControlWidth = true; c2Vl.childControlHeight = true;
            AddStatRow(card2.transform, out _i6, out _i7, "Rocky");

            // Circular Powerup Cooldown Slot (#slot) right above minimap
            var slotRt = CreateRect("PowerupSlot", rt);
            slotRt.anchorMin = slotRt.anchorMax = slotRt.pivot = new Vector2(1f, 0f);
            slotRt.anchoredPosition = new Vector2(-74f, 174f);
            slotRt.sizeDelta = new Vector2(58f, 58f);
            _slotRoot = slotRt.gameObject;

            _slotRing = CreateImage("Ring", slotRt, ColGold, _spCircle);
            Stretch(_slotRing.rectTransform);
            _slotRing.type = UnityEngine.UI.Image.Type.Filled;
            _slotRing.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            _slotRing.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            _slotRing.fillClockwise = true;
            _slotRing.fillAmount = 1f;

            var slotInner = CreateImage("Inner", slotRt, JhatpatMath.HexSrgb("#15161c"), _spCircle);
            Stretch(slotInner.rectTransform, 4, 4, 4, 4);

            _slotIcon = CreateImage("Icon", slotInner.transform, Color.white);
            _slotIcon.rectTransform.anchorMin = _slotIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _slotIcon.rectTransform.sizeDelta = new Vector2(36f, 36f);
            _slotRoot.SetActive(false);

            // Live Circular Minimap (#map)
            var mapRt = CreateRect("Minimap", rt);
            mapRt.anchorMin = mapRt.anchorMax = mapRt.pivot = new Vector2(1f, 0f);
            mapRt.anchoredPosition = new Vector2(-30f, 20f);
            mapRt.sizeDelta = new Vector2(146f, 146f);
            _minimapImg = mapRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _minimapImg.texture = _game.Minimap.Texture;
            _minimapImg.raycastTarget = false;

            // Speedometer (#spd)
            var spdRt = CreateRect("Speedometer", rt);
            spdRt.anchorMin = spdRt.anchorMax = spdRt.pivot = new Vector2(0f, 0f);
            spdRt.anchoredPosition = new Vector2(30f, 22f);
            spdRt.sizeDelta = new Vector2(200f, 56f);
            _spdRect = spdRt;
            _kmhText = CreateText("Kmh", spdRt, "0 <size=16>km/h</size>", 46f, Color.white, bold: true);
            Stretch(_kmhText.rectTransform);
            _kmhText.outlineWidth = 0.1f;
            _kmhText.outlineColor = new Color(0, 0, 0, 0.55f);

            // Stats badge (#stats)
            var stImg = CreateImage("StatsBadge", rt, ColPanel);
            stImg.rectTransform.anchorMin = stImg.rectTransform.anchorMax = stImg.rectTransform.pivot = new Vector2(0f, 1f);
            stImg.rectTransform.anchoredPosition = new Vector2(18f, -16f);
            var stHl = stImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            stHl.padding = new RectOffset(10, 10, 6, 6);
            var stFit = stImg.gameObject.AddComponent<ContentSizeFitter>();
            stFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            stFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _statsText = CreateText("Txt", stImg.transform, "60 fps", 13f, Color.white);
            _statsPanel = stImg.gameObject;
            _statsPanel.SetActive(false);

            // Pause button (#pbtn)
            var pbImg = CreateImage("PauseBtn", rt, new Color(16f / 255f, 17f / 255f, 20f / 255f, 0.85f), null, true);
            _pauseBtnRect = pbImg.rectTransform;
            _pauseBtnRect.anchorMin = _pauseBtnRect.anchorMax = _pauseBtnRect.pivot = new Vector2(0f, 1f);
            _pauseBtnRect.anchoredPosition = new Vector2(18f, -16f);
            _pauseBtnRect.sizeDelta = new Vector2(44f, 44f);
            var pbBtn = pbImg.gameObject.AddComponent<UnityEngine.UI.Button>();
            pbBtn.targetGraphic = pbImg;
            pbBtn.onClick.AddListener(() => _game.SetPause(true));
            var pbIcon = CreateImage("Icon", pbImg.transform, Color.white, _spPause);
            pbIcon.rectTransform.anchorMin = pbIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            pbIcon.rectTransform.sizeDelta = new Vector2(22f, 22f);

            // Touch Controls Overlay (#touch)
            var touchRt = CreateRect("TouchControls", rt);
            Stretch(touchRt);
            _touchRoot = touchRt.gameObject;

            void MakeTouchBtn(string id, string label, float fontSize, Color textCol, Vector2 anchor, Vector2 pos)
            {
                var rim = CreateImage("Touch_" + id, touchRt, new Color(1f, 1f, 1f, 0.35f), _spCircle);
                rim.rectTransform.anchorMin = rim.rectTransform.anchorMax = anchor;
                rim.rectTransform.pivot = new Vector2(anchor.x, 0f);
                rim.rectTransform.anchoredPosition = pos;
                rim.rectTransform.sizeDelta = new Vector2(76f, 76f);

                var fill = CreateImage("Fill", rim.transform, new Color(16f / 255f, 17f / 255f, 20f / 255f, 0.66f), _spCircle, true);
                Stretch(fill.rectTransform, 2, 2, 2, 2);
                var hold = fill.gameObject.AddComponent<TouchHoldButton>();
                hold.OnHoldChanged = down => _game.SetTouchInput(id, down);

                var t = CreateText("Lbl", fill.transform, label, fontSize, textCol, bold: true, align: TextAlignmentOptions.Center);
                Stretch(t.rectTransform);
            }

            MakeTouchBtn("l",     "◀",     28f, Color.white, Vector2.zero, new Vector2(18f, 26f));
            MakeTouchBtn("r",     "▶",     28f, Color.white, Vector2.zero, new Vector2(108f, 26f));
            MakeTouchBtn("dn",    "Brake", 15f, Color.white, new Vector2(1f, 0f), new Vector2(-190f, 26f));
            MakeTouchBtn("space", "Use",   15f, ColGold,     new Vector2(1f, 0f), new Vector2(-190f, 112f));
            _touchRoot.SetActive(false);

            _hudRoot.SetActive(false);
        }

        /* ==================== 5. Info Modal (Objectives/Powerups/Controls) ==================== */

        private void BuildInfoModal(Transform parent)
        {
            var scrim = CreateImage("InfoModal", parent, ColScrim, null, true);
            Stretch(scrim.rectTransform);
            var scrimBtn = scrim.gameObject.AddComponent<UnityEngine.UI.Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseInfoDialog);
            _infoRoot = scrim.gameObject;

            var card = CreateCreamCard("InfoCard", scrim.transform, 440f);
            _infoCardRect = (RectTransform)card.transform;
            _infoTitle = CreateText("Title", card.transform, "Objectives", 34f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _infoTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

            var bodyRt = CreateRect("Body", card.transform);
            var bvl = bodyRt.gameObject.AddComponent<VerticalLayoutGroup>();
            bvl.spacing = 8f; bvl.childControlWidth = true; bvl.childControlHeight = true;
            _infoBodyParent = bodyRt;

            MakeYellowBigBtn("GotIt", card.transform, "Got it", CloseInfoDialog);
            _infoRoot.SetActive(false);
        }

        public void OpenInfoDialog(string key)
        {
            for (int i = _infoBodyParent.childCount - 1; i >= 0; i--) Destroy(_infoBodyParent.GetChild(i).gameObject);
            if (_infoCardRect != null)
                _infoCardRect.sizeDelta = new Vector2(key == "dlg" ? 560f : 440f, _infoCardRect.sizeDelta.y);

            if (key == "dlg")
            {
                _infoTitle.text = "Dialogues";
                var entries = _game.MediaPack != null ? _game.MediaPack.Dialogues : Array.Empty<MediaDialogueEntry>();
                var subTxt = CreateText("DlgSub", _infoBodyParent,
                    entries.Count > 0
                        ? $"Tap Play to preview all {entries.Count} rider & powerup voices."
                        : "Loading rider voices...",
                    14f, ColMuted, align: TextAlignmentOptions.Center);
                subTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                // Proper uGUI ScrollView hierarchy: ScrollView -> Viewport (Image + RectMask2D) -> Content (VerticalLayoutGroup + ContentSizeFitter)
                var svRt = CreateRect("DialoguesScroll", _infoBodyParent);
                svRt.gameObject.AddComponent<LayoutElement>().preferredHeight = 360f;
                var scroll = svRt.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 32f;

                var vpImg = CreateImage("Viewport", svRt, new Color(0f, 0f, 0f, 0.04f), null, true);
                Stretch(vpImg.rectTransform, 0, 0, 12, 0);
                vpImg.gameObject.AddComponent<RectMask2D>();
                scroll.viewport = vpImg.rectTransform;

                // Subtle vertical Scrollbar (BottomToTop per Unity ScrollRect docs)
                var sbBg = CreateImage("Scrollbar", svRt, new Color(0.11f, 0.04f, 0.2f, 0.14f), null, true);
                sbBg.rectTransform.anchorMin = new Vector2(1f, 0f);
                sbBg.rectTransform.anchorMax = new Vector2(1f, 1f);
                sbBg.rectTransform.pivot = new Vector2(1f, 0.5f);
                sbBg.rectTransform.offsetMin = new Vector2(-8f, 0f);
                sbBg.rectTransform.offsetMax = Vector2.zero;

                var slideArea = CreateRect("SlidingArea", sbBg.transform);
                Stretch(slideArea, 0, 0, 0, 0);
                var handleImg = CreateImage("Handle", slideArea, new Color(0.11f, 0.04f, 0.2f, 0.65f), null, true);
                Stretch(handleImg.rectTransform);

                var sb = sbBg.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
                sb.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
                sb.handleRect = handleImg.rectTransform;
                sb.targetGraphic = handleImg;
                scroll.verticalScrollbar = sb;
                scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

                var content = CreateRect("Content", vpImg.transform);
                content.anchorMin = new Vector2(0f, 1f);
                content.anchorMax = new Vector2(1f, 1f);
                content.pivot = new Vector2(0.5f, 1f);
                content.anchoredPosition = Vector2.zero;
                content.sizeDelta = Vector2.zero;
                var cvl = content.gameObject.AddComponent<VerticalLayoutGroup>();
                cvl.padding = new RectOffset(6, 6, 6, 6);
                cvl.spacing = 6f;
                cvl.childControlWidth = true;
                cvl.childControlHeight = true;
                cvl.childForceExpandWidth = true;
                cvl.childForceExpandHeight = false;
                var csf = content.gameObject.AddComponent<ContentSizeFitter>();
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scroll.content = content;

                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    string clipId = e.id;

                    var rowBg = CreateImage("DlgRow_" + clipId, content, new Color(1f, 0.99f, 0.95f, 1f), null, false);
                    rowBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
                    var rhl = rowBg.gameObject.AddComponent<HorizontalLayoutGroup>();
                    rhl.padding = new RectOffset(10, 10, 6, 6);
                    rhl.spacing = 10f;
                    rhl.childAlignment = TextAnchor.MiddleCenter;
                    rhl.childControlWidth = true;
                    rhl.childControlHeight = true;
                    rhl.childForceExpandWidth = false;
                    rhl.childForceExpandHeight = false;

                    var textCol = CreateRect("TextCol", rowBg.transform);
                    var tcLe = textCol.gameObject.AddComponent<LayoutElement>();
                    tcLe.flexibleWidth = 1f;
                    tcLe.preferredHeight = 46f;
                    var tvl = textCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    tvl.spacing = 2f;
                    tvl.childControlWidth = true;
                    tvl.childControlHeight = true;
                    tvl.childForceExpandWidth = true;
                    tvl.childForceExpandHeight = false;

                    var titleLine = CreateText("Title", textCol, $"<b>{e.title}</b>  <size=12><color=#8a3a5e>{e.category}</color></size>", 15f, ColInk);
                    titleLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
                    var quoteLine = CreateText("Quote", textCol, e.text, 12.5f, ColMuted);
                    quoteLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                    var playBg = CreateImage("PlayBtn", rowBg.transform, ColPink, null, true);
                    var pLe = playBg.gameObject.AddComponent<LayoutElement>();
                    pLe.preferredWidth = 76f;
                    pLe.preferredHeight = 36f;
                    var playBtn = playBg.gameObject.AddComponent<UnityEngine.UI.Button>();
                    playBtn.targetGraphic = playBg;
                    var cb = playBtn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
                    cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                    playBtn.colors = cb;
                    playBtn.onClick.AddListener(() => _game.MediaPack?.PlayDialogue(clipId, true));

                    var pTxt = CreateText("Txt", playBg.transform, "Play", 18f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                    Stretch(pTxt.rectTransform);
                }

                scroll.verticalNormalizedPosition = 1f;
            }
            else if (key == "obj")
            {
                _infoTitle.text = "Objectives";
                (string h, string d)[] items = {
                    ("Race", "Reach the parcel first, then ride it to the green gate."),
                    ("Keep-away", "Hold the parcel longer than anyone in 2:30."),
                    ("Snatch", "Ride up beside the carrier, or hit them with a bomb."),
                    ("Stay up", "If you crash, the nearest rider grabs your parcel.")
                };
                foreach (var (h, d) in items)
                {
                    var sep = CreateImage("Sep", _infoBodyParent, new Color(0, 0, 0, 0.14f));
                    sep.gameObject.AddComponent<LayoutElement>().preferredHeight = 1f;
                    var t = CreateText("Item", _infoBodyParent, $"<b>{h}</b>\n{d}", 15f, ColInk);
                    t.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
                }
            }
            else if (key == "pow")
            {
                _infoTitle.text = "Powerups";
                foreach (var kind in new[] { PowerupKind.Wings, PowerupKind.Bomb, PowerupKind.Kaapi })
                {
                    var def = JhatpatConfig.Items[kind];
                    var row = CreateRect("Pw_" + kind, _infoBodyParent);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;
                    var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hl.spacing = 12f; hl.childAlignment = TextAnchor.MiddleLeft;
                    hl.childControlWidth = false; hl.childControlHeight = false;

                    var badge = CreateImage("Badge", row, JhatpatMath.HexSrgb("#1d1b30"), _spCircle);
                    badge.rectTransform.sizeDelta = new Vector2(54, 54);
                    var ic = CreateImage("Ic", badge.transform, Color.white, _spIcons[kind]);
                    ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    ic.rectTransform.sizeDelta = new Vector2(40, 40);

                    string desc = _game.TouchMode ? def.DescTouch : def.DescDesktop;
                    var t = CreateText("Txt", row, $"<b>{def.Name}</b>\n{desc}", 15f, ColInk);
                    t.rectTransform.sizeDelta = new Vector2(325, 56);
                }
            }
            else
            {
                _infoTitle.text = "Controls";
                (string k, string d)[] rows = _game.TouchMode
                    ? new[] { ("◀ ▶", "steer, the scooter speeds up by itself"), ("Use", "use your item (hold to aim a bomb)"), ("Brake", "slow down for traffic") }
                    : new[] { ("W A S D", "or arrow keys to ride"), ("Space", "use your item (hold to aim a bomb)"), ("Esc", "pause"), ("C", "change camera"), ("V", "zoom"), ("H", "horn"), ("M", "sound on or off") };
                foreach (var (k, d) in rows)
                {
                    var row = CreateRect("Key_" + k, _infoBodyParent);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
                    var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hl.spacing = 12f; hl.childAlignment = TextAnchor.MiddleLeft;
                    hl.childControlWidth = false; hl.childControlHeight = false;

                    var kb = CreateImage("Kbd", row, new Color(0.2f, 0.21f, 0.24f, 1f));
                    kb.rectTransform.sizeDelta = new Vector2(82, 24);
                    var kt = CreateText("KT", kb.transform, k, 13f, Color.white, bold: true, align: TextAlignmentOptions.Center);
                    Stretch(kt.rectTransform);

                    var dt = CreateText("DT", row, d, 15f, ColInk);
                    dt.rectTransform.sizeDelta = new Vector2(300, 26);
                }
            }

            _infoRoot.SetActive(true);
        }

        public void CloseInfoDialog()
        {
            _game?.MediaPack?.StopDialogue();
            if (_infoRoot != null) _infoRoot.SetActive(false);
        }

        /* ==================== 6. Pause Modal ==================== */

        private void BuildPauseModal(Transform parent)
        {
            var scrim = CreateImage("PauseModal", parent, ColScrim, null, true);
            Stretch(scrim.rectTransform);
            _pauseRoot = scrim.gameObject;

            var card = CreateCreamCard("PauseCard", scrim.transform, 300f);

            var h2 = CreateText("Title", card.transform, "Paused", 34f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            h2.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            var sub = CreateText("Sub", card.transform, "Bengaluru", 15f, ColMuted, align: TextAlignmentOptions.Center);
            sub.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            // Row of 3 dark buttons: Sound | Camera | Restart
            var row = CreateRect("Btns", card.transform);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;

            // Sound button
            var sBg = CreateImage("SoundBtn", row, ColInk, null, true);
            sBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 82f;
            _pSoundCg = sBg.gameObject.AddComponent<CanvasGroup>();
            sBg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => _game.ToggleSound());
            _pSoundTxt = CreateText("Txt", sBg.transform, "Sound", 17f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(_pSoundTxt.rectTransform);

            // Camera button
            var cBg = CreateImage("CamBtn", row, ColInk, null, true);
            cBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 104f;
            cBg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => _game.CycleCamera());
            var cHl = cBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            cHl.spacing = 6f; cHl.padding = new RectOffset(10, 10, 0, 0); cHl.childAlignment = TextAnchor.MiddleCenter;
            cHl.childControlWidth = false; cHl.childControlHeight = false;
            var cIc = CreateImage("Ic", cBg.transform, Color.white, _spCamera);
            cIc.preserveAspect = true;
            cIc.rectTransform.sizeDelta = new Vector2(18, 16);
            _pCamTxt = CreateText("Txt", cBg.transform, "Chase", 17f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _pCamTxt.rectTransform.sizeDelta = new Vector2(56, 32);

            // Restart button
            var rBg = CreateImage("RestartBtn", row, ColInk, null, true);
            rBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 46f;
            rBg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => _game.StartRace());
            var rIc = CreateImage("Ic", rBg.transform, Color.white, _spRestart);
            rIc.preserveAspect = true;
            rIc.rectTransform.anchorMin = rIc.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rIc.rectTransform.sizeDelta = new Vector2(20, 20);

            TMP_Text MakeShortcutRow(string k, string def, Action onClick)
            {
                var bg = CreateImage("Lk_" + k, card.transform, new Color(0, 0, 0, 0), null, true);
                bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
                bg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => onClick?.Invoke());
                var rhl = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
                rhl.spacing = 8f; rhl.childAlignment = TextAnchor.MiddleCenter;
                rhl.childControlWidth = false; rhl.childControlHeight = false;

                var kBg = CreateImage("Key", bg.transform, JhatpatMath.HexSrgb("#33353c"));
                kBg.rectTransform.sizeDelta = new Vector2(24, 22);
                var kt = CreateText("KT", kBg.transform, k, 13f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                Stretch(kt.rectTransform);

                var lbl = CreateText("Lbl", bg.transform, def, 17f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.MidlineLeft);
                lbl.rectTransform.sizeDelta = new Vector2(120, 30);
                return lbl;
            }

            _pZoomTxt  = MakeShortcutRow("V", "Zoom · Mid", () => _game.CycleZoom());
            _pGlowTxt  = MakeShortcutRow("G", "Glow · On",  () => _game.ToggleGlow());
            _pStatsTxt = MakeShortcutRow("I", "Stats · Off", () => _game.ToggleStats());

            MakeYellowBigBtn("ResumeBtn", card.transform, "Resume", () => _game.SetPause(false));
            MakeLinkBtn("MenuBtn", card.transform, "Main menu", () => _game.EnterMenu());

            _pauseRoot.SetActive(false);
        }

        public void RefreshPauseLabels()
        {
            if (_pZoomTxt == null) return;
            _pZoomTxt.text  = "Zoom · " + JhatpatConfig.ZoomNames[_game.ZoomIdx];
            _pGlowTxt.text  = "Glow · " + (_game.GlowOn ? "On" : "Off");
            _pStatsTxt.text = "Stats · " + (_game.StatsOn ? "On" : "Off");
            _pCamTxt.text   = JhatpatConfig.CamNames[_game.CamMode];
            _pSoundCg.alpha = _game.SoundOn ? 1f : 0.5f;
            _pSoundTxt.fontStyle = _game.SoundOn ? FontStyles.Italic : (FontStyles.Italic | FontStyles.Strikethrough);
        }

        /* ==================== 7. Results Modal ==================== */

        private void BuildResultsModal(Transform parent)
        {
            var scrim = CreateImage("ResultsModal", parent, ColScrim, null, true);
            Stretch(scrim.rectTransform);
            _resRoot = scrim.gameObject;

            var card = CreateCreamCard("ResCard", scrim.transform, 310f);
            _r1Text = CreateText("R1", card.transform, "Delivered!", 34f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _r1Text.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            _r2Text = CreateText("R2", card.transform, "", 15f, ColMuted, align: TextAlignmentOptions.Center);
            _r2Text.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var dl = CreateRect("StatsList", card.transform);
            var dvl = dl.gameObject.AddComponent<VerticalLayoutGroup>();
            dvl.spacing = 4f; dvl.childControlWidth = true; dvl.childControlHeight = true;
            _r3Parent = dl;

            MakeYellowBigBtn("RideAgain", card.transform, "Ride again", () => _game.StartRace());
            MakeLinkBtn("MainMenu", card.transform, "Main menu", () => _game.EnterMenu());

            _resRoot.SetActive(false);
        }

        private GameObject CreateCreamCard(string name, Transform parent, float width)
        {
            var card = CreateImage(name, parent, ColCream, null, true);
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0f);
            var vl = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(18, 18, 16, 18);
            vl.spacing = 8f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Gold 5px top accent bar
            var bar = CreateImage("GoldTop", rt, ColGoldBar);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, 5f);

            return card.gameObject;
        }

        private void MakeYellowBigBtn(string name, Transform parent, string label, Action onClick)
        {
            var bg = CreateImage(name, parent, ColYel, null, true);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = JhatpatMath.HexSrgb("#ffd93b");
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var t = CreateText("Txt", bg.transform, label, 24f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
        }

        private void MakeLinkBtn(string name, Transform parent, string label, Action onClick)
        {
            var bg = CreateImage(name, parent, new Color(0, 0, 0, 0), null, true);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            bg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => onClick?.Invoke());
            var t = CreateText("Txt", bg.transform, label, 17f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
        }

        /* ==================== Public State Updaters ==================== */

        public void ShowMenu()
        {
            _vigImg.gameObject.SetActive(false);
            _hudRoot.SetActive(false);
            _setupRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _resRoot.SetActive(false);
            _infoRoot.SetActive(false);
            _menuRoot.SetActive(true);
        }

        public void ShowSetup()
        {
            _menuRoot.SetActive(false);
            _hudRoot.SetActive(false);
            _setupRoot.SetActive(true);
            SyncSetupUI();
            if (_setupScroll != null) _setupScroll.verticalNormalizedPosition = 1f;
        }

        public void ShowRaceHud(bool touch)
        {
            _menuRoot.SetActive(false);
            _setupRoot.SetActive(false);
            _resRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _vigImg.gameObject.SetActive(true);
            _hudRoot.SetActive(true);
            _touchRoot.SetActive(touch);
            _spdRect.anchoredPosition = new Vector2(30f, touch ? 122f : 22f);
        }

        public void ShowPause(bool on)
        {
            if (_pauseRoot != null) _pauseRoot.SetActive(on);
        }

        public void ClearRaceOverlays()
        {
            _topPanel?.SetActive(false);
            _shoutPanel?.SetActive(false);
            _turnPanel?.SetActive(false);
            _labPanel?.SetActive(false);
            _slotRoot?.SetActive(false);
            if (_countText != null) _countText.text = "";
        }

        public void ShowTopMessage(string boldTitle, string sub, PowerupKind? item)
        {
            if (_topPanel == null) return;
            bool hasItem = item.HasValue && _spIcons.ContainsKey(item.Value);
            _topIconImg.gameObject.SetActive(hasItem);
            if (hasItem) _topIconImg.sprite = _spIcons[item.Value];
            _topText.alignment = hasItem ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            _topText.text = $"<b>{boldTitle}</b>\n<size=14><color=#d9d9e0>{sub}</color></size>";
            _topPanel.SetActive(true);
        }

        public void HideTopMessage() => _topPanel?.SetActive(false);
        public void SetCountdown(string txt) { if (_countText != null) _countText.text = txt; }
        public void ShowShout(string txt) { if (_shoutPanel != null) { _shoutText.text = txt; _shoutPanel.SetActive(true); } }
        public void HideShout() => _shoutPanel?.SetActive(false);
        public void SetInfoVisible(bool on) => _infoHudRoot?.SetActive(on);

        public void SetTurnIndicator(bool on, bool right, string label)
        {
            if (_turnPanel == null) return;
            _turnPanel.SetActive(on);
            if (!on) return;
            _turnRight = right;
            _turnText.text = label;
            _turnText.transform.SetSiblingIndex(right ? 0 : 1);
            for (int i = 0; i < 3; i++)
                _turnChevs[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, right ? 0f : 180f);
        }

        public void SetPickupLabel(bool on, string text, Vector2 screenPos)
        {
            if (_labPanel == null) return;
            _labPanel.SetActive(on);
            if (!on) return;
            _labText.text = text;
            // Convert screen pixels to Canvas space
            float sx = screenPos.x / Mathf.Max(1, Screen.width);
            float sy = screenPos.y / Mathf.Max(1, Screen.height);
            var canvasRt = (RectTransform)_canvas.transform;
            var labRt = (RectTransform)_labPanel.transform;
            labRt.anchoredPosition = new Vector2(sx * canvasRt.rect.width, sy * canvasRt.rect.height);
        }

        public void SetPowerupSlot(PowerupKind kind, float pct)
        {
            if (_slotRoot == null) return;
            if (kind == PowerupKind.None) { _slotRoot.SetActive(false); return; }
            _slotRoot.SetActive(true);
            _slotRing.fillAmount = Mathf.Clamp01(pct);
            if (_spIcons.TryGetValue(kind, out var sp)) _slotIcon.sprite = sp;
        }

        public void SetSpeed(int kmh)
        {
            if (_kmhText != null) _kmhText.text = $"{kmh} <size=16>km/h</size>";
        }

        public void SetRaceInfo(string i1, string i2, string i3, string i4, string i8, string i5, string i6, string i7)
        {
            if (_i1 == null) return;
            _i1.text = i1; _i2.text = i2; _i3.text = i3; _i4.text = i4;
            _i8.text = i8; _i5.text = i5; _i6.text = i6; _i7.text = i7;
        }

        public void SetStatsVisible(bool on)
        {
            if (_statsPanel != null) _statsPanel.SetActive(on);
            if (_pauseBtnRect != null) _pauseBtnRect.anchoredPosition = new Vector2(18f, on ? -52f : -16f);
        }

        public void SetStatsText(string s)
        {
            if (_statsText != null) _statsText.text = s;
        }

        public void ShowResults(string h, string sub, List<(string k, string v)> rows)
        {
            _r1Text.text = h;
            _r2Text.text = sub;
            for (int i = _r3Parent.childCount - 1; i >= 0; i--) Destroy(_r3Parent.GetChild(i).gameObject);

            foreach (var (k, v) in rows)
            {
                var row = CreateRect("Stat", _r3Parent);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
                var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.childControlWidth = true; hl.childControlHeight = true;
                var kt = CreateText("K", row, k, 15f, ColInk);
                kt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                CreateText("V", row, v, 15f, ColInk, bold: true, align: TextAlignmentOptions.MidlineRight);
            }

            _resRoot.SetActive(true);
        }
    }
}
