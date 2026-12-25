using System;

namespace OverweightSkill
{
    internal sealed class WalkingProgress
    {
        private const double MaximumWalkingSpeed = 15;

        private double previousX;
        private double previousZ;
        private double previousInputX;
        private double previousInputZ;
        private bool hasPreviousPosition;
        private bool wasWalkingOverweight;

        public double Record(double x, double z, double inputX, double inputZ, bool walkingOverweight,
            double deltaTime)
        {
            double dx = x - previousX;
            double dz = z - previousZ;
            double experience = 0;

            // The observed displacement was produced by the previous physics step's input.
            if (hasPreviousPosition && wasWalkingOverweight
                && dx * previousInputX + dz * previousInputZ > 0)
            {
                double distance = Math.Sqrt(dx * dx + dz * dz);
                if (distance <= MaximumWalkingSpeed * deltaTime)
                    experience = distance;
            }

            previousX = x;
            previousZ = z;
            previousInputX = inputX;
            previousInputZ = inputZ;
            wasWalkingOverweight = walkingOverweight;
            hasPreviousPosition = true;
            return experience;
        }

        public void Reset()
        {
            hasPreviousPosition = false;
        }

        public static float CarryBonus(float level) => 2 * Math.Max(0, Math.Min(100, level));
    }
}
