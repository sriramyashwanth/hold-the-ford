using System;

namespace HoldTheFord.Systems.Lives
{
    /// <summary>
    /// The village's lives: raiders that reach the village cost lives, and the
    /// village falls when lives reach 0 (design/game-brief.md, "Goal &amp; fail state").
    /// Pure logic; the starting value and each leak's cost come from the caller,
    /// so balance values stay in data. Ported from src/systems/lives/village_lives.gd.
    /// </summary>
    public sealed class VillageLives
    {
        /// <summary>Raised whenever the lives count changes, with the new value.</summary>
        public event Action<int> OnLivesChanged;

        /// <summary>Raised once, when lives first reach 0.</summary>
        public event Action OnVillageFallen;

        /// <summary>Lives remaining. Never below 0.</summary>
        public int Current { get; private set; }

        /// <summary>Creates the pool with <paramref name="startingLives"/> lives (clamped to at least 0).</summary>
        public VillageLives(int startingLives)
        {
            Current = Math.Max(startingLives, 0);
        }

        /// <summary>True when no lives remain.</summary>
        public bool IsFallen => Current == 0;

        /// <summary>
        /// Removes <paramref name="cost"/> lives for a raider that reached the
        /// village, clamping at 0. Does nothing once the village has fallen or
        /// when <paramref name="cost"/> is not positive.
        /// </summary>
        public void Leak(int cost)
        {
            if (IsFallen || cost <= 0)
                return;
            Current = Math.Max(Current - cost, 0);
            OnLivesChanged?.Invoke(Current);
            if (Current == 0)
                OnVillageFallen?.Invoke();
        }
    }
}
