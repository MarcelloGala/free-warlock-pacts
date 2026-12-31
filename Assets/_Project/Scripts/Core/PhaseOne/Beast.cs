using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// La seconda missione: la bestia dei pascoli. Sembra un orso impazzito, invece è un'orsa ferita da un bracconiere, con i cuccioli nella tana.
    /// Ottavia e Nello non vanno d'accordo su cosa farne: decide Fosco, e la patrona può spingere solo lui.
    /// </summary>
    public static class Beast
    {
        /// <summary>Fatti da ricordare: il giorno perso a riposare, come sono arrivati alla tana, lo scontro perso, Nello che ha guardato dentro Fosco.</summary>
        public const string Late = "orsa-domani", Arrow = "orsa-freccia", Calm = "orsa-piano", Ambush = "orsa-agguato", Lost = "orsa-persa", NelloKnows = "nello-sa";
        /// <summary>Nello viaggia con loro. Entra la mattina del primo voto; nelle partite cominciate prima, quella del pastore.</summary>
        public const string Joined = "nello-nel-gruppo";
        private const string Welcome = "nello-accolto", Unwelcome = "nello-tenuto-fuori", Burned = "nello-scottato";
        /// <summary>Cosa ha detto la patrona davanti alla tana.</summary>
        private const string SaidKill = "orsa-voto-uccidi", SaidHeal = "orsa-voto-cura", SaidHunt = "orsa-voto-bracconiere", SaidOwn = "orsa-voto-suo";
        private const string EndedKill = "orsa-uccisa", EndedHeal = "orsa-curata", EndedHunt = "orsa-vendicata";
        /// <summary>Il filo di Gormash che si guadagna: il bracconiere lavora per il capo del paese, e adesso si sa.</summary>
        public const string PoacherThread = "bracconiere";
        public const int Reward = 2;
        /// <summary>L'esperienza di chi la porta a termine.</summary>
        public const int Xp = 350;

        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, P = Cast.Shepherd, B = Cast.Poacher, C = "capo", Tale = "";

        public enum Ending
        {
            /// <summary>Uccidono l'orsa, come da contratto.</summary>
            Kill,
            /// <summary>Le tolgono la freccia e la lasciano andare.</summary>
            Heal,
            /// <summary>Aspettano chi l'ha ferita.</summary>
            Hunt
        }

        // ---------------------------------------------------------------- in locanda

        public static List<Line> Morning(PhaseOneState s) => Dialogues.Chain(s, Asked(s), Rest(s));

        private static readonly Choice Tomorrow = new Choice
        {
            Text = "«Domani, tesoro. Oggi riposati.»", Kind = "Consola", Devotion = 1, Fact = Late, Note = "Hai fatto riposare Fosco mentre la bestia girava",
            Then = new[] { new Line(F, "Partiamo domani. Oggi ho da... dormire."), new Line(P, "Domani ne avrò sette, di pecore morte."), new Line(O, "Allora ci paghi la settima.") }
        };

        /// <summary>Come entra Nello nel gruppo, dopo il voto della prima colazione.</summary>
        internal static Line[] Meets(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "Al tavolo accanto un ragazzo in armatura smette di pregare sulla zuppa."),
                new Line("nello", "Posso venire? Gratis. So curare le ferite. Quasi sempre."), new Line(F, "Quasi?"), new Line("nello", "Dipende se mi rispondono."),
                new Line(N, "Mi chiamo Nello. Sono un chierico. Il mio dio in questo periodo è un po’ impegnato.")
            };
            if (s.town.Status("preghiera") == SceneStatus.Seen) l.Add(new Line(N, "Ieri però mi ha risposto un ragno. È già qualcosa."));
            l.Add(new Line(Tale, "Nello stringe la mano a Fosco, e la tiene un momento di troppo.", Take, Refuse));
            return l.ToArray();
        }

        private static readonly Choice Take = new Choice
        {
            Text = "«Portalo, caro. Uno che prega a vuoto è una casa sfitta.»", Kind = "Con dolcezza", Fact = Welcome, Note = "Hai voluto Nello nel gruppo",
            Then = new[] { new Line(F, "Vieni pure. Abbiamo un posto libero, di solito è quello davanti."), new Line(O, "Se cura, viene.") }
        };
        private static readonly Choice Refuse = new Choice
        {
            Text = "«Lascialo qui. Quello sente le cose.»", Kind = "Sussurro", Fact = Unwelcome, Note = "Non volevi Nello nel gruppo",
            Then = new[] { new Line(F, "Siamo già in tanti. In due, ma tanti."), new Line(O, "Cura le ferite, e tu ne prendi per tre. Viene."), new Line(N, "Grazie. Credo.") }
        };

        /// <summary>Nello parte con loro, e si ricorda di com'è stato accolto.</summary>
        public static void Join(PhaseOneState s)
        {
            if (s.Has(Joined)) return;
            s.Remember(Joined);
            s.nello += s.Has(Welcome) ? 1 : s.Has(Unwelcome) ? -1 : 0;
        }

        private static Line[] Asked(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "A colazione Fosco conta le dita e le ritrova tutte. Oggi si sente fortunato."),
                new Line(P, Dagna.Result(s) == Dagna.Ending.Back ? "Siete voi quelli che hanno riportato la figlia del mugnaio?" : "Siete voi quelli che non hanno riportato la figlia del mugnaio?"),
                new Line(F, "Dipende. Sei arrabbiato?"),
                new Line(P, "Ho perso sei pecore in otto giorni. Ai pascoli alti c’è una bestia."),
                new Line(O, "Che bestia?"),
                new Line(P, "Un orso. Ma un orso mangia e se ne va. Questo è impazzito: colpisce le pecore, la staccionata, i sassi."),
                new Line(P, "Dodici monete se muore. E formaggio finché campo.")
            };
            if (s.WithNello)
            {
                l.Add(new Line(N, "Magari ha solo male da qualche parte. Quando ho mal di denti colpisco i sassi anch’io."));
                l.Add(new Line(Tale, "Ottavia sta già allacciando gli stivali. Fosco guarda la zuppa, e la zuppa lo capisce."));
                return l.ToArray();
            }
            // Le partite cominciate quando Nello arrivava solo adesso.
            l.AddRange(new[]
            {
                new Line(Tale, "Al tavolo accanto un ragazzo in armatura smette di pregare sulla zuppa."),
                new Line("nello", "Posso venire? Gratis. So curare le ferite. Quasi sempre."),
                new Line(F, "Quasi?"),
                new Line("nello", "Dipende se mi rispondono."),
                new Line(N, "Mi chiamo Nello. Sono un chierico. Il mio dio in questo periodo è un po’ impegnato.")
            });
            if (s.town.Status("preghiera") == SceneStatus.Seen) l.Add(new Line(N, "L’altro giorno però mi ha risposto un ragno. È già qualcosa."));
            l.Add(new Line(Tale, "Nello stringe la mano a Fosco, e la tiene un momento di troppo.", Take, Refuse, Tomorrow));
            return l.ToArray();
        }

        private static Line[] Rest(PhaseOneState s) => s.Has(Late)
            ? new[]
            {
                new Line(Tale, "Fosco dorme fino a sera, e non sogna niente. Glielo hai regalato tu."),
                new Line(Tale, "La mattina dopo il pastore è di nuovo lì, senza cappello."),
                new Line(P, "Stanotte non ha preso una pecora. Ha preso mio figlio. È vivo. Il braccio no."), new Line(O, "Andiamo. Adesso.")
            }
            : new[] { new Line(P, "I pascoli sono in cima alla salita. Se sentite le pecore, siete arrivati. Se non le sentite più, anche.") };

        /// <summary>La mattina è finita: chi c'è, e in che rapporti.</summary>
        public static void Leave(PhaseOneState s)
        {
            if (s.Has(Late)) Clock.Sleep(s);
            Join(s);
        }

        // ---------------------------------------------------------------- ai pascoli

        public static List<Line> Grass(PhaseOneState s)
        {
            var l = new List<Line> { new Line(Tale, "Le pecore stanno tutte da una parte, strette, e guardano dall’altra.") };
            if (s.Has(Late)) l.Add(new Line(Tale, "Vicino alla staccionata c’è il cappello di un ragazzo. Nessuno lo raccoglie."));
            l.AddRange(new[]
            {
                new Line(O, "Questa non è stata mangiata. È stata tolta di mezzo."),
                new Line(N, "Forse si era avvicinata troppo a qualcosa."),
                new Line(F, "Quindi la regola è non avvicinarsi. Io ci sto."),
                new Line(Tale, "Fra i sassi c’è del sangue che non è di pecora, e mezza freccia spezzata.",
                    new Choice
                    {
                        Text = "«Raccoglila, piccolo mio. Le cose rotte parlano.»", Kind = ThreadChecks.Sniff(s, PoacherThread, 0), Fact = Arrow, Note = "Gli hai fatto raccogliere la freccia",
                        Then = ThreadChecks.After(s, PoacherThread, 0, new Line(F, "C’è un disegno sull’asta. Una testa di toro."), new Line(O, "È il marchio del capo di Gormash. Lo mette anche sui cucchiai."),
                            new Line(N, "Allora qualcuno tornerà a prendersi quello che ha colpito."))
                    },
                    new Choice
                    {
                        Text = "«Manda avanti il ragazzo, piano, senza armi.»", Kind = ThreadChecks.Sniff(s, PoacherThread, 1), Fact = Calm, Note = "Hai mandato avanti Nello disarmato",
                        Then = ThreadChecks.After(s, PoacherThread, 1, new Line(F, "Nello, dice... dico io: vai avanti tu. Piano."), new Line(N, "Va bene. Le parlo. Sono abituato a chi non risponde."),
                            new Line(O, "Se ti mangia, la mazza la prendo io."))
                    },
                    new Choice
                    {
                        Text = "«Sali su quella roccia, caro. Dall’alto si muore meno.»", Kind = ThreadChecks.Sniff(s, PoacherThread, 2), Fact = Ambush, Note = "Gli hai fatto preparare un agguato",
                        Then = ThreadChecks.After(s, PoacherThread, 2, new Line(F, "Io vado lassù. Per la vista."), new Line(O, "Ha avuto un’idea giusta. Segnatevi il giorno."))
                    })
            });
            return Dialogues.Chain(s, l.ToArray());
        }

        // ---------------------------------------------------------------- davanti alla tana

        public static List<Line> Den(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Davanti alla tana c’è un’orsa. È enorme, magra, e ha metà freccia piantata nella spalla."),
            new Line(Tale, "Dietro di lei qualcosa guaisce. Poi guaisce qualcos’altro."),
            new Line(N, "Ha i cuccioli."),
            new Line(F, "Perché hanno tutti una famiglia, quelli che dobbiamo picchiare?"),
            new Line(O, "È ferita, ha fame e non si sposterà da lì. Ci pagano per un orso morto."),
            new Line(N, "Posso toglierle la freccia. Se smette di fare male, smette di fare del male."),
            new Line(O, "Uno a uno. Fosco?",
                new Choice
                {
                    Text = "«Scegli tu, piccolo mio. Sono curiosa.»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = "Davanti alla tana hai lasciato scegliere Fosco",
                    Then = Vote(s)
                },
                new Choice
                {
                    Text = "«Lascia fare al ragazzo, caro. Una madre in debito è utile.»", Kind = ThreadChecks.Try(s, PoacherThread, (int)Ending.Heal, "Con dolcezza"), Fact = SaidHeal, Note = "Gli hai detto di curare l’orsa",
                    Then = Vote(s)
                },
                new Choice
                {
                    Text = "«Quella freccia ha un padrone. Aspettatelo.»", Kind = ThreadChecks.Try(s, PoacherThread, (int)Ending.Hunt, "Con dolcezza"), Fact = SaidHunt, Note = "Gli hai detto di aspettare il bracconiere",
                    Then = Vote(s)
                },
                new Choice
                {
                    Text = "«Uccidila. E guardala negli occhi, mentre lo fai.»", Kind = "Spaventa", Cost = 1, Devotion = -2, Fact = SaidKill, Note = "Lo hai costretto a uccidere l’orsa guardandola negli occhi",
                    Then = Vote(s)
                })
        });

        /// <summary>
        /// Il giocatore ha parlato: qui si decide com'è finita, una volta sola. Ottavia vuole il lavoro fatto e Nello vuole curarla:
        /// passa quello che dice Fosco, che ti segue se si fida o se ha paura, e altrimenti sta con chi ha la spada.
        /// </summary>
        internal static void Settle(PhaseOneState s)
        {
            if (Settled(s)) return;
            var end = Ending.Kill;
            if (s.Has(SaidHeal) && s.devotion >= -1) end = Ending.Heal;
            else if (s.Has(SaidHunt) && s.devotion >= -1) end = Ending.Hunt;
            // Da solo: se si sente al sicuro è generoso. (3 = 2 più il punto appena preso lasciandolo scegliere.)
            else if (s.Has(SaidOwn) && s.devotion >= 3) end = Ending.Heal;
            s.Remember(end == Ending.Heal ? EndedHeal : end == Ending.Hunt ? EndedHunt : EndedKill);
            s.nello += end == Ending.Heal ? 2 : end == Ending.Hunt ? 1 : -2;
            // Ottavia sopporta di perdere una paga solo da chi le sta simpatico.
            s.bond += end == Ending.Hunt ? 1 : end == Ending.Heal && s.bond < 1 ? -1 : 0;
            ThreadChecks.Turn(s, PoacherThread, (int)end, s.Has(SaidKill));
        }

        private static bool Settled(PhaseOneState s) => s.Has(EndedKill) || s.Has(EndedHeal) || s.Has(EndedHunt);

        /// <summary>Com'è finita. Vale dopo la scelta davanti alla tana.</summary>
        public static Ending Result(PhaseOneState s) => s.Has(EndedHeal) ? Ending.Heal : s.Has(EndedHunt) ? Ending.Hunt : Ending.Kill;

        /// <summary>Chi arriva piano e disarmato, per curarla, non deve combattere.</summary>
        public static bool Peaceful(PhaseOneState s) => Result(s) == Ending.Heal && s.Has(Calm) && !ThreadChecks.Botched(s, PoacherThread);

        /// <summary>Cosa si dicono dopo il sussurro; vuoto finché il giocatore non ha scelto.</summary>
        private static Line[] Vote(PhaseOneState s) => ThreadChecks.Turned(s, PoacherThread, Voted(s));

        private static Line[] Voted(PhaseOneState s)
        {
            if (!Settled(s)) return new Line[0];
            switch (Result(s))
            {
                case Ending.Heal:
                    return new[]
                    {
                        new Line(F, s.Has(SaidOwn) ? "Io la curerei. So com’è avere un buco e non sapere chi te l’ha fatto." : "Proviamo a curarla. Se va male, vi ho conosciuti volentieri."),
                        new Line(O, "Dodici monete."), new Line(F, "Lo so."), new Line(O, "E il formaggio."), new Line(N, "Grazie. Dico davvero.")
                    };
                case Ending.Hunt:
                    return new[]
                    {
                        new Line(F, "Lei difende la porta. Io parlerei con chi le ha tirato."), new Line(O, "Uno che tira a una madre e poi lascia il lavoro a metà."),
                        new Line(O, "Questo lo faccio anche gratis."), new Line(N, "Verrà al buio. Quelli così vengono sempre al buio.")
                    };
                default:
                    if (s.Has(SaidKill)) return new[] { new Line(F, "Ottavia. Finiamo il lavoro."), new Line(N, "Ma ti tremano le mani."), new Line(F, "Non sono io che le muovo.") };
                    return new[]
                    {
                        new Line(F, s.Has(SaidOwn) ? "Io sto con quella che ha la spada. Di solito funziona." : "C’è chi vorrebbe che fossi gentile. Proprio per questo dico di no."),
                        new Line(O, "Due a uno."), new Line(N, "Allora guardatela bene, prima. Almeno questo.")
                    };
            }
        }

        /// <summary>Un momento prima di combattere.</summary>
        public static Line[] Before(PhaseOneState s)
        {
            switch (Result(s))
            {
                case Ending.Heal:
                    return new[]
                    {
                        new Line(Tale, "L’orsa si alza sulle zampe e copre un pezzo di cielo."), new Line(N, "Devo arrivarle vicino. Non uccidetela, fatela solo stancare."),
                        new Line(F, "E chi stanca noi?"), new Line(O, "Colpisco di piatto. Quasi sempre.")
                    };
                case Ending.Hunt:
                    return new[]
                    {
                        new Line(Tale, s.Has(Arrow) ? "Aspettano dietro i sassi. Al tramonto arrivano in due, con un sacco e una corda." : "Aspettano dietro i sassi. Al tramonto arrivano in tre, con un sacco e una corda."),
                        new Line(B, "La madre ormai è mezza morta. I cuccioli valgono dieci monete l’uno, ma vivi."), new Line(O, "Anche tu vali qualcosa solo vivo."),
                        new Line(B, "E voi chi siete?"), new Line(F, "Quelli che stavano aspettando te. Io volevo aspettarti seduto.")
                    };
                default:
                    return new[]
                    {
                        new Line(Tale, "L’orsa si alza sulle zampe. Copre l’ingresso della tana, e un pezzo di cielo."), new Line(F, "Guarda me. Perché guardano sempre me?"),
                        new Line(N, "Perdonaci."), new Line(O, "Con chi parli?"), new Line(N, "Con lei.")
                    };
            }
        }

        // ---------------------------------------------------------------- dopo

        public static List<Line> After(PhaseOneState s)
        {
            var l = new List<Line>();
            void Add(params Line[] lines) => l.AddRange(lines);
            var lost = s.Has(Lost);
            if (Plea.Spared(s, Lost)) Add(Plea.Told(s, "i sassi davanti alla tana, visti dal basso"));
            else if (lost) Add(new Line(Tale, "Fosco esce di nuovo dal bozzolo e rifà tutta la strada. Ci mette due giorni. Gli altri lo aspettano davanti alla tana."), new Line(O, "Te l’avevo detto che tornava."));
            switch (Result(s))
            {
                case Ending.Kill:
                    Add(new Line(Tale, lost ? "L’orsa è distesa davanti all’ingresso. L’ha finita Ottavia, da sola." : "L’orsa cade contro l’ingresso. Fa la guardia anche così."));
                    if (s.Has(SaidKill) && !lost) Add(new Line(F, "L’ho guardata negli occhi. Non era pazza. Era stanca."), new Line(M, "Bravo, tesoro. Adesso sai che si può fare."));
                    Add(new Line(O, "Ecco la freccia. Con il marchio del capo di Gormash."), new Line(Tale, "Due cuccioli escono, annusano, e si siedono accanto a lei."),
                        new Line(N, "Li porto via io. Qualcuno che si ricordi di loro ci vuole."));
                    break;
                case Ending.Heal:
                    if (Peaceful(s))
                        Add(new Line(Tale, "Nello posa la mazza nell’erba e cammina piano. L’orsa ringhia finché non le arriva a un palmo. Poi smette."), new Line(N, "Brava. Fa male solo un momento. A me di sicuro."));
                    else Add(new Line(Tale, lost ? "Dopo Fosco l’orsa si è fermata. Nello ne ha approfittato per toglierle la freccia." : "L’orsa si siede. Ha il fiato corto. Nello le arriva accanto con le mani aperte."));
                    if (!lost) Add(new Line(Tale, "La freccia esce. Nello prega, e questa volta qualcuno risponde subito."));
                    Add(new Line(Tale, "L’orsa prende i cuccioli per la collottola, uno alla volta, e sale verso le rocce alte."), new Line(O, "E questa ha il marchio del capo di Gormash. Lo mette anche sui cucchiai."));
                    break;
                default:
                    Add(new Line(B, "Basta! Basta. È il capo di Gormash che mi paga. Vuole la pelle per la sala e i cuccioli per la festa."), new Line(O, "E le pecore?"), new Line(B, "Quelle non le ho toccate. Quelle le ha fatte lei."),
                        new Line(F, "Perché tu le hai fatto un buco."), new Line(Tale, "Intanto Nello è entrato nella tana con le mani aperte. Esce con mezza freccia, e con un morso piccolo sul polso."),
                        new Line(N, "Sta bene. Il morso è di uno dei cuccioli. Credo che fosse un grazie."));
                    break;
            }
            Add(lost
                ? new Line(N, "Fosco. Due giorni fa ti ho visto diventare spago.")
                : new Line(Tale, "Fosco ha un taglio sul braccio. Nello ci mette sopra la mano, prega, e la toglie in fretta."));
            Add(new Line(F, "Che c’è?"), new Line(N, "Di solito sotto la mano sento qualcosa. Il sangue, il cuore, la paura."),
                new Line(N, "Tu hai solo la paura.",
                    new Choice
                    {
                        Text = "«Digli che è il freddo, tesoro.»", Kind = "Con dolcezza", Note = "Gli hai fatto mentire a Nello",
                        Then = new[] { new Line(F, "È il freddo."), new Line(N, "Sto sudando."), new Line(F, "Sei fortunato.") }
                    },
                    new Choice
                    {
                        Text = "Lascia che guardi. Un testimone serve sempre.", Kind = "Mostrati", Fact = NelloKnows, Note = "Hai lasciato che Nello vedesse il filo",
                        Then = new[]
                        {
                            new Line(Tale, "Nello rimette la mano. Questa volta sente un filo, e il filo sente lui."), new Line(N, "C’è qualcuno."), new Line(F, "Di solito sì."),
                            new Line(N, "Non lo dico a nessuno. Non saprei nemmeno come si dice.")
                        }
                    },
                    new Choice
                    {
                        Text = "Tira il filo. Via quella mano.", Kind = "Spaventa", Cost = 1, Devotion = -1, Fact = Burned, Note = "Hai scottato la mano a Nello",
                        Then = new[] { new Line(Tale, "Il filo si tende. La mano di Nello vola via come da una stufa."), new Line(F, "Scusa. Non ero io."), new Line(N, "Lo so. È questo che mi preoccupa.") }
                    }).OnTheirOwn());
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>Si torna in paese: quello che Nello ha sentito conta da adesso.</summary>
        public static void Descend(PhaseOneState s) => s.nello += s.Has(NelloKnows) ? 1 : s.Has(Burned) ? -1 : 0;

        // ---------------------------------------------------------------- a Gormash, davanti alla porta del capo

        public static List<Line> Home(PhaseOneState s)
        {
            var l = new List<Line>();
            void Add(params Line[] lines) => l.AddRange(lines);
            switch (Result(s))
            {
                case Ending.Kill:
                    Add(new Line(P, s.Has(Late) ? "Dodici monete. Il formaggio lo tengo per mio figlio, mastica meglio da una parte." : "Dodici monete, e il formaggio. Siete gente seria."),
                        new Line(C, "La bestia è morta? Allora la pelle è mia. I pascoli sono del paese, e il paese sono io."), new Line(O, "Anche questa è tua. Era dentro l’orsa."));
                    break;
                case Ending.Heal:
                    Add(new Line(P, "E l’orso dov’è?"), new Line(F, "Non torna. Aveva un motivo, e gliel’abbiamo tolto."), new Line(P, "Io pagavo per un orso, non per un motivo. Lo dirò in giro, che lavorate così."),
                        new Line(O, "Diciamo in giro anche questo, allora. Il motivo era una freccia. Con una testa di toro sopra."), new Line(Tale, "La porta del capo si apre da sola. Quasi."), new Line(C, "Che succede qui fuori?"));
                    break;
                default:
                    Add(new Line(P, "Quindi le mie pecore sono morte per colpa di questo?"), new Line(B, "Io eseguo."), new Line(C, "Quest’uomo non l’ho mai visto."), new Line(B, "Ieri mi hai offerto da bere."),
                        new Line(P, "Tenete le monete. Il formaggio ve lo porto ogni settimana. A lui porto altro."));
                    break;
            }
            Add(new Line(Tale, "Il capo guarda la freccia, poi la piazza, poi di nuovo la freccia. In piazza ci sono almeno sei persone."),
                new Line(C, "Quanto?"), new Line(F, "Quanto cosa?"), new Line(O, "Per stare zitti."),
                new Line(M, "Niente, piccolo mio. Digli che non hai fretta. Un debito che non si paga è un guinzaglio."),
                new Line(F, "Niente. Non... ho fretta."), new Line(Tale, "Il capo ha paura di molte cose. Da oggi ha paura anche di uno che non vuole niente."));
            if (ThreadChecks.Shame(PoacherThread, Half(s)) is { } shame) Add(shame);
            Add(Keepsakes.PrizeLine(s, PoacherThread),
                new Line(Tale, "Hai il secondo filo di Gormash. Te ne manca uno perché il capo cominci a cercare Fosco."));
            Add(new Line(N, s.nello >= 1 ? "Posso restare con voi? Con voi almeno succede qualcosa." : "Se per voi va bene, resto. Qualcuno deve pur tenerlo d’occhio."),
                new Line(O, "Chi cura resta."), new Line(M, "Siete in tre, tesoro. Quattro, se conti me. Conta sempre me."));
            return l;
        }

        /// <summary>Riuscita a metà: è andata male davanti alla tana, e non hanno rimediato.</summary>
        private static bool Half(PhaseOneState s) => ThreadChecks.Failed(s, PoacherThread, s.Has(Lost) && !Plea.Spared(s, Lost));

        /// <summary>La missione è finita: il filo, il Potere e l'esperienza.</summary>
        public static void Finish(PhaseOneState s)
        {
            if (s.threads.Contains(PoacherThread)) return;
            s.threads.Add(PoacherThread);
            Keepsakes.Award(s, PoacherThread);
            s.sinceSilk = 0;
            ThreadChecks.Pay(s, Reward, Xp, Half(s));
        }

        public static string Outcome(PhaseOneState s) => Result(s) == Ending.Kill ? "L’orsa è morta. Nello dà il latte a due cuccioli, e non racconta a nessuno come si chiamano."
            : Result(s) == Ending.Heal ? "L’orsa è sulle rocce alte con i suoi cuccioli. Il pastore dice in giro che lavorate male."
            : "L’orsa è viva e il bracconiere no, dice il pastore. Poi ride. Nessuno ha capito se scherzava.";
    }
}
