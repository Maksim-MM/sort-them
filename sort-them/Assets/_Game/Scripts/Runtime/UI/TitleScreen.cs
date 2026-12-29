using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SortThem
{
    public class TitleScreen : MonoBehaviour
    {
        public Texture Background;
        public Texture LogoRu;
        public Texture LogoEn;
        public AssetReferenceT<AudioClip>[] Music = System.Array.Empty<AssetReferenceT<AudioClip>>();
        public AudioClip Click;
        public CarCatalog Catalog;
        public string NextScene = "Main";

        const string KeyButton = "title.press_button";
        const string KeyKey = "title.press_key";
        const string KeyTouch = "title.press_touch";
        const string KeyLoading = "title.loading";
        const float FadeTime = 0.45f;

        string _textButton = "Press Any Button";
        string _textKey = "Press Any Key";
        string _textTouch = "Tap to Start";
        string _textLoading = "Loading…";
        TMP_Text _label;
        RawImage _logo;
        Image _fade;
        AudioSource _music;
        AsyncOperationHandle<AudioClip> _musicHandle;
        AsyncOperation _load;
        bool _ready, _started, _loadStarted, _sawKbm, _sawTouch;
        float _shownAt;

        IEnumerator Start()
        {
            BuildUi();
            yield return Platform.WaitUntil(() => SavesReady.IsReady, 10f);
            Settings.EnsureLoaded();
            if (!Platform.QuickStart) PlayMusic();
            yield return InitLocalization();
            ShowLogo();
            _ready = true;
            _shownAt = Time.unscaledTime;
            if (!Platform.QuickStart) Platform.RaiseGameReady();
            CarAssets.Preload(Catalog);
            if (Platform.QuickStart)
            {
                SceneManager.LoadSceneAsync(NextScene, LoadSceneMode.Single);
                yield break;
            }
            while (CarAssets.Total > 0 && !CarAssets.IsReady) yield return null;
            _load = SceneManager.LoadSceneAsync(NextScene, LoadSceneMode.Single);
            if (_load != null) _load.allowSceneActivation = false;
            _loadStarted = true;
        }

        void Update()
        {
            TrackDevice();
            if (_label != null && !_started)
            {
                _label.text = LabelText();
                if (_ready)
                {
                    float t = Time.unscaledTime - _shownAt;
                    _label.alpha = Mathf.Clamp01(t / 0.6f);
                    float scale = 1f + 0.06f * (0.5f - 0.5f * Mathf.Cos(t * 3.2f));
                    _label.rectTransform.localScale = new Vector3(scale, scale, 1f);
                }
            }
            if (_ready && !_started)
            {
                bool fromPad = false;
                if (Platform.QuickStart || AnyPress(out fromPad)) StartCoroutine(Go(fromPad));
            }
            Rumble.Tick();
        }

        IEnumerator Go(bool fromPad)
        {
            _started = true;
            if (!Platform.QuickStart) Sfx.PlayUi(Click);
            if (fromPad) Rumble.UiClick();
            _label.text = _textLoading;
            _label.rectTransform.localScale = Vector3.one;
            _label.alpha = 1f;
            while (!_loadStarted) yield return null;
            float startMusic = _music != null ? _music.volume : 0f;
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                if (_music != null) _music.volume = Mathf.Lerp(startMusic, 0f, t / FadeTime);
                yield return null;
            }
            Rumble.Stop();
            if (_load == null) { SceneManager.LoadScene(NextScene); yield break; }
            while (_load.progress < 0.9f) yield return null;
            _load.allowSceneActivation = true;
        }

        void TrackDevice()
        {
            ActiveDevice.Poll();
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.anyKey.isPressed || mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.5f) _sawKbm = true;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed) _sawTouch = true;
        }

        bool ShowPad() => ActiveDevice.Console || ActiveDevice.Gamepad || Gamepad.current != null && !_sawKbm;

        string LabelText()
        {
            bool touch = !ActiveDevice.Console && (_sawTouch || Platform.IsMobile && !ActiveDevice.Gamepad);
            if (touch) return _textTouch;
            return ShowPad() ? _textButton : _textKey;
        }

        static bool AnyPress(out bool fromPad)
        {
            fromPad = true;
            foreach (var pad in Gamepad.all)
            {
                if (Hit(pad.buttonSouth) || Hit(pad.buttonEast) || Hit(pad.buttonWest) || Hit(pad.buttonNorth)
                    || Hit(pad.leftShoulder) || Hit(pad.rightShoulder) || Hit(pad.leftTrigger) || Hit(pad.rightTrigger)
                    || Hit(pad.leftStickButton) || Hit(pad.rightStickButton) || Hit(pad.selectButton)
                    || Hit(pad.dpad.up) || Hit(pad.dpad.down) || Hit(pad.dpad.left) || Hit(pad.dpad.right))
                    return true;
            }
            fromPad = false;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) return true;
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame && !kb.escapeKey.isPressed) return true;
            var mouse = Mouse.current;
            return mouse != null && (Hit(mouse.leftButton) || Hit(mouse.rightButton) || Hit(mouse.middleButton));
        }

        static bool Hit(ButtonControl b) => b != null && b.wasPressedThisFrame;

        void PlayMusic()
        {
            if (Music == null || Music.Length == 0) return;
            var track = Music[Random.Range(0, Music.Length)];
            if (track == null || !track.RuntimeKeyIsValid()) return;
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.spatialBlend = 0f;
            _music.playOnAwake = false;
            _music.volume = Settings.MusicVolume;
            _musicHandle = Addressables.LoadAssetAsync<AudioClip>(track);
            _musicHandle.Completed += h =>
            {
                if (h.Status != AsyncOperationStatus.Succeeded || h.Result == null || _music == null) return;
                _music.clip = h.Result;
                _music.Play();
            };
        }

        void OnDestroy()
        {
            if (_musicHandle.IsValid()) Addressables.Release(_musicHandle);
        }

        IEnumerator InitLocalization()
        {
            if (!LocalizationSettings.HasSettings) yield break;
            yield return Platform.WaitUntil(() => LocalizationSettings.InitializationOperation.IsDone, 10f);
            var op = LocalizationSettings.InitializationOperation;
            if (!op.IsDone || op.Status != UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded) yield break;
            if (!string.IsNullOrEmpty(Settings.Locale))
            {
                var saved = LocalizationSettings.AvailableLocales.GetLocale(Settings.Locale);
                if (saved != null && LocalizationSettings.SelectedLocale != saved) LocalizationSettings.SelectedLocale = saved;
            }
            var table = LocalizationSettings.StringDatabase.GetTableAsync(Loc.Table);
            yield return Platform.WaitUntil(() => table.IsDone, 5f);
            Fonts.Apply(LocalizationSettings.SelectedLocale?.Identifier.Code);
            _textButton = Localized(KeyButton, _textButton);
            _textKey = Localized(KeyKey, _textKey);
            _textTouch = Localized(KeyTouch, _textTouch);
            _textLoading = Localized(KeyLoading, _textLoading);
        }

        void ShowLogo()
        {
            if (_logo == null) return;
            var tex = LogoEn;
#if UNITY_WEBGL
            bool localized = LocalizationSettings.HasSettings && LocalizationSettings.InitializationOperation.IsDone
                && LocalizationSettings.InitializationOperation.Status == AsyncOperationStatus.Succeeded;
            string code = localized ? LocalizationSettings.SelectedLocale?.Identifier.Code : null;
            if (!string.IsNullOrEmpty(code) && code.StartsWith("ru") && LogoRu != null) tex = LogoRu;
#endif
            if (tex == null) return;
            _logo.texture = tex;
            _logo.enabled = true;
        }

        static string Localized(string key, string fallback)
        {
            try
            {
                var s = LocalizationSettings.StringDatabase.GetLocalizedString(Loc.Table, key);
                return string.IsNullOrEmpty(s) ? fallback : s;
            }
            catch
            {
                return fallback;
            }
        }

        void BuildUi()
        {
            var canvasGo = new GameObject("TitleCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 1f;
            if (Platform.Portrait)
            {
                scaler.referenceResolution = new Vector2(900, 1600);
                scaler.matchWidthOrHeight = 0f;
            }
            var root = (RectTransform)canvasGo.transform;

            var bgRect = UiFactory.Rect(root, "Background");
            var bg = bgRect.gameObject.AddComponent<RawImage>();
            bg.texture = Background;
            bg.raycastTarget = false;
            var fitter = bgRect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = Background != null ? Background.width / (float)Background.height : 16f / 9f;

            var logoRect = UiFactory.Rect(root, "Logo");
            _logo = logoRect.gameObject.AddComponent<RawImage>();
            _logo.raycastTarget = false;
            _logo.enabled = false;
            UiFactory.Anchored(logoRect, new Vector2(0f, 1f), new Vector2(405f, -258f), new Vector2(740f, 740f));
            logoRect.pivot = new Vector2(0.5f, 0.5f);
            logoRect.anchoredPosition = new Vector2(405f, -258f);

            _label = UiFactory.Text(root, "Press", _textButton, 55f, TextAlignmentOptions.Center, Color.white);
            _label.fontStyle = FontStyles.Bold;
            _label.alpha = 0f;
            UiFactory.Anchored(_label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(1500f, 88f));
            _label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _label.rectTransform.anchoredPosition = new Vector2(0f, 115f);
            UiFactory.TextGlow(_label, new Color(0f, 0f, 0f, 0.9f), 0.4f, 0.5f);

            _fade = UiFactory.Panel(root, "Fade", new Color(0f, 0f, 0f, 0f)).GetComponent<Image>();
            _fade.raycastTarget = false;
            UiFactory.Anchor(_fade.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
    }
}
