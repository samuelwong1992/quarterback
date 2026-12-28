using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public enum Coverage { Zero, One, Two, Tampa, Three, Four }

    public sealed class Defense
    {
        public readonly V[] Players = new V[6];
        readonly V[] zones = new V[6];
        readonly float[] widths = new float[6];
        readonly bool man, middleHelp;
        const float Inside = .45f, Outside = .4f, Over = 1.5f, Under = .7f;
        const float Horizon = 1.5f;
        readonly float line;
        readonly bool[] deepZone = new bool[6];

        public readonly Back[] Backs = new Back[6];
        readonly Movement[] profiles = new Movement[6];

        public Defense(Coverage shell, float spot, Movement settings, Random physics = null, Ratings[] grades = null)
        {
            for (int i = 0; i < Backs.Length; i++)
            {
                profiles[i] = grades != null ? grades[i].Profile(true) :
                    physics == null ? settings : settings.Roll(physics);
                Backs[i].ClearRead();
                Backs[i].Facing = -V.UnitY;
            }
            line = spot;
            middleHelp = shell == Coverage.One;
            man = shell == Coverage.Zero || shell == Coverage.One;
            V Point(float x, float depth) => new V(x, Math.Min(107, spot + depth));
            void Row(int first, int count, float alignment, float depth)
            {
                float width = Game.Side / count;
                for (int j = 0; j < count; j++)
                {
                    int i = first + j;
                    float x = (2 * j + 1 - count) * width;
                    Players[i] = Point(x, alignment);
                    zones[i] = Point(x, depth);
                    widths[i] = width;
                    deepZone[i] = depth > 9;
                }
            }

            if (man)
            {
                for (int i = 0; i < 5; i++) Players[i] = Point(Playbook.Starts[i], 3);
                Row(5, 1, shell == Coverage.Zero ? 6 : 14, shell == Coverage.Zero ? 6 : 19);
            }
            else if (shell == Coverage.Three)
            {
                Row(0,3,5,6);
                Row(3,3,8,19);
                Players[4] = Point(0,15);
            }
            else if (shell == Coverage.Four)
            {
                Row(0,2,4,6);
                Row(2,4,13,18);
            }
            else
            {
                Row(0,4,4,6);
                Row(4,2,14,20);
                if (shell == Coverage.Tampa)
                {
                    var initial = (V[])Players.Clone();
                    Row(0,3,4,6);
                    Row(3,1,4,14);
                    widths[3] = 9;
                    // Inside backer drops, outside backer keeps the right flat.
                    initial.CopyTo(Players, 0);
                    (Players[2], Players[3]) = (Players[3], Players[2]);
                }
            }
        }

        int ReadZone(int i, V[] targets)
        {
            V home = zones[i];
            bool deep = deepZone[i];
            float best = float.PositiveInfinity;
            int selected = -1;
            for (int j = 0; j < targets.Length; j++)
            {
                V target = targets[j];
                if (Math.Abs(target.X - home.X) > widths[i] + 2) continue;
                if (deep ? target.Y < Math.Max(line + 4, home.Y - 9) : Math.Abs(target.Y - home.Y) > 7) continue;
                float score = deep ? Math.Abs(home.X-target.X)-2*(target.Y-home.Y) : V.DistanceSquared(home,target);
                if (score >= best) continue;
                best = score;
                selected = j;
            }
            return selected;
        }

        public enum Stance { Backpedal, Shuffle, Sprint, Diagonal }

        public struct Back
        {
            public V Velocity, Facing;
            public bool BitOnFake;
            public Stance Mode;
            public int Assignment, Reactions;
            public float HipTime;
            public float DeepLead => Math.Clamp(previousVelocity.Y * .5f, 0, 3.8f);
            public float Cushion => Math.Clamp(previousVelocity.Y * .6f, 0, 3);
            public bool Waiting { get; private set; }
            V last, previousVelocity, initialDirection, observed, projected;
            float age, quiet;

            public void ClearRead()
            {
                Assignment = -1;
                Waiting = false;
                initialDirection = observed = V.Zero;
                HipTime = 0;
            }

            public V Read(int id, V position, V velocity, float dt, Movement settings)
            {
                V direction = velocity.LengthSquared() > .01f ? V.Normalize(velocity) : observed;
                if (id != Assignment)
                {
                    ClearRead();
                    Assignment = id;
                    observed = velocity.LengthSquared() > .01f ? direction : V.Zero;
                    last = position;
                    previousVelocity = velocity;
                    return position;
                }
                bool turning = observed != V.Zero && Math.Abs(Movement.Angle(observed,direction)) > .001f;
                if (turning && initialDirection == V.Zero)
                {
                    initialDirection = observed;
                    projected = last;
                    age = 0;
                    Waiting = true;
                    Reactions++;
                }
                if (initialDirection != V.Zero)
                {
                    quiet = turning ? 0 : quiet+dt;
                    float degrees = Math.Abs(Movement.Angle(initialDirection,direction))*180/MathF.PI;
                    // Estimate a continuing bend from angular speed since onset.
                    // Once the turn ends use its measured angle and the same clock.
                    if (turning) degrees *= Math.Max(1,.32f/(age+dt));
                    Waiting = Waiting && age+1e-6f < settings.Delay(degrees);
                    projected += previousVelocity*dt;
                    age += dt;
                    if (!Waiting && quiet >= .025f) initialDirection = V.Zero;
                }
                observed = direction;
                last = position;
                if (!Waiting) previousVelocity = velocity;
                return Waiting ? projected : position;
            }
        }

        static float Match(ref Back back, V gap, Movement settings, float dt)
        {
            bool open = back.Mode == Stance.Sprint || back.Mode == Stance.Diagonal;
            bool run = gap.Y > (open ? -3.1f : -2.35f);
            if (run && !open) back.HipTime = .12f;
            if (run)
                back.Mode = Math.Abs(gap.X) > .6f ? Stance.Diagonal : Stance.Sprint;
            else
                back.Mode = Math.Abs(gap.X) > (back.Mode == Stance.Shuffle ? .4f : .85f)
                    ? Stance.Shuffle : Stance.Backpedal;
            float scale = back.Mode == Stance.Backpedal ? .6f : back.Mode == Stance.Shuffle ? .7f :
                back.Mode == Stance.Diagonal ? .95f : 1;
            if (back.HipTime > 0)
            {
                scale *= .55f;
                back.HipTime -= dt;
            }
            return settings.Speed*scale;
        }

        public void Possession()
        {
            for (int i = 0; i < Backs.Length; i++) Backs[i].ClearRead();
        }

        // Solve |offset + velocity*t| = speed*t using the first positive root.
        // Recompute every tick. Near the boundary take away the outside lane.
        public static V Intercept(V here, V runner, V velocity, float speed)
        {
            V offset = runner-here;
            float a = velocity.LengthSquared()-speed*speed;
            float b = V.Dot(offset,velocity);
            float c = offset.LengthSquared();
            float discriminant = b*b-a*c;
            if (discriminant < 0) return runner;
            float denominator = MathF.Sqrt(discriminant)-b;
            if (denominator <= .0001f) return runner;
            V point = runner+velocity*Math.Min(Horizon,c/denominator);
            if (Math.Abs(runner.X) > Game.Side-3 && runner.X*velocity.X > 0)
                point.X += Math.Sign(runner.X)*.35f;
            return new V(Math.Clamp(point.X,-Game.Side,Game.Side),Math.Clamp(point.Y,0,100));
        }

        float pull;
        int help=-1;
        bool fooled;
        public void Influence(float gaze,int bracket,bool pump)
        {
            pull=gaze;
            help=bracket;
            fooled=pump;
        }

        public void Step(float dt, V[] receivers, V[] velocities, Phase phase, V ball, int target, V? projectedBall = null)
        {
            if (dt <= 0) return;
            for (int i = 0; i < Players.Length; i++)
            {
                Movement settings = profiles[i];
                ref Back back = ref Backs[i];
                back.BitOnFake=false;
                V here = Players[i];
                bool match = man && i < 5;
                V aim;
                float speed;
                bool watch = false;
                if (phase == Phase.Run || (phase == Phase.Flight && V.Distance(here, ball) < 7))
                {
                    back.ClearRead();
                    back.Mode = Stance.Sprint;
                    aim = phase == Phase.Run
                        ? Intercept(here,receivers[target],velocities[target],settings.Pursuit)
                        : projectedBall ?? ball;
                    speed = phase == Phase.Run ? settings.Pursuit : settings.Flight;
                }
                else
                {
                    int id = match ? i : ReadZone(i, receivers);
                    if (id < 0)
                    {
                        back.ClearRead();
                        aim = zones[i];
                    }
                    else aim = back.Read(id,receivers[id],velocities[id],dt,settings);
                    if (match)
                    {
                        speed = Match(ref back,aim-here,settings,dt);
                        watch = back.Mode == Stance.Backpedal || back.Mode == Stance.Shuffle;
                        if (watch && aim != here) back.Facing = V.Normalize(aim-here);
                        aim.Y += Math.Max(back.Cushion,watch ? Math.Max(0,3-Math.Abs(aim.X-here.X)) : 0);
                        // With deep middle help shade outside. Otherwise deny the inside release.
                        aim.X += Math.Sign(Playbook.Starts[i])*(middleHelp ? Outside : -Inside);
                    }
                    else
                    {
                        back.Mode = Stance.Sprint;
                        speed = settings.Zone;
                        if (id >= 0)
                        {
                            aim.Y = deepZone[i] ? Math.Max(zones[i].Y,aim.Y+Over+back.DeepLead) : aim.Y-Under;
                            aim.X = Math.Clamp(aim.X,zones[i].X-widths[i],zones[i].X+widths[i]);
                        }
                    }
                }
                if (phase==Phase.Live && !match)
                {
                    if (help>=0 && i==5)
                        aim=V.Lerp(aim,receivers[help]+V.UnitY*2,.68f);
                    // Deep help follows the eyes. A quicker read reduces the displacement.
                    float bite=Math.Clamp(settings.ReactionScale,.65f,1.3f);
                    aim.X+=pull*bite*(deepZone[i] ? 1 : .38f);
                    back.BitOnFake=fooled && Math.Abs(aim.X-pull*2)<8;
                    if (back.BitOnFake) aim.Y-=2.4f*bite;
                }
                aim.Y = Math.Min(108, aim.Y);
                aim.X = Math.Clamp(aim.X,-Game.Side,Game.Side);
                V delta = aim-here;
                float limit = Math.Min(speed,MathF.Sqrt(2*settings.Brake*delta.Length()));
                V next = settings.Steer(back.Velocity,delta,limit,dt,settings.Recovery / Movement.Coverage.Recovery);
                Players[i] += (back.Velocity+next)*(.5f*dt);
                back.Velocity = next;
                if (!watch && next.LengthSquared() > .01f) back.Facing = V.Normalize(next);
            }
        }
    }
}
