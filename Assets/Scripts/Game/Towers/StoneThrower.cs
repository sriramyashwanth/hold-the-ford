using System.Collections;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// The stone-thrower: slow lobbed stones that blast every ground raider in a
    /// radius and ignore armour; flyers are out of reach (design/game-brief.md,
    /// "Features": stone-thrower). Port of src/game/towers/stone_thrower.gd.
    /// </summary>
    public sealed class StoneThrower : Tower
    {
        /// <inheritdoc />
        public override TowerKind Kind => TowerKind.Stone;

        private Coroutine _swing;

        private void Update()
        {
            var t = Context.Tuning;
            if (!Clock.Tick(Time.deltaTime))
                return;
            // Ground only: a lobbed stone cannot reach a flyer.
            var target = TowerRules.PickFurthest(Context.Raiders, transform.position, t.StoneRange, includeAir: false);
            if (target == null)
                return;
            // Aim at where the target is now: it may have moved on when the stone lands.
            var stone = new GameObject("Stone").AddComponent<Stone>();
            stone.transform.SetParent(Context.Effects, false);
            stone.Setup(transform.position + new Vector3(0, 1.9f, 0), target.Position, t.StoneFlight, t.StoneDamage,
                t.StoneSplash, Context.Raiders, Context.Toon);
            Clock.Fired(t.StoneInterval);
            Face(target.Position);
            if (_swing != null)
                StopCoroutine(_swing);
            _swing = StartCoroutine(Swing());
        }

        private void Face(Vector3 toward)
        {
            // The arm throws over the top toward local -z, so -z faces the target.
            var to = toward - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(-to);
        }

        private IEnumerator Swing()
        {
            // Fling forward fast, then wind back slowly (Godot: 0.14 s, then 0.6 s).
            yield return Pitch(TowerModels.ArmRest, -110f, 0.14f);
            yield return Pitch(-110f, TowerModels.ArmRest, 0.6f);
            _swing = null;
        }

        private IEnumerator Pitch(float from, float to, float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                Moving.localRotation = Quaternion.Euler(Mathf.Lerp(from, to, t / seconds), 0, 0);
                yield return null;
            }
            Moving.localRotation = Quaternion.Euler(to, 0, 0);
        }
    }
}
