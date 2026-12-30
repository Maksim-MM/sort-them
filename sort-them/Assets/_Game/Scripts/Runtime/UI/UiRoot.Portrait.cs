using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot
    {
        const float PortraitBig = 133f, PortraitSmall = 112f, PortraitStick = 208f;
        const float PortraitMargin = 44f, PortraitGap = 20f, PortraitStickPadding = 40f, PortraitWheel = 280f, PortraitWheelTouch = 0.75f;
        const float PortraitWindow = 520f, PortraitSliderRow = 100f, PortraitButtonRow = 72f;
        const float PortraitUpgradeRow = 122f, PortraitUpgradeGap = 8f, PortraitTerminalMin = 860f, PortraitPayHeight = 70f, PortraitButtonGap = 12f, PortraitPanelGap = 26f;

        struct RectState
        {
            public Vector2 AnchorMin, AnchorMax, Pivot, Position, Size;
        }

        struct TextState
        {
            public float Size, Min, Max;
            public bool Auto;
            public FontStyles Style;
            public TextWrappingModes Wrap;
        }

        readonly Dictionary<TMP_Text, TextState> _landscapeTexts = new Dictionary<TMP_Text, TextState>();
        readonly Dictionary<RectTransform, RectState> _landscape = new Dictionary<RectTransform, RectState>();
        RectTransform _touchLook, _touchStick, _touchTake, _touchThrow, _touchJump, _touchPause, _wheel, _wheelPlate;
        bool _portrait;

        static float ShortSide => Platform.Portrait ? Screen.width : Screen.height;

        void UpdatePortrait()
        {
            if (!Platform.PortraitAllowed || _portrait == Platform.Portrait) return;
            _portrait = Platform.Portrait;
            ApplyScaler();
            foreach (var kv in _landscape) Restore(kv.Key, kv.Value);
            foreach (var kv in _landscapeTexts) Restore(kv.Key, kv.Value);
            if (_portrait) LayoutPortrait();
            var stats = _carsText.rectTransform.parent.parent.GetComponent<VerticalLayoutGroup>();
            stats.enabled = !_portrait;
            if (!_portrait) LayoutRebuilder.MarkLayoutForRebuild((RectTransform)stats.transform);
            if (TouchInput.Active)
            {
                var stick = _touchStick.GetComponent<TouchStick>();
                stick.Radius = 80f * _touchStick.sizeDelta.x / 240f;
                stick.Knob.sizeDelta = Vector2.one * (100f * _touchStick.sizeDelta.x / 240f);
                var plate = _touchStick.GetComponent<Image>();
                plate.raycastPadding = _portrait ? Vector4.one * -PortraitStickPadding : Vector4.zero;
                plate.color = new Color(0.13f, 0.12f, 0.14f, _portrait ? TouchPressButton.PortraitAlpha : 0.85f);
                _wheel.GetComponent<Image>().raycastPadding = _portrait ? new Vector4(PortraitWheel * (1f - PortraitWheelTouch), 0f, 0f, 0f) : Vector4.zero;
                FitSettings();
                FitTerminal();
                if (!SlotVariant.Reels) FitSlot();
                if (_daily != null) FitDaily();
                if (_portrait) FitSmallWindows();
                foreach (var button in GetComponentsInChildren<TouchPressButton>(true)) button.Fit();
            }
            _arcadeFitWidth = 0;
        }

        void ApplyScaler()
        {
            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.referenceResolution = Platform.Portrait ? new Vector2(900f, 1600f) : new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = Platform.Portrait ? 0f : 1f;
        }

        void LayoutPortrait()
        {
            const float top = -24f;
            var stats = (RectTransform)_carsText.rectTransform.parent.parent;
            Move(stats, new Vector2(0f, 1f), new Vector2(24f, top - 28f), new Vector2(560f, 56f));
            float[] x = { 0f, 240f, 440f };
            float[] w = { 236f, 196f, 120f };
            var rows = new[] { _carsText, _shelvesText, _collectiblesText };
            for (int i = 0; i < rows.Length; i++)
                Move((RectTransform)rows[i].rectTransform.parent, new Vector2(0f, 0.5f), new Vector2(x[i], 0f), new Vector2(w[i], 40f));
            Move((RectTransform)_tutorial.transform, new Vector2(0.5f, 1f), new Vector2(0f, top - PortraitSmall - 24f), new Vector2(852f, 104f));
            Move((RectTransform)_toast.transform, new Vector2(0.5f, 0f), new Vector2(0f, 700f), new Vector2(560f, 46f));
            if (!TouchInput.Active) return;

            float right = PortraitMargin + PortraitSmall + 16f;
            Move((RectTransform)_balanceText.rectTransform.parent, Vector2.one, new Vector2(-right, top - 28f), new Vector2(200f, 56f));
            Move(_saveText.rectTransform, Vector2.one, new Vector2(-right, top - 84f), new Vector2(240f, 30f));
            Move(_touchPause, Vector2.one, new Vector2(-PortraitMargin, top), Vector2.one * PortraitSmall);

            Remember(_touchLook);
            UiFactory.Anchor(_touchLook, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Remember(_touchStick);
            _touchStick.sizeDelta = Vector2.one * PortraitStick;
            _touchStick.anchoredPosition = Vector2.one * (PortraitMargin + PortraitStick * 0.5f);

            float rowBottom = PortraitMargin + PortraitBig * 0.5f;
            float rowTop = rowBottom + PortraitBig + PortraitGap;
            float colRight = -rowBottom;
            float colMiddle = colRight - (PortraitBig + PortraitSmall) * 0.5f - PortraitGap;
            float colLeft = colMiddle - PortraitSmall - PortraitGap;
            var corner = new Vector2(1f, 0f);
            Move(_touchTake, corner, Centered(colRight, rowBottom, PortraitBig), Vector2.one * PortraitBig);
            Move(_touchThrow, corner, Centered(colRight, rowTop, PortraitBig), Vector2.one * PortraitBig);
            Move(_touchJump, corner, Centered(colMiddle, rowTop, PortraitSmall), Vector2.one * PortraitSmall);
            Move((RectTransform)_touchSprint.transform, corner, Centered(colMiddle, rowBottom, PortraitSmall), Vector2.one * PortraitSmall);
            Move((RectTransform)_touchCrouch.transform, corner, Centered(colLeft, rowBottom, PortraitSmall), Vector2.one * PortraitSmall);

            float blockTop = rowTop + PortraitBig * 0.5f;
            Move(_inventoryCountText.rectTransform, corner, new Vector2(-PortraitMargin, blockTop + 14f), new Vector2(384f, 32f));
            Move(_wheel, corner, new Vector2(-PortraitMargin + 8f, blockTop + 52f), new Vector2(PortraitWheel, 168f));
            Move(_wheelPlate, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PortraitWheel, _wheelPlate.sizeDelta.y));
            var wheel = _wheel.GetComponent<InventoryWheel>();
            Move((RectTransform)wheel.Arrows.transform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(32f, 32f));
            foreach (var row in wheel.Rows)
            {
                Remember(row.rectTransform);
                row.rectTransform.sizeDelta = new Vector2(PortraitWheel - 16f, row.rectTransform.sizeDelta.y);
            }

            Move(_abilitiesPanel, Vector2.zero, new Vector2(PortraitMargin, PortraitMargin + PortraitStick + PortraitStickPadding + 12f),
                new Vector2(PortraitSmall, 3f * PortraitSmall + 2f * PortraitGap));
            for (int i = 0; i < _abilitySlots.Length; i++)
                Move((RectTransform)_abilitySlots[i].Root.transform, Vector2.zero, new Vector2(0f, i * (PortraitSmall + PortraitGap)), Vector2.one * PortraitSmall);
        }

        void FitSettings()
        {
            const float landscapeRow = 56f;
            float screenH = 40f - 8f;
            foreach (Transform row in _settingsList)
            {
                var slider = row.GetComponentInChildren<Slider>(true);
                float height = !_portrait ? landscapeRow : slider != null ? PortraitSliderRow : PortraitButtonRow;
                UiFactory.Size(row, 0f, height);
                if (slider != null) slider.transform.Find("Background").GetComponent<Image>().raycastPadding = _portrait ? new Vector4(0f, -22f, 0f, -22f) : Vector4.zero;
                if (!_portrait) continue;
                var fill = row.GetChild(0);
                var label = (RectTransform)fill.Find("Label");
                if (slider != null)
                {
                    Stretch(label, new Vector2(0f, 0.55f), Vector2.one, new Vector2(16f, 0f), new Vector2(-14f, -4f));
                    Stretch((RectTransform)slider.transform, Vector2.zero, new Vector2(0.78f, 0.55f), new Vector2(16f, 0f), Vector2.zero);
                    Stretch((RectTransform)fill.Find("Value"), new Vector2(0.78f, 0f), new Vector2(1f, 0.55f), Vector2.zero, new Vector2(-14f, 0f));
                }
                else
                {
                    Stretch(label, Vector2.zero, new Vector2(0.46f, 1f), new Vector2(16f, 0f), Vector2.zero);
                    Stretch((RectTransform)row.GetComponentInChildren<Button>(true).transform, new Vector2(0.48f, 0.14f), new Vector2(1f, 0.86f), Vector2.zero, new Vector2(-10f, 0f));
                }
                if (RowShown(row)) screenH += height + 8f;
            }
            if (_portrait) FitWindow(_settings, screenH, false, _settingsItems[_settingsItems.Count - 1]);
        }

        bool RowShown(Transform row) =>
            row.gameObject == _vibrationRow ? !Platform.IsMobile && !Platform.IsWeb :
            row.gameObject == _lightBarRow ? Platform.HasLightBar :
            row.gameObject != _graphicsRow || Platform.HighEnd;

        ScrollRect _terminalScroll;

        void FitTerminal()
        {
            const float landscapeRow = 50f, buttonH = 54f;
            var screen = (RectTransform)_terminal.Find("Screen/Fill");
            var list = (RectTransform)screen.Find("List");
            if (_terminalScroll == null) BuildTerminalScroll(screen, list);
            _terminalScroll.enabled = _portrait;
            _terminalScroll.verticalScrollbar.gameObject.SetActive(_portrait);
            screen.GetComponent<RectMask2D>().enabled = _portrait;
            list.GetComponent<ContentSizeFitter>().enabled = _portrait;
            var group = list.GetComponent<VerticalLayoutGroup>();
            group.spacing = _portrait ? PortraitUpgradeGap : 3f;
            group.padding = _portrait ? new RectOffset(0, 0, 14, 14) : new RectOffset(0, 0, 0, 0);
            if (_portrait)
            {
                Remember(list);
                list.pivot = new Vector2(0.5f, 1f);
                UiFactory.Anchor(list, new Vector2(0f, 1f), Vector2.one, new Vector2(12f, 0f), new Vector2(-16f, 0f));
            }

            UiFactory.Size(_premiumRow, 0f, _portrait ? 100f : landscapeRow);
            if (_portrait)
            {
                Stretch(_premiumName.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(12f, -38f), new Vector2(-12f, -6f));
                Stretch((RectTransform)_premiumBuy.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 8f + 50f));
            }
            foreach (var r in _rows)
            {
                UiFactory.Size(r.Frame, 0f, _portrait ? PortraitUpgradeRow : landscapeRow);
                r.Name.enableAutoSizing = _portrait;
                r.Name.fontSizeMin = 12f;
                r.Name.fontSizeMax = 19f;
                r.Name.textWrappingMode = _portrait ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
                if (!_portrait) r.Name.fontSize = 19f;
                r.Buy.GetComponentInChildren<TMP_Text>(true).fontSize = _portrait ? 21f : 17f;
                if (r.AdLabel != null) r.AdLabel.fontSizeMax = _portrait ? 19f : 15f;
                r.Level.fontSize = _portrait ? 18f : 20f;
                r.Cost.fontSize = _portrait ? 26f : 22f;
                r.Cost.alignment = _portrait ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                if (!_portrait) continue;
                Move(r.Icon.rectTransform, new Vector2(0f, 1f), new Vector2(10f, -8f), new Vector2(42f, 42f));
                Stretch(r.Name.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(62f, -32f), new Vector2(-12f, -6f));
                Stretch((RectTransform)r.Pips[0].transform.parent, new Vector2(0f, 1f), Vector2.one, new Vector2(62f, -46f), new Vector2(0f, -38f));
                Stretch(r.Level.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(80f, -54f), new Vector2(-12f, -30f));
                bool ad = r.Ad != null;
                float buyLeft = ad ? 0.29f : 0.42f, buyRight = ad ? 0.62f : 1f;
                Stretch(r.Cost.rectTransform, Vector2.zero, new Vector2(buyLeft, 0f), new Vector2(14f, 8f), new Vector2(0f, 8f + buttonH));
                Stretch((RectTransform)r.Buy.transform, new Vector2(buyLeft, 0f), new Vector2(buyRight, 0f), new Vector2(0f, 8f), new Vector2(ad ? -4f : -10f, 8f + buttonH));
                if (ad) Stretch((RectTransform)r.Ad.transform, new Vector2(buyRight, 0f), new Vector2(1f, 0f), new Vector2(4f, 8f), new Vector2(-10f, 8f + buttonH));
            }

            if (_coupon != null)
            {
                var coupon = (RectTransform)_coupon.transform;
                coupon.localScale = Vector3.one * (_portrait ? 0.55f : 1f);
                if (_portrait)
                {
                    Remember(coupon);
                    coupon.anchoredPosition = new Vector2(-92f, coupon.anchoredPosition.y);
                    var balance = (RectTransform)_terminal.Find("Balance");
                    Remember(balance);
                    balance.sizeDelta = new Vector2(230f, balance.sizeDelta.y);
                }
            }
            RefreshTerminal();
        }

        void BuildTerminalScroll(RectTransform screen, RectTransform list)
        {
            screen.gameObject.AddComponent<RectMask2D>();
            var fitter = list.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var track = UiFactory.Image(screen, "Scrollbar", null, new Color(0.25f, 0.88f, 1f, 0.15f), Image.Type.Simple);
            UiFactory.Anchor(track.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(-10f, 14f), new Vector2(-5f, -14f));
            var handle = UiFactory.Image(track.transform, "Handle", null, ArcadeNeon, Image.Type.Simple);
            UiFactory.Anchor(handle.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            bar.transition = Selectable.Transition.None;
            bar.handleRect = handle.rectTransform;
            bar.direction = Scrollbar.Direction.BottomToTop;
            _terminalScroll = screen.gameObject.AddComponent<ScrollRect>();
            _terminalScroll.horizontal = false;
            _terminalScroll.viewport = screen;
            _terminalScroll.content = list;
            _terminalScroll.scrollSensitivity = 40f;
            _terminalScroll.verticalScrollbar = bar;
        }

        void FitTerminalHeight()
        {
            if (!TouchInput.Active) return;
            float k = 900f / ShortSide;
            var safe = Screen.safeArea;
            float room = (safe.height * k - 24f) * PortraitWindow / Mathf.Max(1f, safe.width * k - 24f);
            float content = 28f + _rows.Count * (PortraitUpgradeRow + PortraitUpgradeGap) - PortraitUpgradeGap + (Premium.CanOffer ? 100f + PortraitUpgradeGap : 0f);
            FitWindow(_terminal, Mathf.Min(Mathf.Max(room, PortraitTerminalMin) - PortraitChrome(true, 1), content), true, _terminalClose);
        }

        void FitSlot()
        {
            var grid = _prizeList.GetComponent<GridLayoutGroup>();
            grid.spacing = new Vector2(_portrait ? 38f : 6f, 6f);
            grid.padding = _portrait ? new RectOffset(14, 14, 4, 4) : new RectOffset(6, 6, 4, 4);
            _slotResult.enableAutoSizing = _portrait;
            _slotResult.fontSizeMin = 20f;
            _slotResult.fontSizeMax = _portrait ? 26f : 30f;
            if (!_portrait) _slotResult.fontSize = 30f;
            LayoutSlotButtons();
            RefreshSlot();
        }

        void FitDaily()
        {
            const int columns = 3;
            const float cellH = 144f, lastH = 104f, pad = 12f, gap = 8f;
            if (_portrait)
            {
                int last = _dailyCells.Count - 1, rows = Mathf.CeilToInt(last / (float)columns);
                float y = -pad;
                for (int i = 0; i <= last; i++)
                {
                    var cell = _dailyCells[i];
                    int column = i % columns;
                    if (i == last)
                    {
                        Stretch(cell.Root, new Vector2(0f, 1f), Vector2.one, new Vector2(pad, y - lastH), new Vector2(-pad, y));
                        Stretch(cell.Day.rectTransform, new Vector2(0f, 0.74f), Vector2.one, new Vector2(40f, 0f), new Vector2(-40f, 0f));
                        Stretch(cell.Value.rectTransform, new Vector2(0f, 0.1f), new Vector2(1f, 0.74f), new Vector2(6f, 0f), new Vector2(-6f, 0f));
                        break;
                    }
                    float left = Mathf.Lerp(pad, gap - pad, column / (float)columns), right = Mathf.Lerp(pad - gap, -pad, (column + 1) / (float)columns);
                    Stretch(cell.Root, new Vector2(column / (float)columns, 1f), new Vector2((column + 1) / (float)columns, 1f), new Vector2(left, y - cellH), new Vector2(right, y));
                    if (column == columns - 1 || i == last - 1) y -= cellH + gap;
                }
                FitWindow(_daily, pad * 2f + rows * (cellH + gap) + lastH, false, _dailyButtons[0]);
            }
            if (DailyOpen) RefreshDaily();
        }

        void LayoutSlotPortrait()
        {
            const float prizesH = 254f, textH = 122f, remainingH = 30f, gap = 12f, pad = 14f;
            var screen = (RectTransform)_slot.Find("Screen");
            Stretch((RectTransform)screen.Find("Fill/PrizeBox"), new Vector2(0f, 1f), Vector2.one, new Vector2(pad, -pad - prizesH), new Vector2(-pad, -pad));
            Stretch(_slotResult.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad + remainingH), new Vector2(-pad, pad + remainingH + textH));
            Stretch(_slotRemaining.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad), new Vector2(-pad, pad + remainingH));
            float screenH = pad * 2f + prizesH + gap + textH + remainingH;
            bool ad = _spinAdButton != null && _spinAdButton.gameObject.activeSelf;
            if (ad) FitWindow(_slot, screenH, true, _spinButton, _spinAdButton, _slotClose);
            else FitWindow(_slot, screenH, true, _spinButton, _slotClose);
            _arcadeFitWidth = 0;
        }

        static float PortraitChrome(bool balance, int buttons) =>
            (balance ? ArcadeScreenTopWithBalance : ArcadeScreenTop) + 8f + PortraitPanelGap + buttons * (PortraitPayHeight + PortraitButtonGap) - PortraitButtonGap + ArcadePanelBottom;

        void FitWindow(RectTransform root, float screenH, bool balance, params Selectable[] buttons)
        {
            const float width = PortraitWindow - ArcadeSide * 2f;
            float panelH = buttons.Length * (PortraitPayHeight + PortraitButtonGap) - PortraitButtonGap;
            Stretch((RectTransform)root.Find("ControlPanel"), Vector2.zero, new Vector2(1f, 0f), new Vector2(ArcadeSide, ArcadePanelBottom), new Vector2(-ArcadeSide, ArcadePanelBottom + panelH));
            Stretch((RectTransform)root.Find("Screen"), Vector2.zero, Vector2.one, new Vector2(ArcadeSide, ArcadePanelBottom + panelH + PortraitPanelGap), new Vector2(-ArcadeSide, -(balance ? ArcadeScreenTopWithBalance : ArcadeScreenTop)));
            for (int i = 0; i < buttons.Length; i++)
            {
                Move((RectTransform)buttons[i].transform, new Vector2(0.5f, 1f), new Vector2(0f, -i * (PortraitPayHeight + PortraitButtonGap)), new Vector2(width, PortraitPayHeight));
                FitText(buttons[i].GetComponentInChildren<TMP_Text>(true), 24f, 14f, false, FontStyles.Bold | FontStyles.UpperCase);
            }
            Move(root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(PortraitWindow, PortraitChrome(balance, buttons.Length) + screenH));
        }

        void FitSmallWindows()
        {
            const float pad = 16f;
            const float iconH = 116f, nameH = 40f, descH = 124f;
            Move(_prizeIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -pad), new Vector2(iconH, iconH));
            Stretch(_prizeName.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(pad, -(pad + iconH + 8f + nameH)), new Vector2(-pad, -(pad + iconH + 8f)));
            FitText(_prizeName, 28f, 16f, false, _prizeName.fontStyle);
            Stretch(_prizeDesc.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad), new Vector2(-pad, pad + descH));
            FitText(_prizeDesc, 23f, 15f, true, _prizeDesc.fontStyle);
            FitWindow(_prize, pad * 2f + iconH + 8f + nameH + 8f + descH, false, _prizeButtons[0]);

            const float amountH = 70f, textH = 170f;
            Stretch(_refundText.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad + amountH), new Vector2(-pad, pad + amountH + textH));
            Stretch(_refundAmount.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad), new Vector2(-pad, pad + amountH));
            FitWindow(_refund, pad * 2f + amountH + textH, false, _refundButtons[0]);

            const float moveTextH = 250f, moveLineH = 96f, barH = 34f;
            Stretch(_moveBar, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad), new Vector2(-pad, pad + barH));
            Stretch(_moveLine.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad + barH + 10f), new Vector2(-pad, pad + barH + 10f + moveLineH));
            Stretch(_moveText.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(pad, pad + barH + 20f + moveLineH), new Vector2(-pad, pad + barH + 20f + moveLineH + moveTextH));
            FitWindow(_move, pad * 2f + barH + 20f + moveLineH + moveTextH, false, _moveButtons[0]);

            Stretch(_newerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
            FitWindow(_newer, pad * 2f + moveTextH, false, _newerButtons[0]);

            var question = _confirm.Find("Screen/Fill/Text").GetComponent<TMP_Text>();
            Stretch(question.rectTransform, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
            FitText(question, 26f, 18f, true, question.fontStyle);
            FitWindow(_confirm, 150f, false, _confirmButtons[1], _confirmButtons[0]);

            FitUpgrade();
        }

        void FitUpgrade()
        {
            const float width = 780f, buttonH = 118f, bottom = 60f, gap = 20f;
            var top = new Vector2(0.5f, 1f);
            var low = new Vector2(0.5f, 0f);
            Move((RectTransform)_upgradeTitle.transform.parent.parent, top, new Vector2(0f, -64f), new Vector2(width, 140f));
            FitText(_upgradeTitle, 56f, 28f, false, _upgradeTitle.fontStyle);
            Move(_upgradeLevel.rectTransform, top, new Vector2(0f, -232f), new Vector2(width, 60f));
            FitText(_upgradeLevel, 46f, 28f, false, _upgradeLevel.fontStyle);
            Move(_upgradeCrates.rectTransform, top, new Vector2(0f, -296f), new Vector2(width, 48f));
            FitText(_upgradeCrates, 36f, 24f, false, _upgradeCrates.fontStyle);
            Move((RectTransform)_upgradeView.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(880f, 660f));
            var close = _upgradeButtons[1];
            Move((RectTransform)close.transform, low, new Vector2(0f, bottom), new Vector2(width, buttonH));
            FitText(close.GetComponentInChildren<TMP_Text>(true), 40f, 24f, false, FontStyles.Bold | FontStyles.UpperCase);
            Move((RectTransform)_holdButton.transform, low, new Vector2(0f, bottom + buttonH + gap), new Vector2(width, buttonH));
            FitText(_holdLabel, 40f, 22f, false, _holdLabel.fontStyle);
            Move(_upgradeNext.rectTransform, low, new Vector2(0f, bottom + 2f * (buttonH + gap)), new Vector2(width, 88f));
            FitText(_upgradeNext, 36f, 24f, true, _upgradeNext.fontStyle);
        }

        void FitText(TMP_Text text, float size, float min, bool wrap, FontStyles style)
        {
            if (!_landscapeTexts.ContainsKey(text))
                _landscapeTexts[text] = new TextState { Size = text.fontSize, Min = text.fontSizeMin, Max = text.fontSizeMax, Auto = text.enableAutoSizing, Style = text.fontStyle, Wrap = text.textWrappingMode };
            text.fontStyle = style;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.fontSizeMin = min;
            text.fontSizeMax = size;
            text.enableAutoSizing = true;
        }

        static void Restore(TMP_Text text, TextState s)
        {
            text.enableAutoSizing = s.Auto;
            text.fontSizeMin = s.Min;
            text.fontSizeMax = s.Max;
            text.fontSize = s.Size;
            text.fontStyle = s.Style;
            text.textWrappingMode = s.Wrap;
        }

        void Stretch(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            Remember(rt);
            UiFactory.Anchor(rt, min, max, offsetMin, offsetMax);
        }

        void Move(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            Remember(rt);
            UiFactory.Anchored(rt, anchor, position, size);
        }

        void Remember(RectTransform rt)
        {
            if (_landscape.ContainsKey(rt)) return;
            _landscape[rt] = new RectState { AnchorMin = rt.anchorMin, AnchorMax = rt.anchorMax, Pivot = rt.pivot, Position = rt.anchoredPosition, Size = rt.sizeDelta };
        }

        static void Restore(RectTransform rt, RectState s)
        {
            rt.anchorMin = s.AnchorMin;
            rt.anchorMax = s.AnchorMax;
            rt.pivot = s.Pivot;
            rt.anchoredPosition = s.Position;
            rt.sizeDelta = s.Size;
        }
    }
}
