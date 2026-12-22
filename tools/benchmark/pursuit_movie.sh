#!/usr/bin/env bash
set -euo pipefail
cd "${1:?Pass the folder containing the rendered Pursuit frames}"
shot=${2:-Pursuit}
first=1
label=PURSUIT
if [[ $shot == Redirect ]]; then
    first=40
    label="CHANGE OF DIRECTION"
fi
ffmpeg -loglevel error -y -framerate 24 -start_number "$first" -i "$shot/step-%04d.png" \
  -filter_complex "hqdn3d=7:5:3:3,pad=608:452:0:0:0x10171e,split=2[a][b];[a]drawtext=font=DejaVuSans-Bold:text='54    /    ${label}          FULL SPEED':fontsize=17:fontcolor=0xffe4b3:x=(w-tw)/2:y=418[normal];[b]setpts=2*PTS,drawtext=font=DejaVuSans-Bold:text='54    /    ${label}          HALF SPEED':fontsize=17:fontcolor=0xffe4b3:x=(w-tw)/2:y=418[slow];[normal][slow]concat=n=2:v=1:a=0,fps=24" \
  -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart "$shot.mp4"
