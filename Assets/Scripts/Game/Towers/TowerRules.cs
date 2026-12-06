using System.Collections.Generic;
using HoldTheFord.Data;
using HoldTheFord.Systems.Combat;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>The towers the player can build (design/game-brief.md, "Features").</summary>
    public enum TowerKind { Archer, Stone, Frost }

    /// <summary>What a tower needs to know about a raider to aim at it.</summary>
    public interface ITowerTarget
    {
        /// <summary>False once dead or leaked; such targets are skipped.</summary>
        bool Alive { get; }
        /// <summary>True for flyers, which stones cannot hit.</summary>
        bool Flying { get; }
        /// <summary>World position.</summary>
        Vector3 Position { get; }
        /// <summary>Share of its route covered, 0 to 1, so flyers and walkers compare fairly.</summary>
        float ProgressRatio { get; }
    }

    /// <summary>
    /// The towers' rules without their look: targeting, the shot clock, the stone's
    /// arc, cost and range lookups. Port of src/game/towers/tower_kit.gd and the
    /// logic in the tower scripts. Pure logic.
    /// </summary>
    public static class TowerRules
    {
        /// <summary>Peak height of a stone's arc above the straight line, metres (stone.gd ARC_HEIGHT).</summary>
        public const float StoneArcHeight = 2.2f;

        /// <summary>
        /// The living target furthest along its route within <paramref name="range"/>
        /// of <paramref name="origin"/>, measured on the ground, or null. Flyers are
        /// skipped unless <paramref name="includeAir"/>. Ties keep the earlier target.
        /// </summary>
        public static T PickFurthest<T>(IReadOnlyList<T> targets, Vector3 origin, float range, bool includeAir = true)
            where T : class, ITowerTarget
        {
            T best = null;
            foreach (var target in targets)
            {
                // Alive first: a destroyed raider's position must not be read.
                if (target == null || !target.Alive || (target.Flying && !includeAir))
                    continue;
                var offset = target.Position - origin;
                if (new Vector2(offset.x, offset.z).magnitude > range)
                    continue;
                if (best == null || target.ProgressRatio > best.ProgressRatio)
                    best = target;
            }
            return best;
        }

        /// <summary>
        /// Every living target within <paramref name="radius"/> of <paramref name="center"/>
        /// on the ground (<see cref="CombatRules.InBlast"/>); flyers only if <paramref name="includeAir"/>.
        /// </summary>
        public static List<T> AllInRange<T>(IReadOnlyList<T> targets, Vector3 center, float radius, bool includeAir = true)
            where T : class, ITowerTarget
        {
            var found = new List<T>();
            foreach (var target in targets)
            {
                if (target == null || !target.Alive || (target.Flying && !includeAir))
                    continue;
                if (CombatRules.InBlast(center, radius, target.Position))
                    found.Add(target);
            }
            return found;
        }

        /// <summary>
        /// Where a stone thrown from <paramref name="from"/> to <paramref name="to"/> is at
        /// <paramref name="t"/> (0 to 1 of its flight): the straight line raised by a
        /// half-sine arc <see cref="StoneArcHeight"/> high at the middle.
        /// </summary>
        public static Vector3 StoneAt(Vector3 from, Vector3 to, float t)
        {
            var p = Vector3.Lerp(from, to, t);
            p.y += Mathf.Sin(t * Mathf.PI) * StoneArcHeight;
            return p;
        }

        /// <summary>Gold cost of a tower of <paramref name="kind"/>.</summary>
        public static int Cost(FordTuning tuning, TowerKind kind) => kind switch
        {
            TowerKind.Stone => tuning.StoneCost,
            TowerKind.Frost => tuning.FrostCost,
            _ => tuning.ArcherCost,
        };

        /// <summary>Range in metres of a tower of <paramref name="kind"/>.</summary>
        public static float Range(FordTuning tuning, TowerKind kind) => kind switch
        {
            TowerKind.Stone => tuning.StoneRange,
            TowerKind.Frost => tuning.FrostRange,
            _ => tuning.ArcherRange,
        };
    }

    /// <summary>
    /// A tower's reload: counts down, and once it reaches 0 the tower fires at the
    /// first frame it has a target. Without a target it stays ready (as in Godot).
    /// </summary>
    public sealed class ShotClock
    {
        private float _cooldown;

        /// <summary>True when the tower may fire this frame.</summary>
        public bool Ready => _cooldown <= 0f;

        /// <summary>Counts down by <paramref name="delta"/> seconds; returns <see cref="Ready"/>.</summary>
        public bool Tick(float delta)
        {
            _cooldown -= delta;
            return Ready;
        }

        /// <summary>Records a shot: the next is <paramref name="interval"/> seconds away.</summary>
        public void Fired(float interval) => _cooldown = interval;
    }
}
