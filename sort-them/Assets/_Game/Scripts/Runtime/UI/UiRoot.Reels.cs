using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot
    {
        RectTransform _prizeList;
        readonly List<(Image Icon, TMP_Text Count, UpgradeData Data)> _prizeRows = new List<(Image, TMP_Text, UpgradeData)>();

        void BuildPrizeList(RectTransform parent)
        {
            _prizeList = UiFactory.Rect(parent, "Prizes");
            UiFactory.Anchor(_prizeList, Vector2.zero, Vector2.one, new Vector2(6f, 8f), new Vector2(-6f, -40f));
            var grid = _prizeList.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(107f, 58f);
            grid.spacing = new Vector2(6f, 6f);
            grid.padding = new RectOffset(6, 6, 4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            var caption = Bind(UiFactory.Text(parent, "PrizesCaption", "", 20f, TextAlignmentOptions.Center, ArcadeNeon), "ui.slot_prizes", "Призы");
            caption.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            UiFactory.Anchor(caption.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(4f, -36f), new Vector2(-4f, -8f));

            var gm = GameManager.I;
            if (gm == null) return;
            foreach (var u in gm.Upgrades.All)
            {
                if (u.Source != UpgradeSource.Slot) continue;
                var row = UiFactory.Rect(_prizeList, "Prize_" + u.UpgradeID);
                                var icon = UiFactory.Image(row, "Icon", u.Icon, Color.white, Image.Type.Simple);
                icon.preserveAspect = true;
                UiFactory.Anchored(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(44f, 44f));
                var count = UiFactory.Text(row, "Count", "", 28f, TextAlignmentOptions.Right, ArcadeCost);
                UiFactory.Anchor(count.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(50f, 0f), new Vector2(-4f, 0f));
                _prizeRows.Add((icon, count, u));
            }
            if (gm.Config.BombPrefab != null && BombIcon != null)
            {
                var row = UiFactory.Rect(_prizeList, "Prize_Bomb");
                var icon = UiFactory.Image(row, "Icon", BombIcon, Color.white, Image.Type.Simple);
                icon.preserveAspect = true;
                UiFactory.Anchored(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(44f, 44f));
                var count = UiFactory.Text(row, "Count", "", 28f, TextAlignmentOptions.Right, ArcadeCost);
                UiFactory.Anchor(count.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(50f, 0f), new Vector2(-4f, 0f));
                _prizeRows.Add((icon, count, null));
            }
        }

        void RefreshPrizes()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            foreach (var (icon, count, data) in _prizeRows)
            {
                int left = data != null ? Mathf.Max(0, data.MaxLevel - gm.Upgrades.Level(data)) : gm.BombsLeft;
                count.text = "x" + left;
                var c = left > 0 ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                icon.color = c;
                count.color = left > 0 ? ArcadeCost : new Color(1f, 1f, 1f, 0.25f);
            }
        }
    }
}
