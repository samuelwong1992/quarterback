#!/usr/bin/env bash
# Render drills.py first. Loop the six in-place cycles at native speed.
set -euo pipefail
cd "${1:?Pass the folder containing Drills}"
panel() {
    local start=$1 length=$2 label=$3
    for ((i=start; i<start+length; i++)); do
        printf -v frame 'Drills/%03d.png' "$i"
        cat "$frame"
    done | ffmpeg -loglevel error -y -f image2pipe -framerate 24 -c:v png -i pipe:0 \
      -frames:v "$length" -vf "hqdn3d=6:5:3:3,pad=416:624:0:0:0x10171e,drawtext=font=DejaVuSans-Bold:text='$label':fontsize=21:fontcolor=0xffe4b3:x=(w-tw)/2:y=583" \
      -c:v libx264 -pix_fmt yuv420p -crf 14 "$start.mp4"
}
panel 51 14 'SPRINT'
panel 67 14 'CUT RIGHT'
panel 83 14 'CUT LEFT'
panel 99 16 'SHUFFLE RIGHT'
panel 117 16 'SHUFFLE LEFT'
panel 135 16 'BACKPEDAL'
ffmpeg -loglevel error -y -stream_loop 5 -i 67.mp4 -stream_loop 5 -i 51.mp4 -stream_loop 5 -i 83.mp4 \
    -stream_loop 5 -i 99.mp4 -stream_loop 5 -i 135.mp4 -stream_loop 5 -i 117.mp4 \
    -filter_complex '[0:v][1:v][2:v]hstack=inputs=3[a];[3:v][4:v][5:v]hstack=inputs=3[b];[a][b]concat=n=2:v=1:a=0,fps=24' \
    -c:v libx264 -crf 16 -pix_fmt yuv420p -movflags +faststart Movement.mp4
