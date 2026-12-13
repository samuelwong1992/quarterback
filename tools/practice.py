"""Generate fictional fixtures with deterministic positions for replay regression tests."""
from pathlib import Path
import json

def practice(index, title, target, release, caught, side):
    xy, times = [], []
    for step in range(int((caught+1)*5)+1):
        t = step/5
        times.append(t)
        def add(x,z):
            xy.extend([round(x*side,3),round(35+z,3)])
        add(.45*min(t,release),-4-min(2*t,3))
        # Five eligible receivers, five blockers, four rushers, seven coverage players.
        routes = [(-17+max(0,t-1)*4, 7*t-max(0,t-1)*2),
                  (-8+max(0,t-1.7)*6, -1+6*min(t,1.7)+max(0,t-1.7)),
                  (5+max(0,t-1.1)*4, -.7+6*t-max(0,t-1.1)*2),
                  (18-max(0,t-2)*3, 8*t), (2+3*t,-4+3*t)]
        for x,z in routes: add(x,z)
        for j in range(-2,3): add(j*(1.35+.25*min(t,2)), -.6-min(1.5,t)*(.5+.55*abs(j)))
        for j in [-2,-1,1,2]: add(j*(1.55+.27*min(t,2)),1-min(1.5,t)*(.85+.55*abs(j)))
        for j,(x,z) in enumerate(routes):
            add(x+(-1 if x<0 else 1)*2, max(4,z+(1 if j+1==target else 2)))
        add(-8+1.1*t,13+4*t)
        add(10-.7*t,15+4*t)
    return dict(gameId='practice',playId=str(index),title=title,context='Original practice play  /  Fictional tracking',
                ids=[str(i) for i in range(22)],times=times,xy=xy,release=release,caught=caught,target=target)

if __name__=='__main__':
    root = Path(__file__).resolve().parents[1]/'Quarterback/Assets/Drive/Resources/Replays'
    root.mkdir(exist_ok=True)
    for i,params in enumerate([('Deep post',4,2.6,4.8,1),('Slot cross',2,1.7,2.8,1),
                               ('Left corner',3,2.1,3.6,-1),('Quick slant',1,1.3,2.4,1),
                               ('Backfield outlet',5,1.5,2.2,-1)]):
        (root/f'Practice{i}.json').write_text(json.dumps(practice(i,*params))+'\n')
