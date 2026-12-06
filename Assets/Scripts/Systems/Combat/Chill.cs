using System;

namespace HoldTheFord.Systems.Combat
{
    /// <summary>
    /// A raider's chill from frost shrines: a speed multiplier that lasts a few
    /// seconds (design/game-brief.md, "Features": frost shrine slows). Chills do
    /// not stack: the strongest active one wins, and a new chill restarts the
    /// timer. Pure logic. Ported from src/systems/combat/chill.gd.
    /// </summary>
    public sealed class Chill
    {
        private float _multiplier = 1f;
        private float _timeLeft;

        /// <summary>True while a chill is slowing the raider.</summary>
        public bool IsActive => _timeLeft > 0f;

        /// <summary>The raider's speed multiplier: 1.0 when not chilled.</summary>
        public float SpeedMultiplier => IsActive ? _multiplier : 1f;

        /// <summary>Chills to <paramref name="multiplier"/> of normal speed for <paramref name="duration"/> seconds.</summary>
        public void Apply(float multiplier, float duration)
        {
            _multiplier = IsActive ? Math.Min(_multiplier, multiplier) : multiplier;
            _timeLeft = duration;
        }

        /// <summary>Advances the chill by <paramref name="delta"/> seconds; it ends when time runs out.</summary>
        public void Tick(float delta)
        {
            if (!IsActive)
                return;
            _timeLeft -= delta;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                _multiplier = 1f;
            }
        }
    }
}
