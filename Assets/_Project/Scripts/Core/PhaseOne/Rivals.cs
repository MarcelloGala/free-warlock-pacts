using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Dove sta bevendo il Divoratore, e cosa ha già avuto. Il giocatore non vede niente di tutto questo.</summary>
    [Serializable]
    public sealed class DevourerState
    {
        /// <summary>La città che sta affamando (vuota = nessuna), e il giorno della partita in cui ha cominciato.</summary>
        public string city = "";
        public int since;
        /// <summary>Il giorno in cui ne sceglie un'altra; 0 = il mondo non si è ancora aperto.</summary>
        public int next;
        /// <summary>L'ultimo passo di cui si è già parlato altrove.</summary>
        public int rumour;
        /// <summary>La notizia di una città caduta che qui non è ancora arrivata.</summary>
        public string fallen = "";
        /// <summary>Le città che si sono arrese, e quelle in cui gli hanno chiuso il pozzo: lì non torna.</summary>
        public List<string> taken = new List<string>(), shut = new List<string>();
    }

    /// <summary>
    /// Il Divoratore, il primo dei Lord rivali. Dopo Gormash sceglie una grande città alla volta e la affama (<see cref="Blight"/>): se nessuno gli chiude
    /// il pozzo, la città si arrende. Nessuna schermata dice a che punto è, e nessuno dice il suo nome finché un warlock non lo scopre al pozzo.
    /// </summary>
    public static class Devourer
    {
        public const string Known = "divoratore-scoperto";
        /// <summary>Quanti giorni di pace dopo Gormash, e tra una città e l'altra.</summary>
        public const int Before = 6, Between = 15;
        /// <summary>Altamura è la prima città della patrona: finché non è decisa la sorte della partita non la tocca.</summary>
        private const string Hers = "altamura";

        /// <summary>Quello che si vede in una città grande: la frutta enorme al mercato, le assi sopra l'acqua, il pane di chi l'ha comprata.</summary>
        public static readonly string[] Signs = { "fame-frutta", "fame-assi", "fame-pane" };

        /// <summary>Se questo segno si vede, a questo passo: la frutta resta finché qualcuno, per fame, non la mangia lo stesso.</summary>
        public static bool Shows(string sign, int stage) => sign switch
        {
            "fame-frutta" => stage >= Blight.Fruit && stage <= Blight.Wells,
            "fame-assi" => stage == Blight.Wells || stage == Blight.Hunger,
            _ => stage == Blight.Lost
        };

        private static DevourerState Of(PhaseOneState s) => s.devourer;

        /// <summary>A che passo è la fame in questo luogo (vedi <see cref="Blight"/>). Vale anche per una città che non si è mai vista.</summary>
        public static int StageAt(PhaseOneState s, string town)
        {
            var d = Of(s);
            return town.Length == 0 ? Blight.None : d.taken.Contains(town) ? Blight.Lost : d.city == town ? Math.Min(Blight.Hunger, Blight.StageAfter(s.day - d.since)) : Blight.None;
        }

        /// <summary>La città affamata di cui il gruppo ha già sentito parlare; vuota se non c'è.</summary>
        internal static string Heard(PhaseOneState s) => Of(s).rumour > 0 ? Of(s).city : "";

        /// <summary>Il tempo passa anche per lui. Si può chiamare quante volte si vuole.</summary>
        public static void Tick(PhaseOneState s, WorldMap map)
        {
            if (!s.InWorld || map == null) return;
            var d = Of(s);
            if (d.next == 0) d.next = s.day + Before;
            if (d.city.Length == 0)
            {
                if (s.day < d.next || Choose(d, map) is not { } r) return;
                (d.city, d.since, d.rumour) = (r.Id, s.day, 0);
                if (Residents.Find(s, r.Id) is { } t) Afflict(s, t);
                return;
            }
            // Se stanno lavorando proprio al suo pozzo, la città aspetta di sapere com'è andata.
            if (Blight.StageAfter(s.day - d.since) < Blight.Lost || s.quests.Any(q => q.id == s.errand && q.Open && q.story == Trouble.Well)) return;
            if (Residents.Find(s, d.city) is { } town)
            {
                town.town.blight.yields = true;
                Residents.Reach(s, town, s.day);
            }
            d.taken.Add(d.city);
            (d.fallen, d.city, d.next) = (d.city, "", s.day + Between);
        }

        /// <summary>La grande città più vicina a Gormash che non ha ancora toccato.</summary>
        private static Region Choose(DevourerState d, WorldMap map)
        {
            var home = map.Get(WorldTrip.Home);
            return map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != Hers && !d.taken.Contains(r.Id) && !d.shut.Contains(r.Id)).OrderBy(r => WorldMap.Distance(home, r)).ThenBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault();
        }

        /// <summary>La gente di questa città comincia ad accorgersene, dal giorno giusto anche se il gruppo ci arriva tardi.</summary>
        internal static void Afflict(PhaseOneState s, LivingTown t)
        {
            var d = Of(s);
            // Una città che si è arresa prima che qualcuno la vedesse: la trovano già così.
            if (d.taken.Contains(t.id)) t.town.blight = new Blight { lost = true, told = Blight.Lost };
            else if (d.city == t.id) t.town.blight = new Blight { since = Math.Max(1, d.since - t.start) };
        }

        // ---------------------------------------------------------------- le voci

        /// <summary>Cosa se ne dice stamattina lontano da lì: una voce per passo, e mai un colpevole. Null se non c'è niente di nuovo.</summary>
        internal static string Rumour(PhaseOneState s, WorldMap map, string town)
        {
            var d = Of(s);
            if (map == null) return null;
            if (d.fallen.Length > 0)
            {
                var name = map.Get(d.fallen).Name;
                var here = d.fallen == town;
                d.fallen = "";
                return here ? null : $"a {name} non c’è più fame. È arrivato qualcuno con del pane, e la città gli ha detto di sì. Chi torna da là ha la pancia piena, e non si ricorda cosa ha promesso." + After(s);
            }
            var stage = StageAt(s, d.city);
            if (d.city.Length == 0 || stage <= d.rumour) return null;
            d.rumour = stage;
            if (d.city == town) return null;
            var city = map.Get(d.city).Name;
            return (stage switch
            {
                Blight.Fruit => $"a {city} quest’anno la frutta è enorme. Ne è arrivato un carro. È ancora lì, e nessuno ne ha mangiata una seconda.",
                Blight.Beasts => $"a {city} le bestie nascono sbagliate. Un mercante ha riportato indietro un mulo, e non vuole dire perché cammina così.",
                Blight.Wells => $"a {city} hanno chiuso i pozzi, e nessuno sa dire di che colore è l’acqua.",
                _ => $"a {city} non c’è più grano. Chi può se ne va, e chi arriva da là mangia senza alzare la testa."
            }) + After(s);
        }

        private static string After(PhaseOneState s) => s.Has(Known) ? " Fosco non chiede chi è stato. Ormai lo sa." : "";

        /// <summary>Quello che i warlock hanno scoperto, per il diario; null finché non lo sanno.</summary>
        public static JournalEntry News(PhaseOneState s) =>
            s.Has(Known) ? new JournalEntry("Il Divoratore", "Un Lord come te. Beve da sotto le città, finché la terra non dà più niente. Poi manda qualcuno con il pane.", "Per fermarlo bisogna trovare il pozzo da cui beve, e chiuderlo.") : null;

        // ---------------------------------------------------------------- al pozzo

        /// <summary>Il lavoro al pozzo è finito: chi c'era sa chi ci beve.</summary>
        internal static void Settle(PhaseOneState s, Quest q, int end)
        {
            s.Remember(Known);
            var d = Of(s);
            if (d.city != q.town) return;
            if (end == 0)
            {
                d.shut.Add(d.city);
                (d.city, d.next) = ("", s.day + Between);
            }
            else if (end == 1) d.since = Math.Min(s.day, d.since + Rules.Relief);
        }
    }
}
