using System.Collections.Generic;
using HoldTheFord.Game.Raiders;
using HoldTheFord.Game.Visual;
using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// A thrown stone: arcs to a fixed spot, then every ground raider within the blast
    /// takes full damage, ignoring armour. It lands where its target was when thrown,
    /// so a fast raider can outrun it. Port of src/game/towers/stone.gd.
    /// </summary>
    public sealed class Stone : MonoBehaviour
    {
        private static readonly Color Rock = new Color(0.52f, 0.5f, 0.48f);
        private static readonly Color Dust = new Color(0.85f, 0.75f, 0.55f, 0.55f);

        private Vector3 _from;
        private Vector3 _to;
        private float _flight;
        private float _damage;
        private float _radius;
        private IReadOnlyList<Raider> _raiders;
        private Toon _toon;
        private Transform _rock;
        private float _t;

        /// <summary>
        /// Throws from <paramref name="from"/> to the ground under <paramref name="to"/>,
        /// <paramref name="flight"/> seconds in the air; the blast deals
        /// <paramref name="damage"/> within <paramref name="radius"/> metres.
        /// </summary>
        public void Setup(Vector3 from, Vector3 to, float flight, float damage, float radius,
            IReadOnlyList<Raider> raiders, Toon toon)
        {
            _from = from;
            _to = new Vector3(to.x, 0.05f, to.z);
            _flight = Mathf.Max(flight, 0.05f);
            _damage = damage;
            _radius = radius;
            _raiders = raiders;
            _toon = toon;
            _rock = toon.Part(transform, "Rock", toon.Sphere, Rock, Vector3.zero, Vector3.one * 0.34f).transform;
            transform.position = from;
        }

        private void Update()
        {
            _t += Time.deltaTime / _flight;
            if (_t >= 1f)
            {
                Land();
                return;
            }
            transform.position = TowerRules.StoneAt(_from, _to, _t);
            _rock.Rotate(Time.deltaTime * 8f * Mathf.Rad2Deg, 0, 0, Space.Self);
        }

        private void Land()
        {
            enabled = false;
            foreach (var raider in TowerRules.AllInRange(_raiders, _to, _radius, includeAir: false))
                raider.TakeDamage(_damage, ignoresArmor: true);
            _rock.gameObject.SetActive(false);
            transform.position = _to;
            // A dust ring the size of the blast, fading out.
            GhostFade.Spawn(transform, _toon, _toon.Frustum(_radius, _radius, 0.05f, 32), Dust, Vector3.zero,
                new Vector3(0.3f, 1f, 0.3f), Vector3.one, 0.18f, 0.45f, destroyRoot: gameObject);
        }
    }
}
