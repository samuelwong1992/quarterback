# Summit 54

The portable Unity assets are mirrored in Quarterback/Assets/Summit54.
Drive builds the prefab on editor load and uses it for live and recorded players.
If the prefab is missing, the original player remains visible.
The editor menu in [Unity.md](Unity.md) can regenerate the prefab.

Run `bash tools/benchmark/rebuild.sh /path/to/new/output` from the repository
root. The script uses Blender 4.3, Inkscape, curl, sha256sum and network access.
The source files are verified against the downloaded versions used for the
benchmark. See [CREDITS.txt](CREDITS.txt) for licensing and attribution.

## Position review

The build appends 22 role actions to the seven movement loops and saves
`Positions.blend` with markers for every role action. Run these commands
after the build with `out` set to the absolute output directory.

```sh
blender -b "$out/Positions.blend" --python-exit-code 1 -P tools/benchmark/action_review.py
bash tools/benchmark/action_reel.sh "$out"
```

The review uses a separate ball and a second rig for pass protection.
The Unity driver chooses the action and performs additional contact corrections.

## Review

- Open `Summit54.blend` to inspect the editable rig and field. All maps
  are packed. Frames 1–49 form a two-second loop at 24 fps, with 49 matching 1.
  The three cameras are Full player, Pads and helmet, and QB view.
- The Unity folder is a portable sample. Follow [Unity.md](Unity.md) to
  create the prefab in a separate project.
- The stills use Cycles. Their lighting and material response will differ
  in URP, which needs an in-engine visual and performance review.
- The validation scripts check planted foot positions, relative helmet
  placement, loop closure, packed files and the dimensions and animation
  of a freshly imported FBX.

## Optional preview movie

From this directory, set `out` to the absolute output directory and run

```sh
blender -b "$out/Summit54.blend" --python-exit-code 1 --python loop.py
ffmpeg -framerate 12 -pattern_type glob -i "$out/Frames/pose-*.png" \
  -vf 'hqdn3d=3:2:3:2,loop=loop=2:size=24:start=0' \
  -c:v libx264 -pix_fmt yuv420p -crf 17 -movflags +faststart "$out/Read.mp4"
```

This renders every other frame at half resolution and repeats the movement
three times. Use the scene for the full frame rate.


## Movement review

Use `drills.py` in place of `loop.py` to render one frame per pose at 24 fps.
The run occupies frames 51–65, right and left cuts 67–81 and 83–97,
right and left shuffles 99–115 and 117–133, and backpedal 135–151.
Each final frame matches its first. Positive Blender X is the player's left.
The game supplies yaw and travel through the existing defender transform.
Run `bash tools/benchmark/reel.sh /path/to/output` after rendering the drills to assemble the comparison movie with FFmpeg.

## Moving pursuit drill

Run `bash tools/benchmark/pursuit.sh /path/to/output` after building the rig.
This creates a separate Pursuit.blend, reloads it to check six planted-foot
windows and subsequent releases, and renders a full-speed and half-speed reel.
The drill uses a scripted path in Blender, with the practice driver's contact
timing, steering acceleration and stride lengths. It does not capture Unity.
Unity evaluates the defense's live path and applies corrections in LateUpdate.
Test the generated prefab in practice mode on the target device before rollout.

## Braking and change of direction

Run `bash tools/benchmark/pursuit.sh /path/to/output --redirect` to build
Redirect.blend and Redirect.mp4. Frames 40–96 show a 112-degree cut after
the initial pursuit. The animation uses shorter steps, a lower pelvis under
braking, and an upper-body turn towards the new heading. The rig correction
restores both ankle targets after moving the hips. The path is scripted for
review. The game derives the correction from changes in speed and facing.

The verification script checks the full 96 frames, including the approach,
and measures ankle motion during 13 support windows. It also checks the
change of heading, reduction in speed, hip drop and subsequent foot lifts.
The ankle check allows sole rotation during a pivot.
