using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il carro rubato: sembrano goblin, invece il carrettiere ha venduto il carico per pagare un debito. Finali: riportarlo da lei, coprirlo, farsi pagare il silenzio.
    /// </summary>
    public sealed class StolenCart : Errand
    {
        public const string Name = "carro";
        private const int Denounce = 0, Cover = 1, Silence = 2;
        private const string C = Cast.Carter, T = Cast.Trader, B = "compratore";
        /// <summary>Come sono arrivati dal carrettiere, e a chi deve adesso i soldi.</summary>
        private const string Quiet = "carro-piano", Paper = "carro-ricevuta", Noise = "carro-rumore", Owned = "carro-debito-suo";

        public override string Id => Name;
        public override string Title => "Il carro rubato";
        public override string Sheet => "Goblin sulla strada della rovina, dice la carovaniera. Rivuole il carico, o almeno il carrettiere.";
        public override string Giver => T;
        public override string Door => "bacheca";
        public override string Place => "strada";
        public override Arena Arena => Arena.Road;
        public override string Walk => Steps.VersoCarro;
        public override string Prop => "carro";
        public override (string, string, string) Arriving => (O, "Niente frecce. Niente sangue.", "Niente goblin. Mi piace già.");
        public override int Pay => 3;
        public override int Heart => 0;
        public override string Found => C;
        public override Spot FoundAt => new Spot(1.2f, 0.9f);

        public override (string, string) Words(PhaseOneState s) => ("Goblin, aveva detto. Quanto mi mancano i goblin.", "Tenete pure il mulo. No, anzi. Il mulo ci serve.");

        public override List<Line> Approach(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "Il carro è in mezzo alla strada. Vuoto, pulito, con il freno tirato."), new Line(N, "Forse i goblin sono stati gentili."),
                new Line(O, "I goblin non tirano il freno. I goblin mangiano il freno.")
            };
            if (s.Has(OddJobs.HeardCart)) l.Add(new Line(F, "L’ortolana diceva che il carrettiere le ha pagato un anno di cavoli, tutto insieme. Con monete nuove."));
            l.Add(new Line(Tale, "Dal carro partono altri solchi, più stretti, verso il folto. Qualcuno ha caricato con calma.",
                new Choice
                {
                    Text = "«Segui i solchi, caro. In punta di piedi.»", Kind = Sniff(s, 0), Fact = Quiet, Note = "Gli hai fatto seguire i solchi in silenzio",
                    Then = After(s, 0, new Line(F, "Andiamo piano. Così se ci uccidono, ci mettono di più."), new Line(O, "Per una volta ha ragione. Giù la testa."))
                },
                new Choice
                {
                    Text = "«Guarda sotto il sedile. Si nasconde sempre tutto lì.»", Kind = Sniff(s, 1), Fact = Paper, Note = "Gli hai fatto trovare la ricevuta del debito",
                    Then = After(s, 1, new Line(F, "C’è una ricevuta. «Trenta monete, saldate in stoffa e sale»."), new Line(O, "Stoffa e sale. È quello che c’era sul carro."),
                        new Line(N, "Quindi i goblin sanno scrivere."))
                },
                new Choice
                {
                    Text = "«Fai rumore, tesoro. Chi ha la coscienza sporca corre.»", Kind = Sniff(s, 2), Fact = Noise, Note = "Gli hai fatto fare rumore apposta",
                    Then = After(s, 2, new Line(F, "C’è nessuno? Siamo in tanti! Siamo tutti armati!"), new Line(Tale, "Nel folto qualcosa si rompe, poi qualcuno scappa. Uno solo."), new Line(O, "Di là. E tu smettila."))
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        public override List<Line> Decide(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Dietro i massi c’è un uomo che conta monete. Quando li vede smette di contare, ma non di sudare."), new Line(C, "Goblin! Erano in venti!"),
            new Line(O, "E ti hanno lasciato le monete?"), new Line(C, "Erano goblin onesti."),
            s.Has(Paper) ? new Line(F, "Questa ricevuta era sotto il sedile. Ha anche una bella firma.") : new Line(O, "Riprova."),
            new Line(C, "Va bene. L’ho venduto io. Dovevo trenta monete a gente che non manda lettere."), new Line(N, "Perché non l’hai detto a lei?"),
            new Line(C, "Perché si fida di me. Era rimasta l’unica."), new Line(C, "Adesso tornano a prendere il resto. Se state zitti, una borsa è vostra."),
            new Line(O, "È un furto. Ha già un nome, non serve cercargliene un altro. Fosco?",
                new Choice { Text = "«Scegli tu, tesoro. Che cosa vale di più?»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = "Con il carrettiere hai lasciato scegliere Fosco", Then = Vote(s) },
                new Choice { Text = "«Riportalo da lei, caro. La verità fa sempre male a qualcuno.»", Kind = Try(s, Denounce), Fact = Said(Denounce), Note = "Gli hai detto di riportare il carrettiere", Then = Vote(s) },
                new Choice { Text = "«Prendi la borsa. Il silenzio è un mestiere anche lui.»", Kind = Try(s, Silence), Fact = Said(Silence), Note = "Gli hai detto di farsi pagare il silenzio", Then = Vote(s) },
                new Choice
                {
                    Text = "«Coprilo. Ma il debito adesso ce l’ha con me.»", Kind = "Spaventa", Cost = 1, Devotion = -1, Fact = Forced(Cover), Note = "Hai fatto passare a te il debito del carrettiere", Then = Vote(s)
                })
        });

        protected override int Own(PhaseOneState s) => s.devotion >= 2 ? Cover : s.bond >= 2 ? Denounce : Silence;

        internal override string Prize(PhaseOneState s) => End(s) == Denounce ? Items.CaravanSeal : End(s) == Cover ? Items.BrokenWheel : Items.CarterWhip;

        protected override void Settled(PhaseOneState s, int end)
        {
            if (s.Has(Forced(Cover))) s.Remember(Owned);
            s.bond += end == Denounce ? 1 : end == Silence ? -1 : 0;
            s.nello += end == Cover ? 1 : end == Silence ? -1 : 0;
        }

        private Line[] Vote(PhaseOneState s) => ThreadChecks.Turned(s, Id, Voted(s));

        private Line[] Voted(PhaseOneState s)
        {
            switch (End(s))
            {
                case Denounce:
                    return new[]
                    {
                        new Line(F, Ignored(s) ? "C’è chi mi dice di fare il furbo. Io quando faccio il furbo muoio." : "Torni con noi e glielo dici tu. Noi stiamo dietro, a guardare per terra."), new Line(C, "Mi impiccherà."),
                        new Line(O, "Ti urlerà addosso. È peggio, ma dopo si mangia.")
                    };
                case Cover:
                    return s.Has(Owned)
                        ? new[]
                        {
                            new Line(F, "Diremo che erano goblin. Tu però adesso devi trenta monete a... a una signora."), new Line(C, "Quale signora?"),
                            new Line(Tale, "Un filo gli passa sul collo. Il carrettiere si gratta, e non chiede più niente."), new Line(N, "Fosco, di chi parlavi?")
                        }
                        : new[] { new Line(F, "Erano goblin. Venti. Io li ho visti."), new Line(O, "Fosco."), new Line(F, "Onesti. Me lo ricordo bene."), new Line(N, "È una bugia buona. Credo che esistano.") };
                case Silence:
                    return new[]
                    {
                        new Line(F, Ignored(s) ? "No. Facciamo che prendo i soldi e non ascolto più nessuno." : "Noi non abbiamo visto niente. Quanto pesa quella borsa?"), new Line(O, "Meno di prima. Come te."),
                        new Line(N, "Io non la tocco.")
                    };
                default: return new Line[0];
            }
        }

        public override bool Peaceful(PhaseOneState s) => End(s) == Silence && s.Has(Paper) && !ThreadChecks.Botched(s, Id);

        public override bool Returns(PhaseOneState s) => End(s) != Silence;

        public override List<Fighter> Others(PhaseOneState s)
        {
            var hp = Tougher(s, s.Has(Noise) ? 38 : s.Has(Quiet) ? 25 : 27);
            var all = new List<Fighter>
            {
                Foe(Bestiary.Thug("compratore1", "Compratore", hp, "compratore"), 4.6f, 0.4f), Foe(Bestiary.Archer("arciere1", "Balestriere", hp - 6), 7.4f, 0.2f), Foe(Bestiary.Thug("compratore2", "Compratore zitto", hp, "compratore-zitto"), 5.4f, -2.6f)
            };
            // Con il rumore uno è scappato, ma gli altri sono pronti.
            if (!s.Has(Noise)) all.Add(Foe(Bestiary.Archer("arciere2", "Balestriera", hp - 8, "balestriera"), 8, -3.6f));
            return all;
        }

        public override Line[] Before(PhaseOneState s) => new[]
        {
            new Line(Tale, s.Has(Quiet) ? "Dal folto arrivano in quattro, con un mulo. Parlano ad alta voce. Non si aspettano nessuno." : s.Has(Noise) ? "Dal folto arrivano in tre, già con le armi in mano. Il rumore l’hanno sentito anche loro." : "Dal folto arrivano in quattro, con un mulo. Due hanno la balestra carica."),
            new Line(B, "Chi sono questi?"), new Line(C, "Goblin."), new Line(B, "Mi sembrano alti."),
            End(s) == Silence ? new Line(F, "Noi stavamo andando via. Con la borsa. No? Anche la borsa.") : new Line(O, "La stoffa e il sale restano qui. Voi fate come volete.")
        };

        public override List<Line> After(PhaseOneState s)
        {
            var l = new List<Line>();
            if (Peaceful(s))
            {
                l.Add(new Line(Tale, "I compratori arrivano, vedono la ricevuta in mano a Fosco, e diventano educati."));
                l.Add(new Line(B, "Quanto per quella carta?"));
                l.Add(new Line(F, "Quanto avete?"));
                l.Add(new Line(Tale, "Hanno parecchio. Fosco è bravissimo a stare zitto, quando ha paura."));
            }
            else if (Plea.Spared(s, Lost)) l.AddRange(Plea.Told(s, "i massi, metà del carico e un mulo molto offeso"));
            else if (s.Has(Lost))
            {
                l.Add(new Line(Tale, "Fosco torna dalla rovina due giorni dopo. Gli altri si sono trincerati dietro i massi, con metà del carico e un mulo."));
                l.Add(new Line(O, "Il mulo si è arreso. Loro no, ma se ne sono andati."));
            }
            else l.Add(new Line(Tale, "I compratori lasciano la stoffa, il sale e il mulo. Il carrettiere esce da dietro un masso. Dice che lo stava controllando."));
            l.Add(new Line(C, "Quelli però sanno dove abito."));
            l.Add(new Line(N, "La gente si indebita perché ha paura, e poi ha paura perché è indebitata."));
            l.Add(new Line(F, "E chi si è indebitato senza accorgersene?",
                new Choice
                {
                    Text = "«Quello è il debito migliore, tesoro. Non scade.»", Kind = "Sincera", Devotion = -1, Note = "Gli hai detto che il suo debito non scade",
                    Then = new[] { new Line(F, "Ecco. Lo sapevo che era una domanda da non fare.") }
                },
                new Choice
                {
                    Text = "«Tu non mi devi niente, caro. Finché resti.»", Kind = "Consola", Devotion = 1, Note = "Gli hai detto che non ti deve niente, finché resta",
                    Then = new[] { new Line(F, "Gentile. Era gentile?"), new Line(O, "Chi?"), new Line(F, "Nessuno.") }
                },
                new Choice
                {
                    Text = "Non rispondere.", Kind = "Silenzio", Bond = 1, Then = new[] { new Line(O, "Parlavi di te?"), new Line(F, "Di un amico. Magro, pallido."), new Line(O, "Digli che se vuole una mano, basta chiedere.") }
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        protected override IEnumerable<Line> Ending(PhaseOneState s)
        {
            switch (End(s))
            {
                case Denounce:
                    return new[]
                    {
                        new Line(T, "Allora? I goblin?"), new Line(O, "Diglielo."), new Line(C, "Non c’erano goblin. C’ero io."), new Line(Tale, "Lei lo guarda a lungo. Poi guarda il mulo, che non era suo."),
                        new Line(T, "Undici anni di strade insieme. Potevi chiedermele, trenta monete."), new Line(C, "Mi vergognavo."), new Line(T, "Adesso ti vergogni in ordine. Guidi gratis finché non siamo pari."),
                        new Line(T, "E voi: chi mi dice la verità quando poteva intascarsi una borsa, sulle mie strade non paga. Vi dico anche chi arriva, e quando.")
                    };
                case Cover:
                    return new[]
                    {
                        new Line(T, "Goblin?"), new Line(F, "Venti. Onesti."), new Line(T, "Onesti?"), new Line(F, "Rispetto ad altri goblin."), new Line(C, "È andata così."),
                        s.Has(Owned)
                            ? new Line(Tale, "Il carrettiere parla piano, come se qualcuno gli tenesse la nuca. Da oggi ogni carro che entra a Gormash lo sai prima tu.")
                            : new Line(Tale, "Il carrettiere guarda Fosco come si guarda un santo. Da oggi, se vede qualcosa sulla strada, lo dice prima a lui."),
                        new Line(T, "Metà del carico è tornato, è più di quanto sperassi. Per voi le mie strade sono sempre aperte.")
                    };
                default:
                    return new[]
                    {
                        new Line(T, "Allora? I goblin?"), new Line(F, "Spariti. Con tutto."), new Line(T, "Strano. Quella borsa ha il mio nodo."), new Line(Tale, "Fosco la guarda. È un bel nodo. Si vede che è di qualcuno."),
                        new Line(T, "Non dico niente. Voi non dite niente. Però da oggi per voi costa tutto il doppio, e quando vi serve una strada pagate anche quella."),
                        new Line(O, "Me lo ricorderò, Fosco."), new Line(Tale, "Una mercante che sa di essere stata derubata parla con chi l’ha derubata. Conviene a tutti e due.")
                    };
            }
        }

        public override string Outcome(PhaseOneState s) => End(s) == Denounce ? "Il carrettiere guida gratis, e la carovaniera dice a Fosco chi arriva a Gormash e quando."
            : End(s) == Silence ? "La carovaniera fa pagare il doppio a Fosco, e lui non può nemmeno lamentarsi."
            : s.Has(Owned) ? "Erano goblin. Il carrettiere deve trenta monete a una signora che non ha mai visto."
            : "Erano goblin, venti e onesti. Il carrettiere accende una candela per Fosco ogni sera.";
    }
}
