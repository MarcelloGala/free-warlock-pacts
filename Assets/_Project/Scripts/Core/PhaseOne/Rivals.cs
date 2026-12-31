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
        /// <summary>Le città in cui l'hanno fermato una volta: ci riprova.</summary>
        public List<Setback> grudges = new List<Setback>();
        /// <summary>Le città arrese a lui, e poi passate alla patrona: il pane lo porta un suo warlock.</summary>
        public List<string> hers = new List<string>();
        /// <summary>Quante volte ha già finito di bere, bene o male.</summary>
        public int meals;
    }

    /// <summary>Una città in cui il Divoratore ha perso: quando ci riprova, e se l'ha già fatto.</summary>
    [Serializable]
    public sealed class Setback
    {
        public string city = "";
        public int due;
        public bool used;
    }

    /// <summary>
    /// Il Divoratore, il primo dei Lord rivali. Dopo Gormash sceglie una grande città alla volta e la affama (<see cref="Blight"/>): se nessuno gli chiude
    /// il pozzo, la città si arrende. Nessuna schermata dice a che punto è, e nessuno dice il suo nome finché un warlock non lo scopre al pozzo.
    /// </summary>
    public static class Devourer
    {
        public const string Known = "divoratore-scoperto";
        /// <summary>Quanti giorni di pace dopo Gormash, e dopo quanti ci riprova dove l'hanno fermato.</summary>
        public const int Before = 6, Again = 30;
        /// <summary>Quanti giorni riposa dopo ogni città: più ne ha mangiate, più è lento. Cinque città sono circa un anno.</summary>
        public static int Pause(int meals) => 15 * Math.Max(1, Math.Min(4, meals));
        /// <summary>Quanto sono più forti i suoi quando la Portatrice sa già chi arriva.</summary>
        internal const float Ready = 1.15f;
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
            return town.Length == 0 ? Blight.None : d.taken.Contains(town) || d.hers.Contains(town) ? Blight.Lost : d.city == town ? Math.Min(Blight.Hunger, Blight.StageAfter(s.day - d.since)) : Blight.None;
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
                // Dove ha perso torna appena può, senza riposarsi prima.
                var back = d.grudges.Where(g => !g.used && s.day >= g.due).OrderBy(g => g.due).FirstOrDefault();
                if (Ages.Waits(s, Ages.Hunger)) return;
                var city = back?.city ?? (s.day < d.next ? null : Choose(s, map)?.Id);
                if (city == null || Clashes.Covets(s, map, Rivals.Hunger)) return;
                if (back != null) back.used = true;
                (d.city, d.since, d.rumour) = (city, s.day, 0);
                if (Residents.Find(s, city) is { } t) Afflict(s, t);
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
            d.fallen = d.city;
            Rests(s);
        }

        private static void Rests(PhaseOneState s)
        {
            var d = Of(s);
            (d.city, d.next) = ("", s.day + Pause(++d.meals));
        }

        /// <summary>Ci beve, ci ha già bevuto, o ci vuole tornare: gli altri Lord la lasciano stare.</summary>
        internal static bool Has(PhaseOneState s, string city) => Of(s).city == city || Of(s).taken.Contains(city) || Of(s).hers.Contains(city) || Of(s).grudges.Any(g => g.city == city);

        /// <summary>La città adesso è della patrona: smette di berci, e non ci torna.</summary>
        internal static void Leave(PhaseOneState s, string city)
        {
            var d = Of(s);
            d.grudges.RemoveAll(g => g.city == city);
            if (d.city != city) return;
            Rests(s);
            if (Residents.Find(s, city) is { } t) t.town.blight = new Blight();
        }

        /// <summary>L'hanno fermato in questa città. La prima volta se la lega al dito; la seconda non torna più.</summary>
        private static void Beaten(PhaseOneState s, string city)
        {
            var d = Of(s);
            if (d.grudges.RemoveAll(g => g.city == city) > 0) d.shut.Add(city);
            else d.grudges.Add(new Setback { city = city, due = s.day + Again });
        }

        /// <summary>Ci sta riprovando: la Portatrice si ricorda chi l'ha fermata.</summary>
        internal static bool Returned(PhaseOneState s, string city) => Of(s).grudges.Any(g => g.used && g.city == city);

        /// <summary>Quanti fili ha già la patrona in questa città: uno, se il pane lo porta lei. Per prenderla ne servono <see cref="Villages.Needed"/>.</summary>
        public static int Threads(PhaseOneState s, string city) => Of(s).hers.Contains(city) ? 1 : 0;

        /// <summary>La grande città più vicina a Gormash che non ha ancora toccato.</summary>
        private static Region Choose(PhaseOneState s, WorldMap map)
        {
            var d = Of(s);
            var home = map.Get(WorldTrip.Home);
            return map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != Hers && !Crowns.Taken(s, r.Id) && !d.taken.Contains(r.Id) && !d.shut.Contains(r.Id) && !d.hers.Contains(r.Id) && !AshKing.Has(s, r.Id) && !Warden.Has(s, r.Id) && !d.grudges.Any(g => !g.used && g.city == r.Id)).OrderBy(r => WorldMap.Distance(home, r)).ThenBy(r => r.Id, StringComparer.Ordinal).FirstOrDefault();
        }

        /// <summary>La gente di questa città comincia ad accorgersene, dal giorno giusto anche se il gruppo ci arriva tardi.</summary>
        internal static void Afflict(PhaseOneState s, LivingTown t)
        {
            var d = Of(s);
            // Una città che si è arresa prima che qualcuno la vedesse: la trovano già così.
            if (d.taken.Contains(t.id) || d.hers.Contains(t.id)) t.town.blight = new Blight { lost = true, told = Blight.Lost, hers = d.hers.Contains(t.id) };
            else if (d.city == t.id) t.town.blight = new Blight { since = Math.Max(1, d.since - t.start), again = Returned(s, t.id) };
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
                Blight.Fruit when Returned(s, d.city) => $"a {city} la frutta è di nuovo enorme. Chi c’era l’altra volta ha già fatto i bagagli.",
                Blight.Fruit => $"a {city} quest’anno la frutta è enorme. Ne è arrivato un carro. È ancora lì, e nessuno ne ha mangiata una seconda.",
                Blight.Beasts => $"a {city} le bestie nascono sbagliate. Un mercante ha riportato indietro un mulo, e non vuole dire perché cammina così.",
                Blight.Wells => $"a {city} hanno chiuso i pozzi, e nessuno sa dire di che colore è l’acqua.",
                _ => $"a {city} non c’è più grano. Chi può se ne va, e chi arriva da là mangia senza alzare la testa."
            }) + After(s);
        }

        private static string After(PhaseOneState s) => s.Has(Known) ? " Fosco non chiede chi è stato. Ormai lo sa." : "";

        /// <summary>Quello che i warlock hanno scoperto, per il diario; null finché non lo sanno.</summary>
        public static JournalEntry News(PhaseOneState s, WorldMap map = null)
        {
            if (!s.Has(Known)) return null;
            var d = Of(s);
            var l = new List<string> { "Un Lord come te. Beve da sotto le città, finché la terra non dà più niente. Poi manda qualcuno con il pane.", "Per fermarlo bisogna trovare il pozzo da cui beve, e chiuderlo." };
            // Lo si impara quando succede: prima nessuno sa se torna.
            if (d.shut.Count > 0) l.Add("Dove perde ci riprova una volta sola. Alla seconda non torna più.");
            else if (d.grudges.Any(g => g.used)) l.Add("Dove perde, poi ci riprova.");
            if (map != null) l.AddRange(d.hers.Select(c => $"A {map.Get(c).Name} il pane lo porti tu. È un filo in mano tua, su {Villages.Needed}."));
            return new JournalEntry("Il Divoratore", l.ToArray());
        }

        // ---------------------------------------------------------------- al pozzo

        /// <summary>Il lavoro al pozzo è finito: chi c'era sa chi ci beve.</summary>
        internal static void Settle(PhaseOneState s, Quest q, int end)
        {
            s.Remember(Known);
            var d = Of(s);
            if (q.story == Trouble.Bread)
            {
                if (!d.taken.Remove(q.town)) return;
                if (d.fallen == q.town) d.fallen = "";
                // Il pane cambiato non lo ferma: il pozzo è aperto, e quella città può sceglierla ancora.
                if (end == 0) Beaten(s, q.town);
                else if (end == LifeStory.Dark) d.hers.Add(q.town);
                return;
            }
            if (d.city != q.town) return;
            if (end == 0)
            {
                Beaten(s, d.city);
                Rests(s);
            }
            else if (end == 1) d.since = Math.Min(s.day, d.since + Rules.Relief);
        }
    }
}
