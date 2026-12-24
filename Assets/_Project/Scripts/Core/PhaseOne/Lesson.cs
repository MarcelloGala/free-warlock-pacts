using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le notti in cui Fosco impara. La seconda: sogna com'è finita con Dagna, riceve i poteri del livello 2 e li prova contro i lupi che ricorda.
    /// La terza, dopo la bestia dei pascoli: sceglie un ramo e si trova davanti uno con la sua faccia.
    /// </summary>
    public static class Lesson
    {
        /// <summary>Il fatto che dice com'è andata l'ultima prova.</summary>
        public const string Won = "prova-vinta";
        /// <summary>Le risposte alla fine della prova.</summary>
        public const int Keep = 0, Change = 1, Again = 2;
        private const string M = Cast.Tessitrice, F = Cast.Fosco, Tale = "";

        public static List<Line> Night(PhaseOneState s)
        {
            var end = Dagna.Result(s);
            var vision = end == Dagna.Ending.Back
                ? new[]
                {
                    new Line(Tale, "Fosco sogna una porta aperta. Dentro qualcuno conta, poi si ferma."), new Line(F, "Lei è tornata a casa. Io dove tornerei?"),
                    new Line(M, "Da me, caro. Hai anche la chiave. Sei tu.")
                }
                : end == Dagna.Ending.Free
                    ? new[]
                    {
                        new Line(Tale, "Fosco sogna una ragazza che cammina. Non si volta mai, e a lui va bene così."), new Line(F, "Se n’è andata e nessuno l’ha fermata. Si può fare?"),
                        new Line(M, "Lei sì, tesoro. Tu hai un filo.")
                    }
                    : new[]
                    {
                        new Line(Tale, "Fosco sogna il mugnaio che scava una fossa per nessuno."), new Line(F, "Era una bugia piccola. Perché la fossa è così grande?"),
                        new Line(M, "Le bugie crescono, piccolo mio. Io ne tengo una con le tue scarpe addosso.")
                    };
            return Dialogues.Chain(s, vision, new[]
            {
                new Line(F, s.Has(Dagna.Lost) ? "Quei lupi mi hanno disfatto. Me lo ricordo tutto, anche il rumore." : "I lupi però erano veri. Uno mi ha guardato come si guarda la cena.",
                    new Choice
                    {
                        Text = "«La prossima volta avranno paura loro.»", Kind = "Consola", Devotion = 1, Note = "Gli hai promesso che i lupi avranno paura di lui",
                        Then = new[] { new Line(F, "Di me? Io ho paura delle scale."), new Line(M, "Per questo ti do qualcosa per farle salire agli altri.") }
                    },
                    new Choice
                    {
                        Text = "«Te la sei cavata. Ti sei guadagnato un regalo.»", Kind = "Loda", Devotion = 1, Note = "Lo hai lodato per la ricerca di Dagna",
                        Then = new[] { new Line(F, "L’ultimo regalo era un patto."), new Line(M, "E ti dona moltissimo.") }
                    },
                    new Choice
                    {
                        Text = "«Mi hai annoiata. Impara, o ti rifaccio più corto.»", Kind = "Spaventa", Cost = 1, Devotion = -2, Note = "Lo hai minacciato perché imparasse in fretta",
                        Then = new[] { new Line(F, "Più corto dove?"), new Line(Tale, "La tela si stringe di un dito. Fosco smette di fare domande.") }
                    })
            }, new[]
            {
                new Line(Tale, "Al livello 2 Fosco impara la Ragnatela. In più scegli tu un trucchetto, che è sempre gratis, e una magia."),
                new Line(Tale, "Le magie costano una carica. Ne ha 2, e tornano dopo ogni scontro."), new Line(M, "Dammi le mani, tesoro. Tutte e due, o scelgo io quale tenere.")
            });
        }

        public static readonly Line[] Before =
        {
            new Line(Tale, "Il sogno cambia forma. Alberi, una veranda, e gli stessi lupi, ma più grossi. Fosco se li ricorda così."),
            new Line(F, "Ancora loro? E perché quello ha tutti quei denti?"), new Line(M, "Perché ce li hai messi tu, caro. Prova quello che ti ho dato. Qui se muori ti svegli e basta. Di solito.")
        };

        public static List<Line> After(PhaseOneState s) => Dialogues.Chain(s, s.Has(Won)
            ? new[] { new Line(Tale, "I lupi si sfilacciano e tornano nella tela."), new Line(F, "Li ho battuti. Dormendo.") }
            : new[] { new Line(Tale, "I lupi vincono. Fosco si ritrova seduto sulla tela, intero, a contarsi le dita."), new Line(F, "Sono morto anche qui. Sto diventando bravo.") }, new[]
        {
            new Line(M, "Allora, piccolo mio? Ti stanno bene addosso, o te li strappo e ricominciamo?",
                new Choice { Text = "Tieni questi poteri e sveglialo.", Then = new[] { new Line(M, "Bravo. Adesso svegliati, prima che cambi idea sulle mani.") } },
                new Choice { Text = "Scegline altri.", Then = new[] { new Line(F, "Piano. Quella era la mia pelle.") } },
                new Choice { Text = "Rifai la prova con gli stessi.", Then = new[] { new Line(F, "Un’altra volta? I lupi non dormono mai?") } })
        });

        // ---------------------------------------------------------------- la terza notte

        public static List<Line> ThirdNight(PhaseOneState s)
        {
            var end = Beast.Result(s);
            var vision = end == Beast.Ending.Kill
                ? new[]
                {
                    new Line(Tale, "Fosco sogna due cuccioli seduti ai piedi del letto. Non fanno niente. Aspettano."), new Line(F, "Io ho solo aiutato. Era grossa, e aveva cominciato lei."),
                    new Line(M, "Certo, tesoro. Dillo a loro. Vediamo se ci credono.")
                }
                : end == Beast.Ending.Heal
                    ? new[]
                    {
                        new Line(Tale, "Fosco sogna l’orsa sulle rocce alte. Si volta, lo guarda, e fa sì con la testa."), new Line(F, "Mi ha ringraziato? Le orse ringraziano?"),
                        new Line(M, "Nei sogni, caro. Fuori ti avrebbe solo mangiato per ultimo.")
                    }
                    : new[]
                    {
                        new Line(Tale, "Fosco sogna il bracconiere legato. I nodi li ha fatti lui, e nel sogno sono perfetti."), new Line(F, "Io non so fare i nodi."),
                        new Line(M, "Tu no. Le tue mani sì. Le ho scelte io.")
                    };
            return Dialogues.Chain(s, vision, new[]
            {
                new Line(F, "Ogni volta che dormo mi sveglio con qualcosa in più. Quando comincio ad avere qualcosa in meno?",
                    new Choice
                    {
                        Text = "«Mai. Io do e basta.»", Kind = "Menti", Cost = 2, Devotion = 2, Note = "Gli hai detto che non perderà niente",
                        Then = new[] { new Line(F, "Allora sei più brava di mia madre."), new Line(Tale, "Un filo gli scende dal polso. Lui non lo guarda.") }
                    },
                    new Choice
                    {
                        Text = "«Hai già cominciato. Non te ne sei accorto.»", Kind = "Sincera", Devotion = -1, Note = "Gli hai detto che sta perdendo qualcosa",
                        Then = new[] { new Line(F, "Che cosa?"), new Line(M, "Se te lo dicessi, tesoro, ti mancherebbe.") }
                    },
                    new Choice
                    {
                        Text = "«Dipende da che cosa vuoi diventare.»", Kind = "Chiedi", Note = "Gli hai chiesto che cosa vuole diventare",
                        Then = new[] { new Line(F, "Vivo. Si può?"), new Line(M, "Scegli tra le altre.") }
                    })
            }, new[]
            {
                new Line(Tale, "Al livello 3 Fosco prende una strada. Ogni ramo ha una dote che funziona sempre, e una prima magia."),
                new Line(Tale, "In più conosce altre due magie. Una può essere quella di prima, oppure la cambi. Le cariche adesso sono 3."),
                new Line(M, "Tre fili, piccolo mio. Uno muove, uno morde, uno fa dormire. Quale ti annodo addosso?")
            });
        }

        public static List<Line> BeforeDouble(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Il sogno diventa la cripta. Il bozzolo è chiuso, e davanti c’è qualcuno, in piedi, con la schiena dritta."), new Line(F, "Quello ha la mia faccia."),
            new Line(Cast.Double, "No. Tu hai la mia."), new Line(F, "Lei lo conosce?"), new Line(M, "È solo un sogno, tesoro. Colpiscilo prima che dica altro.")
        });

        public static List<Line> AfterDouble(PhaseOneState s) => Dialogues.Chain(s, s.Has(Won)
            ? new[] { new Line(Tale, "Quello con la sua faccia cade, e sorride. Si disfa in fili, proprio come lui."), new Line(F, "Perché si è disfatto come me?"), new Line(M, "Perché l’hai sognato tu. Non fare quella faccia. Ne hai già viste due uguali.") }
            : new[] { new Line(Tale, "Quello con la sua faccia vince. Poi gli tende la mano, e Fosco si sveglia sulla tela prima di prenderla."), new Line(F, "Combatteva come se la sapesse a memoria. La mia vita."), new Line(M, "Sogni agitati, caro. Hai mangiato tardi.") }, new[]
        {
            new Line(M, "Allora? Ti sta bene, questo ramo, o lo taglio e ne facciamo crescere un altro?",
                new Choice { Text = "Tieni questa strada e sveglialo.", Then = new[] { new Line(M, "Allora è tua. Cioè mia. Buongiorno, tesoro.") } },
                new Choice { Text = "Scegline un’altra.", Then = new[] { new Line(F, "Si può? Allora perché nessuno me lo chiede mai da sveglio?") } },
                new Choice { Text = "Rifai la prova con questa.", Then = new[] { new Line(F, "Devo rivederlo per forza?") } })
        });

        /// <summary>Dove finisce la sua strada finora, per il riassunto.</summary>
        public static string Path(PhaseOneState s) => Spells.BranchOf(s.branch)?.Name ?? "Nessuna, ancora";

        /// <summary>I poteri di Fosco in una riga, per il riassunto.</summary>
        public static string Known(PhaseOneState s) => s.spells.Count == 0 ? "Deflagrazione" : string.Join(", ", s.spells.Select(i => Spells.Find(i)?.Name ?? i));
    }
}
