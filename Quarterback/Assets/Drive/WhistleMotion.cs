using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        void SecondTackler(Game g,Transform runner,float t,float sink)
        {
            int second=-1;
            float best=2.25f;
            Vector3 start=World(g.Ball);
            Vector3 first=World(g.Defense.Players[g.Tackler])-start;
            for(int j=0;j<6;j++)
            {
                if(j==g.Tackler) continue;
                Vector3 offset=World(g.Defense.Players[j])-start;
                if(offset.magnitude>=best || Vector3.Dot(first.normalized,offset.normalized)>.63f) continue;
                second=j;
                best=offset.magnitude;
            }
            if(second<0) return;
            Vector3 from=World(g.Defense.Players[second]);
            Vector3 side=(from-start).normalized;
            float join=Ease(.05f,.37f,t);
            int d=second+6;
            players[d].SetPositionAndRotation(Vector3.Lerp(from,runner.position+side*(.72f+.29f*Ease(.75f,1.18f,t)),join),Face(-side));
            WrapPose(d,runner.position,join*(1-Ease(.75f,1.19f,t)),sink,t,World(g.Defense.Backs[second].Velocity));
        }

        void Whistle(Game g,float t)
        {
            float cheer=Ease(.55f,.94f,t);
            if(cheer<=0) return;
            int target=g.Throw.Target;
            bool safety=g.PlayOutcome==Outcome.Safety || g.Drive.Last==Outcome.Safety;
            bool score=g.PlayOutcome==Outcome.Touchdown;
            if(score || g.StoppedOnDowns)
            {
                for(int i=0;i<5;i++)
                {
                    if(i==target && (score || g.Tackler>=0)) continue;
                    Vector3 start=World(g.Receivers[i]);
                    Vector3 goal=score ? players[target].position+new Vector3((i-2)*.83f,0,-1.1f-i%2*.72f) :
                        start+new Vector3(start.x<0 ? -3 : 3,0,-1);
                    Vector3 path=goal-start;
                    float distance=Mathf.Min(path.magnitude,Mathf.Max(0,t-.55f)*(score ? 6.5f : 2.2f));
                    Vector3 at=start+path.normalized*distance;
                    float speed=Ease(0,.9f,path.magnitude-distance)*(score ? 6.5f : 2.2f);
                    SampleBody(i,at,Face(path),path.normalized*speed,t);
                    if(score) Raise(i,i%2==0 ? 1 : -1,cheer,.09f*Mathf.Sin(13*t));
                    else Tilt(i,12*cheer,0,0);
                }
            }
            if(safety || g.StoppedOnDowns || g.PlayOutcome==Outcome.Interception || g.PlayOutcome==Outcome.Sack)
            {
                for(int j=0;j<6;j++)
                {
                    int d=j+6;
                    if(j==g.ContestDefender || j==g.Tackler) continue;
                    Vector3 start=World(g.Defense.Players[j]);
                    Vector3 toward=World(g.QB)-start;
                    SampleBody(d,start,Face(toward),Vector3.zero,t,true);
                    float pump=.5f+.5f*Mathf.Sin(12*t+j);
                    Raise(d,1,cheer*(.75f+.25f*pump));
                    if(safety || g.StoppedOnDowns) Raise(d,-1,cheer);
                }
            }
            if(g.PlayOutcome==Outcome.Interception)
            {
                int d=g.ContestDefender+6;
                Raise(d,-1,cheer);
                HandTo(d,1,players[d].TransformPoint(.23f,1.18f,.24f),cheer);
                ball.position=Vector3.Lerp(ball.position,roster[d]?.Grip ?? Palm(d,1),cheer);
            }
        }
    }
}
