using System;
using OneMoreDawn;

static void Equal<T>(T expected, T actual)
{
    if (!Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}

Equal(29, CalendarPage.FirstDay(30));
Equal(29, CalendarPage.FirstDay(31));
Equal(29, CalendarPage.FirstDay(56));
Equal(57, CalendarPage.FirstDay(57));
Equal(85, CalendarPage.FirstDay(91));
Equal(31, CalendarPage.DayForCell(31, 3));
Equal(35, CalendarPage.DayForCell(31, 7));
Equal(56, CalendarPage.DayForCell(56, 28));
Equal(0, CalendarPage.DayForCell(31, 29));
Equal(0, CalendarPage.DayForCell(31, 0));
int finalCell = (int.MaxValue - 1) % CalendarPage.Length + 1;
Equal(int.MaxValue, CalendarPage.DayForCell(int.MaxValue, finalCell));
Equal(0, CalendarPage.DayForCell(int.MaxValue, finalCell + 1));
Equal(0, Progression.WeeklyBosses(28));
Equal(0, Progression.WeeklyBosses(29));
Equal(438, Progression.WaveMinimum(30, 430));
Equal(470, Progression.WaveMinimum(34, 430));
Equal(478, Progression.WaveMinimum(36, 430));
Equal(0, Progression.WeeklyBosses(90));
Equal(4, Progression.WeeklyBosses(91));
for (int day = 35; day < 500; day += 7)
{
    Equal(1 + (day - 1) / 28, Progression.WeeklyBosses(day));
    for (int slot = 0; slot < Progression.WeeklyBosses(day); slot++)
        Equal(((day - 35) / 7 + slot) % 4, Progression.BossTier((day - 1) / 7, slot));
}
int previous = 430;
for (int day = 30; day <= 999; day++)
{
    if (Progression.WeeklyBosses(day) > 0)
        continue;
    Equal(previous + 8, Progression.WaveMinimum(day, 430));
    previous += 8;
}

var day29 = new BossSequence<object>(1);
var ultimate = new object();
var other = new object();
Equal(true, day29.TryBegin());
Equal(false, day29.TryBegin());
day29.Spawned(ultimate);
Equal(false, day29.TryDefeat(other));
Equal(true, day29.TryDefeat(ultimate));
Equal(false, day29.TryDefeat(ultimate));
Equal(false, day29.Complete);
Equal(false, day29.FinishRewards(other));
Equal(true, day29.FinishRewards(ultimate));
Equal(false, day29.FinishRewards(ultimate));
Equal(true, day29.Complete);
Equal(true, day29.WasFinished(ultimate));
Equal(false, day29.WasFinished(other));
Equal(false, day29.TryBegin());

var weekly = new BossSequence<object>(3);
for (int slot = 0; slot < 3; slot++)
{
    Equal(slot, weekly.Finished);
    Equal(false, weekly.Complete);
    Equal(true, weekly.TryBegin());
    var boss = new object();
    weekly.Spawned(boss);
    Equal(false, weekly.TryBegin());
    Equal(true, weekly.TryDefeat(boss));
    Equal(false, weekly.TryBegin());
    Equal(true, weekly.FinishRewards(boss));
}
Equal(true, weekly.Complete);
Equal(false, weekly.TryBegin());
Console.WriteLine("Passed wave progression, 28-day boundaries, and boss death/reward replay checks.");
