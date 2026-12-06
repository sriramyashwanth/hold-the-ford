using System.Collections;
using System.Collections.Generic;
using HoldTheFord.Data;
using HoldTheFord.Game.Map;
using HoldTheFord.Game.Raiders;
using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>What every tower is given when placed: tuning, map, raiders, effects and the look helper.</summary>
    public sealed class TowerContext
    {
        /// <summary>Gameplay numbers.</summary>
        public FordTuning Tuning;
        /// <summary>The map (the ford's ice, for frost shrines).</summary>
        public FordMap Map;
        /// <summary>The raiders on the map; towers skip dead ones.</summary>
        public IReadOnlyList<Raider> Raiders;
        /// <summary>Parent for arrows, stones and rings.</summary>
        public Transform Effects;
        /// <summary>The look helper.</summary>
        public Toon Toon;
    }

    /// <summary>
    /// A placed tower: builds its look, keeps its reload, and lands with a drop and
    /// a bounce (src/game/towers/tower_kit.gd play_drop). Subclasses fire.
    /// </summary>
    public abstract class Tower : MonoBehaviour
    {
        /// <summary>Which tower this is.</summary>
        public abstract TowerKind Kind { get; }

        /// <summary>Everything the tower was given when placed.</summary>
        protected TowerContext Context { get; private set; }
        /// <summary>The tower's reload.</summary>
        protected readonly ShotClock Clock = new ShotClock();
        /// <summary>The model's moving part: the stone-thrower's arm or the shrine's crystal.</summary>
        protected Transform Moving { get; private set; }

        /// <summary>Builds the tower's look and stores what it needs to fire.</summary>
        public void Setup(TowerContext context)
        {
            Context = context;
            Moving = TowerModels.Build(Kind, transform, context.Toon);
        }

        /// <summary>Plays the drop-and-thud landing: falls 1.4 m, then bounces to full size.</summary>
        public void Drop() => StartCoroutine(DropRoutine());

        private IEnumerator DropRoutine()
        {
            var ground = transform.localPosition;
            transform.localScale = new Vector3(0.85f, 1.2f, 0.85f);
            for (var t = 0f; t < 0.22f; t += Time.deltaTime)
            {
                var k = t / 0.22f;
                transform.localPosition = ground + Vector3.up * (1.4f * (1f - k * k));
                yield return null;
            }
            transform.localPosition = ground;
            var squashed = transform.localScale;
            for (var t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                transform.localScale = Vector3.LerpUnclamped(squashed, Vector3.one, BounceOut(t / 0.35f));
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        /// <summary>Penner's bounce ease-out (Godot's TRANS_BOUNCE, EASE_OUT).</summary>
        public static float BounceOut(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d)
                return n * t * t;
            if (t < 2f / d)
                return n * (t -= 1.5f / d) * t + 0.75f;
            if (t < 2.5f / d)
                return n * (t -= 2.25f / d) * t + 0.9375f;
            return n * (t -= 2.625f / d) * t + 0.984375f;
        }
    }
}
