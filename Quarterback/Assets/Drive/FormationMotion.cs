using UnityEngine;

namespace Quarterback
{
    sealed partial class Field
    {
        float formedAt,signalAt;
        int signal;
        float ReadyAge => Time.unscaledTime-formedAt;
        float SignalWeight => Beat(Time.unscaledTime-signalAt,0,.14f,.54f,.82f);

        public void Formation()
        {
            System.Array.Clear(beaten,0,beaten.Length);
            formedAt=Time.unscaledTime;
            signalAt=formedAt-10;
            signal=-1;
        }

        public void Signal(int receiver)
        {
            signal=receiver;
            signalAt=Time.unscaledTime;
            formedAt=signalAt-10;
        }

        public Vector3 Marker(int i) => players[i].position;

        void BeforeSnap(Game g)
        {
            float age=ReadyAge;
            bool hurry=g.Match?.Hurry==true;
            float call=SignalWeight;
            for(int i=0;i<(g.Rush==null ? 13 : 21);i++)
            {
                var root=players[i];
                bool offense=i<6 || (i>=13 && i<=16);
                bool line=i==5 || i>=12;
                float wave=Mathf.Sin(3.4f*age+i*2.3f);
                if(offense)
                {
                    Vector3 end=root.position;
                    float side=Mathf.Sign(end.x);
                    Vector3 start=hurry ? end-Vector3.forward*(3+i%3) :
                        new Vector3(i<5 ? (i-2)*1.04f : end.x*.68f,0,g.Line-(i<5 ? 1.42f : .59f));
                    Vector3 delta=end-start;
                    float duration=delta.magnitude/(hurry ? 8.8f : 7.6f);
                    float progress=Mathf.Clamp01((age-(hurry ? 0 : .15f))/Mathf.Max(.1f,duration));
                    if(progress<1)
                    {
                        float turn=Ease(.68f,1,progress);
                        Vector3 path=delta.normalized;
                        Quaternion facing=Quaternion.Slerp(Face(path),root.rotation,turn);
                        if(!hurry)
                        {
                            Quaternion gather=Face(new Vector3(-start.x,0,-.83f));
                            facing=Quaternion.Slerp(gather,facing,Ease(.04f,.39f,age));
                        }
                        float speed=(hurry ? 8.8f : 7.6f*Ease(.08f,.21f,age))*(1-turn);
                        SampleBody(i,Vector3.Lerp(start,end,progress),facing,path*speed,age);
                        continue;
                    }
                    if(i==signal && call>0)
                    {
                        Watch(i,World(g.QB,1.8f),call);
                        Raise(i,side>0 ? -1 : 1,call);
                    }
                    if(line && signal==5 && call>0)
                    {
                        int dir=g.Blocking==Protection.Left || g.Blocking==Protection.DoubleLeft ? -1 : 1;
                        Tilt(i,0,dir*24*call,0);
                        HandTo(i,dir,root.TransformPoint(dir*.7f,1.1f,.4f),call);
                    }
                }
                else if(!line)
                {
                    int dir=root.position.x<0 ? -1 : 1;
                    float point=Beat(Mathf.Repeat(age+i*.54f,4.3f),.1f,.36f,.81f,1.13f);
                    HandTo(i,dir,root.TransformPoint(dir*.94f,1.45f,.15f),point);
                    Tilt(i,0,dir*22*point,0);
                }
                Tilt(i,2*wave,0,2.5f*wave);
                if(!line)
                {
                    float adjust=Beat(Mathf.Repeat(age+i*.73f,5.4f),2,2.28f,2.5f,2.82f);
                    for(int s=-1;s<=1;s+=2)
                        HandTo(i,s,root.TransformPoint(.06f*s,1.15f+.04f*wave,.4f),adjust);
                }
            }
        }

        void CenterSnap(Game g)
        {
            float t=(float)g.Time;
            var center=players[5];
            Vector3 nose=Vector3.forward*(g.Line+.28f)+Vector3.up*.13f;
            float take=Ease(0,.115f,t);
            Vector3 between=Vector3.forward*(g.Line-.64f)+Vector3.up*.56f;
            Vector3 point=Vector3.Lerp(nose,between,take);
            float crouch=1-Ease(.08f,.29f,t);
            if(g.State==Phase.Ready && Mathf.Abs(center.position.z-g.Line)>.18f) crouch=0;
            Lower(5,.63f*crouch);
            Tilt(5,14*crouch,0,0);
            HandTo(5,1,point,crouch);
            ball.gameObject.SetActive(true);
            ball.position=point;
            ball.rotation=Quaternion.Euler(-14,0,540*t);
        }
    }
}
