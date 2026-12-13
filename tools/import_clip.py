"""Convert a supplied, anonymized completed-pass clip to the Unity field convention."""
import argparse
import json
import math
from pathlib import Path

def convert(data):
    # Explicit role order avoids guessing who was playing quarterback or blocking.
    ids=data['slot_ids']
    if len(ids)!=22 or len(set(ids))!=22 or not all(ids):
        raise ValueError('Need 22 unique identifiers')
    target=ids.index(data['receiver_id'])
    if not 1<=target<=10:
        raise ValueError('Receiver must be a teammate')
    direction={'left':-1,'right':1}[data['direction']]
    xy,times=[],[]
    for frame in data['frames']:
        t=frame['timestamp']
        if not math.isfinite(t) or (not times and t!=0) or (times and not 0<t-times[-1]<=.301):
            raise ValueError('Expected snap at zero and strictly increasing samples up to 300 ms apart')
        players=frame['players']
        lookup={p['player_id']:p for p in players}
        if len(players)!=22 or set(lookup)!=set(ids):
            raise ValueError('Roster changed or is incomplete')
        times.append(t)
        for key in ids:
            x,y=lookup[key]['x'],lookup[key]['y']
            if not (-3<=x<=123 and -3<=y<=56.34):
                raise ValueError('Invalid coordinate')
            xy.extend([round(direction*(80/3-y),4),round(50+direction*(x-60),4)])
    if not times or not 0<data['release']<data['caught']<=times[-1] or times[-1]!=data['end']:
        raise ValueError('Missing snap-to-end coverage or invalid throw timing')
    return dict(gameId=str(data['game_id']),playId=str(data['play_id']),
                offenseCode=data.get('offenseCode'),defenseCode=data.get('defenseCode'),
                offenseAway=data.get('offenseAway',False),
                title=data['title'],context=data['context'],ids=list(map(str,ids)),
                target=target,release=data['release'],caught=data['caught'],times=times,xy=xy)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('source',type=Path)
    parser.add_argument('output',type=Path)
    args=parser.parse_args()
    clip=convert(json.loads(args.source.read_text()))
    args.output.write_text(json.dumps(clip,allow_nan=False)+'\n')
