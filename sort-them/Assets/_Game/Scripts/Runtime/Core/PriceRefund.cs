using UnityEngine;

namespace SortThem
{
    public static class PriceRefund
    {
        public const int OldSpinCost = 100;
        const float OldBombChance = 0.35f;

        public static int Spins(int prizes, int bombsDrawn)
        {
            int expected = Mathf.CeilToInt(prizes * OldBombChance / (1f - OldBombChance));
            return prizes + Mathf.Max(bombsDrawn, expected);
        }

        public static int Amount(int spins, int spinCost) => spins * Mathf.Max(0, Premium.Price(OldSpinCost) - Premium.Price(spinCost));
    }
}
