#!/usr/bin/env bash
# Run from anywhere with Blender 4.3, Inkscape, curl and sha256sum.
set -euo pipefail
export BENCH_OUTPUT="$(realpath -m "${1:?Choose a fresh output directory}")"
mkdir -p "$BENCH_OUTPUT"
cd "$(dirname "$0")"
export BENCH_INPUT="$BENCH_OUTPUT/inputs"
mkdir -p "$BENCH_INPUT"
get_asset() {
    local path="$BENCH_INPUT/$1"
    if [[ ! -f "$path" ]]; then
        curl --fail --location --retry 2 "$2" --output "$path"
    fi
    printf '%s  %s\n' "$3" "$path" | sha256sum --check
}
get_asset player.glb https://huggingface.co/datasets/allenai/objaverse/resolve/main/glbs/000-075/10bf41a1c05a4c9cb74676b7dd8cb18e.glb 35d045c1cac9d5d3fa22c46d831c98ce0885b68f03b2349147514fce8c5cc97b
get_asset stadium.hdr https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/1k/orlando_stadium_1k.hdr cd1cd774d28ab4a8942ed1626bfe3492a388dc3cd7e772cb77ce8bcccbca7623
inkscape jersey.svg -o "$BENCH_INPUT/kit.png"
blender -b --python-exit-code 1 --python build.py
scene="$BENCH_OUTPUT/Summit54.blend"
blender -b "$scene" --python-exit-code 1 --python export_player.py
blender -b "$BENCH_OUTPUT/Mobile.blend" --python-exit-code 1 --python bake_actions.py
blender -b "$scene" --python-exit-code 1 --python verify_fbx.py
python3 jerseys.py "$BENCH_OUTPUT/Unity/Assets/Summit54"
blender -b "$BENCH_OUTPUT/Mobile.blend" --python-exit-code 1 --python mobile_stills.py
blender -b "$BENCH_OUTPUT/Mobile.blend" --python-exit-code 1 --python lineup.py
blender -b "$scene" --python-exit-code 1 --python stills.py
