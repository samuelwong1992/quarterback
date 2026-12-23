using System;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    // Immutable settings. A player's speed is also its position on the launch curve.
    public sealed class Movement
    {
        public static readonly Movement Receiver = new Movement(7.6f, lateral: 16);
        public static readonly Movement Coverage = new Movement(7.45f);
        public readonly float Burst, Speed, Brake, Lateral, Recovery, ReactionScale;
        public readonly float Zone = 6.85f, Flight = 7.5f, Pursuit = 8.6f, Carrier = 7.25f;
        static readonly float[] times = { 0, .2f, .4f, .6f, .8f, 1, 1.4f };
        static readonly float[] fractions = { 0, .3f, .55f, .73f, .85f, .93f, 1 };
        static readonly float[] angles = { 0, 30, 45, 90, 135, 160 };
        static readonly float[] retained = { 1, .9f, .8f, .55f, .35f, .15f };
        static readonly float[] delays = { 0, .08f, .12f, .18f, .22f, .25f };

        public Movement(float speed, float brake = 18, float lateral = 24,
            float recovery = 1.1f, float reactionScale = 1, float pace = 1, float burst = 1)
        {
            Burst = burst;
            Speed = speed;
            Brake = brake;
            Lateral = lateral;
            Recovery = recovery;
            ReactionScale = reactionScale;
            Zone *= pace;
            Flight *= pace;
            Pursuit *= pace;
            Carrier *= pace;
        }

        public Movement Roll(Random random)
        {
            float Vary(float spread) => 1 + spread * (2 * (float)random.NextDouble() - 1);
            // Keep pace consistent across phases. Roll agility and burst independently.
            float pace = Vary(.06f);
            return new Movement(Speed * pace, Brake * Vary(.12f), Lateral * Vary(.15f),
                Recovery * Vary(.18f), ReactionScale * Vary(.30f), pace);
        }

        static float Lookup(float degrees, float[] values)
        {
            for (int i = 1; i < angles.Length; i++)
                if (degrees <= angles[i])
                    return values[i-1] + (values[i]-values[i-1]) *
                        (degrees-angles[i-1]) / (angles[i]-angles[i-1]);
            return values[values.Length-1];
        }

        public float Retention(float degrees) => Lookup(degrees, retained);
        public float Delay(float degrees) => Lookup(degrees, delays) * ReactionScale;
        public static float Angle(V a, V b) =>
            MathF.Atan2(a.X*b.Y-a.Y*b.X, V.Dot(a,b));

        // Consume either seconds or yards across constant-acceleration intervals.
        public float Accelerate(float speed, float limit, float amount, bool distance, float factor = 1)
        {
            if (speed >= limit || amount <= 0) return speed;
            for (int i = 1; i < times.Length; i++)
            {
                float end = limit * fractions[i];
                if (speed >= end) continue;
                float a = Burst * limit * (fractions[i]-fractions[i-1]) * factor / (times[i]-times[i-1]);
                float span = distance ? (end*end-speed*speed)/(2*a) : (end-speed)/a;
                if (amount < span) return distance ? MathF.Sqrt(speed*speed+2*a*amount) : speed+a*amount;
                amount -= span;
                speed = end;
            }
            return limit;
        }

        public V Steer(V velocity, V direction, float limit, float dt, float factor = 1)
        {
            if (dt <= 0) return velocity;
            float speed = velocity.Length();
            if (direction.LengthSquared() < 1e-8f)
                return speed <= Brake*dt ? V.Zero : velocity * (1-Brake*dt/speed);
            V heading = V.Normalize(direction);
            float angle = Angle(velocity, heading);
            if (speed > 0)
            {
                float turn = Lateral * dt / speed;
                if (Math.Abs(angle) > turn)
                {
                    // Plant on reversals. Otherwise trade speed for a tighter turn.
                    if (Math.Abs(angle) > 2.8f)
                        return speed <= Brake*dt ? V.Zero : velocity * (1-Brake*dt/speed);
                    float step = Math.Sign(angle)*turn;
                    heading = (velocity*MathF.Cos(step) + new V(-velocity.Y,velocity.X)*MathF.Sin(step))/speed;
                    limit *= Math.Max(.72f, MathF.Cos(angle));
                }
            }
            float next = speed > limit ? Math.Max(limit, speed-Brake*dt) :
                Accelerate(speed,limit,dt,false,factor);
            return heading * next;
        }
    }
}
