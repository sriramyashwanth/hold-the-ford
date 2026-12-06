using System;

namespace HoldTheFord.Systems.Combat
{
    /// <summary>
    /// The ford's ice: frost shrines near the ford freeze its water for a few
    /// seconds, and raiders wading through frozen water crawl
    /// (design/game-brief.md, "Hooks": the ford is the killing ground). A new
    /// freeze restarts the timer. Pure logic. Ported from src/systems/combat/ford_ice.gd.
    /// </summary>
    public sealed class FordIce
    {
        /// <summary>Seconds of ice left; 0 when thawed.</summary>
        public float TimeLeft { get; private set; }

        /// <summary>Seconds over which the ice fades out at the end of a freeze (ford_map.gd).</summary>
        public const float FadeTime = 0.5f;

        /// <summary>
        /// How solid the ice looks, 0 to 1: 1 until its last <see cref="FadeTime"/> seconds,
        /// then down to 0 as it thaws. 0 when thawed.
        /// </summary>
        public float Strength => Math.Min(Math.Max(TimeLeft / FadeTime, 0f), 1f);

        /// <summary>True while the ford is frozen.</summary>
        public bool IsFrozen => TimeLeft > 0f;

        /// <summary>Freezes the ford for <paramref name="duration"/> seconds.</summary>
        public void Freeze(float duration)
        {
            TimeLeft = duration;
        }

        /// <summary>Advances the thaw by <paramref name="delta"/> seconds.</summary>
        public void Tick(float delta)
        {
            TimeLeft = Math.Max(TimeLeft - delta, 0f);
        }

        /// <summary>Wading speed multiplier: <paramref name="frozenSlow"/> while frozen, else <paramref name="fordSlow"/>.</summary>
        public float WadingMultiplier(float fordSlow, float frozenSlow) => IsFrozen ? frozenSlow : fordSlow;
    }
}
