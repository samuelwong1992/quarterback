using System;
using System.Collections.Generic;
using V = System.Numerics.Vector2;

namespace Quarterback
{
    public enum Ending { Vertical, Hitch, Cross, Flat, Curl }

    public sealed class Route
    {
        public IReadOnlyList<V> Points { get; }
        public int DiagramPointCount { get; }
        public Ending End { get; }
        public float Duration => times[times.Length-1];
        public float BreakTime { get; }
        readonly V[] positions, velocities;
        readonly float[] times;

        public Route(Movement settings, Ending end, float spot, float start, params V[] offsets)
        {
            End = end;
            var path = new List<V> { new V(start,spot) };
            foreach (var offset in offsets)
            {
                var point = new V(Math.Clamp(offset.X,-Game.Side+.5f,Game.Side-.5f),
                    End == Ending.Vertical ? 108 : Math.Min(108,spot+offset.Y));
                if (V.Distance(point,path[path.Count-1]) > .001f) path.Add(point);
            }

            // Draw just the tangent points and arcs. Subdivide straights privately for timing.
            var art = new List<V> { path[0] };
            var nodes = new List<V> { path[0] };
            var tangents = new List<V> { V.UnitY };
            var speeds = new List<float> { 0 };
            int firstBreak = 0;
            float approach = 0;
            float recovery = 1;
            void Add(V point, V tangent, float cap)
            {
                float length = V.Distance(nodes[nodes.Count-1],point);
                if (length < .00001f) return;
                approach = Math.Min(cap,settings.Accelerate(approach,settings.Speed,length,true,recovery));
                nodes.Add(point);
                tangents.Add(tangent);
                speeds.Add(approach);
            }
            void Line(V to)
            {
                V from = nodes[nodes.Count-1];
                float length = V.Distance(from,to);
                if (length < .00001f) return;
                V tangent = (to-from)/length;
                int count = Math.Max(2,(int)Math.Ceiling(length/.12f));
                for (int j = 1; j <= count; j++)
                    Add(V.Lerp(from,to,(float)j/count),tangent,settings.Speed);
                art.Add(to);
            }

            for (int i = 1; i+1 < path.Count; i++)
            {
                V corner = path[i], before = corner-path[i-1], after = path[i+1]-corner;
                V enter = V.Normalize(before), exit = V.Normalize(after);
                float angle = Movement.Angle(enter,exit);
                float degrees = Math.Abs(angle)*180/MathF.PI;
                if (degrees < 1) { Line(corner); continue; }
                float trim = Math.Min(1.15f,.45f*Math.Min(before.Length(),after.Length()));
                float radius = trim/MathF.Tan(Math.Abs(angle)/2);
                bool plant = degrees >= 175;
                Line(plant ? corner : corner-enter*trim);
                int entry = nodes.Count-1;
                float cap = plant ? 0 : Math.Min(approach*settings.Retention(degrees),
                    MathF.Sqrt(settings.Lateral*radius));
                speeds[entry] = approach = cap;
                if (!plant)
                {
                    V normal = new V(-enter.Y,enter.X);
                    float signedRadius = radius*Math.Sign(angle);
                    int steps = 2*(int)Math.Ceiling(degrees/24);
                    for (int j = 1; j <= steps; j++)
                    {
                        float a = angle*j/steps;
                        V point = j == steps ? corner+exit*trim : nodes[entry]+signedRadius*
                            (enter*MathF.Sin(a)+normal*(1-MathF.Cos(a)));
                        Add(point,enter*MathF.Cos(a)+normal*MathF.Sin(a),cap);
                        art.Add(point);
                    }
                }
                if (firstBreak == 0) firstBreak = (entry+nodes.Count-1)/2;
                recovery = settings.Recovery;
            }
            Line(path[path.Count-1]);
            DiagramPointCount = art.Count;
            // The play card arrow marks the direction of a crossing route, not a stop.
            // Extend before braking so receivers run through the arrow at speed.
            if (End == Ending.Cross && path.Count >= 2)
            {
                V tip = path[path.Count-1], direction = tip-path[path.Count-2];
                float edge = Game.Side-.5f;
                if (direction.Y >= 0 && tip.Y < 108)
                {
                    float toSide = direction.X == 0 ? float.PositiveInfinity :
                        (edge-tip.X*Math.Sign(direction.X))/Math.Abs(direction.X);
                    float toBack = direction.Y == 0 ? float.PositiveInfinity : (108-tip.Y)/direction.Y;
                    V finish = tip+direction*Math.Min(toSide,toBack);
                    Line(new V(Math.Clamp(finish.X,-edge,edge),Math.Min(108,finish.Y)));
                }
            }
            Points = art.AsReadOnly();
            positions = nodes.ToArray();
            velocities = tangents.ToArray();
            times = new float[nodes.Count];
            int last = nodes.Count-1;
            speeds[last] = 0;
            // Propagate stops and turn caps backwards, then enforce reachable acceleration.
            for (int i = last-1; i > 0; i--)
                speeds[i] = Math.Min(speeds[i], MathF.Sqrt(speeds[i+1]*speeds[i+1] +
                    2*settings.Brake*V.Distance(nodes[i],nodes[i+1])));
            velocities[0] = V.Zero;
            for (int i = 1; i <= last; i++)
            {
                float length = V.Distance(nodes[i-1],nodes[i]);
                float factor = firstBreak > 0 && i > firstBreak ? settings.Recovery : 1;
                speeds[i] = Math.Min(speeds[i],settings.Accelerate(speeds[i-1],settings.Speed,length,true,factor));
                velocities[i] *= speeds[i];
                times[i] = times[i-1]+2*length/(speeds[i-1]+speeds[i]);
            }
            BreakTime = times[firstBreak];
        }

        public V At(float seconds) => Sample(seconds,out _);

        // Cubic Hermite interpolation keeps position and its derivative continuous.
        public V Sample(float seconds, out V velocity)
        {
            int i = Array.BinarySearch(times,seconds);
            if (i < 0) i = ~i;
            if (i == 0 || i == times.Length || seconds == times[i])
            {
                i = Math.Min(i,times.Length-1);
                velocity = velocities[i];
                return positions[i];
            }
            float dt = times[i]-times[i-1], t = (seconds-times[i-1])/dt;
            V delta = (positions[i]-positions[i-1])/dt;
            V a = velocities[i-1], b = 3*delta-2*a-velocities[i], c = a+velocities[i]-2*delta;
            velocity = a+t*(2*b+3*t*c);
            return positions[i-1]+dt*t*(a+t*(b+t*c));
        }
    }
}
