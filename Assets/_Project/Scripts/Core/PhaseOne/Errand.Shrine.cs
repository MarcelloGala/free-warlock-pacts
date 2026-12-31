using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le luci al santuario: sembra uno spettro, invece è un disertore ferito che si cura con le erbe rubate. Finali: curarlo, consegnarlo, cacciarlo.
    /// </summary>
    public sealed class ShrineLights : Errand
    {
        public const string Name = "luci";
        private const int Cure = 0, HandOver = 1, Chase = 2;
        private const string D = Cast.Deserter, H = "erborista", B = "sgherro";
        private const string Offering = "luci-offerta", Dark = "luci-al-buio", Pray = "luci-preghiera", Miracle = "luci-miracolo";

        public override string Id => Name;
        public override string Title => "Le luci al santuario";
        public override string Sheet => "Di notte qualcosa gira tra le colonne del santuario vecchio, dice l’erborista. E dal suo orto spariscono le erbe buone.";
        public override string Giver => H;
        public override string Door => "erborista";
        public override string Place => "santuario";
        public override Arena Arena => Arena.Shrine;
        public override bool ByNight => true;
        public override string OnTheWay(PhaseOneState s) => "Il santuario vecchio non è lontano. Nello lo dice due volte, e la seconda sembra una lamentela.";
        public override (string, string, string) Arriving => (N, "Permesso?", "Non rispondere. Chiunque tu sia, non rispondere.");
        public override int Pay => 1;
        public override int Heart => 2;
        public override int Fear => 2;
        public override bool Holy => true;
        public override string Found => D;
        public override Spot FoundAt => new Spot(5.9f, -2.7f);

        public override (string, string) Words(PhaseOneState s) => ("Quattro spade per un ferito. Vi fidate poco.", "Vedi? I fantasmi non li mandano mai a prendere.");

        public override List<Line> Approach(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "Il santuario vecchio è mezzo crollato. Tra le colonne una luce si accende, si sposta, si spegne."), new Line(F, "Bene. Le luci ci sono. Lavoro finito."),
                new Line(O, "I fantasmi non zoppicano. Guarda le impronte.")
            };
            if (s.Has(OddJobs.HeardLights)) l.Add(new Line(N, "L’erborista diceva che spariscono solo le erbe per le ferite. Le altre le lascia in ordine."));
            l.Add(new Line(Tale, "Sull’altare più basso qualcuno ha lasciato un pezzo di pane, morso a metà.",
                new Choice
                {
                    Text = "«Lasciagli qualcosa, caro. Chi ha fame ascolta.»", Kind = Sniff(s, 0), Fact = Offering, Note = "Gli hai fatto lasciare del pane al santuario",
                    Then = After(s, 0, new Line(F, "Metto qui il mio formaggio. Era un buon formaggio."), new Line(Tale, "Tra le colonne qualcuno deglutisce. Forte."), new Line(N, "Ha fame. I morti non hanno fame, vero?"))
                },
                new Choice
                {
                    Text = "«Spegnete la torcia. Al buio ci vedo io.»", Kind = Sniff(s, 1), Fact = Dark, Note = "Li hai guidati al buio",
                    Then = After(s, 1, new Line(F, "Spegniamo. Conosco la strada. Non so come, ma la conosco."), new Line(O, "Non mi piace quando dici così."))
                },
                new Choice
                {
                    Text = "«Fai pregare il ragazzo. A voce alta.»", Kind = Sniff(s, 2), Fact = Pray, Note = "Hai fatto pregare Nello nel santuario",
                    Then = After(s, 2, new Line(F, "Nello, di’ una delle tue. Una lunga."), new Line(Tale, "Nello prega. A metà, una voce dal fondo finisce la frase al posto suo."), new Line(N, "Quella non era la mia voce."))
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        public override List<Line> Decide(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Accanto all’altare c’è un uomo seduto, con una candela in mano e una benda nera sul fianco."), new Line(D, "Non sono un fantasma. Ci provavo."),
            new Line(O, "Quella è una cinta della guardia di Gormash."), new Line(D, "Era. Il capo ci ha mandati a bruciare un mulino. Dentro c’era gente."), new Line(D, "Io ho posato la torcia. Lui non perdona chi posa le cose."),
            new Line(N, "Questa ferita ha una settimana."), new Line(D, "Le erbe le ho rubate. Ho lasciato una moneta. Una sola, ma era l’ultima."),
            new Line(O, "Sulla sua testa c’è un premio. Glielo dico perché è vero, non perché mi piace."), new Line(N, "Io lo curo. Fosco?",
                new Choice { Text = "«Scegli tu, tesoro. Sei tu che lo guardi negli occhi.»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = "Davanti al disertore hai lasciato scegliere Fosco", Then = Vote(s) },
                new Choice { Text = "«Curalo, caro. Chi sa i turni delle guardie vale più di un premio.»", Kind = Try(s, Cure), Fact = Said(Cure), Note = "Gli hai detto di curare il disertore", Then = Vote(s) },
                new Choice { Text = "«Consegnalo. Il capo si ricorderà chi gliel’ha portato.»", Kind = Try(s, HandOver), Fact = Said(HandOver), Note = "Gli hai detto di consegnare il disertore", Then = Vote(s) },
                new Choice
                {
                    Text = "«Curalo io, da lontano. E lascia che il ragazzo lo creda un miracolo.»", Kind = "Menti", Cost = 2, Fact = Forced(Cure), Note = "Hai regalato a Nello un miracolo falso", Then = Vote(s)
                })
        });

        protected override int Own(PhaseOneState s) => s.devotion >= 1 ? Cure : Chase;

        internal override string Prize(PhaseOneState s) => s.Has(Miracle) ? Items.BlackCandle : End(s) == Cure ? Items.BlessedCandle : Items.Candelabrum;

        protected override void Settled(PhaseOneState s, int end)
        {
            if (s.Has(Forced(Cure))) s.Remember(Miracle);
            s.nello += end == Cure ? 2 : end == HandOver ? -2 : -1;
            s.bond += end == HandOver && s.bond < 1 ? -1 : 0;
        }

        private Line[] Vote(PhaseOneState s) => ThreadChecks.Turned(s, Id, Voted(s));

        private Line[] Voted(PhaseOneState s)
        {
            switch (End(s))
            {
                case Cure:
                    return s.Has(Miracle)
                        ? new[]
                        {
                            new Line(Tale, "Nello posa le mani sulla ferita e prega. Dalle colonne scendono dei fili, sottili, e cuciono piano. Nello ha gli occhi chiusi."),
                            new Line(N, "Ha risposto. Subito. Ha risposto subito!"), new Line(D, "Ho sentito tirare."), new Line(Tale, "Fosco i fili li ha visti. Guarda Nello che piange, e sta zitto.")
                        }
                        : new[] { new Line(F, "Curiamolo. Uno che posa le torce mi sta simpatico."), new Line(O, "E quando il capo lo viene a sapere?"), new Line(F, "Corriamo. Quello lo so fare.") };
                case HandOver:
                    return new[]
                    {
                        new Line(F, "Mi dispiace. Davvero. C’è un premio, e noi siamo in tre."), new Line(N, "Io no. Non contate me."), new Line(D, "Almeno non sei uno che mente."),
                        new Line(Tale, "Nello gli finisce la fasciatura lo stesso, senza guardare nessuno.")
                    };
                case Chase:
                    return new[]
                    {
                        new Line(F, Ignored(s) ? "Mi dicono una cosa, e a me viene voglia dell’altra. Vattene. Adesso." : "Vattene. Lontano. Non ti abbiamo visto, e tu non hai visto noi."), new Line(D, "Con questo fianco?"),
                        new Line(O, "Piano, allora."), new Line(D, "Me lo ricorderò, il vostro modo di aiutare.")
                    };
                default: return new Line[0];
            }
        }

        public override bool Peaceful(PhaseOneState s) => End(s) == HandOver;
        public override bool Stays(PhaseOneState s) => End(s) != Chase;
        public override bool Returns(PhaseOneState s) => End(s) == Cure;

        public override List<Fighter> Others(PhaseOneState s)
        {
            var helps = End(s) == Cure;
            var hp = Tougher(s, (helps ? 33 : 38) - (s.Has(Dark) ? 3 : 0));
            var all = new List<Fighter>
            {
                Foe(Bestiary.Thug("sgherro1", "Uomo senza insegne", hp, "sgherro"), -0.2f, 3.4f), Foe(Bestiary.Thug("sgherro2", "Un altro senza insegne", hp, "sgherro-2"), 2.6f, 3.6f), Foe(Bestiary.Archer("arciere1", "Balestriere", hp - 8), 6.8f, 3.4f)
            };
            if (helps)
            {
                all.Add(Foe(Bestiary.Archer("arciere2", "Balestriera", hp - 8, "balestriera"), 4.6f, 4.2f));
                all.Add(PhaseOneState.Put(Bestiary.Deserter(), FoundAt));
            }
            return all;
        }

        public override Line[] Before(PhaseOneState s) => new[]
        {
            new Line(Tale, End(s) == Cure ? "Passi sulla ghiaia. In quattro, senza insegne. Le torce sono quelle della guardia." : "Lui è appena sparito quando arrivano in tre, senza insegne. Le torce sono quelle della guardia."),
            new Line(B, "Cerchiamo un uomo ferito. È pericoloso."), new Line(F, "Quanto pericoloso?"), new Line(B, "Parla."),
            End(s) == Cure ? new Line(N, "Lui resta qui.") : new Line(O, "È andato. E voi di chi siete?"), new Line(B, "Di nessuno. Quindi stanotte non è successo niente. Neanche a voi.")
        };

        public override List<Line> After(PhaseOneState s)
        {
            var l = new List<Line>();
            if (Peaceful(s)) l.Add(new Line(Tale, "Aspettano la guardia sui gradini. Il disertore chiede solo che spengano la candela, che è un peccato sprecarla."));
            else if (Plea.Spared(s, Lost)) l.AddRange(Plea.Told(s, "la porta del santuario, chiusa da dentro"));
            else if (s.Has(Lost)) l.Add(new Line(Tale, End(s) == Cure ? "Fosco torna due giorni dopo. Il disertore ha tenuto la porta con Ottavia, seduto, una freccia alla volta." : "Fosco torna due giorni dopo. Gli uomini senza insegne se ne sono andati, e Ottavia ha un occhio nero."));
            else l.Add(new Line(Tale, "Gli uomini senza insegne se ne vanno. Uno perde un bottone, con una testa di toro."));
            if (!Peaceful(s)) l.Add(new Line(O, "Il capo di Gormash manda gente che non è sua. Vuol dire che si vergogna, o che ha paura."));
            l.Add(new Line(Tale, "Sull’altare, sotto la polvere, c’è un ragno scolpito. Qualcuno ci ha passato sopra le dita per anni."));
            l.Add(new Line(N, "Qui pregavano... un ragno?"));
            l.Add(new Line(F, "Perché mi sembra di sapere le parole?",
                new Choice
                {
                    Text = "«Perché le hai già dette, piccolo mio.»", Kind = "Sincera", Devotion = -1, Fact = "luci-parole", Note = "Gli hai detto che in quel santuario ha già pregato",
                    Then = new[] { new Line(F, "Quando?"), new Line(Tale, "Nessuno risponde. Ma le sue dita trovano da sole il solco giusto.") }
                },
                new Choice
                {
                    Text = "«Le cose belle sembrano sempre già viste.»", Kind = "Menti", Cost = 2, Devotion = 1, Note = "Hai mentito sul santuario",
                    Then = new[] { new Line(F, "Ah. Allora è solo bello."), new Line(N, "È un ragno, Fosco."), new Line(F, "Un bel ragno.") }
                },
                new Choice
                {
                    Text = "Soffia via la polvere.", Kind = "Mostrati", Then = new[] { new Line(Tale, "La polvere si alza da sola e scopre altri sette ragni, tutti in fila."), new Line(O, "Usciamo. Subito.") }
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        protected override IEnumerable<Line> Ending(PhaseOneState s)
        {
            switch (End(s))
            {
                case Cure:
                    return new[]
                    {
                        new Line(H, "Allora? Era uno spettro?"), new Line(F, "Era magro. Però era vivo."), new Line(Tale, "L’erborista guarda la cinta sotto il mantello, poi le bende. Riconosce le sue erbe."),
                        new Line(H, "Ha lasciato una moneta. Gli spettri non pagano. Gli uomini del capo nemmeno."), new Line(H, "In cantina c’è un letto. Io non ho visto nessuno, e nessuno ha visto me."),
                        new Line(D, "So i turni. Tutti. So anche quale porta non guarda nessuno, tra la terza e la quarta ora."),
                        s.Has(Miracle) ? new Line(N, "Mi ha risposto, Fosco. E questa volta non era un ragno.") : new Line(O, "Tientela per te, quella porta. Per adesso.")
                    };
                case HandOver:
                    return new[]
                    {
                        new Line(H, "L’avete preso?"), new Line(O, "La guardia l’ha preso. Noi gliel’abbiamo indicato."), new Line(H, "Aveva lasciato una moneta. Avrei preferito tenermi lo spettro."),
                        new Line(Tale, "Prima che lo portassero via, il disertore ha detto a Fosco una cosa sola: quale porta non guarda nessuno. Così, perché qualcuno la sapesse."),
                        new Line(N, "Io stasera ceno da solo."), new Line(Tale, "Il capo ha mandato il premio, e un cucchiaio con la testa di toro. Adesso le guardie salutano Fosco. Lui conta ogni volta i passi fino alla porta.")
                    };
                default:
                    return new[]
                    {
                        new Line(H, "Le luci?"), new Line(F, "Spente."), new Line(H, "E le mie erbe?"), new Line(F, "Quelle camminano. Piano, su un fianco."),
                        new Line(Tale, "Sulla porta della locanda, la sera, qualcuno ha inciso i turni delle guardie. Tutti. E sotto: «Siamo pari. La prossima volta no»."),
                        new Line(O, "Ha più onore di noi."), new Line(N, "Ha anche il coltello con cui l’ha scritto.")
                    };
            }
        }

        public override string Outcome(PhaseOneState s) => End(s) == Cure
            ? s.Has(Miracle) ? "Il disertore dorme in cantina dall’erborista. Nello racconta a tutti che un dio gli ha risposto." : "Il disertore dorme in cantina dall’erborista, e sa quale porta non guarda nessuno."
            : End(s) == HandOver ? "Il disertore è nella prigione del capo. Fosco ha un cucchiaio nuovo."
            : "Il disertore zoppica da qualche parte, con un coltello e una buona memoria.";
    }
}
