namespace HoldTheFord.Game.CameraRig
{
    /// <summary>
    /// Decides whether a held mouse button drags the camera. A press that something
    /// else claimed (right-click cancelling tower placement) never becomes a drag,
    /// even if the mouse then moves with the button held; the next press does.
    /// Pure logic.
    /// </summary>
    public sealed class DragGate
    {
        /// <summary>True while the held button is dragging the camera.</summary>
        public bool Dragging { get; private set; }

        /// <summary>
        /// Feeds one frame: <paramref name="pressedThisFrame"/> and <paramref name="held"/>
        /// describe the drag buttons; <paramref name="claimed"/> is true when this
        /// frame's press was used by something else. Returns <see cref="Dragging"/>.
        /// </summary>
        public bool Step(bool pressedThisFrame, bool held, bool claimed)
        {
            if (!held)
                Dragging = false;
            else if (pressedThisFrame)
                Dragging = !claimed;
            return Dragging;
        }
    }
}
