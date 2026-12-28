using UnityEngine;
using UnityEngine.Playables;

namespace Quarterback
{
    sealed partial class Field
    {
        // Track indices and visual slots differ in replays (the viewer lends
        // their slot to the QB). Never use the viewer slot to infer a role.
        readonly SummitMotion[] roster = new SummitMotion[22];
        Team homeKit, awayKit;
        bool reverseKit;
        int lastViewer = -1;
        string liveCatch;
        const float ContactTime=.21f, ContestDuration=.82f;
        float flightClock;
        Vector3 previousPass, swatPoint;
        bool finishStarted, deflected, finished;
        public bool FinishPlaying => finishStarted && !finished;
        static float Ease(float a,float b,float value) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,value));

        void PrepareRoster(bool replay,bool fullLine=false)
        {
            liveCatch = null;
            sack = finishStarted = deflected = finished = false;
            lastViewer = -1;
            var prefab = Resources.Load<GameObject>("Summit54");
            if (!prefab || !SummitMotion.Valid(prefab.GetComponent<Animator>())) return;
            for (int i=0; i<(replay ? 22 : fullLine ? 21 : 13); i++)
            {
                if (roster[i]==null)
                {
                    var player = Object.Instantiate(prefab,players[i],false);
                    roster[i] = new SummitMotion(player.GetComponent<Animator>());
                    rigs[i].hips.gameObject.SetActive(false);
                }
                roster[i].SetActive(true);
                if (!replay)
                    Outfit(i,(i>=6 && i<=12) || i>=17,i==5 || i>=12,false,false);
            }
        }

        void Outfit(int i,bool defense,bool line,bool qb,bool back)
        {
            var model=roster[i];
            if (model==null) return;
            var team = defense ? awayKit : homeKit;
            Color ColorOf(string hex)
            {
                ColorUtility.TryParseHtmlString("#"+hex,out var c);
                return c;
            }
            var primary=ColorOf(team?.Primary ?? (defense ? "891732" : "1352A3"));
            var shirt=team!=null && defense!=reverseKit ? ColorOf(White) : primary;
            var helmet=team==null && defense ? ColorOf("BE913F") : primary;
            Vector3 size = line ? new Vector3(1.12f,1.01f,1.10f) :
                qb ? new Vector3(.97f,1.01f,.97f) :
                back ? new Vector3(1,.94f,1.02f) :
                defense && rigs[i].backer ? Vector3.one : new Vector3(.93f,.98f,.94f);
            model.Dress(size,shirt,helmet,qb ? 12 : JerseyNumbers[i]);
        }

        public void ReleaseRoster()
        {
            foreach (var model in roster) model?.Dispose();
        }

        sealed partial class SummitMotion
        {
            Transform palmL,palmR;
            Material jersey,shell;
            int activeAction = -1;
            float actionWeight;
            bool exact;
            float breakStart = -100, breakSign, breakDuration;
            public Transform Root => animation.transform.parent;
            public Vector3 Pocket => (palmL.position+palmR.position)*.5f+Root.forward*.075f;
            public Vector3 Grip => palmR.position+Root.forward*.045f+Vector3.up*.085f;
            public Vector3 ThrowGrip => palmR.position-Root.right*.067f+Root.forward*.07f+Vector3.up*.06f;
            public Vector3 Swipe => palmR.position+Root.forward*.09f;
            public float Cycle => phase;

            void BindPosition(Animator animator)
            {
                palmL=animator.GetBoneTransform(HumanBodyBones.LeftHand);
                palmR=animator.GetBoneTransform(HumanBodyBones.RightHand);
                var shader=Resources.Load<Shader>("Roster");
                foreach (var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mats=skin.sharedMaterials;
                    for (int j=0;j<mats.Length;j++)
                    {
                        if (mats[j].name=="S54_Jersey")
                        {
                            if (!jersey)
                            {
                                jersey=new Material(shader);
                                jersey.SetTexture("_BaseMap",mats[j].GetTexture("_BaseMap"));
                            }
                            mats[j]=jersey;
                        }
                        else if (mats[j].name=="S54_Shell")
                        {
                            if (!shell) shell=new Material(mats[j]);
                            mats[j]=shell;
                        }
                    }
                    skin.sharedMaterials=mats;
                }
            }

            public void Dress(Vector3 size,Color shirt,Color helmet,int number)
            {
                animation.transform.localScale=size/.9144f;
                if (jersey)
                {
                    jersey.SetColor("_BaseColor",shirt);
                    jersey.SetColor("_Print",shirt.grayscale>.57f ? new Color(.04f,.10f,.18f) : Color.white);
                    jersey.SetFloat("_Number",number);
                }
                if (shell) shell.SetColor("_BaseColor",helmet);
            }

            void ClearAction()
            {
                if (activeAction>=0) mixer.SetInputWeight(7,0);
                mixer.SetInputWeight(8,0);
                actionWeight=0;
            }

            public void Action(string name,float time,float weight=1)
            {
                ClearAction();
                int index=System.Array.IndexOf(Names,name);
                if (index<7) throw new System.ArgumentException(name);
                if (index==CarryClip)
                {
                    actionWeight=Mathf.Clamp01(weight);
                    for (int i=0;i<blend.Length;i++) mixer.SetInputWeight(i,blend[i]*(1-actionWeight));
                    mixer.SetInputWeight(8,actionWeight);
                    clips[index].SetTime(time*library[index].length);
                    return;
                }
                if (activeAction!=index)
                {
                    if (activeAction>=0) graph.Disconnect(mixer,7);
                    Connect(index,7);
                    activeAction=index;
                }
                actionWeight=Mathf.Clamp01(weight);
                for (int i=0;i<blend.Length;i++) mixer.SetInputWeight(i,blend[i]*(1-actionWeight));
                clips[index].SetTime(Mathf.Clamp(time,0,.99999f)*clips[index].GetAnimationClip().length);
                mixer.SetInputWeight(7,actionWeight);
            }

            public void Secure(float amount)
            {
                mixer.SetInputWeight(7,1-amount);
                mixer.SetInputWeight(8,amount);
                clips[CarryClip].SetTime(phase*library[CarryClip].length);
            }

            // Explicit replay sampling has no dependency on prior frame, UI
            // playback speed, or the order in which the user visited timestamps.
            public void Seek(Vector3 travel,float cycle,float time,float cut)
            {
                exact=true;
                Sample(Root.InverseTransformDirection(travel),0,cut,true);
                phase=Mathf.Repeat(cycle,1);
                for (int i=0;i<blend.Length;i++)
                    clips[i].SetTime((i==0 ? Mathf.Repeat(time*.5f,1) : phase)*clips[i].GetAnimationClip().length);
            }

            public void LiveBreak(float time,float anticipated,bool defender,bool carrier)
            {
                float intensity=Mathf.Abs(anticipated)>Mathf.Abs(turnRate) ? anticipated : turnRate;
                if (Mathf.Abs(intensity)>145 && time-breakStart>.51f && previousSpeed>1.1f)
                {
                    breakStart=time;
                    breakDuration=defender ? .38f : .46f;
                    breakSign=Mathf.Sign(intensity);
                }
                float u=(time-breakStart)/Mathf.Max(.01f,breakDuration);
                if (u>=0 && u<1)
                    Action((defender ? "Flip" : carrier ? "Juke" : "Break")+(breakSign<0 ? "Left" : "Right"),
                        u,Mathf.Sin(u*Mathf.PI)*.86f);
            }

            public void TrackBall(Vector3 target,float weight)
            {
                var to=Root.InverseTransformDirection(target-head.position);
                float yaw=Mathf.Clamp(Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg,-105,105);
                float pitch=-Mathf.Clamp(Mathf.Atan2(to.y,new Vector2(to.x,to.z).magnitude)*Mathf.Rad2Deg,-31,36);
                if (chest) chest.rotation=Quaternion.AngleAxis(yaw*.43f*weight,Vector3.up)*chest.rotation;
                head.rotation=Quaternion.AngleAxis(yaw*.57f*weight,Vector3.up)
                    *Quaternion.AngleAxis(pitch*weight,head.right)*head.rotation;
            }

            public void LineStep(bool rightFoot,Vector3 shift)
            {
                (rightFoot ? right : left).LineStep(shift);
            }

            // Press into a moving pad target without stretching the arm.
            public void Punch(bool right,Vector3 goal,float weight)
            {
                if (weight<=0) return;
                var hand=right ? palmR : palmL;
                var elbow=hand.parent;
                var upper=elbow.parent;
                Vector3 a=elbow.position-upper.position,b=hand.position-elbow.position;
                var delta=Vector3.Lerp(hand.position,goal,weight)-upper.position;
                Vector3 axis=delta.normalized;
                float d=Mathf.Clamp(delta.magnitude,.08f,a.magnitude+b.magnitude-.006f);
                Vector3 pole=Vector3.ProjectOnPlane(Root.right*(right ? .68f : -.68f)-Vector3.up,axis).normalized;
                float along=(a.sqrMagnitude-b.sqrMagnitude+d*d)/(2*d);
                Vector3 mid=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,a.sqrMagnitude-along*along));
                var orientation=hand.rotation;
                upper.rotation=Quaternion.FromToRotation(a,mid)*upper.rotation;
                elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,axis*d-mid)*elbow.rotation;
                hand.rotation=orientation;
            }
        }

        void BallSkills(SummitMotion actor,float arrival,string style,Vector3 origin,bool possession)
        {
            float reach=Ease(-.36f,-.08f,arrival);
            float carry=possession ? Ease(.18f,.37f,arrival) : 0;
            if (carry>=1) actor.Action("Carry",actor.Cycle);
            else if (reach>0)
            {
                actor.Action(style,.5f+arrival*1.28f,reach);
                if (carry>0) actor.Secure(carry);
            }
            actor.FinishPose();
            actor.TrackBall(origin,Mathf.Lerp(.55f,1,reach)*(1-Ease(-.02f,.26f,arrival)));
            catchPoint=Vector3.Lerp(actor.Pocket,actor.Grip,carry);
        }

        void LiveActor(Game game,int i,Quaternion desired,Vector3 velocity,float distance,bool ready)
        {
            var actor=roster[i];
            float time=(float)game.Time;
            bool defender=i>=6, catchable=game.State==Phase.Flight || game.State==Phase.Run;
            bool target=!defender && i==game.Throw.Target && catchable;
            actor.Track(players[i],desired,velocity,distance,ready);
            if (!defender && time<.36f)
                actor.Action(ready ? "Set" : "Release",time/.36f,1-Ease(.19f,.36f,time));
            float anticipation=0;
            if (!defender && !ready && game.State!=Phase.Run)
            {
                Vector3 future=World(game.Routes[i].At(time+.14f))-players[i].position;
                if (future.sqrMagnitude>.01f) anticipation=Vector3.SignedAngle(velocity,future,Vector3.up)/.14f;
            }
            if (target && game.SecondsFromArrival>=-.36f && game.SecondsFromArrival<.37f)
            {
                BallSkills(actor,game.SecondsFromArrival,liveCatch ?? "Catch",World(game.QB,1.9f),game.State==Phase.Run);
                return;
            }
            bool runner=target && game.State==Phase.Run;
            if (runner) actor.Action("Carry",actor.Cycle);
            if (!ready) actor.LiveBreak(time,anticipation,defender,runner);
            var pass=World(game.Ball,game.Height);
            if (defender && game.State==Phase.Flight)
            {
                float d=Vector3.Distance(players[i].position+Vector3.up*1.5f,pass);
                if (d<2.9f) actor.Action("Swat",.5f-.12f*d,Ease(2.9f,.7f,d));
            }
            actor.FinishPose();
            if (defender) ReactToFake(game,i);
            if (runner) catchPoint=actor.Grip;
            if (target && !runner) actor.TrackBall(pass,.55f*Ease(-.88f,-.36f,game.SecondsFromArrival));
            if (defender && game.State==Phase.Flight) actor.TrackBall(pass,.57f);
        }

        void ReactToFake(Game game,int slot)
        {
            if (!game.Faking || !game.Defense.Backs[slot-6].BitOnFake) return;
            float t=1-(float)(game.FakeUntil-game.Time)/.48f;
            float bite=Ease(0,.4f,t)*(1-Ease(.48f,1,t));
            var root=players[slot];
            Vector3 qb=World(game.QB,1.8f);
            Vector3 hand=root.position+Vector3.up*1.77f+(qb-root.position).normalized*.45f;
            if (roster[slot]!=null)
            {
                roster[slot].TrackBall(qb,.8f*bite);
                roster[slot].Punch(true,hand,bite);
            }
            else
            {
                var r=rigs[slot];
                r.chest.localRotation*=Quaternion.Euler(14*bite,0,0);
                Reach(r.arm[1],r.forearm[1],r.chest.InverseTransformPoint(hand),1,bite);
            }
        }

        void ReadPass(Game game)
        {
            if (game.State!=Phase.Flight) return;
            int target=game.Throw.Target;
            if (liveCatch==null || game.SecondsFromArrival<-.36f)
            {
                bool covered=false;
                foreach (var d in game.Defense.Players)
                    if ((d-game.Receivers[target]).Length()<1.9f) covered=true;
                liveCatch=covered ? "Traffic" : game.Kind==Pass.Lob ? "HighCatch" :
                    game.Kind==Pass.Bullet && game.Velocities[target].Length()<3 ? "LowCatch" : "Catch";
            }
        }

        // Sample the contact pose even when a frame skips over the hit.
        Vector3 ContestPose(int slot,bool pick,float elapsed)
        {
            float reach=Ease(0,ContactTime,elapsed);
            float secure=Ease(ContactTime,ContestDuration,elapsed);
            var actor=roster[slot];
            if (actor!=null)
            {
                float phase=elapsed<ContactTime ? Mathf.Lerp(.28f,.5f,elapsed/ContactTime)
                    : Mathf.Lerp(.5f,1,(elapsed-ContactTime)/(ContestDuration-ContactTime));
                actor.Seek(Vector3.zero,0,0,0);
                actor.Action(pick ? "Pick" : "Swat",phase,Ease(0,.09f,elapsed));
                actor.FinishPose();
                return pick ? actor.Pocket : actor.Swipe;
            }

            // Procedural rig uses the same jump, contact and landing beats.
            var rig=rigs[slot];
            PosePlayer(slot,stride[slot]+slot,Vector3.zero,0,true,false,0,Vector3.zero);
            float jump=reach*(1-Ease(ContactTime,.56f,elapsed));
            rig.hips.localPosition+=Vector3.up*(.24f*jump);
            rig.chest.localRotation=Quaternion.Euler(20-32*reach+24*secure,
                (pick ? -32 : 38)*secure,0);
            Vector3 hand=Vector3.Lerp(new Vector3(pick ? 0 : .31f,.84f,.4f),
                pick ? new Vector3(-.16f,.28f,.23f) : new Vector3(-.28f,.24f,.36f),secure);
            for (int k=pick ? 0 : 1;k<2;k++)
            {
                float side=2*k-1;
                Vector3 offset=pick ? Vector3.right*(side*.11f) : Vector3.zero;
                Reach(rig.arm[k],rig.forearm[k],hand+offset,side,reach);
            }
            return rig.chest.TransformPoint(hand);
        }

        void AnimateContest(Game game,float elapsed)
        {
            int slot=game.ContestDefender+6;
            bool pick=game.PlayOutcome==Outcome.Interception;
            bool missed=!double.IsNegativeInfinity(game.MissedPick[game.ContestDefender]);
            if (!pick && !deflected && elapsed>=ContactTime)
            {
                swatPoint=ContestPose(slot,missed,ContactTime);
                deflected=true;
            }
            Vector3 hit=ContestPose(slot,pick || missed,Mathf.Min(elapsed,ContestDuration));
            if(missed)
            {
                float open=Ease(ContactTime,.42f,elapsed);
                for(int s=-1;s<=1;s+=2)
                    HandTo(slot,s,players[slot].TransformPoint(s*.56f,1.62f,.39f),open);
            }
            ball.position=Vector3.Lerp(previousPass,hit,Ease(0,ContactTime,elapsed));
            if (deflected)
            {
                float away=elapsed-ContactTime;
                Vector3 p=swatPoint-players[slot].right*(away*3.8f)
                    +Vector3.up*(away*(.45f-6.4f*away));
                p.y=Mathf.Max(.13f,p.y);
                ball.position=p;
                ball.rotation=Quaternion.Euler(720*away,420*away,165*away);
            }
        }
    }
}

namespace Quarterback
{
    sealed partial class Field
    {
        void ReplayActor(ReplayClip clip,int p,int slot,float t,Vector3 velocity,float strideAngle,float cut)
        {
            var actor=roster[slot];
            float cycle=strideAngle/(2*Mathf.PI);
            float arrival=t-clip.caught;
            float release=t-clip.release;
            var origin=World(clip.At(0,clip.release),1.95f);
            var destination=World(clip.At(clip.target,clip.caught),1.46f);
            if (p==0)
            {
                var aim=destination-origin;
                aim.y=0;
                if (aim.sqrMagnitude>.01f)
                    actor.Root.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.LookRotation(aim),Ease(-.56f,-.1f,release));
                actor.Seek(velocity,cycle,t,0);
                if (release<-.50f) actor.Action("Drop",Mathf.Repeat(t*1.73f,1),1-Ease(-.64f,-.5f,release));
                else if (release<.48f) actor.Action("Pass",.625f+release*1.25f,Ease(-.50f,-.36f,release)*(1-Ease(.28f,.48f,release)));
                actor.FinishPose();
                return;
            }
            actor.Seek(velocity,cycle,t,cut);
            if (p==clip.target && arrival>=-.36f && arrival<.37f)
            {
                // Tracking data has no hand height. Infer the catch family
                // from nearby coverage, flight time and the target's depth.
                bool traffic=false;
                for (int d=11;d<22;d++)
                    if ((clip.At(d,clip.caught)-clip.At(p,clip.caught)).Length()<1.5f) traffic=true;
                string style=traffic ? "Traffic" : clip.caught-clip.release>1.65f ? "HighCatch" :
                    clip.At(p,clip.caught).Y<clip.At(6,0).Y+2 ? "LowCatch" : "Catch";
                BallSkills(actor,arrival,style,origin,true);
                return;
            }
            bool carrier=p==clip.target && arrival>=.37f;
            if (p<=10 && t<.36f)
                actor.Action("Release",t/.36f,1-Ease(.19f,.36f,t));
            else if (carrier)
                actor.Action("Carry",actor.Cycle);
            // Compare headings on either side of a break, including the step
            // before the new direction. No frame-history hysteresis on seeks.
            Vector3 before=World(clip.At(p,t)-clip.At(p,t-.29f));
            Vector3 after=World(clip.At(p,t+.29f)-clip.At(p,t));
            float angle=Vector3.SignedAngle(before,after,Vector3.up);
            float intensity=Ease(15,65,Mathf.Abs(angle))*Ease(.1f,.45f,Mathf.Min(before.magnitude,after.magnitude));
            if (intensity>.005f)
            {
                float u=Mathf.Clamp01(Vector3.Angle(before,velocity)/Mathf.Max(1,Mathf.Abs(angle)));
                actor.Action((p>10 ? "Flip" : carrier ? "Juke" : "Break")+(angle<0 ? "Left" : "Right"),u,intensity);
            }
            if (p>10 && release>=0 && Mathf.Abs(arrival)<.32f)
            {
                float gap=(clip.At(p,clip.caught)-clip.At(clip.target,clip.caught)).Length();
                float weight=Ease(1.8f,.5f,gap)*Ease(.32f,.08f,Mathf.Abs(arrival));
                if (weight>.01f) actor.Action("Swat",.5f+arrival*1.55f,weight);
            }
            actor.FinishPose();
            if (carrier) catchPoint=actor.Grip;
            if (p==clip.target && release>=0 && arrival<-.36f)
                actor.TrackBall(origin,.55f*Ease(-.88f,-.36f,arrival));
            if (p>10 && release>=0 && arrival<0)
                actor.TrackBall(Vector3.Lerp(origin,destination,release/(clip.caught-clip.release)),.55f);
        }

        // The same lane and clock drive both halves of an exchange.
        void Exchange(SummitMotion model,bool defense,float time,Vector3 opponent,int lane,ReplayClip clip,int track,PassRush rush)
        {
            var root=model.Root;
            float distance=Vector3.Distance(root.position,opponent);
            float pressure=Ease(1.68f,1.07f,distance);
            float period=1.04f+.033f*Mathf.Abs(lane);
            float cycle=Mathf.Max(0,time-.05f)/period;
            Vector3 Path(float clock)
            {
                clock=Mathf.Max(0,clock);
                if (rush!=null) return World(rush.At(lane+2,defense,clock));
                return clip==null ? World(Pocket.At(defense,clock)) : World(clip.At(track,clock));
            }
            int move=(Mathf.FloorToInt(cycle)+lane+6)%3;
            float beat=Mathf.Repeat(cycle,1);
            float engage=Ease(.03f,.31f,time);
            model.Seek(Vector3.zero,0,time,0);
            string action=defense ? (move==0 ? "Bull" : move==1 ? "Swim" : "Rip")
                                  : (move==0 ? "Anchor" : "Protect");
            model.Action(action,beat,.67f+.33f*pressure);
            model.FinishPose();
            float strike=Ease(.07f,.41f,beat)*(1-Ease(.57f,.91f,beat));
            float bind=pressure*engage*(.42f+.58f*strike);
            for (int k=0;k<2;k++)
            {
                bool right=k==1;
                // Recover left at .25 and right at .75 of the shared beat.
                // During support, cancel the root travel since the last plant.
                float local=cycle-(right ? .5f : 0);
                float whole=Mathf.Floor(local);
                float start=.05f+period*(whole+(right ? .5f : 0));
                var support=Vector3.Lerp(Path(start-.27f*period),Path(start+.73f*period),
                    Ease(.01f,.49f,local-whole));
                model.LineStep(right,(support-Path(time))*engage);
                if (right && defense && move!=0) continue;
                float outside=defense ? .275f : .17f;
                Vector3 pad=opponent+root.right*(right ? outside : -outside)
                    +Vector3.up*(defense ? 1.37f : 1.27f)-root.forward*.31f;
                model.Punch(right,pad,bind);
            }
        }
    }
}
