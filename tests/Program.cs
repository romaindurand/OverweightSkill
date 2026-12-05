using System;
using OverweightSkill;

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static double Straight(WalkingProgress progress, double meters, bool eligible = true)
{
    double experience = 0;
    for (int i = 0; i < meters * 8; i++)
        experience += progress.Record(0.125, 0, eligible);
    return experience;
}

var progress = new WalkingProgress();
Check(Straight(progress, 40) >= 36, "Straight walking should grant XP in proportion to distance.");
for (int i = 0; i < 500; i++)
    Check(progress.Record(0, 0, true) == 0, "Walking in place should grant no XP.");
Check(Straight(progress, 2) == 2, "Stopping should preserve progress along a route.");
Check(Straight(progress, 30, eligible: false) == 0, "Unencumbered travel should grant no XP.");

double afterCorner = 0;
for (int i = 0; i < 12 * 8; i++)
    afterCorner += progress.Record(0, 0.125, true);
Check(afterCorner > 3, "An ordinary right-angle turn should still grant XP.");

foreach (double radius in new[] { 2.0, 5.0, 6.0 })
{
    progress.Reset();
    double lapExperience = 0;
    const int samplesPerLap = 192;
    for (int i = 0; i < 4 * samplesPerLap; i++)
    {
        double angle = 2 * Math.PI * i / samplesPerLap;
        double next = angle + 2 * Math.PI / samplesPerLap;
        double dx = radius * (Math.Cos(next) - Math.Cos(angle));
        double dz = radius * (Math.Sin(next) - Math.Sin(angle));
        double experience = progress.Record(dx, dz, true);
        if (i >= 3 * samplesPerLap)
            lapExperience += experience;
    }
    Check(lapExperience == 0, $"Repeated circles of radius {radius} should stop granting XP.");
}

progress.Reset();
double backtracking = 0;
for (int i = 0; i < 6 * 12 * 8; i++)
{
    bool walkingOut = (i / (12 * 8)) % 2 == 0;
    double experience = progress.Record(walkingOut ? 0.125 : -0.125, 0, walkingOut);
    if (i >= 2 * 12 * 8)
        backtracking += experience;
}
Check(backtracking == 0, "Repeated backtracking should grant no XP, even when unloaded on the return.");

progress.Reset();
Check(Straight(progress, 0.5) == 0, "A new path needs enough movement to measure its direction.");
Check(Straight(progress, 0.25) > 0, "A straight path should start granting XP within the first meter.");

Straight(progress, 25);
for (int i = 0; i < 17 * 8; i++)
    progress.Record(-0.125, 0, true);
Check(progress.Record(-0.125, 0, true) > 0, "Sustained walking should resume training sooner after a U-turn.");

Check(WalkingProgress.CarryBonus(0) == 0, "Level zero should give no capacity bonus.");
Check(WalkingProgress.CarryBonus(50) == 100, "Level 50 should add 100 carrying capacity.");
Check(WalkingProgress.CarryBonus(100) == 200, "Level 100 should add 200 carrying capacity.");
Check(WalkingProgress.CarryBonus(101) == 200 && WalkingProgress.CarryBonus(-1) == 0,
    "The capacity bonus should stay within 0 and 200.");
Console.WriteLine("OverweightSkill movement and carry tests passed.");
