using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot
    {
        const float MoveMinTime = 9f, MoveMaxTime = 60f, MoveLineTime = 1.8f;

        static readonly string[] MoveLines =
        {
            "Упаковываем машинки в пупырку…",
            "Заливаем топливо в бензовоз…",
            "Меняем шины на зимние…",
            "Прокачиваем тормоза…",
            "Ищем ключи от грузовика…",
            "Клеим наклейку «Осторожно, хрупкое»…",
            "Уговариваем гоночные болиды не обгонять…",
            "Пропускаем пожарную машину вперёд…",
            "Протираем фары тряпочкой…",
            "Пересчитываем колёса. Одно лишнее…",
            "Паркуем автобус с третьей попытки…",
            "Собираем болтики под стеллажом…",
        };

        RectTransform _move, _moveBar;
        TMP_Text _moveText, _moveLine;
        Image _moveFill;
        bool _moveDone;
        readonly List<Selectable> _moveButtons = new List<Selectable>();

        public bool MoveOpen => _move != null && _move.gameObject.activeSelf;

        void BuildMove()
        {
            const float screenH = 290f;
            var w = BuildArcadeWindow("Move", new Vector2(860f, ArcadeHeight(screenH, false, true)), "ui.move_title", "Мы переехали!", false, true);
            _move = w.Root;
            _moveText = MoveLabel(w.Screen, "Text", 24f, Color.white);
            UiFactory.Anchor(_moveText.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 134f), new Vector2(-32f, -14f));
            Bind(_moveText, "ui.move_text", "У магазина новый зал: проходы шире, места больше. Машинки на полках, деньги и улучшения на месте. Перевозим всё остальное.");
            _moveLine = MoveLabel(w.Screen, "Line", 22f, Gold);
            UiFactory.Anchor(_moveLine.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(32f, 62f), new Vector2(-32f, 128f));
            var fill = UiFactory.NeonBox(w.Screen, "Bar", ArcadeNeon, new Color(0.05f, 0.07f, 0.11f, 1f), 3f);
            _moveBar = (RectTransform)fill.parent;
            UiFactory.Anchor(_moveBar, Vector2.zero, new Vector2(1f, 0f), new Vector2(32f, 24f), new Vector2(-32f, 52f));
            var bar = UiFactory.Panel(fill, "Value", ArcadeFocus);
            _moveFill = bar.GetComponent<Image>();
            UiFactory.Anchor(bar, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            FinishArcadeScreen(w.Screen);
            var go = Bind(ArcadePanelButton(w, "Go", CloseMove, ArcadeCost, 320f, true, 22f, true), "ui.move_go", "Поехали!");
            UiFactory.Anchored(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, ArcadeButtonHeight));
            _moveButtons.Add(go);
            _move.gameObject.SetActive(false);
        }

        static TMP_Text MoveLabel(RectTransform parent, string name, float size, Color color)
        {
            var text = UiFactory.Text(parent, name, "", size, TextAlignmentOptions.Center, color);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = size;
            return text;
        }

        IEnumerator MoveRoutine()
        {
            var gm = GameManager.I;
            if (!gm.MovePending) yield break;
            _moveDone = false;
            _moveButtons[0].gameObject.SetActive(false);
            SetMoveProgress(0f);
            _move.gameObject.SetActive(true);

            var order = new List<int>();
            for (int i = 0; i < MoveLines.Length; i++) order.Insert(Random.Range(0, order.Count + 1), i);
            float real = 0f, elapsed = 0f;
            var work = StartCoroutine(gm.MoveToNewHall(p => real = p));
            float giveUp = Time.realtimeSinceStartup + MoveMaxTime;
            while (gm.MovePending || elapsed < MoveMinTime)
            {
                if (gm.MovePending && Time.realtimeSinceStartup > giveUp)
                {
                    StopCoroutine(work);
                    yield return gm.AbortMove();
                }
                int line = order[Mathf.FloorToInt(elapsed / MoveLineTime) % order.Count];
                string text = Loc.Get("ui.move_line" + (line + 1), MoveLines[line]);
                if (_moveLine.text != text) _moveLine.text = text;
                SetMoveProgress(Mathf.Min(real, elapsed / MoveMinTime));
                yield return null;
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            }
            SetMoveProgress(1f);
            _moveLine.text = Loc.Get("ui.move_done", "Готово! Можно заезжать.");
            Sfx.PlayUi(gm.Config.ShelfCompleteClip);
            _moveButtons[0].gameObject.SetActive(true);
            _focused = FirstCandidate(_moveButtons);
            _moveDone = true;
            while (_move.gameObject.activeSelf) yield return null;
        }

        void SetMoveProgress(float value) => _moveFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);

        void CloseMove()
        {
            if (!_moveDone) return;
            _move.gameObject.SetActive(false);
            ClearFocus();
        }
    }
}
