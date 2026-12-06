using HoldTheFord.Game.Visual;
using HoldTheFord.Systems.Combat;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// The frost shrine: a pulse that chills and lightly hurts every raider in range,
    /// flyers included, and freezes the ford when the shrine stands near it
    /// (design/game-brief.md, "Features": frost shrine; "Hooks": freeze the ford).
    /// Port of src/game/towers/frost_shrine.gd.
    /// </summary>
    public sealed class FrostShrine : Tower
    {
        private static readonly Color Pulse = new Color(0.6f, 0.95f, 1f, 0.9f);

        /// <inheritdoc />
        public override TowerKind Kind => TowerKind.Frost;

        private float _time;
        private static Mesh _ring;

        private void Update()
        {
            _time += Time.deltaTime;
            Moving.localPosition = new Vector3(0, 1.55f + Mathf.Sin(_time * 2f) * 0.08f, 0);
            Moving.Rotate(0, Time.deltaTime * 1.2f * Mathf.Rad2Deg, 0, Space.Self);

            var t = Context.Tuning;
            if (!Clock.Tick(Time.deltaTime))
                return;
            var targets = TowerRules.AllInRange(Context.Raiders, transform.position, t.FrostRange);
            if (targets.Count == 0)
                return;
            Clock.Fired(t.FrostInterval);
            foreach (var raider in targets)
            {
                raider.Chill(t.FrostSlow, t.FrostSlowTime);
                raider.TakeDamage(t.FrostDamage);
            }
            if (CombatRules.InBlast(transform.position, t.FrostRange + t.FreezeReach, Context.Map.FordCenter))
                Context.Map.IceState.Freeze(t.FreezeTime);
            PulseRing(t.FrostRange);
        }

        private void PulseRing(float range)
        {
            // Godot's torus, inner 0.92 and outer 1.0, grows to the range and fades.
            if (_ring == null)
                _ring = MeshFactory.Ring(0.92f, 1f, 0.08f, 48);
            var holder = new GameObject("FrostPulse").transform;
            holder.SetParent(Context.Effects, false);
            holder.position = transform.position + new Vector3(0, 0.12f, 0);
            GhostFade.Spawn(holder, Context.Toon, _ring, Pulse, Vector3.zero, Vector3.one * 0.3f,
                new Vector3(range, 0.3f, range), 0.45f, 0.6f, destroyRoot: holder.gameObject);
        }
    }
}
