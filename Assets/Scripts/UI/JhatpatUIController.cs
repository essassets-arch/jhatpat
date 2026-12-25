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
    /// Complete comic-styled uGUI + TextMeshPro interface for Jhatpat Rush:
    /// Home Menu (Objectives / Powerups / Controls / Dialogues),
    /// Rider Setup (8 Bengaluru routes with Prev/Next/Random, Deathmatch Area & Match Length, Night/Day),
    /// First-Time Powerups Tutorial, In-Race HUD + Kesari Splatter / Bhulaa Reversed / Impact FX Overlays,
    /// Touch Controls (with Punch), Pause Overlay, and Results Overlay.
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
        private Sprite _spKesariSplat, _spBhulaaVig;
        private readonly Dictionary<PowerupKind, Sprite> _spIcons = new Dictionary<PowerupKind, Sprite>();

        // Palette constants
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

        // Info / Tutorial modal refs
        private RectTransform _infoCardRect;
        private TMP_Text _infoTitle;
        private Transform _infoBodyParent;
        private TMP_Text _infoCloseBtnTxt;
        private Action _onInfoModalClose;

        // Setup refs
        private TMP_InputField _nameInput;
        private TMP_Text _nameLenText;
        private GameObject _routeBox, _arenaBox, _trafRowObj;
        private UnityEngine.UI.RawImage _routePreviewImg;
        private TMP_Text _routeCounterTxt, _routeNameTxt, _routeSubTxt;
        private TMP_Text _arenaNameTxt;
        private readonly List<(UnityEngine.UI.Image bg, TMP_Text txt)> _matchLenBtns = new List<(UnityEngine.UI.Image, TMP_Text)>();
        private readonly List<(UnityEngine.UI.Image bg, TMP_Text label, GameObject check)> _brandCards = new List<(UnityEngine.UI.Image, TMP_Text, GameObject)>();
        private readonly List<(UnityEngine.UI.Image bg, TMP_Text label, TMP_Text sub, GameObject check)> _modeCards = new List<(UnityEngine.UI.Image, TMP_Text, TMP_Text, GameObject)>();
        private UnityEngine.UI.Image _dayNight0Bg, _dayNight1Bg;
        private TMP_Text _dayNight0Txt, _dayNight1Txt;
        private UnityEngine.UI.Image _swTrafBg, _swMusicBg;
        private RectTransform _swTrafKnob, _swMusicKnob;
        private TMP_Text _swTrafTxt, _swMusicTxt;
        private ScrollRect _setupScroll;

        // HUD & Screen FX refs
        private CanvasGroup _kesariCg;
        private readonly List<RectTransform> _kesariBlobs = new List<RectTransform>();
        private UnityEngine.UI.Image _bhulaaVigImg;
        private GameObject _bhulaaPill;
        private TMP_Text _bhulaaTxt;
        private UnityEngine.UI.Image _impactFlashImg;
        private float _impactFlashAlpha;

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

            _spCircle      = LoadSprite("ui_circle");
            _spCheck       = LoadSprite("ui_check");
            _spVig         = LoadSprite("ui_vignette");
            _spMenuGrad    = LoadSprite("ui_menu_grad");
            _spSetupBg     = LoadSprite("ui_setup_bg");
            _spFlag        = LoadSprite("ui_flag");
            _spBolt        = LoadSprite("ui_bolt");
            _spGamepad     = LoadSprite("ui_gamepad");
            _spPlay        = LoadSprite("ui_play");
            _spArrow       = LoadSprite("ui_arrow");
            _spCamera      = LoadSprite("ui_camera");
            _spRestart     = LoadSprite("ui_restart");
            _spPause       = LoadSprite("ui_pause");
            _spChevron     = LoadSprite("ui_chevron");
            _spKesariSplat = LoadSprite("fx_kesari_splat");
            _spBhulaaVig   = LoadSprite("fx_bhulaa_vignette");

            foreach (var kv in JhatpatConfig.Items)
                _spIcons[kv.Key] = LoadSprite("icon_" + kv.Value.Key);
        }

        public void BuildAndBind(JhatpatGameController game)
        {
            _game = game;
            LoadFontsAndSprites();
            EnsureEventSystem();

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
            float dt = Time.unscaledDeltaTime;

            // Animate turn chevrons
            if (_turnPanel != null && _turnPanel.activeSelf)
            {
                float t = Time.unscaledTime;
                for (int i = 0; i < 3; i++)
                {
                    float delay = _turnRight ? i * 0.1f : (2 - i) * 0.1f;
                    float phase = ((t - delay) / 0.6f) % 1f;
                    if (phase < 0f) phase += 1f;
                    float wave = 1f - Mathf.Abs(phase * 2f - 1f);
                    Color c = ColGold; c.a = Mathf.Lerp(1f, 0.25f, wave);
                    _turnChevs[i].color = c;
                }
            }

            // Gentle downward drip on active Kesari splatter blobs
            if (_kesariCg != null && _kesariCg.alpha > 0.01f)
            {
                for (int i = 0; i < _kesariBlobs.Count; i++)
                {
                    var b = _kesariBlobs[i];
                    b.anchoredPosition += new Vector2(0f, -(10f + (i % 3) * 6f) * dt);
                }
            }

            // Pulse Bhulaa reversed steering border
            if (_bhulaaVigImg != null && _bhulaaVigImg.gameObject.activeSelf)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f);
                _bhulaaVigImg.color = new Color(1f, 1f, 1f, pulse);
            }

            // Decay combat impact screen flash
            if (_impactFlashImg != null && _impactFlashAlpha > 0f)
            {
                _impactFlashAlpha = Mathf.Max(0f, _impactFlashAlpha - dt * 2.4f);
                Color fc = _impactFlashImg.color;
                fc.a = _impactFlashAlpha;
                _impactFlashImg.color = fc;
                if (_impactFlashAlpha <= 0f) _impactFlashImg.gameObject.SetActive(false);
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

            var sh = CreateImage("Shadow", holder, ColMenuInk);
            Stretch(sh.rectTransform, 5, -5, -5, 5);
            sh.gameObject.AddComponent<SkewGraphic>().skewXDegrees = -7f;

            var border = CreateImage("Border", holder, ColMenuInk);
            Stretch(border.rectTransform);
            border.gameObject.AddComponent<SkewGraphic>().skewXDegrees = -7f;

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

        private (ScrollRect scroll, RectTransform content) CreateScrollView(string name, Transform parent, float height)
        {
            var svRt = CreateRect(name, parent);
            svRt.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var scroll = svRt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            var vpImg = CreateImage("Viewport", svRt, new Color(0f, 0f, 0f, 0.03f), null, true);
            Stretch(vpImg.rectTransform, 0, 0, 12, 0);
            vpImg.gameObject.AddComponent<RectMask2D>();
            scroll.viewport = vpImg.rectTransform;

            var sbBg = CreateImage("Scrollbar", svRt, new Color(0.11f, 0.04f, 0.2f, 0.14f), null, true);
            sbBg.rectTransform.anchorMin = new Vector2(1f, 0f);
            sbBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            sbBg.rectTransform.pivot = new Vector2(1f, 0.5f);
            sbBg.rectTransform.offsetMin = new Vector2(-8f, 0f);
            sbBg.rectTransform.offsetMax = Vector2.zero;

            var slideArea = CreateRect("SlidingArea", sbBg.transform);
            Stretch(slideArea);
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

            return (scroll, content);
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

            var grad = CreateImage("MenuGrad", rt, Color.white, _spMenuGrad, false);
            Stretch(grad.rectTransform);

            // Top-left nav bar
            var navRt = CreateRect("NavBar", rt);
            navRt.anchorMin = navRt.anchorMax = navRt.pivot = new Vector2(0f, 1f);
            navRt.anchoredPosition = new Vector2(76f, -24f);
            navRt.gameObject.AddComponent<UnityEngine.UI.Image>().color = ColMenuInk;
            var navH = navRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            navH.spacing = 0f;
            navH.childControlWidth = true; navH.childControlHeight = true;
            navH.childForceExpandWidth = false; navH.childForceExpandHeight = false;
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
                bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
                var h = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(18, 18, 0, 0);
                h.spacing = 9f;
                h.childAlignment = TextAnchor.MiddleCenter;
                h.childControlWidth = true; h.childControlHeight = true;
                h.childForceExpandWidth = false; h.childForceExpandHeight = false;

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
                t.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            }

            AddNavBtn("obj", "Objectives", _spFlag);
            AddNavBtn("pow", "Powerups", _spBolt);
            AddNavBtn("con", "Controls", _spGamepad);
            AddNavBtn("dlg", "Dialogues", _spPlay);

            // Hero Stack
            var stack = CreateRect("HeroStack", rt);
            stack.anchorMin = stack.anchorMax = stack.pivot = new Vector2(0f, 0.5f);
            stack.anchoredPosition = new Vector2(76f, -14f);
            stack.sizeDelta = new Vector2(460f, 470f);

            var titleBox = CreateRect("TitleLogo", stack);
            titleBox.anchorMin = titleBox.anchorMax = titleBox.pivot = new Vector2(0f, 1f);
            titleBox.anchoredPosition = Vector2.zero;
            titleBox.sizeDelta = new Vector2(450f, 228f);
            titleBox.localRotation = Quaternion.Euler(0f, 0f, 5f);

            void MakeTitleWord(string word, Vector2 pos, Color fillCol)
            {
                var sh = CreateText(word + "_Sh", titleBox, word, 114f, ColMenuInk, bangers: true, italic: true);
                sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = sh.rectTransform.pivot = new Vector2(0f, 1f);
                sh.rectTransform.anchoredPosition = pos + new Vector2(6f, -7f);
                sh.rectTransform.sizeDelta = new Vector2(450f, 118f);
                sh.outlineWidth = 0.28f; sh.outlineColor = ColMenuInk;

                var main = CreateText(word, titleBox, word, 114f, fillCol, bangers: true, italic: true);
                main.rectTransform.anchorMin = main.rectTransform.anchorMax = main.rectTransform.pivot = new Vector2(0f, 1f);
                main.rectTransform.anchoredPosition = pos;
                main.rectTransform.sizeDelta = new Vector2(450f, 118f);
                main.outlineWidth = 0.28f; main.outlineColor = ColMenuInk;
            }
            MakeTitleWord("Jhatpat", new Vector2(0f, 0f), ColMenuCr);
            MakeTitleWord("Rush",    new Vector2(44f, -104f), ColHotPink);

            var tag = CreateText("Tagline", stack, "One parcel. Mad riders. Full chaos.", 27f, ColMenuInk, bangers: true, italic: true);
            tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = tag.rectTransform.pivot = new Vector2(0f, 1f);
            tag.rectTransform.anchoredPosition = new Vector2(4f, -242f);
            tag.rectTransform.sizeDelta = new Vector2(440f, 38f);

            var bPlay = CreateComicActionButton("PlayBtn", stack, "Race against bots", ColPink, Color.white, _spPlay, _spArrow, 400f, 66f, () => _game.OpenSetup());
            var bPlayRt = (RectTransform)bPlay.transform.parent;
            bPlayRt.anchorMin = bPlayRt.anchorMax = bPlayRt.pivot = new Vector2(0f, 1f);
            bPlayRt.anchoredPosition = new Vector2(4f, -296f);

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

            var scrollGo = CreateRect("SetupScroll", rt);
            Stretch(scrollGo);
            _setupScroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            _setupScroll.horizontal = false;
            _setupScroll.vertical = true;
            _setupScroll.scrollSensitivity = 36f;

            var vp = CreateRect("Viewport", scrollGo);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            _setupScroll.viewport = vp;

            var content = CreateRect("Content", vp);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(680f, 0f);
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(16, 16, 22, 36);
            vl.spacing = 10f;
            vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _setupScroll.content = content;

            backHolder.SetAsLastSibling();

            var h2 = CreateText("Heading", content, "Pick your <color=#b3124c>rider</color>", 56f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            h2.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            RectTransform MakeHeaderRow(string title, out TMP_Text rightTxt)
            {
                var r = CreateRect("Hdr_" + title, content);
                r.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
                var hl = r.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.childAlignment = TextAnchor.MiddleCenter;
                hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;

                var lt = CreateText("Title", r, title, 25f, ColMenuInk, bangers: true, italic: true);
                lt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                rightTxt = CreateText("Right", r, "", 16f, ColMenuInk, bold: false, align: TextAlignmentOptions.MidlineRight);
                rightTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;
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

            // Delivery Crew (3x2)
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
                rawRt.anchoredPosition = Vector2.zero; rawRt.sizeDelta = new Vector2(0, 96f);
                var raw = rawRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
                raw.texture = _game.CrewPortraits[i];
                raw.raycastTarget = false;

                var lbl = CreateText("Name", bgCard.transform, JhatpatConfig.Crews[i].BrandName, 22f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                lbl.rectTransform.anchorMin = new Vector2(0, 0); lbl.rectTransform.anchorMax = new Vector2(1, 0); lbl.rectTransform.pivot = new Vector2(0.5f, 0);
                lbl.rectTransform.anchoredPosition = new Vector2(0, 4f); lbl.rectTransform.sizeDelta = new Vector2(0, 32f);

                var chk = CreateImage("Check", bgCard.transform, Color.white, _spCheck);
                chk.rectTransform.anchorMin = chk.rectTransform.anchorMax = chk.rectTransform.pivot = new Vector2(1, 1);
                chk.rectTransform.anchoredPosition = new Vector2(-6, -6); chk.rectTransform.sizeDelta = new Vector2(26, 26);

                _brandCards.Add((bgCard, lbl, chk.gameObject));
            }

            // Mode header + Night/Day
            var modeHdr = CreateRect("ModeHeader", content);
            modeHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var mhl = modeHdr.gameObject.AddComponent<HorizontalLayoutGroup>();
            mhl.childAlignment = TextAnchor.MiddleCenter;
            mhl.childControlWidth = true; mhl.childControlHeight = true; mhl.childForceExpandWidth = false;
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

            // Modes (Race / Deathmatch)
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
                chk.rectTransform.anchoredPosition = new Vector2(-7, -7); chk.rectTransform.sizeDelta = new Vector2(26, 26);

                _modeCards.Add((card, t, s, chk.gameObject));
            }
            AddModeCard(false, "Race",       "Grab the parcel and deliver it first");
            AddModeCard(true,  "Deathmatch", "Hold the parcel longest · Faster combat");

            // 8-Route Bengaluru Selector Card (Single clean Prev/Next + Random — ZERO duplicate controls!)
            var rbRt = CreateRect("RouteBox", content);
            var rbV = rbRt.gameObject.AddComponent<VerticalLayoutGroup>();
            rbV.spacing = 8f; rbV.childControlWidth = true; rbV.childControlHeight = true;
            _routeBox = rbRt.gameObject;

            var rTop = CreateRect("RouteHdrRow", rbRt);
            rTop.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;
            var rTopHl = rTop.gameObject.AddComponent<HorizontalLayoutGroup>();
            rTopHl.childAlignment = TextAnchor.MiddleCenter;
            rTopHl.childControlWidth = true; rTopHl.childControlHeight = true; rTopHl.childForceExpandWidth = false;

            _routeCounterTxt = CreateText("RouteHdr", rTop, "Bengaluru · Route 3 of 8", 24f, ColMenuInk, bangers: true, italic: true);
            _routeCounterTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var rndBg = CreateImage("RandomRouteBtn", rTop, ColMenuInk, null, true);
            rndBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 104f;
            rndBg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() =>
            {
                int next = (_game.Setup.route + UnityEngine.Random.Range(1, JhatpatConfig.Routes.Length)) % JhatpatConfig.Routes.Length;
                _game.Setup.route = next;
                SyncSetupUI();
            });
            var rndTxt = CreateText("Txt", rndBg.transform, "Random", 18f, ColGold, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(rndTxt.rectTransform);

            var rCardBorder = CreateImage("RouteCardBorder", rbRt, ColMenuInk);
            rCardBorder.gameObject.AddComponent<LayoutElement>().preferredHeight = 228f;
            var rCard = CreateImage("RouteCard", rCardBorder.transform, ColMenuCr);
            Stretch(rCard.rectTransform, 3, 3, 3, 3);
            var rCardVl = rCard.gameObject.AddComponent<VerticalLayoutGroup>();
            rCardVl.childControlWidth = true; rCardVl.childControlHeight = true; rCardVl.childForceExpandHeight = false;

            var rMapRt = CreateRect("MapPreview", rCard.transform);
            rMapRt.gameObject.AddComponent<LayoutElement>().preferredHeight = 148f;
            _routePreviewImg = rMapRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _routePreviewImg.raycastTarget = false;

            var rCap = CreateRect("RouteCap", rCard.transform);
            rCap.gameObject.AddComponent<LayoutElement>().preferredHeight = 74f;
            var rCapHl = rCap.gameObject.AddComponent<HorizontalLayoutGroup>();
            rCapHl.padding = new RectOffset(10, 10, 8, 8);
            rCapHl.spacing = 10f;
            rCapHl.childAlignment = TextAnchor.MiddleCenter;
            rCapHl.childControlWidth = true; rCapHl.childControlHeight = true; rCapHl.childForceExpandWidth = false;

            void MakeStepArrow(string nm, Transform p, string glyph, Action onClick)
            {
                var ab = CreateImage(nm, p, ColYel, null, true);
                var ale = ab.gameObject.AddComponent<LayoutElement>();
                ale.preferredWidth = 52f; ale.preferredHeight = 50f;
                var btn = ab.gameObject.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = ab;
                btn.onClick.AddListener(() => onClick?.Invoke());
                var at = CreateText("G", ab.transform, glyph, 24f, ColMenuInk, bold: true, align: TextAlignmentOptions.Center);
                Stretch(at.rectTransform);
            }

            MakeStepArrow("PrevRoute", rCap, "◀", () =>
            {
                int n = JhatpatConfig.Routes.Length;
                _game.Setup.route = (_game.Setup.route + n - 1) % n;
                SyncSetupUI();
            });

            var nameBox = CreateRect("NameBox", rCap);
            nameBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var nbVl = nameBox.gameObject.AddComponent<VerticalLayoutGroup>();
            nbVl.childControlWidth = true; nbVl.childControlHeight = true;
            _routeNameTxt = CreateText("RName", nameBox, "Lake Circuit", 28f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _routeNameTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
            _routeSubTxt = CreateText("RSub", nameBox, "HSR Layout → Bellandur · 5.0 km", 14.5f, ColMuted, bold: true, align: TextAlignmentOptions.Center);
            _routeSubTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

            MakeStepArrow("NextRoute", rCap, "▶", () =>
            {
                _game.Setup.route = (_game.Setup.route + 1) % JhatpatConfig.Routes.Length;
                SyncSetupUI();
            });

            // Deathmatch Area + Match Length Box (shown only when Deathmatch selected!)
            var abRt = CreateRect("ArenaBox", content);
            var abV = abRt.gameObject.AddComponent<VerticalLayoutGroup>();
            abV.spacing = 10f; abV.childControlWidth = true; abV.childControlHeight = true;
            _arenaBox = abRt.gameObject;

            var aHdr = CreateText("ArenaHdr", abRt, "Bengaluru deathmatch area", 24f, ColMenuInk, bangers: true, italic: true);
            aHdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

            var aBorder = CreateImage("ArenaCardBorder", abRt, ColMenuInk);
            aBorder.gameObject.AddComponent<LayoutElement>().preferredHeight = 62f;
            var aCard = CreateImage("ArenaCard", aBorder.transform, ColMenuCr);
            Stretch(aCard.rectTransform, 3, 3, 3, 3);
            var aHl = aCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            aHl.padding = new RectOffset(8, 8, 6, 6); aHl.spacing = 10f;
            aHl.childAlignment = TextAnchor.MiddleCenter;
            aHl.childControlWidth = true; aHl.childControlHeight = true; aHl.childForceExpandWidth = false;

            MakeStepArrow("PrevArena", aCard.transform, "◀", () =>
            {
                int n = JhatpatConfig.Arenas.Length;
                _game.Setup.arena = (_game.Setup.arena + n - 1) % n;
                SyncSetupUI();
            });
            _arenaNameTxt = CreateText("ArenaName", aCard.transform, "HSR Layout", 26f, ColMenuInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _arenaNameTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            MakeStepArrow("NextArena", aCard.transform, "▶", () =>
            {
                _game.Setup.arena = (_game.Setup.arena + 1) % JhatpatConfig.Arenas.Length;
                SyncSetupUI();
            });

            // Match Length Row
            var mlRow = CreateRect("MatchLenRow", abRt);
            mlRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var mlHl = mlRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mlHl.childAlignment = TextAnchor.MiddleCenter;
            mlHl.childControlWidth = true; mlHl.childControlHeight = true; mlHl.childForceExpandWidth = false;
            var mlLbl = CreateText("Lbl", mlRow, "Match length", 24f, ColMenuInk, bangers: true, italic: true);
            mlLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var mlSegOuter = CreateImage("MlOuter", mlRow, ColMenuInk);
            mlSegOuter.gameObject.AddComponent<LayoutElement>().preferredWidth = 248f;
            var mlSeg = CreateRect("MlRow", mlSegOuter.transform);
            Stretch(mlSeg, 3, 3, 3, 3);
            var mlShl = mlSeg.gameObject.AddComponent<HorizontalLayoutGroup>();
            mlShl.childControlWidth = true; mlShl.childControlHeight = true; mlShl.childForceExpandWidth = true;

            _matchLenBtns.Clear();
            for (int i = 0; i < JhatpatConfig.MatchLengthLabels.Length; i++)
            {
                int idx = i;
                _matchLenBtns.Add(MakeSegBtn(JhatpatConfig.MatchLengthLabels[i], mlSeg, () => { _game.Setup.matchLenIdx = idx; SyncSetupUI(); }));
            }

            // Traffic & Music Switches
            (_swTrafBg, _swTrafKnob, _swTrafTxt, _trafRowObj) = MakeSwitchRow("Traffic", content, () => { _game.Setup.trafOn = !_game.Setup.trafOn; SyncSetupUI(); });
            (_swMusicBg, _swMusicKnob, _swMusicTxt, _)        = MakeSwitchRow("Music", content, () => { _game.Setup.musicOn = !_game.Setup.musicOn; SyncSetupUI(); _game.OnMusicPrefChanged(); });

            var spacer = CreateRect("Spacer", content);
            spacer.gameObject.AddComponent<LayoutElement>().preferredHeight = 8f;

            var goBtn = CreateComicActionButton("StartRaceBtn", content, "Start race", ColPink, Color.white, null, _spFlag, 640f, 66f, () => _game.StartRace());
            goBtn.transform.parent.gameObject.AddComponent<LayoutElement>().preferredHeight = 66f;
        }

        private (UnityEngine.UI.Image, TMP_Text) MakeSegBtn(string label, Transform parent, Action onClick)
        {
            var bg = CreateImage("Seg_" + label, parent, ColMenuCr, null, true);
            var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txt = CreateText("Txt", bg.transform, label, 15f, ColMenuInk, bold: true, align: TextAlignmentOptions.Center);
            Stretch(txt.rectTransform);
            return (bg, txt);
        }

        private (UnityEngine.UI.Image, RectTransform, TMP_Text, GameObject) MakeSwitchRow(string label, Transform parent, Action onToggle)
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
            knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0f, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(28f, 28f);

            return (swBg, knob.rectTransform, swTxt, r.gameObject);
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

            for (int i = 0; i < _modeCards.Count; i++)
            {
                bool sel = (i == 1) == s.keep;
                _modeCards[i].bg.color = sel ? ColMenuInk : ColMenuCr;
                _modeCards[i].label.color = sel ? ColGold : ColMenuInk;
                _modeCards[i].sub.color = sel ? Color.white : ColMenuInk;
                _modeCards[i].check.SetActive(sel);
            }

            // Active Route card update
            int ri = Mathf.Clamp(s.route, 0, JhatpatConfig.Routes.Length - 1);
            var rDef = JhatpatConfig.Routes[ri];
            if (_routePreviewImg != null && _game.RoutePreviews != null && ri < _game.RoutePreviews.Length)
                _routePreviewImg.texture = _game.RoutePreviews[ri];
            if (_routeCounterTxt != null) _routeCounterTxt.text = $"Bengaluru · Route {ri + 1} of {JhatpatConfig.Routes.Length}";
            if (_routeNameTxt != null) _routeNameTxt.text = rDef.Name;
            if (_routeSubTxt != null) _routeSubTxt.text = $"{rDef.From} → {rDef.Dest} · {rDef.Km:0.##} km";

            // Active Arena & Match Length update
            int ai = Mathf.Clamp(s.arena, 0, JhatpatConfig.Arenas.Length - 1);
            if (_arenaNameTxt != null) _arenaNameTxt.text = JhatpatConfig.Arenas[ai];
            for (int i = 0; i < _matchLenBtns.Count; i++)
            {
                bool sel = i == s.matchLenIdx;
                _matchLenBtns[i].bg.color = sel ? ColMenuInk : ColMenuCr;
                _matchLenBtns[i].txt.color = sel ? ColGold : ColMenuInk;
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
            _arenaBox.SetActive(s.keep);
            if (_trafRowObj != null) _trafRowObj.SetActive(!s.keep);
            _game.SaveSetup();
        }

        /* ==================== 4. In-Race HUD & Screen FX ==================== */

        private void BuildRaceHud(Transform parent)
        {
            var rt = CreateRect("RaceHud", parent);
            Stretch(rt);
            _hudRoot = rt.gameObject;

            // --- Screen FX Layer (behind HUD controls) ---
            // 1. Kesari Pichkari Splatter Overlay
            var kesariRt = CreateRect("KesariSplatterFx", rt);
            Stretch(kesariRt);
            _kesariCg = kesariRt.gameObject.AddComponent<CanvasGroup>();
            _kesariCg.alpha = 0f;
            _kesariCg.blocksRaycasts = false;
            _kesariCg.interactable = false;
            _kesariBlobs.Clear();
            Vector2[] blobAnchors = {
                new Vector2(0.18f, 0.72f), new Vector2(0.45f, 0.62f), new Vector2(0.76f, 0.74f),
                new Vector2(0.28f, 0.36f), new Vector2(0.62f, 0.42f), new Vector2(0.84f, 0.32f),
                new Vector2(0.50f, 0.25f), new Vector2(0.14f, 0.50f), new Vector2(0.70f, 0.58f)
            };
            float[] blobSizes = { 250f, 290f, 240f, 260f, 280f, 230f, 245f, 215f, 265f };
            for (int i = 0; i < blobAnchors.Length; i++)
            {
                var bi = CreateImage("Splat_" + i, kesariRt, Color.white, _spKesariSplat, false);
                bi.rectTransform.anchorMin = bi.rectTransform.anchorMax = blobAnchors[i];
                bi.rectTransform.sizeDelta = new Vector2(blobSizes[i], blobSizes[i]);
                bi.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -15f + (i % 5) * 7.5f);
                _kesariBlobs.Add(bi.rectTransform);
            }

            // 2. Nimbu Mirchi Bhulaa Reversed Steering Overlay
            _bhulaaVigImg = CreateImage("BhulaaVignetteFx", rt, Color.white, _spBhulaaVig, false);
            Stretch(_bhulaaVigImg.rectTransform);
            _bhulaaVigImg.gameObject.SetActive(false);

            var bpImg = CreateImage("BhulaaPill", rt, new Color(0.45f, 0.08f, 0.65f, 0.92f));
            bpImg.rectTransform.anchorMin = bpImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            bpImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            bpImg.rectTransform.anchoredPosition = new Vector2(0f, -225f);
            var bpHl = bpImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            bpHl.padding = new RectOffset(16, 16, 6, 6);
            bpImg.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            bpImg.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _bhulaaTxt = CreateText("Txt", bpImg.transform, "STEERING FLIPPED!", 19f, JhatpatMath.HexSrgb("#c7ff3b"), bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _bhulaaPill = bpImg.gameObject;
            _bhulaaPill.SetActive(false);

            // 3. Impact Flash Overlay
            _impactFlashImg = CreateImage("ImpactFlashFx", rt, new Color(1f, 0.8f, 0.2f, 0f), null, false);
            Stretch(_impactFlashImg.rectTransform);
            _impactFlashImg.gameObject.SetActive(false);

            // --- Core HUD Elements ---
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
            _topText.gameObject.AddComponent<LayoutElement>().preferredWidth = -1f;
            _topPanel.SetActive(false);

            _countText = CreateText("Countdown", rt, "", 84f, ColGold, bold: true, align: TextAlignmentOptions.Center);
            _countText.rectTransform.anchorMin = _countText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _countText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _countText.rectTransform.anchoredPosition = new Vector2(0f, -110f);
            _countText.rectTransform.sizeDelta = new Vector2(360f, 100f);
            _countText.outlineWidth = 0.14f; _countText.outlineColor = new Color(0, 0, 0, 0.55f);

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

            var turnImg = CreateImage("TurnIndicator", rt, ColPanel);
            turnImg.rectTransform.anchorMin = turnImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            turnImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            turnImg.rectTransform.anchoredPosition = new Vector2(0f, -182f);
            var tHl = turnImg.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHl.padding = new RectOffset(14, 14, 8, 8); tHl.spacing = 8f;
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
            for (int i = 0; i < 3; i++)
            {
                _turnChevs[i] = CreateImage("Chev_" + i, chevRt, ColGold, _spChevron);
                _turnChevs[i].rectTransform.sizeDelta = new Vector2(18, 18);
            }

            _turnText = CreateText("TurnTxt", turnImg.transform, "Right turn", 17f, Color.white, bold: true, align: TextAlignmentOptions.Center);
            _turnText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            _turnPanel.SetActive(false);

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
            CreateImage("Div", card1.transform, new Color(1, 1, 1, 0.18f)).gameObject.AddComponent<LayoutElement>().preferredHeight = 1f;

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

            var slotRt = CreateRect("PowerupSlot", rt);
            slotRt.anchorMin = slotRt.anchorMax = slotRt.pivot = new Vector2(1f, 0f);
            slotRt.anchoredPosition = new Vector2(-74f, 174f);
            slotRt.sizeDelta = new Vector2(60f, 60f);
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
            _slotIcon.rectTransform.sizeDelta = new Vector2(38f, 38f);
            _slotRoot.SetActive(false);

            var mapRt = CreateRect("Minimap", rt);
            mapRt.anchorMin = mapRt.anchorMax = mapRt.pivot = new Vector2(1f, 0f);
            mapRt.anchoredPosition = new Vector2(-30f, 20f);
            mapRt.sizeDelta = new Vector2(146f, 146f);
            _minimapImg = mapRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            _minimapImg.texture = _game.Minimap.Texture;
            _minimapImg.raycastTarget = false;

            var spdRt = CreateRect("Speedometer", rt);
            spdRt.anchorMin = spdRt.anchorMax = spdRt.pivot = new Vector2(0f, 0f);
            spdRt.anchoredPosition = new Vector2(30f, 22f);
            spdRt.sizeDelta = new Vector2(220f, 56f);
            _spdRect = spdRt;
            _kmhText = CreateText("Kmh", spdRt, "0 <size=16>km/h</size>", 46f, Color.white, bold: true);
            Stretch(_kmhText.rectTransform);
            _kmhText.outlineWidth = 0.1f; _kmhText.outlineColor = new Color(0, 0, 0, 0.55f);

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

            // Touch Controls (including dedicated Punch button!)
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
            MakeTouchBtn("punch", "Punch", 14f, ColHotPink,  new Vector2(1f, 0f), new Vector2(-276f, 68f));
            _touchRoot.SetActive(false);

            _hudRoot.SetActive(false);
        }

        /* ==================== 5. Info / Guide / Dialogues / Tutorial Modal ==================== */

        private void BuildInfoModal(Transform parent)
        {
            var scrim = CreateImage("InfoModal", parent, ColScrim, null, true);
            Stretch(scrim.rectTransform);
            var scrimBtn = scrim.gameObject.AddComponent<UnityEngine.UI.Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseInfoDialog);
            _infoRoot = scrim.gameObject;

            var card = CreateCreamCard("InfoCard", scrim.transform, 560f);
            _infoCardRect = (RectTransform)card.transform;
            _infoTitle = CreateText("Title", card.transform, "Objectives", 36f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            _infoTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;

            var bodyRt = CreateRect("Body", card.transform);
            var bvl = bodyRt.gameObject.AddComponent<VerticalLayoutGroup>();
            bvl.spacing = 8f; bvl.childControlWidth = true; bvl.childControlHeight = true;
            _infoBodyParent = bodyRt;

            _infoCloseBtnTxt = MakeYellowBigBtn("GotIt", card.transform, "Got it", CloseInfoDialog);
            _infoRoot.SetActive(false);
        }

        public void ShowTutorialModal(Action onDone)
        {
            _onInfoModalClose = onDone;
            OpenInfoDialogInternal("tut", "Got it, let's ride");
        }

        public void OpenInfoDialog(string key)
        {
            _onInfoModalClose = null;
            OpenInfoDialogInternal(key, "Got it");
        }

        private void OpenInfoDialogInternal(string key, string closeLabel)
        {
            for (int i = _infoBodyParent.childCount - 1; i >= 0; i--) Destroy(_infoBodyParent.GetChild(i).gameObject);
            if (_infoCloseBtnTxt != null) _infoCloseBtnTxt.text = closeLabel;

            float cardW = key switch
            {
                "pow" => 680f,
                "con" => 640f,
                "tut" => 580f,
                "dlg" => 560f,
                _     => 500f
            };
            if (_infoCardRect != null) _infoCardRect.sizeDelta = new Vector2(cardW, _infoCardRect.sizeDelta.y);

            if (key == "tut")
            {
                _infoTitle.text = "Quick Powerup Guide";
                string hit = _game.TouchMode ? "Tap Use" : "Press Space";
                string hold = _game.TouchMode ? "Hold & release Use" : "Hold & release Space";

                void AddLesson(PowerupKind[] icons, string heading, string desc)
                {
                    var row = CreateImage("Lesson_" + heading, _infoBodyParent, new Color(1f, 0.99f, 0.95f, 1f));
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;
                    var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hl.padding = new RectOffset(10, 12, 8, 8); hl.spacing = 12f;
                    hl.childAlignment = TextAnchor.MiddleLeft;
                    hl.childControlWidth = true; hl.childControlHeight = true;
                    hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

                    var iconTray = CreateRect("Icons", row.transform);
                    var itLe = iconTray.gameObject.AddComponent<LayoutElement>();
                    itLe.preferredWidth = 96f; itLe.preferredHeight = 68f;
                    var ig = iconTray.gameObject.AddComponent<GridLayoutGroup>();
                    ig.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    ig.constraintCount = icons.Length > 1 ? 2 : 1;
                    ig.cellSize = icons.Length == 1 ? new Vector2(54, 54) : (icons.Length == 2 ? new Vector2(42, 42) : new Vector2(36, 30));
                    ig.spacing = new Vector2(4, 4);
                    ig.childAlignment = TextAnchor.MiddleCenter;
                    foreach (var ik in icons)
                    {
                        var ic = CreateImage("I_" + ik, iconTray, Color.white, _spIcons[ik]);
                        ic.preserveAspect = true;
                    }

                    var txt = CreateText("Txt", row.transform, $"<b>{heading}</b>\n<size=13.5><color=#4b4840>{desc}</color></size>", 16f, ColInk);
                    txt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                }

                AddLesson(new[] { PowerupKind.Wings }, "Papa ki Pari", "Total immunity! Ride straight through traffic, traps and attacks. Just mind the road walls.");
                AddLesson(new[] { PowerupKind.Belt, PowerupKind.Chappal, PowerupKind.Rocket, PowerupKind.Kesari }, hit, "Whip with Baap Ka Belt, swing Chappal, launch Diwali Rocket, or splatter Kesari. Empty hands = Punch!");
                AddLesson(new[] { PowerupKind.Bomb, PowerupKind.Chappal }, hold, "Charge and throw a Sutli Bomb (up to 150 m) or flying Hawai Chappal. Hold longer to throw farther.");
                AddLesson(new[] { PowerupKind.Nimbu }, "Nimbu Mirchi (Trap!)", "Reverses your steering left & right! Dodge it... only if you want to win.");
            }
            else if (key == "dlg")
            {
                _infoTitle.text = "Dialogues";
                var entries = _game.MediaPack != null ? _game.MediaPack.Dialogues : Array.Empty<MediaDialogueEntry>();
                var subTxt = CreateText("DlgSub", _infoBodyParent,
                    entries.Count > 0
                        ? $"Tap Play to preview all {entries.Count} rider & powerup voices."
                        : "Loading rider voices...",
                    14f, ColMuted, align: TextAlignmentOptions.Center);
                subTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                var (scroll, content) = CreateScrollView("DialoguesScroll", _infoBodyParent, 360f);

                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    string clipId = e.id;

                    var rowBg = CreateImage("DlgRow_" + clipId, content, new Color(1f, 0.99f, 0.95f, 1f));
                    rowBg.gameObject.AddComponent<LayoutElement>().preferredHeight = 58f;
                    var rhl = rowBg.gameObject.AddComponent<HorizontalLayoutGroup>();
                    rhl.padding = new RectOffset(10, 10, 6, 6); rhl.spacing = 10f;
                    rhl.childAlignment = TextAnchor.MiddleCenter;
                    rhl.childControlWidth = true; rhl.childControlHeight = true;
                    rhl.childForceExpandWidth = false; rhl.childForceExpandHeight = false;

                    var textCol = CreateRect("TextCol", rowBg.transform);
                    var tcLe = textCol.gameObject.AddComponent<LayoutElement>();
                    tcLe.flexibleWidth = 1f; tcLe.preferredHeight = 46f;
                    var tvl = textCol.gameObject.AddComponent<VerticalLayoutGroup>();
                    tvl.spacing = 2f; tvl.childControlWidth = true; tvl.childControlHeight = true;
                    tvl.childForceExpandWidth = true; tvl.childForceExpandHeight = false;

                    var titleLine = CreateText("Title", textCol, $"<b>{e.title}</b>  <size=12><color=#8a3a5e>{e.category}</color></size>", 15f, ColInk);
                    titleLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
                    var quoteLine = CreateText("Quote", textCol, e.text, 12.5f, ColMuted);
                    quoteLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                    var playBg = CreateImage("PlayBtn", rowBg.transform, ColPink, null, true);
                    var pLe = playBg.gameObject.AddComponent<LayoutElement>();
                    pLe.preferredWidth = 76f; pLe.preferredHeight = 36f;
                    var playBtn = playBg.gameObject.AddComponent<UnityEngine.UI.Button>();
                    playBtn.targetGraphic = playBg;
                    playBtn.onClick.AddListener(() => _game.MediaPack?.PlayDialogue(clipId, true));

                    var pTxt = CreateText("Txt", playBg.transform, "Play", 18f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.Center);
                    Stretch(pTxt.rectTransform);
                }

                scroll.verticalNormalizedPosition = 1f;
            }
            else if (key == "obj")
            {
                _infoTitle.text = "Objectives";
                var (scroll, content) = CreateScrollView("ObjectivesScroll", _infoBodyParent, 390f);

                void AddModeHeader(string h)
                {
                    var ht = CreateText("H_" + h, content, h, 26f, ColPink, bangers: true, italic: true);
                    ht.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;
                    CreateImage("Bar", content, ColMenuInk).gameObject.AddComponent<LayoutElement>().preferredHeight = 2f;
                }
                void AddGoal(string h, string d)
                {
                    var t = CreateText("G_" + h, content, $"<b>{h}</b>\n<color=#4b4840>{d}</color>", 14.5f, ColInk);
                    t.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
                }

                AddModeHeader("RACE");
                AddGoal("Grab the parcel", "Follow the gold marker on your minimap and ride through the parcel first.");
                AddGoal("Deliver it to win", "Race to the green Bengaluru delivery gate while guarding the parcel.");
                AddGoal("Knock it loose", "Punch, whip, slap, or blast the carrier to drop or snatch the parcel.");

                AddModeHeader("DEATHMATCH");
                AddGoal("Grab & hold", "Your clock ticks while you hold the parcel. Dodge rival attacks!");
                AddGoal("Steal by combat", "Knock down the carrier to claim the parcel immediately.");
                AddGoal("Most time wins", "When the match clock runs out, whoever held the parcel longest wins.");

                scroll.verticalNormalizedPosition = 1f;
            }
            else if (key == "pow")
            {
                _infoTitle.text = "Powerups (All 9)";
                var rules = CreateText("Rules", _infoBodyParent,
                    "Use held items within <b>6 s</b> (effects last <b>5 s</b>). In Deathmatch: <b>2 s</b> hold, <b>3 s</b> effects, new pickup replaces old, no Chai/Turbo.",
                    13.5f, ColMuted, align: TextAlignmentOptions.Center);
                rules.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

                var (scroll, content) = CreateScrollView("PowerupsScroll", _infoBodyParent, 360f);

                // Clean 2-column rows inside the scroll content
                var order = JhatpatConfig.AllPowerupsOrder;
                for (int i = 0; i < order.Length; i += 2)
                {
                    var pairRow = CreateRect("Pair_" + i, content);
                    pairRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 86f;
                    var phl = pairRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                    phl.spacing = 8f; phl.childControlWidth = true; phl.childControlHeight = true; phl.childForceExpandWidth = true;

                    for (int j = 0; j < 2; j++)
                    {
                        if (i + j >= order.Length)
                        {
                            var empty = CreateRect("Pad", pairRow);
                            empty.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                            continue;
                        }
                        var kind = order[i + j];
                        var def = JhatpatConfig.Items[kind];
                        var cell = CreateImage("Pw_" + kind, pairRow, new Color(1f, 0.99f, 0.95f, 1f));
                        var chl = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
                        chl.padding = new RectOffset(8, 8, 6, 6); chl.spacing = 10f;
                        chl.childAlignment = TextAnchor.MiddleLeft;
                        chl.childControlWidth = true; chl.childControlHeight = true;
                        chl.childForceExpandWidth = false; chl.childForceExpandHeight = false;

                        var badge = CreateImage("Badge", cell.transform, JhatpatMath.HexSrgb("#1d1b30"), _spCircle);
                        var ble = badge.gameObject.AddComponent<LayoutElement>();
                        ble.preferredWidth = 50f; ble.preferredHeight = 50f;
                        var ic = CreateImage("Ic", badge.transform, Color.white, _spIcons[kind]);
                        ic.preserveAspect = true;
                        ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        ic.rectTransform.sizeDelta = new Vector2(38, 38);

                        var t = CreateText("Txt", cell.transform, $"<b>{def.Name}</b>\n<size=12><color=#4b4840>{def.GuideDesc}</color></size>", 14f, ColInk);
                        t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                }
                scroll.verticalNormalizedPosition = 1f;
            }
            else // Controls
            {
                _infoTitle.text = "Controls";
                var (scroll, content) = CreateScrollView("ControlsScroll", _infoBodyParent, 380f);

                void AddGroup(string title, (string k, string d)[] rows)
                {
                    var ht = CreateText("GH_" + title, content, title, 22f, ColPink, bangers: true, italic: true);
                    ht.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
                    foreach (var (k, d) in rows)
                    {
                        var row = CreateRect("Key_" + k + d, content);
                        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
                        var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                        hl.spacing = 12f; hl.childAlignment = TextAnchor.MiddleLeft;
                        hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;

                        var kb = CreateImage("Kbd", row, new Color(0.18f, 0.19f, 0.23f, 1f));
                        var kle = kb.gameObject.AddComponent<LayoutElement>();
                        kle.preferredWidth = 126f; kle.preferredHeight = 24f;
                        var kt = CreateText("KT", kb.transform, k, 13f, Color.white, bold: true, align: TextAlignmentOptions.Center);
                        Stretch(kt.rectTransform);

                        var dt = CreateText("DT", row, d, 14.5f, ColInk);
                        dt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                }

                if (_game.TouchMode)
                {
                    AddGroup("RIDING", new[] {
                        ("◀  /  ▶", "Steer (scooter accelerates automatically)"),
                        ("Brake", "Slow down · Hold from stop to reverse")
                    });
                    AddGroup("COMBAT & POWERUPS", new[] {
                        ("Punch", "Punch the nearest rival"),
                        ("Tap Use", "Belt whip, Chappal swing, Kesari, or Rocket"),
                        ("Hold Use", "Aim & throw Sutli Bomb or flying Chappal")
                    });
                }
                else
                {
                    AddGroup("VEHICLE", new[] {
                        ("W / Up", "Accelerate"),
                        ("S / Down", "Brake · Hold from a stop to reverse"),
                        ("A D / Arrows", "Steer left & right"),
                        ("Shift", "Drift sharply through corners")
                    });
                    AddGroup("COMBAT & POWERUPS", new[] {
                        ("Tap Space", "Empty hands: Punch · Belt / Chappal swing / Kesari / Rocket"),
                        ("Hold Space", "Aim Sutli Bomb (up to 150 m) or flying Chappal"),
                        ("Release Space", "Throw aimed Sutli Bomb or Chappal")
                    });
                    AddGroup("CAMERA & GAME", new[] {
                        ("C  /  V", "Switch camera · Change zoom"),
                        ("H  /  M", "Scooter horn · Sound on or off"),
                        ("Esc  /  P  /  I", "Pause · Performance stats")
                    });
                }
                scroll.verticalNormalizedPosition = 1f;
            }

            _infoRoot.SetActive(true);
        }

        public void CloseInfoDialog()
        {
            _game?.MediaPack?.StopDialogue();
            if (_infoRoot != null) _infoRoot.SetActive(false);
            var cb = _onInfoModalClose;
            _onInfoModalClose = null;
            cb?.Invoke();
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

            var row = CreateRect("Btns", card.transform);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true; hl.childControlHeight = true; hl.childForceExpandWidth = false;

            var sBg = CreateImage("SoundBtn", row, ColInk, null, true);
            sBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 82f;
            _pSoundCg = sBg.gameObject.AddComponent<CanvasGroup>();
            sBg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => _game.ToggleSound());
            _pSoundTxt = CreateText("Txt", sBg.transform, "Sound", 17f, Color.white, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(_pSoundTxt.rectTransform);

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

            var rBg = CreateImage("RestartBtn", row, ColInk, null, true);
            rBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 46f;
            rBg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => _game.StartRaceNow());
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

            MakeYellowBigBtn("RideAgain", card.transform, "Ride again", () => _game.StartRaceNow());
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
            rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = CreateImage("GoldTop", rt, ColGoldBar);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, 5f);

            return card.gameObject;
        }

        private TMP_Text MakeYellowBigBtn(string name, Transform parent, string label, Action onClick)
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
            return t;
        }

        private void MakeLinkBtn(string name, Transform parent, string label, Action onClick)
        {
            var bg = CreateImage(name, parent, new Color(0, 0, 0, 0), null, true);
            bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
            bg.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => onClick?.Invoke());
            var t = CreateText("Txt", bg.transform, label, 17f, ColInk, bangers: true, italic: true, align: TextAlignmentOptions.Center);
            Stretch(t.rectTransform);
        }

        /* ==================== Public State & FX Updaters ==================== */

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
            _infoRoot.SetActive(false);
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
            SetKesariSplatterAlpha(0f);
            SetReversedFx(false, 0f);
            if (_impactFlashImg != null) _impactFlashImg.gameObject.SetActive(false);
            if (_countText != null) _countText.text = "";
        }

        public void TriggerKesariSplatter(float duration)
        {
            if (_kesariCg == null) return;
            for (int i = 0; i < _kesariBlobs.Count; i++)
            {
                _kesariBlobs[i].anchoredPosition = new Vector2(UnityEngine.Random.Range(-42f, 42f), UnityEngine.Random.Range(-20f, 35f));
                _kesariBlobs[i].localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-18f, 18f));
            }
            _kesariCg.alpha = 1f;
            TriggerImpactFlash(new Color(0.95f, 0.35f, 0.05f, 0.45f));
        }

        public void SetKesariSplatterAlpha(float pct)
        {
            if (_kesariCg != null) _kesariCg.alpha = Mathf.Clamp01(pct);
        }

        public void SetReversedFx(bool active, float secondsLeft)
        {
            if (_bhulaaVigImg != null) _bhulaaVigImg.gameObject.SetActive(active);
            if (_bhulaaPill != null)
            {
                _bhulaaPill.SetActive(active);
                if (active && _bhulaaTxt != null)
                    _bhulaaTxt.text = $"BHULAA! STEERING FLIPPED · {secondsLeft:0.0}s";
            }
        }

        public void TriggerImpactFlash(Color col)
        {
            if (_impactFlashImg == null) return;
            _impactFlashAlpha = Mathf.Clamp01(col.a);
            _impactFlashImg.color = col;
            _impactFlashImg.gameObject.SetActive(true);
        }

        public void ShowTopMessage(string boldTitle, string sub, PowerupKind? item)
        {
            if (_topPanel == null) return;
            bool hasItem = item.HasValue && _spIcons.ContainsKey(item.Value) && _spIcons[item.Value] != null;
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
            if (_spIcons.TryGetValue(kind, out var sp) && sp != null) _slotIcon.sprite = sp;
        }

        public void SetSpeed(int kmh, bool reverse = false)
        {
            if (_kmhText != null)
                _kmhText.text = reverse ? $"R {kmh} <size=16>km/h</size>" : $"{kmh} <size=16>km/h</size>";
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
