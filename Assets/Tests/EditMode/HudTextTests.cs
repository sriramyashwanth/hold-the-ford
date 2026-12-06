using HoldTheFord.Game.Hud;
using HoldTheFord.Game.Towers;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>HudText: the HUD's wording matches the Godot HUD, and when tower buttons are live (src/ui/hud.gd).</summary>
    public class HudTextTests
    {
        [Test]
        public void Readouts_MatchTheGodotHud()
        {
            // Arrange / Act
            var gold = HudText.Gold(102);
            var lives = HudText.Lives(18);
            var wave = HudText.Wave(10, 10);

            // Assert
            Assert.That(gold, Is.EqualTo("Gold  102"));
            Assert.That(lives, Is.EqualTo("Lives  18"));
            Assert.That(wave, Is.EqualTo("Wave  10 / 10"));
        }

        [Test]
        public void TowerButtons_ShowKeyNameAndCost()
        {
            // Arrange / Act
            var archer = HudText.TowerButton(TowerKind.Archer, 50);
            var stone = HudText.TowerButton(TowerKind.Stone, 80);
            var frost = HudText.TowerButton(TowerKind.Frost, 75);

            // Assert
            Assert.That(archer, Is.EqualTo("[1] Archer  50g"));
            Assert.That(stone, Is.EqualTo("[2] Stone-thrower  80g"));
            Assert.That(frost, Is.EqualTo("[3] Frost shrine  75g"));
        }

        [Test]
        public void TowerEnabled_NeedsTheExactCostOrMore()
        {
            // Arrange
            const int cost = 50;

            // Act
            var exact = HudText.TowerEnabled(50, cost, gameOver: false);
            var short1 = HudText.TowerEnabled(49, cost, gameOver: false);

            // Assert
            Assert.That(exact, Is.True);
            Assert.That(short1, Is.False);
        }

        [Test]
        public void TowerEnabled_GameOver_IsAlwaysOff()
        {
            // Arrange / Act
            var enabled = HudText.TowerEnabled(1000, 50, gameOver: true);

            // Assert
            Assert.That(enabled, Is.False);
        }

        [Test]
        public void EndTitle_SaysWhoWon()
        {
            // Arrange / Act / Assert
            Assert.That(HudText.EndTitle(true), Is.EqualTo("Victory!"));
            Assert.That(HudText.EndTitle(false), Is.EqualTo("Defeat"));
        }
    }
}
