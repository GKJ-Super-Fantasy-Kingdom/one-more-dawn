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
Equal(1, CalendarPage.Shift(1, -1));
Equal(1, CalendarPage.Shift(29, -1));
Equal(57, CalendarPage.Shift(29, 1));
Equal(56, CalendarPage.LastDay(29));
Equal(int.MaxValue, CalendarPage.LastDay(CalendarPage.FirstDay(int.MaxValue)));
Equal(CalendarPage.FirstDay(int.MaxValue), CalendarPage.Shift(CalendarPage.FirstDay(int.MaxValue), 1));
Equal(0, Progression.WeeklyBosses(28));
Equal(0, Progression.WeeklyBosses(29));
Equal(438, Progression.WaveMinimum(30, 430));
Equal(480, Progression.WaveMinimum(34, 430));
Equal(493, Progression.WaveMinimum(36, 430));
Equal(0, Progression.WeeklyBosses(90));
Equal(4, Progression.WeeklyBosses(91));
Equal(2, Progression.WeeklyBosses(91, 2));
Equal(1, Progression.WeeklyBosses(35, 1));
Equal(2, Progression.WeeklyBosses(35, 9));
Equal(0, Progression.WeeklyBosses(29, 1));
Equal(0, Progression.WeeklyBosses(36, 1));
Equal(430, Progression.WaveMinimum(30, 430, 0));
Equal(435, Progression.WaveMinimum(34, 430, 1, 0));
Equal(442, Progression.WaveMinimum(36, 430, 2, 0));
Equal(438, Progression.WaveMinimum(30, 430, 8, 1));
Equal(447, Progression.WaveMinimum(31, 430, 8, 1));
Equal(480, Progression.WaveMinimum(34, 430, 8, 1));
Equal(0, Progression.WaveMinimum(35, 430, 8, 1));
Equal(480, Progression.ExtendedWaveBase(35, 430, 8, 1));
Equal(493, Progression.WaveMinimum(36, 430, 8, 1));
Equal(997, Progression.WaveMinimum(60, 430, 8, 1));
Equal(815, Progression.WaveMinimum(60, 430, 8, 1, 2));
Equal(754, Progression.WaveMinimum(60, 430, 8, 1, 3));
Equal(474, Progression.ExtendedWaveBase(35, 430, 8, 1, 2));
Equal(484, Progression.WaveMinimum(36, 430, 8, 1, 2));
Equal(430, Progression.WaveMinimum(1_400_029, 430, 0, 1, 1_200_000));
Equal(431, Progression.WaveMinimum(1_400_030, 430, 0, 1, 1_200_000));
Equal(430, Progression.WaveMinimum(int.MaxValue, 430, 0, 1_000_000, int.MaxValue));
Equal(430, Progression.WaveMinimum(int.MaxValue, 430, 0, 0));
Equal(1_000_000, Progression.WaveMinimum(int.MaxValue, 430, 0, 1_000_000));
Equal(1_000_000, Progression.WaveMinimum(int.MaxValue, 430, 1_000_000));
Equal(470, Progression.ExtendedWaveBase(35, 430, 8, 0));
Equal(212, Progression.ReinforcementQuota(423, 50));
Equal(0, Progression.ReinforcementQuota(423, 0));
Equal(423, Progression.ReinforcementQuota(423, 100));
Equal(int.MaxValue, Progression.ReinforcementQuota(int.MaxValue, 100));
Equal(25, Progression.AdjustBossLevel(25, 0));
Equal(7, Progression.AdjustBossLevel(25, -18));
Equal(28, Progression.AdjustBossLevel(25, 3));
Equal(1, Progression.AdjustBossLevel(25, -50));
for (int day = 35; day < 500; day += 7)
{
    Equal(1 + (day - 1) / 28, Progression.WeeklyBosses(day));
    for (int slot = 0; slot < Progression.WeeklyBosses(day); slot++)
        Equal(((day - 35) / 7 + slot) % 4, Progression.BossTier((day - 1) / 7, slot));
}
foreach (int interval in new[] { 1, 2, 3, 17, 1000 })
{
    int ordinaryWaves = 0;
    int expected = 430;
    for (int day = 30; day <= 999; day++)
    {
        if (Progression.WeeklyBosses(day) > 0)
        {
            Equal(expected, Progression.ExtendedWaveBase(day, 430, 8, 1, interval));
            continue;
        }
        expected += 8 + ordinaryWaves / interval;
        ordinaryWaves++;
        Equal(expected, Progression.WaveMinimum(day, 430, 8, 1, interval));
        Equal(430 + ordinaryWaves * 8, Progression.WaveMinimum(day, 430, 8, 0, interval));
    }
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
    Equal(false, weekly.ReinforcementsStarted);
    Equal(false, weekly.TryStartReinforcements(new object()));
    Equal(true, weekly.TryStartReinforcements(boss));
    Equal(false, weekly.TryStartReinforcements(boss));
    Equal(false, weekly.TryBegin());
    Equal(true, weekly.TryDefeat(boss));
    Equal(false, weekly.TryBegin());
    Equal(true, weekly.FinishRewards(boss));
    Equal(true, weekly.ReinforcementsStarted);
    Equal(false, weekly.TryStartReinforcements(boss));
}
Equal(true, weekly.Complete);
Equal(false, weekly.TryBegin());
Console.WriteLine("Passed wave progression, configurable limits and boss levels, per-boss reinforcements, and death/reward replay checks.");
