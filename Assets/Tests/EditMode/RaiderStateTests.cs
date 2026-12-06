using HoldTheFord.Data;
using HoldTheFord.Game.Raiders;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// RaiderState: a raider's hit points, movement, chill, ward, death and leak
    /// (src/game/raiders/raider.gd).
    /// </summary>
    public class RaiderStateTests
    {
        private const float Tolerance = 0.0001f;
        private const float Route = 10f;

        // A goblin-like raider: 30 hp, no armour, 1 m/s, half damage when warded.
        private static RaiderStats Goblin(int armor = 0) =>
            new RaiderStats(30, armor, 1f, 7, 1, 0.5f, false, 1.6f, 0f);

        [Test]
        public void HpMultiplier_ScalesAndRoundsHalfAwayFromZero()
        {
            // Arrange: 30 * 1.05 = 31.5, which Godot's roundf takes to 32.
            // Act
            var state = new RaiderState(Goblin(), 1.05, Route);

            // Assert
            Assert.That(state.MaxHp, Is.EqualTo(32f));
            Assert.That(state.Hp, Is.EqualTo(32f));
        }

        [Test]
        public void HalfwayHpFromThePlan_RoundsUpAsInGodot()
        {
            // Arrange: pins Godot's result. Hp growth 0.05, wave 2: 30 * 1.05 = 31.5,
            // which Godot (64-bit floats) rounds to 32. Strict 32-bit maths gives
            // 31.4999986 and 31, but the old float version was NOT seen failing this
            // test in the editor: its runtime evidently kept the intermediate at
            // higher precision. So this is a pin, not a proven regression test; the
            // multiplier is double so the result does not hang on that.
            var plan = new HoldTheFord.Systems.Waves.WavePlan(new HoldTheFord.Systems.Waves.WaveGroup[0], 0.05f, 0, 0);

            // Act
            var state = new RaiderState(Goblin(), plan.HpMultiplier(2), Route);

            // Assert
            Assert.That(state.MaxHp, Is.EqualTo(32f));
        }

        [Test]
        public void Advance_MovesAtSpeedTimesWading()
        {
            // Arrange
            var state = new RaiderState(Goblin(), 1f, Route);

            // Act
            state.Advance(2f, 1f);
            state.Advance(2f, 0.55f);

            // Assert
            Assert.That(state.Progress, Is.EqualTo(3.1f).Within(Tolerance));
        }

        [Test]
        public void Chill_SlowsTheAdvance()
        {
            // Arrange
            var state = new RaiderState(Goblin(), 1f, Route);
            state.ApplyChill(0.5f, 5f);

            // Act
            state.Advance(2f, 1f);

            // Assert
            Assert.That(state.Progress, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(state.Chilled, Is.True);
        }

        [Test]
        public void ReachingTheEnd_LeaksOnce()
        {
            // Arrange
            var state = new RaiderState(Goblin(), 1f, Route);

            // Act
            var first = state.Advance(Route + 1f, 1f);
            var second = state.Advance(1f, 1f);

            // Assert
            Assert.That(first, Is.True);
            Assert.That(second, Is.False);
            Assert.That(state.Leaked, Is.True);
            Assert.That(state.Alive, Is.False);
            Assert.That(state.ProgressRatio, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void KillingHit_ReturnsTrueOnce()
        {
            // Arrange
            var state = new RaiderState(Goblin(), 1f, Route);

            // Act
            var wounded = state.TakeDamage(20f, false);
            var killed = state.TakeDamage(20f, false);
            var again = state.TakeDamage(20f, false);

            // Assert
            Assert.That(wounded, Is.False);
            Assert.That(killed, Is.True);
            Assert.That(again, Is.False);
            Assert.That(state.Alive, Is.False);
        }

        [Test]
        public void WardedArmouredHit_UsesTheCombatRules()
        {
            // Arrange: arrow 9 on armour 6 inside a ward: 9 * 0.5 = 4.5, floored at 1.125.
            var state = new RaiderState(Goblin(armor: 6), 1f, Route) { Warded = true };

            // Act
            state.TakeDamage(9f, false);

            // Assert
            Assert.That(state.Hp, Is.EqualTo(30f - 1.125f).Within(Tolerance));
        }

        [Test]
        public void DeadRaider_IsNotMovedOrChilled()
        {
            // Arrange
            var state = new RaiderState(Goblin(), 1f, Route);
            state.TakeDamage(100f, true);

            // Act
            var leaked = state.Advance(Route * 2f, 1f);
            state.ApplyChill(0.5f, 5f);

            // Assert
            Assert.That(leaked, Is.False);
            Assert.That(state.Progress, Is.EqualTo(0f));
            Assert.That(state.Chilled, Is.False);
        }
    }
}
