using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un posto accanto a Fosco. I posti sono due, quello di Ottavia e quello di Nello, e i copioni parlano ai posti; chi ci sta seduto può cambiare.
    /// </summary>
    [Serializable]
    public sealed class Companion
    {
        /// <summary>Il posto (<see cref="Cast.Ottavia"/> o <see cref="Cast.Nello"/>), chi ci sta (vuoto = chi c'era all'inizio), e chi lo occupa solo per questo lavoro (vuoto = nessuno).</summary>
        public string seat = "", who = "", guest = "";
        /// <summary>Il giorno in cui sono arrivati, quanti pezzi del loro desiderio sono venuti fuori, e quando l'ultimo.</summary>
        public int since = 1, hints, hintDay;
        /// <summary>L'ultimo giorno in cui poteva arrivare la notizia, e se è arrivata.</summary>
        public int rolled;
        public bool news;
        /// <summary>Se ne va, ma non subito (<see cref="Partings.Last"/>, <see cref="Partings.Road"/>, <see cref="Partings.Held"/>); da quando, quanti lavori avevano fatto, e dove lo accompagnano.</summary>
        public string bye = "", toward = "";
        public int byeDay, byeJobs;
        /// <summary>L'amicizia con Fosco di chi è rimasto in locanda, mentre un altro è al suo posto.</summary>
        public int kept;
    }

    /// <summary>Qualcuno che se n'è andato per la sua strada, e che nel mondo c'è ancora.</summary>
    [Serializable]
    public sealed class Gone
    {
        /// <summary>Chi, con quale warlock stava (vuoto = Fosco), quando, da dove, e come si sono lasciati (<see cref="Partings.Warm"/>...).</summary>
        public string who = "", with = "", city = "";
        public int day, how;
        /// <summary>Se ne è già saputo qualcosa.</summary>
        public bool told;
    }

    /// <summary>
    /// Gli addii. Trovare un compagno è facile, lasciarlo si deve sentire: ognuno vuole una cosa più di tutte (<see cref="Goals"/>), la fa capire a pezzi, e
    /// quando è pronto lo dice, una sera in una città con la gilda. Non bastano i litigi: possono solo rendere brutto l'addio. La patrona c'è sempre, e
    /// può dire la sua. Vale per tutti i gruppi. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Partings
    {
        /// <summary>Gli addii si contano in anni: circa uno all'anno per gruppo. Mai prima di questi giorni insieme; comunque dopo questi altri; e tra un addio e l'altro, nello stesso gruppo, almeno questi.</summary>
        public const int AtLeast = 270, AtMost = 720, Between = 330;
        /// <summary>Quante volte su cento, ogni giorno in città, arriva la notizia che anticipa tutto.</summary>
        private const int NewsChance = 1;
        /// <summary>Ogni quanti giorni viene fuori un altro pezzo del desiderio, e quanti sono.</summary>
        private const int HintEvery = 60;
        public const int Hints = 3;
        /// <summary>Quanto si aspetta l'ultimo lavoro se non se ne trova uno, e quanto resta chi è stato trattenuto.</summary>
        private const int LastWait = 12, HeldFor = 90;
        /// <summary>Quanto costa trattenerlo.</summary>
        public const int HoldCost = 2;
        /// <summary>La vita in più che dà il ricordo di un amico; e dopo quanti giorni si sa cosa ne è stato.</summary>
        public const int KeepsakeLife = 2;
        private const int NewsAfter = 60;
        /// <summary>Con quanti lavori insieme, in un altro gruppo, si diventa amici.</summary>
        private const int Fond = 60;

        /// <summary>Un ultimo lavoro insieme, la strada fatta con lui, o la patrona che non l'ha lasciato andare.</summary>
        public const string Last = "lavoro", Road = "strada", Held = "trattenuto";
        /// <summary>Come ci si lascia.</summary>
        public const int Warm = 1, Plain = 0, Sour = -1;

        private const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, M = Cast.Tessitrice, Tale = "";

        // ---------------------------------------------------------------- i posti

        public static Companion Seat(PhaseOneState s, string seat)
        {
            var c = s.company.Find(x => x.seat == seat);
            if (c == null) s.company.Add(c = new Companion { seat = seat });
            return c;
        }

        private static IEnumerable<Companion> Seats(PhaseOneState s) => s.WithNello ? new[] { Seat(s, O), Seat(s, N) } : new[] { Seat(s, O) };

        /// <summary>Chi sta davvero in questo posto, adesso.</summary>
        public static string Holder(PhaseOneState s, string seat) => s.company.Find(x => x.seat == seat) is { } c ? c.guest.Length > 0 ? c.guest : Own(c) : seat;
        private static string Own(Companion c) => c.who.Length > 0 ? c.who : c.seat;

        /// <summary>Le classi di chi viaggia con Fosco.</summary>
        internal static IEnumerable<string> Trades(PhaseOneState s) => (s.WithNello ? new[] { O, N } : new[] { O }).Select(seat => Classes.Of(Holder(s, seat)));

        /// <summary>Chi è arrivato dopo, pronto a combattere; null se al suo posto c'è ancora chi c'era all'inizio.</summary>
        internal static Fighter Fighter(PhaseOneState s, string seat)
        {
            if (!(Guild.Find(Holder(s, seat)) is { } m)) return null;
            var kit = s.KitOf(seat);
            var f = Wardrobe.Dress(Guild.Fighter(m.Id, s.level), kit, m.Body);
            Guild.Grow(f, s.level);
            f.potions = kit.potions;
            f.id = seat;
            return Classes.Train(f, m.Id, s.level, kit);
        }

        private static string Other(string seat) => seat == O ? N : O;

        private static string Stored(string who) => "via:" + who;

        /// <summary>Uno si alza e un altro si siede: ognuno si porta via la sua roba, le ferite e le abitudini.</summary>
        private static void Change(PhaseOneState s, Companion c, Action change)
        {
            var kit = s.KitOf(c.seat);
            kit.who = Stored(Holder(s, c.seat));
            change();
            var mine = s.kits.Find(k => k.who == Stored(Holder(s, c.seat)));
            if (mine != null) mine.who = c.seat;
            s.wounds.RemoveAll(w => w.who == c.seat);
            s.habits.RemoveAll(h => h.who == c.seat);
            Cast.Sit(s);
        }

        /// <summary>Chi della gilda può sedersi qui: i copioni danno del lei a un posto e del lui all'altro. Chi viaggia già con qualcuno no, e chi se n'è andato torna solo se non c'è altri.</summary>
        internal static List<GuildMember> Free(PhaseOneState s, string seat)
        {
            var all = Guild.All.Where(m => Goals.Of(m.Id).Female == (seat == O) && !Taken(s, m.Id)).ToList();
            var fresh = all.Where(m => s.gone.All(g => g.who != m.Id) && s.pacted.All(p => !p.band.fallen.Contains(m.Id))).ToList();
            return fresh.Count > 0 ? fresh : all;
        }

        /// <summary>Sta già in un gruppo, magari seduto in locanda ad aspettare.</summary>
        internal static bool Taken(PhaseOneState s, string who) => s.company.Any(c => c.who == who || c.guest == who) || s.pacted.Any(p => !p.dead && (p.band.mates.Any(m => m.id == who) || p.band.resting.Any(m => m.id == who)));

        // ---------------------------------------------------------------- il desiderio, a pezzi

        private static Companion Hinting(PhaseOneState s) =>
            !s.InWorld ? null : Seats(s).Where(c => c.guest.Length == 0 && c.hints < Hints && s.day - Math.Max(c.hintDay, c.since) >= HintEvery).OrderBy(c => c.hints).ThenBy(c => c.since).FirstOrDefault();

        /// <summary>Tornati da un lavoro, qualcuno si lascia scappare qualcosa. Vuoto se no.</summary>
        internal static IEnumerable<Line> Hint(PhaseOneState s)
        {
            if (Hinting(s) is { } c) yield return new Line(c.seat, Goals.Of(Own(c)).Hints[c.hints]);
        }

        internal static void Hinted(PhaseOneState s)
        {
            if (!(Hinting(s) is { } c)) return;
            c.hints++;
            c.hintDay = s.day;
        }

        private static int Jobs(PhaseOneState s) => s.quests.Count(q => q.done);

        /// <summary>Se quella notizia arriva oggi: si tira una volta al giorno.</summary>
        private static bool Hears(PhaseOneState s, ref int rolled, int day)
        {
            if (rolled == day) return false;
            rolled = day;
            return s.dice.Range(0, 100) < NewsChance;
        }

        /// <summary>
        /// Chi deve parlare stasera; null se nessuno. Prima chi aveva già detto che se ne andava. Uno alla volta, e mai con un esercito in strada o una
        /// lettera da consegnare: quelle sere sono già occupate.
        /// </summary>
        private static Companion Leaver(PhaseOneState s)
        {
            if (s.leaving.Length > 0) return Seat(s, s.leaving);
            if (s.hiring.Length > 0 || s.siege.phase.Length > 0 || s.rite.phase.Length > 0 || s.world.order.Length > 0 || s.joint.phase.Length > 0) return null;
            var going = s.company.Find(c => c.bye.Length > 0);
            if (going != null)
                return going.bye == Held ? s.day - going.byeDay >= HeldFor ? going : null
                    : going.bye == Road ? s.world.at == going.toward ? going : null
                    : Jobs(s) > going.byeJobs || s.day - going.byeDay >= LastWait ? going : null;
            if (s.lastBye > 0 && s.day - s.lastBye < Between) return null;
            foreach (var c in Seats(s).Where(c => c.guest.Length == 0 && c.hints >= Hints && Free(s, c.seat).Count > 0).OrderBy(c => c.since))
            {
                var days = s.day - c.since;
                if (days < AtLeast) continue;
                var goal = Goals.Of(Own(c));
                if (!c.news) c.news = Hears(s, ref c.rolled, s.day);
                if (c.news || s.level >= goal.Level && days >= goal.Days || days >= AtMost) return c;
            }
            return null;
        }

        /// <summary>Stasera qualcuno saluta. Da chiedere quando sono fermi in una città con la gilda.</summary>
        internal static bool Tonight(PhaseOneState s)
        {
            // Da qui in poi è deciso: anche se la serata passa mezzanotte, chi parla resta lo stesso.
            s.leaving = Leaver(s)?.seat ?? "";
            return s.leaving.Length > 0;
        }

        /// <summary>Se stanno accompagnando qualcuno, la città dove va; se no vuoto.</summary>
        internal static string Toward(PhaseOneState s) => s.company.Find(c => c.bye == Road)?.toward ?? "";

        /// <summary>Si parla dell'addio, o si sta scegliendo chi viene dopo.</summary>
        private static int Bond(PhaseOneState s, string seat) => seat == O ? s.bond : s.nello;

        private static int Tone(PhaseOneState s, Companion c) => c.bye == Held || Bond(s, c.seat) <= -3 ? Sour : Bond(s, c.seat) >= 3 ? Warm : Plain;

        // ---------------------------------------------------------------- l'addio

        /// <summary>In che ordine stanno le risposte. L'ultima c'è solo se c'è un posto dove accompagnarlo.</summary>
        private const int Go = 0, OneMore = 1, Hold = 2, Silence = 3, Along = 4;

        /// <summary>Chi sta per andarsene; da chiedere solo nella tappa dell'addio.</summary>
        public static string Leaving(PhaseOneState s) => (Leaver(s) ?? Seat(s, O)).seat;

        /// <summary>La sera dell'addio: la prima volta lo dice e si decide, la seconda si saluta e basta.</summary>
        public static List<Line> Farewell(PhaseOneState s, WorldMap map)
        {
            var c = Leaver(s) ?? Seat(s, O);
            var g = Goals.Of(Own(c));
            var name = Cast.Name(c.seat);
            var other = s.WithNello ? Other(c.seat) : "";
            if (c.bye.Length > 0)
                return Dialogues.Chain(s, new[]
                {
                    new Line(Tale, c.bye == Road ? $"La strada finisce qui. {name} guarda la città, poi loro, poi di nuovo la città."
                        : c.bye == Held ? $"{name} ha lo zaino già chiuso. Non lo appoggia nemmeno."
                        : $"L’ultimo lavoro è finito. {name} ha diviso le monete, e poi non ha saputo cosa fare delle mani.")
                }, Ending(s, c, g, name));
            // Il tono non dipende da quello che si dice adesso: se no il discorso già fatto cambierebbe.
            var opening = new List<Line>
            {
                new Line(Tale, c.news ? $"La sera, in locanda, un messaggero chiede di {name}. Legge ad alta voce, perché lo pagano a parola: «{g.News}»" : $"La sera, in locanda, {name} non tocca la zuppa. È ancora calda, e a questo tavolo non era mai successo."),
                new Line(c.seat, g.Asks)
            };
            if (other.Length > 0) opening.Add(new Line(other, other == O ? "Lo sapevo da un pezzo. Non ho detto niente. Di solito non dico niente." : "È una bella notizia. Adesso esco un momento, che mi è entrata una cosa nell’occhio."));
            var them = g.Female ? "la" : "lo";
            var choices = new List<Choice>
            {
                new Choice
                {
                    Text = $"«Lascia{them} andare, tesoro. Certi fili si allungano, non si strappano.»", Kind = "Un addio stasera", Devotion = 1, Note = $"Hai detto a Fosco di lasciare andare {name}",
                    Then = new[] { new Line(F, "Allora... vai. Si dice così? Vai.") }
                },
                new Choice
                {
                    Text = "«Chiedi un ultimo lavoro insieme.»", Kind = "Un ultimo lavoro", Note = $"Hai voluto un ultimo lavoro con {name}",
                    Then = new[] { new Line(F, "Un altro. Uno solo. Uno piccolo, ma lungo."), new Line(c.seat, "Uno. Poi vado davvero.") }
                },
                new Choice
                {
                    Text = $"«Fal{them} sentire in colpa. Funziona sempre.»", Kind = "Trattieni", Cost = HoldCost, Devotion = -1, Note = $"Hai trattenuto {name}, e non è stato bello",
                    Then = new[]
                    {
                        new Line(F, "Se vai tu, io una notte di queste non mi sveglio più. Lo dico così, per dire."), new Line(Tale, $"{name} rimette a posto lo zaino. Per un pezzo non parla nessuno."),
                        new Line(c.seat, "Una stagione. Poi non chiedermelo un’altra volta.")
                    }
                },
                new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = Alone(s, map, c) }
            };
            if (Place(s, map) is { } place)
                choices.Add(new Choice
                {
                    Text = $"«Accompagnate{them}. Voglio vedere dove finisce.»", Kind = "Fate la strada insieme", Bond = 0, Note = $"Hai voluto che accompagnassero {name}",
                    Then = new[] { new Line(F, $"Si passa da {place.Name}, no? Allora veniamo anche noi. Tanto non abbiamo da fare. Non abbiamo mai da fare."), new Line(c.seat, "Non serve. ...Grazie.") }
                });
            opening.Add(new Line(F, "Tu che le cose le sai prima. Cosa si dice, in questi casi?", choices.ToArray()));
            var ending = s.picks.Count > 0 && Outcome(s, map, c) == Go ? Ending(s, c, g, name) : Array.Empty<Line>();
            return Dialogues.Chain(s, opening.ToArray(), ending);
        }

        /// <summary>Cosa fanno se la patrona non dice niente: con un amico si fa la strada, con chi si sopporta appena si taglia corto.</summary>
        private static int ByThemselves(PhaseOneState s, WorldMap map, Companion c) => Tone(s, c) == Sour ? Go : Tone(s, c) == Warm && Place(s, map) != null ? Along : OneMore;

        private static Line[] Alone(PhaseOneState s, WorldMap map, Companion c) => ByThemselves(s, map, c) switch
        {
            Go => new[] { new Line(F, "Va bene. Allora vai.") },
            Along => new[] { new Line(F, $"Ti accompagniamo. Fino a {Place(s, map).Name}. È di strada. Non so per dove, ma è di strada."), new Line(c.seat, "Siete dei pessimi bugiardi. Grazie.") },
            _ => new[] { new Line(F, "Un altro lavoro. L’ultimo. Così lo sappiamo prima, che è l’ultimo."), new Line(c.seat, "Ci sto. Poi però vado.") }
        };

        private static int Outcome(PhaseOneState s, WorldMap map, Companion c) => s.picks.Count == 0 || s.picks[0] == Silence ? ByThemselves(s, map, c) : s.picks[0];

        /// <summary>La città con la gilda più vicina, oltre a questa: è da lì che si continua da soli.</summary>
        private static Region Place(PhaseOneState s, WorldMap map) =>
            map?.Get(s.world.at) == null ? null : map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != s.world.at).Select(r => (r, way: map.Path(s.world.at, r.Id))).Where(x => x.way.Count > 1).OrderBy(x => map.PathLength(x.way)).ThenBy(x => x.r.Id, StringComparer.Ordinal).FirstOrDefault().r;

        private static Line[] Ending(PhaseOneState s, Companion c, Goal g, string name) => Tone(s, c) switch
        {
            Warm => new[]
            {
                new Line(c.seat, g.Warm), new Line(F, "Io dagli addii di solito mi disfo. Stavolta provo a restare intero."), new Line(Tale, $"{name} lascia sul tavolo {g.Keepsake}. Finisce nella tasca interna di Fosco, dove prima c’era solo filo."),
                new Line(M, "Vedi, piccolo mio? Pesa. Vuol dire che c’era.")
            },
            Sour => new[] { new Line(c.seat, g.Sour), new Line(F, "Buon viaggio. Lo dico sul serio, purtroppo."), new Line(Tale, $"{name} chiude la porta piano. È molto peggio di quando la sbatteva.") },
            _ => new[] { new Line(c.seat, g.Plain), new Line(F, "Sì. Anche tu."), new Line(Tale, $"{name} si volta una volta sola, all’angolo. Fosco stava già salutando il muro.") }
        };

        /// <summary>La sera è finita. Rende la tappa che comincia: la gilda, se il posto è vuoto. Da chiamare prima di cambiare tappa.</summary>
        public static string Close(PhaseOneState s, WorldMap map)
        {
            var c = Leaver(s);
            if (c == null) return Steps.Mondo;
            s.leaving = "";
            var name = Cast.Name(c.seat);
            if (c.bye.Length == 0)
            {
                var outcome = Outcome(s, map, c);
                if (outcome != Go)
                {
                    c.bye = outcome == Hold ? Held : outcome == Along ? Road : Last;
                    (c.byeDay, c.byeJobs) = (s.day, Jobs(s));
                    if (c.bye == Road)
                    {
                        c.toward = Place(s, map).Id;
                        // La meta di prima non conta più: domani si parte per di là.
                        s.world.goal = "";
                        s.world.route.Clear();
                        s.world.ideas.Clear();
                        s.world.ideas.Add(c.toward);
                    }
                    // Chi ti chiede un altro giorno te ne regala uno: si torna a volersi un po' più bene. Chi ti trattiene, no.
                    Warmer(s, c.seat, c.bye == Held ? -3 : 1);
                    s.notes.Add(c.bye == Road ? $"{name} se ne va, ma fino a {Place(s, map).Name} ci vanno insieme" : c.bye == Held ? $"{name} voleva andarsene, ed è rimast{(Goals.Of(Own(c)).Female ? "a" : "o")}. Per ora" : $"{name} se ne va dopo un ultimo lavoro insieme");
                    return Steps.Mondo;
                }
            }
            var how = Tone(s, c);
            s.gone.Add(new Gone { who = Own(c), city = map?.Get(s.world.at)?.Name ?? "", day = s.day, how = how });
            s.notes.Add(how == Warm ? $"{name} se n’è andat{(Goals.Of(Own(c)).Female ? "a" : "o")} per la sua strada. A Fosco ha lasciato {Goals.Of(Own(c)).Keepsake}"
                : how == Sour ? $"{name} se n’è andat{(Goals.Of(Own(c)).Female ? "a" : "o")}, e non si sono salutati bene" : $"{name} se n’è andat{(Goals.Of(Own(c)).Female ? "a" : "o")} per la sua strada");
            s.lastBye = s.day;
            s.hiring = c.seat;
            var free = Free(s, c.seat);
            s.offered.Clear();
            while (free.Count > 0 && s.offered.Count < 2)
            {
                var one = free[s.dice.Range(0, free.Count)];
                free.Remove(one);
                s.offered.Add(one.Id);
            }
            return Steps.Gilda;
        }

        private static void Warmer(PhaseOneState s, string seat, int by)
        {
            if (seat == O) s.bond += by;
            else s.nello += by;
        }

        // ---------------------------------------------------------------- la gilda

        /// <summary>Per questo lavoro si può fare cambio alla gilda: una volta ogni tanto, e mai se qualcuno sta già per andarsene. Rende la tappa che comincia.</summary>
        /// <param name="walk">Quella che comincerebbe se no.</param>
        public static string BeforeJob(PhaseOneState s, WorldMap map, string walk)
        {
            if (!s.InWorld || !WorldTrip.IsCity(map?.Get(s.world.at)) || s.hiring.Length > 0 || s.company.Any(c => c.bye.Length > 0 || c.guest.Length > 0) || s.dice.Range(0, 100) >= LoanChance) return walk;
            var seat = Specialist(s) == N && s.WithNello ? N : O;
            var free = Free(s, seat);
            if (free.Count == 0) return walk;
            s.offered.Clear();
            s.offered.Add(free[s.dice.Range(0, free.Count)].Id);
            return Steps.Gilda;
        }

        /// <summary>Quante volte su cento, prima di un lavoro in una città con la gilda, qualcuno si offre.</summary>
        internal const int LoanChance = 25;

        /// <summary>Per i fantasmi e gli spariti si cambia chi prega; per bestie e ladri chi combatte.</summary>
        private static string Specialist(PhaseOneState s) => Errands.Of(s) is Story t && (t.Fact == Fact.Haunted || t.Fact == Fact.Missing) ? N : O;

        /// <summary>Chi si sta presentando, per la scena.</summary>
        public static IReadOnlyList<string> Offered(PhaseOneState s) => s.offered;
        /// <summary>Il posto di cui si parla.</summary>
        public static string Vacant(PhaseOneState s) => s.hiring.Length > 0 ? s.hiring : Goals.Of(s.offered[0]).Female ? O : N;

        /// <summary>Alla gilda: si sceglie chi prende il posto vuoto, o si decide se fare cambio per un lavoro.</summary>
        public static List<Line> AtTheGuild(PhaseOneState s, WorldMap map)
        {
            var city = map?.Get(s.world.at)?.Name ?? "";
            var seat = Vacant(s);
            var first = Guild.Find(s.offered[0]);
            if (s.hiring.Length == 0)
            {
                var name = Cast.Name(seat);
                var she = seat == O;
                return Dialogues.Chain(s, new[]
                {
                    new Line(Tale, $"Prima di partire passano dalla gilda di {city}. C’è un tavolo per chi cerca, uno per chi si offre, e uno per chi fa finta di niente. {first.Name} si alza dal terzo."),
                    new Line(first.Id, Goals.Of(first.Id).Hello), new Line(first.Id, "Quel foglio l’ho letto anch’io. È roba per me. Un cambio, solo per questo lavoro: alla gilda si fa così."),
                    new Line(seat, she ? "Un giorno seduta. Non so se ne sono capace." : "Potrei riposarmi. Potrei anche preoccuparmi tutto il tempo. Faccio tutte e due le cose."),
                    new Line(F, $"{first.Name} al posto di {name}, una volta sola. Tu che dici?",
                        new Choice { Text = "«Prova, caro. Le facce nuove raccontano di più.»", Kind = "Fate cambio", Note = $"Per un lavoro hai voluto {first.Name} al posto di {name}", Then = new[] { new Line(F, "Allora facciamo cambio. Per un giorno.") } },
                        new Choice { Text = "«Tieniti chi conosci.»", Kind = "Restate come siete", Devotion = 1, Then = new[] { new Line(F, "No, grazie. Ci siamo appena abituati."), new Line(first.Id, "Fa niente. Io sono qui. Sono sempre qui.") } },
                        new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(F, Swaps(s, seat) ? "Va bene, proviamo. Per un giorno." : "Un’altra volta, magari. Noi tre ormai sappiamo chi russa.") } })
                });
            }
            var talk = new List<Line>
            {
                new Line(Tale, $"La gilda di {city} resta aperta fino a tardi, per chi ha appena salutato qualcuno. La sedia è ancora calda."), new Line(first.Id, Goals.Of(first.Id).Hello)
            };
            var second = s.offered.Count > 1 ? Guild.Find(s.offered[1]) : null;
            if (second != null) talk.Add(new Line(second.Id, Goals.Of(second.Id).Hello));
            var choices = new List<Choice>();
            foreach (var m in new[] { first, second }.Where(m => m != null))
                choices.Add(new Choice { Text = $"«{m.Name}, tesoro. Ha dei bei sogni.»", Kind = char.ToUpper(m.Trade[0]) + m.Trade.Substring(1), Note = $"Alla gilda hai scelto {m.Name}", Then = Joins(m) });
            choices.Add(new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = Joins(first) });
            talk.Add(new Line(F, second == null ? "C’è solo una persona. Almeno non possiamo sbagliare. O sì?" : "Io le persone non le so scegliere. Di solito mi trovano loro, e poi si pentono. Chi?", choices.ToArray()));
            return Dialogues.Chain(s, talk.ToArray());
        }

        private static Line[] Joins(GuildMember m) => new[] { new Line(F, $"{m.Name}. Piacere. Io sono Fosco. Ogni tanto parlo da solo, non farci caso."), new Line(m.Id, "Tutti parlano da soli. Si parte presto?"), new Line(Tale, $"Quella sera, al tavolo, {m.Name} si siede al posto vuoto. Nessuno dice niente, e un po’ è come dirlo.") };

        /// <summary>Se decidono loro: fanno cambio se con chi resta non va benissimo.</summary>
        private static bool Swaps(PhaseOneState s, string seat) => Bond(s, seat) < 3;

        /// <summary>Finito alla gilda. Rende la tappa che comincia. Da chiamare prima di cambiare tappa.</summary>
        public static string Settle(PhaseOneState s)
        {
            var pick = s.picks.Count > 0 ? s.picks[0] : int.MaxValue;
            var c = Seat(s, Vacant(s));
            if (s.hiring.Length == 0)
            {
                if (pick == 0 || pick != 1 && Swaps(s, c.seat))
                {
                    var (guest, stays) = (s.offered[0], Cast.Name(c.seat));
                    Change(s, c, () => c.guest = guest);
                    c.kept = Bond(s, c.seat);
                    Warmer(s, c.seat, -c.kept);
                    s.notes.Add($"Per un lavoro {Cast.Name(guest)} ha preso il posto di {stays}");
                }
                s.offered.Clear();
                return Errands.Of(s)?.Walk ?? Steps.Mondo;
            }
            var who = s.offered[pick < s.offered.Count ? pick : 0];
            Change(s, c, () =>
            {
                c.who = who;
                (c.since, c.hints, c.hintDay, c.rolled, c.news) = (s.day, 0, s.day, 0, false);
                (c.bye, c.toward, c.byeDay, c.byeJobs) = ("", "", 0, 0);
            });
            Warmer(s, c.seat, -Bond(s, c.seat));
            // Se era già stato nel mondo per conto suo, è tornato.
            s.gone.RemoveAll(g => g.who == who);
            s.notes.Add($"Alla gilda hanno trovato {Cast.Name(who)}, {Guild.Find(who).Trade}");
            s.hiring = "";
            s.offered.Clear();
            return Steps.Mondo;
        }

        /// <summary>
        /// Sono passati cento anni: chi viaggiava con Fosco non c'è più, e al suo posto si siede uno della gilda. Alla gilda i nomi si ereditano, insieme alle sedie.
        /// </summary>
        internal static void Heirs(PhaseOneState s)
        {
            var before = s.company.SelectMany(c => new[] { Own(c), c.guest }).ToList();
            (s.leaving, s.hiring, s.lastBye) = ("", "", s.day);
            s.offered.Clear();
            foreach (var g in s.gone) g.told = true;
            foreach (var c in new[] { Seat(s, O), Seat(s, N) })
            {
                var free = Free(s, c.seat);
                var fresh = free.Where(m => !before.Contains(m.Id)).ToList();
                if (fresh.Count == 0) fresh = free;
                var one = fresh[s.dice.Range(0, fresh.Count)].Id;
                Change(s, c, () =>
                {
                    (c.who, c.guest, c.kept) = (one, "", 0);
                    (c.since, c.hints, c.hintDay, c.rolled, c.news) = (s.day, 0, s.day, 0, false);
                    (c.bye, c.toward, c.byeDay, c.byeJobs) = ("", "", 0, 0);
                });
                Warmer(s, c.seat, -Bond(s, c.seat));
            }
            s.kits.RemoveAll(k => k.who.StartsWith("via:", StringComparison.Ordinal));
            s.notes.Add($"Davanti al nido c’erano {string.Join(" e ", s.company.Where(c => c.seat == O || s.WithNello).Select(c => Cast.Name(c.seat)))}, con un foglio della gilda. L’appuntamento era stato preso cento anni fa");
        }

        /// <summary>Il lavoro è finito: chi era in prestito torna alla gilda, e chi era rimasto in locanda si riprende il posto.</summary>
        internal static void Back(PhaseOneState s)
        {
            foreach (var c in s.company.Where(c => c.guest.Length > 0).ToList())
            {
                Change(s, c, () => c.guest = "");
                Warmer(s, c.seat, c.kept - Bond(s, c.seat));
                c.kept = 0;
            }
        }

        /// <summary>Al ritorno, se c'era qualcuno in prestito, si saluta.</summary>
        internal static IEnumerable<Line> Returning(PhaseOneState s)
        {
            var c = s.company.Find(x => x.guest.Length > 0);
            if (c == null) yield break;
            // Chi sta al posto di Ottavia l'ha già detto contando le monete.
            if (c.seat == N) yield return new Line(N, Goals.Of(c.guest).Coins);
            yield return new Line(Tale, $"{Cast.True(c.guest)} torna alla gilda. In locanda {Cast.True(Own(c))} fa finta di non averli aspettati, con tre piatti già in tavola.").Exactly();
        }

        /// <summary>Quello che dice chi è arrivato dopo, quando si contano le monete; vuoto per chi c'era dall'inizio.</summary>
        internal static string Coins(PhaseOneState s) => Goals.Of(Holder(s, O)).Coins;

        // ---------------------------------------------------------------- gli altri gruppi

        /// <summary>Tornati da un lavoro: quello che si è lasciato scappare un compagno, o null.</summary>
        internal static string Hinted(PactedState p, int day)
        {
            foreach (var m in p.band.mates) m.jobs++;
            var one = p.band.mates.Where(m => m.hints < Hints && p.band.resting.Count == 0 && day - Math.Max(m.hintDay, m.since) >= HintEvery).OrderBy(m => m.hints).FirstOrDefault();
            if (one == null) return null;
            one.hintDay = day;
            return $"{Cast.Name(one.id)}, tornando: «{Goals.Of(one.id).Hints[one.hints++]}»";
        }

        /// <summary>Chi se ne va stamattina da un altro gruppo; null se nessuno.</summary>
        internal static Mate Leaver(PhaseOneState s, PactedState p, int day)
        {
            var b = p.band;
            if (s.siege.phase.Length > 0 || b.resting.Count > 0) return null;
            foreach (var m in b.mates.Where(m => m.since == 0)) m.since = day;
            var going = b.mates.Find(m => m.bye.Length > 0);
            if (going != null) return going.bye == Held ? day - going.byeDay >= HeldFor ? going : null : going.jobs > going.byeJobs || day - going.byeDay >= LastWait ? going : null;
            if (b.lastBye > 0 && day - b.lastBye < Between) return null;
            foreach (var m in b.mates.Where(m => m.hints >= Hints && day - m.since >= AtLeast).OrderBy(m => m.since))
            {
                var goal = Goals.Of(m.id);
                if (!m.news) m.news = Hears(s, ref m.rolled, day);
                if (m.news || p.level >= goal.Level && day - m.since >= goal.Days || day - m.since >= AtMost) return m;
            }
            return null;
        }

        private static int Tone(Mate m) => m.bye == Held ? Sour : m.jobs >= Fond ? Warm : Plain;

        /// <summary>L'addio in un altro gruppo: più corto, ma con le stesse scelte. Senza parole della patrona fanno un ultimo lavoro.</summary>
        public static List<Line> Farewell(PactedState p, PhaseOneState guest)
        {
            var m = p.band.mates.Find(x => x.id == p.band.leaving) ?? p.band.mates[0];
            var g = Goals.Of(m.id);
            var name = Cast.True(m.id);
            var them = g.Female ? "la" : "lo";
            var lead = Cast.Name(p.who);
            var ending = Tone(m) switch
            {
                Warm => new[] { new Line(m.id, g.Warm.Replace("Fosco", lead)), new Line(Tale, $"{name} lascia sul tavolo {g.Keepsake.Replace("Fosco", lead)}. {lead} non dice niente, e se lo mette in tasca per ultimo.") },
                Sour => new[] { new Line(m.id, g.Sour.Replace("Fosco", lead)), new Line(Tale, $"{name} chiude la porta piano. È molto peggio di quando la sbatteva.") },
                _ => new[] { new Line(m.id, g.Plain.Replace("Fosco", lead)), new Line(Tale, $"{name} si volta una volta sola, all’angolo.") }
            };
            if (m.bye.Length > 0) return Dialogues.Chain(guest, new[] { new Line(Tale, m.bye == Held ? $"{name} ha lo zaino già chiuso. Non lo appoggia nemmeno." : $"L’ultimo lavoro è finito, e {name} l’ha detto prima di sedersi.") }, ending);
            return Dialogues.Chain(guest, new[]
            {
                new Line(Tale, m.news ? $"La mattina un messaggero chiede di {name}. Legge ad alta voce, perché lo pagano a parola: «{g.News}»" : $"La mattina {name} non si alza da tavola. Ha qualcosa da dire, e la dice al bicchiere."), new Line(m.id, g.Asks),
                new Line(p.who, "Tu cosa faresti? Lo chiedo a te, che sei quella che i fili li tiene.",
                    new Choice { Text = $"«Lascia{them} andare.»", Kind = "Un addio adesso", Devotion = 1, Note = $"Hai detto a {lead} di lasciare andare {name}", Then = new[] { new Line(p.who, "Va bene. Buona strada, allora.") } },
                    new Choice { Text = "«Chiedi un ultimo lavoro insieme.»", Kind = "Un ultimo lavoro", Note = $"Hai voluto che {name} facesse un ultimo lavoro con {lead}", Then = new[] { new Line(p.who, "Un altro lavoro. Poi sei liber" + (g.Female ? "a." : "o.")), new Line(m.id, "Uno. Poi vado davvero.") } },
                    new Choice { Text = "«Non adesso. Mi servite tutti.»", Kind = "Trattieni", Cost = HoldCost, Devotion = -1, Note = $"Hai trattenuto {name}, e non è stato bello", Then = new[] { new Line(p.who, "Non ancora. Non chiedermi chi lo dice."), new Line(m.id, "Una stagione. Non un giorno di più.") } },
                    new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(p.who, "Facciamo un altro lavoro, e poi ci salutiamo come si deve."), new Line(m.id, "Uno. Poi vado davvero.") } })
            }, guest.picks.Count > 0 && guest.picks[0] == Go ? ending : Array.Empty<Line>());
        }

        /// <summary>L'addio è stato detto: se va via davvero, da adesso il posto è vuoto. Rende cosa è successo.</summary>
        internal static string Close(PhaseOneState s, PactedState p, PhaseOneState guest, int day)
        {
            var b = p.band;
            var m = b.mates.Find(x => x.id == b.leaving);
            b.leaving = "";
            if (m == null) return null;
            string name = Cast.Name(m.id), lead = Cast.Name(p.who);
            var pick = guest.picks.Count > 0 ? guest.picks[0] : Silence;
            if (m.bye.Length == 0 && pick != Go)
            {
                (m.bye, m.byeDay, m.byeJobs) = (pick == Hold ? Held : Last, day, m.jobs);
                return pick == Hold ? $"{name} voleva andarsene, e per ora resta con {lead}" : $"{name} lascia {lead}, dopo un ultimo lavoro insieme";
            }
            var how = Tone(m);
            if (how == Warm) b.keepsakes++;
            b.mates.Remove(m);
            b.kits.RemoveAll(k => k.who == m.id);
            b.lastBye = day;
            s.gone.Add(new Gone { who = m.id, with = p.who, city = p.cityName, day = day, how = how });
            var text = $"A {p.cityName} {name} ha salutato {lead}: vuole {Goals.Of(m.id).Wish}" + (how == Warm ? $". Ha lasciato {Goals.Of(m.id).Keepsake.Replace("Fosco", lead)}" : "");
            s.notes.Add(text);
            return text;
        }

        /// <summary>In un altro gruppo c'è un posto vuoto: si presentano in due, e la patrona può dire chi.</summary>
        public static List<Line> AtTheGuild(PactedState p, PhaseOneState guest)
        {
            var who = p.band.offered.Select(Guild.Find).ToList();
            var lines = new List<Line> { new Line(Tale, $"Alla gilda di {p.cityName} c’è gente libera. Lo si capisce da come guarda la porta.") };
            lines.AddRange(who.Select(m => new Line(m.Id, Goals.Of(m.Id).Hello)));
            Line[] Joins(GuildMember m) => new[] { new Line(p.who, $"{m.Name}. Va bene. Si parte domattina, e ogni tanto parlo con qualcuno che non si vede."), new Line(m.Id, "Ho lavorato con di peggio.") };
            lines.Add(new Line(p.who, "Tu li vedi quando dormono. Chi prendo?", who.Select(m => new Choice
            {
                Text = $"«{m.Name}, tesoro. Ha dei bei sogni.»", Kind = char.ToUpper(m.Trade[0]) + m.Trade.Substring(1), Note = $"Alla gilda hai scelto {m.Name} per {Cast.Name(p.who)}", Then = Joins(m)
            }).Append(new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = Joins(who[0]) }).ToArray()));
            return Dialogues.Chain(guest, lines.ToArray());
        }

        // ---------------------------------------------------------------- dopo

        /// <summary>Qualche mese dopo si viene a sapere com'è finita. Una riga per notizia.</summary>
        internal static void Tick(PhaseOneState s, List<string> told)
        {
            foreach (var g in s.gone.Where(g => !g.told && s.day - g.day >= NewsAfter))
            {
                g.told = true;
                var text = $"Si è saputo qualcosa di {Cast.True(g.who)}: {Goals.Of(g.who).After}";
                told.Add(text);
            }
        }

        /// <summary>Quanta vita danno a Fosco i ricordi degli amici.</summary>
        internal static int Life(PhaseOneState s) => KeepsakeLife * s.gone.Count(g => g.with.Length == 0 && g.how == Warm);

        /// <summary>Quello che si sa di uno che viaggia con Fosco, per il diario.</summary>
        public static IEnumerable<string> About(PhaseOneState s, string seat)
        {
            var c = s.company.Find(x => x.seat == seat);
            if (c == null) yield break;
            if (c.guest.Length > 0)
            {
                yield return $"È qui solo per questo lavoro. {Cast.True(Own(c))} aspetta in locanda.";
                yield break;
            }
            if (c.hints >= Hints) yield return $"Vuole {Goals.Of(Own(c)).Wish}.";
            else if (c.hints > 0) yield return "Vuole qualcosa, ma non l’ha ancora detto chiaro.";
            if (c.bye == Last) yield return "Se ne va dopo il prossimo lavoro.";
            else if (c.bye == Road) yield return "Se ne va: lo si accompagna fino alla prossima città.".Replace("lo si", Goals.Of(Own(c)).Female ? "la si" : "lo si");
            else if (c.bye == Held) yield return "Se ne voleva andare. È ancora qui, e si vede.";
        }

        /// <summary>Chi non c'è più, una riga ciascuno.</summary>
        public static List<string> Remembered(PhaseOneState s) => s.gone.Select(g =>
            $"{Cast.True(g.who)}, {(g.city.Length > 0 ? $"da {g.city}, " : "")}il giorno {g.day}. {(g.told ? char.ToUpper(Goals.Of(g.who).After[0]) + Goals.Of(g.who).After.Substring(1) : $"Voleva {Goals.Of(g.who).Wish}")}.{(g.how == Warm ? " Ha lasciato un ricordo." : g.how == Sour ? " Non si sono salutati bene." : "")}").ToList();
    }
}
