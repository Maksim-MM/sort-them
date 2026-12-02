using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SortThem
{
    public partial class UiRoot
    {
        class PopItem
        {
            public TMP_Text Text;
            public Vector3 World;
            public float Born;
        }

        const float PopLife = 1f, PopRise = 0.55f;

        RectTransform _prize, _popLayer;
        Image _prizeIcon;
        TMP_Text _prizeName, _prizeDesc;
        SlotMachine _machine;
        readonly List<Selectable> _prizeButtons = new List<Selectable>();
        readonly List<PopItem> _pops = new List<PopItem>();
        readonly Stack<TMP_Text> _popPool = new Stack<TMP_Text>();

        public bool PrizeOpen => _prize != null && _prize.gameObject.activeSelf;

        SlotMachine Machine => _machine != null ? _machine : _machine = FindFirstObjectByType<SlotMachine>();

        void BuildPrize()
        {
            const float screenH = 250f;
            var w = BuildArcadeWindow("Prize", new Vector2(660f, ArcadeHeight(screenH, false, true)), "ui.prize_title", "Капсула открыта!", false, true);
            _prize = w.Root;
            _prizeIcon = UiFactory.Image(w.Screen, "Icon", null, Color.white, Image.Type.Simple);
            _prizeIcon.preserveAspect = true;
            UiFactory.Anchored(_prizeIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(92f, 92f));
            _prizeName = UiFactory.Text(w.Screen, "Name", "", 28f, TextAlignmentOptions.Center, Gold);
            _prizeName.fontStyle = FontStyles.Bold;
            UiFactory.Anchor(_prizeName.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -158f), new Vector2(-24f, -116f));
            _prizeDesc = UiFactory.Text(w.Screen, "Desc", "", 21f, TextAlignmentOptions.Top, Color.white);
            _prizeDesc.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.Anchor(_prizeDesc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 10f), new Vector2(-28f, -164f));
            FinishArcadeScreen(w.Screen);
            var take = Bind(ArcadePanelButton(w, "Take", ClosePrize, ArcadeCost, 280f, true, 22f, true), "ui.take", "Забрать");
            UiFactory.Anchored(take.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, ArcadeButtonHeight));
            _prizeButtons.Add(take);
            _prize.gameObject.SetActive(false);
        }

        void OpenPrize()
        {
            var gm = GameManager.I;
            var machine = Machine;
            if (gm == null || machine == null || !machine.BallReady) return;
            var reward = machine.Reward;
            _prizeIcon.sprite = reward != null ? reward.Icon : BombIcon;
            _prizeIcon.enabled = _prizeIcon.sprite != null;
            _prizeName.text = reward != null ? RewardText(reward) : Loc.Get("ui.slot_bomb", "Бомба!");
            _prizeDesc.text = reward != null
                ? Loc.Get(reward.Description, reward.DevDescription)
                : string.Format(Loc.Get("ui.prize_bomb", "Бомба спрятана в куче. Найди её и брось в машинки: ${0} за каждую, что разлетится"), gm.Config.BombCarReward);
            Sfx.PlayUi(gm.Config.SlotWinClip);
            Rumble.ShelfComplete();
            if (reward != null) LightBar.SlotWin(); else LightBar.SlotBomb();
            _prize.gameObject.SetActive(true);
            _focused = FirstCandidate(_prizeButtons);
        }

        void ClosePrize()
        {
            _prize.gameObject.SetActive(false);
            ClearFocus();
            if (Machine != null) Machine.TakeBall();
            Ads.TryInterstitial();
        }

        public void Pop(Vector3 world, string text)
        {
            if (_popLayer == null)
            {
                _popLayer = UiFactory.Rect(transform, "Pops");
                UiFactory.Anchor(_popLayer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                _popLayer.SetAsFirstSibling();
            }
            TMP_Text label;
            if (_popPool.Count > 0) label = _popPool.Pop();
            else
            {
                label = UiFactory.Text(_popLayer, "Pop", "", 30f, TextAlignmentOptions.Center, Gold);
                label.fontStyle = FontStyles.Bold;
                label.raycastTarget = false;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                UiFactory.Anchored(label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 44f));
            }
            label.text = text;
            label.gameObject.SetActive(true);
            _pops.Add(new PopItem { Text = label, World = world, Born = Time.time });
        }

        void UpdatePops()
        {
            if (_pops.Count == 0) return;
            var cam = Camera.main;
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                var pop = _pops[i];
                float t = (Time.time - pop.Born) / PopLife;
                if (t >= 1f || cam == null)
                {
                    pop.Text.gameObject.SetActive(false);
                    _popPool.Push(pop.Text);
                    _pops.RemoveAt(i);
                    continue;
                }
                var screen = cam.WorldToScreenPoint(pop.World + Vector3.up * (0.2f + PopRise * t));
                Vector2 local = default;
                bool visible = screen.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_popLayer, screen, null, out local);
                pop.Text.alpha = !visible ? 0f : t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                if (!visible) continue;
                pop.Text.rectTransform.anchoredPosition = local;
                pop.Text.rectTransform.localScale = Vector3.one * (t < 0.12f ? Mathf.Lerp(0.5f, 1.15f, t / 0.12f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((t - 0.12f) / 0.15f)));
            }
        }
    }
}
