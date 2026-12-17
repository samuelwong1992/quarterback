import unittest
from build_library import at, estimate, make_clip, stage, tracking_window


class ReplayLibraryTests(unittest.TestCase):
    def test_categories(self):
        self.assertEqual(stage('2016_21_NE_ATL'),(0,'Super Bowl LI'))
        self.assertEqual(stage('2023_21_KC_BAL'),(1,'AFC Championship'))
        self.assertEqual(stage('2019_18_TEN_NE'),(2,'Wild Card'))
        self.assertEqual(stage('2022_18_DET_GB'),(3,'Regular Season W18'))

    def test_no_extrapolation(self):
        track = [(100,0,4),(500,8,2)]
        self.assertEqual(at(track,300),(4,3))
        for t in (0,600):
            with self.assertRaises(ValueError):
                at(track,t)

    def test_missing_receiver_frame(self):
        p = dict(game_id='2023_01_DET_KC',posteam='DET',defteam='KC',
                 passer_jersey_number='0',receiver_jersey_number='1',qtr='1',
                 time='12:00',game_date='2023-09-07',passer_player_name='QB',
                 receiver_player_name='WR',yards_gained='4',pass_touchdown='0',play_id='5')
        roster = {str(i):('DET' if i<11 else 'KC',str(i),'QB' if i==0 else 'WR') for i in range(22)}
        tracks = {i:[(0,30,20),(200,31,20),(400,32,20),(600,33,20)] for i in roster}
        tracks['1'].pop(1)
        clip = make_clip(p,roster,tracks,300,600,1,'sample')
        self.assertEqual(clip['xy'][2*44+3],21)
        self.assertEqual(clip['maxIntervalMs'],400)
        self.assertTrue(clip['interpolated'])
        self.assertFalse(clip['fullPlay'])
        full = make_clip(p,roster,tracks,100,250,1,'sample',600,'tackle',200)
        self.assertTrue(full['fullPlay'])
        self.assertTrue(full['interpolated'])
        self.assertEqual(full['caught'],.25)
        self.assertEqual(full['times'],[0,.1,.2,.25,.3,.4,.5,.6])
        tracks['1'].insert(1,(200,31,20))
        score = make_clip(p,roster,tracks,100,250,1,'sample',250,'touchdown',200)
        self.assertTrue(score['fullPlay'])
        self.assertFalse(score['interpolated'])
        self.assertEqual(score['caught'],score['times'][-1])
        tracks['2'].pop()
        partial = make_clip(p,roster,tracks,100,250,1,'sample',600,'tackle',200)
        self.assertFalse(partial['fullPlay'])
        self.assertFalse(partial['interpolated'])
        self.assertEqual(partial['times'][-1],.4)
        tracks['1'].pop(1)
        tracks['1'].pop(1)
        with self.assertRaisesRegex(ValueError,'gap'):
            make_clip(p,roster,tracks,300,600,1,'sample')

    def test_grade_only_retained_source_frames(self):
        # Variable archive cadence with no missing players.
        both = [(t,40,20) for t in (0,100,300,500,600,700,800,900,1000)]
        tracks = {'a':both,'b':both.copy()}
        self.assertEqual(tracking_window(tracks,tracks,250,650,300),(650,200,False))
        # A player goes missing for just one frame near the whistle.
        tracks['b'].pop(5)
        self.assertEqual(tracking_window(tracks,tracks,250,650,300),(650,200,True))
        # An unbridgeable gap cuts the replay back to the last real point.
        tracks['b'] = both[:3]+both[-1:]
        self.assertEqual(tracking_window(tracks,tracks,250,950,300),(300,200,False))
        with self.assertRaises(ValueError):
            tracking_window(tracks,tracks,350,950,300)

    def test_ambiguous_catch_depth(self):
        p = dict(air_yards='10',yardline_100='80',play_id='123')
        with self.assertRaisesRegex(ValueError,'ambiguous'):
            estimate(p,[],[(2000,39,20),(2050,41,20),(2100,39,20),(2150,41,20)],1)
