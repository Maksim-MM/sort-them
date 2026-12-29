using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SortThem.Web
{
    public class WebResolution : MonoBehaviour
    {
        const int DefaultMaxShortSide = 590;
        const int DefaultFrameRate = 30;
        const int DefaultMaxHorizontalFov = 100;
        const float MinScale = 0.3f;
        const int TabletMaxShortSide = 1100;
        const float PhonePointHeight = 420f, TabletPointHeight = 600f;
        const float FpsWindow = 4f, FpsLow = 0.83f, FpsStep = 0.8f;
        const int FpsBadWindows = 2;

        static int _frameRate;

        [DllImport("__Internal")]
        static extern void SortThemLimitFrameRate(int fps);

        int _maxShortSide;
        bool _auto;
        float _baseScale = -1f;
        int _w, _h, _limit;
        float _nextCheck;
        float _fpsScale = 1f, _fpsTime;
        int _fpsFrames, _fpsBad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!Application.isMobilePlatform) return;
            Platform.GameReady += LimitFrameRate;
            FrozenCarBatch.Allowed = ReadParam("fbatch", 1) != 0;
            FrozenCarBatch.DistanceOverride = ReadParam("chd", -1);
            PlayerController.MaxHorizontalFov = ReadParam("hfov", DefaultMaxHorizontalFov);
            var go = new GameObject("[WebResolution]");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            var res = go.AddComponent<WebResolution>();
            res._maxShortSide = ReadParam("maxh", -1);
            res._auto = res._maxShortSide < 0;
            if (ReadParam("dynb", 1) == 0 && (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) is UniversalRenderPipelineAsset urp)
                urp.supportsDynamicBatching = false;
        }

        static void LimitFrameRate()
        {
            Platform.GameReady -= LimitFrameRate;
            _frameRate = ReadParam("fps", DefaultFrameRate);
#if !UNITY_EDITOR
            if (_frameRate > 0) SortThemLimitFrameRate(_frameRate);
#endif
        }

        internal static int ReadParam(string name, int fallback)
        {
            string url = Application.absoluteURL ?? "";
            int q = url.IndexOf('?');
            if (q < 0) return fallback;
            foreach (var part in url.Substring(q + 1).Split('&'))
            {
                var kv = part.Split('=');
                if (kv.Length == 2 && kv[0] == name && int.TryParse(kv[1], out int v)) return v;
            }
            return fallback;
        }

        int AutoLimit()
        {
            int h = TouchInput.PointHeight != null ? TouchInput.PointHeight() : 0;
            if (h <= 0 || Screen.height <= 0) return DefaultMaxShortSide;
            float points = Mathf.Min(Screen.width, Screen.height) * (h / (float)Screen.height);
            if (points < TabletPointHeight) return DefaultMaxShortSide;
            int target = Mathf.Min(TabletMaxShortSide, Mathf.RoundToInt(DefaultMaxShortSide * points / PhonePointHeight));
            return Mathf.Max(DefaultMaxShortSide, Mathf.RoundToInt(target * _fpsScale));
        }

        void TrackFps()
        {
            var gm = GameManager.I;
            if (_limit <= DefaultMaxShortSide || gm == null || !gm.Ready || Ads.Busy)
            {
                _fpsTime = 0f;
                _fpsFrames = 0;
                _fpsBad = 0;
                return;
            }
            float dt = Time.unscaledDeltaTime;
            if (dt > 1f) return;
            _fpsTime += dt;
            _fpsFrames++;
            if (_fpsTime < FpsWindow) return;
            float fps = _fpsFrames / _fpsTime;
            _fpsTime = 0f;
            _fpsFrames = 0;
            if (_frameRate <= 0 || fps >= _frameRate * FpsLow)
            {
                _fpsBad = 0;
                return;
            }
            if (++_fpsBad < FpsBadWindows) return;
            _fpsBad = 0;
            _fpsScale *= FpsStep;
            _nextCheck = 0f;
            Debug.Log("SortThem: web render limit down, fps " + fps.ToString("0.0") + ", factor " + _fpsScale.ToString("0.00"));
        }

        void Update()
        {
            if (_auto) TrackFps();
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.5f;
            int limit = _auto ? AutoLimit() : _maxShortSide;
            if (Screen.width == _w && Screen.height == _h && limit == _limit) return;
            _w = Screen.width;
            _h = Screen.height;
            _limit = limit;
            var urp = (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (urp == null) return;
            if (_baseScale < 0f) _baseScale = urp.renderScale;
            int shortSide = Mathf.Min(_w, _h);
            float scale = _baseScale;
            if (_limit > 0 && shortSide > 0) scale = Mathf.Clamp(_limit / (float)shortSide, MinScale, _baseScale);
            urp.renderScale = scale;
            Debug.Log("SortThem: web render scale " + scale.ToString("0.00") + " (screen " + _w + "x" + _h + ", max short side " + _limit + ", base " + _baseScale.ToString("0.00") + ", asset " + urp.name + ")");
        }
    }
}
