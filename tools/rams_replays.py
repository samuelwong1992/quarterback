"""Extract two verified LA–TB completions from the expanded archive capture 45."""
import argparse
import json
import mmap
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL

from archive_audit import audit, ms, record, validate
from import_clip import convert

GAME = 'dbaea6fc-8dcf-4e82-9d85-eb01f3a0ad2d'
# UTC snap, label, flight start, flight end, terminal tag, elapsed milliseconds
PLAYS = {
    ms('2022-01-23T20:45:08.984'): ('Q2', '70-yard touchdown', 3469, 5959, 'touchdown', 11387),
    ms('2022-01-23T23:22:08.290'): ('Q4', '44-yard strike', 2523, 5383, 'tackle', 6555),
}


def make_clip(result, rows, events, flights):
    snap, end = result['snap'], result['end']
    quarter, title, release, caught, tag, duration = PLAYS[snap]
    if (end != snap + duration or (end, tag) not in events or
            (snap + release, snap + caught) not in flights or
            not any(n == 'pass_outcome_caught' and abs(t - snap - caught) <= 500
                    for t, n in events)):
        raise ValueError('Unexpected flight or outcome')

    offense, defense = rows[0][1]
    if ([p['position'] for p in offense] != ['QB','RB','WR','WR','WR','TE','T','T','C','G','G']
            or offense[0]['jerseyNumber'] != 9 or offense[2]['jerseyNumber'] != 10
            or any(p['abbr'] != 'LA' for p in offense)
            or any(p['abbr'] != 'TB' for p in defense)):
        raise ValueError('Unexpected snap lineup')
    roster = [p['footballId'] for p in offense + defense]
    # Q2 adds LA #86 near the sideline. Never substitute for a missing starter.
    selected = [(t, [[p for p in team if p['footballId'] in roster] for team in teams])
                for t, teams in rows]
    if validate(selected, snap, end) != 'complete':
        raise ValueError('Incomplete tracking for snap roster')

    frames = []
    for t, teams in selected:
        players = [dict(player_id=p['footballId'], x=p['xPosition'], y=p['yPosition'])
                   for team in teams for p in team]
        frames.append(dict(timestamp=(t-snap)/1000, players=players))

    # Keep the original cadence inside the play. Interpolate only the two boundaries.
    for i, j, stamp in [(0, 1, 0), (-1, -2, duration/1000)]:
        a, b = frames[i], frames[j]
        u = (stamp-a['timestamp'])/(b['timestamp']-a['timestamp'])
        other = {p['player_id']: p for p in b['players']}
        for p in a['players']:
            for axis in ('x', 'y'):
                p[axis] += u * (other[p['player_id']][axis] - p[axis])
        a['timestamp'] = stamp

    return convert(dict(game_id=GAME, play_id=snap, offenseCode='LAR', defenseCode='TB',
                        offenseAway=True, title=f'LA at TB  /  {quarter}  /  {title}',
                        context='Divisional Round / 23 Jan 2022 / Tracked',
                        direction='left', slot_ids=roster, receiver_id=roster[2],
                        release=release/1000, caught=caught/1000, end=duration/1000, frames=frames))


def extract(m):
    def section(name):
        marker = f'"{name}": '.encode()
        pos = m.rfind(marker)
        if pos < 0:
            raise ValueError('Missing ' + name)
        return record(m, pos + len(marker), 4000000)

    events = {(ms(e['time']), e['name']) for group in section('events').values()
              for e in group or [] if e.get('time') and e.get('gameId') == GAME}
    ends = section('endTime')
    flights = {(ms(t), ms(ends[k])) for k, t in section('startTime').items() if t and ends[k]}
    clips = {r['snap']: make_clip(r, rows, events, flights) for r, rows in audit(m)
             if r['game'] == GAME and r['snap'] in PLAYS}
    if clips.keys() != PLAYS.keys():
        raise ValueError('Expected both plays in capture 45')
    return clips


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('capture', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    with args.capture.open('rb') as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as m:
        clips = extract(m)
    args.output.mkdir(parents=True, exist_ok=True)
    for snap, clip in clips.items():
        path = args.output / f'LA_TB_20220123_{PLAYS[snap][0]}.json'
        path.write_text(json.dumps(clip, allow_nan=False) + '\n')
        meta = path.with_suffix('.json.meta')
        if not meta.exists():
            meta.write_text(f'fileFormatVersion: 2\nguid: {uuid5(NAMESPACE_URL, GAME + str(snap)).hex}\n')
        print(path, len(clip['times']), 'frames')
