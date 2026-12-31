using System;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Due Lord rivali che si litigano una città. Ce n'è una alla volta, e finché dura quei due pensano solo a quello.</summary>
    [Serializable]
    public sealed class ClashState
    {
        /// <summary>Chi c'era già (vuoto = nessuna lite), e chi è venuto a prendersela (<see cref="Rivals"/>).</summary>
        public string holder = "", raider = "";
        /// <summary>La città contesa, e quella che chi attacca ha lasciato a metà (vuota se non ne aveva). I nomi servono per parlarne.</summary>
        public string city = "", name = "", left = "";
        /// <summary>Quando è cominciata, quando finisce, e fin dove il loro tempo è già stato fermato.</summary>
        public int since, until, last;
        /// <summary>Ce lo ha mandato la patrona.</summary>
        public bool pushed;
        /// <summary>Da quando ne può cominciare un'altra.</summary>
        public int next;
        /// <summary>Quello di cui in giro non si è ancora parlato: che litigano, e chi ha vinto. E dove, perché intanto può essere cominciato altro.</summary>
        public bool heard = true, told = true;
        public string winner = "", loser = "", where = "", place = "";
    }

    /// <summary>
    /// I Lord rivali tra loro. Quando uno ne sceglie una nuova, a volte vuole proprio la città che un altro sta già prendendo: allora si ostacolano, e per qualche
    /// settimana lì non va avanti nessuno dei due. Chi perde se ne va. La patrona può anche mandarne uno contro l'altro, raccontando al suo aiutante
    /// quello che non dovrebbe sapere (vedi <see cref="Truces.Talk"/>): così perdono tempo tutti e due, ma chi vince riparte con un passo più lungo. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Clashes
    {
        /// <summary>Quanto costa mandarne uno contro un altro.</summary>
        public const int Cost = 2;
        /// <summary>Quante volte su cento uno che sceglie vuole la città di un altro.</summary>
        public const int Greedy = 35;
        /// <summary>Quanti giorni dura una lite, e quanti ne passano prima che ne cominci un'altra.</summary>
        public const int Shortest = 15, Longest = 25, Peace = 60;
        /// <summary>Quante volte su cento la spunta chi c'era già, quanto conta ogni città in più, e fin dove si arriva.</summary>
        public const int Home = 55, PerCity = 10, Least = 20, Most = 80;
        /// <summary>Quanti giorni guadagna chi vince, quanti ne perde chi torna a casa sconfitto, e quanto riposa chi una casa non ce l'ha più.</summary>
        public const int Leap = 7, Back = 14, Licks = 30;

        /// <summary>Questo Lord è occupato con un altro.</summary>
        internal static bool Busy(PhaseOneState s, string who) => s.clash.holder.Length > 0 && (s.clash.holder == who || s.clash.raider == who);
        /// <summary>In questa città il suo padrone è distratto: o se la litigano, o è andato a litigare altrove.</summary>
        public static bool On(PhaseOneState s, string city) => s.clash.holder.Length > 0 && city.Length > 0 && (s.clash.city == city || s.clash.left == city);

        /// <summary>
        /// Questo Lord sta per scegliere una città nuova. Rende vero se non deve farlo: sta già litigando, o ha appena deciso che vuole quella di un altro.
        /// </summary>
        internal static bool Covets(PhaseOneState s, WorldMap map, string who)
        {
            if (Busy(s, who)) return true;
            var f = new Fate(s.day, Ages.Held(s, who), Array.IndexOf(Rivals.All, who), 47);
            // Una lite alla volta: anche se ne litigano altri due, questo aspetta il suo turno.
            if (s.clash.holder.Length > 0 || s.day < s.clash.next || f.Range(0, 100) >= Greedy) return false;
            var other = Rivals.All.Where(o => Ripe(s, o) && !Done(s, who, Truces.Now(s, o).city)).OrderByDescending(o => Ages.Held(s, o)).FirstOrDefault(o => o != who);
            if (other == null) return false;
            Start(s, map, who, other, false);
            return true;
        }

        /// <summary>La sua città è ancora da prendere: non è già della patrona, non sta già cadendo, e nessuno ha firmato niente.</summary>
        private static bool Ripe(PhaseOneState s, string who) => !Crowns.Taken(s, Truces.Now(s, who).city) && !Truces.On(s, Truces.Now(s, who).city) && Truces.Early(s, who);

        /// <summary>Qui ha già perso, o ci vuole tornare quando dice lui.</summary>
        private static bool Done(PhaseOneState s, string who, string city) => who == Rivals.Hunger ? s.devourer.shut.Contains(city) || s.devourer.grudges.Any(g => g.city == city) : who == Rivals.Ash ? s.ashKing.lost.Contains(city) : s.warden.lost.Contains(city);

        private static void Start(PhaseOneState s, WorldMap map, string raider, string holder, bool pushed)
        {
            var c = s.clash;
            var city = Truces.Now(s, holder).city;
            (c.holder, c.raider, c.city, c.name, c.left, c.pushed) = (holder, raider, city, map?.Get(city).Name ?? Truces.Place(s, holder), Truces.Now(s, raider).city, pushed);
            (c.since, c.last, c.until, c.heard) = (s.day, s.day, s.day + s.dice.Range(Shortest, Longest + 1), false);
            Weigh(s, Truces.Unready);
            foreach (var t in s.towns) Hush(s, t);
        }

        /// <summary>Passano i giorni: finché litigano il loro tempo è fermo. Va chiamata prima che si muovano loro.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map)
        {
            var c = s.clash;
            if (!s.InWorld || map == null || c.holder.Length == 0) return;
            var upTo = Math.Min(s.day, c.until);
            var here = Truces.Now(s, c.holder).city == c.city;
            var there = c.left.Length > 0 && Truces.Now(s, c.raider).city == c.left;
            if (upTo > c.last)
            {
                if (here) Truces.Shift(s, c.holder, upTo - c.last);
                if (there) Truces.Shift(s, c.raider, upTo - c.last);
                c.last = upTo;
            }
            // Uno dei due la città l'ha persa per conto suo: l'altro non ha più niente da litigare.
            if (!here || c.left.Length > 0 && !there)
            {
                End(s, here ? c.holder : c.raider, false);
                return;
            }
            // Con il rumore il Custode perde anche contro i suoi pari.
            foreach (var who in new[] { c.holder, c.raider })
                if (Residents.Find(s, Truces.Now(s, who).city)?.town is { loudQuiet: true })
                {
                    End(s, who == c.holder ? c.raider : c.holder, true);
                    return;
                }
            if (s.day < c.until) return;
            // Se il gruppo sta lavorando in una delle due, aspettano di vedere come va.
            if (s.quests.Any(q => q.id == s.errand && q.Open && q.lived && On(s, q.town)))
            {
                c.until = s.day + 2;
                foreach (var t in s.towns) Hush(s, t);
                return;
            }
            var odds = Math.Max(Least, Math.Min(Most, Home + PerCity * (Ages.Held(s, c.holder) - Ages.Held(s, c.raider))));
            End(s, s.dice.Range(0, 100) < odds ? c.holder : c.raider, true);
        }

        /// <summary>È finita. Se si è deciso tra loro due, chi ha perso la paga; se no tornano solo a quello che facevano.</summary>
        private static void End(PhaseOneState s, string winner, bool settled)
        {
            var c = s.clash;
            var (holder, raider, city, left) = (c.holder, c.raider, c.city, c.left);
            var loser = winner == holder ? raider : holder;
            Weigh(s, 1 / Truces.Unready);
            foreach (var t in s.towns.Where(t => On(s, t.id)))
            {
                Residents.Reach(s, t, s.day);
                t.town.Wake();
            }
            (c.holder, c.raider, c.city, c.left, c.next) = ("", "", "", "", s.day + Peace);
            if (!settled)
            {
                c.heard = true;
                return;
            }
            // Se la si racconta quando è già finita, si racconta una volta sola.
            (c.heard, c.told, c.winner, c.loser, c.where, c.place) = (true, false, winner, loser, c.name, city);
            if (winner == holder)
            {
                Move(s, holder, city, -Leap);
                if (left.Length > 0) Move(s, raider, left, Back);
                else Truces.Leave(s, raider, s.day + Licks);
                return;
            }
            Clear(s, holder, city);
            Truces.Leave(s, holder, s.day + Licks);
            // Chi era venuto apposta se la tiene; chi aveva già una città da finire torna là, e con più fretta.
            if (left.Length > 0) Move(s, raider, left, -Leap);
            else Truces.Settle(s, raider, city);
        }

        /// <summary>Il suo piano va avanti o indietro di qualche giorno, nella città e nel conto; mai prima di cominciare.</summary>
        private static void Move(PhaseOneState s, string who, string city, int days)
        {
            days = Math.Min(days, s.day - Truces.Now(s, who).since);
            Truces.Shift(s, who, days);
            Residents.Find(s, city)?.town.Hurry(who, -days);
        }

        /// <summary>In questa città il suo piano non c'è più, e nessuno sa spiegare perché.</summary>
        private static void Clear(PhaseOneState s, string who, string city)
        {
            if (!(Residents.Find(s, city)?.town is { } t)) return;
            if (who == Rivals.Hunger) t.blight = new Blight();
            else if (who == Rivals.Ash) t.play = new Play();
            else t.still = new Still { heard = t.deeds.Count };
        }

        private static void Weigh(PhaseOneState s, float by)
        {
            foreach (var q in s.quests.Where(q => q.Open && On(s, q.town) && Residents.Lord(q.story) != null)) q.force *= by;
        }

        /// <summary>La gente delle due città tira il fiato, da domani alla fine della lite. Vale anche se la si vede per la prima volta adesso.</summary>
        internal static void Hush(PhaseOneState s, LivingTown t)
        {
            if (!On(s, t.id)) return;
            t.town.Rest(t.id == s.clash.city ? s.clash.holder : s.clash.raider, s.day - t.start + 1, s.clash.until - t.start);
        }

        // ---------------------------------------------------------------- la patrona ci mette del suo

        /// <summary>Contro chi si può mandare questo Lord, dal sogno in cui il suo aiutante propone una tregua; null se non c'è niente da raccontargli.</summary>
        public static string Target(PhaseOneState s, string who) =>
            s.clash.holder.Length > 0 || s.day < s.clash.next ? null : Rivals.All.FirstOrDefault(o => o != who && Ages.Known(s, o) && Truces.Place(s, o).Length > 0 && Ripe(s, o));

        /// <summary>L'aiutante ha riferito, e il suo signore ci va davvero.</summary>
        internal static void Push(PhaseOneState s, string who)
        {
            if (!(Target(s, who) is { } other)) return;
            Start(s, null, who, other, true);
            s.notes.Add($"Hai mandato {Ages.Name(who)} contro {Ages.Name(other)}. Se la vedono {A(s.clash.name)}");
        }

        // ---------------------------------------------------------------- le voci

        /// <summary>Cosa se ne dice in giro: che lì c'è qualcosa di strano, e poi com'è finita. Null se non c'è niente di nuovo.</summary>
        internal static string Rumour(PhaseOneState s, string town)
        {
            var c = s.clash;
            if (!c.heard)
            {
                if (c.city == town) return null;
                c.heard = true;
                return A(c.name) + Pair(c.holder, c.raider) + Knows(s, c.holder, c.raider);
            }
            if (c.told || c.place == town) return null;
            c.told = true;
            return A(c.where) + (c.loser switch
            {
                Rivals.Hunger => " l’acqua è tornata buona da sola. Qualcuno ha lasciato i secchi e se n’è andato di notte, senza pagare la stanza.",
                Rivals.Ash => " hanno smesso di recitare a metà di una frase. L’altra metà non la cerca nessuno.",
                _ => " la statua è sparita. Nella strada c’è un buco della misura giusta, e la gente ci gira intorno."
            }) + (c.winner switch
            {
                Rivals.Hunger => " Chi è rimasto ha appetito.",
                Rivals.Ash => " Chi è rimasto applaude.",
                _ => " Chi è rimasto non ha fretta."
            });
        }

        private static string Pair(string a, string b) => a != Rivals.Stone && b != Rivals.Stone
            ? " recitano una cena, e mangiano davvero. Ogni sera ci sono più attori e meno sedie. Però da una settimana non peggiora niente."
            : a != Rivals.Ash && b != Rivals.Ash
            ? " c’è una statua davanti al pozzo. Non lascia passare chi ha sete, e sotto si sente qualcuno che ci resta male."
            : " in piazza c’è una statua sul palco. Gli attori aspettano che dica la sua battuta. Sono lì da giorni.";

        private static string Knows(PhaseOneState s, string a, string b) => Ages.Known(s, a) && Ages.Known(s, b) ? $" Fosco ha capito subito: {Ages.Name(a)} e {Ages.Name(b)} vogliono la stessa città." : "";

        internal static string A(string name) => (name[0] == 'A' ? "ad " : "a ") + name;

        /// <summary>La lite in corso, per il diario; null finché non si sa chi sono.</summary>
        public static JournalEntry News(PhaseOneState s)
        {
            var c = s.clash;
            if (c.holder.Length == 0 || !Ages.Known(s, c.holder) || !Ages.Known(s, c.raider) || !c.pushed && !c.heard) return null;
            return new JournalEntry("Due Lord, una città", $"{Ages.Capital(c.raider)} vuole {c.name}, e {Ages.Name(c.holder)} non gliela dà." + (c.pushed ? " Gliel’hai detto tu." : ""),
                "Finché litigano lì non va avanti nessuno dei due, e chi lavora per loro guarda dall’altra parte: è il momento di disturbarli.");
        }
    }
}
