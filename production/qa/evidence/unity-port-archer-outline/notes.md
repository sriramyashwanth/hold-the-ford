# Archer base outline: Godot vs Unity

Checked 2026-12-07 on the `unity-port` branch. Result: no difference found, no change made.

## Picture

`01-archer-godot-left-unity-right.png` is the same 250 x 250 area of two wave-10
frames, shown at 2x: Godot on the left, Unity on the right. Both games used the same demo
tower layout and camera.

- Godot: `production/qa/evidence/bats-shaman-troll/wave-10-12.png`
- Unity: `production/qa/evidence/unity-port-crystal/01-wave-10-crystal.png`
- Area: x 640-890, y 240-490

## Measurements

A dark pixel is one whose R+G+B is under 120.

| Area | Godot | Unity |
|---|---|---|
| Archer stone base in the wave-10 frames (x 725-775, y 318-348) | 39 | 38 |
| Base area of `unity-port-outlines/03-crops-godot-top-unity-bottom.png` (x 700-880, rows 150-270 of each half) | 693 | 684 |

The model matches too: Unity's `TowerModels.BuildArcher` uses the same shapes and
sizes as Godot's `archer_tower.gd` `build_model`.

## Not measured

The earlier note said the base outline was "slightly fainter". It most likely dates from
before two outline fixes: smoothing the cylinder normals, and scaling the outline width
with the tower. No before-and-after measurement was taken, so that is an inference.
