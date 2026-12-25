using System;
using OverweightSkill;

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void CheckDistance(double actual, double expected, string message)
{
    Check(Math.Abs(actual - expected) < 1e-9, $"{message} Expected {expected}, got {actual}.");
}

const double tick = 0.02;
var progress = new WalkingProgress();
Check(progress.Record(0, 0, 1, 0, true, tick) == 0, "The initial sample establishes the position.");
CheckDistance(progress.Record(0.001, 0, 0, 0, true, tick), 0.001,
    "A very slow first step should grant XP even if the player immediately releases the controls.");
Check(progress.Record(0.002, 0, 1, 0, true, tick) == 0,
    "Starting to walk should not credit displacement from the preceding idle step.");
CheckDistance(progress.Record(0.125, 0, 0, 0, true, tick), 0.123,
    "A second short walk should earn XP immediately.");
progress.Record(0.125, 0, 1, 0, true, tick);
for (int i = 0; i < 500; i++)
    Check(progress.Record(0.125, 0, 1, 0, true, tick) == 0, "Walking into a wall should grant no XP.");

progress.Reset();
progress.Record(0, 0, 1, 0, true, tick);
for (int i = 1; i <= 320; i++)
    CheckDistance(progress.Record(i * 0.125, 0, 1, 0, true, tick), 0.125,
        "Straight walking should grant full XP for each step.");

progress.Reset();
for (int i = 0; i < 10; i++)
{
    progress.Record(0, 0, 1, 0, true, tick);
    CheckDistance(progress.Record(0.125, 0, -1, 0, true, tick), 0.125,
        "A short outward step should earn XP even when immediately turning around.");
    CheckDistance(progress.Record(0, 0, 0, 0, true, tick), 0.125,
        "The return step should earn full XP.");
}

progress.Reset();
for (int i = 0; i < 10; i++)
{
    progress.Record(0, 0, 1, 0, true, tick);
    CheckDistance(progress.Record(0.125, 0, 0, 1, true, tick), 0.125, "Walking east should earn XP.");
    CheckDistance(progress.Record(0.125, 0.125, -1, 0, true, tick), 0.125, "Turning north should earn XP.");
    CheckDistance(progress.Record(0, 0.125, 0, -1, true, tick), 0.125, "Turning west should earn XP.");
    CheckDistance(progress.Record(0, 0, 0, 0, true, tick), 0.125, "Closing a loop should earn XP.");
}

progress.Reset();
progress.Record(0, 0, 1, 0, false, tick);
Check(progress.Record(0.125, 0, 1, 0, true, tick) == 0, "Unencumbered walking should grant no XP.");
CheckDistance(progress.Record(0.25, 0, -1, 0, false, tick), 0.125, "The first overloaded step should grant XP.");
Check(progress.Record(0.125, 0, 1, 0, true, tick) == 0, "The unloaded return should grant no XP.");
CheckDistance(progress.Record(0.25, 0, 0, 0, true, tick), 0.125, "The next overloaded trip should grant full XP.");

progress.Reset();
progress.Record(0, 0, 0, 0, true, tick);
Check(progress.Record(0.125, 0, -1, 0, true, tick) == 0, "Passive movement should grant no XP.");
Check(progress.Record(0.25, 0, -1, 0, true, tick) == 0, "Movement opposite the controls should grant no XP.");
Check(progress.Record(0.25, 0.125, 1, 0, true, tick) == 0, "Perpendicular displacement should grant no XP.");
Check(progress.Record(100, 0.125, 1, 0, true, tick) == 0, "A sudden position jump should grant no XP.");
CheckDistance(progress.Record(100.125, 0.125, 1, 0, true, tick), 0.125,
    "Walking should resume earning XP immediately after a position jump.");
progress.Reset();
Check(progress.Record(500, 500, 1, 0, true, tick) == 0, "Reset should discard the old character position.");

Check(WalkingProgress.CarryBonus(0) == 0, "Level zero should give no capacity bonus.");
Check(WalkingProgress.CarryBonus(50) == 100, "Level 50 should add 100 carrying capacity.");
Check(WalkingProgress.CarryBonus(100) == 200, "Level 100 should add 200 carrying capacity.");
Check(WalkingProgress.CarryBonus(101) == 200 && WalkingProgress.CarryBonus(-1) == 0,
    "The capacity bonus should stay within 0 and 200.");
Console.WriteLine("OverweightSkill movement and carry tests passed.");
