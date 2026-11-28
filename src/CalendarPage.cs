namespace OneMoreDawn
{
    internal static class CalendarPage
    {
        internal const int Length = 28;

        internal static int FirstDay(int today) => today - (today - 1) % Length;

        internal static int DayForCell(int today, int cell)
        {
            if (cell < 1 || cell > Length)
                return 0;
            long day = (long)FirstDay(today) + cell - 1;
            return day <= int.MaxValue ? (int)day : 0;
        }
    }
}
