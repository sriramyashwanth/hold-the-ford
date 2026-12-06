using HoldTheFord.Systems.Economy;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>
    /// GoldPurse: spending and earning gold (design/game-brief.md, "Core loop":
    /// place towers with gold, kills pay gold). Port of tests/unit/economy/gold_purse_test.gd.
    /// </summary>
    public class GoldPurseTests
    {
        private const int StartGold = 100;
        private const int ArcherCost = 50;

        [Test]
        public void SpendAffordableCost_DeductsGold()
        {
            // Arrange
            var purse = new GoldPurse(StartGold);

            // Act
            var spent = purse.Spend(ArcherCost);

            // Assert
            Assert.That(spent, Is.True);
            Assert.That(purse.Current, Is.EqualTo(50));
        }

        [Test]
        public void SpendUnaffordableCost_KeepsGold()
        {
            // Arrange
            var purse = new GoldPurse(40);

            // Act
            var spent = purse.Spend(ArcherCost);

            // Assert
            Assert.That(spent, Is.False);
            Assert.That(purse.Current, Is.EqualTo(40));
        }

        [Test]
        public void SpendExactBalance_LeavesZero()
        {
            // Arrange
            var purse = new GoldPurse(ArcherCost);

            // Act
            var spent = purse.Spend(ArcherCost);

            // Assert
            Assert.That(spent, Is.True);
            Assert.That(purse.Current, Is.EqualTo(0));
        }

        [Test]
        public void Earn_AddsGoldAndRaisesNewTotal()
        {
            // Arrange
            var purse = new GoldPurse(StartGold);
            var reported = -1;
            purse.OnGoldChanged += total => reported = total;

            // Act
            purse.Earn(7);

            // Assert
            Assert.That(purse.Current, Is.EqualTo(107));
            Assert.That(reported, Is.EqualTo(107));
        }

        [Test]
        public void EarnNonPositiveAmount_IsIgnored()
        {
            // Arrange
            var purse = new GoldPurse(StartGold);

            // Act
            purse.Earn(0);
            purse.Earn(-5);

            // Assert
            Assert.That(purse.Current, Is.EqualTo(StartGold));
        }
    }
}
