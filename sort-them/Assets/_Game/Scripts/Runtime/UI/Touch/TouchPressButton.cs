using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SortThem
{
    public class TouchPressButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public TouchButton Button;
        public bool SprintToggle;
        public Image Background;

        public const float PortraitAlpha = 0.7f;

        static Color Normal => new Color(0.13f, 0.12f, 0.14f, Platform.Portrait ? PortraitAlpha : 0.9f);
        static readonly Color Pressed = new Color(0.4f, 0.38f, 0.45f, 0.95f);
        static readonly Color Toggled = new Color(0.35f, 0.55f, 0.95f, 0.95f);

        void OnEnable() => Refresh(false);

        public void Fit()
        {
            Refresh(false);
            if (Button >= TouchButton.Ability1) return;
            float size = ((RectTransform)transform).sizeDelta.x;
            Background.pixelsPerUnitMultiplier = 2.4f * 72f / size;
            var icon = (RectTransform)transform.Find("Icon");
            float pad = size * 0.16f;
            icon.offsetMin = new Vector2(pad, pad);
            icon.offsetMax = new Vector2(-pad, -pad);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (SprintToggle) TouchInput.SprintToggled = !TouchInput.SprintToggled;
            else TouchInput.Press(Button);
            Refresh(true);
        }

        public void OnPointerUp(PointerEventData e) => Refresh(false);

        void Update()
        {
            if (SprintToggle && Background != null)
            {
                var target = TouchInput.SprintToggled ? Toggled : Normal;
                if (Background.color != target) Background.color = target;
            }
        }

        void Refresh(bool pressed)
        {
            if (Background == null) return;
            Background.color = SprintToggle ? (TouchInput.SprintToggled ? Toggled : Normal) : pressed ? Pressed : Normal;
        }
    }
}
