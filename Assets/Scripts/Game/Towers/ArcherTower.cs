using UnityEngine;

namespace HoldTheFord.Game.Towers
{
    /// <summary>
    /// The archer tower: fast single-target shots at the raider furthest along its
    /// route within range, flyers included (design/game-brief.md, "Features": archer).
    /// Port of src/game/towers/archer_tower.gd.
    /// </summary>
    public sealed class ArcherTower : Tower
    {
        /// <inheritdoc />
        public override TowerKind Kind => TowerKind.Archer;

        private void Update()
        {
            var t = Context.Tuning;
            if (!Clock.Tick(Time.deltaTime))
                return;
            var target = TowerRules.PickFurthest(Context.Raiders, transform.position, t.ArcherRange);
            if (target == null)
                return;
            var arrow = new GameObject("Arrow").AddComponent<Arrow>();
            arrow.transform.SetParent(Context.Effects, false);
            arrow.Setup(target, t.ArcherDamage, t.ArrowSpeed, transform.position + new Vector3(0, 1.55f, 0), Context.Toon);
            Clock.Fired(t.ArcherInterval);
        }
    }
}
