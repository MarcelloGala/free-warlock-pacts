namespace FreeWarlockPacts.Core.World
{
    /// <summary>Tempo di gioco. 1 tick = 1 secondo a velocità 1x: ritmo lento voluto.</summary>
    public sealed class Calendar
    {
        public const int TicksPerDay = 12;
        public const int DaysPerMonth = 30;
        public const int DaysPerYear = 360;

        public long Tick { get; private set; }
        public int Day => (int)(Tick / TicksPerDay) + 1;
        public int Year => (Day - 1) / DaysPerYear + 1;
        public int Month => (Day - 1) % DaysPerYear / DaysPerMonth + 1;
        public int DayOfMonth => (Day - 1) % DaysPerMonth + 1;

        /// <summary>Avanza di un tick. Ritorna true se è iniziato un nuovo giorno.</summary>
        public bool Advance()
        {
            Tick++;
            return Tick % TicksPerDay == 0;
        }

        public static long Days(float days) => (long)(days * TicksPerDay);

        public override string ToString() => $"Anno {Year}, mese {Month}, giorno {DayOfMonth}";
    }
}
