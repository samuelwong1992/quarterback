"""Write non-positional metadata for candidate completed passes from a single capture."""
import csv
import datetime
import json
import mmap
from pathlib import Path
import sys
from archive_audit import audit, ms, record

def shortlist(m):
    data={}
    for key in ('events','startTime','endTime'):
        marker=('"'+key+'": ').encode()
        pos=m.rfind(marker)
        if pos<0:
            raise ValueError('Missing '+key)
        data[key]=record(m,pos+len(marker),4000000)
    tags={(e['gameId'],ms(e['time']),e['name']) for group in data['events'].values()
          for e in group or [] if e.get('time') and e.get('gameId')}
    flights={(ms(t),ms(data['endTime'][key])) for key,t in data['startTime'].items()
             if t and data['endTime'][key]}
    for r,rows in audit(m):
        if not r['passing'] or r['status']!='complete':
            continue
        snap,end=r['snap'],r['end']
        matches=[(a,b) for a,b in flights if snap<a<b<=end]
        if len(matches)!=1:
            continue
        release,arrival=matches[0]
        def event(name,stamp):
            return any(g==r['game'] and n==name and abs(t-stamp)<=500 for g,t,n in tags)
        if not (event('pass_forward',release) and event('pass_outcome_caught',arrival)):
            continue
        teams=rows[0][1]
        quarterbacks=[p for team in teams for p in team if p['position']=='QB']
        if len(quarterbacks)!=1:
            continue
        yield dict(game_id=r['game'],snap_utc=datetime.datetime.fromtimestamp(
            snap/1000,datetime.timezone.utc).isoformat(timespec='milliseconds'),
            offense=quarterbacks[0]['abbr'],release_ms=release-snap,arrival_ms=arrival-snap,
            end_ms=end-snap,air_ms=arrival-release,samples=r['samples'],max_gap_ms=r['maxGap'])

if __name__=='__main__':
    with Path(sys.argv[1]).open('rb') as f,mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as m:
        selected=sorted(shortlist(m),key=lambda r:-r['air_ms'])[:15]
        if not selected:
            raise ValueError('No qualified candidates')
        writer=csv.DictWriter(sys.stdout,fieldnames=list(selected[0]),lineterminator='\n')
        writer.writeheader()
        writer.writerows(selected)
