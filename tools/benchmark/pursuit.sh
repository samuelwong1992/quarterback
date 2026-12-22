#!/usr/bin/env bash
# Build and review the transition without changing the original rig or FBX.
set -euo pipefail
out="$(realpath "${1:?Pass the folder containing Summit54.blend}")"
cd "$(dirname "$0")"
shot=Pursuit
if [[ ${2:-} == --redirect ]]; then shot=Redirect; fi
blender -b "$out/Summit54.blend" --python-exit-code 1 -P pursuit.py -- "${2:-}"
blender -b "$out/$shot.blend" --python-exit-code 1 -P verify_pursuit.py -a
bash pursuit_movie.sh "$out" "$shot"
