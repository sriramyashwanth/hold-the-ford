using System;

namespace HoldTheFord.Systems.Economy
{
    /// <summary>
    /// The player's gold: spent on towers, earned from kills and wave clears
    /// (design/game-brief.md, "Core loop"). Pure logic, no scene dependency.
    /// Ported from src/systems/economy/gold_purse.gd.
    /// </summary>
    public sealed class GoldPurse
    {
        /// <summary>Raised whenever the gold total changes, with the new total.</summary>
        public event Action<int> OnGoldChanged;

        /// <summary>Gold held. Never below 0.</summary>
        public int Current { get; private set; }

        /// <summary>Creates the purse holding <paramref name="startingGold"/> (clamped to at least 0).</summary>
        public GoldPurse(int startingGold)
        {
            Current = Math.Max(startingGold, 0);
        }

        /// <summary>True when <paramref name="cost"/> can be paid from the current gold.</summary>
        public bool CanAfford(int cost) => cost >= 0 && cost <= Current;

        /// <summary>
        /// Pays <paramref name="cost"/> if affordable and returns true; otherwise
        /// changes nothing and returns false.
        /// </summary>
        public bool Spend(int cost)
        {
            if (!CanAfford(cost))
                return false;
            Current -= cost;
            OnGoldChanged?.Invoke(Current);
            return true;
        }

        /// <summary>Adds <paramref name="amount"/> gold. Non-positive amounts are ignored.</summary>
        public void Earn(int amount)
        {
            if (amount <= 0)
                return;
            Current += amount;
            OnGoldChanged?.Invoke(Current);
        }
    }
}
