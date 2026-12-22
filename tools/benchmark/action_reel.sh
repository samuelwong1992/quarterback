#!/usr/bin/env bash
set -euo pipefail
cd "${1:?Pass the output folder}/Review"
panel() {
    ffmpeg -loglevel error -y -framerate 12 -i "$1-%02d.png" -vf "hqdn3d=6:4:3:2,pad=368:460:0:0:0x0e1925,drawtext=font=DejaVuSans-Bold:text='$2':fontsize=16:fontcolor=0xffe8c3:x=(w-tw)/2:y=426" -pix_fmt yuv420p -crf 15 -c:v libx264 "$1.mp4"
}
panel Pass 'QB   /   THROW'
panel HighCatch 'WR   /   HIGH POINT'
panel LowCatch 'WR   /   LOW BALL'
panel Pick 'DB   /   INTERCEPTION'
panel JukeLeft 'RB   /   JUKE'
panel Bull 'LINE   /   BULL RUSH'
panel Swim 'LINE   /   SWIM'
panel Rip 'LINE   /   RIP'
ffmpeg -loglevel error -y -i Pass.mp4 -i HighCatch.mp4 -i LowCatch.mp4 -i Pick.mp4 -i JukeLeft.mp4 -i Bull.mp4 -i Swim.mp4 -i Rip.mp4 -filter_complex '[0][1]hstack[a];[2][3]hstack[b];[4][5]hstack[c];[6][7]hstack[d];[a][b][c][d]concat=n=4:v=1:a=0,split[fast][clip];[clip]setpts=2*PTS[slow];[fast][slow]concat=n=2:v=1:a=0,fps=24' -c:v libx264 -pix_fmt yuv420p -crf 16 -movflags +faststart ../PositionReview.mp4
