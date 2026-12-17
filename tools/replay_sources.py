"""Read the three tracking formats used by the local replay library."""
import bisect
import collections
import csv
import gzip
import json
import mmap
import shutil
import subprocess
import tempfile
from pathlib import Path

from archive_audit import audit, ms, record

CATCH = {'pass_outcome_caught', 'pass_outcome_touchdown'}
TERMINAL = {'tackle','out_of_bounds','touchdown','pass_outcome_touchdown',
            'safety','touchback','play_end','end_of_play'}


def extract(cache, game):
    path = cache / 'play_windows_v2' / (game['id'] + '.gz')
    if path.is_file():
        return path
    exe = shutil.which('7zz') or shutil.which('7z') or next(
        Path('/Applications/Unity/Hub/Editor').glob('*/Unity.app/Contents/Helpers/7za'), None)
    if not exe:
        raise RuntimeError('Install 7-Zip or add 7zz to PATH')
    with tempfile.TemporaryFile() as f:
        subprocess.run([exe, 'x', '-so', cache / game['archive']], stdout=f, check=True)
        with mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as m:
            marker = m.rfind(b'"events": {')
            if marker < 0:
                raise ValueError('No event stream in ' + game['archive'])
            events = sorted({(ms(e['time']), e['name'])
                             for group in record(m, marker+10, 4000000).values()
                             for e in group or [] if e.get('time') and e.get('gameId') == game['capture']})
            raw = {}
            fields = ('footballId', 'abbr', 'jerseyNumber', 'position', 'xPosition', 'yPosition')
            for info, rows in audit(m, ends=TERMINAL, fallback_ends=CATCH, tail_ms=500):
                if info['game'] != game['capture'] or not rows:
                    continue
                s, end = info['snap'], info['end']
                tags = [(u-s, name) for u, name in events if s <= u <= end]
                raw[s] = [end-s, tags, [(u-s, [[[x.get(k) for k in fields] for x in team]
                                                for team in pair]) for u, pair in rows]]
    path.parent.mkdir(exist_ok=True)
    with gzip.open(path, 'wt', compresslevel=1) as out:
        json.dump(raw, out)
    return path


def archive(cache, game, plays):
    with gzip.open(extract(cache, game)) as f:
        snaps = {int(s): data for s, data in json.load(f).items()}
    for key, p in plays.items():
        if not snaps or p['time_of_day'] == 'NA':
            continue
        t = ms(p['time_of_day'])
        s = min(snaps, key=lambda u: abs(t-u))
        if abs(s-t) > 4000:
            continue
        end, tags, rows = snaps[s]
        caught = next((u for u,n in tags if n in CATCH), None)
        if caught is None:
            continue
        release = next((u for u,n in tags if n == 'pass_forward' and 0 < u < caught), None)
        if not release:
            continue
        # Resolve the lineup through the catch first. Post-catch dropouts and
        # new sideline players must not change the original 22 identities.
        boundary = bisect.bisect_left([u for u,_ in rows], caught) + 1
        tracks = collections.defaultdict(list)
        roster = {}
        for u, pair in rows[:boundary]:
            for team in pair:
                for i, side, num, pos, x, y in team:
                    if i and x is not None and y is not None:
                        roster[i] = (side, str(num), pos)
                        tracks[i].append((u, x, y))
        for side in {v[0] for v in roster.values()}:
            ids = [i for i in roster if roster[i][0] == side]
            if len(ids) > 11:
                for i in ids:
                    if len(tracks[i]) < boundary:
                        del roster[i]
        for u, pair in rows[boundary:]:
            for team in pair:
                for i,side,num,pos,x,y in team:
                    if i in roster and roster[i][:2] == (side,str(num)) and x is not None and y is not None:
                        tracks[i].append((u,x,y))
        terminal = next((n for u,n in tags if u == end and n in TERMINAL), '')
        yield key, roster, tracks, release, caught, None, game['archive'], end, terminal, 300


def sample(cache, game, plays):
    frames = collections.defaultdict(list)
    with (cache/'2017.csv').open() as f:
        for row in csv.DictReader(f):
            if row['playId'] in plays and row['team'] in ('home', 'away'):
                frames[row['playId']].append(row)
    for key, rows in frames.items():
        tags = {r['event']: int(r['frame.id']) for r in rows}
        s, throw = tags.get('ball_snap'), tags.get('pass_forward')
        caught = tags.get('pass_outcome_caught') or tags.get('pass_outcome_touchdown')
        if not s or not throw or not caught:
            continue
        end, terminal = min(((int(row['frame.id']),row['event']) for row in rows
                             if row['event'] in TERMINAL and int(row['frame.id']) >= caught),
                            default=(caught,''))
        roster, tracks = {}, collections.defaultdict(list)
        for r in rows:
            u = int(r['frame.id'])
            if s <= u <= end:
                i = r['nflId']
                if u > caught and i not in roster:
                    continue
                roster[i] = ('KC' if r['team'] == 'away' else 'NE', r['jerseyNumber'], '')
                tracks[i].append(((u-s)*100, float(r['x']), float(r['y'])))
        yield key, roster, tracks, (throw-s)*100, (caught-s)*100, None, 'NFL sample', (end-s)*100, terminal, 100


def events(cache, season):
    result = collections.defaultdict(list)
    if season == '2016':
        return result
    with (cache/'sb'/f'events{season}.csv').open() as f:
        for r in csv.DictReader(f):
            tags = r['event_types'].strip('{}').replace('"', '').split(',')
            if r['event_video_timestamp'] in ('NA', ''):
                continue
            for tag in ('Snap', 'Pass', 'Catch', 'Play End'):
                if tag in tags and 'From Snap' not in tags:
                    result[r['play_uuid']].append((tag, round(float(r['event_video_timestamp'])*1e6),
                                                   r['player_id'].removesuffix('.0'),
                                                   r['receiver_player_id'].removesuffix('.0')))
    return result


def statsbomb(cache, game, plays, tags):
    path = cache/'sb'/game['statsbomb']
    with gzip.open(path if path.exists() else path.with_suffix('.gz.ok')) as f:
        data = json.load(f)
    if data['nfl_game_id'] != game['id'] or data['units'] != 'yards':
        raise ValueError(game['id'])
    for play in data['plays']:
        key = str(play['gsis_play_id'])
        if key not in plays:
            continue
        p = plays[key]
        ev = tags.get(play['play_uuid'], [])
        snap = next((t for tag,t,_,_ in ev if tag == 'Snap'), None)
        estimated = game['id'] == '2016_21_NE_ATL'
        if not snap and not estimated:
            continue
        roster, tracks = {}, {}
        for tr in play['tracks']:
            player = tr.get('player')
            if not player or not player['player_id']:
                continue
            i = str(player['player_id'])
            side = p['posteam'] if tr['team_id'] == play['play_offense_team_id'] else p['defteam']
            roster[i] = (side, str(player['jersey_number']), player['position_code'])
            # This feed starts at the goal line and measures y down the video.
            tracks[i] = [(round(v['time_since_snap']*1000) if estimated else (v['timestamp']-snap)/1000,
                          v['x']+10, 160/3-v['y']) for v in tr['steps']
                         if v['x'] is not None and v['y'] is not None]
        direction = 1 if play['offense_left_to_right'] else -1
        frame = 1000 / data['frequency']
        last = max((seq[-1][0] for seq in tracks.values() if seq),default=0)
        if estimated:
            # Snap-relative samples only. No verified end event in this season.
            yield (key, roster, tracks, None, None, direction, 'StatsBomb (estimated timing)',
                   last, '', frame+1)
            continue
        for tag, t, q, r in ev:
            if tag != 'Pass' or q not in roster or r not in roster or t <= snap:
                continue
            if roster[q][:2] != (p['posteam'],p['passer_jersey_number']) or roster[r][:2] != (p['posteam'],p['receiver_jersey_number']):
                continue
            caught = next((u for name,u,i,_ in ev if name == 'Catch' and i == r and u > t), None)
            if caught:
                stop = next((u for name,u,_,_ in ev if name == 'Play End' and u >= caught), None)
                end = (stop-snap)/1000 if stop else last
                # Video may finish between frames. Never extrapolate another sample.
                if 0 < end-last <= frame+1:
                    end = last
                yield (key, roster, tracks, (t-snap)/1000, (caught-snap)/1000, direction,
                       'StatsBomb', end, 'Play End' if stop else '', frame+1)
                break
