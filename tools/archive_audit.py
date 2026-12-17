"""Audit the Next Gen Stats capture format without loading the whole JSON tree."""
import argparse, bisect, collections, datetime, json, mmap, pathlib, subprocess, tempfile

ENDS = {'tackle','out_of_bounds','touchdown','pass_outcome_incomplete','qb_spike',
        'safety','touchback','punt_downed','qb_kneel','play_end','end_of_play'}

def ms(s):
    return int(datetime.datetime.fromisoformat(s.rstrip('Z')).replace(tzinfo=datetime.timezone.utc).timestamp()*1000)

def validate(rows, snap, end, gap=300):
    if not rows or rows[0][0]>snap or rows[-1][0]<end:
        return 'unbracketed'
    roster = None
    prev = None
    for t,teams in rows:
        if prev is not None and not 0<t-prev<=gap:
            return 'gap'
        prev=t
        if len(teams)!=2 or any(len(team)!=11 for team in teams):
            return 'count'
        ids=tuple(frozenset(p.get('footballId') for p in team) for team in teams)
        if len(ids[0]|ids[1])!=22 or not all(ids[0]|ids[1]) or (roster and roster!=ids):
            return 'identity'
        roster=ids
        for team in teams:
            for p in team:
                for key,limit in [('xPosition',120),('yPosition',53.34)]:
                    v=p.get(key)
                    if not isinstance(v,(float,int)) or not -3<=v<=limit+3:
                        return 'coordinates'
    return 'complete'

def record(m, offset, size):
    # The capture is one very large line. Expand only when a record crosses the window.
    while True:
        try:
            return json.JSONDecoder().raw_decode(m[offset:offset+size].decode(errors='replace'))[0]
        except json.JSONDecodeError:
            if offset+size >= len(m) or size >= 32000000:
                raise
            size *= 2

def audit(m, extra_ends=(), fallback_ends=(), ends=ENDS, tail_ms=0):
    marker=m.rfind(b'"events": {')
    if marker<0:
        if m.find(b'"onTheField": {')<0:
            raise ValueError('Not a tracking capture')
        return
    events=collections.defaultdict(set)
    for group in record(m,marker+10,4000000).values():
        for e in group or []:
            if e.get('time') and e.get('gameId'):
                events[e['gameId']].add((ms(e['time']),e['name']))
    frames=collections.defaultdict(dict)
    i=0
    while True:
        i=m.find(b'{"gameId": "',i)
        if i<0: break
        h=m[i:i+250]
        i+=1
        if b'"utcTime": "' in h and b'"utcTime": ""' not in h:
            frames[h[12:48].decode()][ms(h.split(b'"utcTime": "')[1].split(b'"')[0].decode())]=i-1
    for game,items in events.items():
        timeline=sorted(frames[game])
        items=sorted(items)
        snaps=[]
        for t,n in items:
            if n=='ball_snap' and (not snaps or t-snaps[-1]>3000):
                snaps.append(t)
        for j,snap in enumerate(snaps):
            stop=min(snap+25000,snaps[j+1] if j+1<len(snaps) else snap+25000)
            tags=[(t,n) for t,n in items if snap<=t<stop]
            end=next((t for t,n in tags if n in ends or n in extra_ends),None)
            if end is None:
                end = next((t for t,n in tags if n in fallback_ends),None)
            result=dict(game=game,snap=snap,end=end,passing=any(n=='pass_forward' for t,n in tags))
            rows=[]
            if end:
                first=max(0,bisect.bisect_right(timeline,snap)-1)
                last=bisect.bisect_left(timeline,end)+1
                if tail_ms:
                    # Look past the event only to bracket a missing terminal sample.
                    last=max(last,bisect.bisect_right(timeline,min(end+tail_ms,stop-1)))
                for t in timeline[first:last]:
                    pos=frames[game][t]
                    r=record(m,pos,32768)
                    rows.append((t,[r[k].get('players') or [] for k in ('awayTeam','homeTeam')]))
            result['status']=validate(rows,snap,end) if end else 'no_end'
            result['samples']=len(rows)
            result['maxGap']=max((b[0]-a[0] for a,b in zip(rows,rows[1:])),default=0)
            yield result,rows

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('files',nargs='+',type=pathlib.Path)
    ap.add_argument('--out',type=pathlib.Path,required=True)
    args=ap.parse_args()
    args.out.mkdir(parents=True,exist_ok=True)
    for path in args.files:
        dest=args.out/(path.stem+'.json')
        if dest.exists(): continue
        with (tempfile.TemporaryFile() if path.suffix=='.7z' else path.open('rb')) as f:
            if path.suffix=='.7z':
                subprocess.run(['7z','x','-so',str(path)],stdout=f,check=True)
            with mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as m:
                results=[r for r,_ in audit(m)]
            dest.write_text(json.dumps(results))
            print(path,collections.Counter(r['status'] for r in results),flush=True)

if __name__=='__main__': main()
