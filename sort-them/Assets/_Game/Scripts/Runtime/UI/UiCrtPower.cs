using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public class UiCrtPower : MonoBehaviour
    {
        public float Duration = 0.24f;
        public float FlashAlpha = 0.7f;

        Image _flash;
        Vector3 _base = Vector3.one;

        void Awake()
        {
            _base = transform.localScale;
            var rt = UiFactory.Rect(transform, "Flash");
            UiFactory.Anchor(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _flash = rt.gameObject.AddComponent<Image>();
            _flash.color = new Color(1f, 1f, 1f, 0f);
            _flash.raycastTarget = false;
        }

        public void SetBase(Vector3 scale)
        {
            bool idle = transform.localScale == _base;
            _base = scale;
            if (idle) transform.localScale = scale;
        }

        void OnEnable()
        {
            _flash.transform.SetAsLastSibling();
            StartCoroutine(Run());
        }

        void OnDisable()
        {
            transform.localScale = _base;
            _flash.color = new Color(1f, 1f, 1f, 0f);
        }

        IEnumerator Run()
        {
            float t = 0f;
            while (t < Duration * 1.6f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / Duration);
                float e = 1f - (1f - k) * (1f - k) * (1f - k);
                float y = Mathf.Lerp(0.015f, 1f, e);
                float x = Mathf.Lerp(0.85f, 1f, Mathf.Clamp01(k * 2f));
                transform.localScale = new Vector3(_base.x * x, _base.y * y, _base.z);
                float f = Mathf.Clamp01(t / (Duration * 1.6f));
                _flash.color = new Color(1f, 1f, 1f, FlashAlpha * (1f - f) * (1f - f));
                yield return null;
            }
            transform.localScale = _base;
            _flash.color = new Color(1f, 1f, 1f, 0f);
        }
    }
}
