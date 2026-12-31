using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un nido bruciato (<see cref="Upkeep"/>) è un posto vuoto, e un posto vuoto a qualcuno serve. Dopo qualche giorno ci arriva il Lord rivale che sta
    /// lavorando più vicino: nella sua città va avanti più in fretta, e nel paesino lascia chi lavora per lui, che combatte insieme agli altri. Da fuori si vedono
    /// solo i segni; il nome lo dice chi l'ha già scoperto. Con chi c'è una tregua non succede. Si manda via riprendendo il paesino.
    /// </summary>
    public static class Squatters
    {
        /// <summary>Quanti giorni dopo l'incendio arriva, quanti giorni guadagna nella sua città, e quanto Potere torna in più a chi lo manda via.</summary>
        public const int After = 5, Leap = 7, Loot = 2;
        /// <summary>Quanta vita ha chi lavora per lui, nello scontro in piazzetta.</summary>
        private const int Hp = 30;
        private static readonly Spot At = new Spot(5.4f, -1.9f);

        /// <summary>Il nido è bruciato: da oggi il posto è libero.</summary>
        internal static void Open(PhaseOneState s, VillageState v) => (v.burned, v.vacant, v.rival) = (true, s.day, "");

        /// <summary>Il paesino è di nuovo della patrona, e chi c'era ha già fatto i bagagli.</summary>
        internal static void Clear(VillageState v) => (v.burned, v.vacant, v.rival) = (false, 0, "");

        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            foreach (var v in s.villages.Where(v => !v.taken && v.vacant > 0 && s.day - v.vacant >= After))
            {
                // Chi sta già andando a riprenderselo non deve trovarci qualcuno in più all'ultimo momento.
                if (s.world.order == v.id || !(Nearest(s, map, v.id) is { } who)) continue;
                (v.vacant, v.rival) = (0, who);
                Truces.Push(s, who, Leap);
                told.Add(who switch
                {
                    Rivals.Hunger => $"A {v.name}, sulle ceneri del nido, qualcuno ha messo un cesto di pane. La mattina dopo i cesti erano dodici",
                    Rivals.Ash => $"A {v.name}, sulle ceneri del nido, hanno montato un palco. Nessuno ha visto il falegname, e tutti sanno già la parte",
                    _ => $"A {v.name}, sulle ceneri del nido, c’è una statua. Nessuno l’ha portata, e adesso il paese cammina piano per non disturbarla"
                });
            }
        }

        /// <summary>Il Lord che sta lavorando nella città più vicina, tregue escluse; null se per ora non c'è nessuno, e si aspetta.</summary>
        private static string Nearest(PhaseOneState s, WorldMap map, string village) =>
            Rivals.All.Where(who => Truces.Working(s, who).Length > 0 && !Truces.On(s, Truces.Working(s, who)) && !s.villages.Any(v => v.rival == who))
                .OrderBy(who => WorldMap.Distance(map.Get(village), map.Get(Truces.Working(s, who)))).FirstOrDefault();

        /// <summary>Chi lavora per lui, e adesso sta nel paesino; null se non c'è nessuno.</summary>
        public static string Envoy(VillageState v) => v.rival.Length > 0 ? Truces.Envoy(v.rival) : null;

        /// <summary>Quello che si vede da fuori, per la scheda sulla mappa.</summary>
        internal static string Sign(PhaseOneState s, VillageState v) => (v.rival switch
        {
            Rivals.Hunger => "Ogni mattina c’è del pane sulle porte. Nessuno l’ha ordinato, e nessuno lo lascia lì.",
            Rivals.Ash => "In piazzetta provano una recita, tutte le sere. Il copione non l’ha visto nessuno.",
            _ => "Davanti alla cisterna c’è una statua. Chi le passa accanto rallenta, e poi si scusa."
        }) + (Ages.Known(s, v.rival) ? $" È roba {Of(v.rival)}." : "") + " Con le guardie c’è qualcuno che non è di qui.";

        private static string Of(string who) => who == Rivals.Hunger ? "del Divoratore" : who == Rivals.Ash ? "del Re di Cenere" : "del Custode Immoto";

        /// <summary>Cosa dice a Fosco, prima dello scontro.</summary>
        internal static Line Greets(VillageState v) => new Line(Envoy(v), v.rival switch
        {
            Rivals.Hunger => "Era vuoto. Il mio signore non sopporta i posti vuoti. Nemmeno i piatti.",
            Rivals.Ash => "Il vostro atto era finito. Noi abbiamo solo tenuto acceso il lume.",
            _ => "Qui si era appena fatto silenzio. Pulirete voi, dopo?"
        });

        internal static Fighter Foe(VillageState v)
        {
            var f = Bestiary.Thug("inviato", Cast.Name(Envoy(v)), Hp, Envoy(v));
            f.weapon = v.rival == Rivals.Hunger ? "il cesto" : v.rival == Rivals.Ash ? "il copione" : "lo straccio";
            return PhaseOneState.Put(f, At);
        }
    }
}
