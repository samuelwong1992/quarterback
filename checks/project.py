"""Check source links and player settings without importing the project."""
import json
from pathlib import Path
import re
import struct
import math

project = Path(__file__).resolve().parents[1] / "Quarterback"
assets = project / "Assets"
drive = assets / "Drive"


def guid(path):
    meta = Path(str(path) + ".meta")
    return re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(), re.M)[1]


sources = [drive] + [p for p in drive.rglob("*") if p.suffix != ".meta"]
assert len({guid(p) for p in sources}) == len(sources)
scene = assets / "Scenes/SampleScene.unity"
build = (project / "ProjectSettings/EditorBuildSettings.asset").read_text()
assert f"enabled: 1\n    path: Assets/Scenes/SampleScene.unity\n    guid: {guid(scene)}" in build
profile = (assets / "Settings/Build Profiles/iOS.asset").read_text()
assert "m_OverrideGlobalSceneList: 0" in profile and "m_BuildTarget: 9" in profile
data = scene.read_text()
objects = {key: body for key, body in re.findall(
    r"^--- !u!\d+ &(\d+)\n(.*?)(?=^--- |\Z)", data, re.M | re.S)}
camera_id, = [key for key, body in objects.items() if "m_TagString: MainCamera" in body]
camera = objects[camera_id]
assert "m_IsActive: 1" in camera
components = [objects[key] for key in re.findall(r"component: \{fileID: (\d+)\}", camera)]
controller_guid = guid(drive / "DriveController.cs")
assert data.count(controller_guid) == 1
view, = [body for body in components if body.startswith("Camera:")]
controller, = [body for body in components if controller_guid in body]
for component in (view, controller):
    assert f"m_GameObject: {{fileID: {camera_id}}}" in component
    assert "m_Enabled: 1" in component
for asset in ("Display.ttf", "Display-License.txt"):
    assert (drive / "Resources" / asset).is_file()
for sheet in ("ModePortraits.bytes", "TeamAndSettings.bytes"):
    art = drive / "Resources" / sheet
    with art.open("rb") as stream:
        header = stream.read(24)
    assert header.startswith(b"\x89PNG\r\n\x1a\n"), "Portraits must be PNG bytes"
    assert int.from_bytes(header[16:20], "big") == 1536 and int.from_bytes(header[20:24], "big") == 1024
assert not any(json.loads(path.read_text())["gameId"] == "practice"
               for path in (drive / "Resources/Replays").glob("*.json"))
for shader in ("Gridiron", "Daylight"):
    assert (drive / "Resources" / (shader + ".shader")).is_file()
settings = (project / "ProjectSettings/ProjectSettings.asset").read_text()
for key, value in {
    "defaultScreenOrientation": 4,
    "targetDevice": 2,
    "allowedAutorotateToPortrait": 0,
    "allowedAutorotateToPortraitUpsideDown": 0,
    "allowedAutorotateToLandscapeRight": 1,
    "allowedAutorotateToLandscapeLeft": 1,
    "activeInputHandler": 1,
}.items():
    assert f"  {key}: {value}\n" in settings, key
packages = project / "Packages"
manifest = json.loads((packages / "manifest.json").read_text())["dependencies"]
lock = json.loads((packages / "packages-lock.json").read_text())["dependencies"]
for name in ["com.unity.inputsystem", "com.unity.render-pipelines.universal"]:
    assert manifest[name] == lock[name]["version"]
print("Passed metadata, scene, profile, landscape, Input System and URP checks")

detail = drive / "Resources/FaceDetail.png"
assert struct.unpack(">II", detail.read_bytes()[16:24]) == (768, 768)
assert "sRGBTexture: 0" in Path(str(detail) + ".meta").read_text()


def check_body(points, influences):
    # No single material region should open at a seam when the rig moves.
    # The ten bone indices match DressBody, in left/right groups of four.
    used = set()
    seams = {}
    for xyz, record in zip(points, influences, strict=True):
        ids, weights = record[:4], record[4:]
        assert max(ids) < 10 and sum(weights) == 255
        assert list(weights) == sorted(weights, reverse=True)
        used.update(i for i, weight in zip(ids, weights) if weight)
        key = tuple(round(v, 6) for v in xyz)
        previous = seams.setdefault(key, dict(zip(ids, weights)))
        assert all(abs(previous.get(i, 0)-w) <= 1 for i,w in zip(ids, weights))
    assert used == set(range(10))


# Mirror the binary reads in AthleteMeshes, including every printable digit.

with (drive / "Resources/Athletes.bytes").open("rb") as mesh:
    assert mesh.read(4) == b"QB03"
    names = set()
    while size := mesh.read(1):
        assert 0 < size[0] < 128
        name = mesh.read(size[0]).decode("ascii")
        assert name not in names
        names.add(name)
        count, = struct.unpack("<H", mesh.read(2))
        assert count > 0
        vertices = 0
        positions, influences = [], []
        for _ in range(count):
            tag, rgb, points, faces = struct.unpack("<B3sHH", mesh.read(8))
            assert tag <= 5
            vertices += points
            coords = struct.unpack(f"<{3 * points}f", mesh.read(12 * points))
            if name == "body":
                positions.extend(zip(coords[::3],coords[1::3],coords[2::3]))
            assert all(math.isfinite(value) and abs(value)<1 for value in coords)
            assert len(mesh.read(points)) == points  # baked occlusion
            if name == "body":
                influences.extend(struct.iter_unpack("8B", mesh.read(8 * points)))
            indices = struct.unpack(f"<{3 * faces}H", mesh.read(6 * faces))
            assert max(indices) < points
        assert vertices < 65535
        if name == "body":
            check_body(positions, influences)
    assert {"body", "boot", "glove-1", "glove1"} <= names
    assert {"helmet-1", "helmet0", "helmet1"} <= names
    assert {f"{digit}/{side}" for side in (-1, 1) for digit in range(10)} <= names
print("Passed athlete mesh, palette, facial texture and skinning checks")

# Each baked loop includes its closing pose. Check the editor split against
# the runtime sampler and the reusable exporter before opening Unity.
summit = assets / "Summit54"
authoring = project.parent / "tools/benchmark"
importer = (summit / "Editor/Summit54Preview.cs").read_text()
assert importer == (authoring / "Summit54Preview.cs").read_text()
assert (summit / "CREDITS.txt").read_bytes() == (authoring / "CREDITS.txt").read_bytes()
with (summit / "Summit54.fbx").open("rb") as file:
    assert file.read(18) == b"Kaydara FBX Binary"
for texture in re.findall(r'"(\w+\.(?:png|jpg))"', importer):
    assert (summit / texture).is_file()
motion = (drive / "SummitMotion.cs").read_text()
states = re.findall(r'"(\w+)"', re.search(r'Names = \{([^}]+)', motion)[1])
slices = re.findall(r'Slice\("(\w+)",(\d+),(\d+)\)', importer)
assert len(slices) == len(states) == 29 and set(states) == {row[0] for row in slices}
assert [int(end)-int(start) for _, start, end in slices] == [48,14,14,14,16,16,16]+[24]*22
import ast
action_code = ast.parse((authoring / "positions.py").read_text())
roles = ast.literal_eval(next(n.value for n in action_code.body if isinstance(n,ast.Assign)
                            and n.targets[0].id=="actions"))
assert states[7:]==roles
assert slices[7:]==[(name,str(153+26*j),str(177+26*j)) for j,name in enumerate(roles)]
assert "i<library.Length" in motion and "Connect(i,8)" in motion
assert " / 722f" in importer and "Count()!=29" in importer
roster = (drive / "Resources/Roster.shader").read_text()
urp_headers = re.findall(r'^\s*#include\s+"Packages/com\.unity\.render-pipelines\.universal/ShaderLibrary/(\w+)\.hlsl"', roster, re.M)
assert "Core" in urp_headers and "Lighting" in urp_headers and urp_headers.index("Core") < urp_headers.index("Lighting"), (
    "Roster must import Core.hlsl before Lighting.hlsl for VertexPositionInputs")
numbers = re.search(r'JerseyNumbers = \{([^}]+)', (drive / "RealisticPlayers.cs").read_text())[1]
assert len(set(map(int,numbers.split(",")))) == 21
print("Passed Summit asset, clip layout and roster checks")

assert "ModelImporterAnimationType.Human" in importer
assert "TextureImporterFormat.ASTC_6x6" in importer
assert "ModelImporterAnimationType.Legacy" not in importer
assert "AnimationMixerPlayable" in motion and "GetBoneTransform" in motion
assert (summit / "Summit54.fbx").stat().st_size < 4*1024*1024
for kit in ("Lineman.png", "Receiver.png"):
    assert struct.unpack(">II",(summit / kit).read_bytes()[16:24]) == (2048,1024)
for path in [summit]+[p for p in summit.rglob("*") if p.suffix!=".meta"]:
    assert guid(path)
credits = (summit / "CREDITS.txt").read_text()
for link in ("https://creativecommons.org/licenses/by/4.0/",
             "https://sketchfab.com/3d-models/american-football-player-10bf41a1c05a4c9cb74676b7dd8cb18e"):
    assert link in credits and link in (drive / "DriveController.cs").read_text()
print("Passed mobile import configuration, alternate jerseys and attribution checks")
