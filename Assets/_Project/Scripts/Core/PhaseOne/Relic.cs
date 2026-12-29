using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// La missione del capo: con tre fili in mano alla patrona il capo di Gormash chiama Fosco e gli chiede la reliquia, che sta nella rovina da cui
    /// è partito. È della Tessitrice, il capo la vuole per sé, e a lavoro finito prova a togliere di mezzo chi gliel'ha portata. Alla fine arriva il
    /// primo ordine: piantarla in casa sua. Un ordine si esegue sempre; se Fosco non vuole costa di più, e lascia un segno.
    /// </summary>
    public static class Relic
    {
        /// <summary>Come si chiama tra i fogli della bacheca (<see cref="PhaseOneState.errand"/>), e i fili che servono perché il foglio compaia.</summary>
        public const string Name = "capo";
        public const int Threads = 3, Reward = 5;
        /// <summary>L'esperienza di chi la porta a termine.</summary>
        public const int Xp = 700;

        /// <summary>Le scelte: cosa ha chiesto al capo, cosa ha fatto con lo zaino, come sono usciti dalla casa.</summary>
        public const string Suspect = "reliquia-sospetto", Advance = "reliquia-anticipo", Haste = "reliquia-subito";
        public const string OpenedBag = "zaino-aperto", ClosedBag = "zaino-chiuso", GiftedBag = "zaino-regalato";
        public const string Calm = "scorta-calma", ScaredChief = "capo-spaventato", Signal = "scorta-segnale";
        public const string LostCrypt = "reliquia-persa", LostEscort = "scorta-persa", OneOfHers = "uno-dei-suoi", Finished = "reliquia-finita";
        private const string SaidGive = "reliquia-detto-dai", SaidThread = "reliquia-detto-filo", SaidSwap = "reliquia-detto-tieni", SaidOwn = "reliquia-voto-suo";
        private const string EndedGive = "reliquia-data", EndedThread = "reliquia-annodata", EndedSwap = "reliquia-tenuta";
        /// <summary>L'ordine è partito, e com'è stato preso.</summary>
        public const string Ordered = "ordine-reliquia";
        private const string Willing = "ordine-voluto", Unsure = "ordine-a-meta", Unwilling = "ordine-forzato", Waited = "ordine-rimandato";

        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, C = "capo", G = "guardia", Tale = "";

        public enum Ending
        {
            /// <summary>Gliela danno e basta.</summary>
            Give,
            /// <summary>Gliela danno, con un filo della patrona annodato intorno.</summary>
            Thread,
            /// <summary>Gliene danno una finta: quella vera resta nello zaino.</summary>
            Swap
        }

        /// <summary>Ottavia ha già visto Fosco tornare dalla morte.</summary>
        private static bool SeenDying(PhaseOneState s) => !s.roadWon || new[] { Dagna.Lost, Beast.Lost }.Concat(Errands.All.Select(e => e.Lost)).Concat(s.quests.Select(q => Story.Of(q).Lost)).Any(l => s.Has(l) && !Plea.Spared(s, l));

        // ---------------------------------------------------------------- dal capo

        public static List<Line> AtTheChief(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "La casa del capo è piena di sacchi di radici. Al centro della stanza non c’è niente, come se quel posto fosse prenotato."),
            new Line(C, "Il mugnaio. Il bracconiere. La bacheca. In pochi giorni mezza Gormash vi deve qualcosa. Io conto tutto."),
            new Line(O, "Allora conti anche quanto ci paga."),
            new Line(C, "Duecento monete. La casa accanto al pozzo. E il mio nome sulla vostra porta: qui nessuno vi tocca più."),
            new Line(F, "Per una cifra così, di solito, si muore."),
            new Line(C, "A nord c’è una rovina, i Resti di Gorrok. Sotto c’è una cripta, e nella cripta una pietra grande così. Liscia, tiepida."),
            new Line(Tale, "Fosco guarda le sue scarpe. Hanno ancora la polvere di quella cripta."),
            new Line(N, "A cosa le serve una pietra?"),
            new Line(C, "A dormire. Chi la tiene in casa non sogna più. Io sogno la stessa cosa da undici anni."),
            new Line(F, "Ci sono guardie? Mi dica che non ci sono guardie."),
            new Line(C, "C’erano. Sono morte secoli fa. Purtroppo prendono il lavoro sul serio.",
                new Choice
                {
                    Text = "«Digli di sì, caro. Subito. Quella pietra la conosco.»", Kind = "Sussurro", Devotion = 1, Fact = Haste, Note = "Hai fatto accettare a Fosco la missione del capo senza domande",
                    Then = new[] { new Line(F, "Ci andiamo noi. Conosco la strada. Cioè, conosco uno che la conosce."), new Line(C, "Bene. Non toccatela a mani nude. E non ascoltatela.") }
                },
                new Choice
                {
                    Text = "«Chiedigli perché non ci va lui.»", Kind = "Sussurro", Fact = Suspect, Note = "Gli hai fatto chiedere perché il capo non va da solo",
                    Then = new[]
                    {
                        new Line(F, "Perché non ci va lei? È grosso. Ha anche un trono."), new Line(C, "Ci sono andato. Eravamo in nove. Al ritorno contavo solo fino a uno."),
                        new Line(O, "E adesso manda noi. Fosco, da oggi la spada la tengo slegata.")
                    }
                },
                new Choice
                {
                    Text = "«Fatti dare qualcosa adesso. Chi paga dopo non paga.»", Kind = "Sussurro", Bond = 1, Fact = Advance, Note = "Gli hai fatto chiedere un anticipo al capo",
                    Then = new[]
                    {
                        new Line(F, "Vorremmo un anticipo. In cose da bere. Quelle rosse."), new Line(Tale, "Il capo fa segno a una guardia, che posa sul tavolo una pozione buona. Guarda Fosco come si guarda un conto che non torna."),
                        new Line(O, "Una domanda sensata. Vedi che a volte ci pensi?")
                    }
                })
        });

        /// <summary>Usciti dalla casa del capo.</summary>
        public static void Leave(PhaseOneState s)
        {
            if (s.Has(Advance)) s.Give(Items.Potion);
        }

        // ---------------------------------------------------------------- di nuovo nella cripta

        public static List<Line> Crypt(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "Il bozzolo è ancora lì, aperto. Dentro è rimasta la forma di un uomo magro."),
                new Line(N, "Qualcuno è uscito da qui."),
            };
            if (SeenDying(s)) l.AddRange(new[] { new Line(O, "È qui che torni, quando ti disfi?"), new Line(F, "Sì. Il letto è duro, ma non ti sveglia nessuno.") });
            else l.AddRange(new[] { new Line(O, "Uno magro. Con i piedi piatti. Fosco, non hai niente da dirci?"), new Line(F, "Che era umido, e che non mi piace tornare nei posti.") });
            l.AddRange(new[]
            {
                new Line(Tale, "In un angolo c’è uno zaino. Sulla cinghia qualcuno ha cucito un nome: Fosco."),
                new Line(O, "È il tuo."),
                new Line(F, "Non l’ho mai visto. Però quella cucitura è di mia madre.",
                    new Choice
                    {
                        Text = "«Aprilo, tesoro. Non mordo mica io.»", Kind = "Sincera", Devotion = -1, Bond = 1, Fact = OpenedBag, Note = "Gli hai lasciato aprire lo zaino nella cripta",
                        Then = new[]
                        {
                            new Line(Tale, "Dentro c’è del pane diventato sasso, una coperta, e un paio di stivali. Sono identici ai suoi, ma molto più consumati."),
                            new Line(N, "Questo pane avrà vent’anni."), new Line(F, "Io ne ho ventinove. Mi ero appoggiato solo un attimo."), new Line(O, "Quanto è durato, quell’attimo?")
                        }
                    },
                    new Choice
                    {
                        Text = "«Te lo tenevo da parte io. Prendilo e non pensarci.»", Kind = "Menti", Cost = 2, Devotion = 2, Fact = GiftedBag, Note = "Gli hai detto che lo zaino glielo tenevi da parte tu",
                        Then = new[] { new Line(F, "Ah. Allora va bene. È un regalo."), new Line(O, "Di chi?"), new Line(F, "Di una persona ordinata."), new Line(Tale, "Se lo mette in spalla senza aprirlo. Le cinghie sono già della sua misura.") }
                    },
                    new Choice
                    {
                        Text = "«Lascialo lì. È di uno che non c’è più.»", Kind = "Sussurro", Devotion = -1, Fact = ClosedBag, Note = "Gli hai detto che lo zaino era di uno che non c’è più",
                        Then = new[] { new Line(F, "Non è mio. È di un altro Fosco. Ce ne saranno tanti."), new Line(N, "Dico una preghiera per lui."), new Line(F, "Falla corta. Mi viene freddo.") }
                    })
            });
            return Dialogues.Chain(s, l.ToArray(), new[]
            {
                new Line(Tale, "Nel buio qualcosa si alza con molta calma, un osso alla volta. Poi se ne alzano altri."),
                new Line(Cast.Gorrok, "Chi va là. Parola d’ordine."),
                new Line(F, "Buonasera?"),
                new Line(Cast.Gorrok, "Era quella, una volta. L’abbiamo cambiata.")
            });
        }

        // ---------------------------------------------------------------- la reliquia

        public static List<Line> Found(PhaseOneState s)
        {
            var l = new List<Line>
            {
                s.Has(LostCrypt)
                    ? new Line(Tale, "Fosco si è rifatto nel bozzolo, a tre passi da dove era caduto. Per una volta è tornato in tempo per vedere Ottavia finire l’ultimo.")
                    : new Line(Tale, "Le ossa tornano a essere ossa. Gorrok appoggia l’ascia al muro, con ordine, prima di cadere."),
                new Line(Tale, "Sotto il bozzolo, dove dormiva Fosco, c’è una pietra liscia e tiepida. Ci è stato sdraiato sopra tutto il tempo."),
                new Line(F, "Ecco perché mi faceva male la schiena."),
                new Line(N, "Sentite? Batte."),
                new Line(O, "È una pietra."),
                new Line(N, "È una pietra che batte. Non la darei a nessuno. Tanto meno a uno che non dorme."),
                new Line(O, "Io ho dato la parola. Duecento monete sono duecento monete. Fosco?",
                    new Choice { Text = "«Che cosa ne faresti tu, piccolo mio?»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = "Hai lasciato decidere a Fosco cosa fare della reliquia", Then = Vote(s) },
                    new Choice { Text = "«Portagliela, caro. La vuole tanto. Accontentiamolo.»", Kind = "Con dolcezza", Fact = SaidGive, Note = "Gli hai detto di dare la reliquia al capo", Then = Vote(s) },
                    new Choice { Text = "«Tienila tu. A lui basta un sasso qualunque.»", Kind = "Con dolcezza", Fact = SaidSwap, Note = "Gli hai detto di dare al capo un sasso qualunque", Then = Vote(s) },
                    new Choice { Text = "«Portagliela. Ma prima fammici annodare un filo.»", Kind = "Spaventa", Cost = 1, Devotion = -1, Fact = SaidThread, Note = "Hai annodato un tuo filo alla reliquia", Then = Vote(s) })
            };
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>Ha già incontrato Gorrok nella cripta.</summary>
        public static bool Met(PhaseOneState s) => Settled(s) || s.Has(Finished);
        private static bool Settled(PhaseOneState s) => s.Has(EndedGive) || s.Has(EndedThread) || s.Has(EndedSwap);
        public static Ending Result(PhaseOneState s) => s.Has(EndedSwap) ? Ending.Swap : s.Has(EndedThread) ? Ending.Thread : Ending.Give;

        /// <summary>La pietra è nell'inventario di Fosco dalla cripta fino a casa del capo; se al capo ha dato un sasso qualunque, gli resta finché non la posa nella culla.</summary>
        public static IEnumerable<string> Carried(PhaseOneState s)
        {
            if (Settled(s) && !s.Has(Conquest.Planted) && (!s.Has(Finished) || Result(s) == Ending.Swap)) yield return "pietra-tiepida";
        }

        /// <summary>Il giocatore ha parlato: qui si decide una volta sola. Ottavia vuole consegnarla, Nello no: passa quello che dice Fosco.</summary>
        public static void Settle(PhaseOneState s)
        {
            if (Settled(s)) return;
            var end = Ending.Give;
            if (s.Has(SaidThread)) end = Ending.Thread;
            else if (s.Has(SaidSwap) && s.devotion >= -1) end = Ending.Swap;
            // Da solo se la tiene, se si fida di te: è tiepida, e ci ha dormito bene. Se non ti dà più retta fa il contrario.
            else if (s.Has(SaidOwn) && s.devotion >= 3 || s.Has(SaidGive) && s.devotion < -1) end = Ending.Swap;
            s.Remember(end == Ending.Swap ? EndedSwap : end == Ending.Thread ? EndedThread : EndedGive);
            s.bond += end == Ending.Give ? 1 : end == Ending.Swap ? -1 : 0;
            s.nello += end == Ending.Give ? -1 : end == Ending.Swap ? 1 : 0;
        }

        private static Line[] Vote(PhaseOneState s)
        {
            if (!Settled(s)) return new Line[0];
            switch (Result(s))
            {
                case Ending.Thread:
                    return new[]
                    {
                        new Line(Tale, "Le mani di Fosco si muovono da sole e fanno un nodo piccolissimo. Il filo entra nella pietra come in un ditale."), new Line(N, "Che cosa le hai fatto?"),
                        new Line(F, "Un fiocco. È un regalo, no?"), new Line(O, "Va bene. Portiamogliela, prima che le faccia anche il biglietto.")
                    };
                case Ending.Swap:
                    return new[]
                    {
                        new Line(F, s.Has(SaidGive) ? "C’è chi vorrebbe che gliela dessi. Proprio per questo la tengo io." : s.Has(SaidSwap) ? "Gliene portiamo un’altra. Ne ho vista una uguale vicino alla porta. Uguale da lontano." : "Io la terrei. È tiepida. Le cose tiepide non sono mai cattive."),
                        new Line(O, "Stai imbrogliando uno con le guardie."), new Line(N, "Si chiama prudenza."), new Line(O, "Si chiama truffa. Ma sei due a uno, quindi si chiama truffa di gruppo.")
                    };
                default:
                    return new[]
                    {
                        new Line(F, s.Has(SaidSwap) ? "C’è chi mi dice di imbrogliare. Io quando imbroglio sudo. Gliela diamo." : "Gliela diamo. Non voglio tenere in casa una cosa che batte. Ne ho già una."), new Line(N, "Quale?"),
                        new Line(F, "Il cuore. Credo."), new Line(O, "Due a uno. Si torna a Gormash.")
                    };
            }
        }

        // ---------------------------------------------------------------- il tradimento

        public static List<Line> Betrayal(PhaseOneState s)
        {
            var swap = Result(s) == Ending.Swap;
            var l = new List<Line> { new Line(Tale, "Il capo li aspetta in piedi. Sul tavolo non ci sono duecento monete. Ci sono due guardie.") };
            if (swap)
                l.AddRange(new[]
                {
                    new Line(Tale, "Prende la pietra con due mani e la tiene contro l’orecchio. A lungo."), new Line(C, "È fredda."), new Line(F, "È stato un viaggio fresco."),
                    new Line(C, "Quella vera è tiepida. E non sta mai zitta.")
                });
            else
                l.AddRange(new[]
                {
                    new Line(Tale, "Posa la pietra al centro della stanza, nel posto vuoto. Ci sta giusta, come se il pavimento la aspettasse."), new Line(C, "Undici anni. Stanotte dormo."),
                    new Line(O, "Le monete. La casa. Il nome sulla porta."), new Line(C, "Certo. La casa.")
                });
            l.AddRange(new[]
            {
                new Line(Tale, "Poi guarda Fosco. Anzi, guarda un punto sopra Fosco. Proprio dove sei tu."),
                new Line(C, "Siete arrivati in tre, e io ne conto quattro. Lei entra dove entri tu, ragazzo. Perciò tu non puoi restare."),
                new Line(O, "Avevamo un accordo."),
                new Line(C, "Con voi tre. Con lei no. Portateli fuori, sulla strada. Qui ho appena pulito.",
                    new Choice
                    {
                        Text = "«Sorridi e cammina, tesoro. Fuori c’è più spazio.»", Kind = "Con dolcezza", Devotion = 1, Fact = Calm, Note = "Hai fatto uscire Fosco dalla casa del capo con calma",
                        Then = new[] { new Line(F, "Prego, dopo di voi. No? Allora dopo di me."), new Line(Tale, "Le guardie si rilassano. Uno che ringrazia non ha mai dato problemi a nessuno.") }
                    },
                    new Choice
                    {
                        Text = "«Alza la testa. Fagli vedere chi c’è dietro di te.»", Kind = "Spaventa", Cost = 1, Devotion = -1, Fact = ScaredChief, Note = "Ti sei fatta vedere dal capo di Gormash",
                        Then = new[]
                        {
                            new Line(Tale, "Per un respiro la faccia di Fosco ha otto occhi. Il capo rovescia un sacco di radici e ci si mette dietro."), new Line(C, "Tu resta con me! Con loro bastano gli altri!"),
                            new Line(F, "Che cosa ha visto? Ho qualcosa sui denti?")
                        }
                    },
                    new Choice
                    {
                        Text = "«Fa’ quello che ti dice lei. Quella con la spada.»", Kind = "Sussurro", Bond = 1, Fact = Signal, Note = "Hai lasciato guidare Ottavia fuori da Gormash",
                        Then = new[] { new Line(O, "Camminate. Quando mi gratto il naso, ognuno prende il suo."), new Line(F, "E se ti prude davvero?"), new Line(O, "Allora è sfortuna per qualcuno.") }
                    })
            });
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>Sulla strada, fuori dal paese.</summary>
        public static Line[] Before(PhaseOneState s) => new[]
        {
            new Line(Tale, "Fuori dalla porta, dove dal paese non si vede più, le guardie si fermano."), new Line(G, "Qui va bene. Niente di personale."),
            new Line(N, "Potreste dire che siamo scappati."), new Line(G, "Lui conta. Conta sempre."),
            s.Has(Signal) ? new Line(Tale, "Ottavia si gratta il naso.") : s.Has(Suspect) ? new Line(O, "Lo sapevo dal primo giorno. Fosco, dietro di me.") : new Line(F, "Io volevo solo la casa. Aveva anche il pozzo.")
        };

        // ---------------------------------------------------------------- il fuoco

        public static List<Line> Camp(PhaseOneState s)
        {
            var l = new List<Line>
            {
                Plea.Spared(s, LostEscort)
                    ? new Line(Tale, "Le guardie hanno raccontato di averli uccisi tutti e tre. Poi si sono girate per contare i corpi, e non c’erano. Questo non l’hanno raccontato.")
                    : s.Has(LostEscort)
                    ? new Line(Tale, "Le guardie hanno raccontato di averne ucciso uno. Due giorni dopo quell’uno è seduto al fuoco, e chiede se è rimasta della zuppa.")
                    : new Line(Tale, "Le guardie corrono verso il paese senza lance. Racconteranno che sono morti tutti: è più dignitoso."),
                new Line(O, "Ventidue contratti. Mi hanno pagata male, tardi, una volta in rape. Mai con due guardie.")
            };
            if (Result(s) == Ending.Swap) l.Add(new Line(O, "E va bene, avevi ragione tu. La pietra ce l’abbiamo noi. Non farlo diventare un’abitudine."));
            l.AddRange(new[]
            {
                new Line(N, "Aveva paura. Non di noi."),
                new Line(O, s.Has(OneOfHers) ? "Ha provato ad ammazzare uno dei miei. Io a Gormash ci torno, e non per le monete." : "Mi deve duecento monete e una casa. Io a Gormash ci torno."),
                new Line(N, "La gente del paese non c’entra. Se ci torniamo, ci torniamo per lui solo."),
                new Line(F, "Ha detto che ne conta quattro. Io mi sono contato intorno tutta la sera.",
                    new Choice
                    {
                        Text = "«Voleva uccidere me, caro. Tu eri solo in mezzo.»", Kind = "Sincera", Devotion = -1, Bond = 1, Note = "Gli hai detto che il capo voleva uccidere te",
                        Then = new[] { new Line(F, "In mezzo. Io sono sempre in mezzo."), new Line(O, "Parli da solo?"), new Line(F, "Magari."), new Line(O, "Vieni qui, che vicino al fuoco c’è posto.") }
                    },
                    new Choice
                    {
                        Text = "«Ti invidia. A lui non parlo più da anni.»", Kind = "Loda", Devotion = 1, Note = "Gli hai detto che il capo lo invidia",
                        Then = new[] { new Line(F, "Allora la donna che sogna..."), new Line(M, "Le persone cambiano, tesoro. Io ho trovato di meglio."), new Line(Tale, "Fosco sorride al fuoco. Nello se ne accorge, e non dice niente.") }
                    },
                    new Choice
                    {
                        Text = "Non rispondere. Guardalo contare.", Kind = "Silenzio", Then = new[] { new Line(F, "Uno, due, tre."), new Line(Tale, "Si ferma. Aspetta. Poi si tira la coperta fin sopra la testa.") }
                    })
            });
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>La missione è finita: il Potere e l'esperienza.</summary>
        public static void Finish(PhaseOneState s)
        {
            if (s.Has(Finished)) return;
            s.Remember(Finished);
            s.power += Reward;
            s.Learn(Xp);
        }

        // ---------------------------------------------------------------- l'ordine

        /// <summary>Quanto Potere costa l'ordine: chi è devoto lo fa quasi da solo, chi è obbligato va spinto.</summary>
        public static int Price(PhaseOneState s) => s.Has(Willing) ? 4 : s.Has(Unsure) ? 6 : s.Has(Unwilling) ? 8 : PriceNow(s);

        /// <summary>Quanto costerebbe un ordine dato adesso; e se adesso ubbidirebbe controvoglia.</summary>
        internal static int PriceNow(PhaseOneState s) => s.devotion >= 4 ? 4 : Unwillingly(s) ? 8 : 6;
        internal static bool Unwillingly(PhaseOneState s) => s.devotion <= -2;

        /// <summary>L'ordine è partito: chi non voleva ne porta il segno.</summary>
        internal static void Obey(PhaseOneState s)
        {
            if (!s.Has(Ordered) || s.Has(Willing) || s.Has(Unsure) || s.Has(Unwilling)) return;
            var price = Price(s);
            s.Remember(price == 4 ? Willing : price == 6 ? Unsure : Unwilling);
            if (price != 8) return;
            Mark(s);
            s.notes.Add("Ha obbedito controvoglia: due dita gli sono rimaste nere");
        }

        /// <summary>Un ordine eseguito controvoglia: resta un segno su di lui, e qualcosa si guasta con gli altri e con te.</summary>
        internal static void Mark(PhaseOneState s)
        {
            s.corruption++;
            s.bond--;
            s.nello--;
            s.devotion = System.Math.Max(-10, s.devotion - 1);
        }

        /// <summary>Quanto torna alla patrona ogni notte che decide di aspettare. Così l'ordine, prima o poi, si può sempre dare.</summary>
        public const int Patience = 2;

        public static List<Line> FifthNight(PhaseOneState s)
        {
            var swap = Result(s) == Ending.Swap;
            var opening = s.Has(Waited)
                ? new[] { new Line(Tale, "Un’altra notte. La pietra batte ancora, e nel sogno si sente più vicina."), new Line(F, "Sono di nuovo qui. Si vede che non avevamo finito.") }
                : new[]
                {
                    new Line(Tale, swap ? "Fosco sogna di dormire con la testa sulla pietra. È la prima notte, da quando si è svegliato, in cui sta comodo." : "Fosco sogna la casa del capo. Al centro della stanza la pietra batte, e il capo dorme lì accanto, seduto, con gli occhi aperti."),
                    new Line(F, "Che cos’è, quella cosa?"), new Line(M, "È mia, piccolo mio. E non è una pietra."), new Line(F, "Un uovo?"),
                    new Line(M, "Una culla. La prima. Tu ci hai dormito sopra e le hai tenuto caldo. Bravo."), new Line(F, "Io credevo di essere quello che dormiva."),
                    new Line(M, swap ? "Il capo la voleva per farmi stare zitta. Che idea. Ci sentirà benissimo, invece, quando sarà in casa sua." : "Il capo crede di avermela rubata. L’ha messa esattamente dove la volevo io. Gli uomini in gamba fanno metà del lavoro da soli.")
                };
            var price = Price(s);
            return Dialogues.Chain(s, opening, new[]
            {
                new Line(M, "Finora ti ho dato consigli, e tu potevi non ascoltarmi. Questo è un ordine. Gli ordini si fanno.",
                    new Choice
                    {
                        Text = swap ? "«Pianta la culla in casa del capo. E poi falla schiudere.»" : "«Torna in casa del capo, e falla schiudere.»", Kind = "Ordine", Cost = price, Fact = Ordered, Note = "Gli hai dato il primo ordine: la culla in casa del capo",
                        Then = Answer(price)
                    },
                    new Choice
                    {
                        Text = "«Non stanotte. Dormi.»", Kind = "Aspetta", Fact = Waited,
                        Then = new[] { new Line(F, "Grazie. Lo dico piano, così non cambia idea.") }
                    })
            });
        }

        private static Line[] Answer(int price)
        {
            switch (price)
            {
                case 4: return new[] { new Line(F, "Va bene. Lo avrei fatto anche per niente."), new Line(M, "Lo so, tesoro. Per questo ti pago in complimenti."), new Line(F, "Però al paese non succede niente di brutto, vero?"), new Line(M, "Dormiranno benissimo.") };
                case 6: return new[] { new Line(F, "Non mi è sembrata una domanda."), new Line(M, "Perché non lo era."), new Line(F, "Lo faccio. Ma lo faccio anche perché quello voleva uccidermi. Metà e metà."), new Line(M, "Mi basta la metà che cammina.") };
                default:
                    return new[]
                    {
                        new Line(F, "No."), new Line(Tale, "La tela si tende. Fosco tira dall’altra parte, con tutte e due le mani, finché le mani smettono di essere d’accordo con lui."),
                        new Line(F, "No... sì. Va bene. Sì."), new Line(Tale, "Due dita gli restano nere fino alla nocca. Al risveglio dirà che è stato il freddo. Ottavia non gli crederà.")
                    };
            }
        }

        // ---------------------------------------------------------------- riassunti

        /// <summary>Il foglio del capo, sulla bacheca e nel diario.</summary>
        public const string Title = "La reliquia del capo", Sheet = "Il capo del paese vuole vederli. Tutti e tre, e presto.";

        public static string Task(PhaseOneState s) => s.step == Steps.DalCapo ? Sheet
            : s.Has(EndedSwap) ? "Il capo aspetta la pietra. Ne avrà una."
            : Settled(s) ? "La reliquia è nello zaino di Fosco. Il capo la aspetta a Gormash."
            : "Il capo vuole una pietra tiepida. Sta nei Resti di Gorrok, dove Fosco si è svegliato.";

        public static string Outcome(PhaseOneState s) => (Result(s) switch
        {
            Ending.Swap => "Il capo di Gormash veglia su un sasso qualunque. La reliquia vera dorme nello zaino di Fosco.",
            Ending.Thread => "La reliquia è in casa del capo, con un tuo filo annodato intorno. Lui ha ricominciato a sognare.",
            _ => "La reliquia è in casa del capo, proprio dove la volevi tu. Lui crede di averti chiusa fuori."
        }) + (s.Has(ScaredChief) ? " Da quella sera dorme con la schiena contro il muro." : "");

        /// <summary>I segni che gli ordini gli hanno lasciato addosso.</summary>
        public static string Marks(PhaseOneState s) => s.corruption switch { 0 => "Nessuno", 1 => "Due dita nere", 2 => "Una mano nera", 3 => "Un braccio nero fino al gomito", _ => "Un braccio nero fino alla spalla" };
    }

    /// <summary>Gli scontri della missione del capo: le guardie morte nella cripta e quelle vive sulla strada.</summary>
    public static class RelicFight
    {
        public static readonly Spot FoscoAt = new Spot(-3.6f, 1), OttaviaAt = new Spot(-1.4f, 2), NelloAt = new Spot(-3.2f, 2.8f);
        public static readonly Spot GorrokAt = new Spot(7.4f, 1.2f);
        private static readonly Spot[] BonesAt = { new Spot(5.4f, 0.4f), new Spot(5.6f, 3.4f), new Spot(7.8f, -2.6f) };

        public static List<Fighter> Dead(PhaseOneState s, bool dreamed = false)
        {
            var hp = dreamed ? 32 : 21;
            // Da sveglio ne richiama uno solo: è pur sempre il primo che incontrano.
            var gorrok = PhaseOneState.Put(Bestiary.Gorrok(dreamed ? 66 : 38), GorrokAt);
            if (!dreamed) gorrok.calls = 1;
            var archer = PhaseOneState.Put(Bestiary.Skeleton("ossa3", dreamed ? "Arciere sognato" : "Arciere d’ossa", hp - 4, "scheletro-arciere"), BonesAt[2]);
            archer.archer = true;
            archer.weapon = "il coltello";
            return new List<Fighter>
            {
                gorrok, PhaseOneState.Put(Bestiary.Skeleton("ossa1", dreamed ? "Guardia sognata" : "Guardia d’ossa", hp), BonesAt[0]),
                PhaseOneState.Put(Bestiary.Skeleton("ossa2", dreamed ? "Guardia sognata storta" : "Guardia d’ossa storta", hp), BonesAt[1]), archer
            };
        }

        /// <summary>Chi li porta fuori dal paese. Con il capo spaventato una guardia resta con lui; se nessuno si aspetta niente, sono meno pronte.</summary>
        public static List<Fighter> Escort(PhaseOneState s)
        {
            var hp = s.Has(Relic.Calm) || s.Has(Relic.Signal) ? 34 : 39;
            if (s.Has(Relic.Suspect)) hp -= 3;
            var all = new List<Fighter> { PhaseOneState.Put(Bestiary.Guard("guardia1", "Guardia", hp), RoadFight.GoblinAt), PhaseOneState.Put(Bestiary.Guard("guardia2", "Guardia anziana", hp, "guardia-2"), RoadFight.OtherGoblinAt) };
            if (s.Has(Relic.ScaredChief))
                foreach (var f in all) f.hp = f.maxHp += 8;
            else all.Add(PhaseOneState.Put(Bestiary.Archer("guardia3", "Balestriera del capo", hp - 8, "guardia-balestriera"), new Spot(8, 0.4f)));
            return all;
        }

        public static List<Fighter> Fighters(PhaseOneState s, List<Fighter> foes)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), FoscoAt), PhaseOneState.Put(s.Ottavia(), OttaviaAt), PhaseOneState.Put(s.Nello(), NelloAt) };
            all.AddRange(foes);
            return all;
        }
    }
}
