# Player anatomy

The source for the head, hand and clothing surfaces is the
[MakeHuman hm08 base mesh](https://github.com/makehumancommunity/makehuman/blob/master/makehuman/data/3dobjs/base.obj)
and its [macrodetail targets](https://github.com/makehumancommunity/makehuman/tree/master/makehuman/data/targets/macrodetails).
The source files explicitly dedicate these assets to
[CC0](https://creativecommons.org/publicdomain/zero/1.0/) in September 2020.
Credits include Manuel Bastioni, Data Collection AB, Joel Palmius and Jonas Hauquier.
The game uses no MakeHuman code.

## Inputs

- `anatomy.npz` contains the cropped heads, eye centers and limb sections from the
  adult `african-male-young`, `asian-male-young` and `caucasian-male-young`
  morphs. The current bake uses the hands and heads, with eye centers aligned to
  the helmet.
- `athletic_fit.npz` contains the `helper-tights` clothing surface in source
  coordinates. To reproduce it, add the `caucasian-male-young` offsets to the
  base vertices, then apply 70% of `universal-male-young-maxmuscle-averageweight`
  and 30% of `universal-male-young-maxmuscle-maxweight`. Collect the quads
  from both occurrences of `helper-tights` in the OBJ, keeping the original
  winding and remapping the used vertices to consecutive indices.

## Bake and validate

From the repository root, run the following with Blender 4.3 and Python 3.10+.

```sh
blender -b --python-exit-code 1 --python tools/athletes.py
python3 checks/project.py
```

`athletic_fit.py` fits the connected garment to the rig in yards. The arm bind
angle is 0.72 radians from vertical. Match this angle, the joint centers and
the bone order to `DressBody` in `RealisticPlayers.cs`. The bone order is
hips, chest, left thigh, shin, upper arm, forearm and then the same four
right-side bones. Contrasting panels share interpolated positions and weights
along their edges. The number meshes follow the center of the jersey.

`Athletes.bytes` uses the QB03 header. Each body vertex has four byte indices
and four byte weights stored after the piece's occlusion array. Weights sum to
255. Other parts use rigid local coordinates. Geometry and weights are shared
across each team. The player-specific jersey numbers use separate meshes.

`FaceDetail.png` is a linear tint map. The face uses a planar projection in
helmet space. Match the projection dimensions in `Gridiron.shader` to the
helmet scale and tint map in `athletes.py`.
