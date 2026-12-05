using System;
using System.Collections.Generic;

namespace OverweightSkill
{
    internal sealed class WalkingProgress
    {
        private const double WindowDistance = 20;
        private const double MinimumDistance = 0.75;
        private const double MinimumDirectness = 0.6;

        private readonly Queue<Step> steps = new Queue<Step>();
        private double distance;
        private double netX;
        private double netZ;

        public double Record(double x, double z, bool eligible)
        {
            double length = Math.Sqrt(x * x + z * z);
            if (length <= 0)
                return 0;

            steps.Enqueue(new Step(x, z, length));
            distance += length;
            netX += x;
            netZ += z;

            // Keep the shortest series of steps that covers the window distance.
            while (distance - steps.Peek().Length >= WindowDistance)
            {
                Step oldest = steps.Dequeue();
                distance -= oldest.Length;
                netX -= oldest.X;
                netZ -= oldest.Z;
            }

            if (!eligible || distance < MinimumDistance)
                return 0;

            double directness = Math.Sqrt(netX * netX + netZ * netZ) / distance;
            double factor = (directness - MinimumDirectness) / (1 - MinimumDirectness);
            return length * Math.Max(0, Math.Min(1, factor));
        }

        public void Reset()
        {
            steps.Clear();
            distance = 0;
            netX = 0;
            netZ = 0;
        }

        public static float CarryBonus(float level) => 2 * Math.Max(0, Math.Min(100, level));

        private readonly struct Step
        {
            public readonly double X;
            public readonly double Z;
            public readonly double Length;

            public Step(double x, double z, double length)
            {
                X = x;
                Z = z;
                Length = length;
            }
        }
    }
}
