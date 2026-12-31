using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che la patrona e un abitante si sono detti nel sonno. Lui se lo ricorda anche le notti dopo.</summary>
    [Serializable]
    public sealed class SleepTalk
    {
        public string town = "";
        public int who;
        /// <summary>L'ultima notte in cui ci si è entrati (<see cref="Sleepers.NightOf"/>), e quante sono state.</summary>
        public int night = -1, nights;
        /// <summary>Quante volte non ha capito, stanotte: alla quinta si sveglia. E quanto è convinto, per tutte le notti.</summary>
        public int fear, trust;
        /// <summary>Quello che l'ha già convinto: dirlo due volte non conta doppio.</summary>
        public List<string> pushes = new List<string>();
        /// <summary>La missione che hanno costruito insieme, un pezzo per campo; vuoto = manca.</summary>
        public string act = "", toward = "", where = "", how = "", when = "";
        /// <summary>Gli ha promesso quello che desidera; è d'accordo.</summary>
        public bool price, ready;
        /// <summary>Per stanotte è finita: si è svegliato, o ha detto di sì.</summary>
        public bool over;
        /// <summary>Una frase che non capisce, stanotte, non lo spaventa.</summary>
        public bool calm;
        public string said = "", answer = "";
        /// <summary>Il finale che ha sentito, se recita e non si fida ancora: "fine", o "p" e il numero di chi sarà re.</summary>
        public string finale = "";
    }

    /// <summary>Un nome, un'azione o un momento che galleggia intorno a chi dorme, da trascinare nella frase.</summary>
    public sealed class Bubble
    {
        public const char Person = 'p', Place = 'l', Thing = 'c', Act = 'a', How = 'h', When = 'q', Promise = 'o', Ask = 'd', Tale = 'f';

        /// <summary>Per le persone "p" e il numero; per il resto il nome.</summary>
        public string Id, Text;
        public char Kind;
        /// <summary>Quanto ci tiene, da -2 (odio o paura) a 2.</summary>
        public int Heart;
        internal Person Who;
        internal Regex Word;
        public bool Name => Kind == Person || Kind == Place || Kind == Thing;
        /// <summary>Come si disegna una persona (vedi <see cref="Residents.Voice"/>); null per il resto.</summary>
        public string Voice;
    }

    /// <summary>Un'azione che un abitante sa capire, e fare.</summary>
    public sealed class DreamAct
    {
        public string Id, Verb;
        /// <summary>Come si dice "fare" questa cosa.</summary>
        public string Doing;
        /// <summary>Quanto è cattiva (0 = per niente), e quante volte su cento va storta.</summary>
        public int Evil, Risk;
        /// <summary>Verso cosa si può fare: persone, luoghi, cose.</summary>
        public string On;
        internal Regex Word;
        internal string[] Hows;
        /// <summary>Quello che è di quel tipo, ma non ha senso: bruciare il pozzo. E le sole cose che ce l'hanno, se sono poche.</summary>
        internal string Never = "", Only = "";
        public bool Fits(Bubble b) => On.IndexOf(b.Kind) >= 0 && !Never.Contains("|" + b.Text + "|") && (b.Kind != Bubble.Thing || Only.Length == 0 || Only.Contains("|" + b.Text + "|"));
        /// <summary>Se ne nasce qualcosa di buono è riuscita; se no è riuscita se ne nascono guai.</summary>
        public bool Kind => Id == "parla" || Id == "regala" || Id == "vai";
    }

    /// <summary>
    /// IN PROVA. I sogni degli abitanti: di notte si entra, si parla, e si costruisce insieme quello che faranno da svegli. Capire e reagire sono regole
    /// scritte, senza nessun modello di testo. Il gioco funziona anche senza: si spegne dalle opzioni.
    /// Qui: chi dorme, cosa conosce, cosa si può trascinare. In Sleepers.Talk.cs la conversazione, in Sleepers.Lines.cs le parole, in Sleepers.Deeds.cs
    /// cosa succede dopo.
    /// </summary>
    public static partial class Sleepers
    {
        /// <summary>Alla quinta volta che non capisce si sveglia.</summary>
        public const int Awake = 5;
        /// <summary>Una bugia o una minaccia costano Potere; parlare è gratis.</summary>
        public const int LieCost = 1;
        /// <summary>Quanti possono avere in testa un incarico, tutti insieme, nello stesso luogo.</summary>
        public const int Hands = 3;
        /// <summary>La frase più lunga che si può scrivere.</summary>
        public const int Longest = 180;
        /// <summary>Nei sogni dei ragazzi non si entra, nemmeno dove da ragazzi si lavora già.</summary>
        private const int Grown = 18;

        /// <summary>Si apre con la conquista di Gormash; prima, solo i warlock.</summary>
        public static bool Open(PhaseOneState s) => City.Open(s);

        /// <summary>Che notte è: dopo mezzanotte è ancora quella di prima.</summary>
        public static int NightOf(PhaseOneState s) => s.Hour < 12 ? s.day - 1 : s.day;

        /// <summary>In questo luogo, adesso, c'è qualcuno che dorme in cui si può entrare.</summary>
        public static bool Ready(PhaseOneState s, string town) => Open(s) && Visits.IsNight(s.Hour) && Residents.Find(s, town) != null;

        private static bool Suits(Town t, Person p) => t.Here(p) && p.Adult && p.age >= Grown && !p.guest && !t.still.Holds(p.id);

        /// <summary>Uno che dorme, come si legge scegliendolo.</summary>
        public sealed class Sleeper
        {
            public int Id;
            public string Name, About, Voice;
            /// <summary>Il disegno con cui sta a letto: in camicia, anche chi di giorno porta l'armatura.</summary>
            public string Bed;
            /// <summary>Una riga su com'è messo stanotte; vuota se non c'è niente da dire.</summary>
            public string Note = "";
            /// <summary>Stanotte desidera qualcosa che si può esaudire: c'è già un'offerta pronta.</summary>
            public bool Wishes;
            /// <summary>Si può entrare nel suo sogno.</summary>
            public bool Can = true;
        }

        /// <summary>Tutti quelli che dormono qui: prima chi stanotte desidera qualcosa, poi chi ha già sentito la voce, poi gli altri.</summary>
        public static List<Sleeper> Asleep(PhaseOneState s, string town)
        {
            var t = Residents.Find(s, town).town;
            var night = NightOf(s);
            return t.people.Where(p => Suits(t, p)).Select(p =>
            {
                var talk = Find(s, town, p.id);
                var busy = Busy(s, town, p.id) != null;
                var x = new Sleeper { Id = p.id, Name = p.name, Voice = Residents.Voice(town, p), Bed = $"popolano-{p.race}-{(p.female ? "f" : "m")}", About = $"{p.job}, {p.age} anni" };
                if (talk != null && talk.night == night && talk.over) (x.Can, x.Note) = (false, talk.fear >= Awake ? "È sveglio, e tiene la candela accesa.".Replace("sveglio", p.E("sveglio", "sveglia")) : "Stanotte ha già deciso.");
                else if (busy) (x.Can, x.Note) = (false, "Sta facendo quello che gli hai chiesto.".Replace("gli hai", p.E("gli hai", "le hai")));
                else if (Rules.Recites(t, p)) (x.Wishes, x.Note) = (true, "Recita nel sonno.");
                else if (Wishing(t, p, night)) (x.Wishes, x.Note) = (true, "Stanotte desidera qualcosa.");
                else if (talk != null) x.Note = talk.act.Length > 0 ? "Si ricorda di te, e di quello che gli hai chiesto.".Replace("gli hai", p.E("gli hai", "le hai")) : "Si ricorda di te.";
                return x;
            }).OrderByDescending(x => x.Wishes).ThenByDescending(x => x.Note.Length > 0).ThenBy(x => x.Id).ToList();
        }

        /// <summary>Le offerte già pronte non ci sono ogni notte: a ognuno capita circa una notte su quattro.</summary>
        private static bool Wishing(Town t, Person p, int night) => new Fate(t.seed, night, p.id, 71).Range(0, 4) == 0;

        public static SleepTalk Find(PhaseOneState s, string town, int who) => s.sleepers.Find(x => x.town == town && x.who == who);
        internal static Plot Busy(PhaseOneState s, string town, int who) => s.plots.Find(p => p.dreamt && !p.over && !p.begun && p.town == town && p.dreamer == who);

        /// <summary>Si entra nel sogno. Null se stanotte non si può.</summary>
        public static SleepTalk Enter(PhaseOneState s, string town, int who)
        {
            var t = Residents.Find(s, town)?.town;
            if (t == null || !Suits(t, t.Get(who)) || Busy(s, town, who) != null) return null;
            var k = Find(s, town, who);
            var first = s.sleepers.All(x => x.town != town);
            if (k == null) s.sleepers.Add(k = new SleepTalk { town = town, who = who });
            if (k.night == NightOf(s)) return k.over ? null : k;
            (k.night, k.fear, k.ready, k.over, k.said) = (NightOf(s), 0, false, false, "");
            k.nights++;
            k.calm = first && Keepsakes.Carries(s, Items.Ribbon);
            var m = new Mind(s, k);
            // Chi c'era può non esserci più.
            if (k.toward.Length > 0 && m.Get(k.toward) == null) k.toward = "";
            if (k.where.Length > 0 && m.Get(k.where) == null) k.where = "";
            k.answer = Tells(m) ? Opening(m, k) : k.nights == 1 && m.T.still.Stage(m.T.day) >= Still.Near && !m.T.still.hers ? Settled : k.nights == 1 ? m.Say("apre") : k.act.Length > 0 ? $"Ancora tu. L’altra volta mi hai chiesto di {Phrase(m, k)}. Non l’ho scordato." : "Ancora tu. Pensavo di averti sognata.";
            return k;
        }

        // ---------------------------------------------------------------- cosa sa

        /// <summary>La testa di uno che dorme: chi e cosa conosce, cosa desidera, e come parla.</summary>
        internal sealed partial class Mind
        {
            public readonly Town T;
            public readonly Person P;
            public readonly List<Bubble> Knows = new List<Bubble>();
            public readonly Person Loved;
            public readonly Desire Wants;

            public Mind(PhaseOneState s, SleepTalk k) : this(k.town, Residents.Find(s, k.town).town, k.who) { }

            private Mind(string town, Town t, int who)
            {
                T = t;
                P = t.Get(who);
                Wants = P.desire == Desire.Comando && t.chief == P.id ? Desire.Gloria : P.desire;
                if (Wants == Desire.Amore) Loved = (P.traces.Where(x => x.mark == Mark.Love).Select(x => t.Get(x.about)).FirstOrDefault(p => Suits(t, p))) ?? t.people.Where(p => Suits(t, p) && Settlers.Suits(P, p) && P.Feels(p) >= 0).OrderByDescending(p => P.Feels(p)).ThenBy(p => p.id).FirstOrDefault();
                People(town);
                var (place, thing) = Work(P.job);
                Put(Bubble.Place, place, 1);
                foreach (var x in new[] { "la locanda", "il portone", "la casa del capo", "il pozzo" }.OrderBy(x => new Fate(t.seed, 0, P.id, 73 + x.Length).Range(0, 100)).Take(2)) Put(Bubble.Place, x, x == "la locanda" ? 1 : 0);
                // Quando l’acqua fa paura, al pozzo ci pensano tutti.
                if (t.blight.Stage(t.day) != Blight.None) Put(Bubble.Place, "il pozzo", -1);
                Put(Bubble.Thing, thing, 1);
                Put(Bubble.Thing, P.id % 2 == 0 ? "la cassa del paese" : "il sigillo del capo", 0);
            }

            private void People(string town)
            {
                var near = T.people.Where(p => p != P && Suits(T, p)).ToList();
                int Weight(Person p) => P.Feels(p);
                bool Marked(Person p) => P.traces.Any(x => x.about == p.id);
                var kin = near.Where(p => P.KinOf(p) != Kin.None).OrderByDescending(Weight).ThenBy(p => p.id).Take(2);
                var dear = near.OrderByDescending(p => p == Loved).ThenByDescending(Weight).ThenBy(p => p.id).Where(p => p == Loved || Weight(p) >= 2).Take(2);
                var foe = near.OrderByDescending(Marked).ThenBy(Weight).ThenBy(p => p.id).Where(p => Weight(p) <= -2).Take(2);
                var known = near.Where(p => p.id == T.chief).Concat(near.OrderBy(p => Math.Abs(Weight(p))).ThenBy(p => (p.id * 7 + P.id * 3) % 31).ThenBy(p => p.id).Take(1));
                foreach (var p in kin.Concat(dear).Concat(foe).Concat(known).Distinct())
                {
                    if (Knows.Any(x => x.Text == p.name) || p.name == P.name || Knows.Count == 7) continue;
                    var v = Weight(p);
                    var heart = p == Loved || v >= 6 ? 2 : v >= 2 ? 1 : v > -2 ? 0 : v > -6 ? -1 : -2;
                    Knows.Add(new Bubble { Id = "p" + p.id, Text = p.name, Kind = Bubble.Person, Heart = heart, Who = p, Voice = Residents.Voice(town, p) });
                }
                // "Aurelia da Borgofosco" si chiama anche solo Aurelia, se non ce n'è un'altra.
                string First(string name) => name.Split(' ')[0];
                foreach (var b in Knows)
                {
                    var whole = Regex.Escape(Flat(b.Text));
                    b.Word = Words($@"\b({whole}{(Knows.Any(x => x != b && First(x.Text) == First(b.Text)) ? "" : "|" + Regex.Escape(Flat(First(b.Text))))})\b");
                }
            }

            private void Put(char kind, string the, int heart)
            {
                if (Knows.Any(x => x.Text == the)) return;
                Knows.Add(new Bubble { Id = the, Text = the, Kind = kind, Heart = heart, Word = Words($@"\b{Regex.Escape(Flat(Bare(the)))}\b") });
            }

            public Bubble Get(string id) => Knows.Find(x => x.Id == id);
        }

        /// <summary>Dove lavora, e la cosa che ha in mano tutto il giorno.</summary>
        private static readonly Dictionary<string, (string place, string thing)> Works = new Dictionary<string, (string, string)>
        {
            ["capo del paese"] = ("la casa del capo", "il registro delle tasse"), ["fabbro"] = ("la fucina", "il martello grosso"), ["erborista"] = ("il banco delle erbe", "le radici amare"),
            ["mugnai"] = ("il mulino", "i sacchi di farina"), ["aiuto al mulino"] = ("il mulino", "i sacchi di farina"), ["oste"] = ("la locanda", "il boccale buono"), ["ortolan"] = ("l’orto", "la torta di rape"),
            ["mercante"] = ("la bottega", "la cassa chiusa"), ["guardia"] = ("il portone", "le chiavi"), ["contadin"] = ("il campo", "la zappa"), ["lavandai"] = ("il lavatoio", "le lenzuola"),
            ["fornai"] = ("il forno", "il pane"), ["vasai"] = ("la fornace", "il vaso grande"), ["garzon"] = ("il magazzino", "il secchio"), ["maestro d’armi"] = ("il cortile", "la spada di legno"),
            ["maestra d’armi"] = ("il cortile", "la spada di legno"), ["carrettier"] = ("la stalla", "il carro"), ["conciat"] = ("la conceria", "le pelli"), ["boscaiol"] = ("il bosco", "l’ascia"),
            ["minat"] = ("la cava", "il piccone"), ["macella"] = ("la macelleria", "il coltello grande"), ["cacciat"] = ("il bosco", "l’arco"), ["pastor"] = ("il pascolo", "il campanaccio"),
            ["rigattier"] = ("la soffitta", "lo specchio"), ["serratura"] = ("l’officina", "le chiavi"), ["sfaccendat"] = ("la panchina", "i dadi"), ["scrivan"] = ("l’archivio", "l’inchiostro"),
            ["candela"] = ("la cereria", "le candele"), ["maestro di scuola"] = ("la scuola", "i libri"), ["maestra di scuola"] = ("la scuola", "i libri"), ["sacerdot"] = ("il tempio", "la campana"),
            ["becchin"] = ("il cimitero", "la pala"), ["guarit"] = ("l’infermeria", "le bende"), ["musicante"] = ("la piazza", "il liuto"), ["barbier"] = ("la barberia", "il rasoio"), ["bandit"] = ("la piazza", "la tromba")
        };

        private static (string place, string thing) Work(string job) => Works.OrderByDescending(x => x.Key.Length).Where(x => job.StartsWith(x.Key, StringComparison.Ordinal)).Select(x => x.Value).DefaultIfEmpty(("la piazza", "lo zaino")).First();

        // ---------------------------------------------------------------- cosa si può trascinare

        public static readonly IReadOnlyList<DreamAct> Acts = new[]
        {
            Make("uccidi", "uccidere", 3, 50, "p", @"uccid|ammazz|avvelen|accoltell|elimin", "di nascosto", "con una scusa"),
            Make("brucia", "bruciare", 1, 40, "lc", @"bruci|incendi|\b(dai|dare) fuoco", "di nascosto"),
            Make("caccia", "cacciare", 1, 40, "p", @"\bcacci(a|are|alo|ala)\b|scacci|\bmand\w* via|spodest|roves", "con la forza", "davanti a tutti", "con una scusa"),
            Make("apri", "aprire", 0, 20, "lc", @"\bapr(i|ire|ilo|ila|ili|ile|irai)\b|lasci\w* apert|spalanc|sblocc", "di nascosto"),
            Make("nascondi", "nascondere", 0, 20, "c", @"nascond(i|er|il)\w*|sotterr|seppell", "di nascosto", "con una scusa"),
            Make("segui", "spiare", 0, 25, "pl", @"\bsegui|\bspia|sorvegli|pedin|tieni d.occhio", "di nascosto", "con una scusa"),
            Make("affronta", "affrontare", 1, 35, "p", @"affront|\bsfid|\baccus|\blitig|minaccia\w*|picchi|\bcolpisc|vendic", "davanti a tutti", "con la forza"),
            Make("ruba", "rubare", 1, 35, "pc", @"\b(de)?rub(a|are|agli|ale|alo|ala|ali|alle)\b|\bprend(i|ere|igli|ile|ilo|ila)\b|sottra|svuota|port(a|agli|ale) via", "di nascosto", "con una scusa"),
            Make("regala", "portare un regalo", 0, 20, "p", @"regal|\bdona\b|\bdonare|\bcucina\b|\bport(a|ale|agli|are)\b|consegn", "di nascosto", "davanti a tutti"),
            Make("parla", "parlare", 0, 15, "p", @"\bparl(a|are|agli|ale)\b|convinc|\bracconta|confessa|\bdi(gli|lle)\b|\bchiedi a\b|consola|perdona", "con le buone", "di nascosto", "davanti a tutti"),
            Make("vai", "andare", 0, 15, "lp", @"\bva(i|cci)\b|\bandare|\bentra\b", "di nascosto", "con le buone")
        };

        private static DreamAct Make(string id, string doing, int evil, int risk, string on, string word, params string[] hows) =>
            new DreamAct { Id = id, Verb = id, Doing = doing, Evil = evil, Risk = risk, On = on, Word = Words(word), Hows = hows };

        static Sleepers()
        {
            const string open = "|il pozzo|il bosco|il campo|il pascolo|la piazza|la cava|il cortile|la panchina|il lavatoio|";
            ActOf("apri").Never = open;
            ActOf("apri").Only = "|la cassa del paese|la cassa chiusa|il vaso grande|i sacchi di farina|il registro delle tasse|i libri|lo zaino|";
            ActOf("brucia").Never = "|il pozzo|la piazza|la cava|il cortile|il lavatoio|la fucina|il forno|la fornace|";
            ActOf("brucia").Only = "|il registro delle tasse|i sacchi di farina|la spada di legno|il carro|le lenzuola|le pelli|i libri|il liuto|lo zaino|le bende|il pane|";
        }

        internal static DreamAct ActOf(string id) => Acts.FirstOrDefault(a => a.Id == id);

        /// <summary>Come, e di quanto cambia il rischio.</summary>
        private static readonly (Regex word, string text, int risk)[] Hows =
        {
            (Words(@"di nascosto|in silenzio|senza far\w* (vedere|sentire|scoprire)|nessuno (ti )?(deve|veda)|piano piano"), "di nascosto", -12),
            (Words(@"davanti a tutti|ad alta voce|pubblic"), "davanti a tutti", 12),
            (Words(@"con le buone|con gentilezza|gentil|con calma|sorrid"), "con le buone", -8),
            (Words(@"con la forza|con violenza|a pugni|sfond"), "con la forza", 12),
            (Words(@"con (una scusa|l.inganno)|\bfing|\bmenti\b"), "con una scusa", -5)
        };

        /// <summary>Quando, e tra quanti giorni è.</summary>
        private static readonly (Regex word, string text, int days)[] Whens =
        {
            (Words(@"stanotte|questa notte"), "stanotte", 1), (Words(@"domani (notte|sera)"), "domani notte", 2), (Words(@"all.alba|domattina|domani mattina"), "all’alba", 1),
            (Words(@"quando (lui |lei |tutti |il paese )?dorm\w*"), "quando tutti dormono", 1), (Words(@"\bmercato\b"), "il giorno del mercato", 5), (Words(@"tra (qualche|due|tre) giorn"), "tra qualche giorno", 3),
            (Words(@"\bsubito\b|\badesso\b|appena ti svegli"), "appena si sveglia", 1), (Words(@"stasera"), "stasera", 1), (Words(@"\bdomani\b"), "domani", 2)
        };

        private static readonly string[] Moments = { "stanotte", "domani notte", "all’alba", "quando tutti dormono" };
        internal const string AskDesire = "Che cosa desideri?", AskFear = "Di che cosa hai paura?";

        /// <summary>I nomi che gli galleggiano intorno. Con la paura svaniscono, da quelli che contano meno.</summary>
        public static List<Bubble> Names(PhaseOneState s, SleepTalk k)
        {
            var all = new Mind(s, k).Knows;
            var lost = k.fear < 2 ? 0 : (k.fear - 1) * 2;
            var weak = all.OrderBy(b => Math.Abs(b.Heart)).ThenBy(b => b.Kind == Bubble.Person).Take(Math.Max(0, Math.Min(lost, all.Count - 3))).ToList();
            return all.Where(b => !weak.Contains(b)).ToList();
        }

        /// <summary>Le parole che servono adesso, a parte dai nomi: quello che la frase, o la missione, non ha ancora. Così si può fare tutto senza scrivere.</summary>
        /// <param name="text">La frase scritta finora.</param>
        public static List<Bubble> Words(PhaseOneState s, SleepTalk k, string text)
        {
            var m = new Mind(s, k);
            var r = Read(m, text ?? "");
            var l = new List<Bubble>();
            void Add(char kind, string t) => l.Add(new Bubble { Id = t, Text = t, Kind = kind });
            var act = r.Act ?? (r.Empty ? ActOf(k.act) : null);
            if (r.Empty) foreach (var x in Pieces(m)) Add(Bubble.Tale, x);
            if (!k.price && !r.Offers) Add(Bubble.Promise, Promise(m));
            if (act == null)
            {
                // Se c'è già un nome, solo quello che gli si può fare.
                var target = r.Names.FirstOrDefault();
                foreach (var a in Acts.Where(a => target == null || a.Fits(target) || a.Id == "regala" && target.Kind == Bubble.Thing)) Add(Bubble.Act, a.Verb);
            }
            else
            {
                if (r.How == null && (k.how.Length == 0 || !r.Empty)) foreach (var h in act.Hows) Add(Bubble.How, h);
                if (r.When == null && (k.when.Length == 0 || !r.Empty)) foreach (var q in Moments) Add(Bubble.When, q);
            }
            if (r.Empty)
            {
                if (!k.pushes.Contains("ascolto")) Add(Bubble.Ask, AskDesire);
                if (!k.pushes.Contains("timore")) Add(Bubble.Ask, AskFear);
            }
            return l;
        }

        /// <summary>Le frasi già scritte: le offerte, le notti in cui desidera qualcosa. Una che fa danni e una che aiuta.</summary>
        public static List<string> Offers(PhaseOneState s, SleepTalk k)
        {
            var m = new Mind(s, k);
            var l = new List<string>();
            if (k.price || !Wishing(m.T, m.P, k.night)) return l;
            void Add(string act, Bubble b, string when, string how)
            {
                if (b != null) l.Add($"{Promise(m)}. In cambio, {when} {(act == "regala" ? "porta un regalo" : act)} {Join(act, b)}, {how}.");
            }
            var folk = m.Knows.Where(b => b.Kind == Bubble.Person).ToList();
            Bubble Best(string act, IEnumerable<Bubble> from) => from.FirstOrDefault(b => Needs(m, ActOf(act), b) <= 3);
            var foes = folk.OrderBy(b => b.Heart).ToList();
            if (Best("affronta", foes.Where(b => b.Heart < 0)) is { } foe && m.P.id % 2 == 0) Add("affronta", foe, "domani notte", "davanti a tutti");
            else if (Best("ruba", foes) is { } rich) Add("ruba", rich, "domani notte", "di nascosto");
            else Add("apri", m.Knows.First(b => b.Kind == Bubble.Place && ActOf("apri").Fits(b)), "stanotte", "di nascosto");
            if (folk.Where(b => b.Who != m.Loved).OrderByDescending(b => b.Heart).FirstOrDefault() is { } dear)
            {
                if (m.P.id % 3 == 0) Add("regala", dear, "all’alba", "di nascosto");
                else Add("parla", dear, "stanotte", "con le buone");
            }
            else Add("vai", m.Knows.First(b => b.Kind == Bubble.Place), "stanotte", "di nascosto");
            return l;
        }

        private static readonly Regex Hanging = Words(@"\b(il|lo|la|i|gli|le|del|dello|della|dei|degli|delle|al|allo|alla|ai|agli|alle|dal|dallo|dalla|dai|dagli|dalle|nel|nello|nella|nei|negli|nelle|sul|sullo|sulla|sui|sugli|sulle)$");

        /// <summary>Lascia cadere un fumetto nella frase, e la frase resta in italiano: "parla" e "Murna" fanno "parla con Murna".</summary>
        public static string Drop(PhaseOneState s, SleepTalk k, string text, Bubble b)
        {
            var m = new Mind(s, k);
            var t = (text ?? "").Trim();
            var r = Read(m, t);
            string Tail(string x)
            {
                if (t.Length == 0) return Cap(x);
                return t + " " + (".!?".IndexOf(t[t.Length - 1]) >= 0 ? Cap(x) : x);
            }
            string all;
            switch (b.Kind)
            {
                case Bubble.Act:
                    // Prima il nome e poi l'azione: si rimette in ordine.
                    var only = r.Names.Count == 1 && Flat(t) == Flat(r.Names[0].Text) ? r.Names[0] : null;
                    all = only != null ? Cap(b.Text + " " + Join(b.Text, only)) : Tail(b.Text);
                    break;
                case Bubble.Promise:
                    all = t.Length == 0 ? b.Text + ". In cambio," : t.TrimEnd('.', ',', ' ') + ". " + Cap("in cambio " + char.ToLower(b.Text[0]) + b.Text.Substring(1));
                    break;
                case Bubble.Ask:
                case Bubble.Tale: return b.Text;
                case Bubble.How:
                case Bubble.When: all = Tail(b.Text); break;
                default:
                    var act = r.Act;
                    if (Hanging.IsMatch(Flat(t))) all = t + " " + Bare(b.Text);
                    else if (Regex.IsMatch(Flat(t), @"\b(a|con|da|di|verso|su|per|contro)$")) all = t + " " + b.Text;
                    else if (act != null && (r.Toward == null || (act.Id == "ruba" || act.Id == "regala") && r.Toward.Kind != b.Kind)) all = Tail(act.Fits(b) ? Join(act.Id, b) : b.Text);
                    else all = Tail(b.Text);
                    break;
            }
            return all.Length > Longest ? t : all;
        }

        /// <summary>Come si lega un nome a un'azione: "con Murna", "a Baldrin", "al mulino".</summary>
        private static string Join(string act, Bubble b) => act switch
        {
            "parla" => "con " + b.Text,
            "regala" when b.Kind == Bubble.Person => To("a", b),
            "ruba" when b.Kind == Bubble.Person => To("a", b),
            "vai" => To(b.Kind == Bubble.Person ? "da" : "a", b),
            _ => b.Text
        };

        /// <summary>"a Ulmak", "ad Ada", "alla locanda", "all’orto"; con "da": "dal pozzo".</summary>
        private static string To(string prep, Bubble b)
        {
            var n = b.Text;
            if (b.Kind == Bubble.Person) return (prep == "a" && n[0] == 'A' ? "ad" : prep) + " " + n;
            foreach (var (article, end) in new[] { ("il ", "l "), ("lo ", "llo "), ("la ", "lla "), ("l’", "ll’"), ("i ", "i "), ("gli ", "gli "), ("le ", "lle ") })
                if (n.StartsWith(article, StringComparison.Ordinal)) return prep + end + n.Substring(article.Length);
            return prep + " " + n;
        }

        // ---------------------------------------------------------------- strumenti

        private static Regex Words(string pattern) => new Regex(pattern, RegexOptions.CultureInvariant);

        /// <summary>Senza maiuscole e con un apostrofo solo, per confrontare.</summary>
        private static string Flat(string s) => Regex.Replace(s.ToLowerInvariant().Replace('’', '\'').Replace('`', '\''), @"\s+", " ").Trim();

        private static string Bare(string the)
        {
            foreach (var a in new[] { "il ", "lo ", "la ", "i ", "gli ", "le ", "l’" })
                if (the.StartsWith(a, StringComparison.Ordinal)) return the.Substring(a.Length);
            return the;
        }

        private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
