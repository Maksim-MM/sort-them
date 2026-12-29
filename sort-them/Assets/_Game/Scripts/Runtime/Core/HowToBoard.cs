using TMPro;
using UnityEngine;

namespace SortThem
{
    public class HowToBoard : MonoBehaviour
    {
        const float CullDistance = 16f;
        const float Interval = 0.25f;

        public TMP_FontAsset Font;
        public GameObject Content;
        public TextMeshPro Title;
        public TextMeshPro[] Lines;

        static readonly string[] Fallback =
        {
            "Бери машинки из кучи",
            "Ставь на полку 10 одинаковых, в два ряда",
            "Получай ${0} за каждую",
            "Покупай улучшения и призы в автоматах за спиной!",
        };

        Camera _cam;
        float _next;

        void OnEnable() => Loc.Changed += Refresh;
        void OnDisable() => Loc.Changed -= Refresh;
        void Start() => Refresh();

        public void Refresh()
        {
            var font = Fonts.Current != null ? Fonts.Current : Font;
            var gm = GameManager.I;
            float reward = gm != null && gm.EconomyConfig != null ? gm.EconomyConfig.RewardPerCar : 1f;
            Set(Title, font, Loc.Get("board.title", "КАК ИГРАТЬ"));
            float size = float.MaxValue;
            for (int i = 0; i < Lines.Length; i++)
            {
                var line = Lines[i];
                line.enableAutoSizing = true;
                Set(line, font, string.Format(Loc.Get("board.line" + (i + 1), Fallback[i]), reward));
                line.ForceMeshUpdate(true);
                size = Mathf.Min(size, line.fontSize);
            }
            foreach (var line in Lines)
            {
                line.enableAutoSizing = false;
                line.fontSize = size;
            }
        }

        static void Set(TMP_Text text, TMP_FontAsset font, string value)
        {
            if (font != null && text.font != font) text.font = font;
            text.text = value;
        }

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Interval;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            var d = _cam.transform.position - transform.position;
            bool show = d.sqrMagnitude < CullDistance * CullDistance && Vector3.Dot(d, transform.forward) > 0f;
            if (Content.activeSelf != show) Content.SetActive(show);
        }
    }
}
