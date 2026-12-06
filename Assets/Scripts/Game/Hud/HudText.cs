using HoldTheFord.Game.Towers;

namespace HoldTheFord.Game.Hud
{
    /// <summary>
    /// The HUD's wording, as in src/ui/hud.gd and src/game/main.gd, and when a tower
    /// button can be pressed. Pure logic.
    /// </summary>
    public static class HudText
    {
        /// <summary>The gold readout.</summary>
        public static string Gold(int gold) => $"Gold  {gold}";

        /// <summary>The lives readout.</summary>
        public static string Lives(int lives) => $"Lives  {lives}";

        /// <summary>The wave readout: <paramref name="current"/> of <paramref name="total"/>.</summary>
        public static string Wave(int current, int total) => $"Wave  {current} / {total}";

        /// <summary>The start-wave button.</summary>
        public const string StartWave = "Start wave  [Space]";

        /// <summary>The restart button on the end panel.</summary>
        public const string PlayAgain = "Play again";

        /// <summary>The first message of a game.</summary>
        public const string Opening = "Place an archer by the ford, then start the wave";

        /// <summary>Shown when a tower is chosen without the gold for it.</summary>
        public const string NotEnoughGold = "Not enough gold";

        /// <summary>A tower button: its key, its name and its cost.</summary>
        public static string TowerButton(TowerKind kind, int cost) => kind switch
        {
            TowerKind.Stone => $"[2] Stone-thrower  {cost}g",
            TowerKind.Frost => $"[3] Frost shrine  {cost}g",
            _ => $"[1] Archer  {cost}g",
        };

        /// <summary>The price shown above the placement ghost.</summary>
        public static string Price(int cost) => $"{cost}g";

        /// <summary>True when a tower button can be pressed: the game is on and the tower is affordable.</summary>
        public static bool TowerEnabled(int gold, int cost, bool gameOver) => !gameOver && gold >= cost;

        /// <summary>The end panel's title.</summary>
        public static string EndTitle(bool won) => won ? "Victory!" : "Defeat";
    }
}
