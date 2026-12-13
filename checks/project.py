"""Check source links and player settings without importing the project."""
import json
from pathlib import Path
import re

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
