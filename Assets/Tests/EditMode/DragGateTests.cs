using HoldTheFord.Game.CameraRig;
using NUnit.Framework;

namespace HoldTheFord.Tests
{
    /// <summary>DragGate: a right-click that cancels placement does not also pan the camera.</summary>
    public class DragGateTests
    {
        [Test]
        public void UnclaimedPress_DragsWhileHeld()
        {
            // Arrange
            var gate = new DragGate();

            // Act
            var pressed = gate.Step(pressedThisFrame: true, held: true, claimed: false);
            var held = gate.Step(pressedThisFrame: false, held: true, claimed: false);
            var released = gate.Step(pressedThisFrame: false, held: false, claimed: false);

            // Assert
            Assert.That(pressed, Is.True);
            Assert.That(held, Is.True);
            Assert.That(released, Is.False);
        }

        [Test]
        public void ClaimedPress_NeverDragsUntilReleased()
        {
            // Arrange: regression. The right-click that cancels placement used to
            // pan the camera as soon as the mouse moved with the button held.
            var gate = new DragGate();

            // Act
            var pressed = gate.Step(pressedThisFrame: true, held: true, claimed: true);
            var held = gate.Step(pressedThisFrame: false, held: true, claimed: false);

            // Assert
            Assert.That(pressed, Is.False);
            Assert.That(held, Is.False);
        }

        [Test]
        public void NextPressAfterAClaimedOne_DragsAgain()
        {
            // Arrange
            var gate = new DragGate();
            gate.Step(pressedThisFrame: true, held: true, claimed: true);
            gate.Step(pressedThisFrame: false, held: false, claimed: false);

            // Act
            var pressed = gate.Step(pressedThisFrame: true, held: true, claimed: false);

            // Assert
            Assert.That(pressed, Is.True);
        }
    }
}
