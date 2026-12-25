using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Il rito del nuovo patto: a che punto è, chi si può scegliere, e dov'è la lettera. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class RiteState
    {
        /// <summary>Uno dei nomi in <see cref="Rite"/>; vuoto = non c'è nessun rito.</summary>
        public string phase = "";
        /// <summary>Da quando, in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public float since;
        /// <summary>Fin dove le opere di Gormash sono già state messe in pausa.</summary>
        public float paused;
        /// <summary>Il Potere speso finora per questo patto: se dice di no torna tutto.</summary>
        public int spent;
        /// <summary>A chi è la lettera, e la strada che fa.</summary>
        public string chosen = "";
        public List<string> route = new List<string>();
        /// <summary>Si è già saputo che la lettera è arrivata.</summary>
        public bool told;
        /// <summary>Dove si torna dopo aver visto la lettera e il sogno.</summary>
        public string back = "";
        /// <summary>Chi abita dove, tra quelli adatti a un patto (vedi <see cref="Candidates"/>).</summary>
        public List<Seat> seats = new List<Seat>();
        /// <summary>Quello che stanno per incontrare in locanda, tornati dal lavoro.</summary>
        public string passing = "";
    }

    /// <summary>Uno dei candidati, e quello che se ne sa.</summary>
    [Serializable]
    public sealed class Seat
    {
        public string who = "", city = "", cityName = "";
        /// <summary>Un ragno ne ha sentito parlare; il gruppo lo ha incontrato, e quando; si sa cosa vuole.</summary>
        public bool heard, met, asked;
        public int day;
        /// <summary>Quante volte ha già detto di no.</summary>
        public int refused;
    }

    /// <summary>Un warlock dopo Fosco. Comincia da una città maggiore, con un gruppo suo.</summary>
    [Serializable]
    public sealed class PactedState
    {
        public string who = "", city = "", cityName = "";
        public int level = 1, signedOn;
        /// <summary>Verso la patrona, da -10 (Obbligato) a +10 (Devoto).</summary>
        public int devotion;
        /// <summary>Ha firmato per una bugia; e quando la scoprirà, in ore dall'inizio della partita (0 = l'ha già scoperta, o non ce ne sono).</summary>
        public bool lied;
        public float findsOut;
        /// <summary>Il suo gruppo (vedi <see cref="Bands"/>).</summary>
        public BandState band = new BandState();
        /// <summary>Nessuno ha risposto alla sua supplica: non torna più.</summary>
        public bool dead;
    }

    /// <summary>
    /// Il secondo patto. Da Gormash si paga un rito che dura un giorno e ferma le opere; alla fine si sceglie tra chi il gruppo ha incontrato nelle
    /// città, e una carovana gli porta la lettera. La notte in cui arriva la legge e si addormenta, e nel sogno si decide. Può dire di no: il
    /// Potere torna, ma rito e lettera sono da rifare. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Rite
    {
        /// <summary>Le fasi: il rito, la scelta (aspetta il giocatore), la lettera in viaggio, il sogno.</summary>
        public const string Running = "rito", Choosing = "scelta", Letter = "lettera", Reading = "sogno";
        /// <summary>Quanto costa, e quante ore dura.</summary>
        public const int Cost = 6;
        public const float Hours = 24;
        /// <summary>Quanti warlock può avere per ora, Fosco compreso.</summary>
        public const int MostPacts = 2;

        public static bool Busy(PhaseOneState s) => s.rite.phase == Running;

        /// <summary>Quelli a cui si può scrivere: il gruppo li ha incontrati davvero, e non hanno già firmato.</summary>
        public static List<Seat> Met(PhaseOneState s) => s.rite.seats.Where(x => x.met && s.pacted.All(p => p.who != x.who)).ToList();

        /// <summary>Perché adesso non si può cominciare il rito; null se si può.</summary>
        public static string WhyNot(PhaseOneState s) =>
            !City.Open(s) ? "Gormash non è ancora tua."
            : s.rite.phase == Running ? "Il rito è in corso."
            : s.rite.phase == Choosing ? "Il rito è pronto: manca il nome sulla lettera."
            : s.rite.phase.Length > 0 ? "C’è già una lettera in viaggio."
            : s.pacted.Count(p => !p.dead) + 1 >= MostPacts ? "Due fili da tenere, per ora, bastano."
            : Met(s).Count == 0 ? "Il gruppo non ha ancora incontrato nessuno a cui scrivere. Nelle città, tra i fogli in bacheca, ce n’è uno appeso a un filo."
            : s.power < Cost ? City.Short(Cost - s.power)
            : null;

        /// <summary>Il giocatore paga e il rito comincia. Falso se non si può.</summary>
        public static bool Begin(PhaseOneState s)
        {
            if (WhyNot(s) != null) return false;
            s.power -= Cost;
            var r = s.rite;
            (r.phase, r.spent, r.since, r.paused) = (Running, Cost, Clock.Now(s), Clock.Now(s));
            return true;
        }

        /// <summary>Il nome sulla lettera: la carovana parte subito. Falso se non si può.</summary>
        public static bool Choose(PhaseOneState s, WorldMap map, string who)
        {
            var r = s.rite;
            var seat = Met(s).Find(x => x.who == who);
            if (r.phase != Choosing || seat == null) return false;
            (r.phase, r.chosen, r.since, r.told) = (Letter, who, Clock.Now(s), false);
            r.route = map.Path(WorldTrip.Home, seat.city);
            s.notes.Add($"Da Gormash è partita una lettera per {Cast.Name(who)}");
            return true;
        }

        // ---------------------------------------------------------------- la lettera

        /// <summary>La lettera è sulla mappa.</summary>
        public static bool Travelling(PhaseOneState s) => s.rite.phase == Letter && s.rite.route.Count > 1;

        private static float ArrivesAt(PhaseOneState s, WorldMap map) => s.rite.since + map.PathLength(s.rite.route) / WorldTrip.UnitsPerHour;

        /// <summary>Dov'è la lettera sulla mappa, e l'ultimo luogo superato.</summary>
        public static (float x, float y, int stop) Position(PhaseOneState s, WorldMap map) => WorldTrip.Along(map, s.rite.route, Math.Max(0, Clock.Now(s) - s.rite.since) * WorldTrip.UnitsPerHour);

        /// <summary>Da quest'ora la legge, e fino a quest'altra è ancora notte.</summary>
        private const float ReadsFrom = 22, NightTo = 4;

        /// <summary>Quando la legge: la notte stessa in cui arriva.</summary>
        public static float ReadAt(PhaseOneState s, WorldMap map)
        {
            var at = ArrivesAt(s, map);
            var hour = at % 24;
            return hour >= ReadsFrom || hour < NightTo ? at : at - hour + ReadsFrom;
        }

        /// <summary>Le tappe che si possono lasciare a metà per andare a vedere: quelle sulla mappa, e il momento prima di dormire.</summary>
        private static readonly string[] CallsFrom = { Steps.Mondo, Steps.Cammino, Steps.VersoLavoro, Steps.DalLavoro, Steps.RiposoLungo };

        /// <summary>È passata più di una notte da quando la lettera è arrivata.</summary>
        public static bool ReadLate(PhaseOneState s, WorldMap map) => Clock.Now(s) - ReadAt(s, map) > 12;

        /// <summary>
        /// È la notte della lettera: la mappa si ferma e si va a vedere. Vale anche se il gruppo sta per dormire, così i sogni si visitano uno dopo
        /// l'altro. Rende la tappa che comincia, o null; dopo si torna a quella di adesso (<see cref="Close"/>).
        /// </summary>
        public static string Calls(PhaseOneState s, WorldMap map)
        {
            if (!Travelling(s) || Array.IndexOf(CallsFrom, s.step) < 0) return null;
            var until = s.step == Steps.RiposoLungo ? (s.day + (s.Hour > 5 ? 1 : 0)) * 24 + TownDay.MorningHour : Clock.Now(s);
            if (until < ReadAt(s, map)) return null;
            // Chi era impegnato fino a giorno fatto si è perso quella notte: la lettera aspetta la prossima.
            if (s.step != Steps.RiposoLungo && s.Hour < ReadsFrom && s.Hour > TownDay.MorningHour) return null;
            (s.rite.phase, s.rite.back) = (Reading, s.step);
            return Steps.Lettera;
        }

        // ---------------------------------------------------------------- il tempo passa

        /// <summary>Porta il rito all'ora di adesso. Va chiamato prima delle opere di Gormash: mentre dura le tiene ferme.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            var r = s.rite;
            var now = Clock.Now(s);
            if (r.phase == Running)
            {
                var end = r.since + Hours;
                var until = Math.Min(now, end);
                if (s.city.building.Length > 0) s.city.startedAt += Math.Max(0, until - r.paused);
                r.paused = until;
                if (now >= end)
                {
                    r.phase = Choosing;
                    told.Add("Il rito è finito. A Gormash si sono svegliati tutti con le dita sporche d’inchiostro. Manca solo un nome");
                }
            }
            else if (r.phase == Letter && !r.told && now >= ArrivesAt(s, map))
            {
                r.told = true;
                told.Add($"La lettera è arrivata a {map.Get(r.route[r.route.Count - 1]).Name}. Stanotte {Cast.Name(r.chosen)} la leggerà");
            }
            foreach (var p in s.pacted.Where(p => p.findsOut > 0 && now >= p.findsOut))
            {
                p.findsOut = 0;
                p.devotion = Math.Max(-10, p.devotion - Betrayed);
                told.Add($"{Cast.Name(p.who)} ha scoperto che gli hai mentito. {Candidates.Find(p.who).Betrayed}");
            }
        }

        /// <summary>Cosa si legge del rito nella scheda di Gormash e nelle notizie.</summary>
        public static string Status(PhaseOneState s, WorldMap map)
        {
            var r = s.rite;
            switch (r.phase)
            {
                case Running: return $"Tutta Gormash ricama nel sonno. Ancora {City.Span(r.since + Hours - Clock.Now(s))}, e le opere sono ferme.";
                case Choosing: return "Il rito è finito, e la carovana aspetta un nome.";
                case Letter:
                    var left = ArrivesAt(s, map) - Clock.Now(s);
                    return left > 0 ? $"La lettera per {Cast.Name(r.chosen)} arriva tra {City.Span(left)}." : $"{Cast.Name(r.chosen)} ha la lettera in tasca. La leggerà stanotte.";
                default: return "Un giorno di rito, e le opere si fermano. Poi scegli a chi scrivere, e una carovana porta la lettera.";
            }
        }

        /// <summary>Come va con un warlock dopo Fosco, a parole.</summary>
        public static string About(PactedState p) =>
            $"Il tuo secondo warlock. Livello {p.level}, vive a {p.cityName}.\nVerso di te: {(p.devotion >= 4 ? "pende verso Devoto" : p.devotion <= -2 ? "pende verso Obbligato" : "a metà tra Devoto e Obbligato")}.\n{Candidates.Find(p.who).Manners}";

        // ---------------------------------------------------------------- il sogno

        /// <summary>Come ci si presenta nel sogno. L'ordine è quello delle scelte.</summary>
        public enum Manner
        {
            Gentle,
            Fear,
            Truth
        }

        private const int Accept = 0, Bargain = 1, Lie = 2;
        /// <summary>Quanto contano, sulla firma, il modo giusto o sbagliato, sapere già cosa vuole, e cosa si risponde al desiderio. Ogni rifiuto di prima toglie uno.</summary>
        private const int Right = 2, Known = 1, Accepted = 2, Lied = 3;
        /// <summary>Quanto costa mentire nel sogno, e quanta devozione costa quando lo scopre.</summary>
        public const int LiePrice = 2, Betrayed = 6;

        private static Seat Chosen(PhaseOneState s) => s.rite.seats.Find(x => x.who == s.rite.chosen);

        /// <summary>Firma se arriva almeno a uno.</summary>
        internal static int Score(Candidate c, Seat seat, Manner how, int answer) =>
            (how == c.Likes ? Right : how == c.Hates ? -Right : 0) + (seat.asked ? Known : 0) + (answer == Accept ? Accepted : answer == Lie ? Lied : 0) - seat.refused;

        /// <summary>Con le scelte fatte finora nel sogno, firmerebbe.</summary>
        public static bool Signs(PhaseOneState s) => s.picks.Count > 1 && Score(Candidates.Find(s.rite.chosen), Chosen(s), (Manner)s.picks[0], s.picks[1]) >= 1;

        private const string M = Cast.Tessitrice, Tale = "";

        /// <summary>La sera della lettera: la legge, e si addormenta. Si guarda.</summary>
        public static List<Line> Evening(PhaseOneState s)
        {
            var c = Candidates.Find(s.rite.chosen);
            var again = Chosen(s).refused > 0;
            return Dialogues.Chain(s, new[]
            {
                new Line(Cast.Carter, $"Una lettera per te. Da Gormash. {(again ? "Un’altra." : "Non pesa niente, ma i buoi non volevano portarla.")}"),
                new Line(Tale, "La carta è sottile, e contro la candela si vede che è tessuta.")
            }, again ? c.ReadsAgain : c.Reads, new[] { new Line(Tale, $"La candela si spegne da sola. {Cast.Name(c.Id)} dorme già, con la lettera in mano.") });
        }

        /// <summary>Il sogno: come ti presenti, cosa rispondi al suo desiderio, e se firma.</summary>
        public static List<Line> Dream(PhaseOneState s)
        {
            var c = Candidates.Find(s.rite.chosen);
            var seat = Chosen(s);
            Line[] Answer(Manner how) => how == c.Likes ? c.Pleased : how == c.Hates ? c.Offended : c.Unmoved;
            var first = new[]
            {
                new Line(Tale, c.Vision),
                new Line(c.Id, seat.refused > 0 ? "Ancora tu. Ho già detto di no, e lo ricordo benissimo." : "Questa non è la mia stanza. E la lettera adesso è un filo.",
                    new Choice { Text = "«Non avere paura, tesoro. Siediti qui, vicino a me.»", Kind = "Con dolcezza", Then = Answer(Manner.Gentle) },
                    new Choice { Text = "«So dove dormi. L’ho appena dimostrato.»", Kind = "Spaventa", Cost = 1, Then = Answer(Manner.Fear) },
                    new Choice { Text = "«Sono un ragno molto vecchio, e mi servi. Ti pago.»", Kind = "Di’ la verità", Then = Answer(Manner.Truth) })
            };
            var second = new[]
            {
                new Line(M, "Io do un filo del mio potere. Tu mi dai retta, quando chiamo. E un desiderio lo ascolto sempre."),
                new Line(c.Id, c.Asks,
                    new Choice { Text = c.Yes, Kind = "Accetta", Cost = c.Price, Note = $"Hai promesso {c.Wish} a {Cast.Name(c.Id)}", Then = new[] { new Line(c.Id, "Hai detto di sì subito. Di solito è lì che c’è l’inganno.") } },
                    new Choice { Text = "«Prima il lavoro, caro. Poi vediamo cosa meriti.»", Kind = "Contratta", Then = new[] { new Line(c.Id, "Quindi forse. È una risposta che conosco.") } },
                    new Choice { Text = c.Lie, Kind = "Menti", Cost = LiePrice, Note = $"Hai mentito a {Cast.Name(c.Id)} per avere la firma", Then = new[] { new Line(Tale, "Non è vero niente. Ma nei sogni le promesse hanno un bel suono.") } })
            };
            if (s.picks.Count < 2) return Dialogues.Chain(s, first, second);
            return Dialogues.Chain(s, first, second, Signs(s)
                ? c.Signs.Concat(new[] { new Line(Tale, "Firma con il dito. L’inchiostro è viola, e non viene via."), new Line(M, "Eccoti nella mia tela, tesoro. Dormi ancora un po’. Domani cominciano i guai.") }).ToArray()
                : c.Refuses.Concat(new[] { new Line(Tale, "Il filo si slaccia da solo, e torna indietro fino a te."), new Line(M, "Che peccato, caro. Ci risentiamo.") }).ToArray());
        }

        /// <summary>Com'è finito il sogno, da raccontare sullo schermo nero.</summary>
        public static string Epilogue(PhaseOneState s) => Signs(s)
            ? $"{Cast.Name(s.rite.chosen)} ha firmato. Adesso i warlock sono due."
            : $"{Cast.Name(s.rite.chosen)} ha detto di no. A te tornano {s.rite.spent} di Potere. Il rito e la lettera sono da rifare.";

        /// <summary>Il sogno è finito: il patto c'è, oppure torna tutto il Potere. Da chiamare finché ci sono ancora le scelte. Rende la tappa a cui si torna.</summary>
        public static string Close(PhaseOneState s)
        {
            var r = s.rite;
            var seat = Chosen(s);
            var answer = s.picks.Count > 1 ? s.picks[1] : Bargain;
            var name = Cast.Name(r.chosen);
            if (Signs(s))
            {
                var how = (Manner)s.picks[0];
                var c = Candidates.Find(r.chosen);
                var lied = answer == Lie;
                s.pacted.Add(new PactedState
                {
                    who = r.chosen, city = seat.city, cityName = seat.cityName, level = Math.Max(1, s.level - 1), signedOn = s.day, lied = lied, findsOut = lied ? Clock.Now(s) + 24 * s.dice.Range(10, 21) : 0,
                    devotion = (answer == Accept ? 3 : lied ? 1 : 0) + (how == c.Likes ? 1 : how == c.Hates ? -2 : 0)
                });
                s.notes.Add($"{name} ha firmato il patto, in sogno, a {seat.cityName}");
            }
            else
            {
                seat.refused++;
                s.power += r.spent;
                s.notes.Add($"{name} ha detto di no. Il Potere è tornato indietro");
            }
            var back = r.back.Length > 0 ? r.back : Steps.Mondo;
            (r.phase, r.chosen, r.back, r.spent) = ("", "", "", 0);
            r.route.Clear();
            return back;
        }
    }
}
