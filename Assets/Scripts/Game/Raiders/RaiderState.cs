using System;
using HoldTheFord.Data;
using HoldTheFord.Systems.Combat;

namespace HoldTheFord.Game.Raiders
{
    /// <summary>
    /// A raider's rules without its look: hit points, armour, speed along its
    /// route, chill, ward, death and leaking (design/game-brief.md, "Features":
    /// raider kinds). The logic half of src/game/raiders/raider.gd; the
    /// <see cref="Raider"/> component moves and draws it. Pure logic.
    /// </summary>
    public sealed class RaiderState
    {
        private readonly float _armor;
        private readonly float _speed;
        private readonly float _wardMultiplier;
        private readonly Chill _chill = new Chill();

        /// <summary>Hit points left.</summary>
        public float Hp { get; private set; }
        /// <summary>Hit points at spawn, after the wave's multiplier.</summary>
        public float MaxHp { get; }
        /// <summary>Metres travelled along the route.</summary>
        public float Progress { get; private set; }
        /// <summary>Length of the route in metres: the road, or the flight line.</summary>
        public float RouteLength { get; }
        /// <summary>False once dead or leaked; dead raiders are ignored by towers.</summary>
        public bool Alive { get; private set; } = true;
        /// <summary>True once the raider reached the village.</summary>
        public bool Leaked { get; private set; }
        /// <summary>True while inside another shaman's ward (set by the game each frame).</summary>
        public bool Warded { get; set; }
        /// <summary>True while a frost chill slows the raider.</summary>
        public bool Chilled => _chill.IsActive;
        /// <summary>How far along its route the raider is, from 0 (start) to 1 (the village).</summary>
        public float ProgressRatio => Progress / Math.Max(RouteLength, 0.001f);
        /// <summary>Remaining share of hit points, 0 to 1.</summary>
        public float HealthRatio => Math.Max(0f, Math.Min(1f, Hp / MaxHp));

        /// <summary>
        /// Creates the state from <paramref name="stats"/>, scaling hit points by the
        /// wave's <paramref name="hpMultiplier"/> (rounded, half away from zero, as
        /// Godot's roundf), on a route <paramref name="routeLength"/> metres long.
        /// </summary>
        public RaiderState(RaiderStats stats, double hpMultiplier, float routeLength)
        {
            MaxHp = (float)Math.Round(stats.Hp * hpMultiplier, MidpointRounding.AwayFromZero);
            Hp = MaxHp;
            _armor = stats.Armor;
            _speed = stats.Speed;
            _wardMultiplier = stats.WardMultiplier;
            RouteLength = routeLength;
        }

        /// <summary>
        /// Moves the raider on by <paramref name="delta"/> seconds, slowed by any chill
        /// and by <paramref name="wadingMultiplier"/> (1 when not wading). Returns
        /// true on the tick it reaches the end of the route; it is then no longer alive.
        /// </summary>
        public bool Advance(float delta, float wadingMultiplier)
        {
            if (!Alive)
                return false;
            _chill.Tick(delta);
            Progress += _speed * _chill.SpeedMultiplier * wadingMultiplier * delta;
            if (Progress < RouteLength)
                return false;
            Progress = RouteLength;
            Alive = false;
            Leaked = true;
            return true;
        }

        /// <summary>
        /// Deals <paramref name="amount"/> damage, through the ward and armour rules
        /// (see <see cref="CombatRules.HitDamage"/>). Returns true on the hit that kills.
        /// </summary>
        public bool TakeDamage(float amount, bool ignoresArmor)
        {
            if (!Alive)
                return false;
            Hp -= CombatRules.HitDamage(amount, _armor, ignoresArmor, Warded, _wardMultiplier);
            if (Hp > 0f)
                return false;
            Alive = false;
            Warded = false;
            return true;
        }

        /// <summary>Slows the raider to <paramref name="multiplier"/> for <paramref name="duration"/> seconds (the strongest chill wins).</summary>
        public void ApplyChill(float multiplier, float duration)
        {
            if (Alive)
                _chill.Apply(multiplier, duration);
        }
    }
}
