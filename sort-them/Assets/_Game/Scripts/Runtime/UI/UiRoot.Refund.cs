using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot
    {
        RectTransform _refund;
        TMP_Text _refundText, _refundAmount;
        float _refundDelay;
        readonly List<Selectable> _refundButtons = new List<Selectable>();

        public bool RefundOpen => _refund != null && _refund.gameObject.activeSelf;

        void BuildRefund()
        {
            const float screenH = 230f;
            var w = BuildArcadeWindow("Refund", new Vector2(760f, ArcadeHeight(screenH, false, true)), "ui.refund_title", "Сдача!", false, true);
            _refund = w.Root;
            _refundText = UiFactory.Text(w.Screen, "Text", "", 24f, TextAlignmentOptions.Center, Color.white);
            _refundText.textWrappingMode = TextWrappingModes.Normal;
            _refundText.enableAutoSizing = true;
            _refundText.fontSizeMin = 16f;
            _refundText.fontSizeMax = 24f;
            UiFactory.Anchor(_refundText.rectTransform, Vector2.zero, Vector2.one, new Vector2(32f, 84f), new Vector2(-32f, -16f));
            _refundAmount = UiFactory.Text(w.Screen, "Amount", "", 52f, TextAlignmentOptions.Center, Gold);
            _refundAmount.fontStyle = FontStyles.Bold;
            UiFactory.Anchor(_refundAmount.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(24f, 14f), new Vector2(-24f, 80f));
            FinishArcadeScreen(w.Screen);
            var take = Bind(ArcadePanelButton(w, "Take", CloseRefund, ArcadeCost, 280f, true, 22f, true), "ui.take", "Забрать");
            UiFactory.Anchored(take.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, ArcadeButtonHeight));
            _refundButtons.Add(take);
            _refund.gameObject.SetActive(false);
        }

        void UpdateRefund()
        {
            if (_refund == null || AnyOpen) return;
            var gm = GameManager.I;
            if (!gm.Ready || gm.RefundSpins <= 0 || Tutorial.Running || Ads.Busy) return;
            if (Platform.QuickStart && (_refundDelay += Time.unscaledDeltaTime) < 2f) return;
            RefreshRefund();
            Sfx.PlayUi(gm.Config.SlotWinClip);
            _refund.gameObject.SetActive(true);
            _focused = FirstCandidate(_refundButtons);
        }

        void RefreshRefund()
        {
            var gm = GameManager.I;
            if (_refundText == null || gm.RefundSpins <= 0) return;
            string format = SlotVariant.Reels
                ? Loc.Get("ui.refund_reels", "Прокрутка теперь ${0} вместо ${1}, а ещё из слот-машины выпадают способности. Возвращаем переплату:")
                : Loc.Get("ui.refund_capsule", "Капсула теперь ${0} вместо ${1}, а ещё в капсулах попадаются способности. Возвращаем переплату:");
            _refundText.text = string.Format(format, Premium.Price(gm.Config.SlotSpinCost), Premium.Price(PriceRefund.OldSpinCost));
            _refundAmount.text = "+$" + PriceRefund.Amount(gm.RefundSpins, gm.Config.SlotSpinCost);
        }

        void CloseRefund()
        {
            var gm = GameManager.I;
            _refund.gameObject.SetActive(false);
            ClearFocus();
            _dailyDelay = 2f;
            if (gm.RefundSpins <= 0) return;
            gm.Economy.Add(PriceRefund.Amount(gm.RefundSpins, gm.Config.SlotSpinCost));
            gm.RefundSpins = 0;
            Sfx.PlayUi(gm.Config.PurchaseClip);
            gm.Save.SaveNow("refund");
        }
    }
}
