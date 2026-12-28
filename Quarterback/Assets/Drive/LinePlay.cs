using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        static int RushSlot(int lane) => lane==2 ? 12 : 17+(lane<2 ? lane : lane-1);

        void PursueQuarterback(int slot,Vector3 position,Vector3 qb,float time)
        {
            var root=players[slot];
            root.SetPositionAndRotation(position,Quaternion.LookRotation(qb-position));
            Vector3 velocity=root.forward*6.5f;
            if (roster[slot]!=null)
            {
                roster[slot].Seek(velocity,time*2.5f,time,0);
                roster[slot].FinishPose();
            }
            else PosePlayer(slot,time*16,velocity,0,true,false,0,Vector3.zero);
        }

        // The camera occupies the QB slot. Both formations share the center pair.
        void ShowCenter(Game game)
        {
            float time = (float)game.Time;
            if (game.Rush != null)
            {
                // Break off the rush at release so defenders do not pile up on the camera.
                time = Mathf.Min(time,(float)game.Throw.Release);
                for (int lane=0; lane<5; lane++)
                {
                    int o = lane == 2 ? 5 : 13+(lane < 2 ? lane : lane-1);
                    int d = RushSlot(lane);
                    Vector3 line = Vector3.forward*game.Line;
                    Vector3 guard = line+World(game.Rush.At(lane,false,time));
                    Vector3 rusher = line+World(game.Rush.At(lane,true,time));
                    players[o].SetPositionAndRotation(guard,Quaternion.LookRotation(rusher-guard));
                    Block(o,false,time,rusher,lane-2,rush:game.Rush);
                    if (rusher.z < guard.z)
                        PursueQuarterback(d,rusher,World(game.QB),time);
                    else
                    {
                        players[d].SetPositionAndRotation(rusher,Quaternion.LookRotation(guard-rusher));
                        Block(d,true,time,guard,lane-2,rush:game.Rush);
                    }
                }
                LineContact(game,time);
                return;
            }
            time=Mathf.Min(time,(float)game.Throw.Release);
            Vector3 qb = Vector3.forward*(game.Line-6);
            Vector3 a = qb+World(Pocket.At(false,time));
            Vector3 b = qb+World(Pocket.At(true,time));
            // In seven-on-seven the lone rusher slips outside the center
            // during the final second of the fixed sack clock.
            float escape=Ease((float)Gesture.Clock-1.18f,(float)Gesture.Clock-.82f,time);
            if (escape>0)
            {
                Vector3 edge=a+Vector3.right*1.12f;
                float close=Mathf.Clamp01(1+(time-(float)Gesture.Clock)/.82f);
                b=Vector3.Lerp(Vector3.Lerp(b,edge,escape),qb+Vector3.forward*.8f,close);
                players[5].SetPositionAndRotation(a,Quaternion.LookRotation(b-a));
                Block(5,false,time,b,0);
                PursueQuarterback(12,b,qb,time);
                return;
            }
            players[5].SetPositionAndRotation(a,Quaternion.LookRotation(b-a));
            players[12].SetPositionAndRotation(b,Quaternion.LookRotation(a-b));
            Block(5,false,time,b,0);
            Block(12,true,time,a,0);
        }

        void ReplayBlock(ReplayClip clip,int p,float time,Vector3 forward)
        {
            int i = ReplaySlot(p);
            bool defense = p > 10;
            Vector3 here = players[i].position;
            Vector3 opponent = here+forward*2;
            int rushLane=defense ? p-13 : p-8;
            for (int other = defense ? 6 : 11; other <= (defense ? 10 : 14); other++)
            {
                Vector3 candidate = World(clip.At(other,time));
                if ((candidate-here).sqrMagnitude < (opponent-here).sqrMagnitude)
                {
                    opponent = candidate;
                    if (!defense) rushLane=other-13;
                }
            }
            Vector3 facing = Vector3.RotateTowards(forward,(opponent-here).normalized,1.1f,0);
            players[i].rotation = Quaternion.LookRotation(facing);
            Block(i,defense,time,opponent,rushLane,clip,p);
        }

        void Block(int i,bool defense,float time,Vector3 opponent,int lane,ReplayClip clip=null,int p=0,PassRush rush=null)
        {
            if (roster[i]!=null)
            {
                Exchange(roster[i],defense,time,opponent,lane,clip,p,rush);
                return;
            }
            Rig r = rigs[i];
            r.hips.localRotation = Quaternion.identity;
            Transform root = players[i];
            float start = Mathf.SmoothStep(0,1,time/.28f);
            float contact = start*Mathf.Clamp01((1.63f-Vector3.Distance(root.position,opponent))/.45f);
            float beat = time*(5.7f+.37f*lane)+lane*1.8f;
            float effort = Mathf.Sin(beat+(defense ? 0 : -.65f))*contact;
            float twist = Mathf.Sin(beat*.67f)*start;
            float lean = Mathf.Lerp(defense ? 54 : 38,defense ? 25 : 14,start)+effort*(defense ? 6 : -5);
            float height = Mathf.Lerp(defense ? .67f : .72f,defense ? .78f : .82f,start);
            r.hips.localPosition = new Vector3(.046f*twist,height-.043f*effort,0);
            r.chest.localRotation = Quaternion.Euler(lean,twist*(defense ? 23 : 13),-7*twist);
            r.helmet.localRotation = Quaternion.Euler(-lean*.78f,-12*twist,0);

            Vector3 Center(float t)
            {
                t = Mathf.Max(0,t);
                if (rush != null) return World(rush.At(lane+2,defense,t));
                return clip == null ? World(Pocket.At(defense,t)) : World(clip.At(p,t));
            }
            Vector3 center = Center(time);
            for (int k=0; k<2; k++)
            {
                float side = 2*k-1;
                // Alternate short steps with a planted interval. Sampling both
                // endpoints makes scrubbing a replay independent of frame rate.
                float period = (defense ? .39f : .45f)+lane*.017f;
                float step = time/period-k*.5f;
                float last = Mathf.Floor(step);
                float u = Mathf.Clamp01((step-last)/.44f);
                float before = (last+k*.5f)*period;
                Vector3 plant = Vector3.Lerp(Center(before-.28f*period),Center(before+.72f*period),
                    Mathf.SmoothStep(0,1,u));
                Vector3 offset = root.InverseTransformDirection(plant-center);
                offset = Vector3.ClampMagnitude(offset,.25f);
                float lift = .103f*Mathf.Sin(Mathf.PI*u)*start;
                Vector3 ankle = offset+new Vector3(side*.31f,.107f+lift,side*.105f-.045f);
                Plant(r,k,ankle,side);

                // One hand stays on the pads while the other retracts and
                // strikes again. Rushers sweep over the blocker's outside arm.
                float pull = Mathf.Max(0,side*Mathf.Sin(beat+(defense ? 1.2f : 0)));
                float sweep = defense ? pull*pull : 0;
                Vector3 pads = opponent+root.right*side*(defense ? .27f : .17f)
                    +Vector3.up*((defense ? 1.25f : 1.17f)+.35f*sweep)
                    -root.forward*(.39f+.26f*pull);
                Vector3 guard = new Vector3(side*.25f,.27f,.31f);
                Vector3 ready = new Vector3(side*.29f,-.075f,defense && k==0 ? .28f : .04f);
                Vector3 hand = Vector3.Lerp(Vector3.Lerp(ready,guard,start),r.chest.InverseTransformPoint(pads),contact);
                Reach(r.arm[k],r.forearm[k],hand,side,1);
            }
        }

        // Solve each bent leg to its ankle, then counter-rotate the cleat so
        // its sole stays level as the shin angles forward.
        static void Plant(Rig r,int k,Vector3 ankle,float side,float pitch=0,float toeOut=11)
        {
            const float thigh = .46f, shin = .41f;
            Vector3 delta = ankle-r.hips.localPosition-r.thigh[k].localPosition;
            // Shorten a step at full extension instead of lifting the planted sole.
            float maxReach = thigh+shin-.006f;
            float span = Mathf.Sqrt(Mathf.Max(0,maxReach*maxReach-delta.y*delta.y));
            delta = Vector3.ClampMagnitude(new Vector3(delta.x,0,delta.z),span)+Vector3.up*delta.y;
            Vector3 axis = delta.normalized;
            float d = Mathf.Clamp(delta.magnitude,.06f,thigh+shin);
            Vector3 bend = Vector3.ProjectOnPlane(new Vector3(side*toeOut*.036f,0,1),axis).normalized;
            float along = (d*d+thigh*thigh-shin*shin)/(2*d);
            Vector3 knee = axis*along+bend*Mathf.Sqrt(Mathf.Max(0,thigh*thigh-along*along));
            Quaternion upper = Quaternion.FromToRotation(Vector3.down,knee);
            Quaternion lower = Quaternion.FromToRotation(Vector3.down,axis*d-knee);
            r.thigh[k].localRotation = upper;
            r.calf[k].localRotation = Quaternion.Inverse(upper)*lower;
            Quaternion flat = Quaternion.Inverse(lower)*Quaternion.Euler(pitch,side*toeOut,0);
            r.boot[k].SetLocalPositionAndRotation(Vector3.down*shin-flat*(Vector3.down*shin),flat);
        }
    }
}
