using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un soldato della covata, o l'ariete: di che nido è e cosa sta facendo. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class TroopState
    {
        /// <summary>Uno dei nomi in <see cref="Army"/>.</summary>
        public string phase = "";
        /// <summary>È l'ariete, non un soldato.</summary>
        public bool ram;
        public string nest = "";
        /// <summary>Quando è stato deposto l'uovo, in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public float since;
    }

    /// <summary>
    /// La fanteria della patrona: aracnidi che stanno in piedi su due zampe, e che in una città nessuno guarda due volte. Si depongono nei nidi e si
    /// pagano una volta sola; non fanno missioni e non girano per il mondo. Un soldato può scortare la carovana, gli altri aspettano nel loro nido
    /// finché non c'è una città da assediare (<see cref="Siege"/>). L'ariete è uno solo, enorme, e serve ad aprire le porte. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Army
    {
        public const string Egg = "uovo", Ready = "pronto", Escort = "scorta", Column = "colonna", Guard = "guardia";

        /// <summary>Quanto costa un soldato, quante ore ci mette a schiudersi, e quanti ne tiene un nido oltre ai ragni.</summary>
        public const int Cost = 4, PerNest = 3;
        public const float Hatch = 72;
        /// <summary>Lo stesso per l'ariete, e quanti paesini servono per deporlo: è grosso, e qualcuno deve sfamarlo.</summary>
        public const int RamCost = 20, RamVillages = 3;
        public const float RamHatch = 240;

        /// <summary>A Gormash c'è il covo, e si possono deporre.</summary>
        public static bool Open(PhaseOneState s) => City.Has(s, City.Den);

        public static IEnumerable<TroopState> Of(PhaseOneState s, string nest) => s.army.Where(t => !t.ram && t.nest == nest);
        public static TroopState Ram(PhaseOneState s) => s.army.Find(t => t.ram);
        /// <summary>I soldati che possono partire adesso.</summary>
        public static int Fit(PhaseOneState s) => s.army.Count(t => !t.ram && t.phase == Ready);
        /// <summary>Un soldato viaggia con la carovana: non la deruba più nessuno.</summary>
        public static bool Escorted(PhaseOneState s) => s.army.Any(t => t.phase == Escort);

        /// <summary>Perché in questo nido adesso non si può deporre un soldato; null se si può.</summary>
        public static string WhyNot(PhaseOneState s, string nest) =>
            !Scouts.Nests(s).Contains(nest) ? "Lì non hai un nido."
            : !Open(s) ? $"Prima serve: {City.Find(City.Den).Name.ToLowerInvariant()}."
            : Of(s, nest).Count() >= PerNest ? "Di soldati non ce ne stanno altri."
            : s.power < Cost ? City.Short(Cost - s.power)
            : null;

        /// <summary>Perché adesso non si può deporre l'ariete; null se si può.</summary>
        public static string WhyNotRam(PhaseOneState s)
        {
            var taken = s.villages.Count(v => v.taken);
            return !Open(s) ? $"Prima serve: {City.Find(City.Den).Name.ToLowerInvariant()}."
                : Ram(s) != null ? "Ce n’è uno solo."
                : taken < RamVillages ? $"Paesini presi: {taken} su {RamVillages}. Uno solo non basta a sfamarlo."
                : s.power < RamCost ? City.Short(RamCost - s.power)
                : null;
        }

        /// <summary>Depone un soldato. Falso se non si può.</summary>
        public static bool Lay(PhaseOneState s, string nest)
        {
            if (WhyNot(s, nest) != null) return false;
            s.power -= Cost;
            s.army.Add(new TroopState { phase = Egg, nest = nest, since = Clock.Now(s) });
            return true;
        }

        /// <summary>Depone l'ariete, sotto Gormash. Falso se non si può.</summary>
        public static bool LayRam(PhaseOneState s)
        {
            if (WhyNotRam(s) != null) return false;
            s.power -= RamCost;
            s.army.Add(new TroopState { phase = Egg, ram = true, nest = WorldTrip.Home, since = Clock.Now(s) });
            return true;
        }

        /// <summary>Un soldato di questo nido va con la carovana, o torna a casa se ce n'era già uno. Falso se non si può.</summary>
        public static bool Assign(PhaseOneState s, string nest)
        {
            if (s.army.Find(t => t.phase == Escort) is { } out_)
            {
                out_.phase = Ready;
                return true;
            }
            if (!City.Has(s, City.Stable) || !(Of(s, nest).FirstOrDefault(t => t.phase == Ready) is { } one)) return false;
            one.phase = Escort;
            // Chi la aspettava per strada lo vede arrivare, e cambia idea.
            s.city.caravan.robbed = false;
            return true;
        }

        private static float HatchOf(TroopState t) => t.ram ? RamHatch : Hatch;

        /// <summary>Gli eserciti all'ora di adesso: si schiudono le uova.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            var now = Clock.Now(s);
            foreach (var t in s.army.Where(t => t.phase == Egg && now >= t.since + HatchOf(t)))
            {
                t.phase = Ready;
                told.Add(t.ram ? "Sotto Gormash si è schiuso l’uovo grande. La cantina adesso è una piazza, e il fabbro giura che è sempre stata così"
                    : $"Nel nido di {map.Get(t.nest).Name} è nato un soldato. Sta in piedi su due zampe, si è trovato un cappello, e nessuno ha chiesto niente");
            }
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>I soldati di un nido, in una riga.</summary>
        public static string Report(PhaseOneState s, string nest)
        {
            var all = Of(s, nest).ToList();
            if (all.Count == 0) return "Nessun soldato.";
            string Few(int n, string one, string many) => n == 0 ? null : n == 1 ? one : $"{n} {many}";
            var eggs = all.Where(t => t.phase == Egg).ToList();
            return string.Join(", ", new[]
            {
                Few(all.Count(t => t.phase == Ready), "un soldato nel nido", "soldati nel nido"), Few(all.Count(t => t.phase == Escort), "uno con la carovana", "con la carovana"), Few(all.Count(t => t.phase == Column), "uno in marcia", "in marcia"), Few(all.Count(t => t.phase == Guard), "uno contro gli eroi", "contro gli eroi"),
                eggs.Count == 0 ? null : $"{Few(eggs.Count, "un uovo", "uova")} (tra {City.Span(eggs.Min(t => t.since) + Hatch - Clock.Now(s))})"
            }.Where(t => t != null)) + ".";
        }

        /// <summary>L'ariete, in una riga; null se non è ancora stato deposto.</summary>
        public static string RamReport(PhaseOneState s) => Ram(s) switch
        {
            null => null,
            { phase: Egg } t => $"È ancora un uovo, grande come un carro. Si schiude tra {City.Span(t.since + RamHatch - Clock.Now(s))}.",
            { phase: Column } => "È con l’esercito.",
            _ => "Dorme sotto Gormash. Quando russa, il paese dice che è il tuono."
        };
    }
}
