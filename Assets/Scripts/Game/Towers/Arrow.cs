using HoldTheFord.Game.Raiders;
using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// An arrow from an archer tower: follows its target and hits on arrival; if the
    /// target dies first it flies to where the target was and vanishes.
    /// Port of src/game/towers/arrow.gd.
    /// </summary>
    public sealed class Arrow : MonoBehaviour
    {
        private static readonly Color Shaft = new Color(0.5f, 0.36f, 0.2f);
        private static readonly Color Head = new Color(0.85f, 0.85f, 0.9f);
        private static readonly Vector3 AimLift = new Vector3(0, 0.45f, 0);

        private Raider _target;
        private float _damage;
        private float _speed;
        private Vector3 _aim;

        /// <summary>Launches from <paramref name="from"/> at <paramref name="target"/>, dealing <paramref name="damage"/>, at <paramref name="speed"/> m/s.</summary>
        public void Setup(Raider target, float damage, float speed, Vector3 from, Toon toon)
        {
            _target = target;
            _damage = damage;
            _speed = speed;
            _aim = target.Position + AimLift;
            transform.position = from;
            toon.Box(transform, "Shaft", new Vector3(0.035f, 0.035f, 0.5f), Shaft, Vector3.zero, false, outline: false);
            // The head leads: local +z faces the flight in Unity.
            toon.Box(transform, "Head", new Vector3(0.07f, 0.07f, 0.1f), Head, new Vector3(0, 0, 0.27f), false);
            Face();
        }

        private void Update()
        {
            var tracking = _target != null && _target.Alive;
            if (tracking)
                _aim = _target.Position + AimLift;
            var toAim = _aim - transform.position;
            var step = _speed * Time.deltaTime;
            if (toAim.magnitude <= step)
            {
                if (tracking)
                    _target.TakeDamage(_damage);
                Destroy(gameObject);
                return;
            }
            transform.position += toAim.normalized * step;
            Face();
        }

        private void Face()
        {
            var toAim = _aim - transform.position;
            if (toAim.magnitude > 0.05f)
                transform.rotation = Quaternion.LookRotation(toAim);
        }
    }
}
