// PROTOTYPE - NOT FOR PRODUCTION
// Question: does placing three kinds of tower against a mix of raiders make 10 waves of real decisions?
// Date: 2026-11-20
// Every tuning value lives here, each with value, min, max and step. The game reads them live
// through tune.<name> (index.html); the tweak panel, an add-on, writes them back here.
// Distances are in ground units (the map is 1600 x 1150), times in seconds, money in gold.
window.CONFIG = {
  seed: 1, // every gameplay random call reads rng(), seeded from this (or ?seed= in the address)
  volume: { value: 0.5, min: 0, max: 1, step: 0.05 },

  // ---- Economy ----
  start_gold:        { value: 100, min: 0, max: 1000, step: 10 },   // gold at the start
  lives:             { value: 20, min: 1, max: 100, step: 1 },      // leaks allowed
  upgrade2_mult:     { value: 0.9, min: 0.2, max: 3, step: 0.05 },  // level 2 price, x tower cost
  upgrade3_mult:     { value: 1.4, min: 0.2, max: 4, step: 0.05 },  // level 3 price, x tower cost
  sell_refund:       { value: 0.7, min: 0, max: 1, step: 0.05 },    // share of gold spent returned
  wave_bonus_base:   { value: 40, min: 0, max: 300, step: 5 },      // gold for clearing a wave
  wave_bonus_per:    { value: 5, min: 0, max: 50, step: 1 },        // + this x wave number
  break_time:        { value: 15, min: 3, max: 60, step: 1 },       // seconds between waves
  early_bonus_per_s: { value: 2, min: 0, max: 10, step: 0.5 },      // gold per second skipped
  coin_flight:       { value: 0.6, min: 0.1, max: 2, step: 0.05 },  // seconds a coin flies to the counter

  // ---- Archer: fast, single target, hits flyers ----
  archer_cost:        { value: 50, min: 10, max: 300, step: 5 },
  archer_range:       { value: 150, min: 50, max: 400, step: 5 },
  archer_range_up:    { value: 15, min: 0, max: 100, step: 5 },     // per level
  archer_interval:    { value: 0.6, min: 0.1, max: 3, step: 0.02 }, // seconds between shots
  archer_interval_up: { value: 0.08, min: 0, max: 0.4, step: 0.01 },// faster per level
  archer_damage:      { value: 9, min: 1, max: 100, step: 1 },
  archer_damage_up:   { value: 5, min: 0, max: 50, step: 1 },
  arrow_speed:        { value: 650, min: 100, max: 2000, step: 10 },// ground units / s
  arrow_hit_radius:   { value: 16, min: 2, max: 60, step: 1 },      // a raider this far from where the arrow lands is missed

  // ---- Stone-thrower: slow splash, ignores armour, ground only ----
  stone_cost:        { value: 80, min: 10, max: 400, step: 5 },
  stone_range:       { value: 170, min: 50, max: 400, step: 5 },
  stone_range_up:    { value: 10, min: 0, max: 100, step: 5 },
  stone_interval:    { value: 2.4, min: 0.3, max: 6, step: 0.05 },
  stone_interval_up: { value: 0.2, min: 0, max: 1, step: 0.05 },
  stone_damage:      { value: 26, min: 1, max: 300, step: 1 },
  stone_damage_up:   { value: 14, min: 0, max: 100, step: 1 },
  stone_splash:      { value: 55, min: 10, max: 200, step: 5 },     // blast radius
  stone_splash_up:   { value: 10, min: 0, max: 60, step: 5 },
  stone_flight:      { value: 0.9, min: 0.2, max: 3, step: 0.05 },  // seconds in the air: fast raiders outrun it

  // ---- Frost Shrine: pulses slow (and freeze the ford when it reaches it) ----
  frost_cost:        { value: 75, min: 10, max: 400, step: 5 },
  frost_range:       { value: 115, min: 40, max: 400, step: 5 },
  frost_range_up:    { value: 15, min: 0, max: 100, step: 5 },
  frost_interval:    { value: 2.5, min: 0.3, max: 8, step: 0.1 },
  frost_interval_up: { value: 0.2, min: 0, max: 1, step: 0.05 },
  frost_damage:      { value: 3, min: 0, max: 100, step: 1 },
  frost_damage_up:   { value: 3, min: 0, max: 50, step: 1 },
  frost_slow:        { value: 0.5, min: 0.05, max: 1, step: 0.05 }, // speed multiplier while chilled
  frost_slow_up:     { value: 0.07, min: 0, max: 0.4, step: 0.01 }, // stronger per level
  frost_slow_time:   { value: 2.0, min: 0.2, max: 8, step: 0.1 },
  freeze_time:       { value: 3.5, min: 0, max: 10, step: 0.5 },    // seconds the ford stays frozen

  // ---- The ford ----
  ford_slow:         { value: 0.55, min: 0.1, max: 1, step: 0.05 }, // wading speed multiplier
  ford_frozen_slow:  { value: 0.25, min: 0.05, max: 1, step: 0.05 },// stuck in ice

  // ---- Raiders (hp grows each wave by wave_hp_growth) ----
  wave_hp_growth: { value: 0.07, min: 0, max: 0.5, step: 0.01 },
  goblin_hp: { value: 30, min: 1, max: 500, step: 1 },  goblin_speed: { value: 55, min: 5, max: 300, step: 1 },
  goblin_armor: { value: 0, min: 0, max: 50, step: 1 }, goblin_bounty: { value: 7, min: 0, max: 100, step: 1 },
  goblin_lives: { value: 1, min: 0, max: 20, step: 1 },
  wolf_hp: { value: 28, min: 1, max: 500, step: 1 },    wolf_speed: { value: 115, min: 5, max: 300, step: 1 },
  wolf_armor: { value: 0, min: 0, max: 50, step: 1 },   wolf_bounty: { value: 8, min: 0, max: 100, step: 1 },
  wolf_lives: { value: 1, min: 0, max: 20, step: 1 },
  brute_hp: { value: 120, min: 1, max: 2000, step: 5 }, brute_speed: { value: 36, min: 5, max: 300, step: 1 },
  brute_armor: { value: 6, min: 0, max: 50, step: 1 },  brute_bounty: { value: 15, min: 0, max: 200, step: 1 },
  brute_lives: { value: 1, min: 0, max: 20, step: 1 },
  bat_hp: { value: 36, min: 1, max: 500, step: 1 },     bat_speed: { value: 68, min: 5, max: 300, step: 1 },
  bat_armor: { value: 0, min: 0, max: 50, step: 1 },    bat_bounty: { value: 9, min: 0, max: 100, step: 1 },
  bat_lives: { value: 1, min: 0, max: 20, step: 1 },
  shaman_hp: { value: 80, min: 1, max: 1000, step: 5 }, shaman_speed: { value: 42, min: 5, max: 300, step: 1 },
  shaman_armor: { value: 2, min: 0, max: 50, step: 1 }, shaman_bounty: { value: 18, min: 0, max: 200, step: 1 },
  shaman_lives: { value: 1, min: 0, max: 20, step: 1 },
  shaman_ward: { value: 0.5, min: 0, max: 1, step: 0.05 },  // damage taken by raiders inside his ward
  shaman_aura: { value: 85, min: 10, max: 300, step: 5 },   // ward radius
  troll_hp: { value: 1500, min: 50, max: 10000, step: 50 }, troll_speed: { value: 26, min: 5, max: 200, step: 1 },
  troll_armor: { value: 5, min: 0, max: 50, step: 1 },  troll_bounty: { value: 150, min: 0, max: 1000, step: 5 },
  troll_lives: { value: 5, min: 0, max: 20, step: 1 },

  // ---- Camera ----
  zoom_min:  { value: 0.8, min: 0.5, max: 1, step: 0.05 },
  zoom_max:  { value: 1.7, min: 1, max: 3, step: 0.05 },
  pan_speed: { value: 600, min: 100, max: 2000, step: 50 }, // screen px / s with the keys
};

// The ten waves, in order. Each group: kind, count n, gap seconds between spawns, wait seconds
// before the group starts. Kinds: goblin, wolf, brute, bat, shaman, troll.
window.WAVES = [
  [{ k: 'goblin', n: 5, gap: 1.5 }],
  [{ k: 'goblin', n: 6, gap: 1.3 }, { k: 'brute', n: 1, gap: 1, wait: 2 }],
  [{ k: 'goblin', n: 6, gap: 1.1 }, { k: 'wolf', n: 4, gap: 0.9, wait: 2 }],
  [{ k: 'wolf', n: 5, gap: 0.8 }, { k: 'brute', n: 2, gap: 2.5, wait: 1.5 }, { k: 'goblin', n: 6, gap: 0.9, wait: 1 }],
  [{ k: 'goblin', n: 10, gap: 0.8 }, { k: 'brute', n: 3, gap: 2, wait: 1 }, { k: 'wolf', n: 5, gap: 0.7, wait: 1.5 }],
  [{ k: 'bat', n: 5, gap: 1.2 }, { k: 'goblin', n: 8, gap: 0.8, wait: 1 }, { k: 'wolf', n: 4, gap: 0.7, wait: 1 }],
  [{ k: 'brute', n: 4, gap: 1.8 }, { k: 'wolf', n: 8, gap: 0.6, wait: 1 }, { k: 'bat', n: 6, gap: 1, wait: 1 }],
  [{ k: 'goblin', n: 6, gap: 0.7 }, { k: 'shaman', n: 1, gap: 1 }, { k: 'goblin', n: 6, gap: 0.7 },
   { k: 'brute', n: 3, gap: 1.6, wait: 1 }, { k: 'bat', n: 6, gap: 0.9, wait: 1.5 }],
  [{ k: 'wolf', n: 10, gap: 0.5 }, { k: 'shaman', n: 1, gap: 1, wait: 1 }, { k: 'brute', n: 5, gap: 1.4 },
   { k: 'bat', n: 8, gap: 0.8, wait: 1 }, { k: 'shaman', n: 1, gap: 1 }],
  [{ k: 'goblin', n: 12, gap: 0.5 }, { k: 'shaman', n: 2, gap: 2 }, { k: 'brute', n: 6, gap: 1.2 },
   { k: 'wolf', n: 8, gap: 0.5, wait: 1 }, { k: 'bat', n: 6, gap: 0.7 }, { k: 'troll', n: 1, gap: 1, wait: 3 }],
];
