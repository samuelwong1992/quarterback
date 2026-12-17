"""Export archive and NFL sample games only. Keep research feeds outside Assets."""
import gzip
import json
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL

ROOT = Path(__file__).resolve().parents[1]
LOCAL = ROOT/'Quarterback/ReplayLibrary'
ASSETS = ROOT/'Quarterback/Assets/Drive/Resources/ReplayGames'


def write(name, value):
    path = ASSETS/name
    data = json.dumps(value,separators=(',',':')).encode()
    path.write_bytes(gzip.compress(data,mtime=0) if name.endswith('.bytes') else data)
    for item in (ASSETS,path):
        meta = item.with_name(item.name+'.meta')
        if not meta.exists():
            guid = uuid5(NAMESPACE_URL, item.relative_to(ROOT).as_posix()).hex
            meta.write_text(f'fileFormatVersion: 2\nguid: {guid}\n')


def package():
    ASSETS.mkdir(exist_ok=True)
    games = []
    for g in json.loads((LOCAL/'index.json').read_text())['games']:
        plays = json.loads((LOCAL/(g['id']+'.json')).read_text())['plays']
        path = LOCAL/'fallback'/(g['id']+'.json')
        backups = json.loads(path.read_text()) if path.exists() else {}
        selected = []
        for play in plays:
            if play['source'].startswith('StatsBomb'):
                play = backups.get(play['playId'])
            if play and (play['source'] in ('NFL sample','Original clip') or play['source'].endswith('.7z')):
                selected.append(play)
        if selected:
            write(g['id']+'.bytes',dict(plays=selected))
            games.append(dict(g,count=len(selected)))
    write('index.json',dict(games=games))
    print(len(games),sum(g['count'] for g in games))


if __name__ == '__main__':
    package()
