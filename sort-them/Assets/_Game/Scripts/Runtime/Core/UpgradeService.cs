using System;
using System.Collections.Generic;

namespace SortThem
{
    public class UpgradeService
    {
        public IReadOnlyList<UpgradeData> All => _all;

        readonly List<UpgradeData> _all;
        readonly Dictionary<UpgradeKind, int> _levels = new Dictionary<UpgradeKind, int>();
        readonly EconomyService _economy;

        public event Action<UpgradeData> Changed;

        public UpgradeService(IEnumerable<UpgradeData> upgrades, EconomyService economy)
        {
            _all = new List<UpgradeData>(upgrades);
            _economy = economy;
        }

        public UpgradeData Find(UpgradeKind kind)
        {
            foreach (var u in _all) if (u.Kind == kind) return u;
            return null;
        }

        public int Level(UpgradeKind kind) => _levels.TryGetValue(kind, out var l) ? l : 0;
        public int Level(UpgradeData data) => data != null ? Level(data.Kind) : 0;
        public bool Has(UpgradeKind kind) => Level(kind) > 0;

        public bool AllMaxed
        {
            get { foreach (var u in _all) if (Level(u) < u.MaxLevel) return false; return _all.Count > 0; }
        }

        public bool TerminalMaxed
        {
            get { int n = 0; foreach (var u in _all) if (u.Source == UpgradeSource.Terminal) { if (Level(u) < u.MaxLevel) return false; n++; } return n > 0; }
        }

        public bool AnyPurchased
        {
            get { foreach (var u in _all) if (u.Source == UpgradeSource.Terminal && !IsAbility(u.Kind) && Level(u) > 0) return true; return false; }
        }

        public float Value(UpgradeKind kind, float fallback)
        {
            var data = Find(kind);
            return data != null ? data.ValueAt(Level(kind), fallback) : fallback;
        }

        public bool IsMaxed(UpgradeData data) => data != null && Level(data) >= data.MaxLevel;

        public int NextCost(UpgradeData data) => data != null ? Premium.Price(data.CostOf(Level(data))) : 0;

        public bool CanBuy(UpgradeData data) => data != null && CanBuy(data, NextCost(data));

        public bool CanBuy(UpgradeData data, int cost)
        {
            return data != null && !IsMaxed(data) && _economy != null && _economy.CanAfford(cost);
        }

        public bool TryBuy(UpgradeData data) => data != null && TryBuy(data, NextCost(data));

        public bool TryBuy(UpgradeData data, int cost)
        {
            if (!CanBuy(data, cost)) return false;
            if (!_economy.TrySpend(cost)) return false;
            _levels[data.Kind] = Level(data) + 1;
            Analytics.Track("upgrade_purchased", new Dictionary<string, object> { { "upgrade_id", data.Kind.ToString() }, { "level", _levels[data.Kind] }, { "price", cost } });
            Changed?.Invoke(data);
            LightBar.Purchase();
            Trophies.Upgrades(this, data.Source == UpgradeSource.Terminal);
            return true;
        }

        public void SetLevel(UpgradeKind kind, int level)
        {
            var data = Find(kind);
            int max = data != null ? data.MaxLevel : level;
            _levels[kind] = Math.Max(0, Math.Min(level, max));
            Changed?.Invoke(data);
        }

        public IEnumerable<KeyValuePair<UpgradeKind, int>> Levels => _levels;

        public static bool IsAbility(UpgradeKind kind) => kind == UpgradeKind.DuplicateHighlight || kind == UpgradeKind.AutoCollect || kind == UpgradeKind.ShelfHighlight;

        public static bool IsPrize(UpgradeData data) => data != null && (data.Source == UpgradeSource.Slot || IsAbility(data.Kind));

        public int PrizesLeft(UpgradeData data) => IsPrize(data) ? Math.Max(0, data.MaxLevel - Level(data)) : 0;

        public int SlotRemaining
        {
            get
            {
                int n = 0;
                foreach (var u in _all) n += PrizesLeft(u);
                return n;
            }
        }

        public int SlotPrizesWon
        {
            get
            {
                int n = 0;
                foreach (var u in _all) if (u.Source == UpgradeSource.Slot) n += Level(u);
                return n;
            }
        }

        UpgradeData AbilityInsteadOf(UpgradeData prize)
        {
            switch (prize.Kind)
            {
                case UpgradeKind.AutoCollectRadius: return MissingAbility(UpgradeKind.AutoCollect);
                case UpgradeKind.AbilityDuration: return MissingAbility(UpgradeKind.DuplicateHighlight, UpgradeKind.ShelfHighlight);
                case UpgradeKind.AbilityCooldown: return MissingAbility(UpgradeKind.DuplicateHighlight, UpgradeKind.AutoCollect, UpgradeKind.ShelfHighlight);
                default: return null;
            }
        }

        UpgradeData MissingAbility(params UpgradeKind[] kinds)
        {
            foreach (var kind in kinds) if (Has(kind)) return null;
            return Find(kinds[UnityEngine.Random.Range(0, kinds.Length)]);
        }

        public bool CanSpin(int cost) => SlotRemaining > 0 && _economy != null && _economy.CanAfford(cost);

        public UpgradeData TrySpin(int cost)
        {
            if (!CanSpin(cost) || !_economy.TrySpend(cost)) return null;
            int pick = UnityEngine.Random.Range(0, SlotRemaining);
            foreach (var u in _all)
            {
                int left = PrizesLeft(u);
                if (left <= 0) continue;
                if (pick < left)
                {
                    var prize = AbilityInsteadOf(u) ?? u;
                    _levels[prize.Kind] = Level(prize) + 1;
                    Changed?.Invoke(prize);
                    Trophies.Upgrades(this, false);
                    return prize;
                }
                pick -= left;
            }
            return null;
        }
    }
}
