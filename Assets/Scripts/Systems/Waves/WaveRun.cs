using System.Collections.Generic;

namespace HoldTheFord.Systems.Waves
{
    /// <summary>
    /// The clock of a wave in progress: hands out each scheduled spawn when its
    /// time comes. Port of the spawn loop in src/game/main.gd. Pure logic.
    /// </summary>
    public sealed class WaveRun
    {
        private readonly Queue<Spawn> _pending = new Queue<Spawn>();

        /// <summary>Seconds since the wave started.</summary>
        public float Time { get; private set; }

        /// <summary>True once every scheduled raider has been handed out.</summary>
        public bool AllSpawned => _pending.Count == 0;

        /// <summary>Starts a wave from <paramref name="schedule"/>, in time order (see <see cref="WavePlan.Schedule"/>).</summary>
        public void Start(IEnumerable<Spawn> schedule)
        {
            _pending.Clear();
            foreach (var spawn in schedule)
                _pending.Enqueue(spawn);
            Time = 0f;
        }

        /// <summary>
        /// Advances the clock by <paramref name="delta"/> seconds and returns the kinds
        /// due by now, in order; several can fall due in one long tick.
        /// </summary>
        public List<string> Tick(float delta)
        {
            Time += delta;
            var due = new List<string>();
            while (_pending.Count > 0 && _pending.Peek().Time <= Time)
                due.Add(_pending.Dequeue().Kind);
            return due;
        }
    }
}
