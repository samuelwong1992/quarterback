using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public sealed partial class Game
    {
        public const float Side = 80f / 3;
        public const double DropChance = .015;
        public Phase State { get; private set; }
        public Series Drive { get; private set; }
        public Gesture Throw { get; private set; }
        public Defense Defense { get; private set; }
        readonly Route[][] cards = new Route[Playbook.Names.Length][];
        float cardSpot = float.NaN;

        public Route[] Card(int play)
        {
            if (cardSpot != Drive.Spot)
            {
                cardSpot = Drive.Spot;
                Array.Clear(cards, 0, cards.Length);
            }
            return cards[play] ??= Playbook.Build(play, cardSpot, receiver ?? Movement.Receiver);
        }

        public Route[] Routes { get; private set; }
        public readonly V[] Receivers = new V[5];
        public bool Eleven;
        public PassRush Rush { get; private set; }
        public V QB { get; private set; }
        public V Ball { get; private set; }
        public float Height { get; private set; }
        public double Time { get; private set; }
        public int Tackler { get; private set; } = -1;
        public Outcome? PlayOutcome { get; private set; }
        public int ContestDefender { get; private set; } = -1;
        public Pass Kind { get; private set; }
        readonly Random random, physics;
        readonly Movement[] runners = new Movement[5];
        V landing, origin;
        public bool WidePass { get; private set; }
        bool Misses(V target) => Match!=null && (Math.Abs(landing.X)>=Side || landing.Y>109 ||
            V.Distance(landing,target)>1.05f);
        double simulated, arrival;
        public float SecondsFromArrival => (float)(Time - arrival);
        float arc;
        readonly float[] closest = new float[6], reachHeight = new float[6];

        readonly Movement receiver, coverage;
        public readonly V[] Velocities = new V[5], Facing = new V[5];

        // Explicit profiles keep a side fixed for tuning and scripted checks.
        public Game(int seed, Movement receiver = null, Movement coverage = null)
        {
            random = new Random(seed);
            physics = new Random(seed ^ 0x513C782D);
            this.receiver = receiver;
            this.coverage = coverage;
        }

        Series savedDrive;
        public Match Match { get; private set; }
        Series scoringDrive;
        public bool CanKick => Match != null && !Match.Conversion && State==Phase.Playbook &&
            Match.Remaining>0;
        public bool BetweenDrives => Match != null && State == Phase.Resolution &&
            (Drive.Over || Match.Kicked || Match.Punted || Match.SecondHalfKick);

        public void ChooseTeams()
        {
            if (State == Phase.Menu) State = Phase.Teams;
        }

        public void StartMatch(Team home, Team away, Career career = null)
        {
            if (State != Phase.Teams && !(State == Phase.Result && Match != null)) return;
            if (Match == null) savedDrive = Drive;
            Array.Clear(attention,0,5);
            Match = new Match(home,away,career);
            Start();
        }

        public void TickMatch(double seconds,bool stopAtHalf=false)
        {
            if (Match == null || State == Phase.Result || seconds <= 0) return;
            if (Match.Conversion || Match.Career!=null && !Match.Started) return;
            if (!Match.Watching && (State==Phase.Ready || State==Phase.Playbook || State==Phase.Resolution))
            {
                if (Match.Stopped) return;
                if (Match.Hurry) seconds*=.55;
            }
            if (BetweenDrives && !Match.Watching) return;
            if(stopAtHalf && Match.Remaining>300 && !Match.Watching)
                seconds=Math.Min(seconds,Match.Remaining-300);
            Match.Tick(seconds);
            if (Match.Watching) return;
            if (Match.Remaining > 0 || State == Phase.Live || State == Phase.Flight || State == Phase.Run)
                return;
            if (!BetweenDrives) Match.Record(Drive);
            EndPeriod();
        }

        void EndPeriod()
        {
            if (Match.ExtendTie())
            {
                Match.BeginDrive();
                StartDrive(20);
            }
            else
            {
                Match.Finalized=true;
                State=Phase.Result;
            }
        }

        public void SecondHalf()
        {
            if(Match==null || Match.Remaining!=300 || Match.Watching || Match.Conversion ||
                Match.SecondHalfKick || State==Phase.Live || State==Phase.Flight || State==Phase.Run) return;
            if(!BetweenDrives) Match.Record(Drive);
            Match.ReceiveKickoff(random);
            State=Phase.Resolution;
        }

        public void Kick()
        {
            if (!CanKick) return;
            Match.Started=true;
            Match.Missed=random.NextDouble()>=Match.KickOdds(Drive.Spot);
            Match.EndDrive(Drive,true,random);
            State = Phase.Resolution;
        }

        public bool CanResume => Drive != null && !Drive.Over;

        public void Home()
        {
            if (State != Phase.Playbook && State != Phase.Result && State != Phase.LiveIt && State != Phase.Teams) return;
            if (Match != null)
            {
                Drive = savedDrive;
                savedDrive = null;
                Match = null;
            }
            State = Phase.Menu;
        }

        public void PlayNow()
        {
            if (State != Phase.Menu) return;
            if (CanResume) State = Phase.Playbook;
            else Start();
        }

        public void LiveIt()
        {
            if (State == Phase.Menu) State = Phase.LiveIt;
        }

        public void Start() => StartDrive(20);

        void StartDrive(int spot)
        {
            Drive = new Series(spot);
            Defense = null;
            Array.Clear(Velocities,0,5);
            Array.Clear(Facing,0,5);
            State = Phase.Playbook;
        }

        public void Select(int play, Coverage? shell = null)
        {
            float spot = Line = Drive.Spot;
            Play=play;
            Blocking=Protection.Balanced;
            FakeUntil=eyes=fakeSide=0;
            Array.Clear(adjustments,0,5);
            Help=-1;
            if (Match!=null)
                for (int j=0;j<5;j++) if (attention[j]>=2.3f) Help=j;
            // Preview cards use baseline timing and never consume a roll.
            for (int i = 0; i < runners.Length; i++)
                runners[i] = receiver ?? Match?.Home?.ReceiverProfile(i,spot,Match?.Remaining ?? 600) ?? Movement.Receiver.Roll(physics);
            Routes = Playbook.Build(play, spot, i => runners[i]);
            Coverage look = shell ?? (Match!=null && random.Next(100)<40 ? Match.Preferred :
                Help>=0 && random.Next(2)==0 ? Coverage.One : (Coverage)random.Next(6));
            Defense = new Defense(look, spot,
                coverage ?? Movement.Coverage, coverage == null ? physics : null, coverage == null ? Match?.Away.Backs : null);
            for (int i = 0; i < 5; i++)
            {
                Receivers[i] = Routes[i].Sample(0,out Velocities[i]);
                Facing[i] = V.UnitY;
            }
            QB = Ball = new V(0, spot - 3);
            Rush = Eleven ? new PassRush(physics,Match?.Home?.Protection ?? 82,Match?.Away.Rush ?? 82) : null;
            Height = 2;
            ResetMotion();
            ContestDefender = -1;
            PlayOutcome = null;
            WidePass = false;
            Tackler = -1;
            Throw = new Gesture(Rush?.Contact ?? Gesture.Clock,Match?.Career?.Windup ?? Gesture.Windup);
            for (int i = 0; i < closest.Length; i++) closest[i] = float.PositiveInfinity;
            simulated = Time = 0;
            State = Phase.Ready;
        }

        double snappedAt;

        public void Snap(double timestamp = 0)
        {
            if (State != Phase.Ready) return;
            if (Match!=null) Match.Started=true;
            if (Match!=null) Match.Stopped=false;
            snappedAt = timestamp;
            State = Phase.Live;
        }

        // Input System event times and realtimeSinceStartup use the same time base.
        public void AdvanceTo(double timestamp)
        {
            AdvanceUntil(timestamp - snappedAt);
        }

        public void Continue()
        {
            if (State != Phase.Resolution || Match?.Watching == true) return;
            if (BetweenDrives)
            {
                StartDrive(Match.NextSpot);
                Match.BeginDrive();
            }
            else State = Drive.Over ? Phase.Result : Phase.Playbook;
        }

        void Finish(Outcome outcome, float spot = 0,bool atBreak=false)
        {
            // Preserve the on-field result even when conversion scoring restores another drive.
            PlayOutcome = outcome == Outcome.Tackle || outcome == Outcome.Sideline
                ? spot >= 100 ? Outcome.Touchdown : spot <= 0 ? Outcome.Safety : outcome
                : outcome;
            if (Match?.Conversion==true)
            {
                bool good=(outcome==Outcome.Tackle || outcome==Outcome.Sideline) && spot>=100;
                Match.Conversion=false;
                Match.Bonus+=good ? 1 : -1;
                Match.ConversionResult=good ? "TOUCHDOWN +8" : "TOUCHDOWN +6";
                Drive=scoringDrive;
                Match.EndDrive(Drive,false,random);
                if (Match.Remaining==0) EndPeriod();
                else State=Phase.Resolution;
                return;
            }
            if (Match!=null && (outcome==Outcome.Tackle || outcome==Outcome.Sideline))
                Match.Receptions[Throw.Target]++;
            if (Match!=null)
            {
                for (int i=0;i<5;i++) attention[i]=attention[i]*.8f+(i==Throw?.Target && outcome!=Outcome.Sack && outcome!=Outcome.Kneel && outcome!=Outcome.Spike ? 1 : 0);
                if (outcome==Outcome.Sack) Match.Lost+=Math.Min(6,Drive.Spot);
            }
            int down=Drive.Down;
            Drive.Resolve(outcome, spot, landing.Y,Match!=null);
            Converted=!Drive.Over && Drive.Down==1 && (outcome==Outcome.Tackle || outcome==Outcome.Sideline);
            StoppedOnDowns=down==4 && Drive.Over && Drive.Last!=Outcome.Interception &&
                Drive.Last!=Outcome.Touchdown && Drive.Last!=Outcome.Safety;
            Match?.AfterPlay(Drive.Last,atBreak);
            if (Match?.GoTwo==true && Drive.Last==Outcome.Touchdown)
            {
                scoringDrive=Drive;
                Match.Conversion=true;
                StartDrive(98);
                return;
            }
            if (Drive.Over) Match?.EndDrive(Drive,false,random,Ball.Y);
            if (Match?.Remaining == 0)
            {
                if (!Drive.Over) Match.Record(Drive);
                EndPeriod();
                return;
            }
            State = Phase.Resolution;
        }

        public V DropPosition(double seconds)
        {
            float drop = Math.Clamp((float)seconds/1.15f,0,1);
            return new V(0,Drive.Spot-3-3*drop*drop*(3-2*drop));
        }

        void Launch()
        {
            Kind = Throw.Type;
            float speed = Kind == Pass.Bullet ? 35 : Kind == Pass.Touch ? 25 : 18;
            Career qb = Match?.Career;
            origin=QB;
            if (qb!=null)
            {
                speed*=qb.Velocity;
                origin.X+=qb.LeftHanded ? -.32f : .32f;
            }
            Route route = Routes[Throw.Target];
            // Find where the expanding travel radius intersects the route, even across cuts.
            // Even the far corner from a QB backed up at -6 is within this radius.
            float lo = 0, hi = new V(Side,114).Length()/speed;
            for (int i = 0; i < 18; i++)
            {
                float mid = (lo + hi) / 2;
                V point = route.At((float)simulated + mid);
                if (V.Distance(origin, point) > speed * mid) lo = mid;
                else hi = mid;
            }
            V intended = route.At((float)simulated + hi);
            landing = intended;
            arrival = simulated + hi;
            arc = Math.Min(1, hi) * (Kind == Pass.Bullet ? .65f : Kind == Pass.Touch ? 3 : 7);
            if (qb!=null)
            {
                if (Kind==Pass.Touch) arc*=1+(qb.Skills[6]-75)*.009f;
                float depth=landing.Y-Drive.Spot;
                float pressure=Math.Clamp(1.25f-(float)(Throw.Limit-Time),0,1);
                float spread=(100-qb.Accuracy(depth))*.018f*(1+Math.Clamp(depth/20,0,2))
                    +pressure*(100-qb.Skills[5])*.035f;
                spread*=1-qb.Chemistry[Throw.Target]*.0025f;
                float angle=(float)physics.NextDouble()*2*MathF.PI;
                V offset=new V(MathF.Cos(angle),MathF.Sin(angle));
                landing+=offset*(spread*(float)physics.NextDouble());
            }
            if (Match?.Conditions==Weather.Wind) landing.X+=Match.Wind*hi*hi*.14f;
            WidePass=Misses(intended);
            route.Sample((float)arrival,out V speedAtCatch);
            Reception=CatchFor(landing,landing-intended,speedAtCatch,landing.Y-Line,Kind,false);
            State = Phase.Flight;
        }

        public static Outcome? Contest(float distance, float height, double roll)
        {
            if (height > 2.8f || distance > 1.05f) return null;
            if (distance < .62f && height < 2.45f && roll < .72) return Outcome.Interception;
            if (distance < .78f || roll < .56) return Outcome.Batted;
            return null;
        }

        // Give coverage time to read the flight. Lead only along the released pass,
        // never beyond the catch point. The nearby trigger still uses the actual ball.
        public static V ProjectFlight(V origin, V ball, V destination, float duration)
        {
            float read = Math.Clamp((V.Distance(origin,ball)-8)/15,0,1);
            V advance = (destination-origin)*(.15f*read/duration);
            return advance.LengthSquared() >= V.DistanceSquared(ball,destination) ? destination : ball+advance;
        }

        void Flight()
        {
            float t = (float)((simulated - Throw.Release) / (arrival - Throw.Release));
            ReadArrival();
            Ball = V.Lerp(origin, landing, t);
            Height = 2 - .55f * t + 4 * arc * t * (1 - t);
            for (int i = 0; i < closest.Length; i++)
            {
                float distance = V.Distance(Ball, Defense.Players[i]);
                if (distance < closest[i] && Height <= 2.8f)
                {
                    closest[i] = distance;
                    reachHeight[i] = Height;
                    if (simulated < arrival) continue;
                }
                if (closest[i] > 1.05f || closest[i] < 0) continue;
                Outcome? hit = Contest(closest[i], reachHeight[i], random.NextDouble());
                if (hit==Outcome.Batted && closest[i]<.62f && reachHeight[i]<2.45f)
                    MissedPick[i]=Time;
                closest[i] = -1;
                if (hit.HasValue)
                {
                    ContestDefender = i;
                    Finish(hit.Value);
                    return;
                }
            }
            if (simulated < arrival) return;
            if (Misses(Receivers[Throw.Target]))
            {
                Finish(Outcome.OffTarget);
                return;
            }
            double drop=DropChance;
            var club=Match?.Home;
            if (club!=null)
            {
                if (Match?.Conditions==Weather.Rain) drop+=.025;
                if (Match?.Conditions==Weather.Snow) drop+=.012;
                if (club.Role(Throw.Target)==Trait.Possession) drop*=.35;
            }
            if (random.NextDouble() < drop) { Finish(Outcome.Drop); return; }
            State = Phase.Run;
            Defense.Possession();
            Run(0);
        }

        // Spot the runner at the sideline, even if one simulation step crosses
        // both the boundary and the goal line. The first crossing decides the play.
        public static V LimitRun(V from, V to)
        {
            if (Math.Abs(to.X) < Side) return to;
            float edge = Math.Sign(to.X) * Side;
            float t = (edge - from.X) / (to.X - from.X);
            return new V(edge, from.Y + (to.Y - from.Y) * t);
        }

        void Run(float dt)
        {
            V previous = Velocities[Throw.Target];
            Movement carrier = runners[Throw.Target];
            V velocity = carrier.Steer(previous,V.UnitY,carrier.Carrier,dt);
            Ball = LimitRun(Ball, Ball + (previous+velocity)*(.5f*dt));
            Height = 1.1f;
            Receivers[Throw.Target] = Ball;
            Velocities[Throw.Target] = velocity;
            if (velocity.LengthSquared() > .001f) Facing[Throw.Target] = V.Normalize(velocity);
            if (Math.Abs(Ball.X) >= Side) { Finish(Outcome.Sideline, Ball.Y); return; }
            if (Ball.Y <= 0 || Ball.Y >= 100) { Finish(Outcome.Tackle, Ball.Y); return; }
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < Defense.Players.Length; i++)
            {
                float distance = V.Distance(Ball, Defense.Players[i]);
                if (pursuitGap[i]<1.92f && distance>pursuitGap[i] && distance>1.25f &&
                    Time-MissedTackle[i]>.85) MissedTackle[i]=Time;
                pursuitGap[i]=distance;
                if (distance <= 1.25f && distance < nearest)
                {
                    Tackler = i;
                    nearest = distance;
                }
            }
            if (Tackler >= 0) Finish(Outcome.Tackle, Ball.Y);
        }

        public void Advance(double seconds) => AdvanceUntil(Time + seconds);

        void AdvanceUntil(double end)
        {
            if (end <= Time) return;
            // Keep the input clock exact. Integrate on fixed ticks, splitting only at
            // football events. Rendering a frame must never add a defender attempt.
            while (State == Phase.Live || State == Phase.Flight || State == Phase.Run)
            {
                double limit = State == Phase.Live ? Throw.Deadline :
                    State == Phase.Flight ? arrival : double.PositiveInfinity;
                double next = Math.Min(simulated + 1.0 / 120, limit);
                if (next > end)
                {
                    Time = end;
                    return;
                }
                float dt = (float)(next - simulated);
                simulated = Time = next;
                if (State == Phase.Live) QB = Ball = DropPosition(Time);
                for (int i = 0; i < 5; i++)
                    if (State != Phase.Run || i != Throw.Target)
                    {
                        Receivers[i] = Routes[i].Sample((float)simulated,out Velocities[i]);
                        if (Velocities[i].LengthSquared() > .001f) Facing[i] = V.Normalize(Velocities[i]);
                        if (simulated >= Routes[i].Duration)
                        {
                            V toQB = QB-Receivers[i];
                            float turn = Math.Clamp(Movement.Angle(Facing[i],toQB),-12*dt,12*dt);
                            V right = new V(-Facing[i].Y,Facing[i].X);
                            Facing[i] = Facing[i]*MathF.Cos(turn)+right*MathF.Sin(turn);
                        }
                    }
                V? projectedBall = State == Phase.Flight
                    ? ProjectFlight(origin, Ball, landing, (float)(arrival-Throw.Release))
                    : (V?)null;
                Observe(dt);
                Defense.Step(dt, Receivers, Velocities, State, Ball, Throw.Target, projectedBall);
                if (State == Phase.Run) Run(dt);
                else if (State == Phase.Flight) Flight();
                else if (simulated >= limit)
                {
                    if (Throw.Sack) Finish(Outcome.Sack);
                    else Launch();
                }
            }
        }
    }
}
