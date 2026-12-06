using System;
using System.Collections.Generic;
using HoldTheFord.Systems.Waves;
using UnityEngine;

namespace HoldTheFord.Data
{
    /// <summary>A raider kind's stats, as <see cref="FordTuning.RaiderStats"/> returns them.</summary>
    public readonly struct RaiderStats
    {
        /// <summary>Hit points at wave 1.</summary>
        public readonly int Hp;
        /// <summary>Damage removed from each non-stone hit (see CombatRules).</summary>
        public readonly int Armor;
        /// <summary>Speed in metres per second.</summary>
        public readonly float Speed;
        /// <summary>Gold paid for a kill.</summary>
        public readonly int Bounty;
        /// <summary>Lives lost when it reaches the village.</summary>
        public readonly int LivesCost;
        /// <summary>Share of damage taken inside a shaman's ward.</summary>
        public readonly float WardMultiplier;
        /// <summary>True for bat-riders.</summary>
        public readonly bool Flying;
        /// <summary>Flying height in metres.</summary>
        public readonly float FlyHeight;
        /// <summary>Ward radius in metres; 0 for every kind but the shaman.</summary>
        public readonly float Aura;

        /// <summary>Creates a stat block.</summary>
        public RaiderStats(int hp, int armor, float speed, int bounty, int livesCost,
            float wardMultiplier, bool flying, float flyHeight, float aura)
        {
            Hp = hp;
            Armor = armor;
            Speed = speed;
            Bounty = bounty;
            LivesCost = livesCost;
            WardMultiplier = wardMultiplier;
            Flying = flying;
            FlyHeight = flyHeight;
            Aura = aura;
        }
    }

    /// <summary>A hint shown the first time a raider kind appears.</summary>
    [Serializable]
    public struct RaiderHint
    {
        /// <summary>Raider kind the hint is for.</summary>
        public string Kind;
        /// <summary>The hint text.</summary>
        [TextArea] public string Text;
    }

    /// <summary>
    /// Every gameplay number for Hold the Ford, edited in Assets/Data/FordTuning.asset.
    /// Ported from src/data/ford_tuning.gd; the asset's values are imported from
    /// src/data/ford_tuning.tres by the "Hold the Ford/Import Godot Tuning" editor
    /// step. Field names are the Godot names in PascalCase, which that import relies on.
    /// The initializers below are the Godot script's own defaults.
    /// </summary>
    [CreateAssetMenu(fileName = "FordTuning", menuName = "Hold the Ford/Ford Tuning")]
    public sealed class FordTuning : ScriptableObject
    {
        [Header("Economy")]
        [Tooltip("Gold at the start.")] public int StartGold = 100;
        [Tooltip("Lives at the start (design/game-brief.md: 20).")] public int StartingLives = 20;

        [Header("Archer")]
        public int ArcherCost = 50;
        [Tooltip("Range in metres.")] public float ArcherRange = 3f;
        [Tooltip("Seconds between shots.")] public float ArcherInterval = 0.6f;
        public int ArcherDamage = 9;
        [Tooltip("Arrow speed in metres per second.")] public float ArrowSpeed = 13f;

        [Header("Stone-thrower")]
        public int StoneCost = 80;
        [Tooltip("Range in metres.")] public float StoneRange = 3.4f;
        [Tooltip("Seconds between throws.")] public float StoneInterval = 2.4f;
        public int StoneDamage = 26;
        [Tooltip("Blast radius in metres.")] public float StoneSplash = 1.1f;
        [Tooltip("Seconds a stone is in the air; fast raiders outrun it.")] public float StoneFlight = 0.9f;

        [Header("Frost shrine")]
        public int FrostCost = 75;
        [Tooltip("Range in metres.")] public float FrostRange = 2.3f;
        [Tooltip("Seconds between pulses.")] public float FrostInterval = 2.5f;
        public int FrostDamage = 3;
        [Tooltip("Speed multiplier while chilled.")] public float FrostSlow = 0.5f;
        [Tooltip("Seconds a chill lasts.")] public float FrostSlowTime = 2f;
        [Tooltip("Seconds the ford stays frozen after a pulse reaches it.")] public float FreezeTime = 3.5f;
        [Tooltip("How far past its range a shrine still reaches the ford's centre, metres.")] public float FreezeReach = 0.5f;

        [Header("Goblin")]
        public int GoblinHp = 30;
        [Tooltip("Damage removed from each non-stone hit (see CombatRules).")] public int GoblinArmor = 0;
        [Tooltip("Walking speed in metres per second.")] public float GoblinSpeed = 1.1f;
        [Tooltip("Gold paid for a kill.")] public int GoblinBounty = 7;
        [Tooltip("Lives lost when one reaches the village.")] public int GoblinLivesCost = 1;

        [Header("Wolf-rider")]
        public int WolfHp = 28;
        public int WolfArmor = 0;
        [Tooltip("Running speed in metres per second: fast enough to outrun a stone.")] public float WolfSpeed = 2.3f;
        public int WolfBounty = 8;
        public int WolfLivesCost = 1;

        [Header("Armoured brute")]
        public int BruteHp = 120;
        [Tooltip("Arrows lose this much damage per hit; stones ignore it.")] public int BruteArmor = 6;
        public float BruteSpeed = 0.72f;
        public int BruteBounty = 15;
        public int BruteLivesCost = 1;

        [Header("Bat-rider")]
        public int BatHp = 36;
        public int BatArmor = 0;
        [Tooltip("Flying speed in metres per second, straight from the left edge to the village.")] public float BatSpeed = 1.36f;
        public int BatBounty = 9;
        public int BatLivesCost = 1;
        [Tooltip("Flying height in metres; stones cannot reach a flyer.")] public float FlyHeight = 1.6f;

        [Header("Shaman")]
        public int ShamanHp = 80;
        public int ShamanArmor = 2;
        public float ShamanSpeed = 0.84f;
        public int ShamanBounty = 18;
        public int ShamanLivesCost = 1;
        [Tooltip("Share of damage a raider inside a shaman's ward takes (0.5 = half).")] public float ShamanWard = 0.5f;
        [Tooltip("Ward radius in metres.")] public float ShamanAura = 1.7f;

        [Header("War-troll")]
        public int TrollHp = 1500;
        public int TrollArmor = 5;
        public float TrollSpeed = 0.52f;
        public int TrollBounty = 150;
        [Tooltip("Lives lost when the troll reaches the village (design/game-brief.md: 5).")] public int TrollLivesCost = 5;

        [Header("Raider hints")]
        [Tooltip("Shown the first time each raider kind appears.")]
        public List<RaiderHint> RaiderHints = new List<RaiderHint>();

        [Header("Ford")]
        [Tooltip("Speed multiplier while wading the ford.")] public float FordSlow = 0.55f;
        [Tooltip("Speed multiplier while wading the frozen ford.")] public float FordFrozenSlow = 0.25f;

        [Header("Waves")]
        [Tooltip("The scripted waves as spawn groups, run in turn within a wave. See WavePlan.")]
        public List<WaveGroup> WaveGroups = new List<WaveGroup>();
        [Tooltip("Raider hp growth per wave after the first (0.07 = +7%).")] public float WaveHpGrowth = 0.07f;
        [Tooltip("Gold for clearing a wave: base + per * wave number.")] public int WaveBonusBase = 40;
        public int WaveBonusPer = 5;

        [Header("Placement")]
        [Tooltip("Minimum distance from a tower to the road's centre line, in metres.")] public float RoadClearance = 1f;
        [Tooltip("Minimum distance between two towers, in metres.")] public float TowerSpacing = 1.2f;

        [Header("Camera")]
        [Tooltip("Pan speed with the keys, metres per second.")] public float PanSpeed = 12f;
        [Tooltip("Closest camera distance from the ground point it looks at.")] public float ZoomMin = 12f;
        [Tooltip("Farthest camera distance from the ground point it looks at.")] public float ZoomMax = 32f;
        [Tooltip("Camera pitch in degrees below the horizon (design/game-brief.md: about 50).")] public float CameraPitch = 50f;

        /// <summary>
        /// The stats of raider <paramref name="kind"/>. Unknown kinds get the goblin's.
        /// </summary>
        public RaiderStats RaiderStats(string kind)
        {
            var aura = kind == "shaman" ? ShamanAura : 0f;
            var flying = kind == "bat";
            switch (kind)
            {
                case "wolf":
                    return new RaiderStats(WolfHp, WolfArmor, WolfSpeed, WolfBounty, WolfLivesCost, ShamanWard, flying, FlyHeight, aura);
                case "brute":
                    return new RaiderStats(BruteHp, BruteArmor, BruteSpeed, BruteBounty, BruteLivesCost, ShamanWard, flying, FlyHeight, aura);
                case "bat":
                    return new RaiderStats(BatHp, BatArmor, BatSpeed, BatBounty, BatLivesCost, ShamanWard, flying, FlyHeight, aura);
                case "shaman":
                    return new RaiderStats(ShamanHp, ShamanArmor, ShamanSpeed, ShamanBounty, ShamanLivesCost, ShamanWard, flying, FlyHeight, aura);
                case "troll":
                    return new RaiderStats(TrollHp, TrollArmor, TrollSpeed, TrollBounty, TrollLivesCost, ShamanWard, flying, FlyHeight, aura);
                default:
                    return new RaiderStats(GoblinHp, GoblinArmor, GoblinSpeed, GoblinBounty, GoblinLivesCost, ShamanWard, flying, FlyHeight, aura);
            }
        }

        /// <summary>The hint for <paramref name="kind"/>, or null when it has none.</summary>
        public string HintFor(string kind)
        {
            foreach (var hint in RaiderHints)
            {
                if (hint.Kind == kind)
                    return hint.Text;
            }
            return null;
        }
    }
}
