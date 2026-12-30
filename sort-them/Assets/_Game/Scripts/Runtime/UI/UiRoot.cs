using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot : MonoBehaviour
    {
        public static UiRoot I { get; private set; }

        public PlayerAbilities Abilities;
        public Sprite[] AbilityIcons = new Sprite[3];
        public Sprite[] StatIcons = new Sprite[3];
        public Sprite SlotFrame, KeyFrame;
        public Sprite[] TouchIcons = new Sprite[8];
        public Sprite Circle;
        public Sprite BombIcon;
        public Sprite Spinner;
        public Texture2D ShuffleBackground;

        Canvas _canvas;
        TMP_Text _carsText, _shelvesText, _collectiblesText, _balanceText, _inventoryText, _inventoryCountText, _saveText, _toastText;
        CanvasGroup _toast;
        CanvasGroup _tutorial;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        TMP_Text _fpsText;
        int _fpsFrames;
        float _fpsTime;
#endif
        TMP_Text _tutorialText;
        GameObject _tutorialTick;
        TutorialStep _tutorialShown = TutorialStep.Done;
        GlyphImage _tutorialGlyph;
        Coroutine _tutorialRoutine;
        UiPulse _pulseStick, _pulseTake, _pulseThrow;
        const float TutorialTickHold = 1f, TutorialFade = 0.3f;
        float _toastShownAt = -10f;
        const float ToastFadeIn = 0.15f, ToastHold = 2f, ToastFadeOut = 0.4f;
        RectTransform _terminal, _pause, _settings, _slot, _controls, _credits;
        readonly List<Selectable> _creditsItems = new List<Selectable>();
#if UNITY_PS4 || UNITY_PS5 || UNITY_GAMECORE || UNITY_SWITCH || UNITY_EDITOR
        static readonly bool ShowCredits = true;
#else
        static readonly bool ShowCredits = false;
#endif
        RectTransform _controlsList;
        readonly List<Selectable> _controlsItems = new List<Selectable>();
        readonly List<TMP_Text> _controlsDescs = new List<TMP_Text>();
        GameObject _controlsButton;
        Button _languageButton;
        TMP_Text _languageLabel;
        CanvasGroup _fade;
        TMP_Text _fadeText;
        Image _fadeSpinner;
        TMP_Text _terminalBalance, _slotBalance, _slotResult, _slotRemaining, _spinLabel;
        Button _spinButton, _spinAdButton;
        RectTransform _premiumRow;
        Button _premiumBuy;
        TMP_Text _premiumPrice, _premiumName;
        RawImage _premiumIcon;
        TMP_Text _spinAdLabel;
        float _adRefreshAt;
        readonly List<Selectable> _slotButtons = new List<Selectable>();
        static readonly Color Gold = new Color(1f, 0.8f, 0.25f, 1f);
        static readonly Color GoldCooldown = new Color(0.6f, 0.48f, 0.15f, 1f);
        const string GoldHex = "#FFCC40";
        readonly List<UpgradeRow> _rows = new List<UpgradeRow>();
        readonly List<(TMP_Text Text, string Key, string Fallback)> _bound = new List<(TMP_Text, string, string)>();
        readonly List<Selectable> _pauseButtons = new List<Selectable>();
        readonly List<Selectable> _settingsItems = new List<Selectable>();
        readonly List<System.Action> _settingsRefreshers = new List<System.Action>();
        RectTransform _settingsList;
        Selectable _focused;
        Button _vibrationButton;
        GameObject _vibrationRow;
        TMP_Text _vibrationLabel;
        Button _lightBarButton;
        GameObject _lightBarRow;
        Button _graphicsButton;
        GameObject _graphicsRow;
        TMP_Text _graphicsLabel;
        TMP_Text _lightBarLabel;
        const float SliderStep = 0.05f;
        float _navRepeatAt;
        const float NavRepeatFirst = 0.35f, NavRepeatNext = 0.18f;
        const float PulseAmount = 0.06f, PulseHz = 1.1f;
        float _saveTextUntil;

        class AbilitySlot
        {
            public GameObject Root;
            public Image Icon, Fill;
            public GlyphImage Key;
        }

        readonly AbilitySlot[] _abilitySlots = new AbilitySlot[3];
        RectTransform _abilitiesPanel;
        GameObject _touchSprint, _touchCrouch, _rotateOverlay;
        RectTransform _safe;
        static float SlotSize => TouchInput.Active ? 108f : 72f;
        static float SlotGap => TouchInput.Active ? 18f : 12f;
        static readonly Color SlotColor = new Color(0.13f, 0.12f, 0.14f, 0.92f);
        static readonly Color FillActive = new Color(0.55f, 0.35f, 1f, 0.55f);
        static readonly Color FillCooldown = new Color(1f, 1f, 1f, 0.22f);
        static readonly Color IconCooldown = new Color(0.6f, 0.6f, 0.6f, 1f);

        class UpgradeRow
        {
            public UpgradeData Data;
            public TMP_Text Name, Desc, Level, Cost;
            public Button Buy, Ad;
            public TMP_Text AdLabel;
            public Image Icon;
            public Image[] Pips;
            public Image Frame;
        }

        static readonly Color ArcadeBody = new Color(0.09f, 0.10f, 0.14f, 0.98f);
        static readonly Color ArcadeNeon = new Color(0.25f, 0.88f, 1f, 1f);
        static readonly Color ArcadeScreen = new Color(0.04f, 0.06f, 0.09f, 1f);
        static readonly Color ArcadeTitle = new Color(0.90f, 1f, 0.45f, 1f);
        static readonly Color ArcadeCost = new Color(1f, 0.83f, 0.30f, 1f);
        static readonly Color ArcadeRed = new Color(0.88f, 0.20f, 0.16f, 1f);
        static readonly Color ArcadeBlue = new Color(0.20f, 0.44f, 0.90f, 1f);
        static readonly Color PipOn = new Color(1f, 0.55f, 0.15f, 1f);
        static readonly Color PipOff = new Color(1f, 1f, 1f, 0.14f);
        static readonly Color ArcadeFocus = new Color(1f, 0.82f, 0.22f, 1f);

        public bool TerminalOpen => _terminal != null && _terminal.gameObject.activeSelf;
        public bool SlotOpen => _slot != null && _slot.gameObject.activeSelf;
        public bool PauseOpen => _pause != null && _pause.gameObject.activeSelf;
        public bool SettingsOpen => _settings != null && _settings.gameObject.activeSelf;
        public bool ControlsOpen => _controls != null && _controls.gameObject.activeSelf;
        public bool CreditsOpen => _credits != null && _credits.gameObject.activeSelf;
        public bool Fading => _fade != null && _fade.gameObject.activeSelf;
        public bool AnyOpen => TerminalOpen || SlotOpen || PrizeOpen || PauseOpen || SettingsOpen || ControlsOpen || CreditsOpen || UpgradeOpen || ConfirmOpen || DailyOpen || RefundOpen || MoveOpen || NewerOpen || Fading;

        void Awake()
        {
            I = this;
            _canvas = GetComponent<Canvas>();
            if (_canvas == null)
            {
                _canvas = gameObject.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
                scaler.matchWidthOrHeight = 1f;
                gameObject.AddComponent<GraphicRaycaster>();
            }
        }

        void Start()
        {
            var gm = GameManager.I;
            TouchInput.Reset();
            TouchInput.Active = Platform.IsMobile;
            var existingScaler = GetComponent<CanvasScaler>();
            if (existingScaler != null) existingScaler.matchWidthOrHeight = 1f;
            ApplyScaler();
            _safe = UiFactory.Rect(transform, "Safe");
            UiFactory.Anchor(_safe, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _safe.gameObject.AddComponent<SafeAreaFitter>();
            BuildHud();
            if (TouchInput.Active) { BuildTouchControls(); BuildRotateOverlay(); }
            BuildTerminal();
            BuildSlot();
            BuildPause();
            BuildSettings();
            BuildControls();
            if (ShowCredits) BuildCredits();
            BuildUpgrade();
            BuildConfirm();
            BuildPrize();
            BuildRefund();
            if (Platform.IsWeb) BuildDaily();
            BuildFade();
            BuildMove();
            BuildNewer();
            if (!gm.Ready) StartCoroutine(FadeInWhenReady());
            gm.StatsChanged += RefreshStats;
            gm.Economy.Changed += _ => { RefreshStats(); RefreshTerminal(); RefreshSlot(); };
            gm.Upgrades.Changed += _ => { RefreshTerminal(); RefreshInventory(); RefreshSlot(); };
            Premium.Changed += () => { RefreshTerminal(); RefreshSlot(); RefreshRefund(); };
            gm.Inventory.Changed += RefreshInventory;
            Messages.Shown += ShowToast;
            Loc.Changed += OnLocChanged;
            gm.Save.Saved += reason => { _saveText.text = Loc.Get("ui.saved", "Сохранено"); _saveTextUntil = Time.time + 2f; };
            var module = FindFirstObjectByType<InputSystemUIInputModule>();
            if (module != null) { module.move = null; module.submit = null; module.cancel = null; }
            RefreshStats();
            RefreshInventory();
            RefreshTerminal();
            RefreshSlot();
        }

        void OnDestroy()
        {
            Messages.Shown -= ShowToast;
            Loc.Changed -= OnLocChanged;
        }

        void OnLocChanged()
        {
            foreach (var b in _bound) if (b.Text != null) b.Text.text = Loc.Get(b.Key, b.Fallback);
            RefreshStats();
            RefreshInventory();
            RefreshTerminal();
            RefreshSlot();
            RefreshVibration();
            RefreshLightBar();
            RefreshGraphics();
            RefreshLanguage();
            RefreshUpgrade();
            RefreshControls();
            RefreshRefund();
            if (_tutorialText != null && _tutorialShown != TutorialStep.Done) _tutorialText.text = TutorialText(_tutorialShown);
        }

        TMP_Text Bind(TMP_Text text, string key, string fallback)
        {
            _bound.Add((text, key, fallback));
            text.text = Loc.Get(key, fallback);
            return text;
        }

        Button Bind(Button button, string key, string fallback)
        {
            Bind(button.GetComponentInChildren<TMP_Text>(), key, fallback);
            return button;
        }

        void ShowToast(string text)
        {
            if (_toastText == null) return;
            _toastText.text = text;
            _toastShownAt = Time.time;
        }

        void UpdateToast()
        {
            if (_toast == null) return;
            float t = Time.time - _toastShownAt;
            float a = t < ToastFadeIn ? t / ToastFadeIn : t < ToastFadeIn + ToastHold ? 1f : 1f - (t - ToastFadeIn - ToastHold) / ToastFadeOut;
            a = Mathf.Clamp01(a);
            _toast.alpha = a;
            if (_toast.gameObject.activeSelf != a > 0f) _toast.gameObject.SetActive(a > 0f);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            UpdateToast();
            gm.UiBlocking = AnyOpen || !gm.Ready || Ads.Busy;
            if ((TerminalOpen || SlotOpen) && Ads.RewardedAvailable && Time.unscaledTime >= _adRefreshAt)
            {
                _adRefreshAt = Time.unscaledTime + 1f;
                if (TerminalOpen) RefreshTerminal(); else RefreshSlot();
            }
            if ((gm.Ready || !Platform.QuickStart) && (GameInput.Ui.Pause.Pressed() || TouchInput.Consume(TouchButton.Pause)))
            {
                if (MoveOpen) CloseMove();
                else if (NewerOpen) CloseNewer();
                else if (RefundOpen) CloseRefund();
                else if (DailyOpen) ClaimDaily();
                else if (TerminalOpen) CloseTerminal();
                else if (SlotOpen) CloseSlot(); else if (PrizeOpen) ClosePrize();
                else if (UpgradeOpen) CloseUpgrade();
                else if (ConfirmOpen) CloseConfirm();
                else if (SettingsOpen) { CloseSettings(false); }
                else if (ControlsOpen) CloseControls(false);
                else if (CreditsOpen) CloseCredits(false);
                else if (PauseOpen) ClosePause();
                else { OpenPause(); Ads.TryInterstitial(); }
            }
            if (_saveText != null && _saveText.gameObject.activeSelf != Time.time < _saveTextUntil) _saveText.gameObject.SetActive(Time.time < _saveTextUntil);
            ActiveDevice.Poll();
            RefreshAbilities();
            UpdateTutorial();
            UpdateKeyHints();
            UpdateRefund();
            UpdateDaily();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            UpdateFps();
#endif
            UpdateSpin();
            UpdatePops();
            UpdateFadeSpinner();
            UpdateUpgrade();
            RefreshTouch();
            if (_rotateOverlay != null) { bool portrait = Screen.height > Screen.width && !Platform.PortraitAllowed; if (_rotateOverlay.activeSelf != portrait) _rotateOverlay.SetActive(portrait); }
            UpdatePortrait();
            UpdateArcadeFit();
            UpdateMenuFocus();
        }

        void BuildHud()
        {
            var hud = UiFactory.Rect(_safe, "HUD");
            UiFactory.Anchor(hud, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var stats = UiFactory.Rect(hud, "Stats");
            UiFactory.Anchored(stats, new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(440f, 140f));
            UiFactory.Layout(stats, 2f, new RectOffset(12, 12, 8, 8));
            var hudShadow = new Color(0f, 0f, 0f, 0.8f);
            _carsText = StatRow(stats, "Cars", 0, hudShadow);
            _shelvesText = StatRow(stats, "Shelves", 1, hudShadow);
            _collectiblesText = StatRow(stats, "Collectibles", 2, hudShadow);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _fpsText = UiFactory.Text(hud, "Fps", "", 24f, TextAlignmentOptions.Left, new Color(0.3f, 1f, 0.3f, 1f));
            _fpsText.fontStyle = FontStyles.Bold;
            UiFactory.Anchored(_fpsText.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -164f), new Vector2(160f, 30f));
#endif

            var balancePanel = UiFactory.Rect(hud, "Balance");
            UiFactory.Anchored(balancePanel, new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(240f, 56f));
            _balanceText = UiFactory.Text(balancePanel, "Text", "$0", 32f, TextAlignmentOptions.Right, Color.white);
            _balanceText.fontStyle = FontStyles.Bold;
            UiFactory.TextGlow(_balanceText, hudShadow, 0.35f, 0.45f);
            UiFactory.Anchor(_balanceText.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, 0f));

            var crosshair = UiFactory.Panel(hud, "Crosshair", new Color(1f, 1f, 1f, 0.9f));
            UiFactory.Anchored(crosshair, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            crosshair.GetComponent<Image>().raycastTarget = false;

            _inventoryCountText = UiFactory.Text(hud, "InventoryCount", "0/5", 32f, TextAlignmentOptions.BottomRight, Color.white);
            _inventoryCountText.fontStyle = FontStyles.Bold;
            UiFactory.TextGlow(_inventoryCountText, hudShadow, 0.35f, 0.45f);
            UiFactory.Anchored(_inventoryCountText.rectTransform, new Vector2(1f, 0f), new Vector2(-28f, 20f), new Vector2(300f, 44f));
            _inventoryText = UiFactory.Text(hud, "Inventory", "", 18f, TextAlignmentOptions.BottomRight, Color.white);
            _inventoryText.richText = true;
            _inventoryText.lineSpacing = 8f;
            UiFactory.Anchored(_inventoryText.rectTransform, new Vector2(1f, 0f), new Vector2(-28f, 64f), new Vector2(500f, 500f));

            var abilities = UiFactory.Rect(hud, "Abilities");
            _abilitiesPanel = abilities;
            UiFactory.Anchored(abilities, Vector2.zero, new Vector2(24f, 24f), new Vector2(3f * SlotSize + 2f * SlotGap, SlotSize + 52f));
            for (int i = 0; i < 3; i++) _abilitySlots[i] = BuildAbilitySlot(abilities, i);

            var toast = UiFactory.Panel(hud, "Toast", new Color(0f, 0f, 0f, 0.6f));
            UiFactory.Anchored(toast, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(560f, 46f));
            _toast = toast.gameObject.AddComponent<CanvasGroup>();
            _toast.alpha = 0f;
            _toast.blocksRaycasts = false;
            _toastText = UiFactory.Text(toast, "Text", "", 22f, TextAlignmentOptions.Center, Color.white);
            UiFactory.Anchor(_toastText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-16f, -4f));
            toast.gameObject.SetActive(false);

            _saveText = UiFactory.Text(hud, "Saved", "", 20f, TextAlignmentOptions.Right, Color.white);
            UiFactory.TextGlow(_saveText, hudShadow, 0.35f, 0.45f);
            UiFactory.Anchored(_saveText.rectTransform, new Vector2(1f, 1f), new Vector2(-28f, -80f), new Vector2(240f, 30f));
            _saveText.gameObject.SetActive(false);

            BuildTutorial(hud);
            if (Platform.IsWeb && !TouchInput.Active) BuildKeyHints(hud);
        }

        GameObject _keyHints, _hintPlace, _hintSprint, _hintCrouch;

        void BuildKeyHints(Transform hud)
        {
            var bar = UiFactory.Rect(hud, "KeyHints");
            UiFactory.Anchored(bar, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1000f, 46f));
            HintRow(bar, 24f);
            _keyHints = bar.gameObject;
            var p = GameInput.Player;
            KeyHint(bar, p.Interact, "ctl.interact", "Взять");
            _hintPlace = KeyHint(bar, p.Place, "ctl.place", "Поставить на полку или бросить");
            KeyHint(bar, p.Jump, "ctl.jump", "Прыжок");
            _hintSprint = KeyHint(bar, p.Sprint, "ctl.sprint", "Бег");
            _hintCrouch = KeyHint(bar, p.Crouch, "ctl.crouch", "Присед");
            KeyHint(bar, GameInput.Ui.Pause, "ui.pause", "Пауза");
            UpdateKeyHints();
        }

        static void HintRow(RectTransform rt, float spacing)
        {
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.childAlignment = TextAnchor.MiddleCenter;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            g.childControlWidth = true;
            g.childControlHeight = true;
        }

        GameObject KeyHint(Transform parent, GameAction action, string key, string fallback)
        {
            var item = UiFactory.Rect(parent, "Hint_" + action.Id);
            HintRow(item, 8f);
            UiFactory.Glyph(item, "Glyph", 46f, action);
            var text = UiFactory.Text(item, "Text", "", 20f, TextAlignmentOptions.Left, Color.white);
            UiFactory.TextGlow(text, new Color(0f, 0f, 0f, 0.8f), 0.35f, 0.45f);
            Bind(text, key, fallback);
            return item.gameObject;
        }

        void UpdateKeyHints()
        {
            if (_keyHints == null) return;
            var gm = GameManager.I;
            bool show = gm != null && gm.Ready && !AnyOpen;
            if (_keyHints.activeSelf != show) _keyHints.SetActive(show);
            if (!show) return;
            bool holding = gm.Inventory != null && gm.Inventory.Active != null;
            if (_hintPlace.activeSelf != holding) _hintPlace.SetActive(holding);
            bool sprint = gm.Upgrades.Has(UpgradeKind.Sprint);
            if (_hintSprint.activeSelf != sprint) _hintSprint.SetActive(sprint);
            bool crouch = gm.Upgrades.Has(UpgradeKind.Crouch);
            if (_hintCrouch.activeSelf != crouch) _hintCrouch.SetActive(crouch);
            var bar = (RectTransform)_keyHints.transform;
            float need = LayoutUtility.GetPreferredWidth(bar);
            float room = ((RectTransform)bar.parent).rect.width - 600f;
            float k = need > room && need > 0f ? Mathf.Max(0.6f, room / need) : 1f;
            if (!Mathf.Approximately(bar.localScale.x, k)) bar.localScale = Vector3.one * k;
        }

        void BuildTutorial(Transform hud)
        {
            float k = TouchInput.Active ? 2f : 1f;
            var panel = UiFactory.Panel(hud, "Tutorial", new Color(0f, 0f, 0f, 0.45f));
            UiFactory.Anchored(panel, new Vector2(1f, 1f), new Vector2(-16f, -116f), new Vector2(500f * k, 52f * k));
            _tutorial = panel.gameObject.AddComponent<CanvasGroup>();
            _tutorial.alpha = 0f;
            _tutorial.blocksRaycasts = false;
            var box = UiFactory.Image(panel, "Box", SlotFrame, new Color(1f, 1f, 1f, 0.9f), Image.Type.Sliced);
            box.pixelsPerUnitMultiplier = 2.4f * 72f / 30f / k;
            UiFactory.Anchored(box.rectTransform, new Vector2(0f, 0.5f), new Vector2(12f * k, 0f), new Vector2(30f * k, 30f * k));
            box.rectTransform.pivot = new Vector2(0f, 0.5f);
            _tutorialTick = new GameObject("Tick", typeof(RectTransform));
            var tick = (RectTransform)_tutorialTick.transform;
            tick.SetParent(box.transform, false);
            UiFactory.Anchor(tick, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tick.localScale = Vector3.one * k;
            var green = new Color(0.45f, 1f, 0.5f, 1f);
            var shortBar = UiFactory.Image(tick, "Short", null, green, Image.Type.Simple);
            UiFactory.Anchored(shortBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-5.5f, -3f), new Vector2(4f, 11f));
            shortBar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var longBar = UiFactory.Image(tick, "Long", null, green, Image.Type.Simple);
            UiFactory.Anchored(longBar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(3f, 0.5f), new Vector2(4f, 20f));
            longBar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -40f);
            _tutorialTick.SetActive(false);
            _tutorialGlyph = UiFactory.Glyph(panel, "Glyph", 60f);
            _tutorialGlyph.HideWhenEmpty = false;
            UiFactory.Anchored(_tutorialGlyph.Image.rectTransform, new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(60f, 60f));
            _tutorialText = UiFactory.Text(panel, "Text", "", 22f * k, TextAlignmentOptions.Left, Color.white);
            _tutorialText.enableAutoSizing = true;
            _tutorialText.fontSizeMin = 15f * k;
            _tutorialText.fontSizeMax = 22f * k;
            UiFactory.Anchor(_tutorialText.rectTransform, Vector2.zero, Vector2.one, new Vector2(104f, 0f), new Vector2(-12f * k, 0f));
            panel.gameObject.SetActive(false);
        }

        static GameAction TutorialAction(TutorialStep step)
        {
            if (TouchInput.Active) return null;
            var p = GameInput.Player;
            switch (step)
            {
                case TutorialStep.Walk: return p.Move;
                case TutorialStep.Look: return p.Look;
                case TutorialStep.Take: return p.Interact;
                case TutorialStep.Place: return p.Place;
            }
            return null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        void UpdateFps()
        {
            if (_fpsText == null) return;
            _fpsFrames++;
            _fpsTime += Time.unscaledDeltaTime;
            if (_fpsTime < 0.5f) return;
            _fpsText.text = Mathf.RoundToInt(_fpsFrames / _fpsTime) + " FPS" + (PileOcclusion.Ready && GameManager.I.Config.BuriedCulling ? " · " + PileOcclusion.HiddenCount + " hidden" : "");
            _fpsFrames = 0;
            _fpsTime = 0f;
        }
#endif

        void UpdateTutorial()
        {
            if (_tutorial == null) return;
            var t = Tutorial.I;
            var step = t != null && t.Active ? t.Step : TutorialStep.Done;
            if (step != _tutorialShown)
            {
                bool completed = step > _tutorialShown && _tutorialShown != TutorialStep.Done;
                _tutorialShown = step;
                if (_tutorialRoutine != null) StopCoroutine(_tutorialRoutine);
                _tutorialRoutine = StartCoroutine(TutorialTransition(step, completed));
            }
            if (TouchInput.Active) SetPulses(step);
        }

        void SetPulses(TutorialStep step)
        {
            if (_pulseStick != null && _pulseStick.enabled != (step == TutorialStep.Walk)) _pulseStick.enabled = step == TutorialStep.Walk;
            if (_pulseTake != null && _pulseTake.enabled != (step == TutorialStep.Take)) _pulseTake.enabled = step == TutorialStep.Take;
            if (_pulseThrow != null && _pulseThrow.enabled != (step == TutorialStep.Place)) _pulseThrow.enabled = step == TutorialStep.Place;
        }

        IEnumerator TutorialTransition(TutorialStep step, bool completed)
        {
            var go = _tutorial.gameObject;
            if (go.activeSelf && _tutorial.alpha > 0f)
            {
                if (completed)
                {
                    _tutorialTick.SetActive(true);
                    yield return new WaitForSecondsRealtime(TutorialTickHold);
                }
                for (float a = _tutorial.alpha; a > 0f; a -= Time.unscaledDeltaTime / TutorialFade) { _tutorial.alpha = a; yield return null; }
                _tutorial.alpha = 0f;
            }
            if (step == TutorialStep.Done) { go.SetActive(false); _tutorialRoutine = null; yield break; }
            _tutorialTick.SetActive(false);
            _tutorialText.text = TutorialText(step);
            _tutorialGlyph.Set(TutorialAction(step));
            bool glyph = TutorialAction(step) != null;
            _tutorialGlyph.gameObject.SetActive(glyph);
            _tutorialText.rectTransform.offsetMin = new Vector2(glyph ? 104f : 54f * (TouchInput.Active ? 2f : 1f), 0f);
            go.SetActive(true);
            for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / TutorialFade) { _tutorial.alpha = a; yield return null; }
            _tutorial.alpha = 1f;
            _tutorialRoutine = null;
        }

        string TutorialText(TutorialStep step)
        {
            bool touch = TouchInput.Active;
            switch (step)
            {
                case TutorialStep.Walk:
                    return touch ? Loc.Get("tut.walk_touch", "Стик слева — походить") : Plain(Loc.Get("tut.walk", "Походить"));
                case TutorialStep.Look:
                    return touch ? Loc.Get("tut.look_touch", "Правая половина экрана — повертеть камерой") : Plain(Loc.Get("tut.look", "Повертеть камерой"));
                case TutorialStep.Take:
                    return touch ? Loc.Get("tut.take_touch", "Кнопка «взять» — взять любую машинку") : Plain(Loc.Get("tut.take", "Взять любую машинку"));
                case TutorialStep.Place:
                    return touch ? Loc.Get("tut.place_touch", "Кнопка «поставить» — подсвеченный стеллаж") : Plain(Loc.Get("tut.place", "Поставить на подсвеченный стеллаж"));
            }
            return "";
        }

        static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s) || !s.Contains("{0}")) return s;
            s = s.Replace("{0}", "").Trim(' ', '—', '-', ':');
            return s.Length > 0 ? char.ToUpperInvariant(s[0]) + s.Substring(1) : s;
        }

        TMP_Text StatRow(Transform parent, string name, int icon, Color shadow)
        {
            var row = UiFactory.Rect(parent, name);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;
            var img = UiFactory.Image(row, "Icon", icon < StatIcons.Length ? StatIcons[icon] : null, Color.white, Image.Type.Simple);
            img.preserveAspect = true;
            UiFactory.Anchored(img.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            var drop = img.gameObject.AddComponent<Shadow>();
            drop.effectColor = shadow;
            drop.effectDistance = new Vector2(1.5f, -1.5f);
            var t = UiFactory.Text(row, "Value", "", 32f, TextAlignmentOptions.Left, Color.white);
            t.fontStyle = FontStyles.Bold;
            UiFactory.Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(56f, 0f), Vector2.zero);
            UiFactory.TextGlow(t, shadow, 0.35f, 0.45f);
            return t;
        }

        AbilitySlot BuildAbilitySlot(Transform parent, int index)
        {
            var root = UiFactory.Rect(parent, "Ability" + (index + 1));
            UiFactory.Anchored(root, Vector2.zero, new Vector2(index * (SlotSize + SlotGap), 0f), new Vector2(SlotSize, SlotSize));
            var frame = UiFactory.Image(root, "Frame", SlotFrame, SlotColor, Image.Type.Sliced);
            frame.pixelsPerUnitMultiplier = 2.4f;
            if (TouchInput.Active)
            {
                frame.raycastTarget = true;
                var press = root.gameObject.AddComponent<TouchPressButton>();
                press.Button = index == 0 ? TouchButton.Ability1 : index == 1 ? TouchButton.Ability2 : TouchButton.Ability3;
                press.Background = frame;
            }
            UiFactory.Anchor(frame.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var icon = UiFactory.Image(root, "Icon", index < AbilityIcons.Length ? AbilityIcons[index] : null, Color.white, Image.Type.Simple);
            icon.preserveAspect = true;
            UiFactory.Anchor(icon.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));
            var fill = UiFactory.Image(root, "Fill", SlotFrame, FillCooldown, Image.Type.Filled);
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = false;
            fill.fillAmount = 0f;
            UiFactory.Anchor(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var key = UiFactory.Glyph(root, "Key", 60f, GameInput.Player.Abilities[index]);
            if (TouchInput.Active) key.gameObject.SetActive(false);
            UiFactory.Anchored(key.Image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(60f, 60f));
            key.Image.rectTransform.pivot = new Vector2(0.5f, 0f);
            root.gameObject.SetActive(false);
            return new AbilitySlot { Root = root.gameObject, Icon = icon, Fill = fill, Key = key };
        }

        const float TouchBig = 180f, TouchMid = 150f, TouchSmall = 144f;
        const float TouchPhoneHeight = 420f, TouchCornerMinScale = 0.5f;

        RectTransform _touchCorner;

        void FitTouchCorner()
        {
            if (_touchCorner == null) return;
            float h = TouchInput.PointHeight != null ? TouchInput.PointHeight() * ShortSide / Mathf.Max(1f, Screen.height) : 0f;
            _touchCorner.localScale = Vector3.one * (h > 0f ? Mathf.Clamp(TouchPhoneHeight / h, TouchCornerMinScale, 1f) : 1f);
        }

        void BuildTouchControls()
        {
            var layer = UiFactory.Rect(_safe, "Touch");
            UiFactory.Anchor(layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            layer.SetSiblingIndex(0);

            var look = UiFactory.Image(layer, "LookArea", null, new Color(0f, 0f, 0f, 0f), Image.Type.Simple);
            look.raycastTarget = true;
            UiFactory.Anchor(look.rectTransform, new Vector2(0.5f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
            look.gameObject.AddComponent<TouchLookArea>();
            _touchLook = look.rectTransform;

            var stickBase = UiFactory.Image(layer, "Stick", Circle, new Color(0.13f, 0.12f, 0.14f, 0.85f), Image.Type.Simple);
            stickBase.raycastTarget = true;
            UiFactory.Anchored(stickBase.rectTransform, Vector2.zero, new Vector2(180f, 180f), new Vector2(240f, 240f));
            stickBase.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var knob = UiFactory.Image(stickBase.transform, "Knob", Circle, new Color(1f, 1f, 1f, 0.85f), Image.Type.Simple);
            UiFactory.Anchored(knob.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));
            var stick = stickBase.gameObject.AddComponent<TouchStick>();
            stick.Knob = knob.rectTransform;
            stick.Radius = 80f;
            _touchStick = stickBase.rectTransform;
            _pulseStick = stickBase.gameObject.AddComponent<UiPulse>();
            _pulseStick.enabled = false;

            _touchCorner = UiFactory.Anchored(UiFactory.Rect(layer, "Corner"), new Vector2(1f, 0f), Vector2.zero, Vector2.zero);
            const float margin = 60f, gap = 24f;
            float rowBottom = margin + TouchBig * 0.5f;
            float rowTop = rowBottom + TouchBig + gap;
            float colRight = -(margin + TouchBig * 0.5f);
            float colMiddle = colRight - TouchBig * 0.5f - gap - TouchMid * 0.5f;
            float colLeft = colMiddle - TouchMid * 0.5f - gap - TouchSmall * 0.5f;
            _pulseTake = TouchButtonUi(_touchCorner, "Take", TouchButton.Interact, TouchIcon(0), new Vector2(1f, 0f), Centered(colRight, rowBottom, TouchBig), TouchBig).AddComponent<UiPulse>();
            _pulseTake.enabled = false;
            _touchTake = (RectTransform)_pulseTake.transform;
            _pulseThrow = TouchButtonUi(_touchCorner, "Throw", TouchButton.Place, TouchIcon(1), new Vector2(1f, 0f), Centered(colRight, rowTop, TouchBig), TouchBig).AddComponent<UiPulse>();
            _pulseThrow.enabled = false;
            _touchThrow = (RectTransform)_pulseThrow.transform;
            _touchJump = (RectTransform)TouchButtonUi(_touchCorner, "Jump", TouchButton.Jump, TouchIcon(2), new Vector2(1f, 0f), Centered(colMiddle, rowTop, TouchMid), TouchMid).transform;
            _touchSprint = TouchButtonUi(_touchCorner, "Sprint", TouchButton.Jump, TouchIcon(6), new Vector2(1f, 0f), Centered(colMiddle, rowBottom, TouchSmall), TouchSmall, true);
            _touchCrouch = TouchButtonUi(_touchCorner, "Crouch", TouchButton.Crouch, TouchIcon(7), new Vector2(1f, 0f), Centered(colLeft, rowBottom, TouchSmall), TouchSmall);
            _touchPause = (RectTransform)TouchButtonUi(layer, "Pause", TouchButton.Pause, TouchIcon(3), new Vector2(1f, 1f), new Vector2(-16f, -16f), 90f).transform;
            UiFactory.Anchored((RectTransform)_balanceText.rectTransform.parent, new Vector2(1f, 1f), new Vector2(-118f, -16f), new Vector2(240f, 56f));
            UiFactory.Anchored(_saveText.rectTransform, new Vector2(1f, 1f), new Vector2(-130f, -80f), new Vector2(240f, 30f));

            _inventoryText.gameObject.SetActive(false);
            _inventoryCountText.rectTransform.SetParent(_touchCorner, false);
            UiFactory.Anchored(_inventoryCountText.rectTransform, new Vector2(1f, 0f), new Vector2(-36f, 444f), new Vector2(384f, 32f));
            _inventoryCountText.fontSize = 24f;
            BuildInventoryWheel(_touchCorner);
            FitTouchCorner();
            UiFactory.Anchored(_abilitiesPanel, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(3f * SlotSize + 2f * SlotGap, SlotSize));
        }

        void BuildInventoryWheel(Transform parent)
        {
            const float rowH = 56f, wheelW = 400f;
            var wheel = UiFactory.Image(parent, "InventoryWheel", null, new Color(0f, 0f, 0f, 0.001f), Image.Type.Simple);
            wheel.raycastTarget = true;
            UiFactory.Anchored(wheel.rectTransform, new Vector2(1f, 0f), new Vector2(-28f, 500f), new Vector2(wheelW, rowH * 5f));
            wheel.gameObject.AddComponent<RectMask2D>();
            _wheel = wheel.rectTransform;
            var plate = UiFactory.Image(wheel.transform, "Plate", SlotFrame, new Color(0.13f, 0.12f, 0.14f, 0.7f), Image.Type.Sliced);
            plate.pixelsPerUnitMultiplier = 2.4f;
            UiFactory.Anchored(plate.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wheelW, rowH));
            var comp = wheel.gameObject.AddComponent<InventoryWheel>();
            comp.Counter = _inventoryCountText;
            comp.Plate = plate;
            _wheelPlate = plate.rectTransform;
            comp.RowHeight = rowH;
            var arrows = UiFactory.Rect(plate.transform, "ScrollArrows");
            UiFactory.Anchored(arrows, new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(32f, 32f));
            var diamond = UiFactory.Image(arrows, "Diamond", null, new Color(1f, 1f, 1f, 0.85f), Image.Type.Simple);
            UiFactory.Anchored(diamond.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f));
            diamond.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var split = UiFactory.Image(arrows, "Split", null, new Color(0.13f, 0.12f, 0.14f, 1f), Image.Type.Simple);
            UiFactory.Anchored(split.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 4f));
            comp.Arrows = arrows.gameObject;
            for (int k = -2; k <= 2; k++)
            {
                var row = UiFactory.Text(wheel.transform, "Row" + (k + 2), "", 26f, TextAlignmentOptions.Right, Color.white);
                row.textWrappingMode = TextWrappingModes.NoWrap;
                row.overflowMode = TextOverflowModes.Ellipsis;
                UiFactory.Anchored(row.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -k * rowH), new Vector2(wheelW - 16f, rowH));
                comp.Rows[k + 2] = row;
            }
            comp.Bind(GameManager.I.Inventory);
        }

        void BuildRotateOverlay()
        {
            var panel = UiFactory.Panel(transform, "RotateOverlay", new Color(0.08f, 0.09f, 0.12f, 0.97f));
            UiFactory.Anchor(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var text = UiFactory.Text(panel, "Text", "", 34f, TextAlignmentOptions.Center, Color.white);
            text.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.Anchor(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(40f, 40f), new Vector2(-40f, -40f));
            Bind(text, "msg.rotate_device", "Поверните телефон горизонтально");
            _rotateOverlay = panel.gameObject;
            panel.gameObject.SetActive(false);
        }

        static Vector2 Centered(float cx, float cy, float size) => new Vector2(cx + size * 0.5f, cy - size * 0.5f);

        Sprite TouchIcon(int i) => TouchIcons != null && i < TouchIcons.Length ? TouchIcons[i] : null;

        GameObject TouchButtonUi(Transform parent, string name, TouchButton button, Sprite icon, Vector2 anchor, Vector2 pos, float size, bool sprintToggle = false)
        {
            var bg = UiFactory.Image(parent, name, SlotFrame, new Color(0.13f, 0.12f, 0.14f, 0.9f), Image.Type.Sliced);
            bg.pixelsPerUnitMultiplier = 2.4f * 72f / size;
            bg.raycastTarget = true;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = UiFactory.Image(rt, "Icon", icon, Color.white, Image.Type.Simple);
            img.preserveAspect = true;
            float pad = size * 0.16f;
            UiFactory.Anchor(img.rectTransform, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
            var press = bg.gameObject.AddComponent<TouchPressButton>();
            press.Button = button;
            press.SprintToggle = sprintToggle;
            press.Background = bg;
            return bg.gameObject;
        }

        void RefreshTouch()
        {
            if (!TouchInput.Active) return;
            var gm = GameManager.I;
            if (_touchSprint != null) { bool on = gm.Upgrades.Has(UpgradeKind.Sprint); if (_touchSprint.activeSelf != on) _touchSprint.SetActive(on); }
            if (_touchCrouch != null) { bool on = gm.Upgrades.Has(UpgradeKind.Crouch); if (_touchCrouch.activeSelf != on) _touchCrouch.SetActive(on); }
        }

        TMP_Text _terminalScore;
        Button _terminalClose;

        void BuildTerminal()
        {
            var w = BuildArcadeWindow("Terminal", new Vector2(1080f, Premium.Supported ? 936f : 880f), "ui.terminal", "Терминал улучшений", true, true);
            _terminal = w.Root;
            _terminalScore = BuildBalanceBox(_terminal);

            var list = UiFactory.Rect(w.Screen, "List");
            UiFactory.Anchor(list, Vector2.zero, Vector2.one, new Vector2(12f, 14f), new Vector2(-12f, -14f));
            UiFactory.Layout(list, 3f, new RectOffset(0, 0, 0, 0));

            var gm = GameManager.I;
            {
                var fill = UiFactory.NeonBox(list, "Row_Premium", ArcadeCost, new Color(0.14f, 0.10f, 0.04f, 1f), 2f);
                _premiumRow = (RectTransform)fill.parent;
                UiFactory.Size(_premiumRow, 0f, 50f);
                _premiumRow.gameObject.AddComponent<UiShimmer>();
                var name = UiFactory.Text(fill, "Name", "", 18f, TextAlignmentOptions.Left, ArcadeCost);
                name.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                name.enableAutoSizing = true;
                name.fontSizeMin = 11f;
                name.fontSizeMax = 18f;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                _premiumName = name;
                UiFactory.Anchor(name.rectTransform, new Vector2(0f, 0f), new Vector2(0.68f, 1f), new Vector2(14f, 0f), Vector2.zero);
                _premiumBuy = UiFactory.NeonButton(fill, "PremiumBuy", "", BuyPremium, ArcadeCost, ArcadeFill(ArcadeCost), ArcadeCost, 18f);
                UiFactory.Anchor(_premiumBuy.GetComponent<RectTransform>(), new Vector2(0.70f, 0.06f), new Vector2(0.995f, 0.94f), Vector2.zero, Vector2.zero);
                _premiumPrice = _premiumBuy.GetComponentInChildren<TMP_Text>();
                _premiumPrice.fontStyle = FontStyles.Bold;
                _premiumPrice.enableAutoSizing = true;
                _premiumPrice.fontSizeMin = 11f;
                _premiumPrice.fontSizeMax = 18f;
                _premiumPrice.textWrappingMode = TextWrappingModes.NoWrap;
                _premiumPrice.margin = new Vector4(30f, 0f, 4f, 0f);
                var iconRt = UiFactory.Rect(_premiumPrice.transform.parent, "Currency");
                _premiumIcon = iconRt.gameObject.AddComponent<RawImage>();
                _premiumIcon.raycastTarget = false;
                _premiumIcon.enabled = false;
                UiFactory.Anchored(iconRt, new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(22f, 22f));
                _premiumRow.gameObject.SetActive(false);
            }
            foreach (var data in gm.Upgrades.All)
            {
                if (data.Source != UpgradeSource.Terminal) continue;
                var rowFill = UiFactory.NeonBox(list, "Row_" + data.UpgradeID, ArcadeNeon, new Color(0.06f, 0.10f, 0.14f, 1f), 2f);
                var rowRoot = (RectTransform)rowFill.parent;
                UiFactory.Size(rowRoot, 0f, 50f);
                var r = new UpgradeRow { Data = data, Frame = rowRoot.GetComponent<Image>() };

                var icon = UiFactory.Image(rowFill, "Icon", data.Icon, Color.white, Image.Type.Simple);
                icon.preserveAspect = true;
                icon.enabled = data.Icon != null;
                r.Icon = icon;
                UiFactory.Anchored(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(36f, 36f));

                r.Name = UiFactory.Text(rowFill, "Name", "", 19f, TextAlignmentOptions.Left, Color.white);
                r.Name.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
                UiFactory.Anchor(r.Name.rectTransform, new Vector2(0f, 0.42f), new Vector2(0.55f, 1f), new Vector2(56f, 0f), new Vector2(0f, -4f));

                var pips = UiFactory.Rect(rowFill, "Pips");
                UiFactory.Anchor(pips, new Vector2(0f, 0f), new Vector2(0.55f, 0.42f), new Vector2(56f, 8f), new Vector2(0f, -2f));
                UiFactory.Layout(pips, 3f, new RectOffset(0, 0, 0, 0), false);
                int steps = Mathf.Clamp(data.MaxLevel, 1, 12);
                r.Pips = new Image[steps];
                for (int i = 0; i < steps; i++)
                {
                    var pip = UiFactory.Image(pips, "Pip" + i, null, PipOff, Image.Type.Simple);
                    UiFactory.Size(pip, 10f, 8f);
                    r.Pips[i] = pip;
                }

                r.Desc = UiFactory.Text(rowFill, "Desc", "", 1f, TextAlignmentOptions.Left, new Color(0f, 0f, 0f, 0f));
                r.Desc.gameObject.SetActive(false);

                r.Level = UiFactory.Text(rowFill, "Level", "", 20f, TextAlignmentOptions.Right, Color.white);
                UiFactory.Anchor(r.Level.rectTransform, new Vector2(0.55f, 0f), new Vector2(0.69f, 1f), Vector2.zero, Vector2.zero);

                r.Cost = UiFactory.Text(rowFill, "Cost", "", 22f, TextAlignmentOptions.Right, ArcadeCost);
                r.Cost.fontStyle = FontStyles.Bold;
                UiFactory.Anchor(r.Cost.rectTransform, new Vector2(0.69f, 0f), new Vector2(0.845f, 1f), Vector2.zero, new Vector2(-10f, 0f));

                var captured = data;
                r.Buy = Bind(UiFactory.NeonButton(rowFill, "Buy", "", () => BuyUpgrade(captured), ArcadeNeon, new Color(0.06f, 0.12f, 0.16f, 1f), ArcadeNeon, 17f), "ui.buy", "Купить");
                UiFactory.Anchor(r.Buy.GetComponent<RectTransform>(), new Vector2(0.85f, 0.06f), new Vector2(0.995f, 0.94f), Vector2.zero, Vector2.zero);
                if (Ads.RewardedAvailable)
                {
                    UiFactory.Anchor(r.Level.rectTransform, new Vector2(0.55f, 0f), new Vector2(0.63f, 1f), Vector2.zero, Vector2.zero);
                    UiFactory.Anchor(r.Cost.rectTransform, new Vector2(0.63f, 0f), new Vector2(0.735f, 1f), Vector2.zero, new Vector2(-8f, 0f));
                    UiFactory.Anchor(r.Buy.GetComponent<RectTransform>(), new Vector2(0.74f, 0.06f), new Vector2(0.86f, 0.94f), Vector2.zero, Vector2.zero);
                    r.Ad = UiFactory.NeonButton(rowFill, "BuyAd", "", () => BuyWithAd(captured), ArcadeCost, ArcadeFill(ArcadeCost), ArcadeCost, 15f);
                    UiFactory.Anchor(r.Ad.GetComponent<RectTransform>(), new Vector2(0.868f, 0.06f), new Vector2(0.995f, 0.94f), Vector2.zero, Vector2.zero);
                    r.AdLabel = r.Ad.GetComponentInChildren<TMP_Text>();
                    r.AdLabel.margin = new Vector4(22f, 0f, 2f, 0f);
                    r.AdLabel.enableAutoSizing = true;
                    r.AdLabel.fontSizeMin = 9f;
                    r.AdLabel.fontSizeMax = 15f;
                    r.AdLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    var play = UiFactory.PlayIcon(r.AdLabel.transform.parent, "Play", ArcadeCost, 14f);
                    UiFactory.Anchored((RectTransform)play.transform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(14f, 14f));
                }
                _rows.Add(r);
            }

            FinishArcadeScreen(w.Screen);
            _terminalClose = Bind(ArcadePanelButton(w, "CloseBig", CloseTerminal, ArcadeNeon, 150f, true), "ui.close", "Закрыть");
            _terminal.gameObject.SetActive(false);
        }

        Button _slotClose;

        void BuildSlot()
        {
            if (SlotVariant.Reels) { BuildSlotReels(); return; }
            const float screenH = 300f;
            var w = BuildArcadeWindow("SlotMachine", new Vector2(1060f, ArcadeHeight(screenH, true, true)), "ui.slot", "Автомат с капсулами", true, true);
            _slot = w.Root;
            _slotBalance = BuildBalanceBox(_slot);
            var screen = w.Screen;

            var prizes = UiFactory.NeonBox(screen, "PrizeBox", ArcadeNeon, new Color(0.05f, 0.09f, 0.13f, 1f), 2f);
            UiFactory.Anchor(prizes.parent as RectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(14f, 14f), new Vector2(320f, -14f));
            BuildPrizeList(prizes, 3, new Vector2(88f, 58f), 38f, 24f);

            _slotResult = UiFactory.Text(screen, "Result", "", 30f, TextAlignmentOptions.Center, Color.white);
            _slotResult.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.Anchor(_slotResult.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(350f, 70f), new Vector2(-34f, -24f));

            _slotRemaining = UiFactory.Text(screen, "Remaining", "", 18f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.55f));
            UiFactory.Anchor(_slotRemaining.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(330f, 18f), new Vector2(-14f, 54f));
            FinishArcadeScreen(screen);

            _spinButton = ArcadePanelButton(w, "Spin", Spin, ArcadeCost, SlotPayWidth, false, 24f, true);
            _spinLabel = _spinButton.GetComponentInChildren<TMP_Text>();
            _slotClose = Bind(ArcadePanelButton(w, "Close", CloseSlot, ArcadeNeon, SlotCancelWidth, false, 22f, true), "ui.cancel", "Отмена");

            _slotButtons.Add(_spinButton);
            if (Ads.RewardedAvailable)
            {
                _spinAdButton = ArcadePanelButton(w, "SpinAd", SpinAd, ArcadeCost, SlotPayWidth, false, 18f, true);
                _spinAdLabel = _spinAdButton.GetComponentInChildren<TMP_Text>();
                _spinAdLabel.margin = new Vector4(30f, 0f, 4f, 0f);
                _spinAdLabel.enableAutoSizing = true;
                _spinAdLabel.fontSizeMin = 11f;
                _spinAdLabel.fontSizeMax = 18f;
                _spinAdLabel.textWrappingMode = TextWrappingModes.NoWrap;
                var play = UiFactory.PlayIcon(_spinAdLabel.transform.parent, "Play", ArcadeCost, 22f);
                UiFactory.Anchored((RectTransform)play.transform, new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(22f, 22f));
                _slotButtons.Add(_spinAdButton);
            }
            _slotButtons.Add(_slotClose);
            LayoutSlotButtons();
            _slot.gameObject.SetActive(false);
        }

        const float SlotPayWidth = 320f, SlotCancelWidth = 240f, SlotButtonGap = 20f;

        void LayoutSlotButtons()
        {
            if (_portrait) { LayoutSlotPortrait(); return; }
            bool ad = _spinAdButton != null && _spinAdButton.gameObject.activeSelf;
            float x = -(SlotPayWidth + SlotCancelWidth + SlotButtonGap + (ad ? SlotPayWidth + SlotButtonGap : 0f)) * 0.5f;
            var center = new Vector2(0.5f, 0.5f);
            UiFactory.Anchored(_spinButton.GetComponent<RectTransform>(), center, new Vector2(x + SlotPayWidth * 0.5f, 0f), new Vector2(SlotPayWidth, ArcadeButtonHeight));
            x += SlotPayWidth + SlotButtonGap;
            if (ad)
            {
                UiFactory.Anchored(_spinAdButton.GetComponent<RectTransform>(), center, new Vector2(x + SlotPayWidth * 0.5f, 0f), new Vector2(SlotPayWidth, ArcadeButtonHeight));
                x += SlotPayWidth + SlotButtonGap;
            }
            UiFactory.Anchored(_slotClose.GetComponent<RectTransform>(), center, new Vector2(x + SlotCancelWidth * 0.5f, 0f), new Vector2(SlotCancelWidth, ArcadeButtonHeight));
        }

        void Spin()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            if (DailyRewards.FreeSpins > 0)
            {
                if (SpinWith(0)) DailyRewards.UseSpin();
                return;
            }
            SpinWith(Premium.Price(gm.Config.SlotSpinCost));
        }

        void SpinAd()
        {
            var gm = GameManager.I;
            if (gm == null || Machine == null || Machine.Busy || _spinning || !Ads.Ready) return;
            Ads.ShowRewarded(ok => { if (ok) SpinWith(0); RefreshSlot(); });
        }

        void BuyWithAd(UpgradeData data)
        {
            var gm = GameManager.I;
            if (gm == null || !Ads.Ready) return;
            bool daily = DailyRewards.Discount;
            int cost = Ads.Discounted(TerminalCost(data));
            if (!gm.Upgrades.CanBuy(data, cost)) return;
            Ads.ShowRewarded(ok =>
            {
                if (ok && gm.Upgrades.TryBuy(data, cost))
                {
                    if (daily) DailyRewards.UseDiscount();
                    Sfx.PlayUi(gm.Config.PurchaseClip);
                    gm.Save.SaveNow("purchase");
                }
                RefreshTerminal();
            });
        }

        void BuyPremium()
        {
            if (!Premium.CanOffer) return;
            Premium.Buy(ok =>
            {
                var gm = GameManager.I;
                if (!ok || gm == null) return;
                Sfx.PlayUi(gm.Config.PurchaseClip);
                Messages.Show(Loc.Get("ui.premium_done", "Спасибо! Реклама отключена, цены вдвое ниже"));
                RefreshTerminal();
                RefreshSlot();
            });
        }

        void RefreshPremiumRow()
        {
            if (_premiumRow == null) return;
            bool show = Premium.CanOffer;
            if (_premiumRow.gameObject.activeSelf != show) _premiumRow.gameObject.SetActive(show);
            if (!show) return;
            var p = Premium.Product;
            _premiumName.text = string.Format(Loc.Get("ui.premium_name", "Без рекламы и скидка {0}% навсегда"), Premium.DiscountPercent);
            string price = !string.IsNullOrEmpty(p.Price) ? p.Price : (p.Title ?? "");
            _premiumPrice.text = price;
            bool icon = p.CurrencyIcon != null;
            if (icon) _premiumIcon.texture = p.CurrencyIcon;
            if (_premiumIcon.enabled != icon) _premiumIcon.enabled = icon;
            _premiumPrice.margin = new Vector4(icon ? 32f : 6f, 0f, 4f, 0f);
            _premiumBuy.interactable = !Ads.Busy;
        }

        bool SpinWith(int cost)
        {
            var gm = GameManager.I;
            var machine = Machine;
            if (gm == null || machine == null || machine.Busy || _spinning) return false;
            int prizes = gm.Upgrades.SlotRemaining, bombs = gm.BombsLeft;
            if (prizes + bombs <= 0) return false;
            UpgradeData reward = null;
            bool bomb = Random.Range(0, prizes + bombs) < bombs;
            if (bomb)
            {
                if (!gm.Economy.TrySpend(cost)) return false;
                gm.BombsDrawn++;
                gm.SpawnBomb(false);
            }
            else
            {
                reward = gm.Upgrades.TrySpin(cost);
                if (reward == null) return false;
                if (reward.Kind == UpgradeKind.PartsCrate) gm.AddCrates(1);
            }
            Analytics.Track("slot_spin", new Dictionary<string, object> { { "cost", cost }, { "won", reward != null }, { "upgrade_id", reward != null ? reward.Kind.ToString() : "bomb" } });
            Trophies.Unlock(Trophy.HighRoller);
            gm.Save.SaveNow("capsule");
            if (SlotVariant.Reels) { StartSpin(reward, bomb); return true; }
            _slot.gameObject.SetActive(false);
            ClearFocus();
            machine.Dispense(reward, bomb);
            return true;
        }

        string RewardText(UpgradeData reward)
        {
            var gm = GameManager.I;
            string name = Loc.Get(reward.DisplayName, reward.DevName);
            return reward.MaxLevel > 1 ? name + " " + gm.Upgrades.Level(reward) + "/" + reward.MaxLevel : name;
        }

        void RefreshSlot()
        {
            var gm = GameManager.I;
            if (gm == null || _slotBalance == null) return;
            _slotBalance.text = FormatMoney(gm.Economy.Balance);
            int left = gm.Upgrades.SlotRemaining + gm.BombsLeft;
            bool free = Machine != null && !Machine.Busy && !_spinning && left > 0;
            if (SlotVariant.Reels) RefreshReelsText(left);
            else
            {
                _slotResult.text = SecondSentenceOnNewLine(left > 0 ? Loc.Get("ui.slot_idle", "В каждой капсуле сюрприз. Купить капсулу?") : Loc.Get("ui.slot_empty", "Пусто. Все капсулы разобраны"));
                _slotRemaining.text = left > 0 ? string.Format(Loc.Get("ui.slot_remaining", "Капсул осталось: {0}"), left) : "";
            }
            int spinCost = DailyRewards.FreeSpins > 0 ? 0 : Premium.Price(gm.Config.SlotSpinCost);
            _spinLabel.text = string.Format(SlotVariant.Reels ? Loc.Get("ui.reels_spin", "Крутить · ${0}") : Loc.Get("ui.spin", "Закинуть · ${0}"), spinCost);
            _spinButton.interactable = free && gm.Economy.CanAfford(spinCost);
            if (_spinAdButton != null)
            {
                bool show = Ads.RewardedAvailable && left > 0;
                if (_spinAdButton.gameObject.activeSelf != show)
                {
                    _spinAdButton.gameObject.SetActive(show);
                    LayoutSlotButtons();
                }
                bool ready = Ads.Ready;
                _spinAdLabel.text = ready
                    ? string.Format(Loc.Get("ui.ad_spin", "За рекламу · ${0}"), 0)
                    : string.Format(Loc.Get("ui.ad_wait", "Реклама через {0}"), Ads.RemainingText());
                _spinAdButton.interactable = ready && free;
            }
            RefreshPrizes();
        }

        static string SecondSentenceOnNewLine(string text)
        {
            int dot = text.IndexOf(". ", System.StringComparison.Ordinal);
            if (dot >= 0) return text.Substring(0, dot + 1) + "\n" + text.Substring(dot + 2);
            int full = text.IndexOf('\u3002');
            return full >= 0 && full < text.Length - 1 ? text.Substring(0, full + 1) + "\n" + text.Substring(full + 1) : text;
        }

        string SlotBonusText(UpgradeKind kind)
        {
            var up = GameManager.I.Upgrades;
            switch (kind)
            {
                case UpgradeKind.Inventory:
                    return up.Has(UpgradeKind.InventoryOverCap) ? "+" + up.Level(UpgradeKind.InventoryOverCap) : null;
                case UpgradeKind.DuplicateHighlight:
                case UpgradeKind.ShelfHighlight:
                case UpgradeKind.AutoCollect:
                {
                    var parts = new List<string>();
                    if (up.Has(UpgradeKind.AbilityCooldown))
                        parts.Add(string.Format(Loc.Get("ui.slot_bonus_cd", "откат ×{0}"), up.Value(UpgradeKind.AbilityCooldown, 1f).ToString("0.0#")));
                    if (kind == UpgradeKind.AutoCollect && up.Has(UpgradeKind.AutoCollectRadius))
                        parts.Add(string.Format(Loc.Get("ui.slot_bonus_radius", "радиус ×{0}"), up.Value(UpgradeKind.AutoCollectRadius, 1f).ToString("0.0#")));
                    if (kind != UpgradeKind.AutoCollect && up.Has(UpgradeKind.AbilityDuration))
                        parts.Add(string.Format(Loc.Get("ui.slot_bonus_duration", "действие ×{0}"), up.Value(UpgradeKind.AbilityDuration, 1f).ToString("0.0#")));
                    return parts.Count > 0 ? string.Join(" · ", parts) : null;
                }
            }
            return null;
        }

        void BuildPause()
        {
            const float buttonH = 56f, spacing = 14f, pad = 24f;
            int count = (TouchInput.Active ? 5 : 6) + (ShowCredits ? 1 : 0);
            float screenH = pad * 2f + count * buttonH + (count - 1) * spacing;
            var w = BuildArcadeWindow("Pause", new Vector2(520f, ArcadeHeight(screenH, false, false)), "ui.pause", "Пауза", false, false);
            _pause = w.Root;
            var list = UiFactory.Rect(w.Screen, "List");
            UiFactory.Anchor(list, Vector2.zero, Vector2.one, new Vector2(28f, pad), new Vector2(-28f, -pad));
            UiFactory.Layout(list, spacing, new RectOffset(0, 0, 0, 0));
            _pauseButtons.Add(Bind(ArcadeButton(list, "Resume", ClosePause, ArcadeNeon, 20f), "ui.resume", "Продолжить"));
            _pauseButtons.Add(Bind(ArcadeButton(list, "Save", () => GameManager.I.Save.SaveNow("manual"), ArcadeNeon, 20f), "ui.save", "Сохранить"));
            _pauseButtons.Add(Bind(ArcadeButton(list, "Settings", OpenSettings, ArcadeNeon, 20f), "ui.settings", "Настройки"));
            var controlsButton = Bind(ArcadeButton(list, "Controls", OpenControls, ArcadeNeon, 20f), "ui.controls", "Управление");
            _controlsButton = controlsButton.gameObject;
            _controlsButton.SetActive(!TouchInput.Active);
            _pauseButtons.Add(controlsButton);
            _pauseButtons.Add(Bind(ArcadeButton(list, "Shuffle", StartShuffle, ArcadeNeon, 20f), "ui.shuffle", "Перемешать кучу"));
            if (ShowCredits) _pauseButtons.Add(Bind(ArcadeButton(list, "Credits", OpenCredits, ArcadeNeon, 20f), "ui.credits", "Авторы"));
            _pauseButtons.Add(Bind(ArcadeButton(list, "NewGame", OpenConfirm, ArcadeRed, 20f), "ui.newgame", "Сбросить прогресс"));
            foreach (var b in _pauseButtons) UiFactory.Size(b, 0f, buttonH);
            FinishArcadeScreen(w.Screen);
            _pause.gameObject.SetActive(false);
        }

        void BuildFade()
        {
            var panel = UiFactory.Panel(transform, "Fade", Color.black);
            UiFactory.Anchor(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _fade = panel.gameObject.AddComponent<CanvasGroup>();
            _fade.blocksRaycasts = true;
            if (ShuffleBackground != null)
            {
                var bgRect = UiFactory.Rect(panel, "Background");
                var bg = bgRect.gameObject.AddComponent<RawImage>();
                bg.texture = ShuffleBackground;
                bg.raycastTarget = false;
                var fitter = bgRect.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = ShuffleBackground.width / (float)ShuffleBackground.height;
            }
            _fadeText = UiFactory.Text(panel, "Text", "", 34f, TextAlignmentOptions.Center, Color.white);
            _fadeText.fontStyle = FontStyles.Bold;
            UiFactory.Anchored(_fadeText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(1400f, 60f));
            UiFactory.TextGlow(_fadeText, new Color(0f, 0f, 0f, 0.9f), 0.4f, 0.5f);
            _fadeSpinner = UiFactory.Image(panel, "Spinner", Spinner, Color.white, Image.Type.Simple);
            _fadeSpinner.raycastTarget = false;
            UiFactory.Anchored(_fadeSpinner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(110f, 110f));
            _fadeSpinner.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        IEnumerator FadeInWhenReady()
        {
            var gm = GameManager.I;
            _fade.gameObject.SetActive(true);
            _fade.alpha = 1f;
            _fadeText.text = Loc.Get("title.loading", "Loading…");
            _fadeSpinner.gameObject.SetActive(true);
            while (!gm.Ready)
            {
                if (Loc.Ready) _fadeText.text = Loc.Get("title.loading", "Loading…");
                yield return null;
            }
            _fadeSpinner.gameObject.SetActive(false);
            _fadeText.text = "";
            yield return NewerRoutine();
            yield return MoveRoutine();
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { _fade.alpha = 1f - t / 0.4f; yield return null; }
            _fade.gameObject.SetActive(false);
        }

        void UpdateFadeSpinner()
        {
            if (_fadeSpinner == null || !_fadeSpinner.gameObject.activeInHierarchy) return;
            _fadeSpinner.rectTransform.Rotate(0f, 0f, -360f * Time.unscaledDeltaTime);
        }

        void StartShuffle()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Shuffling || Fading) return;
            ClosePause();
            StartCoroutine(ShuffleRoutine());
        }

        IEnumerator ShuffleRoutine()
        {
            var gm = GameManager.I;
            _fade.gameObject.SetActive(true);
            _fade.alpha = 0f;
            _fadeText.text = "";
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime) { _fade.alpha = t / 0.3f; yield return null; }
            _fade.alpha = 1f;
            _fadeText.text = Loc.Get("ui.shuffling", "Перемешиваем кучу…");
            _fadeSpinner.gameObject.SetActive(true);
            yield return gm.ShuffleLoose();
            yield return new WaitForSecondsRealtime(0.6f);
            _fadeSpinner.gameObject.SetActive(false);
            _fadeText.text = "";
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { _fade.alpha = 1f - t / 0.4f; yield return null; }
            _fade.gameObject.SetActive(false);
        }

        void BuildSettings()
        {
            const float rowH = 56f, gap = 8f, pad = 20f;
            int rows = (Platform.IsMobile || Platform.IsWeb ? 5 : 6) + (Platform.HasLightBar ? 1 : 0) + (Platform.HighEnd ? 1 : 0);
            float screenH = pad * 2f + rows * rowH + (rows - 1) * gap;
            var w = BuildArcadeWindow("Settings", new Vector2(900f, ArcadeHeight(screenH, false, true)), "ui.settings", "Настройки", false, true);
            _settings = w.Root;
            _settingsList = UiFactory.Rect(w.Screen, "List");
            UiFactory.Anchor(_settingsList, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
            UiFactory.Layout(_settingsList, gap, new RectOffset(0, 0, 0, 0));

            _settingsItems.Add(SettingsSlider("Music", "ui.music", "Музыка", 0f, 1f, () => Settings.MusicVolume, Settings.SetMusicVolume, Percent));
            _settingsItems.Add(SettingsSlider("Sfx", "ui.sfx", "Эффекты", 0f, 1f, () => Settings.SfxVolume, Settings.SetSfxVolume, Percent));
            _settingsItems.Add(SettingsSlider("SensX", "ui.sens_x", "Чувствительность по горизонтали", Settings.SensitivityMin, Settings.SensitivityMax, () => Settings.SensitivityX, Settings.SetSensitivityX, Multiplier));
            _settingsItems.Add(SettingsSlider("SensY", "ui.sens_y", "Чувствительность по вертикали", Settings.SensitivityMin, Settings.SensitivityMax, () => Settings.SensitivityY, Settings.SetSensitivityY, Multiplier));

            var langRow = ArcadeRow(_settingsList, "Language", "ui.language", "Язык", rowH);
            _languageButton = ArcadeButton(langRow, "Cycle", () => CycleLanguage(1), ArcadeNeon, 18f);
            _languageLabel = _languageButton.GetComponentInChildren<TMP_Text>();
            UiFactory.Anchor(_languageButton.GetComponent<RectTransform>(), new Vector2(0.72f, 0.14f), new Vector2(1f, 0.86f), Vector2.zero, new Vector2(-10f, 0f));
            _settingsItems.Add(_languageButton);
            RefreshLanguage();

            var vibRow = ArcadeRow(_settingsList, "Vibration", "ui.vibration", "Вибрация", rowH);
            _vibrationRow = vibRow.parent.gameObject;
            _vibrationButton = ArcadeButton(vibRow, "Toggle", () => { Settings.SetVibration(!Settings.Vibration); RefreshVibration(); }, ArcadeNeon, 18f);
            _vibrationLabel = _vibrationButton.GetComponentInChildren<TMP_Text>();
            UiFactory.Anchor(_vibrationButton.GetComponent<RectTransform>(), new Vector2(0.72f, 0.14f), new Vector2(1f, 0.86f), Vector2.zero, new Vector2(-10f, 0f));
            _settingsItems.Add(_vibrationButton);
            RefreshVibration();

            var lightRow = ArcadeRow(_settingsList, "LightBar", "ui.lightbar", "Световая панель", rowH);
            _lightBarRow = lightRow.parent.gameObject;
            _lightBarButton = ArcadeButton(lightRow, "Toggle", () => { Settings.SetLightBar(!Settings.LightBar); RefreshLightBar(); }, ArcadeNeon, 18f);
            _lightBarLabel = _lightBarButton.GetComponentInChildren<TMP_Text>();
            UiFactory.Anchor(_lightBarButton.GetComponent<RectTransform>(), new Vector2(0.72f, 0.14f), new Vector2(1f, 0.86f), Vector2.zero, new Vector2(-10f, 0f));
            _settingsItems.Add(_lightBarButton);
            RefreshLightBar();

            var graphicsRow = ArcadeRow(_settingsList, "Graphics", "ui.graphics", "Графика", rowH);
            _graphicsRow = graphicsRow.parent.gameObject;
            _graphicsButton = ArcadeButton(graphicsRow, "Toggle", () => { Settings.SetGraphics((Settings.Graphics + 1) % 3); RefreshGraphics(); }, ArcadeNeon, 18f);
            _graphicsLabel = _graphicsButton.GetComponentInChildren<TMP_Text>();
            UiFactory.Anchor(_graphicsButton.GetComponent<RectTransform>(), new Vector2(0.60f, 0.14f), new Vector2(1f, 0.86f), Vector2.zero, new Vector2(-10f, 0f));
            _settingsItems.Add(_graphicsButton);
            RefreshGraphics();

            FinishArcadeScreen(w.Screen);
            var back = Bind(ArcadePanelButton(w, "Back", () => CloseSettings(true), ArcadeNeon, 150f, true), "ui.back", "Назад");
            _settingsItems.Add(back);
            _settings.gameObject.SetActive(false);
        }

        static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
        static string Multiplier(float v) => "×" + v.ToString("0.0");

        Slider SettingsSlider(string name, string labelKey, string labelFallback, float min, float max, System.Func<float> current, System.Action<float> apply, System.Func<float, string> format)
        {
            var row = ArcadeRow(_settingsList, name, labelKey, labelFallback, 56f);
            float value = current();
            var slider = UiFactory.Slider(row, "Slider", min, max, value);
            UiFactory.Anchor(slider.GetComponent<RectTransform>(), new Vector2(0.60f, 0f), new Vector2(0.87f, 1f), Vector2.zero, Vector2.zero);
            var valueText = UiFactory.Text(row, "Value", format(value), 20f, TextAlignmentOptions.Right, ArcadeCost);
            valueText.fontStyle = FontStyles.Bold;
            UiFactory.Anchor(valueText.rectTransform, new Vector2(0.89f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-14f, 0f));
            slider.onValueChanged.AddListener(v => { apply(v); valueText.text = format(v); });
            _settingsRefreshers.Add(() => { float v = current(); slider.SetValueWithoutNotify(v); valueText.text = format(v); });
            _arcadeFrames[slider] = row.parent.GetComponent<Image>();
            return slider;
        }

        void CycleLanguage(int dir)
        {
            var locales = LocalizationSettings.AvailableLocales != null ? LocalizationSettings.AvailableLocales.Locales : null;
            if (locales == null || locales.Count == 0) return;
            int n = locales.Count;
            int i = locales.IndexOf(LocalizationSettings.SelectedLocale);
            i = ((i + dir) % n + n) % n;
            var locale = locales[i];
            LocalizationSettings.SelectedLocale = locale;
            Settings.SetLocale(locale.Identifier.Code);
        }

        public static readonly System.Collections.Generic.Dictionary<string, string> LanguageNames = new System.Collections.Generic.Dictionary<string, string>
        {
            { "da", "Dansk" }, { "de", "Deutsch" }, { "en", "English" }, { "es", "Español" }, { "fi", "Suomi" },
            { "fr", "Français" }, { "it", "Italiano" }, { "ja", "日本語" }, { "ko", "한국어" }, { "nl", "Nederlands" },
            { "no", "Norsk" }, { "pl", "Polski" }, { "pt-BR", "Português (Brasil)" }, { "ru", "Русский" }, { "sv", "Svenska" },
            { "tr", "Türkçe" }, { "uk", "Українська" }, { "zh", "简体中文" }, { "zh-Hant", "繁體中文" },
        };

        static string LocaleName(Locale locale)
        {
            if (locale == null) return "";
            if (LanguageNames.TryGetValue(locale.Identifier.Code, out var known)) return known;
            var ci = locale.Identifier.CultureInfo;
            string name = ci != null ? ci.NativeName : locale.LocaleName;
            if (string.IsNullOrEmpty(name)) return locale.Identifier.Code;
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        void RefreshLanguage()
        {
            if (_languageLabel == null) return;
            _languageLabel.text = Loc.Ready ? LocaleName(LocalizationSettings.SelectedLocale) : Loc.Get("ui.language", "Язык");
        }

        static (GameAction[] Actions, string Key, string Fallback)[] ControlRows()
        {
            var p = GameInput.Player;
            return new[]
            {
                (new[] { p.Move }, "ctl.move", "Передвижение"),
                (new[] { p.Look }, "ctl.look", "Обзор"),
                (new[] { p.Jump }, "ctl.jump", "Прыжок"),
                (new[] { p.Sprint }, "ctl.sprint", "Бег"),
                (new[] { p.Crouch }, "ctl.crouch", "Присед"),
                (new[] { p.Interact }, "ctl.interact", "Взять"),
                (new[] { p.Place }, "ctl.place", "Поставить на полку или бросить"),
                (new[] { p.PrevItem, p.NextItem, p.Scroll }, "ctl.select", "Выбор предмета в руках"),
                (new[] { p.Ability1 }, "ctl.ability1", "Поиск совпадений"),
                (new[] { p.Ability2 }, "ctl.ability2", "Автосбор совпадений"),
                (new[] { p.Ability3 }, "ctl.ability3", "Подсветка стеллажа"),
            };
        }

        void BuildControls()
        {
            const float rowH = 50f, gap = 0f, pad = 8f;
            var rows = ControlRows();
            float screenH = pad * 2f + rows.Length * rowH + (rows.Length - 1) * gap;
            var w = BuildArcadeWindow("Controls", new Vector2(900f, ArcadeHeight(screenH, false, true)), "ui.controls", "Управление", false, true);
            _controls = w.Root;
            _controlsList = UiFactory.Rect(w.Screen, "List");
            UiFactory.Anchor(_controlsList, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
            UiFactory.Layout(_controlsList, gap, new RectOffset(0, 0, 0, 0));
            foreach (var row in rows)
            {
                var r = UiFactory.Rect(_controlsList, "Row_" + row.Key);
                UiFactory.Size(r, 0f, rowH);
                var glyphs = UiFactory.Rect(r, "Glyphs");
                UiFactory.Anchor(glyphs, new Vector2(0.03f, 0f), new Vector2(0.21f, 1f), Vector2.zero, Vector2.zero);
                var g = glyphs.gameObject.AddComponent<HorizontalLayoutGroup>();
                g.spacing = 6f;
                g.childAlignment = TextAnchor.MiddleCenter;
                g.childForceExpandWidth = false;
                g.childForceExpandHeight = false;
                g.childControlWidth = false;
                g.childControlHeight = false;
                foreach (var action in row.Actions)
                    UiFactory.Glyph(glyphs, action.Id, 64f, action, 0, ArcadeCost);
                var desc = UiFactory.Text(r, "Desc", Loc.Get(row.Key, row.Fallback), 22f, TextAlignmentOptions.Left, Color.white);
                UiFactory.Anchor(desc.rectTransform, new Vector2(0.54f, 0f), Vector2.one, Vector2.zero, Vector2.zero);
                _controlsDescs.Add(Bind(desc, row.Key, row.Fallback));
            }
            FinishArcadeScreen(w.Screen);
            var back = Bind(ArcadePanelButton(w, "Back", () => CloseControls(true), ArcadeNeon, 150f, true), "ui.back", "Назад");
            _controlsItems.Add(back);
            _controls.gameObject.SetActive(false);
        }

        void RefreshControls() { }

        void OpenControls()
        {
            _pause.gameObject.SetActive(false);
            _controls.gameObject.SetActive(true);
            _focused = FirstCandidate(_controlsItems);
        }

        void CloseControls(bool backToPause)
        {
            _controls.gameObject.SetActive(false);
            ClearFocus();
            if (backToPause) OpenPause();
        }

        const string CreditsText =
            "<align=center><color=#FFD138>CREATED BY</color></align>\n" +
            "<align=center>Maksim Mullin</align>\n" +
            "\n" +
            "<align=center><color=#FFD138>PUBLISHING SUPPORT</color></align>\n" +
            "<indent=7%>Kyrylo Diemkov<pos=57%><color=#B8B8B8>Executive Producer</color></indent>\n" +
            "<indent=7%>Yulia Mironenko<pos=57%><color=#B8B8B8>Release Manager</color></indent>\n" +
            "<indent=7%>Anton Barbatiuk<pos=57%><color=#B8B8B8>Quality Assurance</color></indent>\n" +
            "<indent=7%>Dmytro Kovbas<pos=57%><color=#B8B8B8>Console SDK</color></indent>\n" +
            "<indent=7%>Anna Kovalenko<pos=57%><color=#B8B8B8>Key Art & Icons</color></indent>";

        void BuildCredits()
        {
            const float pad = 32f, lineH = 42f;
            const int lines = 9;
            float screenH = pad * 2f + lines * lineH;
            var w = BuildArcadeWindow("Credits", new Vector2(820f, ArcadeHeight(screenH, false, true)), "ui.credits", "Авторы", false, true);
            _credits = w.Root;
            var text = UiFactory.Text(w.Screen, "Text", "", 26f, TextAlignmentOptions.Left, Color.white);
            text.richText = true;
            text.lineSpacing = 40f;
            UiFactory.Anchor(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(48f, pad), new Vector2(-48f, -pad));
            Bind(text, "ui.credits_body", CreditsText);
            FinishArcadeScreen(w.Screen);
            var back = Bind(ArcadePanelButton(w, "Back", () => CloseCredits(true), ArcadeNeon, 150f, true), "ui.back", "Назад");
            _creditsItems.Add(back);
            _credits.gameObject.SetActive(false);
        }

        void OpenCredits()
        {
            _pause.gameObject.SetActive(false);
            _credits.gameObject.SetActive(true);
            _focused = FirstCandidate(_creditsItems);
        }

        void CloseCredits(bool backToPause)
        {
            _credits.gameObject.SetActive(false);
            ClearFocus();
            if (backToPause) OpenPause();
        }

        void RefreshVibration()
        {
            if (_vibrationLabel != null) _vibrationLabel.text = Settings.Vibration ? Loc.Get("ui.on", "Вкл") : Loc.Get("ui.off", "Выкл");
        }

        void RefreshGraphics()
        {
            if (_graphicsLabel == null) return;
            _graphicsLabel.text = Settings.Graphics == 0 ? Loc.Get("ui.gfx.performance", "Производительность") : Settings.Graphics == 2 ? Loc.Get("ui.gfx.quality", "Качество") : Loc.Get("ui.gfx.balanced", "Баланс");
        }

        void RefreshLightBar()
        {
            if (_lightBarLabel != null) _lightBarLabel.text = Settings.LightBar ? Loc.Get("ui.on", "Вкл") : Loc.Get("ui.off", "Выкл");
        }

        void OpenSettings()
        {
            _pause.gameObject.SetActive(false);
            foreach (var refresh in _settingsRefreshers) refresh();
            RefreshVibration();
            RefreshLightBar();
            RefreshLanguage();
            if (_vibrationRow != null) _vibrationRow.SetActive(!Platform.IsMobile && !Platform.IsWeb);
            if (_lightBarRow != null) _lightBarRow.SetActive(Platform.HasLightBar);
            if (_graphicsRow != null) _graphicsRow.SetActive(Platform.HighEnd);
            RefreshGraphics();
            _settings.gameObject.SetActive(true);
            _focused = FirstCandidate(_settingsItems);
        }

        void CloseSettings(bool backToPause)
        {
            Settings.Flush();
            _settings.gameObject.SetActive(false);
            ClearFocus();
            if (backToPause) OpenPause();
        }

        void ResetSave()
        {
            var gm = GameManager.I;
            gm.Save.ClearSave();
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        public void OpenTerminal()
        {
            Analytics.Track("terminal_opened", Analytics.Window(Analytics.FirstTime("terminal")));
            RefreshTerminal();
            _terminal.gameObject.SetActive(true);
            _focused = FirstCandidate(TerminalCandidates());
        }

        public void CloseTerminal() { _terminal.gameObject.SetActive(false); ClearFocus(); Ads.TryInterstitial(); }
        public void OpenSlot()
        {
            var machine = Machine;
            if (machine != null && machine.BallReady) { OpenPrize(); return; }
            if (machine != null && machine.Dispensing) return;
            _spinUntil = -1f;
            Analytics.Track("slot_opened", Analytics.Window(Analytics.FirstTime("slot")));
            RefreshSlot();
            _slot.gameObject.SetActive(true);
            _focused = FirstCandidate(_slotButtons);
        }
        public void CloseSlot() { _slot.gameObject.SetActive(false); ClearFocus(); }
        public void OpenPause() { _pause.gameObject.SetActive(true); _focused = FirstCandidate(_pauseButtons); }
        public void ClosePause() { _pause.gameObject.SetActive(false); ClearFocus(); }

        static bool GamepadActive() => GameInput.GamepadConnected && ActiveDevice.Gamepad;

        IEnumerable<Selectable> TerminalCandidates()
        {
            if (_premiumBuy != null && _premiumRow.gameObject.activeSelf) yield return _premiumBuy;
            foreach (var r in _rows) { yield return r.Buy; if (r.Ad != null && r.Ad.gameObject.activeSelf) yield return r.Ad; }
            if (_terminalClose != null) yield return _terminalClose;
        }

        static bool Selectable_(Selectable b) => b != null && b.interactable && b.gameObject.activeInHierarchy;

        static Selectable FirstCandidate(IEnumerable<Selectable> buttons)
        {
            foreach (var b in buttons) if (Selectable_(b)) return b;
            return null;
        }

        void ClearFocus()
        {
            if (_focused != null) _focused.transform.localScale = Vector3.one;
            _focused = null;
        }

        void UpdateMenuFocus()
        {
            if (!AnyOpen) return;
            var gm = GameManager.I;
            var list = new List<Selectable>(MoveOpen ? _moveButtons : NewerOpen ? _newerButtons : RefundOpen ? _refundButtons : DailyOpen ? _dailyButtons : TerminalOpen ? TerminalCandidates() : SlotOpen ? _slotButtons : PrizeOpen ? _prizeButtons : UpgradeOpen ? _upgradeButtons : ConfirmOpen ? _confirmButtons : SettingsOpen ? _settingsItems : ControlsOpen ? _controlsItems : CreditsOpen ? _creditsItems : _pauseButtons);
            if (_focused != null && !Selectable_(_focused)) _focused = Step(list, _focused, 1) ?? FirstCandidate(list);
            if (_focused == null) _focused = FirstCandidate(list);

            if (GameInput.Ui.Cancel.Pressed())
            {
                if (MoveOpen) CloseMove(); else if (NewerOpen) CloseNewer(); else if (RefundOpen) CloseRefund(); else if (DailyOpen) ClaimDaily(); else if (TerminalOpen) CloseTerminal(); else if (SlotOpen) CloseSlot(); else if (PrizeOpen) ClosePrize(); else if (UpgradeOpen) CloseUpgrade(); else if (ConfirmOpen) CloseConfirm(); else if (SettingsOpen) CloseSettings(true); else if (ControlsOpen) CloseControls(true); else if (CreditsOpen) CloseCredits(true); else ClosePause();
                return;
            }
            {
                var nav = GameInput.Ui.Navigate.VectorValue;
                int dir = nav.y > 0.5f ? -1 : nav.y < -0.5f ? 1 : 0;
                int side = nav.x > 0.5f ? 1 : nav.x < -0.5f ? -1 : 0;
                if (dir == 0 && side == 0) _navRepeatAt = 0f;
                else if (_navRepeatAt == 0f || Time.unscaledTime >= _navRepeatAt)
                {
                    bool repeat = _navRepeatAt != 0f;
                    _navRepeatAt = Time.unscaledTime + (repeat ? NavRepeatNext : NavRepeatFirst);
                    if (dir != 0)
                    {
                        var next = Step(list, _focused, dir);
                        if (next != null && next != _focused)
                        {
                            if (_focused != null) _focused.transform.localScale = Vector3.one;
                            _focused = next;
                            Sfx.PlayUi(gm.Config.UiMoveClip);
                            Rumble.UiMove();
                        }
                    }
                    else if (_focused is Slider slider)
                        slider.value = Mathf.Clamp(slider.value + side * SliderStep * (slider.maxValue - slider.minValue), slider.minValue, slider.maxValue);
                    else if (side != 0 && (ConfirmOpen || SlotOpen))
                    {
                        var next = Step(list, _focused, side);
                        if (next != null && next != _focused)
                        {
                            if (_focused != null) _focused.transform.localScale = Vector3.one;
                            _focused = next;
                            Sfx.PlayUi(gm.Config.UiMoveClip);
                            Rumble.UiMove();
                        }
                    }
                }
            }
            if (GameInput.Ui.Submit.Pressed() && _focused is Button button && Selectable_(button))
                button.onClick.Invoke();

            bool pulse = GamepadActive();
            foreach (var b in list)
            {
                float scale = pulse && b == _focused ? 1f + PulseAmount * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseHz * Mathf.PI * 2f)) : 1f;
                if (b.transform.localScale.x != scale) b.transform.localScale = new Vector3(scale, scale, 1f);
            }
            if (TerminalOpen) RefreshTerminalFocus();
            RefreshArcadeFocus();
        }

        void Paint(Selectable b, Color idle)
        {
            if (b == null) return;
            var want = b == _focused ? ArcadeFocus : idle;
            var img = b.GetComponent<Image>();
            if (img != null && img.color != want) img.color = want;
            var label = b.transform.Find("Fill/Label");
            if (label != null)
            {
                var text = label.GetComponent<TMP_Text>();
                if (text != null && text.color != want) text.color = want;
            }
        }

        void RefreshTerminalFocus()
        {
            foreach (var r in _rows)
            {
                if (r.Frame == null) continue;
                bool active = r.Buy == _focused;
                var want = active ? ArcadeFocus : ArcadeNeon;
                if (r.Frame.color != want) r.Frame.color = want;
                var label = r.Buy.transform.Find("Fill/Label") as RectTransform;
                if (label != null)
                {
                    var text = label.GetComponent<TMP_Text>();
                    if (text != null && text.color != want) text.color = want;
                }
                var buyFrame = r.Buy.GetComponent<Image>();
                if (buyFrame != null && buyFrame.color != want) buyFrame.color = want;
            }
        }

        static Selectable Step(List<Selectable> list, Selectable from, int dir)
        {
            if (list.Count == 0) return null;
            int start = from != null ? list.IndexOf(from) : -1;
            for (int k = 1; k <= list.Count; k++)
            {
                int i = ((start + dir * k) % list.Count + list.Count) % list.Count;
                if (Selectable_(list[i])) return list[i];
            }
            return null;
        }

        void RefreshStats()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            _carsText.text = gm.PlacedValid + "/" + gm.TotalCars;
            _shelvesText.text = gm.ClosedShelves + "/" + gm.TotalShelves;
            _collectiblesText.text = gm.Crates.ToString();
            RefreshUpgrade();
            float b = gm.Economy.Balance;
            _balanceText.text = FormatMoney(b);
            _balanceText.color = b < 0f ? new Color(1f, 0.35f, 0.35f) : Color.white;
        }

        public static string FormatMoney(float b) => (b < 0f ? "-$" : "$") + Mathf.Abs(b).ToString("0.##");

        void RefreshInventory()
        {
            var gm = GameManager.I;
            if (gm == null || gm.Inventory == null) return;
            var inv = gm.Inventory;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < inv.Items.Count; i++)
            {
                var d = inv.Items[i].Data;
                string name = Loc.Get(d.DisplayName, d.DevName);
                if (i == inv.ActiveIndex) sb.Append("<size=130%><color=#FFFFFF>").Append(name).Append("</color></size>");
                else sb.Append("<color=#B0B0B0>").Append(name).Append("</color>");
                if (i < inv.Items.Count - 1) sb.Append('\n');
            }
            _inventoryText.text = sb.ToString();
            _inventoryCountText.text = inv.Items.Count + "/" + inv.Capacity;
            _inventoryCountText.color = gm.Upgrades.Has(UpgradeKind.InventoryOverCap) ? Gold : Color.white;
        }

        void RefreshAbilities()
        {
            if (Abilities == null) return;
            for (int i = 0; i < 3; i++)
            {
                var slot = _abilitySlots[i];
                if (slot == null) continue;
                bool unlocked = Abilities.IsUnlocked(i);
                if (slot.Root.activeSelf != unlocked) slot.Root.SetActive(unlocked);
                if (!unlocked) continue;
                float active = Abilities.ActiveRemaining(i);
                float cd = Abilities.CooldownRemaining(i);
                bool boosted = Abilities.IsBoosted(i);
                if (active > 0f)
                {
                    slot.Fill.color = FillActive;
                    slot.Fill.fillAmount = active / Mathf.Max(0.01f, Abilities.ActiveTotal(i));
                    slot.Icon.color = boosted ? Gold : Color.white;
                }
                else if (cd > 0f)
                {
                    slot.Fill.color = FillCooldown;
                    slot.Fill.fillAmount = cd / Mathf.Max(0.01f, Abilities.CooldownTotal(i));
                    slot.Icon.color = boosted ? GoldCooldown : IconCooldown;
                }
                else
                {
                    slot.Fill.fillAmount = 0f;
                    slot.Icon.color = boosted ? Gold : Color.white;
                }
                if (GameManager.I.BombInHands) slot.Icon.color = boosted ? GoldCooldown : IconCooldown;
            }
        }

        void RefreshTerminal()
        {
            var gm = GameManager.I;
            if (gm == null || _terminalScore == null) return;
            if (_coupon != null) _coupon.Set(DailyRewards.Discount);
            _terminalScore.text = FormatMoney(gm.Economy.Balance);
            RefreshPremiumRow();
            foreach (var r in _rows)
            {
                int level = gm.Upgrades.Level(r.Data);
                bool maxed = gm.Upgrades.IsMaxed(r.Data);
                r.Name.text = Loc.Get(r.Data.DisplayName, r.Data.DevName);
                r.Desc.text = Loc.Get(r.Data.Description, r.Data.DevDescription);
                string bonus = SlotBonusText(r.Data.Kind);
                string steps = level + "/" + r.Data.MaxLevel;
                string extra = bonus != null ? "<size=13><color=" + GoldHex + ">" + bonus + "</color></size>" : "";
                r.Level.text = bonus == null ? steps : _portrait ? extra + "  " + steps : steps + "\n" + extra;
                if (r.Icon != null) r.Icon.color = bonus != null ? Gold : Color.white;
                r.Cost.text = maxed ? Loc.Get("ui.max", "Макс.") : "$" + TerminalCost(r.Data);
                r.Buy.interactable = gm.Upgrades.CanBuy(r.Data, TerminalCost(r.Data));
                if (r.Ad != null)
                {
                    if (r.Ad.gameObject.activeSelf != Ads.RewardedAvailable) r.Ad.gameObject.SetActive(Ads.RewardedAvailable);
                    bool ready = Ads.Ready;
                    r.AdLabel.text = ready
                        ? string.Format(Loc.Get("ui.ad_buy", "Реклама -{0}%"), Ads.DiscountPercent)
                        : Ads.RemainingText();
                    r.Ad.interactable = ready && !maxed && gm.Upgrades.CanBuy(r.Data, Ads.Discounted(TerminalCost(r.Data)));
                }
                if (r.Pips != null)
                {
                    float per = r.Data.MaxLevel / (float)r.Pips.Length;
                    for (int i = 0; i < r.Pips.Length; i++)
                        r.Pips[i].color = level >= Mathf.CeilToInt((i + 1) * per) ? PipOn : PipOff;
                }
            }
        }
    }
}
