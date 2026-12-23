using System;
using V=System.Numerics.Vector2;

namespace Quarterback
{
    public enum Protection { Balanced, Left, Right, Interior, Edges, DoubleLeft, DoubleRight }
    public enum Hot { Original, Go, Slant, In, Out, Curl, Post, Corner, Hitch }
    public enum Weather { Clear, Rain, Snow, Wind, Dome }
    public enum Trait { Burner, Possession, Technician, Runner, RedZone, Clutch }

    public sealed partial class Game
    {
        public Protection Blocking { get; private set; }
        public int Play { get; private set; }
        public float LookX;
        public bool Tracking;
        public double FakeUntil { get; private set; }
        public bool Faking => State==Phase.Live && Time<FakeUntil;
        public int Help { get; private set; } = -1;
        readonly float[] attention=new float[5];
        float eyes, fakeSide;
        readonly Hot[] adjustments=new Hot[5];
        public Hot Assignment(int i) => adjustments[i];
        public Action<Game> Capture;
        public float Line;

        public void Adjust(Protection plan)
        {
            if (State!=Phase.Ready || Rush==null) return;
            Blocking=plan;
            Rush.Set(plan);
            Throw=new Gesture(Rush.Contact,Throw.Delay);
        }

        public void Change(int i,Hot hot)
        {
            if (State!=Phase.Ready || i<0 || i>=5) return;
            adjustments[i]=hot;
            float x=Playbook.Starts[i], side=Math.Sign(x);
            Route Cut(float d,float end,float y,Ending type=Ending.Cross) =>
                new Route(runners[i],type,Line,x,new V(x,d),new V(end,y));
            Routes[i]=hot switch
            {
                Hot.Go=>new Route(runners[i],Ending.Vertical,Line,x,new V(x,40)),
                Hot.In=>Cut(8,-side*19,8),
                Hot.Out=>Cut(6,side*25,6),
                Hot.Slant=>Cut(3,x-side*17,17),
                Hot.Post=>Cut(10,-side*7,29),
                Hot.Corner=>Cut(8,side*25,25),
                Hot.Curl=>Cut(10,x-side*2,8,Ending.Curl),
                Hot.Hitch=>new Route(runners[i],Ending.Hitch,Line,x,new V(x,5)),
                _=>Playbook.Build(Play,Line,j=>runners[j])[i]
            };
        }

        public void Pump()
        {
            if (State!=Phase.Live || FakeUntil!=0 || Throw.Target>=0) return;
            FakeUntil=Time+.48;
            fakeSide=LookX;
            Throw.BlockUntil=FakeUntil;
        }

        void Observe(float dt)
        {
            if (!Tracking || State!=Phase.Live) return;
            eyes+=(Math.Clamp(LookX,-1,1)-eyes)*dt*2;
            float pull=eyes*3.8f+(Faking ? fakeSide*6 : 0);
            Defense.Influence(pull,Help,Faking);
        }

        public void Punt()
        {
            if (Match==null || Match.Conversion || State!=Phase.Playbook || Drive.Down!=4) return;
            Match.Punted=true;
            Match.EndDrive(Drive,false,random);
            State=Phase.Resolution;
        }

        public void ClockPlay(bool spike)
        {
            if (Match==null || Match.Conversion || State!=Phase.Playbook || Match.Remaining<=0) return;
            Match.Started=true;
            Match.Stopped=false;
            double remaining=Match.Remaining;
            double stop=Match.Overtime>0 ? 0 : remaining>450 ? 450 : remaining>420 ? 420 :
                remaining>300 ? 300 : remaining>150 ? 150 : remaining>120 ? 120 : 0;
            Match.Tick(Math.Min(spike ? 1 : 2,remaining-stop));
            Finish(spike ? Outcome.Spike : Outcome.Kneel,atBreak:Match.Remaining==stop);
        }
    }
}
