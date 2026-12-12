using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public sealed class Game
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
            return cards[play] ??= Playbook.Build(play, cardSpot);
        }

        public Route[] Routes { get; private set; }
        public readonly V[] Receivers = new V[5];
        public V QB { get; private set; }
        public V Ball { get; private set; }
        public float Height { get; private set; }
        public double Time { get; private set; }
        public Pass Kind { get; private set; }
        readonly Random random;
        V landing, velocity;
        double simulated, arrival;
        float arc;
        readonly float[] closest = new float[6], reachHeight = new float[6];

        public Game(int seed) { random = new Random(seed); }

        public void Start()
        {
            Drive = new Series();
            State = Phase.Playbook;
        }

        public void Select(int play, Coverage? shell = null)
        {
            float spot = Drive.Spot;
            Routes = Card(play);
            Defense = new Defense(shell ?? (Coverage)random.Next(6), spot);
            for (int i = 0; i < 5; i++) Receivers[i] = Routes[i].At(0);
            QB = Ball = new V(0, spot - 6);
            Height = 2;
            Throw = new Gesture();
            for (int i = 0; i < closest.Length; i++) closest[i] = float.PositiveInfinity;
            simulated = Time = 0;
            State = Phase.Ready;
        }

        public V Trench(bool defender) =>
            QB + new V(.16f * (float)Math.Sin(Time * 9), defender ? 6.68f : 6);

        public bool Screened(int receiver)
        {
            // The torso sightline stays within the players' full standing height.
            V ray = Receivers[receiver] - QB;
            bool Blocks(V player)
            {
                V offset = player - QB;
                float t = V.Dot(offset, ray) / ray.LengthSquared();
                return t > 0 && t < 1 && (offset - t * ray).LengthSquared() < .34f * .34f;
            }
            foreach (V defender in Defense.Players)
                if (Blocks(defender)) return true;
            return Blocks(Trench(false)) || Blocks(Trench(true));
        }

        double snappedAt;

        public void Snap(double timestamp = 0)
        {
            if (State != Phase.Ready) return;
            snappedAt = timestamp;
            State = Phase.Live;
        }

        // Input System event times and realtimeSinceStartup use the same time base.
        public void AdvanceTo(double timestamp)
        {
            AdvanceUntil(timestamp - snappedAt);
        }

        public void Continue() { State = Drive.Over ? Phase.Result : Phase.Playbook; }

        void Finish(Outcome outcome, float spot = 0)
        {
            Drive.Resolve(outcome, spot);
            State = Phase.Resolution;
        }

        void Launch()
        {
            Kind = Throw.Type;
            float speed = Kind == Pass.Bullet ? 35 : Kind == Pass.Touch ? 25 : 18;
            Route route = Routes[Throw.Target];
            // Find where the expanding travel radius intersects the route, even across cuts.
            float lo = 0, hi = 6;
            for (int i = 0; i < 18; i++)
            {
                float mid = (lo + hi) / 2;
                V point = route.At((float)simulated + mid);
                if (V.Distance(QB, point) > speed * mid) lo = mid;
                else hi = mid;
            }
            landing = route.At((float)simulated + hi);
            arrival = simulated + hi;
            arc = Math.Min(1, hi) * (Kind == Pass.Bullet ? .65f : Kind == Pass.Touch ? 3 : 7);
            State = Phase.Flight;
        }

        public static Outcome? Contest(float distance, float height, double roll)
        {
            if (height > 2.8f || distance > 1.05f) return null;
            if (distance < .62f && height < 2.45f && roll < .72) return Outcome.Interception;
            if (distance < .78f || roll < .56) return Outcome.Batted;
            return null;
        }

        void Flight()
        {
            float t = (float)((simulated - Throw.Release) / (arrival - Throw.Release));
            Ball = V.Lerp(QB, landing, t);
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
                closest[i] = -1;
                if (hit.HasValue) { Finish(hit.Value); return; }
            }
            if (simulated < arrival) return;
            if (random.NextDouble() < DropChance) { Finish(Outcome.Drop); return; }
            Route route = Routes[Throw.Target];
            velocity = (landing - route.At((float)simulated - .1f)) * 10;
            State = Phase.Run;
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
            velocity = V.Lerp(velocity, new V(0, 7.25f), Math.Min(1, dt * 2.4f));
            Ball = LimitRun(Ball, Ball + velocity * dt);
            Height = 1.1f;
            Receivers[Throw.Target] = Ball;
            if (Math.Abs(Ball.X) >= Side) { Finish(Outcome.Sideline, Ball.Y); return; }
            if (Ball.Y <= 0 || Ball.Y >= 100) { Finish(Outcome.Tackle, Ball.Y); return; }
            foreach (V defender in Defense.Players)
                if (V.Distance(Ball, defender) <= 1.25f) { Finish(Outcome.Tackle, Ball.Y); return; }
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
                for (int i = 0; i < 5; i++)
                    if (State != Phase.Run || i != Throw.Target) Receivers[i] = Routes[i].At((float)simulated);
                Defense.Step(dt, Receivers, State, Ball, Throw.Target);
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
