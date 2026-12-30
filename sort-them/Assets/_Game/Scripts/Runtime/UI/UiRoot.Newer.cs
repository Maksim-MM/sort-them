using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot
    {
        RectTransform _newer;
        TMP_Text _newerText;
        readonly List<Selectable> _newerButtons = new List<Selectable>();

        public bool NewerOpen => _newer != null && _newer.gameObject.activeSelf;

        void BuildNewer()
        {
            const float screenH = 200f;
            var w = BuildArcadeWindow("Newer", new Vector2(860f, ArcadeHeight(screenH, false, true)), "ui.newer_title", "Нужна новая версия", false, true);
            _newer = w.Root;
            _newerText = MoveLabel(w.Screen, "Text", 24f, Color.white);
            UiFactory.Anchor(_newerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 16f), new Vector2(-32f, -16f));
            Bind(_newerText, "ui.newer_text", "Твой прогресс сохранён в более новой версии игры и никуда не делся. Обнови игру или закрой её и открой заново.");
            FinishArcadeScreen(w.Screen);
            var go = Bind(ArcadePanelButton(w, "Go", CloseNewer, ArcadeCost, 420f, true, 22f, true), "ui.newer_go", "Играть без сохранения");
            UiFactory.Anchored(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420f, ArcadeButtonHeight));
            _newerButtons.Add(go);
            _newer.gameObject.SetActive(false);
        }

        IEnumerator NewerRoutine()
        {
            if (!GameManager.I.Save.NewerSave) yield break;
            _newer.gameObject.SetActive(true);
            _focused = FirstCandidate(_newerButtons);
            while (_newer.gameObject.activeSelf) yield return null;
        }

        void CloseNewer()
        {
            _newer.gameObject.SetActive(false);
            ClearFocus();
        }
    }
}
