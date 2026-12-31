using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il garzone sparito: sembra che l'abbia preso l'orsa, invece fa la guardia a roba rubata per ripagare un debito, nella tana rimasta vuota.
    /// Finali: riportarlo e chiudere il debito, denunciarlo, tenersi la roba.
    /// </summary>
    public sealed class MissingBoy : Errand
    {
        public const string Name = "garzone";
        private const int Back = 0, Denounce = 1, Keep = 2;
        private const string G = Cast.Boy, S = "fabbro", E = Cast.Collector;
        private const string Hammer = "garzone-martello", Purse = "garzone-borsa", Rocks = "garzone-massi", Dreamt = "garzone-sogna";

        public override string Id => Name;
        public override string Title => "Il garzone sparito";
        public override string Sheet => "Lo cerca il fabbro. Non dice che è preoccupato: dice che gli manca uno che tiri il mantice.";
        public override string Giver => S;
        public override string Door => "fabbro";
        public override string Place => "pascoli";
        public override Arena Arena => Arena.Pastures;
        public override string Walk => Steps.VersoTana;
        public override bool Dusk => true;
        public override string Prop => "refurtiva";
        public override (string, string, string) Arriving => (O, "Ancora qui.", "Le pecore ci salutano. Adesso siamo di casa.");
        public override int Pay => 2;
        public override int Heart => 2;
        public override string Found => G;
        public override Spot FoundAt => new Spot(5.6f, -2.9f);

        // A sinistra c’è un masso: si mettono dall’altra parte.
        public override (Spot, Spot, Spot) Around => (new Spot(1.5f, 0.5f), new Spot(-1, 1.6f), new Spot(2.7f, 0.9f));

        public override (string, string) Words(PhaseOneState s) => ("Noi siamo solo quelli della pecora. Dell’altra volta.", "Ha detto che siamo pari. L’ha detto da sdraiato, ma l’ha detto.");

        public override List<Line> Approach(PhaseOneState s)
        {
            var den = Beast.Result(s) == Beast.Ending.Kill ? "L’orsa l’abbiamo uccisa noi. Non può averlo preso lei." : "L’orsa se n’è andata sulle rocce alte. La tana dev’essere vuota.";
            var l = new List<Line>
            {
                new Line(Tale, "Un pastore ha visto il garzone salire di qui tre sere fa. Poi ha visto una luce nella tana."), new Line(N, den), new Line(F, "Quindi c’è dentro qualcosa che ha preso il posto dell’orsa. Benissimo.")
            };
            if (s.Has(OddJobs.HeardBoy)) l.Add(new Line(O, "Il fabbro mi ha detto tre volte che non è preoccupato. Contava i chiodi, e li sbagliava."));
            l.Add(new Line(Tale, "Sul sentiero ci sono impronte di stivali troppo grandi, e un solco, come di sacchi trascinati.",
                new Choice
                {
                    Text = "«Chiamalo per nome, caro. Con la voce del fabbro.»", Kind = Sniff(s, 0), Fact = Hammer, Note = "Gli hai fatto imitare il fabbro",
                    Then = After(s, 0, new Line(F, "Il mantice non si tira da solo!"), new Line(Tale, "Dalla tana qualcosa cade, poi una voce dice: «Arrivo, scusi». Poi più niente."), new Line(O, "È vivo. Ed è un idiota. Bene."))
                },
                new Choice
                {
                    Text = "«Contate le monete, prima. Qui qualcuno verrà a riscuotere.»", Kind = Sniff(s, 1), Fact = Purse, Note = "Li hai fatti salire con i soldi pronti",
                    Then = After(s, 1, new Line(F, "Quanti soldi abbiamo, tutti insieme?"), new Line(O, "Perché?"), new Line(F, "Una sensazione. Di quelle care."), new Line(N, "Io ho quattro monete e un bottone."))
                },
                new Choice
                {
                    Text = "«Restate dietro i massi, piccolo mio. Guardate chi arriva.»", Kind = Sniff(s, 2), Fact = Rocks, Note = "Li hai fatti appostare dietro i massi",
                    Then = After(s, 2, new Line(F, "Stiamo bassi. È la mia altezza preferita."), new Line(O, "Due stivali grandi vanno e vengono. Tornano ogni sera."))
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        public override List<Line> Decide(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Davanti alla tana, tra sacchi e casse, c’è un ragazzo con un martello in mano. Lo tiene al contrario."), new Line(G, "Fermi! Sono in tanti! Cioè, siamo in tanti!"),
            new Line(O, "Il tuo padrone ti cerca."), new Line(G, "È arrabbiato?"), new Line(O, "Dice di no. Quindi molto."), new Line(N, "Che cosa c’è in quei sacchi?"),
            new Line(G, "Non lo so. Cioè, lo so. È roba di altri. Se la guardo per dieci notti, il debito è finito."), new Line(F, "Che debito?"),
            new Line(G, "Dadi. Avevo capito le regole. Le avevo capite quasi tutte."), new Line(N, "Quante notti hai fatto?"), new Line(G, "Tre. Ogni sera però lui ne aggiunge una."),
            new Line(O, "Il ragazzo è un ladro o è uno scemo. Per la guardia è uguale. Fosco?",
                new Choice { Text = "«Scegli tu, tesoro. Tu di notti ne sai.»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = "Davanti al garzone hai lasciato scegliere Fosco", Then = Vote(s) },
                new Choice { Text = "«Riportalo dal fabbro, caro. E chiudete il conto.»", Kind = Try(s, Back), Fact = Said(Back), Note = "Gli hai detto di riportare il garzone e chiudere il debito", Then = Vote(s) },
                new Choice { Text = "«I sacchi, tesoro. Il ragazzo è solo la porta.»", Kind = Try(s, Keep), Fact = Said(Keep), Note = "Gli hai detto di tenersi la roba rubata", Then = Vote(s) },
                new Choice
                {
                    Text = "«Fallo dormire un momento. Voglio offrirgli un conto più comodo.»", Kind = "Mostrati", Cost = 1, Fact = Forced(Back), Note = "Sei entrata nel sogno del garzone, e il debito adesso è con te", Then = Vote(s)
                })
        });

        protected override int Own(PhaseOneState s) => s.devotion >= 1 ? Back : Denounce;

        internal override string Prize(PhaseOneState s) => s.Has(Dreamt) ? Items.Button : End(s) == Back ? Items.Apron : Items.KidnapperKnife;

        protected override void Settled(PhaseOneState s, int end)
        {
            if (s.Has(Forced(Back))) s.Remember(Dreamt);
            s.bond += end == Back ? 1 : end == Keep && s.bond < 1 ? -1 : 0;
            s.nello += end == Back ? 1 : -1;
        }

        private Line[] Vote(PhaseOneState s) => ThreadChecks.Turned(s, Id, Voted(s));

        private Line[] Voted(PhaseOneState s)
        {
            switch (End(s))
            {
                case Back:
                    return s.Has(Dreamt)
                        ? new[]
                        {
                            new Line(Tale, "Il garzone sbadiglia, si siede su un sacco e chiude gli occhi. Dura il tempo di un respiro. Quando li riapre guarda in alto."),
                            new Line(G, "C’era una signora. Ha detto che paga lei."), new Line(N, "Quale signora?"), new Line(G, "Non lo so. Aveva tante mani."), new Line(F, "Ragazzo. Che cosa le hai detto?"), new Line(G, "Grazie.")
                        }
                        : new[] { new Line(F, "Torni a casa. E questo conto lo chiudiamo stasera, con chi lo tiene."), new Line(G, "Davvero?"), new Line(O, "Non farglielo ripetere, che cambia idea.") };
                case Denounce:
                    return new[]
                    {
                        new Line(F, Ignored(s) ? "Mi hanno appena suggerito una cosa. Quindi chiamiamo la guardia." : "Lo diciamo alla guardia. Tutto. Così il conto lo fanno loro."), new Line(G, "Ma mi metteranno dentro!"),
                        new Line(O, "Una notte. Al chiuso, e senza dadi."), new Line(N, "Ha quindici anni, Fosco.")
                    };
                case Keep:
                    return new[]
                    {
                        new Line(F, "Questi sacchi sono di qualcuno che li ha rubati. Se li rubiamo noi, a chi va a dirlo?"), new Line(G, "Posso andare?"), new Line(O, "Tu sei ancora qui?"),
                        new Line(N, "Così però il debito resta a lui.")
                    };
                default: return new Line[0];
            }
        }

        /// <summary>Con i soldi già contati l'esattore si paga, e se ne va.</summary>
        public override bool Peaceful(PhaseOneState s) => End(s) == Back && s.Has(Purse) && !ThreadChecks.Botched(s, Id);

        public override bool Returns(PhaseOneState s) => End(s) == Back;

        public override List<Fighter> Others(PhaseOneState s)
        {
            var hp = Tougher(s, s.Has(Rocks) ? 38 : 40);
            var boss = Foe(Bestiary.Collector(hp), 5.2f, 0.6f);
            boss.yields = 5;
            var all = new List<Fighter> { boss, Foe(Bestiary.Thug("sgherro1", "Uno che lo accompagna", hp / 2, "guardaspalle"), 6.6f, 2.6f), Foe(Bestiary.Archer("arciere1", "Balestriere", hp / 2 - 3), 8, -1.6f) };
            return all;
        }

        public override Line[] Before(PhaseOneState s) => new[]
        {
            new Line(Tale, "Gli stivali grandi arrivano al tramonto, e dentro c’è un uomo ancora più grande. Dietro ne ha altri due."), new Line(E, "Ragazzo. Quarta notte. Facciamo undici."),
            End(s) == Keep ? new Line(F, "I sacchi li prendiamo noi. Lei può contare qualcos’altro.") : End(s) == Denounce ? new Line(O, "La guardia sta salendo. Ci mette un’ora. Io ci metto meno.") : new Line(F, "Siamo venuti a chiudere il conto. Però parlando."),
            new Line(E, "Con chi ho il piacere?"), new Line(F, "Con nessuno. Glielo giuro.")
        };

        public override List<Line> After(PhaseOneState s)
        {
            var l = new List<Line>();
            if (Peaceful(s))
            {
                l.Add(new Line(Tale, "L’esattore arriva al tramonto. Fosco gli mette in mano tutto quello che hanno, bottone compreso."));
                l.Add(new Line(E, "Mancano due monete."));
                l.Add(new Line(O, "Ho anche questa spada."));
                l.Add(new Line(Tale, "Lui conta di nuovo, guarda la spada, e scopre che il conto torna."));
            }
            else if (Plea.Spared(s, Lost)) l.AddRange(Plea.Told(s, "l’esattore che correva, da solo, senza voltarsi"));
            else if (s.Has(Lost)) l.Add(new Line(Tale, "Fosco torna due giorni dopo. L’esattore se n’è andato zoppicando, e ha lasciato detto che non torna. Ottavia ci ha messo un giorno intero."));
            else
            {
                l.Add(new Line(E, "Basta! Siamo pari. Siamo più che pari. Ho una famiglia."));
                l.Add(new Line(O, "Anche lui ce l’ha. Tira il mantice male, ma ce l’ha."));
            }
            l.Add(new Line(G, "E adesso a chi devo qualcosa?"));
            if (s.Has(Dreamt)) l.Add(new Line(Tale, "Un filo sottile gli dondola dal polso. Lui lo scambia per una ragnatela e non lo toglie. Porta fortuna, dice."));
            l.Add(new Line(F, "Io alla sua età cosa facevo? Non me lo ricordo. Non mi ricordo di aver avuto la sua età.",
                new Choice
                {
                    Text = "«Avevi le mani pulite e un maestro severo.»", Kind = "Sincera", Devotion = 1, Note = "Gli hai regalato un ricordo della sua giovinezza",
                    Then = new[] { new Line(F, "Un maestro di cosa?"), new Line(M, "Di silenzio, tesoro. Non hai imparato molto.") }
                },
                new Choice
                {
                    Text = "«Sei nato grande, piccolo mio. Capita ai migliori.»", Kind = "Menti", Cost = 2, Devotion = 2, Note = "Gli hai detto che è nato grande",
                    Then = new[] { new Line(F, "Questo spiega gli stivali."), new Line(N, "Cosa spiega gli stivali?") }
                },
                new Choice
                {
                    Text = "Lascia che ci pensi.", Kind = "Silenzio", Devotion = -1, Then = new[] { new Line(Tale, "Fosco ci pensa. Più ci pensa, meno trova."), new Line(O, "Cammina. Pensare in salita fa male.") }
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        protected override IEnumerable<Line> Ending(PhaseOneState s)
        {
            switch (End(s))
            {
                case Back:
                    return new[]
                    {
                        new Line(S, "Sei in ritardo."), new Line(G, "Di quattro giorni."), new Line(S, "Il mantice è freddo. Il tuo pranzo pure. Tutti e quattro."),
                        new Line(Tale, "Il fabbro si gira verso la forgia e ci resta un po’ più del necessario. Il fumo, dice."), new Line(S, "Voi. Quanto?"), new Line(F, "Niente. Quasi niente."),
                        new Line(S, "Allora metà prezzo, per sempre. E le armi della guardia le faccio io. Se un giorno devono rompersi, fatemelo sapere il giorno prima.")
                    };
                case Denounce:
                    return new[]
                    {
                        new Line(S, "L’hanno chiuso in cella. Il mio garzone."), new Line(O, "Una notte. Faceva la guardia a roba rubata."), new Line(S, "Potevate dirlo a me."), new Line(F, "Era la cosa giusta. Me l’hanno detto. Cioè, l’ho pensato io."),
                        new Line(S, "La cosa giusta la fanno tutti, dopo cena. Fuori dalla mia bottega."),
                        new Line(Tale, "La notte stessa il fabbro lima di un dito tutte le spade della guardia. Per dispetto a loro, non per amore vostro. Però Fosco l’ha visto, e lui sa che Fosco l’ha visto.")
                    };
                default:
                    return new[]
                    {
                        new Line(S, "È tornato da solo. Dice che voi eravate occupati."), new Line(O, "Avevamo le mani piene."), new Line(S, "Quella cassa ha il mio marchio. Me l’hanno rubata un mese fa."),
                        new Line(F, "L’abbiamo ritrovata! Stavamo giusto per..."), new Line(S, "Tenetela. E tenete la bocca chiusa: lì dentro ci sono i ferri buoni che avevo promesso alla guardia, e alla guardia ho dato gli altri."),
                        new Line(Tale, "Le spade della guardia di Gormash sono di ferro cattivo. Lo sanno il fabbro, Fosco e te.")
                    };
            }
        }

        public override string Outcome(PhaseOneState s) => End(s) == Back
            ? s.Has(Dreamt) ? "Il garzone tira il mantice e ogni notte ringrazia una signora con tante mani." : "Il garzone tira il mantice. Il fabbro non è preoccupato, e lo dice a tutti."
            : End(s) == Denounce ? "Il garzone ha dormito in cella. Il fabbro ha chiuso la porta a Fosco, e ha limato le spade della guardia."
            : "La roba rubata ha cambiato ladri. Le spade della guardia sono di ferro cattivo, e il fabbro spera che non si sappia.";
    }
}
