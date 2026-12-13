import unittest
from import_clip import convert
import json
from archive_audit import audit, validate
from bowl_audit import audit_play

def team(start):
    return [dict(footballId=str(i),xPosition=30,yPosition=i) for i in range(start,start+11)]

class TrackingTests(unittest.TestCase):
    def test_snap_and_end_bracket(self):
        teams = [team(0),team(11)]
        rows = [(100,teams),(400,teams)]
        self.assertEqual(validate(rows,101,399),'complete')
        self.assertEqual(validate(rows,99,399),'unbracketed')
        self.assertEqual(validate(rows,101,401),'unbracketed')
        self.assertEqual(validate(rows,101,399,200),'gap')

    def test_roster(self):
        for reason in ['identity','count','coordinates']:
            latter=[team(0),team(11)]
            if reason=='identity':
                latter[0][0]['footballId']='new'
            elif reason=='count':
                latter[0].pop()
            else:
                latter[0][0]['xPosition']=float('nan')
            self.assertEqual(validate([(100,[team(0),team(11)]),(200,latter)],100,200),reason)

    def test_capture(self):
        game='a'*36
        def event(t,name):
            return dict(gameId=game,time='2022-01-01T00:00:00.'+t,name=name)
        def frame(t):
            return dict(gameId=game,utcTime='2022-01-01T00:00:00.'+t,
                        awayTeam=dict(players=team(0)),homeTeam=dict(players=team(11)))
        data=dict(events={'1':[event('010','ball_snap'),event('050','ball_snap'),
                               event('150','pass_forward'),event('330','tackle')]},
                  onTheField={'1':frame('400'),'2':frame('000'),'3':frame('200'),'4':frame('200')})
        (result,rows),=audit(json.dumps(data).encode())
        self.assertTrue(result['passing'])
        self.assertEqual(result['status'],'complete')
        self.assertEqual(len(rows),3)
        del data['onTheField']['1']
        (result,_),=audit(json.dumps(data).encode())
        self.assertEqual(result['status'],'unbracketed')

    def test_import(self):
        players=[dict(player_id=str(i),x=20,y=10) for i in range(22)]
        data=dict(game_id='g',play_id=1,title='Test',context='Practice',direction='right',
                  slot_ids=[p['player_id'] for p in players],receiver_id='2',
                  release=.1,caught=.2,end=.4,
                  frames=[dict(timestamp=t,players=players[::-1]) for t in [0,.2,.4]])
        self.assertEqual(convert(data)['xy'][:2],[16.6667,10])
        data['direction']='left'
        self.assertEqual(convert(data)['xy'][:2],[-16.6667,90])
        data['frames'][1]['players'].pop()
        with self.assertRaises(ValueError):
            convert(data)

    def test_bowl(self):
        rows=[dict(frameId=i+1,time=f'2022-01-01T00:00:00.{i}00',club=str(j//11),
                   event=event,nflId=str(j),x='20',y='10')
              for i,event in enumerate(['ball_snap','pass_forward','pass_outcome_caught','tackle'])
              for j in range(22)]
        def status(records):
            return audit_play(('game','play'),records)['status']
        self.assertEqual(status(rows),'complete')
        self.assertEqual(status(rows[:-22]),'no_end')
        self.assertEqual(status(rows[:22]+rows[44:]),'gap')
        self.assertEqual(status(rows[1:]),'count')

if __name__=='__main__':
    unittest.main()
