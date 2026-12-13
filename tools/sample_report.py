"""Extract the LA–TB sample as analysis records and a static field diagram."""
from archive_audit import audit, ms
import json
import mmap
from pathlib import Path
import sys

def report(m, output):
    snap = ms('2022-01-23T23:22:08.290')
    result,rows = next((r,rows) for r,rows in audit(m) if r['snap']==snap)
    if result['status'] != 'complete':
        raise ValueError(result)
    data=json.loads(b'{'+m[m.find(b'"scoreboard":'):])
    flights={(ms(t),ms(data['endTime'][key])) for key,t in data['startTime'].items()
             if t and data['endTime'][key] and snap < ms(t) < result['end']}
    (release,catch),=flights
    assert catch-release==2860
    frames=[]
    for t,teams in rows:
        players=[dict(player_id=p['footballId'],jersey_number=p['jerseyNumber'],
                      team=p['abbr'],x=p['xPosition'],y=p['yPosition']) for team in teams for p in team]
        frames.append(dict(frame_id=len(frames),timestamp=(t-snap)/1000,players=players))
    output.mkdir(exist_ok=True,parents=True)
    (output/'sample.json').write_text(json.dumps(dict(game_id=result['game'],play_id=str(snap),
        snap_utc_ms=snap,throw_ms=release-snap,catch_ms=catch-snap,end_ms=result['end']-snap,frames=frames)))
    svg=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1000 710" font-family="sans-serif" fill="white">',
         '<rect width="1000" height="710" fill="#091c30"/>',
         '<text x="40" y="48" font-size="25" font-weight="bold">Los Angeles at Tampa Bay    /    23 January 2022</text>',
         '<text x="40" y="81" font-size="18">Final drive    •    44-yard completion    •    2.86 s in flight</text>']
    for j,(label,stamp) in enumerate([('Snap',snap),('Release',release),('Arrival',catch)]):
        frame=min(frames,key=lambda f:abs(snap+1000*f['timestamp']-stamp))
        svg.append(f'<g transform="translate({40+j*314},115)"><text y="22" font-size="18">{label}   +{frame["timestamp"]:.1f} s</text>')
        svg.append('<rect y="40" width="280" height="450" fill="#12614e"/>')
        for yard in range(0,81,5):
            y=40+yard*5.25
            svg.append(f'<path d="M0 {y}h280" stroke="white" opacity=".28"/>')
        for p in frame['players']:
            color='#79d8ff' if p['team']=='LA' else '#ff8877'
            key=p['team']=='LA' and p['jersey_number'] in [9,10]
            x=p['y']*5.25
            y=40+(p['x']-5)*5.25
            svg.append(f'<circle cx="{x}" cy="{y}" r="{5 if key else 3.5}" fill="{color}" stroke="{"white" if key else "#06243b"}"/>')
            if key:
                svg.append(f'<text x="{x+7}" y="{y-6}" font-size="13" font-weight="bold">{p["jersey_number"]}</text>')
        svg.append('</g>')
    svg+=['<text x="40" y="646" font-size="17"><tspan fill="#79d8ff">● LA</tspan>     <tspan fill="#ff8877">● TB</tspan>     Offense advances upward. Nearest recorded samples shown.</text>',
          '<text x="40" y="678" font-size="15">Source   Internet Archive / american-football-player-tracking-data / 45.7z</text></svg>']
    (output/'sample.svg').write_text('\n'.join(svg))
    print(result,release,catch)

if __name__=='__main__':
    with open(sys.argv[1],'rb') as f,mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as m:
        report(m,Path(sys.argv[2]))
