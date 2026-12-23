# Summit football players for Unity 6 URP

## Import

Copy Assets/Summit54 into the project's Assets folder. Use **Tools → Quarterback → Create Summit 54 Preview**. This command imports the FBX using its T-pose, maps 22 Humanoid joints, generates the materials and Animator Controller, then builds and validates three prefabs. It replaces generated prefabs and preserves existing materials. If upgrading an early preview, use a clean copy of the kit or back up any edited prefabs before regenerating.

| Prefab under Assets/Summit54 | Position | Jersey | Relative width, height, depth |
| --- | --- | --- | --- |
| Resources/Summit54.prefab | Linebacker | Hayes 54 | 1, 1, 1 |
| Receiver.prefab | Receiver | Banks 81 | 0.92, 0.98, 0.92 |
| Lineman.prefab | Lineman | Reed 71 | 1.12, 1.025, 1.10 |

The variants share the skinned meshes, fitted helmet and cage, uniform, cleats and avatar. Body differences use whole-model scale and distinct jersey textures. The helmet is rigidly weighted to Head. Equipment is combined into the meshes. There are no independent equipment sockets, facial controls or finger joints.

## Motion library

Drag a prefab into a lit URP scene. The default Read state shifts weight and scans the field. All three share 29 in-place Humanoid clips. Call Animator.Play with these state names or retarget the clips. The game supplies travel and heading. The FBX contains no football prop.

| Role | States | Timing |
| --- | --- | --- |
| Movement | Read, Run, CutLeft, CutRight, Left, Right, Back | Loop by distance. Left and Right are lateral shuffles. |
| Receiver | Set, Release, BreakLeft, BreakRight | Blend the launch into the route and center the break on the plant. |
| Receiving | Catch, HighCatch, LowCatch, Traffic | Meet the ball at normalized time 0.5 and blend the tuck into Carry. |
| Secondary | FlipLeft, FlipRight, Pick, Swat | Hip turn, two-hand interception or one-arm deflection. |
| Pass protection | Protect, Anchor | Match the opponent's rush phase. |
| Pass rush | Bull, Swim, Rip | Pair Bull with Anchor. Pair Swim and Rip with Protect. |
| Quarterback | Drop, Pass | Release on frame 15 of 24, normalized time 0.625. |
| Runner | Carry, JukeLeft, JukeRight | Carry loops with the stride. Jukes load the outside leg. |

The motion is authored with joint rotations and two-bone solves. No motion-capture data is included.

## Quarterback integration

The full project includes a first-import initializer. Open Assets/Scenes/SampleScene.unity. Quick Play and team games animate 13 visible players, including a center and a pass rusher. The live camera occupies the quarterback position. In Live It, select a receiver or running back to watch the quarterback. The replay renders the 21 non-viewer tracks, including all nine line tracks. Backfield alignments determine the running back role. Replay tracking supplies positions and timing, so catch type, arm targets and rush techniques are inferred.

The integrated driver samples a Mecanim PlayableGraph per actor. It uses one set of movement inputs, a role action and a dedicated ball-carry input. Contact correction follows sampling. Coverage, outcomes and play clocks stay with the simulation. The original procedural player remains available if the generated prefab is missing. The separate portable kit includes the model, editor importer and clips. The game-specific playback code and shader are in the full project.

### In-engine checks

1. Run Tools → Quarterback → Validate Summit players after import. Look for all three prefabs and 29 motion states.
2. Run a slant and a deep route in Quick Play. Compare a lob with a short bullet. Check the ball at contact, while tucking and during a sidestep.
3. Watch a line pair through three exchanges. Check hand contact, feet and helmet clearance. Test an interception and a deflection.
4. In Live It, change perspective and scrub back through the same throw. Check the quarterback's release and ball position at the same timestamps.
5. Confirm that team uniforms and numbers remain legible from both sides.

## Quality and verification

One skinned mesh at a time uses seven material slots, up to four weights per vertex, and a shared 22-bone rig. The reimported FBX measured 28,669 triangles near and 12,589 at distance. LODGroup switches at 28 percent relative screen height and culls below 1.2 percent, subject to Unity LOD bias. The importer sets iPhone ASTC 6×6 with mipmaps, 2K maximum jerseys and 1K maximum other textures. On a real iPhone, check LOD transitions, shoulder and knee deformation, draw calls, memory and sustained frame time at full player count.

Blender 4.3 reimport checks covered the T-pose, skinning, helmet attachment, clip loops and geometry. Unity and device tests remain pending. **Tools → Quarterback → Validate Summit players** checks the generated prefabs, avatar, 29 Humanoid clips, jerseys and LOD budgets. The preview images use Blender lighting.

## Commercial use

Retain CREDITS.txt and show attribution in shipped games. An example follows.

American Football Player by Stuffed Dog Digital, adapted meshes, uniforms, rig and motion. [Original model](https://sketchfab.com/3d-models/american-football-player-10bf41a1c05a4c9cb74676b7dd8cb18e) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

## Asset review

- [Bubba the Handyman](https://assetstore.unity.com/packages/3d/characters/humanoids/humans/bubba-the-handyman-388822) lists a modular Humanoid rig, four LODs and facial blendshapes. Its work clothes would need replacement and the equipment would need fitting.
- [Winston](https://assetstore.unity.com/packages/3d/characters/humanoids/winston-iclone-character-50694) lists a 33K-triangle Mecanim character with multiple texture sets. It would also require a football uniform and pads. Both Unity listings use the Standard Unity Asset Store EULA. Neither package is included.
- [Mint's CC0 American Football Helmet](https://mint.gg/free-3d-models/american-football-helmet) lists 19,966 triangles. The existing fitted helmet was retained and simplified for both LODs.
- The chosen [football player's public metadata](https://api.sketchfab.com/v3/models/10bf41a1c05a4c9cb74676b7dd8cb18e) identifies Stuffed Dog Digital, 479,297 source faces and commercial use with attribution. The uniform designs are original.
