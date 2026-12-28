using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        Quaternion runnerFacing, defenderFacing;
        float finishCycle;
        float FinishTime => Time.unscaledTime-flightClock;
        bool sack;

        static bool HasFinish(Game game) => game.ContestDefender>=0 || game.Tackler>=0 ||
            game.PlayOutcome==Outcome.Drop || game.PlayOutcome==Outcome.Sideline ||
            game.PlayOutcome==Outcome.Touchdown || game.PlayOutcome==Outcome.Sack ||
            game.PlayOutcome==Outcome.OffTarget || game.PlayOutcome==Outcome.Safety;

        public void AnimateFinish(Game game)
        {
            if (finished || !HasFinish(game)) return;
            if (game.PlayOutcome==Outcome.Sack)
            {
                Sack(game);
                return;
            }
            int target=game.Throw.Target;
            if (!finishStarted)
            {
                finishStarted=true;
                flightClock=Time.unscaledTime;
                previousPass=ball.gameObject.activeSelf ? ball.position : World(game.Ball,game.Height);
                ball.gameObject.SetActive(true);
                halo.gameObject.SetActive(false);
                runnerFacing=players[target].rotation;
                finishCycle=roster[target]?.Cycle ?? (stride[target]+target)/(2*Mathf.PI);
                if (game.Tackler>=0) defenderFacing=players[6+game.Tackler].rotation;
            }
            float duration=game.PlayOutcome==Outcome.Sideline ? .54f :
                game.PlayOutcome==Outcome.Drop ? .96f : ContestDuration;
            if(game.PlayOutcome==Outcome.Touchdown) duration=1.72f;
            else if(game.StoppedOnDowns || game.Converted || game.Tackler>=0 || game.PlayOutcome==Outcome.Interception ||
                game.PlayOutcome==Outcome.Safety) duration=1.32f;
            float elapsed=Mathf.Min(FinishTime,duration);
            if (game.ContestDefender>=0) AnimateContest(game,elapsed);
            else if (game.PlayOutcome==Outcome.OffTarget) MissedPass(game,target,elapsed);
            else if (game.PlayOutcome==Outcome.Drop) DropPass(game,target,elapsed);
            else FinishRun(game,target,elapsed);
            Whistle(game,elapsed);
            finished=elapsed>=duration;
        }

        void Sack(Game game)
        {
            int slot=RushSlot(game.Rush?.FirstLane ?? 2);
            var root=players[slot];
            Vector3 qb=World(game.QB);
            if (!finishStarted)
            {
                finishStarted=sack=true;
                flightClock=Time.unscaledTime;
                halo.gameObject.SetActive(false);
                ball.gameObject.SetActive(false);
                // Input can advance across the deadline before Field.Show runs.
                ShowCenter(game);
                defenderFacing=root.rotation;
            }
            float t=FinishTime;
            float grab=Ease(0,.2f,t), sink=Ease(.12f,.61f,t);
            root.SetPositionAndRotation(qb+Vector3.forward*(.8f-.12f*grab)+Vector3.right*.13f*sink,
                Quaternion.Slerp(defenderFacing,Quaternion.Euler(0,180,0),grab));
            float up=Ease(.56f,.94f,t);
            WrapPose(slot,qb,grab*(1-up),sink*(1-up),t,Vector3.back*(5*(1-up)));
            if(up>0) Raise(slot,1,up);
            Whistle(game,t);
            finished=t>=1.12f;
        }

        void MissedPass(Game game,int slot,float t)
        {
            var root=players[slot];
            Vector3 travel=World(game.Ball-game.QB).normalized;
            Vector3 end=World(game.Ball,game.Height);
            float skip=Mathf.Max(0,t-.44f);
            Vector3 p=end+travel*(8*t-3*t*t);
            p.y=t<.44f ? Mathf.Lerp(end.y,.13f,t*(1.2f+2.44f*t)) :
                .13f+Mathf.Max(0,skip*(2.2f-6*skip));
            ball.position=Vector3.Lerp(previousPass,p,Ease(0,.06f,t));
            ball.rotation=Quaternion.LookRotation(travel)*Quaternion.Euler(640*skip,190*skip,890*t);

            Vector3 velocity=World(game.Velocities[slot]);
            float strideTime=Mathf.Min(t,.46f);
            root.position=World(game.Receivers[slot])+velocity*strideTime*(1-strideTime/.92f);
            float reach=1-Ease(.08f,.44f,t);
            Vector3 goal=Vector3.Lerp(end,p,.28f);
            bool right=root.InverseTransformPoint(goal).x>=0;
            var actor=roster[slot];
            if (actor!=null)
            {
                actor.Seek(velocity*(1-strideTime/.46f),finishCycle+strideTime*1.7f,t,0);
                actor.Action(liveCatch ?? "Catch",.5f+.35f*t,reach);
                actor.FinishPose();
                actor.TrackBall(p,.8f);
                actor.Punch(right,goal,reach);
            }
            else
            {
                PosePlayer(slot,finishCycle*2*Mathf.PI+strideTime*10,velocity*(1-strideTime/.46f),
                    0,false,false,0,p-root.position);
                var r=rigs[slot];
                int k=right ? 1 : 0;
                Reach(r.arm[k],r.forearm[k],r.chest.InverseTransformPoint(goal),right ? 1 : -1,reach);
            }
        }

        // Leave the hands at a fixed sample, independent of render rate.
        void DropPass(Game game,int slot,float time)
        {
            const float release=.09f;
            Vector3 origin=World(game.QB,1.9f);
            Vector3 Pocket(float t)
            {
                var actor=roster[slot];
                if (actor!=null)
                {
                    actor.Seek(Vector3.zero,finishCycle,t,0);
                    actor.Action(liveCatch ?? "Catch",.5f+.38f*t,1-Ease(release,.42f,t));
                    actor.FinishPose();
                    actor.TrackBall(origin,1-Ease(0,.25f,t));
                    return actor.Pocket;
                }
                PosePlayer(slot,finishCycle*2*Mathf.PI,Vector3.zero,0,false,true,
                    Mathf.Min(t,release),origin-players[slot].position);
                var rig=rigs[slot];
                float miss=Ease(release,.5f,t);
                for (int k=0;k<2;k++)
                {
                    float side=2*k-1;
                    Reach(rig.arm[k],rig.forearm[k],new Vector3(.42f*side,.14f,.36f),side,miss);
                }
                rig.helmet.localRotation*=Quaternion.Euler(32*miss,0,0);
                return catchPoint;
            }
            if (!deflected && time>=release)
            {
                swatPoint=Pocket(release);
                deflected=true;
            }
            Vector3 hands=Pocket(time);
            if (!deflected)
            {
                ball.position=Vector3.Lerp(previousPass,hands,Ease(0,release,time));
                return;
            }
            float t=time-release;
            // Solve for first turf contact, then lose most of the vertical speed.
            const float floor=.13f;
            float impact=(1+Mathf.Sqrt(1+20*Mathf.Max(0,swatPoint.y-floor)))/10;
            float bounce=t-impact;
            Vector3 p=swatPoint+(players[slot].right*1.25f+players[slot].forward*.65f)*t;
            p.y=bounce<0 ? swatPoint.y+t*(1-5*t) : floor+Mathf.Max(0,bounce*(1.45f-5*bounce));
            ball.position=p;
            ball.rotation=Quaternion.Euler(570*t,240*t,90*t);
            roster[slot]?.TrackBall(p,Ease(.25f,.5f,time));
        }

        void FinishRun(Game game,int slot,float time)
        {
            bool score=game.PlayOutcome==Outcome.Touchdown;
            bool tackle=game.Tackler>=0;
            var root=players[slot];
            Vector3 velocity=World(game.Velocities[slot]);
            float stop=tackle ? .26f : .52f;
            float u=Mathf.Clamp01(time/stop);
            float distance=Mathf.Min(velocity.magnitude,6)*stop*u*(1-.5f*u);
            float sink=tackle ? Beat(time,.1f,.55f,.72f,1.16f) : 0;
            float lift=score ? Ease(.23f,.68f,time) : 0;
            root.position=World(game.Ball)+velocity.normalized*distance;
            root.rotation=runnerFacing;
            float cycle=finishCycle+distance/2.5f;
            var actor=roster[slot];
            float arrival=game.SecondsFromArrival+time;
            if (actor!=null)
            {
                actor.Seek(velocity*(1-u),cycle,time,0);
                BallSkills(actor,arrival,liveCatch ?? "Catch",World(game.QB,1.9f),true);
                actor.Settle(sink,Ease(.1f,stop,time));
                if (score) actor.Punch(true,root.TransformPoint(.34f,2.15f,.12f),lift);
                if (arrival>=.37f) catchPoint=actor.Grip;
            }
            else
            {
                PosePlayer(slot,cycle*2*Mathf.PI,velocity*(1-u),0,false,true,arrival,World(game.QB)-root.position);
                var r=rigs[slot];
                Vector3 pocket=r.chest.InverseTransformPoint(catchPoint);
                if (tackle) BraceRig(r,sink);
                if (score)
                {
                    pocket=Vector3.Lerp(pocket,new Vector3(-.32f,1.08f,.23f),lift);
                    Reach(r.arm[0],r.forearm[0],pocket,-1,lift);
                }
                catchPoint=r.chest.TransformPoint(pocket);
            }
            if(arrival<.48f)
            {
                root.rotation=runnerFacing;
                ReceptionPose(game,slot,arrival);
            }
            if(score && game.SecondsFromArrival>.18f)
                GoalReach(slot,1-Ease(.09f,.35f,time));
            if (tackle)
            {
                WrapRunner(game,root,time,sink);
                SecondTackler(game,root,time,sink);
            }
            if(game.Converted)
            {
                int free=actor!=null ? -1 : 1;
                HandTo(slot,free,root.position+Vector3.up*1.52f+Vector3.forward*1.12f,Ease(.74f,1.09f,time));
            }
            Carry(slot);
            ball.position=Vector3.Lerp(previousPass,ball.position,Ease(0,.09f,time));
        }

        void WrapRunner(Game game,Transform runner,float time,float sink)
        {
            int slot=game.Tackler+6;
            var root=players[slot];
            Vector3 start=World(game.Defense.Players[game.Tackler]);
            Vector3 approach=World(game.Ball)-start;
            if (approach.sqrMagnitude<.001f) approach=-runner.forward;
            float close=Ease(0,.2f,time);
            root.position=Vector3.Lerp(start,runner.position-approach.normalized*.64f,close);
            root.rotation=Quaternion.Slerp(defenderFacing,Quaternion.LookRotation(approach),close);
            float away=Ease(.74f,1.16f,time);
            root.position-=approach.normalized*(.4f*away);
            WrapPose(slot,runner.position,close*(1-away),sink,time,World(game.Defense.Backs[game.Tackler].Velocity)*(1-away));
            if(game.StoppedOnDowns) Raise(slot,1,away);
        }

        void WrapPose(int slot,Vector3 target,float close,float sink,float time,Vector3 velocity)
        {
            var root=players[slot];
            var actor=roster[slot];
            if (actor!=null)
            {
                actor.Seek(velocity*(1-close),time*2,time,0);
                actor.Action("Bull",.24f+.42f*close,close);
                actor.FinishPose();
                actor.Settle(sink,close);
            }
            else
            {
                PosePlayer(slot,time*12,Vector3.zero,0,true,false,0,Vector3.zero);
                BraceRig(rigs[slot],sink);
            }
            for (int k=0;k<2;k++)
            {
                float side=2*k-1;
                Vector3 hand=target+root.right*(side*.26f)+Vector3.up*(1.04f-.37f*sink);
                if (actor!=null) actor.Punch(k==1,hand,close);
                else
                {
                    var r=rigs[slot];
                    Reach(r.arm[k],r.forearm[k],r.chest.InverseTransformPoint(hand),side,close);
                }
            }
        }

        static void BraceRig(Rig r,float sink)
        {
            if (sink<=0) return;
            r.hips.localPosition-=Vector3.up*(.39f*sink);
            r.chest.localRotation*=Quaternion.Euler(28*sink,0,0);
            for (int k=0;k<2;k++)
            {
                float side=2*k-1;
                Vector3 foot=r.hips.parent.InverseTransformPoint(r.calf[k].TransformPoint(Vector3.down*.41f))+Vector3.up*(.39f*sink);
                Plant(r,k,Vector3.Lerp(foot,new Vector3(.19f*side,.11f,.32f*side),sink),side);
            }
        }

        sealed partial class SummitMotion
        {
            public void Settle(float sink,float planted)
            {
                Vector3 drop=Vector3.down*(.39f*sink);
                hips.position+=drop;
                spine.rotation=Quaternion.AngleAxis(28*sink,Root.right)*spine.rotation;
                left.Settle(Root,-1,planted);
                right.Settle(Root,1,planted);
            }
        }
    }
}
