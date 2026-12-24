using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le notti in cui Fosco impara, una per livello, quando ha abbastanza esperienza (vedi <see cref="PhaseOneState.Sleep"/>). Possono arrivare dopo
    /// qualsiasi giornata: se una missione è già alle spalle la sogna, altrimenti sogna altro. Livello 2: i primi poteri, provati contro i lupi che ricorda.
    /// Livello 3: un ramo, e uno con la sua faccia. Livello 4: un dono, un altro trucchetto e una magia in più, senza prova. Livello 5: le magie più forti.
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
            var dagna = s.threads.Contains(Dagna.MillThread);
            var end = Dagna.Result(s);
            var vision = !dagna
                ? new[]
                {
                    new Line(Tale, "Fosco sogna la strada della rovina. È più corta, e finisce sempre nello stesso punto."), new Line(F, "Continuo ad arrivare qui. È un posto, almeno?"),
                    new Line(M, "È casa, caro. Si riconosce perché non puoi uscire.")
                }
                : end == Dagna.Ending.Back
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
                new Line(F, s.Has(Dagna.Lost) ? "Quei lupi mi hanno disfatto. Me lo ricordo tutto, anche il rumore." : dagna ? "I lupi però erano veri. Uno mi ha guardato come si guarda la cena." : "Sulla strada c’era un lupo. Mi ha guardato come si guarda la cena.",
                    new Choice
                    {
                        Text = "«La prossima volta avranno paura loro.»", Kind = "Consola", Devotion = 1, Note = "Gli hai promesso che i lupi avranno paura di lui",
                        Then = new[] { new Line(F, "Di me? Io ho paura delle scale."), new Line(M, "Per questo ti do qualcosa per farle salire agli altri.") }
                    },
                    new Choice
                    {
                        Text = "«Te la sei cavata. Ti sei guadagnato un regalo.»", Kind = "Loda", Devotion = 1, Note = dagna ? "Lo hai lodato per la ricerca di Dagna" : "Lo hai lodato per la strada fatta",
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

        public static Line[] Before(PhaseOneState s) => new[]
        {
            new Line(Tale, s.threads.Contains(Dagna.MillThread) ? "Il sogno cambia forma. Alberi, una veranda, e gli stessi lupi, ma più grossi. Fosco se li ricorda così." : "Il sogno cambia forma. Alberi, una veranda, e tre lupi. Quello della strada ha portato la famiglia."),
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
            var vision = !s.threads.Contains(Beast.PoacherThread)
                ? new[]
                {
                    new Line(Tale, "Fosco sogna tre strade che partono dai suoi piedi. Si muovono quando si muove lui."), new Line(F, "Se resto fermo non devo scegliere."),
                    new Line(M, "Se resti fermo, tesoro, scelgo io.")
                }
                : end == Beast.Ending.Kill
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

        // ---------------------------------------------------------------- la quarta notte

        public static List<Line> FourthNight(PhaseOneState s)
        {
            var vision = s.errand == StolenCart.Name
                ? new[] { new Line(Tale, "Fosco sogna un carro senza cavallo. Va da solo, e sa dove andare."), new Line(F, "Chi lo tira?"), new Line(M, "Guarda meglio, tesoro. C’è sempre un filo.") }
                : s.errand == ShrineLights.Name
                    ? new[] { new Line(Tale, "Fosco sogna il santuario com’era: intero, pieno di candele, e tutti in ginocchio."), new Line(F, "C’ero anch’io. In prima fila."), new Line(M, "Nei sogni uno si siede dove capita, caro. Vieni via da lì.") }
                    : s.errand != MissingBoy.Name
                    ? new[] { new Line(Tale, "Fosco sogna di provarsi un vestito. È cucito benissimo, e dentro c’è già qualcuno."), new Line(F, "Mi va largo di spalle."), new Line(M, "Ci crescerai, tesoro. O lui stringerà.") }
                    : new[] { new Line(Tale, "Fosco sogna un ragazzo che tira un mantice. Il mantice respira da solo."), new Line(F, "Lui aveva un debito e gliel’hanno tolto. Il mio dov’è?"), new Line(M, "Te lo tengo io, piccolo mio. Al caldo.") };
            return Dialogues.Chain(s, vision, new[]
            {
                new Line(F, "Oggi tre persone mi hanno salutato. Per nome. Non mi era mai successo da sveglio.",
                    new Choice
                    {
                        Text = "«Ti salutano perché ci sono io dietro.»", Kind = "Sincera", Devotion = -1, Note = "Gli hai detto che salutano te, non lui",
                        Then = new[] { new Line(F, "Ah. Allora domani dico loro che ricambia.") }
                    },
                    new Choice
                    {
                        Text = "«Te lo sei guadagnato, tesoro.»", Kind = "Loda", Devotion = 1, Note = "Gli hai detto che si è guadagnato il paese",
                        Then = new[] { new Line(F, "Davvero?"), new Line(M, "Quasi tutto."), new Line(F, "Quasi mi basta.") }
                    },
                    new Choice
                    {
                        Text = "«Impara i loro nomi. Tutti. Poi li dici a me.»", Kind = "Spaventa", Cost = 1, Devotion = -1, Note = "Gli hai chiesto i nomi di tutto il paese",
                        Then = new[] { new Line(F, "Perché le servono i nomi?"), new Line(Tale, "Lei non risponde. Sulla tela si accendono tre goccioline, una per saluto.") }
                    })
            }, new[]
            {
                new Line(Tale, "Al livello 4 Fosco riceve un dono: diventa più bravo in qualcosa, oppure impara a usare un’arma o uno scudo."),
                new Line(Tale, "In più impara un secondo trucchetto e una terza magia. Le altre due, se vuoi, le cambi. Le cariche restano 3."),
                new Line(M, "Vieni qui, che ti allungo le maniche. Stai crescendo, tesoro. Non credevo che sapessi farlo.")
            });
        }

        public static List<Line> AfterGrowth(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(F, s.gift == Gifts.Charisma ? "Mi sento più... convincente. Mi crede?" : s.gift == Gifts.Dexterity ? "Ho preso al volo una cosa. Non so cosa, ma l’ho presa."
                : s.gift == Gifts.Constitution ? "Respiro meglio. Non sapevo di respirare male." : s.gift == Gifts.Shields ? "Uno scudo. Quindi posso nascondermi anche in mezzo alla strada."
                : "Una spada lunga. È più lunga di quanto sono coraggioso."),
            new Line(M, "Ti vedo comodo, piccolo mio. Lo tieni addosso così, o disfo l’orlo?",
                new Choice { Text = "Tieni tutto così e sveglialo.", Then = new[] { new Line(M, s.afterLevel != Steps.SognoFogli && s.afterLevel.Length > 0 ? "Allora resta così. Adesso svegliati, prima che si scucia." : s.threads.Count >= 3 ? "Allora resta così. Il capo del paese sta sognando te, stanotte. Prima però guarda una cosa." : "Allora resta così. Prima di svegliarti, però, guarda una cosa.") } },
                new Choice { Text = "Scegli di nuovo.", Then = new[] { new Line(F, "Piano, che mi ero appena abituato.") } })
        });

        // ---------------------------------------------------------------- la quinta notte

        /// <summary>Il sogno del livello 5. Se arriva la notte del primo ordine, ne è il seguito.</summary>
        public static List<Line> FifthNight(PhaseOneState s) => Dialogues.Chain(s, s.Has(Relic.Ordered)
            ? new[] { new Line(M, "Un’altra cosa, piccolo mio. Non ti mando in giro a mani vuote."), new Line(F, "Le mani le ho piene di lei.") }
            : new[]
            {
                new Line(Tale, "Fosco sogna le sue mani posate su un tavolo. Lui è dall’altra parte della stanza."), new Line(F, "Stanno bene anche senza di me."),
                new Line(M, "Per questo, caro, stanotte lavoro su di loro.")
            }, Fifth);

        /// <summary>Cosa riceve al livello 5.</summary>
        private static readonly Line[] Fifth =
        {
            new Line(Tale, "Al livello 5 la Deflagrazione diventa doppia: due colpi con una sola azione, anche su due nemici diversi."),
            new Line(Tale, "In più Fosco conosce una quarta magia, e si aprono le più forti. Le altre, se vuoi, le cambi. Le cariche adesso sono 4."),
            new Line(M, "Ti serviranno tutti e due i polsi, tesoro. Dammeli.")
        };

        public static List<Line> AfterFifth(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            s.Has(Tried) ? s.Has(Won) ? new Line(Tale, "Gorrok, nel sogno, saluta con l’ascia e torna al suo turno.") : new Line(Tale, "Gorrok, nel sogno, gli chiede la parola d’ordine. Fosco non la sa nemmeno qui.")
                : new Line(Tale, "Due luci viola gli girano intorno ai polsi, una per mano. Non vanno mai a tempo."),
            new Line(F, s.Has(Tried) ? s.Has(Won) ? "Due alla volta. Non so più da che parte guardare quando vinco." : "Ho due colpi, e li ho sbagliati tutti e due. È un progresso." : "Sono in due. Le mani, intendo. Adesso me ne accorgo."),
            new Line(M, s.Has(Relic.Ordered) ? "Allora, piccolo mio? Pronto per Gormash?" : "Allora, piccolo mio? Te li lascio addosso?",
                new Choice { Text = "Tieni questi poteri e sveglialo.", Then = new[] { new Line(M, s.Has(Relic.Ordered) ? "In piedi. Abbiamo una casa da arredare." : "In piedi. E tieni le mani dove le vedo.") } },
                new Choice { Text = "Scegli di nuovo.", Then = new[] { new Line(F, "Di nuovo? Mi sento una bozza.") } },
                new Choice { Text = Relic.Met(s) ? "Provali contro Gorrok, in sogno." : "Provali contro il vecchio padrone della rovina, in sogno.", Then = new[] { new Line(F, Relic.Met(s) ? "Ma l’abbiamo già... va bene. Buonasera, di nuovo." : "La rovina aveva un padrone? E dov’era, quando mi sono svegliato?") } })
        });

        /// <summary>Ha già provato in sogno i poteri del livello 5.</summary>
        public const string Tried = "prova-gorrok";

        /// <summary>Dove finisce la sua strada finora, per il riassunto.</summary>
        public static string Path(PhaseOneState s) => Spells.BranchOf(s.branch)?.Name ?? "Nessuna, ancora";

        /// <summary>I poteri di Fosco in una riga, per il riassunto.</summary>
        public static string Known(PhaseOneState s) => s.spells.Count == 0 ? "Deflagrazione" : string.Join(", ", s.spells.Select(i => Spells.Find(i)?.Name ?? i));
    }
}
