using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Il lavoro che due gruppi fanno insieme, com'è salvato: quale, con chi, e a che punto sono.</summary>
    [Serializable]
    public sealed class JointState
    {
        /// <summary>Uno dei nomi in <see cref="Joint"/>; vuoto = nessuno ha chiamato nessuno.</summary>
        public string phase = "";
        /// <summary>Il foglio, il warlock dell'altro gruppo, e la città in cui ci si trova.</summary>
        public string quest = "", who = "", town = "";
        /// <summary>Da quando, in ore dall'inizio della partita.</summary>
        public float since;
        /// <summary>L'ultimo giorno in cui si è parlato di chiamare chi è vicino, e l'ultimo in cui è comparso un lavoro grosso.</summary>
        public int asked, big;
        /// <summary>Con chi Fosco ha già lavorato.</summary>
        public List<string> met = new List<string>();
    }

    /// <summary>
    /// I lavori fatti da due gruppi insieme. Certi sono grossi (<see cref="Quest.big"/>): i nemici sono il doppio, da soli non si vince, e pagano di più. Tutti
    /// gli altri si possono fare insieme se l'altro gruppo è vicino: è più facile, ma la paga si divide. Chi è lontano arriva a piedi, e gli altri lo aspettano
    /// in città. Vale nei due versi: anche l'altro warlock può trovare un lavoro grosso e chiamare Fosco. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Joint
    {
        /// <summary>L'altro warlock ha scritto e aspetta una risposta; sta arrivando da Fosco; è Fosco che va da lui; sono al lavoro insieme.</summary>
        public const string Asked = "chiede", Coming = "arriva", Going = "andiamo", Here = "insieme";

        /// <summary>Quante ore di strada può essere lontano l'altro gruppo: per un lavoro qualunque, e per uno grosso.</summary>
        public const float Near = 48, Far = 130;
        /// <summary>Ogni quanti giorni al massimo si parla di chiamare chi è vicino, e ogni quanti può comparire un lavoro grosso.</summary>
        private const int AskEvery = 15, BigEvery = 20;
        /// <summary>Quante volte su cento, quando può, il lavoro grosso c'è davvero: nella bacheca di Fosco, e in quella dell'altro.</summary>
        private const int OnTheBoard = 40, OnTheirs = 20;
        /// <summary>Quanto i due gruppi insieme sono più forti di chi li aspetta in un lavoro grosso (vedi <see cref="Danger"/>).</summary>
        public const float Target = 1.1f;
        /// <summary>Quante ore si aspetta una risposta, e chi deve arrivare.</summary>
        private const float Answer = 5 * 24, Patience = 20 * 24;
        /// <summary>Quanto rende in più un lavoro grosso, a testa e alla patrona; e il Potere che porta l'altro gruppo in un lavoro qualunque.</summary>
        public const int BigPay = 2, BigPower = 3;
        public const float BigXp = 1.5f;

        private const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, Tale = "";

        // ---------------------------------------------------------------- chi c'è

        /// <summary>Il gruppo chiamato, a qualunque punto siano; null se nessuno.</summary>
        public static PactedState Partner(PhaseOneState s) => s.joint.phase.Length == 0 ? null : Bands.Find(s, s.joint.who);

        /// <summary>Chi è al lavoro insieme a Fosco adesso. Chiunque si unisca a un lavoro passa di qui.</summary>
        public static List<PactedState> Allies(PhaseOneState s) => s.joint.phase == Here && Partner(s) is { } p ? new List<PactedState> { p } : new List<PactedState>();

        /// <summary>Hanno deciso di trovarsi, e uno dei due è in strada: intanto Fosco non prende altri lavori.</summary>
        public static bool Pending(PhaseOneState s) => s.joint.phase == Coming || s.joint.phase == Going;
        /// <summary>Fosco è già dove ci si trova.</summary>
        public static bool Waiting(PhaseOneState s) => Pending(s) && s.world.at == s.joint.town;
        /// <summary>La città in cui Fosco deve andare; vuoto se non deve.</summary>
        internal static string Toward(PhaseOneState s) => s.joint.phase == Going ? s.joint.town : "";
        /// <summary>Questo gruppo è impegnato con Fosco: non prende altro.</summary>
        internal static bool Called(PhaseOneState s, PactedState p) => s.joint.phase.Length > 0 && s.joint.who == p.who;

        /// <summary>Tra quante ore questo gruppo può essere lì.</summary>
        public static float Hours(PhaseOneState s, PactedState p, WorldMap map, string town)
        {
            var b = p.band;
            var from = b.phase == Bands.Travel ? b.route[b.route.Count - 1] : p.city;
            var way = from == town ? 0 : map.Path(from, town) is { Count: > 1 } path ? map.PathLength(path) / WorldTrip.UnitsPerHour : float.MaxValue;
            return way + (b.phase == Bands.Travel || b.phase == Bands.Home || b.phase == Bands.Out ? Math.Max(0, b.until - b.clock) : 0);
        }

        /// <summary>Il gruppo che si potrebbe chiamare; null se nessuno è abbastanza vicino, o se sono tutti presi da qualcosa di più serio.</summary>
        public static PactedState Candidate(PhaseOneState s, WorldMap map, bool big)
        {
            if (map == null || s.joint.phase.Length > 0 || !s.InWorld || s.world.order.Length > 0 || s.siege.phase.Length > 0 || !WorldTrip.IsCity(map.Get(s.world.at))) return null;
            return Bands.Living(s).Where(p => Free(p) && !Hunt.Summoned(s, p) && Hours(s, p, map, s.world.at) <= (big ? Far : Near)).OrderBy(p => Hours(s, p, map, s.world.at)).FirstOrDefault();
        }

        internal static bool Free(PactedState p) => p.band.phase == Bands.Rest || p.band.phase == Bands.Dream || p.band.phase == Bands.Sleep || p.band.phase == Bands.Travel || p.band.phase == Bands.Home;

        /// <summary>Chi verrebbe a questo lavoro grosso, per dire quanto è pericoloso: chi è già stato chiamato, o chi si può chiamare.</summary>
        private static PactedState Help(PhaseOneState s) => Partner(s) ?? Bands.Living(s).FirstOrDefault(Free);

        /// <summary>I nomi e i ritratti di chi è al lavoro con Fosco, dal warlock in giù.</summary>
        public static List<string> Company(PhaseOneState s) => Allies(s).SelectMany(Bands.Company).ToList();

        /// <summary>Quelli che combatterebbero accanto a Fosco in questo lavoro.</summary>
        internal static List<Fighter> Beside(PhaseOneState s, Quest q) =>
            (s.joint.quest == q.id ? Partner(s) : q.big ? Help(s) : null) is { } p ? Fresh(p) : new List<Fighter>();

        private static List<Fighter> Fresh(PactedState p)
        {
            var all = Bands.Party(p);
            foreach (var f in all) f.hp = f.maxHp;
            return all;
        }

        // ---------------------------------------------------------------- nascono i lavori grossi

        /// <summary>Appena rifatta la bacheca: ogni tanto un foglio è troppo grande per un gruppo solo. Solo se c'è qualcuno da chiamare.</summary>
        internal static void Hang(PhaseOneState s, WorldMap map)
        {
            if (!BigTime(s) || Quests.Here(s).Any(q => q.big) || Candidate(s, map, true) == null || s.dice.Range(0, 100) >= OnTheBoard) return;
            if (Quests.Here(s).LastOrDefault(q => q.born == s.day && !q.whispered && q.meets.Length == 0) is { } one) Grow(s, one);
        }

        private static bool BigTime(PhaseOneState s) => s.joint.big == 0 || s.day - s.joint.big >= BigEvery;

        private static void Grow(PhaseOneState s, Quest q)
        {
            q.big = true;
            q.force = Story.Of(q).ForceFor(s, Target);
            s.joint.big = s.day;
        }

        /// <summary>Un lavoro grosso si può prendere solo se c'è ancora qualcuno da chiamare.</summary>
        internal static bool Possible(PhaseOneState s, Quest q) => !q.big || Bands.Living(s).Any(Free);

        /// <summary>L'altro gruppo cerca lavoro, e ne trova uno più grande di lui: scrive a Fosco, e aspetta. Rende cosa si racconta, o null se no.</summary>
        internal static string Calls(PhaseOneState s, PactedState p, WorldMap map)
        {
            // Fosco dev'essere fermo in una città: la lettera arriva lì.
            if (!BigTime(s) || p.city == s.world.at || !WorldTrip.IsCity(map.Get(p.city)) || s.world.target.Length > 0 || s.leaving.Length > 0 || s.hiring.Length > 0 || s.company.Any(c => c.bye.Length > 0)
                || s.step != Steps.Mondo || Candidate(s, map, true) == null || Hours(s, p, map, s.world.at) > Far || s.dice.Range(0, 100) >= OnTheirs) return null;
            if (!(Quests.Invent(s, map, p.city, false) is { } q)) return null;
            s.quests.Add(q);
            Start(s, Asked, q, p, p.city);
            Grow(s, q);
            Bands.Go(p.band, Bands.Together, Look);
            return $"{Cast.Name(p.who)} a {p.cityName} ha trovato un lavoro troppo grosso, e ha scritto a Fosco";
        }

        /// <summary>C'è una lettera a cui rispondere.</summary>
        internal static bool Letter(PhaseOneState s) => s.joint.phase == Asked;

        // ---------------------------------------------------------------- la scelta

        /// <summary>Hanno staccato un foglio. Rende la tappa che comincia: si parla di chiamare gli altri, o si va.</summary>
        public static string BeforeJob(PhaseOneState s, WorldMap map)
        {
            var walk = Errands.Of(s).Walk;
            if (Quests.Find(s, s.errand) is { } q && s.hiring.Length == 0 && s.company.All(c => c.guest.Length == 0))
            {
                var p = Candidate(s, map, q.big);
                if (p != null && (q.big || s.joint.asked == 0 || s.day - s.joint.asked >= AskEvery))
                {
                    if (!q.big) s.joint.asked = s.day;
                    // Il chi si segna adesso, così il discorso non cambia mentre lo si legge.
                    (s.joint.quest, s.joint.who, s.joint.town) = (q.id, p.who, s.world.at);
                    return Steps.Alleati;
                }
            }
            return Partings.BeforeJob(s, map, walk);
        }

        /// <summary>L'altro warlock è già in questa città.</summary>
        public static bool InTown(PhaseOneState s) => Bands.Find(s, s.joint.who) is { } p && p.city == s.world.at && Bands.InTown(p);

        private static string Days(float hours) => hours < 20 ? "in giornata" : hours <= 36 ? "domani" : $"tra {(int)Math.Ceiling(hours / 24)} giorni";

        private const int Yes = 0, No = 1;

        /// <summary>Se chiamare l'altro gruppo, o se andare ad aiutarlo. Decidono loro, ma Fosco lo chiede alla patrona.</summary>
        public static List<Line> Council(PhaseOneState s, WorldMap map)
        {
            var p = Bands.Find(s, s.joint.who);
            var q = Quests.Find(s, s.joint.quest);
            if (p == null || q == null) return new List<Line> { new Line(Tale, "Aspettano una risposta, e la risposta non arriva.") };
            var name = Cast.Name(p.who);
            var title = Story.Of(q).Title;
            var v = Words[p.who];
            var her = BandTales.Voice(p.who).Female;
            if (s.joint.phase == Asked)
                return Dialogues.Chain(s, new[]
                {
                    new Line(Tale, $"Una lettera per Fosco, da {p.cityName}. L’ha scritta {name}."), new Line(p.who, v.Letter), new Line(Tale, $"Il lavoro si chiama «{title}». Sotto c’è scritto: serve più di un gruppo."),
                    new Line(O, "Se è troppo grosso per loro, paga. Se paga, mi interessa."),
                    new Line(F, s.joint.met.Contains(p.who) ? $"L’ultima volta con {name} siamo tornati tutti. Non so se è stata bravura o distrazione. Ci andiamo?" : $"Io {name} non {(her ? "la" : "lo")} conosco. Però sogna anche {(her ? "lei" : "lui")} gli stessi fili. Ci andiamo?",
                        new Choice { Text = "«Andate, tesoro. I miei fili stanno bene annodati insieme.»", Kind = $"Andate a {p.cityName}", Devotion = 1, Note = $"Hai mandato Fosco ad aiutare {name}", Then = new[] { new Line(F, "Allora si va. Scrivo che arriviamo. Non scrivo quando, che porta male.") } },
                        new Choice { Text = "«Ognuno i suoi guai.»", Kind = "Restate", Note = $"Non hai voluto che Fosco aiutasse {name}", Then = new[] { new Line(F, (her ? "Le" : "Gli") + " rispondo che siamo occupati."), new Line(O, "Siamo seduti."), new Line(F, "Occupatissimi.") } },
                        new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(F, Helps(s) ? "Uno che scrive così ha paura. Lo so perché scrivo così anch’io. Andiamo." : "Non ce la facciamo nemmeno con i guai nostri. Rispondiamo di no, ma con garbo.") } })
                });
            var here = InTown(s);
            var hours = Hours(s, p, map, s.world.at);
            var where = here ? $"{name} e i suoi sono qui, in città. Li si vede dalla finestra." : $"Il gruppo di {name} è a {map.Get(p.band.phase == Bands.Travel ? p.band.route[p.band.route.Count - 1] : p.city).Name}. Può arrivare {Days(hours)}.";
            if (q.big)
                return Dialogues.Chain(s, new[]
                {
                    new Line(Tale, $"In fondo al foglio «{title}» c’è scritto, più grande del resto: «Un gruppo solo non basta»."), new Line(O, "Ho contato quanti sono. Poi ho contato quanti siamo. Non mi è piaciuto nessuno dei due numeri."), new Line(Tale, where),
                    new Line(F, "In sogno, dietro al tuo filo, ne vedo altri. Qualcuno risponde, se lo tiro?",
                        new Choice { Text = $"«Tira, caro. {name} ti sente.»", Kind = here ? "Andate insieme" : "Chiamali e aspettateli", Devotion = 1, Note = $"Hai chiamato {name} per un lavoro grosso", Then = new[] { new Line(p.who, v.Comes) } },
                        new Choice { Text = "«Bastate voi. Voglio vedere quanto.»", Kind = "Da soli, ed è " + Danger.Name(Danger.Of(s, Story.Of(q).Enemies())), Devotion = -1, Note = "Hai voluto che andassero da soli a un lavoro per due gruppi", Then = new[] { new Line(F, "Quanto cosa?"), new Line(O, "Scrivo due righe a casa. Così, per ordine.") } },
                        new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(F, "Io tiro. Al massimo mi casca addosso la tenda."), new Line(p.who, v.Comes) } })
                });
            return Dialogues.Chain(s, new[]
            {
                new Line(Tale, where), new Line(O, "Con loro è più facile. Però la paga si taglia a metà, e io a metà non ho mai mangiato bene."),
                new Line(F, $"Per «{title}» li chiamiamo, o andiamo noi e basta?",
                    new Choice { Text = "«Insieme, tesoro. Voglio vedervi vicini.»", Kind = here ? "Andate insieme" : "Chiamali e aspettateli", Note = $"Hai unito il gruppo di Fosco e quello di {name}", Then = new[] { new Line(p.who, v.Comes) } },
                    new Choice { Text = "«Da soli. La paga è vostra.»", Kind = "Andate da soli", Then = new[] { new Line(O, "Ecco una voce che ragiona. Chiunque sia.") } },
                    new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = Joins(s, q) ? new[] { new Line(F, "Io li chiamo. In tanti si corre peggio, ma si corre in compagnia."), new Line(p.who, v.Comes) } : new[] { new Line(O, "È un lavoro da niente. Andiamo noi, e la paga resta intera.") } })
            });
        }

        /// <summary>Se decidono loro: vanno ad aiutare se tra loro va bene; e si fanno aiutare quando il lavoro non è una passeggiata.</summary>
        private static bool Helps(PhaseOneState s) => s.bond + s.nello >= 0;
        private static bool Joins(PhaseOneState s, Quest q) => q.big || Danger.Of(s, Story.Of(q).Enemies()) != Danger.Grade.Easy;

        /// <summary>La scelta è fatta. Rende la tappa che comincia. Da chiamare prima di cambiare tappa.</summary>
        public static string Settle(PhaseOneState s, WorldMap map)
        {
            var j = s.joint;
            var pick = s.picks.Count > 0 ? s.picks[0] : int.MaxValue;
            var (p, q) = (Bands.Find(s, j.who), Quests.Find(s, j.quest));
            if (j.phase == Asked)
            {
                if (p == null || q == null || pick == No || pick != Yes && !Helps(s))
                {
                    Drop(s, p == null ? null : $"Fosco non è andato ad aiutare {Cast.Name(j.who)}. A {p.cityName} hanno staccato il foglio");
                    return Steps.Mondo;
                }
                (j.phase, j.since) = (Going, Clock.Now(s));
                // La meta di prima non conta più.
                s.world.goal = "";
                s.world.route.Clear();
                s.world.ideas.Clear();
                s.world.ideas.Add(j.town);
                s.notes.Add($"{Cast.Name(p.who)} ha chiesto aiuto a Fosco, e lui va a {p.cityName}");
                return Steps.Mondo;
            }
            if (p == null || q == null || pick == No || pick != Yes && !Joins(s, q))
            {
                Forget(s);
                return Partings.BeforeJob(s, map, Errands.Of(s).Walk);
            }
            var here = InTown(s);
            Start(s, here ? Here : Coming, q, p, s.world.at);
            s.notes.Add($"Il gruppo di {Cast.Name(p.who)} fa «{Story.Of(q).Title}» insieme a Fosco");
            if (!here) return Steps.Mondo;
            Meet(p);
            return Errands.Of(s).Walk;
        }

        private static void Start(PhaseOneState s, string phase, Quest q, PactedState p, string town)
        {
            var j = s.joint;
            (j.phase, j.quest, j.who, j.town, j.since) = (phase, q.id, p.who, town, Clock.Now(s));
        }

        private static void Forget(PhaseOneState s) => (s.joint.phase, s.joint.quest, s.joint.who, s.joint.town) = ("", "", "", "");

        /// <summary>Non se ne fa più niente. Un lavoro grosso, senza l'altro gruppo, lo prende qualcun altro.</summary>
        internal static void Drop(PhaseOneState s, string note)
        {
            if (Quests.Find(s, s.joint.quest) is { Open: true, big: true } q) q.gone = true;
            Forget(s);
            if (note != null) s.notes.Add(note);
        }

        // ---------------------------------------------------------------- ci si trova

        /// <summary>Ogni quante ore chi aspetta guarda se ci sono tutti.</summary>
        private const float Look = 1;

        private static void Meet(PactedState p)
        {
            Bands.Mend(p);
            p.band.route.Clear();
            Bands.Go(p.band, Bands.Together, Look);
        }

        /// <summary>L'altro gruppo si è svegliato, o è arrivato, e ha un appuntamento.</summary>
        internal static void March(PhaseOneState s, PactedState p, WorldMap map, List<string> told)
        {
            if (p.city == s.joint.town)
            {
                if (s.joint.phase == Coming) told.Add($"{Cast.Name(p.who)} e i suoi sono a {p.cityName}, da Fosco");
                Meet(p);
                return;
            }
            p.band.route = map.Path(p.city, s.joint.town);
            told.Add($"{Cast.Name(p.who)} e i suoi partono per {map.Get(s.joint.town).Name}. Fosco li aspetta");
            Bands.Go(p.band, Bands.Travel, map.PathLength(p.band.route) / WorldTrip.UnitsPerHour);
        }

        /// <summary>Mentre Fosco è fermo in una città: se è ora di partire insieme rende la tappa, se no null. Chi non arriva mai non si aspetta per sempre.</summary>
        internal static string Ready(PhaseOneState s, bool awake)
        {
            if (!Waiting(s) || !awake) return null;
            if (!(Partner(s) is { } p) || p.band.phase != Bands.Together || !(Quests.Find(s, s.joint.quest) is { Open: true } q)) return null;
            s.joint.phase = Here;
            s.errand = q.id;
            return Errands.Of(s).Walk;
        }

        /// <summary>Il tempo passa: chi è morto non arriva, e nessuno aspetta per sempre.</summary>
        internal static void Tick(PhaseOneState s)
        {
            var j = s.joint;
            if (j.phase.Length == 0 || j.phase == Here) return;
            var name = Cast.Name(j.who);
            if (Partner(s) == null) Drop(s, $"{name} non può più venire. Fosco ha smesso di aspettare");
            else if (s.world.order.Length > 0) Drop(s, $"C’è un ordine: il lavoro con {name} può aspettare, e non aspetterà");
            else if (Clock.Now(s) - j.since > (j.phase == Asked ? Answer : Patience)) Drop(s, $"Fosco e {name} non sono riusciti a trovarsi");
        }

        // ---------------------------------------------------------------- insieme

        private static readonly Spot[] BesideAt = { new Spot(-1.9f, -1.5f), new Spot(0.4f, -1.9f), new Spot(-2.6f, 1.4f) };

        /// <summary>Gli altri al loro posto, accanto a Fosco: gli stessi nella scena e nello scontro.</summary>
        public static List<Fighter> Fighters(PhaseOneState s, Arena arena, Spot fosco, IEnumerable<Spot> taken)
        {
            var all = new List<Fighter>();
            var busy = taken.ToList();
            foreach (var f in Allies(s).SelectMany(Bands.Party))
            {
                var by = BesideAt[all.Count % BesideAt.Length];
                var at = arena.Stand(new Spot(fosco.X + by.X, fosco.D + by.D), busy);
                busy.Add(at);
                f.guest = true;
                all.Add(PhaseOneState.Put(f, at));
            }
            return all;
        }

        /// <summary>Finito lo scontro: le ferite restano, ma con due gruppi c'è sempre qualcuno che rialza chi cade.</summary>
        internal static void Close(PhaseOneState s, FightState f)
        {
            foreach (var p in Allies(s)) Bands.Back(p, f);
        }

        /// <summary>Questo foglio lo stanno facendo in due gruppi.</summary>
        internal static bool Shared(PhaseOneState s, Quest q) => s.joint.quest == q.id && Allies(s).Count > 0;

        /// <summary>Quante monete vengono a testa, se da solo un gruppo ne prendeva <paramref name="alone"/>.</summary>
        internal static int Share(PhaseOneState s, Quest q, int alone) => q.big ? alone * BigPay : Shared(s, q) ? (alone + 1) / 2 : alone;

        internal static IEnumerable<Line> Arriving(PhaseOneState s) => Allies(s).Select(p => new Line(p.who, Words[p.who].Arrives));
        internal static IEnumerable<Line> After(PhaseOneState s) => Allies(s).Select(p => new Line(p.who, Words[p.who].Done));
        internal static IEnumerable<Line> Home(PhaseOneState s, Quest q)
        {
            foreach (var p in Allies(s))
            {
                yield return new Line(p.who, Words[p.who].Leaves);
                yield return new Line(O, q.big ? "Se ne ricapita uno così, sapete dove trovarci. Prima portate i soldi, poi i guai." : "La prossima volta portatevi la vostra, di paga.");
            }
        }

        /// <summary>Il lavoro è fatto e pagato: anche gli altri hanno la loro parte, e da qui ognuno riprende la sua strada. Rende il Potere in più.</summary>
        internal static int Finish(PhaseOneState s, Quest q, int coins)
        {
            if (!Shared(s, q)) return q.big ? BigPower : 0;
            var allies = Allies(s);
            Forget(s);
            s.joint.met.AddRange(allies.Select(p => p.who).Where(w => !s.joint.met.Contains(w)));
            foreach (var p in allies) Bands.Released(s, p, coins);
            return q.big ? BigPower : Bands.Pay;
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>Cosa fa Fosco mentre aspetta, in una riga; null se non aspetta.</summary>
        public static string Doing(PhaseOneState s) => !Waiting(s) || !(Partner(s) is { } p) ? null
            : p.band.phase == Bands.Together ? $"Ci sono tutti: anche {Cast.Name(p.who)} e i suoi. Si parte di mattina."
            : p.band.phase == Bands.Travel ? $"Aspettano il gruppo di {Cast.Name(p.who)}. Arriva tra {City.Span(p.band.until - p.band.clock)}." : $"Aspettano il gruppo di {Cast.Name(p.who)}, che deve ancora partire.";

        /// <summary>Come parla ognuno quando si lavora in due gruppi.</summary>
        private sealed class Talk
        {
            public string Letter, Comes, Arrives, Done, Leaves;
        }

        private static readonly Dictionary<string, Talk> Words = new Dictionary<string, Talk>
        {
            [Candidates.Isotta] = new Talk
            {
                Letter = "«Gentile Fosco, le allego un problema con troppe incognite, quasi tutte armate. Si richiede collaborazione. Cordiali saluti.»", Comes = "Accetto. Ho già corretto il vostro piano. Era corto, quindi ci ho messo poco.",
                Arrives = "Propongo di dividerci in due gruppi. Ah, siamo già due gruppi. Bene, vedo che seguite.", Done = "Risultato giusto, procedimento discutibile. Sei politico.", Leaves = "È stato istruttivo. Vi mando gli appunti, e anche i vostri errori."
            },
            [Candidates.Grumo] = new Talk
            {
                Letter = "«Signor Fosco. Qui sono tanti e noi pochi. Non so se posso chiedere aiuto. Se non posso, faccia finta che non ho scritto.»", Comes = "Agli ordini. Di chi, lo decidiamo per strada.",
                Arrives = "Chi comanda? Vi prego, ditemi che qualcuno comanda.", Done = "È finita, e siamo tutti in piedi. È la prima volta che mi accorgo di quanti siamo.", Leaves = "Chiedo il permesso di andare. ...Lo prendo come un sì."
            },
            [Candidates.Pepita] = new Talk
            {
                Letter = "«Caro collega, ho una parte per te. È piccola, si muore quasi subito, ma il pubblico è vastissimo. Porta una spada.»", Comes = "Uno spettacolo in due compagnie! Il mio nome va sopra, però.",
                Arrives = "Voi entrate da sinistra, io dal centro. Il centro è sempre mio, è una questione di luce.", Done = "Che finale! Nella canzone sarete in tre. Scusate, per la rima.", Leaves = "Se la sentite cantare in giro, l’ho scritta io. Se la cantano male, no."
            },
            [Candidates.Corvino] = new Talk
            {
                Letter = "«Non dico chi sono. Sono Corvino. C’è un lavoro, ed è troppo grosso. Brucia questa lettera. Anzi no, dentro c’è l’indirizzo.»", Comes = "Vengo. Mi siedo io vicino alla porta.",
                Arrives = "Li ho già contati. Due volte, perché la prima non mi piaceva.", Done = "Nessuno mi ha accoltellato alle spalle. Non so bene come si reagisce.", Leaves = "Non ci siamo mai visti. ...È stato bello non vedervi."
            }
        };
    }
}
