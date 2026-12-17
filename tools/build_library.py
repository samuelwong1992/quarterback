"""Build an offline, game-indexed research library from locally supplied tracking."""
import argparse
import bisect
import collections
import csv
import functools
import gzip
import json
import math
from pathlib import Path
import statistics
import replay_sources as sources

ROOT = Path(__file__).resolve().parents[1]
CATEGORIES = ('Super Bowls', 'Conference Championships', 'Playoff Classics', 'Regular Season')
BOWLS = {'2016':'LI','2017':'LII','2018':'LIII','2020':'LV','2022':'LVII','2023':'LVIII'}


def stage(key):
    year, week, _, home = key.split('_')
    index = int(week) - (19 if int(year) >= 2021 else 18)
    if index < 0:
        return 3, 'Regular Season W' + str(int(week))
    if index < 2:
        return 2, ('Wild Card', 'Divisional')[index]
    if index == 2:
        return 1, ('AFC' if home in ('NE','KC','BAL') else 'NFC') + ' Championship'
    return 0, 'Super Bowl ' + BOWLS[year]


def at(track, t):
    j = bisect.bisect_left(track, (t,))
    if j < len(track) and track[j][0] == t:
        return track[j][1:]
    if not 0 < j < len(track):
        raise ValueError('unbracketed')
    a, x, y = track[j-1]
    b, u, v = track[j]
    f = (t-a)/(b-a)
    return x+f*(u-x), y+f*(v-y)


def estimate(p, qb, target, direction):
    # Super Bowl LI has snap-relative positions but no pass/catch event file.
    # Accept only a single downfield crossing of the recorded air-yard line.
    if p['air_yards'] == 'NA' or float(p['air_yards']) < 4 or p['play_id'] == '3901':
        raise ValueError('ambiguous depth or deflection')
    depth = 100-float(p['yardline_100'])+float(p['air_yards'])
    goal = 10+depth if direction == 1 else 110-depth
    crossings = []
    for (a,x,_), (b,u,_) in zip(target, target[1:]):
        if 1000 <= a < 6500 and (x-goal)*direction < 0 <= (u-goal)*direction and b-a <= 100:
            crossings.append(a+(b-a)*(goal-x)/(u-x))
    if len(crossings) != 1:
        raise ValueError('ambiguous crossing')
    catch = crossings[0]
    point = at(target, catch)
    # Approximate ball flight at 22 yards/s, iterating for QB movement.
    release = catch
    for _ in range(5):
        release = catch - 1000*math.dist(at(qb, release), point)/22
    if release < 1000 or abs(point[1]-80/3) > 27:
        raise ValueError('unlikely timing')
    return release, catch


def tracking_window(roster, tracks, caught, stop, cadence):
    """Find the longest safe common window before grading its source samples."""
    end = stop
    for i in roster:
        seq = tracks[i]
        if not seq or seq[0][0] > 0 or seq[-1][0] < caught:
            raise ValueError('unbracketed')
        end = min(end, seq[-1][0])
        for a,b in zip(seq,seq[1:]):
            if b[0] <= 0:
                continue
            if a[0] >= end:
                break
            dt = b[0]-a[0]
            if not 0 < dt <= 500 or (dt > 300 and math.dist(a[1:],b[1:]) > .013*dt):
                if a[0] < caught:
                    raise ValueError('gap')
                end = a[0]
                break
            if b[0] > caught and not (-3 <= b[1] <= 123 and -3 <= b[2] <= 56.34):
                end = max(caught,a[0])
                break
    # Irregular archive frames are shared across the field. Missing a frame
    # for just one player is a repair even within the normal maximum interval.
    gap = 0
    reference = None
    repaired = False
    for i in roster:
        seq = tracks[i]
        # Compare the bracketing frames as well. One player can miss the
        # final shared frame and return just beyond the whistle.
        first = bisect.bisect_right(seq, (0,math.inf))-1
        last = bisect.bisect_left(seq, (end,))
        stamps = [x[0] for x in seq[first:last+1]]
        if reference is None:
            reference = stamps
        repaired |= stamps != reference
        for a,b in zip(seq,seq[1:]):
            if b[0] > 0 and a[0] < end:
                gap = max(gap,b[0]-a[0])
    return end, gap, repaired or gap > cadence


def make_clip(p, roster, tracks, release, caught, direction, source,
              stop=None, terminal='', cadence=300):
    offense, defense = p['posteam'], p['defteam']
    if collections.Counter(a for a,_,_ in roster.values()) != {offense:11, defense:11}:
        raise ValueError('lineup')
    def player(num):
        ids = [i for i,v in roster.items() if v[:2] == (offense,num)]
        if len(ids) != 1:
            raise ValueError('jersey')
        return ids[0]
    q = player(p['passer_jersey_number'])
    r = player(p['receiver_jersey_number'])
    if q == r or roster[q][2] not in ('QB',''):
        raise ValueError('passer')
    if release is None:
        release, caught = estimate(p, tracks[q], tracks[r], direction)
    if not 0 < release < caught <= 20000:
        raise ValueError('timing')
    if stop is None or stop < caught:
        stop, terminal = caught, ''
    end, gap, repaired = tracking_window(roster, tracks, caught, stop, cadence)
    mates = [i for i in roster if roster[i][0] == offense and i not in (q,r)]
    defenders = [i for i in roster if roster[i][0] == defense]
    snap = {i:at(tracks[i],0) for i in roster}
    if direction is None:
        direction = 1 if statistics.median(snap[i][0] for i in defenders) > statistics.median(
            snap[i][0] for i in mates) else -1
    # Five linemen last. For the NFL sample, use number and snap alignment.
    def line_score(i):
        _,num,pos = roster[i]
        return (pos in ('OL','T','G','C','OG','OT','LS'), num.isdigit() and 50<=int(num)<80,
                -abs(snap[i][1]-snap[q][1]))
    ids = [q,r] + sorted(mates,key=line_score) + defenders
    times = list(range(0, math.ceil(end), 100))
    if end-times[-1] < 1:
        times.pop()
    # Keep the catch as an exact keyframe, including very short runs.
    times = [t for t in times if t == 0 or abs(t-caught) >= 1]
    times.append(caught)
    if end-caught >= .001:
        times.append(end)
    times.sort()
    xy = []
    for t in times:
        for i in ids:
            x,y = at(tracks[i], t)
            if not (-3 <= x <= 123 and -3 <= y <= 56.34):
                raise ValueError('bounds')
            xy.extend([round(direction*(80/3-y),3),round(50+direction*(x-60),3)])
    key = p['game_id']
    _,_,away,home = key.split('_')
    code = lambda team: 'LAR' if team == 'LA' else team
    period = 'Q'+p['qtr'] if int(p['qtr']) <= 4 else 'OT'
    context = f"{stage(key)[1]} / {away} at {home} / {p['game_date']} / {period} {p['time']}"
    if 'estimated' in source:
        context += ' / Estimated timing'
    title = f"{p['passer_player_name']} to {p['receiver_player_name']}  /  {p['yards_gained']} yd"
    if p['pass_touchdown'] == '1':
        title += ' TD'
    return dict(gameId=key, playId=p['play_id'], title=title, context=context,
                offenseCode=code(offense), defenseCode=code(defense), offenseAway=offense==away,
                interpolated=repaired, fullPlay=bool(terminal and end == stop),
                endEvent=terminal if end == stop else '',
                source=source, maxIntervalMs=round(gap,2), target=1, ids=ids, xy=xy,
                times=[round(t/1000,6) for t in times], release=round(release/1000,6), caught=round(caught/1000,6))


def play_by_play(cache, plan):
    games = {k:{} for k in plan}
    for year in sorted({k[:4] for k in plan}):
        with gzip.open(cache/(year+'.gz'),'rt') as f:
            reader = csv.reader(f)
            h = next(reader)
            game, kind, complete = map(h.index, ('game_id','play_type','complete_pass'))
            for row in reader:
                if row[game] in games and row[kind]=='pass' and row[complete]=='1':
                    p = dict(zip(h,row))
                    games[p['game_id']][p['play_id']] = p
    return games


def quality(clip):
    return (clip['fullPlay'], clip['times'][-1]-clip['caught'], not clip['interpolated'])


def build(cache, dest, plan):
    dest.mkdir(parents=True, exist_ok=True)
    games = play_by_play(cache, plan)
    legacy = {}
    for file in (ROOT/'Quarterback/Assets/Drive/Resources/Replays').glob('*.json'):
        item = json.loads(file.read_text())
        legacy[item['gameId'],item['playId']] = item
    events = functools.lru_cache(1)(sources.events)
    index, report = [], []
    for key, game in plan.items():
        plays = games[key]
        clips, reasons, backups = {}, {}, {}
        feeds = []
        if game['archive']:
            feeds.append(sources.archive(cache,game,plays))
        if key == '2017_01_KC_NE':
            feeds.append(sources.sample(cache,game,plays))
        if game['statsbomb']:
            feeds.append(sources.statsbomb(cache,game,plays,events(cache,key[:4])))
        for feed in feeds:
            for i,*args in feed:
                p = plays[i]
                if p['fumble']=='1' or p['lateral_reception']=='1':
                    continue
                try:
                    clip = make_clip(p,*args)
                except ValueError as err:
                    reasons[i] = str(err)
                    continue
                original = legacy.get((game['capture'] or '2017090700',i)) if game['capture'] or key=='2017_01_KC_NE' else None
                if original:
                    for field in ('title','context','iconicDescription'):
                        if field in original:
                            clip[field] = original[field]
                    if original['times'][-1] >= clip['times'][-1] or not clip['fullPlay']:
                        # The legacy importer verified the terminal event and
                        # retained the original complete 22-player frames.
                        clip = dict(original, gameId=key, source='Original clip', fullPlay=True,
                                    endEvent='original terminal', interpolated=False)
                if i in clips:
                    previous = clips[i]
                    if previous['fullPlay'] or quality(clip) <= quality(previous):
                        continue
                    # Keep the archive version for the Git-safe resource pack.
                    backups[i] = previous
                clips[i] = clip
        if game['statsbomb'] and (game['archive'] or key == '2017_01_KC_NE'):
            fallback = dest/'fallback'
            fallback.mkdir(exist_ok=True)
            write_json(fallback/(key+'.json'),backups)
        if not clips:
            raise ValueError('No valid plays for '+key)
        ordered = [clips[i] for i in plays if i in clips]
        for i,p in plays.items():
            report.append([key,i,p['qtr'],p['time'],p['posteam'],p['passer_player_name'],
                           p['receiver_player_name'],clips[i]['source'] if i in clips else '',
                           '' if i in clips else reasons.get(i,'no supported completion'),
                           *[clips[i][k] if i in clips else '' for k in ('interpolated','fullPlay','caught')],
                           clips[i]['times'][-1] if i in clips else ''])
        cat, label = stage(key)
        _,_,away,home = key.split('_')
        p = next(iter(plays.values()))
        index.append(dict(id=key, category=cat, title=f"{away} {p['away_score']}  -  {p['home_score']} {home}",
                          context=f"{label} / {game['date']}", count=len(clips), total=len(plays)))
        write_json(dest/(key+'.json'),dict(plays=ordered))
        print(key,len(clips),len(plays),flush=True)
    write_json(dest/'index.json',dict(games=index))
    with (dest/'plays.csv').open('w') as f:
        csv.writer(f).writerows([['Game','Play','Quarter','Clock','Offense','Passer','Receiver','Source','Excluded','Interpolated','Full play','Caught','Duration']]+report)


def write_json(path, obj):
    tmp = path.with_suffix('.tmp')
    tmp.write_text(json.dumps(obj,allow_nan=False,separators=(',',':')))
    tmp.replace(path)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('cache',type=Path)
    parser.add_argument('--output',type=Path,default=ROOT/'Quarterback/ReplayLibrary')
    parser.add_argument('--plan',type=Path,default=Path(__file__).with_name('replay_games.csv'))
    args = parser.parse_args()
    with args.plan.open() as f:
        build(args.cache,args.output,{r['id']:r for r in csv.DictReader(f)})
