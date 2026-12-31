using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// L'ultimo pezzo del racconto: prendere Gormash. O tre scontri di fila (la porta, la piazza, la casa del capo), resi più facili dai fili
    /// guadagnati in paese, o, con tutti e cinque i fili, una notte in cui non si accorge di niente nessuno. Il capo non muore: resta al suo posto,
    /// ed è questo il bello. Se va male non è finita: si spezza un filo, e si riparte dallo scontro perso.
    /// </summary>
    public static class Conquest
    {
        public const int AllThreads = 5;
        /// <summary>Quanto costa mandarli a ricucire un filo spezzato, e quanto torna quando il paese è preso.</summary>
        public const int Mend = 2, Reward = 5;
        /// <summary>Potere in più se il paese ha visto tutto.</summary>
        public const int Feared = 3;

        /// <summary>Quando si entra, e come.</summary>
        public const string ByNight = "conquista-notte", AtDinner = "conquista-cena", ByDay = "conquista-giorno", Secret = "conquista-segreto";
        /// <summary>Ottavia non lo sopporta più: aspetta fuori.</summary>
        public const string Alone = "conquista-senza-ottavia";
        public const string GateWon = "porta-presa", SquareWon = "piazza-presa", HallWon = "capo-battuto", Failed = "conquista-fallita";
        /// <summary>Ci hanno già perso una volta: niente discorsi, si ricomincia.</summary>
        private const string SquareSeen = "piazza-vista", HallSeen = "salone-visto";
        public const string Blackmail = "capo-ricattato", Shown = "capo-la-vede", Honest = "capo-verita";
        public const string Planted = "culla-piantata", Finished = "gormash-presa";
        private const string Began = "conquista-pronta", ToldLie = "culla-bugia", ToldTruth = "culla-verita", ToldNothing = "culla-silenzio", MendIt = "filo-ricucire";

        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, C = "capo", G = "guardia", Tale = "";

        // ---------------------------------------------------------------- i fili

        /// <summary>Il filo c'è, e non si è spezzato in un assalto andato male.</summary>
        public static bool Holds(PhaseOneState s, string thread) => s.threads.Contains(thread) && !s.broken.Contains(thread);
        public static int Held(PhaseOneState s) => s.threads.Count(t => !s.broken.Contains(t));

        /// <summary>Cosa cambia ogni filo, a parole: serve al consiglio e al diario.</summary>
        public static string Effect(string thread) => thread switch
        {
            ErrandShrineId => "Il disertore conosce un buco nella palizzata: la porta si salta.",
            ErrandBoyId => "Il fabbro ha limato le armi delle guardie: al primo colpo buono si spezzano.",
            ErrandCartId => "La carovaniera ha portato via metà delle guardie a scortare un carro vuoto: al capo non arrivano rinforzi.",
            Dagna.MillThread => "Il mugnaio ha finito la farina proprio questa settimana: le guardie hanno fame, e si vede.",
            _ => "Il bracconiere sa una cosa del capo, e l’ha raccontata a Fosco."
        };

        private const string ErrandShrineId = ShrineLights.Name, ErrandBoyId = MissingBoy.Name, ErrandCartId = StolenCart.Name;
        public static bool Hole(PhaseOneState s) => Holds(s, ErrandShrineId);
        public static bool Filed(PhaseOneState s) => Holds(s, ErrandBoyId);
        public static bool Escorting(PhaseOneState s) => Holds(s, ErrandCartId);
        public static bool Hungry(PhaseOneState s) => Holds(s, Dagna.MillThread);
        private static bool Gossip(PhaseOneState s) => Holds(s, Beast.PoacherThread);

        // ---------------------------------------------------------------- il percorso

        /// <summary>La mattina dell'assalto. Si decide qui chi viene, perché al consiglio il legame può ancora cambiare.</summary>
        public static void Begin(PhaseOneState s)
        {
            if (!s.Has(Began) && s.bond <= -3 && !s.Has(Relic.OneOfHers)) s.Remember(Alone);
            s.Remember(Began);
            s.GoTo(Steps.Consiglio);
        }

        /// <summary>La prossima cosa da fare: con il disertore la porta si salta, e quello che è già stato vinto resta vinto.</summary>
        public static string Next(PhaseOneState s) =>
            s.Has(Secret) ? Steps.DiNascosto : s.Has(HallWon) ? Steps.Culla : s.Has(SquareWon) ? Steps.Salone : s.Has(GateWon) || Hole(s) ? Steps.Piazza : Steps.Ingresso;

        /// <summary>A che ora arrivano davanti alla porta.</summary>
        public static float StartHour(PhaseOneState s) => s.Has(ByNight) || s.Has(Secret) ? 22 : s.Has(AtDinner) ? 19 : 11;

        /// <summary>Uno dei tre scontri è finito.</summary>
        internal static void Close(PhaseOneState s, bool won)
        {
            var gate = s.step == Steps.ScontroIngresso;
            var square = s.step == Steps.ScontroPiazza;
            if (won)
            {
                s.Remember(gate ? GateWon : square ? SquareWon : HallWon);
                s.notes.Add(gate ? "Hanno preso la porta di Gormash" : square ? "Hanno preso la piazza di Gormash" : "Hanno battuto il capo di Gormash, e lo hanno lasciato vivo");
                return;
            }
            Plea.Fell(s, Failed);
            if (!gate) s.Remember(square ? SquareSeen : HallSeen);
            if (!s.spared) s.day += 2;
            // Prima quelli dei lavori, dal più recente: sono i più freschi, e si strappano per primi.
            var torn = s.threads.Where(t => t != Beast.PoacherThread && !s.broken.Contains(t)).OrderBy(t => t == Dagna.MillThread).ThenByDescending(t => s.threads.IndexOf(t)).FirstOrDefault();
            if (torn != null) s.broken.Add(torn);
            s.facts.Remove(MendIt);
            s.notes.Add($"L’assalto a Gormash è fallito {(gate ? "alla porta" : square ? "in piazza" : "in casa del capo")}{(torn == null ? "" : ", e si è spezzato un filo")}");
        }

        /// <summary>Finito il fuoco della ritirata: se hai pagato ricuciono l'ultimo filo, e intanto passano due giorni.</summary>
        public static bool Regroup(PhaseOneState s)
        {
            var mends = s.Has(MendIt) && s.broken.Count > 0;
            if (mends)
            {
                s.broken.RemoveAt(s.broken.Count - 1);
                s.day += 2;
            }
            s.facts.Remove(MendIt);
            s.GoTo(Next(s));
            return mends;
        }

        // ---------------------------------------------------------------- il consiglio

        public static List<Line> Council(PhaseOneState s)
        {
            var all = Held(s) >= AllThreads;
            var opening = new List<Line>
            {
                new Line(Tale, "All’alba Fosco disegna Gormash per terra con un bastone. Viene fuori un cavallo. Nello lo gira, e allora sembra Gormash."),
                new Line(F, "Devo tornare in casa del capo. Non chiedetemi perché. Se me lo chiedete, lo so."),
            };
            if (s.Has(Alone))
                opening.AddRange(new[]
                {
                    new Line(O, "Io vi porto fino agli alberi. Poi vi aspetto lì. Con te, Fosco, non ci entro nemmeno in una taverna."), new Line(F, "Ci siamo entrati undici volte."), new Line(O, "E guarda come siamo finiti."),
                    new Line(N, "Allora siamo in due. Più chi ci guarda.")
                });
            else
                opening.AddRange(new[]
                {
                    new Line(O, s.Has(Relic.OneOfHers) ? "Hanno provato ad ammazzarti. Il perché ce l’ho già, e mi basta." : "Mi devono duecento monete e una casa. Il perché ce l’ho già."),
                    new Line(N, "Il capo, e basta. Nessuno si fa male più del necessario."), new Line(O, "Quanto è il necessario?"), new Line(N, "Poco."), new Line(O, "Vedremo quanto è poco.")
                });
            opening.Add(new Line(Tale, "Poi contano chi, in paese, gli deve qualcosa."));
            opening.AddRange(s.threads.Where(t => !s.broken.Contains(t)).Select(t => new Line(Tale, Effect(t))));
            opening.Add(new Line(O, s.Has(Alone) ? "Ve lo dico gratis: conta il quando, più del come." : "Resta da decidere quando.", When(all)));
            return Dialogues.Chain(s, opening.ToArray(), new[] { new Line(F, "Bene. Allora andiamo a trovare uno che voleva uccidermi. Porto qualcosa?"), new Line(N, "La pazienza."), new Line(F, "Quella la porta sempre qualcun altro.") });
        }

        private static Choice[] When(bool all)
        {
            var choices = new List<Choice>
            {
                new Choice
                {
                    Text = "«Di notte, tesoro. Alla porta dorme sempre qualcuno.»", Kind = "Una guardia in meno alla porta", Fact = ByNight, Note = "Li hai mandati a Gormash di notte",
                    Then = new[] { new Line(F, "Di notte. Così se scappo non mi vede nessuno."), new Line(O, "Ti vedo io.") }
                },
                new Choice
                {
                    Text = "«All’ora di cena. Chi ha un piatto davanti non corre.»", Kind = "Una guardia in meno in piazza", Fact = AtDinner, Note = "Li hai mandati a Gormash all’ora di cena",
                    Then = new[] { new Line(F, "All’ora di cena. Magari ci invitano."), new Line(N, "Non ci inviteranno.") }
                },
                new Choice
                {
                    Text = "«Di giorno. Voglio che il paese guardi.»", Kind = $"Nessun aiuto, ma alla fine +{Feared} Potere", Devotion = -1, Fact = ByDay, Note = "Li hai mandati a Gormash in pieno giorno, davanti a tutti",
                    Then = new[] { new Line(F, "Di giorno. Davanti a tutti. Non so perché l’ho detto."), new Line(O, "Nemmeno noi. Però è coraggioso. È la parola che si usa quando poi va male.") }
                }
            };
            if (all)
                choices.Insert(0, new Choice
                {
                    Text = "«Non serve combattere. Tutto il paese è già mio: entrate e basta.»", Kind = "Con cinque fili: nessuno scontro", Devotion = 1, Fact = Secret, Note = "Con cinque fili in mano, hai preso Gormash senza svegliare nessuno",
                    Then = new[] { new Line(F, "Se chiediamo per favore, secondo me ci aprono."), new Line(O, "Ti sei battuto la testa?"), new Line(F, "Il disertore, il fabbro, la carovaniera, il mugnaio, il bracconiere. Chi resta?"), new Line(N, "Il capo."), new Line(F, "E lui dorme poco, ma è uno solo.") }
                });
            return choices.ToArray();
        }

        // ---------------------------------------------------------------- la porta

        public static Line[] Gate(PhaseOneState s)
        {
            if (s.Has(Failed) && Plea.Spared(s, Failed)) return new[] { new Line(G, "Ancora voi? Ma vi avevamo legati."), new Line(F, "Con le corde, sì."), new Line(G, "E allora?"), new Line(F, "Abbiamo un’amica che con i nodi è più brava.") };
            if (s.Has(Failed)) return new[] { new Line(G, "Ancora voi? Ma a uno di voi avevamo fatto il funerale."), new Line(F, "Com’era?"), new Line(G, "Poca gente.") };
            return new[]
            {
                new Line(Tale, s.Has(ByNight) ? "La porta è chiusa. Dalla torretta arriva un russare molto regolare." : s.Has(AtDinner) ? "La porta è chiusa. Da dentro arriva odore di radici, e il rumore di chi ha già cominciato." : "La porta è chiusa. In pieno giorno, a Gormash, vuol dire che aspettano qualcuno."),
                new Line(G, "Chi va là?"), new Line(F, "Quelli morti. Quelli della strada."),
                new Line(G, s.Has(Relic.LostEscort) ? "Uno l’ho visto morire io! Quello!" : "Il capo ha detto che eravate tutti e tre sotto terra."), new Line(F, "Era umido."),
                s.Has(Alone) ? new Line(N, "Lasciateci passare. Vi prego. Lo dico per la vostra schiena.") : new Line(O, "Contiamo fino a tre. Lui conta piano, approfittatene.")
            };
        }

        // ---------------------------------------------------------------- la piazza

        public static Line[] Square(PhaseOneState s)
        {
            if (s.Has(SquareSeen))
                return new[] { new Line(Tale, "La piazza è come l’avevano lasciata. Le guardie no: hanno mangiato, dormito, e messo l’elmo dalla parte giusta."), new Line(F, "Speravo in un pareggio.") };
            var l = new List<Line>();
            if (!s.Has(GateWon)) l.AddRange(new[] { new Line(Tale, "Il buco nella palizzata è dietro i cavoli dell’ortolana. Fosco esce dalla parte sbagliata, poi da quella giusta."), new Line(F, "Un cavolo mi ha guardato.") });
            l.AddRange(new[]
            {
                new Line(Tale, s.Has(ByDay) ? "In piazza c’è tutto il paese. Quando vede le armi, tutto il paese si ricorda di avere da fare in casa. Però resta alle finestre." : s.Has(AtDinner) ? "In piazza c’è odore di cena. Le porte sono chiuse, e dietro ogni porta un cucchiaio si ferma." : "In piazza non c’è nessuno. Poi qualcuno accende una torcia, e c’è qualcuno."),
                new Line(G, "Fermi dove siete! Suonate la campana!"),
            });
            if (Hungry(s)) l.Add(new Line(Tale, "Due guardie si guardano. Una ha la bocca piena di una radice cruda: è da tre giorni che non c’è pane."));
            if (Filed(s)) l.Add(new Line(Tale, "Il fabbro, dalla sua porta, guarda le lance e si mette a contare sottovoce."));
            l.Add(s.Has(Alone) ? new Line(N, "Andate a casa. È gratis.") : new Line(O, "Chi vuole andare a casa ci vada adesso. Dopo ci va zoppo."));
            l.Add(new Line(G, "Noi qui ci abitiamo."));
            return l.ToArray();
        }

        // ---------------------------------------------------------------- la casa del capo

        public static List<Line> Hall(PhaseOneState s)
        {
            if (s.Has(HallSeen)) return Dialogues.Chain(s, new[] { new Line(C, "Sei tornato. Allora è vero: non si finisce mai di contarti."), new Line(F, "Neanche per me è comodo."), new Line(C, "Stavolta conto fino a uno, e poi basta.") });
            var swap = Relic.Result(s) == Relic.Ending.Swap;
            var l = new List<Line>
            {
                new Line(Tale, swap ? "Il capo è seduto a terra, con l’orecchio sul sasso. Non dorme da giorni, e adesso si vede." : Relic.Result(s) == Relic.Ending.Thread ? "Il capo è in piedi accanto alla pietra. Ha gli occhi di chi ha ricominciato a sognare, e non gli è piaciuto." : "Il capo è in piedi accanto alla pietra. Ha dormito bene. È la prima volta che lo vedono pettinato."),
                new Line(C, "Quattro. Ne conto ancora quattro."), new Line(F, "Siamo in " + (s.Has(Alone) ? "due" : "tre") + "."), new Line(C, "Tu conti con le dita. Io conto con la schiena."),
            };
            if (s.Has(Relic.ScaredChief)) l.Add(new Line(Tale, "Mentre parla non la stacca dal muro."));
            var choices = new List<Choice>();
            if (Gossip(s))
                choices.Add(new Choice
                {
                    Text = "«Digli del bracconiere, tesoro. Davanti alla sua guardia.»", Kind = "Ricatta: la guardia se ne va", Fact = Blackmail, Note = "Hai fatto raccontare a tutti il segreto del capo",
                    Then = new[]
                    {
                        new Line(F, "Il bracconiere dice che le pecore del pastore le ha pagate lei. Quattro a stagione. E poi ha dato la colpa all’orsa."), new Line(G, "Una era di mia madre."),
                        new Line(C, "Era vecchia."), new Line(G, "La pecora?"), new Line(Tale, "Il capo ci pensa un attimo di troppo. La guardia posa la lancia, ed esce senza chiudere la porta.")
                    }
                });
            choices.Add(new Choice
            {
                Text = "«Fagli vedere chi è il quarto.»", Kind = "Spaventa: comincia con la paura addosso", Cost = 1, Devotion = -1, Fact = Shown, Note = "Il capo di Gormash ti ha guardata in faccia",
                Then = new[] { new Line(Tale, "L’ombra di Fosco sale sul muro, poi sul soffitto, e ha troppe gambe."), new Line(C, "Undici anni. Sono undici anni che non ti rispondo."), new Line(F, "A chi? Chi c’è?"), new Line(C, "Non girarti, ragazzo. Dammi retta, almeno in questo.") }
            });
            choices.Add(new Choice
            {
                Text = "«Digli la verità. Sei qui perché te l’ho ordinato io.»", Kind = "Sincera", Bond = 1, Fact = Honest, Note = "Gli hai fatto dire la verità al capo",
                Then = new[] { new Line(F, "Non sono venuto per i soldi. Mi ha mandato lei. Io non volevo nemmeno alzarmi."), new Line(C, "Lo so. Anch’io, una volta, non volevo."), new Line(N, "Allora parliamone."), new Line(C, "È quello che dice sempre anche lei. Subito prima.") }
            });
            l.Add(new Line(C, "Gormash si è sempre difesa da sola. Dai lupi, dal freddo, dagli esattori. Da lei la difendo io.", choices.ToArray()));
            return Dialogues.Chain(s, l.ToArray(), new[] { new Line(Tale, "Il capo stacca lo scudo dal trono. Sotto la polvere c’è disegnata una ragnatela, con una riga sopra.") });
        }

        // ---------------------------------------------------------------- di nascosto

        public static List<Line> InSecret(PhaseOneState s)
        {
            var swap = Relic.Result(s) == Relic.Ending.Swap;
            var l = new List<Line>
            {
                new Line(Tale, "Il disertore toglie due assi dalla palizzata. La carovaniera, in piazza, racconta alle guardie una storia lunghissima. Il mugnaio li fa entrare in tre sacchi di farina."),
                new Line(Tale, "Il fabbro, che ha fatto la serratura, si è dimenticato di farla chiudere. Il bracconiere tiene buoni i cani: li conosce per nome, perché erano i suoi."),
                new Line(F, "Mi hanno salutato tutti. Nessuno ha chiesto dove andavo."),
                new Line(O, "È questo che mi preoccupa."),
                new Line(Tale, swap ? "Il capo è seduto accanto al sasso, con gli occhi aperti. Li vede entrare. Li conta. Poi abbassa la testa." : "Il capo dorme accanto alla pietra, seduto, con una mano sopra come si fa con un cane."),
                new Line(C, swap ? "Quattro. Speravo di finire prima io." : "...quattro...")
            };
            l.Add(new Line(N, "Non mi piace. Non ha neanche provato a fermarci.",
                new Choice { Text = "«Sussurra al capo di restare seduto.»", Kind = "Con dolcezza", Devotion = 1, Note = "Hai addormentato il capo di Gormash con una frase", Then = new[] { new Line(F, "Shh. Resti comodo."), new Line(Tale, "Il capo resta comodo. Per la prima volta in undici anni non conta niente.") } },
                new Choice { Text = "«Digli che mi dispiace. Non è vero, ma aiuta.»", Kind = "Sincera, quasi", Bond = 1, Note = "Hai chiesto scusa al capo di Gormash, più o meno", Then = new[] { new Line(F, "Dice che le dispiace."), new Line(C, "Non è vero."), new Line(F, "No. Però ha detto anche questo.") } }));
            return Dialogues.Chain(s, l.ToArray());
        }

        // ---------------------------------------------------------------- la culla

        public static List<Line> Cradle(PhaseOneState s)
        {
            var end = Relic.Result(s);
            var l = new List<Line>();
            if (s.Has(HallWon)) l.AddRange(new[] { new Line(C, "Basta. Basta così. Fai quello che devi fare. Ma lascia in pace quelli fuori."), new Line(N, "Nessuno toccherà quelli fuori. Vero, Fosco?"), new Line(Tale, "Fosco non risponde. Sta già camminando verso il centro della stanza.") });
            l.Add(new Line(Tale, end == Relic.Ending.Swap ? "Tira fuori dallo zaino la pietra vera, tiepida, e la posa nel posto vuoto. Il pavimento fa un rumore piccolo, come un gatto che si sistema."
                : end == Relic.Ending.Thread ? "Il nodo che avevi fatto è ancora lì. Fosco lo scioglie con due dita, e la pietra si apre come se avesse aspettato solo quello." : "Posa le mani sulla pietra. Batte più forte. Poi si apre, senza rumore, dalla parte che nessuno aveva guardato."));
            if (s.corruption > 0) l.Add(new Line(Tale, "Le due dita nere sono le prime a muoversi. Le altre le seguono un attimo dopo."));
            l.AddRange(new[]
            {
                new Line(Tale, "I fili salgono al soffitto, scendono lungo le pareti, passano sotto la porta. In mezzo alla stanza resta un bozzolo grande come un uomo seduto."),
                new Line(M, "Eccola. La prima culla fuori da casa mia. Bravo, piccolo mio. Bravissimo."),
                new Line(Tale, "Un filo, uno solo, si appoggia sulla nuca del capo. Lui smette di tremare. Si alza. Si pettina."),
                new Line(C, "Buonasera. Posso offrirvi qualcosa?")
            });
            l.Add(new Line(s.Has(Alone) ? N : O, "Fosco. Che cosa hai fatto?",
                new Choice
                {
                    Text = "«Di’ che è finita, e che nessuno si è fatto male.»", Kind = "Menti", Cost = 2, Devotion = 1, Fact = ToldLie, Note = "Hai fatto mentire Fosco sulla culla",
                    Then = new[] { new Line(F, "Ho fatto pace. È una pace un po’ appiccicosa."), new Line(N, "Sorride. Prima non sorrideva."), new Line(F, "Vedi? Sta meglio."), new Line(Tale, "Nello guarda il capo negli occhi, a lungo. Poi guarda Fosco nello stesso modo.") }
                },
                new Choice
                {
                    Text = "«Digli la verità, se vuoi. Tanto ormai è lì.»", Kind = "Sincera", Devotion = -1, Bond = 1, Fact = ToldTruth, Note = "Hai lasciato che Fosco dicesse la verità sulla culla",
                    Then = new[]
                    {
                        new Line(F, "Quello che mi ha detto lei. Quella che c’è da quando mi sono svegliato. Io vi volevo avvisare, ma ogni volta avevo fame."), new Line(N, "Lo sapevo. Non sapevo cosa, ma lo sapevo."),
                        s.Has(Alone) ? new Line(F, "Allora lo spieghi tu a Ottavia?") : new Line(O, "Domani ne parliamo. Stanotte dormo con la spada in mano. Non per te. Per quella dietro.")
                    }
                },
                new Choice
                {
                    Text = "Non dire niente. Lascialo guardare quello che ha fatto.", Kind = "Silenzio", Fact = ToldNothing,
                    Then = new[] { new Line(F, "Quello che andava fatto. Credo. Lo so che non è una risposta."), new Line(N, "È un inizio."), new Line(Tale, "Escono. Il capo gli tiene la porta, e li saluta per nome. Nessuno gliel’aveva detto, il nome.") }
                }));
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>La culla è lì: da adesso rende Potere (<see cref="Nest"/>).</summary>
        public static void Plant(PhaseOneState s)
        {
            if (s.Has(Planted)) return;
            s.Remember(Planted);
            s.nestDay = s.day;
        }

        // ---------------------------------------------------------------- la mattina dopo

        public static List<Line> Greeting(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "La mattina dopo il capo esce di casa alla solita ora. Dà il buongiorno a tutti. A Gormash è una notizia."),
                new Line("ortolana", s.Has(Secret) ? "Dorme! Si vede che dorme! Che bella faccia!" : s.Has(ByDay) ? "Ieri si picchiavano sotto la mia finestra, oggi saluta. Io gli uomini non li capisco, ma i cavoli sì." : "Stanotte ho sentito un rumore. Ho pensato: è il capo che conta. Poi ho pensato: ha smesso."),
                new Line(C, "Buongiorno. Va tutto bene. Dormite tranquilli. Dormite tutti."),
                new Line("mugnaio", "Capo, e quei tre? Li cacciamo?"),
                new Line(C, "Quali tre? Sono amici. La casa accanto al pozzo è la loro. Lo è sempre stata."),
            };
            if (s.Has(Alone)) l.AddRange(new[] { new Line(O, "Vi lascio soli una notte, e vi regalano una casa."), new Line(F, "È stata una cosa lunga."), new Line(O, "Il capo mi ha fatto un inchino. Che cosa avete fatto al capo?"), new Line(N, "Chiedilo a lui. Io non ci dormo.") });
            else l.AddRange(new[] { new Line(O, "E le duecento monete?"), new Line(C, "Sul tavolo. Contate."), new Line(O, "Sono duecento."), new Line(Tale, "Lo dice come si dice che manca qualcosa.") });
            l.AddRange(new[]
            {
                new Line(N, "Ha detto «dormite» tre volte."), new Line(F, "Magari è un buon consiglio."),
                new Line(Tale, "Quella notte tutta Gormash fa lo stesso sogno. Al risveglio nessuno lo racconta, perché ognuno crede che sia solo suo.")
            });
            l.Add(new Line(F, "E adesso? Abbiamo finito?",
                new Choice { Text = "«Hai fatto più di quanto speravo. Riposati.»", Kind = "Loda", Devotion = 1, Note = "Dopo Gormash gli hai detto di riposarsi", Then = new[] { new Line(F, "Riposarmi. Dove?"), new Line(M, "Dove vuoi, tesoro. È tutto casa nostra."), new Line(Tale, "Fosco guarda la piazza, i tetti, la gente che saluta. Per un attimo gli sembra bello. È quello che lo spaventa.") } },
                new Choice { Text = "«Finito? Questo era un paese. Il mondo è pieno di gente che dorme.»", Kind = "Sincera", Bond = 1, Note = "Dopo Gormash gli hai detto che era solo l’inizio", Then = new[] { new Line(F, "Quanta gente?"), new Line(M, "Tutta, prima o poi."), new Line(Tale, "Fosco si mette lo zaino. Pesa meno di ieri. Dentro c’è spazio per un’altra pietra.") } }));
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>Il paese è tuo.</summary>
        public static void Finish(PhaseOneState s)
        {
            if (s.Has(Finished)) return;
            s.Remember(Finished);
            s.power += Reward + (s.Has(ByDay) ? Feared : 0);
            s.notes.Add("Gormash è tua, e a Gormash non lo sa nessuno");
        }

        // ---------------------------------------------------------------- se va male

        public static List<Line> Retreat(PhaseOneState s)
        {
            var torn = s.broken.Count > 0 ? s.broken[s.broken.Count - 1] : null;
            var l = Plea.Spared(s, Failed) ? Plea.Told(s, "il bosco, e il fuoco ancora acceso").Where(x => x.Who != O || !s.Has(Alone)).ToList() : new List<Line>
            {
                new Line(Tale, "Due giorni dopo Fosco esce dal bosco con i piedi bagnati. Gli altri hanno lasciato il fuoco acceso, e un posto."),
                new Line(F, "Come siamo andati?"), new Line(s.Has(Alone) ? N : O, "Tu sei morto. Noi abbiamo corso. In quest’ordine."),
            };
            if (s.Has(SquareWon) || s.Has(GateWon)) l.Add(new Line(N, s.Has(SquareWon) ? "Però la piazza è vuota. Le guardie battute non sono tornate al lavoro." : "Però la porta è ancora rotta. Non hanno nessuno che la aggiusti."));
            if (torn == null) l.Add(new Line(Tale, "In paese non c’è più nessuno disposto ad aiutarli. Resta solo la testardaggine, che è gratis."));
            else
            {
                l.Add(new Line(Tale, Torn(torn)));
                l.Add(new Line(F, "Domani ci riproviamo?",
                    new Choice { Text = "«Prima ricucite quel filo. Con calma.»", Kind = "Due giorni, e l’aiuto torna", Cost = Mend, Fact = MendIt, Note = "Gli hai fatto ricucire un filo prima di riprovare", Then = new[] { new Line(F, "Bisogna chiedere scusa a qualcuno. In quello sono bravo."), new Line(N, "È vero. È la cosa che fai meglio.") } },
                    new Choice { Text = "«Subito. Non se lo aspettano.»", Kind = "Senza quell’aiuto", Then = new[] { new Line(F, "Neanch’io me lo aspettavo."), new Line(Tale, "Rifanno il disegno per terra. Stavolta viene un pesce.") } }));
            }
            return Dialogues.Chain(s, l.ToArray());
        }

        private static string Torn(string thread) => thread switch
        {
            ErrandShrineId => "Il buco nella palizzata è stato chiuso con sei assi, e il disertore si è nascosto più lontano. Un filo si è spezzato.",
            ErrandBoyId => "Il capo ha comprato lance nuove da fuori, e il fabbro non vuole più sapere niente. Un filo si è spezzato.",
            ErrandCartId => "Le guardie sono tornate dal carro vuoto, molto offese, e la carovaniera è ripartita. Un filo si è spezzato.",
            _ => "Il mugnaio ha ritrovato la farina, e le guardie hanno ricominciato a mangiare. Un filo si è spezzato."
        };

        // ---------------------------------------------------------------- riassunti

        public const string Title = "Prendere Gormash";

        public static string Task(PhaseOneState s) => s.Has(HallWon) || s.step == Steps.Culla ? "La casa del capo è vostra. Manca la culla."
            : s.Has(Secret) ? "Entrano di notte, e nessuno li fermerà."
            : s.Has(SquareWon) ? "La piazza è presa. Resta il capo, in casa sua."
            : s.Has(GateWon) ? "La porta è presa. Resta la piazza, e poi il capo."
            : "La porta, la piazza, la casa del capo. Una dopo l’altra.";

        public static string Outcome(PhaseOneState s) => s.Has(Secret) ? "Gormash è tua. Nessuno ha combattuto, nessuno si è accorto di niente, e il capo saluta tutti per nome."
            : s.Has(ByDay) ? "Gormash è tua. L’hanno visto tutti dalle finestre, e nessuno ne parla. Il capo saluta tutti per nome."
            : "Gormash è tua. Il capo dà il buongiorno, dorme benissimo, e non conta più niente.";
    }

    /// <summary>I nidi della Tessitrice: finché la culla sta al suo posto rende Potere, un po' ogni giorno.</summary>
    public static class Nest
    {
        /// <summary>Quanto rende al giorno: le opere di Gormash lo aumentano (vedi <see cref="City"/>).</summary>
        public static int PerDay(PhaseOneState s) => 1 + (City.Has(s, City.Mill) ? 1 : 0) + (City.Has(s, City.Shrine) ? 1 : 0);

        /// <summary>Riscuote i giorni passati dall'ultima volta.</summary>
        internal static void Collect(PhaseOneState s)
        {
            Villages.Collect(s);
            Siege.Collect(s);
            Crowns.Collect(s);
            if (s.Has(Conquest.Planted) && s.day > s.nestDay)
            {
                s.power += (s.day - s.nestDay) * PerDay(s);
                s.nestDay = s.day;
            }
            Upkeep.Pay(s);
        }
    }

    /// <summary>I tre scontri dell'assalto: chi c'è, dove sta, e cosa cambiano i fili.</summary>
    public static class ConquestFight
    {
        /// <summary>Quanta vita hanno le guardie dei tre scontri, prima dei fili, e il capo.</summary>
        private const int GateHp = 51, SquareHp = 46, HallHp = 34, ChiefHp = 73, ReserveHp = 19;
        /// <summary>Senza Ottavia sono in due: chi hanno davanti è meno.</summary>
        private const float Fewer = 0.62f;

        private static readonly Spot[] GateParty = { new Spot(-1.6f, 2.6f), new Spot(0.4f, 1.8f), new Spot(-0.6f, 3.6f) };
        private static readonly Spot[] SquareParty = { new Spot(-6.4f, 3.2f), new Spot(-5, 2), new Spot(-5.6f, 4.8f) };
        private static readonly Spot[] HallParty = { new Spot(-1.8f, 2.9f), new Spot(-0.4f, 1.9f), new Spot(1.4f, 3) };
        private static readonly Spot[] ReservesAt = { new Spot(-3, 3.6f), new Spot(3, 3.6f) };
        public static readonly Spot ChiefAt = new Spot(0.2f, -1.4f);

        public static Arena ArenaOf(string step) => step == Steps.Ingresso || step == Steps.ScontroIngresso ? Arena.Gate : step == Steps.Piazza || step == Steps.ScontroPiazza ? Arena.Square : Arena.Hall;

        private static Fighter Tuned(PhaseOneState s, Fighter f)
        {
            if (Conquest.Hungry(s))
            {
                f.hp = f.maxHp = f.maxHp * 85 / 100;
                f.toHit--;
            }
            if (s.Has(Conquest.Alone)) f.hp = f.maxHp = Math.Max(8, (int)(f.maxHp * Fewer));
            f.brittle = Conquest.Filed(s);
            return f;
        }

        private static Fighter Guard(PhaseOneState s, string id, string name, int hp, Spot at, string kind = "guardia") => PhaseOneState.Put(Tuned(s, Bestiary.Guard(id, name, hp, kind)), at);

        private static Fighter Crossbow(PhaseOneState s, string id, string name, int hp, Spot at)
        {
            var f = Tuned(s, Bestiary.Archer(id, name, hp - 8));
            f.kind = "guardia-balestriera";
            f.brittle = false;
            return PhaseOneState.Put(f, at);
        }

        public static List<Fighter> AtTheGate(PhaseOneState s)
        {
            var all = new List<Fighter> { Guard(s, "guardia1", "Guardia della porta", GateHp, new Spot(1.8f, -1.6f)), Crossbow(s, "guardia3", "Balestriera sul terrapieno", GateHp, new Spot(6.6f, -3)) };
            if (!s.Has(Conquest.ByNight)) all.Insert(1, Guard(s, "guardia2", "Guardia anziana", GateHp, new Spot(-0.8f, -2.2f), "guardia-2"));
            return all;
        }

        public static List<Fighter> InTheSquare(PhaseOneState s)
        {
            var all = new List<Fighter>
            {
                Guard(s, "guardia1", "Sergente", SquareHp + 8, new Spot(3.4f, 2.6f), "guardia-2"), Guard(s, "guardia2", "Guardia", SquareHp, new Spot(3.2f, 4.6f)),
                Crossbow(s, "guardia3", "Balestriera", SquareHp, new Spot(7.2f, 1.4f))
            };
            if (!s.Has(Conquest.AtDinner)) all.Add(Crossbow(s, "guardia4", "Balestriera giovane", SquareHp - 6, new Spot(7, 5.4f)));
            return all;
        }

        public static List<Fighter> InTheHall(PhaseOneState s)
        {
            var chief = PhaseOneState.Put(Bestiary.Chief(s.Has(Conquest.Alone) ? (int)(ChiefHp * 0.62f) : ChiefHp), ChiefAt);
            chief.stoneKind = (int)Relic.Result(s);
            var all = new List<Fighter> { chief };
            if (!s.Has(Conquest.Blackmail)) all.Add(Guard(s, "guardia1", "Guardia del capo", HallHp, new Spot(2.4f, -0.4f)));
            // Chi la vede perde due turni, e la mano gli trema anche dopo.
            if (s.Has(Conquest.Shown))
                foreach (var f in all)
                {
                    f.scared = 3;
                    f.toHit--;
                }
            return all;
        }

        /// <summary>Chi arriva quando il capo è a metà: nessuno, se la carovaniera li ha portati via.</summary>
        public static List<Fighter> Reserves(PhaseOneState s) => Conquest.Escorting(s)
            ? new List<Fighter>()
            : new List<Fighter> { Late(Guard(s, "rinforzo1", "Rinforzo", ReserveHp, ReservesAt[0], "guardia-2")), Late(Guard(s, "rinforzo2", "Rinforzo in ritardo", ReserveHp, ReservesAt[1])) };

        /// <summary>Hanno corso fin qui: un colpo solo per turno.</summary>
        private static Fighter Late(Fighter f)
        {
            f.extraBlows = 0;
            return f;
        }

        public static List<Fighter> Foes(PhaseOneState s, string step) => ArenaOf(step) == Arena.Gate ? AtTheGate(s) : ArenaOf(step) == Arena.Square ? InTheSquare(s) : InTheHall(s);

        /// <summary>Il gruppo, nel posto da cui comincia questo scontro.</summary>
        public static List<Fighter> Party(PhaseOneState s, string step)
        {
            var arena = ArenaOf(step);
            var at = arena == Arena.Gate ? GateParty : arena == Arena.Square ? SquareParty : HallParty;
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), at[0]), PhaseOneState.Put(s.Nello(), at[2]) };
            if (!s.Has(Conquest.Alone)) all.Insert(1, PhaseOneState.Put(s.Ottavia(), at[1]));
            return all;
        }
    }
}
