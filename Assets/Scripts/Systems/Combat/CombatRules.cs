using System.Collections.Generic;
using UnityEngine;

namespace HoldTheFord.Systems.Combat
{
    /// <summary>
    /// Shared combat rules: who a blast hits and how armour reduces damage
    /// (design/game-brief.md, "Features": the stone-thrower's slow splash that
    /// cracks armour). Pure functions. Ported from src/systems/combat/combat_rules.gd.
    /// </summary>
    public static class CombatRules
    {
        /// <summary>Least share of a hit that armour lets through.</summary>
        public const float ArmorFloor = 0.25f;

        /// <summary>
        /// Slack at the blast edge, in metres: Vector3 holds 32-bit floats, so a
        /// point placed exactly on the edge can measure a hair outside it.
        /// </summary>
        public const float EdgeTolerance = 0.001f;

        /// <summary>
        /// True when <paramref name="point"/> is within <paramref name="radius"/> of
        /// the blast at <paramref name="center"/>, measured on the ground (height is
        /// ignored); the edge counts.
        /// </summary>
        public static bool InBlast(Vector3 center, float radius, Vector3 point)
        {
            return new Vector2(point.x - center.x, point.z - center.z).magnitude <= radius + EdgeTolerance;
        }

        /// <summary>
        /// Damage left after <paramref name="armor"/>: damage minus armour, never
        /// below a quarter of the hit. A hit that <paramref name="ignoresArmor"/>
        /// (a stone) deals it all.
        /// </summary>
        public static float DamageAfterArmor(float damage, float armor, bool ignoresArmor)
        {
            if (ignoresArmor)
                return damage;
            return Mathf.Max(damage * ArmorFloor, damage - armor);
        }

        /// <summary>
        /// The damage a hit finally deals: a <paramref name="warded"/> raider (near a
        /// shaman) takes <paramref name="wardMultiplier"/> of it first, then armour
        /// applies unless the hit <paramref name="ignoresArmor"/>.
        /// </summary>
        public static float HitDamage(float damage, float armor, bool ignoresArmor, bool warded, float wardMultiplier)
        {
            var hit = warded ? damage * wardMultiplier : damage;
            return DamageAfterArmor(hit, armor, ignoresArmor);
        }

        /// <summary>
        /// True when <paramref name="point"/> is within <paramref name="aura"/> of any
        /// of <paramref name="shamans"/> (on the ground; the edge counts). The caller
        /// leaves a shaman out of his own list: a shaman does not ward himself.
        /// </summary>
        public static bool IsWarded(Vector3 point, IReadOnlyList<Vector3> shamans, float aura)
        {
            foreach (var shaman in shamans)
            {
                if (InBlast(shaman, aura, point))
                    return true;
            }
            return false;
        }
    }
}
