using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        readonly float[] recovery=new float[6];
        readonly bool[] beaten=new bool[6];
        readonly bool[] paired=new bool[6];

        void CoverageMotion(Game g)
        {
            float t=(float)g.Time;
            bool run=g.State==Phase.Run;
            bool flight=g.State==Phase.Flight;
            int target=g.Throw.Target;
            Vector3 ballAt=World(g.Ball,g.Height);
            System.Array.Clear(paired,0,6);
            if(g.State==Phase.Ready) return;
            for(int j=0;j<6;j++)
            {
                int d=6+j;
                float miss=(float)(g.Time-g.MissedTackle[j]);
                if(run && miss<.8f)
                {
                    float reach=Beat(miss,0,.15f,.26f,.76f);
                    Lower(d,reach*.68f);
                    Tilt(d,42*reach,0,18*reach);
                    HandTo(d,1,ballAt,reach);
                    HandTo(d,-1,ballAt,reach);
                    paired[j]=true;
                }
            }
            for(int i=0;i<5;i++)
            {
                var wr=players[i];
                float gap=float.MaxValue;
                int d=-1;
                for(int j=6;j<12;j++)
                {
                    if(paired[j-6]) continue;
                    float distance=Vector3.Distance(wr.position,players[j].position);
                    if(distance>=gap) continue;
                    gap=distance;
                    d=j;
                }
                if(d<0) continue;
                int back=d-6;
                var db=players[d];
                float side=Mathf.Sign(db.position.x-wr.position.x);
                int near=Vector3.Dot(wr.right,db.position-wr.position)>=0 ? 1 : -1;
                if(g.State==Phase.Live && gap>3.8f && t>.65f)
                {
                    float call=Beat(Mathf.Repeat(t+i*.47f,2.3f),.18f,.38f,.92f,1.21f);
                    Raise(i,-near,call,.09f);
                    Watch(i,World(g.QB,1.8f),call*.83f);
                }
                if(flight && i!=target)
                    Watch(i,ballAt,.72f*Ease(0,.35f,(float)(g.Time-g.Throw.Release)));
                if(i==target && (run || flight && g.SecondsFromArrival>-.36f)) continue;

                // Man corners start with three yards of cushion. Step toward
                // the release, then return to the tracked path as the WR clears.
                if(!run && t<.86f && d==i+6 && gap<3.9f)
                {
                    float jam=Beat(t,.08f,.31f,.44f,.79f)*Ease(3.9f,3.1f,gap);
                    if(jam>.01f)
                    {
                        paired[back]=true;
                        Vector3 axis=(db.position-wr.position).normalized;
                        db.position-=axis*Mathf.Max(0,gap-.89f)*jam;
                        if(roster[d]!=null)
                        {
                            float lunge=Ease(.08f,.32f,t);
                            roster[d].Seek(-axis*(1-lunge)*4,t*2,t,0);
                            roster[d].Action("Protect",.22f+.54f*lunge,jam);
                            roster[d].FinishPose();
                        }
                        db.rotation=Quaternion.Slerp(db.rotation,Face(-axis),jam);
                        Tilt(i,11*jam,side*24*jam,side*9*jam);
                        for(int s=-1;s<=1;s+=2)
                            HandTo(d,s,wr.TransformPoint(-s*.19f,1.37f,.12f),jam);
                        float swat=Beat(t,.27f,.43f,.57f,.84f);
                        HandTo(i,near,db.TransformPoint(Mathf.Lerp(.3f,-.48f,Ease(.31f,.59f,t))*near,1.28f,.36f),swat);
                        continue;
                    }
                }

                float lead=wr.position.z-db.position.z;
                if(!run && lead>.58f && lead<3 && gap<3.4f && !beaten[back])
                {
                    beaten[back]=true;
                    recovery[back]=t;
                }
                if(gap>(run ? 1.55f : 1.21f)) continue;
                paired[back]=true;
                float contact=Ease(run ? 1.55f : 1.21f,.74f,gap);
                if(run)
                {
                    Vector3 direction=db.position-wr.position;
                    wr.rotation=Quaternion.Slerp(wr.rotation,Face(direction),contact);
                    Tilt(i,17*contact,0,0);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 pad=db.position+Vector3.up*1.33f+wr.right*(s*.2f)-wr.forward*.16f;
                        HandTo(i,s,pad,contact);
                    }
                    HandTo(d,-near,wr.TransformPoint(.22f*near,1.25f,.19f),contact);
                }
                else
                {
                    float beat=Mathf.Sin(15*t+i);
                    HandTo(i,near,db.position+Vector3.up*(1.36f+.14f*beat),contact*(.75f+.25f*beat));
                    int arm=Vector3.Dot(db.right,wr.position-db.position)>0 ? 1 : -1;
                    HandTo(d,arm,wr.position+Vector3.up*1.32f,contact*(.75f-.25f*beat));
                }
                float bump=Ease(.84f,.42f,gap);
                Tilt(i,0,-side*12*bump,side*17*bump);
                Tilt(d,0,side*14*bump,-side*15*bump);
            }
            for(int j=0;j<6;j++)
            {
                float age=t-recovery[j];
                if(!beaten[j] || age>.68f || paired[j]) continue;
                float trip=Beat(age,0,.14f,.19f,.6f);
                Lower(6+j,.38f*trip);
                Tilt(6+j,22*trip,28*trip,-14*trip);
                HandTo(6+j,1,players[6+j].TransformPoint(.88f,1.11f,.23f),trip);
            }
            if((run || flight) && !g.WidePass) ReceptionPose(g,target,g.SecondsFromArrival);
            if(run && g.Ball.Y>98.4f && g.SecondsFromArrival>.18f)
                GoalReach(target,Ease(98.4f,100,g.Ball.Y));
        }

        void GoalReach(int slot,float reach)
        {
            int side=roster[slot]!=null ? 1 : -1;
            Tilt(slot,23*reach,0,0);
            HandTo(slot,side,players[slot].position+Vector3.forward*1.06f+Vector3.up*1.08f,reach);
            catchPoint=Vector3.Lerp(catchPoint,Palm(slot,side),reach);
        }

        void ReceptionPose(Game g,int i,float t)
        {
            if(t<-.34f || t>.48f || g.Reception==CatchMove.Normal) return;
            var root=players[i];
            float reach=Beat(t,-.34f,-.055f,.05f,.34f);
            float side=Mathf.Sign(root.position.x);
            Vector3 pocket=catchPoint;
            Vector3 qb=World(g.QB,1.9f);
            switch(g.Reception)
            {
                case CatchMove.Shoulder:
                    Tilt(i,-13*reach,-side*39*reach,0);
                    Watch(i,qb,.76f*reach);
                    pocket=root.TransformPoint(-side*.29f,1.74f,.33f);
                    break;
                case CatchMove.Turn:
                    float turn=Mathf.Clamp(Vector3.SignedAngle(root.forward,qb-root.position,Vector3.up),-124,124);
                    Tilt(i,0,turn*.74f*reach,0);
                    Tilt(i,-9*reach,0,side*12*reach);
                    pocket=root.TransformPoint(.28f*side,1.56f,.37f);
                    break;
                case CatchMove.Toes:
                    Tilt(i,0,0,-side*18*reach);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 foot=root.position+new Vector3(.14f*s,.11f,.19f*s);
                        foot.x=Mathf.Clamp(foot.x,-Game.Side+.24f,Game.Side-.24f);
                        FootTo(i,s,foot,Beat(t,-.24f+s*.065f,-.09f+s*.065f,.16f,.36f));
                    }
                    pocket=root.position+new Vector3(side*.46f,1.47f,.24f);
                    break;
                case CatchMove.Dive:
                    float dive=Beat(t,-.3f,0,.12f,.48f);
                    var waist=Waist(i);
                    waist.rotation=Quaternion.AngleAxis(64*dive,root.right)*waist.rotation;
                    waist.position-=Vector3.up*dive*(.23f+.34f*Ease(0,.13f,t));
                    pocket=root.position+root.forward*1.18f+Vector3.up*Mathf.Lerp(1.02f,.5f,Ease(0,.13f,t));
                    break;
                case CatchMove.Duel:
                    pocket=root.position+Vector3.up*2.06f+root.forward*.2f;
                    Waist(i).position+=Vector3.up*(.19f*reach);
                    if(g.Challenger>=0 && g.PlayOutcome==null)
                    {
                        int d=g.Challenger+6;
                        var db=players[d];
                        Vector3 sep=db.position-root.position;
                        db.position+=sep.normalized*(.72f-sep.magnitude)*reach*.68f;
                        Waist(d).position+=Vector3.up*(.2f*reach);
                        HandTo(d,1,pocket,reach);
                        Watch(d,pocket,reach);
                    }
                    break;
            }
            for(int s=-1;s<=1;s+=2) HandTo(i,s,pocket+root.right*(s*.1f),reach);
            catchPoint=Vector3.Lerp(catchPoint,(Palm(i,-1)+Palm(i,1))*.5f,reach);
        }
    }
}
