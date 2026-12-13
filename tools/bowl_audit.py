"""Audit competition CSV files locally. Input must be grouped by gameId and playId."""
import argparse
import collections
import csv
import datetime
import itertools
import json
from pathlib import Path
from archive_audit import ENDS, validate

def audit_play(key, records):
    tags = collections.defaultdict(set)
    frames = collections.defaultdict(lambda: collections.defaultdict(list))
    times = {}
    result = dict(game=key[0], play=key[1], passing=False, status='no_snap')
    for p in records:
        frame = int(p['frameId'])
        tags[p['event']].add(frame)
        if p.get('frameType')=='SNAP':
            tags['ball_snap'].add(frame)
        if p['club']=='football':
            continue
        stamp = datetime.datetime.fromisoformat(p['time'])
        if times.setdefault(frame,stamp)!=stamp:
            result['status']='timestamp'
            return result
        frames[frame][p['club']].append(dict(footballId=p['nflId'],
            xPosition=float(p['x'] or 'nan'),yPosition=float(p['y'] or 'nan')))
    result['passing']=bool(tags['pass_forward'])
    if len(tags['ball_snap'])!=1:
        return result
    start,=tags['ball_snap']
    end=min((t for name in ENDS for t in tags[name] if t>start),default=None)
    if not end:
        result['status']='no_end'
    elif any(t not in frames for t in range(start,end+1)):
        result['status']='gap'
    else:
        rows=[(round((times[t]-times[start]).total_seconds()*1000),
               [frames[t][c] for c in sorted(frames[t])]) for t in range(start,end+1)]
        result['status']=validate(rows,0,rows[-1][0],110)
    return result

def audit_file(path):
    seen=set()
    with path.open(encoding='utf-8-sig',newline='') as f:
        for key,rows in itertools.groupby(csv.DictReader(f),lambda r:(r['gameId'],r['playId'])):
            if key in seen:
                raise ValueError('Sort the CSV by gameId and playId first')
            seen.add(key)
            yield audit_play(key,rows)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('files',nargs='+',type=Path)
    parser.add_argument('--out',type=Path,required=True)
    args=parser.parse_args()
    args.out.mkdir(exist_ok=True,parents=True)
    for path in args.files:
        results=list(audit_file(path))
        (args.out/(path.stem+'.json')).write_text(json.dumps(results))
        print(path,collections.Counter(r['status'] for r in results))
