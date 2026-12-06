using System;
using System.Collections.Generic;

namespace HoldTheFord.Systems.Waves
{
    /// <summary>
    /// One spawn group of a scripted wave. A wave's groups run in turn.
    /// </summary>
    [Serializable]
    public struct WaveGroup
    {
        /// <summary>The wave this group belongs to, numbered from 1.</summary>
        public int Wave;
        /// <summary>Raider kind: "goblin", "wolf", "brute", "bat", "shaman" or "troll".</summary>
        public string Kind;
        /// <summary>How many raiders to send.</summary>
        public int Count;
        /// <summary>Seconds between spawns; the next group starts one gap after this group's last spawn.</summary>
        public float Gap;
        /// <summary>Seconds of pause before this group's first spawn.</summary>
        public float Wait;

        /// <summary>Creates a spawn group.</summary>
        public WaveGroup(int wave, string kind, int count, float gap, float wait)
        {
            Wave = wave;
            Kind = kind;
            Count = count;
            Gap = gap;
            Wait = wait;
        }
    }

    /// <summary>One scheduled spawn: seconds from the wave's start, and the raider kind.</summary>
    public readonly struct Spawn
    {
        /// <summary>Seconds from the start of the wave.</summary>
        public readonly float Time;
        /// <summary>Raider kind.</summary>
        public readonly string Kind;

        /// <summary>Creates a scheduled spawn.</summary>
        public Spawn(float time, string kind)
        {
            Time = time;
            Kind = kind;
        }
    }

    /// <summary>
    /// The scripted waves: which raiders each wave sends and when, how much
    /// tougher each wave is, and the gold for clearing it (design/game-brief.md,
    /// "Core loop" and "Challenge"). Waves are numbered from 1. Pure logic.
    /// Ported from src/systems/waves/wave_plan.gd.
    /// </summary>
    public sealed class WavePlan
    {
        private readonly IReadOnlyList<WaveGroup> _groups;
        private readonly float _hpGrowth;
        private readonly int _bonusBase;
        private readonly int _bonusPer;

        /// <summary>The wave in progress or last started; 0 before the first wave.</summary>
        public int CurrentWave { get; private set; }

        /// <summary>Number of waves in the plan: the highest wave any group names.</summary>
        public int WaveCount { get; }

        /// <summary>
        /// Builds the plan from <paramref name="groups"/>. Raider hp grows by
        /// <paramref name="hpGrowth"/> per wave after the first; clearing wave n pays
        /// <paramref name="bonusBase"/> + <paramref name="bonusPer"/> * n.
        /// </summary>
        public WavePlan(IReadOnlyList<WaveGroup> groups, float hpGrowth, int bonusBase, int bonusPer)
        {
            _groups = groups ?? Array.Empty<WaveGroup>();
            _hpGrowth = hpGrowth;
            _bonusBase = bonusBase;
            _bonusPer = bonusPer;
            foreach (var group in _groups)
                WaveCount = Math.Max(WaveCount, group.Wave);
        }

        /// <summary>True while a wave remains to be started.</summary>
        public bool HasNextWave => CurrentWave < WaveCount;

        /// <summary>
        /// Starts the next wave and returns its number, or returns 0 (and changes
        /// nothing) when every wave has been started.
        /// </summary>
        public int StartNextWave()
        {
            if (!HasNextWave)
                return 0;
            CurrentWave++;
            return CurrentWave;
        }

        /// <summary>
        /// Skips ahead so the next wave started is <paramref name="wave"/> (for test
        /// and demo runs). Clamped to the plan.
        /// </summary>
        public void SkipTo(int wave)
        {
            CurrentWave = Math.Clamp(wave - 1, 0, WaveCount);
        }

        /// <summary>
        /// The spawns of <paramref name="wave"/> in time order. Empty for a wave
        /// outside the plan.
        /// </summary>
        public List<Spawn> Schedule(int wave)
        {
            var spawns = new List<Spawn>();
            var time = 0f;
            foreach (var group in _groups)
            {
                if (group.Wave != wave)
                    continue;
                time += group.Wait;
                for (var i = 0; i < group.Count; i++)
                {
                    spawns.Add(new Spawn(time, string.IsNullOrEmpty(group.Kind) ? "goblin" : group.Kind));
                    time += group.Gap;
                }
            }
            return spawns;
        }

        /// <summary>
        /// Raider hp multiplier for <paramref name="wave"/>: 1.0 at wave 1, growing linearly.
        /// Double precision, as GDScript floats are, so a halfway product rounds as in
        /// Godot whatever precision the runtime keeps float intermediates at (strict
        /// 32-bit maths puts a wave-2 goblin at growth 0.05 at 31 hp, Godot at 32).
        /// Not bit-exact for every value: the growth itself is a 32-bit float field,
        /// so at growth 0.15 a halfway product can still land 1 hp from Godot's.
        /// With the shipped growth (0.07) every kind and wave matches Godot.
        /// </summary>
        public double HpMultiplier(int wave) => 1.0 + (double)_hpGrowth * Math.Max(wave - 1, 0);

        /// <summary>Gold paid for clearing <paramref name="wave"/>.</summary>
        public int ClearBonus(int wave) => _bonusBase + _bonusPer * wave;
    }
}
