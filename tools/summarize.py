"""Summarize per-capture audits without counting a duplicate game/snap twice."""
from collections import Counter
from pathlib import Path
import csv
import json
import sys

def summary(folder):
    files=sorted(folder.glob('*.json'))
    snaps={}
    empty=[]
    for f in files:
        records=json.loads(f.read_text())
        if not records:
            empty.append(f.stem)
        for r in records:
            key=(r['game'],r['snap'] if 'snap' in r else r['play'])
            if key not in snaps or r['status']=='complete':
                snaps[key]=r
    print('Files',len(files),'without detected snaps',empty)
    print('Games with detected plays',len({g for g,p in snaps}))
    for passing in [False,True]:
        rows=[r for r in snaps.values() if not passing or r['passing']]
        counts=Counter(r['status'] for r in rows)
        print('Passes' if passing else 'All',len(rows),counts)
        if rows:
            print(f"{counts['complete']/len(rows):.2%} complete")
            if 'maxGap' in rows[0]:
                for limit in (100,200):
                    n=sum(r['status']=='complete' and r['maxGap']<=limit for r in rows)
                    print(f'{n} ({n/len(rows):.2%}) with max gap <= {limit} ms')

def details(folder, output):
    with output.open('w',newline='') as f:
        writer=csv.writer(f,lineterminator='\n')
        writer.writerow(['capture','game_id','snaps','complete_300ms','complete_200ms',
                         'pass_snaps','complete_passes_300ms','complete_passes_200ms'])
        for path in sorted(folder.glob('*.json'),key=lambda p:int(p.stem)):
            records=json.loads(path.read_text())
            for game in sorted({r['game'] for r in records}) or ['']:
                plays=[r for r in records if r['game']==game]
                row=[path.stem,game]
                for group in [plays,[r for r in plays if r['passing']]]:
                    ok=[r for r in group if r['status']=='complete']
                    row.extend([len(group),len(ok),sum(r['maxGap']<=200 for r in ok)])
                writer.writerow(row)

if __name__=='__main__':
    summary(Path(sys.argv[1]))
    if len(sys.argv)>2:
        details(Path(sys.argv[1]),Path(sys.argv[2]))
