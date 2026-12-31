using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Rubato per fame, da una che ha tre figli e nessun vicino.</summary>
    internal sealed class Famine : Story
    {
        public override string Truth => "furto-fame";
        public override Fact Fact => Fact.Stolen;
        public override string[] Places => new[] { "bosco", "santuario", "pascoli" };
        public override string[] Blames => new[] { "goblin", "banditi", "stranieri" };
        private const string A = "affamata";
        public override string Title => $"{Up(Thing)} {Who.Of_}";
        protected override string Notice => $"Sparit{To} di notte. {Up(Who.The)} rivuole tutto e dà la colpa {Blamed}. Le tracce vanno {Where}.";
        protected override string Worse => "Nella lista delle cose sparite adesso ci sono anche una coperta e un cucchiaio di legno.";
        public override string TooLate => $"{Up(Thing)} {Who.Of_} è ricompars{To} una mattina davanti alla porta. Legato sopra c’era un biglietto di scuse.";
        public override int Heart => 1;

        public override (string, string, string) Arriving => (O, "Un ladro solo. Con le scarpe rotte.", "Allora è uno dei nostri.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Una scia di briciole parte dalla strada. In mezzo c’è l’orma di un piede piccolissimo, e poi di un altro, ancora più piccolo."), new Line(F, "È un goblin. Un goblin minuscolo."), new Line(O, "È un bambino, Fosco."), new Line(F, "Un goblin l’avrei preferito."), new Line(Tale, "Più avanti, tra i rami, si vede un po’ di fumo tenuto basso.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Vai piano. Chi ruba per fame si spaventa per niente.»", Note = "Gli hai fatto avvicinare piano la ladra", Then = new[] { new Line(F, "Mi tolgo gli stivali."), new Line(O, "Rimettiti gli stivali."), new Line(F, "Era per il rumore."), new Line(O, "È per l’odore.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Guarda cosa non ha preso.»", Note = "Gli hai fatto notare cosa mancava dal bottino", Then = new[] { new Line(F, "Ha lasciato le monete. Erano lì accanto."), new Line(N, "Ha preso solo quello che si mangia, e quello che tiene caldo."), new Line(O, "Allora non è un furto. È una spesa senza soldi.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Fatti sentire, caro. Dille che sei della guardia.»", Note = "Gli hai fatto fingere di essere una guardia", Then = new[] { new Line(F, "Guardie! Siamo le guardie! Molto severe!"), new Line(Tale, "Il fumo sparisce di colpo. Qualcuno, dall’altra parte, dice piano «andiamo», e uno se ne va davvero.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "C’è una donna con un coltello da pane. Dietro di lei una coperta che respira in tre punti diversi."), new Line(A, "Un passo e vi taglio."), new Line(F, "Quello è un coltello da pane."), new Line(A, "Vi taglio a fette."),
            Knows(s) ? new Line(O, "Ha lasciato le monete. Perché?") : new Line(O, $"Rivogliono {Thing}."), new Line(A, "Le monete non si mangiano. E chi vede monete nuove in mano a me chiama le guardie."), new Line(Tale, "Dalla coperta spunta una mano, prende un pezzo di pane, e rientra.")
        };
        protected override Line Question => new Line(O, "Il lavoro è riportare la roba. Non c’è scritto altro.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Riprendete tutto. La fame non è un tuo debito.»", Note = "Hai fatto riprendere tutto alla donna affamata", Regard = 2, Nello = -2, Devotion = -1, Pay = 1.2f, Leaves = true,
                Vote = new[] { new Line(F, "Ci serve indietro. Mi dispiace. Lo dico sul serio, anche se non serve."), new Line(A, "No. Non serve."), new Line(Tale, "Nello lascia cadere la sua borsa, e si dimentica di raccoglierla."), new Line(N, "Che sbadato.") },
                Home = new[] { new Line(G, $"Ecco{Tlo}! E chi era?"), new Line(O, "Nessuno."), new Line(G, "Goblin?"), new Line(F, "Piccoli."), new Line(Tale, "Nessuno dei tre ordina la cena.") },
                Outcome = $"{Up(Thing)} è tornat{To} a casa. Nello non ha ancora ricomprato la borsa."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Portala in paese con i bambini. Le facce si rifiutano peggio delle parole.»", Note = "Hai fatto portare la famiglia in paese", Regard = 1, Bond = 1, Nello = 2, Pay = 0.6f, Returns = true,
                Vote = new[] { new Line(F, "Vieni con noi. Glielo spieghi tu, e loro stanno davanti, che sono piccoli."), new Line(A, "Mi arresteranno."), new Line(O, "Con tre bambini attaccati alla gonna? Vorrei vederli provare.") },
                Home = new[] { new Line(Tale, $"{Up(Who.The)} ha già pronto un discorso sui ladri. Poi il più piccolo chiede se quello è un naso vero."), new Line(G, "...Al piano di sopra c’è una stanza. È piena di scatole."), new Line(A, "Le scatole le sposto io."), new Line(G, "E il cucchiaio lo rivoglio.") },
                Outcome = $"In casa {Who.Of_}, al piano di sopra, adesso abita una famiglia. Il cucchiaio non è mai stato restituito."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Dalle da mangiare tu. E dille chi ringraziare, la notte.»", Kind = "Tenta", Cost = 1, Power = 3, Note = "Ti sei fatta ringraziare da una donna affamata", Bond = -1, Regard = -1, Pay = 0, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { new Line(Tale, "Fosco le dà tutto quello che ha nello zaino, e poi le dice una cosa all’orecchio."), new Line(A, "Una preghiera? E a chi?"), new Line(F, "Non è proprio una preghiera. È più una lettera."), new Line(O, "Il mio formaggio era lì dentro.") },
                Home = new[] { new Line(F, "Era tutto rotto. Anche il ladro."), new Line(G, "Quindi niente."), new Line(F, "Niente."), new Line(Tale, "Quella notte, da qualche parte, tre bambini ringraziano una signora con tante braccia.") },
                Outcome = "Tre bambini ti salutano ogni sera prima di dormire. La madre ha smesso di chiedersi chi sei."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond + s.nello >= 0 ? 1 : 0;

        protected override List<Fighter> Foes() => Gang("Cacciatore di taglie", "Altro cacciatore di taglie");
        protected override (string, string) FightWords => ("Siamo colleghi! Anche noi leggiamo la bacheca!", "Il foglio era nostro. C’era scritto sopra.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Arrivano altri tre. Hanno staccato una copia del foglio, e hanno letto solo la cifra."), new Line("bandito", "La donna, i mocciosi e la roba. Si paga a peso?"), new Line(O, "Noi eravamo qui prima."), new Line("bandito", "E noi siamo più svelti. Di solito basta.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "La coperta ha smesso di respirare in tre punti: adesso ride in tre punti. Fosco ha inciampato davvero, non lo faceva apposta."), new Line(F, "Rifaccio?"), new Line(O, "No."), new Line(F, "Dicevo a loro.")
        };
    }

    /// <summary>Rubato per un debito: il ladro deve più di quanto può portare via.</summary>
    internal sealed class Debtor : Story
    {
        public override string Truth => "furto-debito";
        public override Fact Fact => Fact.Stolen;
        public override string[] Places => new[] { "strada", "pascoli" };
        public override string[] Blames => new[] { "goblin", "stranieri", "banditi" };
        private const string L = "ladro";
        public override string Title => "Il ladro che lascia ricevute";
        protected override string Notice => $"Manca {Thing} {Who.Of_}. Al suo posto c’era un foglietto: «lo restituisco». {Up(Who.The)} dà lo stesso la colpa {Blamed}. Le tracce vanno {Where}.";
        protected override string Worse => "I foglietti «lo restituisco» adesso sono quattro, in quattro case.";
        public override string TooLate => "Hanno trovato il ladro in fondo a un pozzo asciutto, con le tasche piene di foglietti. Non ce l’aveva messo il paese.";

        public override (string, string, string) Arriving => (O, "Un uomo solo, carico. Si è fermato sette volte.", "Mi fa male la schiena per lui.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "A ogni sosta c’è un foglietto accartocciato, pieno di numeri. I numeri sono sempre gli stessi, solo che alla fine non tornano mai."), new Line(O, "Sta facendo i conti."), new Line(F, "Li fa come me. Sperando."), new Line(N, "«Interessi». Questa parola è scritta così forte che ha bucato la carta."), new Line(Tale, "Accanto alle sue orme, da un certo punto in poi, ce ne sono altre. Più pesanti. Con comodo.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Arrivate prima di loro. In silenzio.»", Note = "Gli hai fatto anticipare gli esattori", Then = new[] { new Line(O, "Chi cammina con comodo arriva tardi."), new Line(F, "Io arrivo tardi anche correndo.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Rifai i conti, tesoro. Quanto doveva all’inizio?»", Note = "Gli hai fatto rifare i conti del debito", Then = new[] { new Line(F, "Dodici monete. Doveva dodici monete. Ne ha già rese quaranta."), new Line(O, "E quanto manca?"), new Line(F, "Sessanta."), new Line(N, "Questo non è un debito. È una malattia.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Chiama gli altri. Vediamo chi risponde.»", Note = "Gli hai fatto chiamare gli esattori", Then = new[] { new Line(F, "Cercate anche voi quello con i foglietti?"), new Line(Tale, "Una voce educata risponde di sì. Poi si sente che si organizzano, e uno torna indietro ad avvisare.") } }
        };

        public override string Found => L;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Il ladro è seduto accanto {(Who.ThingFem ? "alla refurtiva" : "al bottino")} e sta scrivendo un altro foglietto."), new Line(L, "Lo stavo riportando. Tra poco. Quando avevo finito."), new Line(O, "Finito cosa?"), new Line(L, "Di dovere."),
            Knows(s) ? new Line(F, "Abbiamo rifatto i conti. Ha già pagato tre volte.") : new Line(L, "Ogni volta che pago, il numero cresce. Pensavo di sbagliare io."), new Line(L, "Arrivano oggi. Hanno detto con comodo.")
        };
        protected override Line Question => new Line(N, "Se glielo riportiamo e basta, domani lo trovano. Fosco, tu di debiti ne sai qualcosa.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Riportate la roba, e lui torni a scusarsi. Il resto non vi riguarda.»", Note = "Hai fatto riportare la refurtiva e il ladro", Regard = 2, Nello = -1, Returns = true,
                Vote = new[] { new Line(F, "Torna con noi. Porti tu il pacco, così sembra un’idea tua."), new Line(L, "E quelli?"), new Line(O, "Quelli prima devono chiedere a me.") },
                Home = new[] { new Line(L, "L’avevo scritto che l’avrei restituito."), new Line(G, "Hai anche scritto «grazie»."), new Line(L, "Mi hanno insegnato così."), new Line(Tale, $"{Up(Who.The)} sospira, prende un foglietto, e ci scrive «va bene».") },
                Outcome = "Il ladro ha restituito tutto. In paese qualcuno tiene ancora i foglietti, come ricordo."
            },
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Mostra i conti agli esattori. Certi numeri si vergognano, ad alta voce.»", Note = "Hai fatto leggere i conti agli esattori", Regard = 1, Bond = 1, Nello = 1, Returns = true, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Leggo i conti. A voce alta. Davanti a tutti."), new Line(L, "Non si può fare."), new Line(F, "Io di solito faccio cose che non si possono fare. Muoio, per esempio.") },
                Home = new[] { new Line(G, "Quindi era quella la gente che dà la colpa agli altri."), new Line(O, "Dodici monete, partendo da dodici."), new Line(Tale, "In paese altre tre persone tirano fuori un foglio, e si accorgono di averlo uguale."), new Line(N, "Domani in bacheca lo appendo io, un foglio.") },
                Outcome = "I conti degli esattori sono appesi in bacheca. Da allora nessuno li ha più visti in paese."
            },
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Quel debito lo compro io, caro. Lui non si accorgerà della differenza.»", Kind = "Spaventa", Cost = 1, Power = 4, Devotion = -1, Note = "Hai comprato il debito del ladro", Regard = 1, Nello = -1, Pay = 1, Leaves = true, Peace = true,
                Vote = new[] { new Line(Tale, "Arrivano gli esattori. Fosco dice due parole che non sono sue, e tutti gli esattori si toccano il collo."), new Line("bandito", "Venduto. Venduto, certo. Arrivederci."), new Line(L, "E adesso a chi devo?"), new Line(F, "A una che non ha fretta. È questo il problema.") },
                Home = new[] { new Line(G, "Tutto intero! E il ladro?"), new Line(F, "Ha cambiato creditore."), new Line(G, "Uno più onesto?"), new Line(Tale, "Fosco ci pensa. Ci pensa così a lungo che la zuppa si fredda."), new Line(F, "Uno più puntuale.") },
                Outcome = "Un ladro ti deve sessanta monete e non sa in che moneta. Scrive un foglietto ogni notte."
            }
        };
        protected override int Own(PhaseOneState s) => Knows(s) ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Collector(20), Bestiary.Thug("bandito1", "Uno che conta", 13, "guardaspalle"), Bestiary.Archer("arciere1", "Una che annota", 10, "balestriera") };
        protected override (string, string) FightWords => ("Quanto fa questo, in interessi?", "Conto saldato. Mi è sempre piaciuto pensarlo.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Gli esattori arrivano con comodo, come promesso. Quello davanti ha una mazza chiodata, e un ottimo sorriso."), new Line(Cast.Collector, "Che bella compagnia. Garantite voi per lui?"), new Line(F, "Io non garantisco nemmeno per me."), new Line(Cast.Collector, "Allora aggiungiamo tre nomi.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(L, "Quindi è finita?"), new Line(O, "Per oggi."), new Line(F, "Quando ti accorgi di dovere qualcosa a qualcuno, di solito è già tardi."), new Line(M, "Che pensiero triste. E tutto tuo, stavolta.")
        };
    }

    /// <summary>Il furto è finto: chi si lamenta ha nascosto la roba da sé.</summary>
    internal sealed class Fake : Story
    {
        public override string Truth => "furto-finto";
        public override Fact Fact => Fact.Stolen;
        public override string[] Places => new[] { "strada", "bosco", "santuario" };
        public override string[] Blames => new[] { "goblin", "banditi", "stranieri" };
        private const string C = "complice";
        public override string Title => "Il furto perfetto";
        public override bool Suits(Folk f) => f.Id != Cast.Shepherd;
        protected override string Notice => $"Hanno rubato {Thing} {Who.Of_}! Erano in trenta! {Up(Who.The)} dà la colpa {Blamed} e giura che valeva una fortuna. Le tracce vanno {Where}.";
        protected override string Worse => "I ladri nel racconto adesso sono cinquanta. Il valore è triplicato.";
        public override string TooLate => $"Il paese ha fatto una colletta per {Who.The}. Ha detto grazie senza guardare negli occhi nessuno.";

        public override (string, string, string) Arriving => (O, "Trenta uomini, e una sola carriola.", "Avranno fatto i turni.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Le tracce dei trenta ladri sono di un paio di stivali solo, che sono passati trenta volte. Verso la fine erano stanchi."), new Line(N, "Qualcuno ha fatto avanti e indietro. Forse aveva dimenticato qualcosa."), new Line(O, "Sì. La vergogna."), new Line(Tale, "Un solco di carriola lascia la strada e si infila dove non passa nessuno.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Dietro alla carriola, in silenzio. Voglio vedere la faccia.»", Note = "Gli hai fatto seguire la carriola", Then = new[] { new Line(F, "Cigola?"), new Line(O, "Cigolava. L’hanno unta. Che ladri premurosi.") } },
            new Clue { Skill = Skill.Sopravvivenza, Text = "«Misura l’orma, caro. Dove l’hai già vista?»", Note = "Gli hai fatto riconoscere gli stivali", Then = new[] { new Line(F, "Ha un tacco consumato a sinistra. Stamattina, quando ci ha dato il lavoro..."), new Line(O, $"...zoppicava a sinistra. È {Who.The}."), new Line(N, "Ha fatto tutto da sé?"), new Line(O, "Tutti e trenta. E adesso il paese fa una colletta.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Urla che l’avete trovata. Vedrai chi corre.»", Note = "Gli hai fatto gridare di aver trovato il bottino", Then = new[] { new Line(F, "Trovat" + To + "! È tutto qui! Che fortuna!"), new Line(Tale, "Davanti a loro qualcuno impreca e si mette a spingere più forte. Un altro lascia lì tutto e scappa.") } }
        };

        public override string Found => C;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Seduto sopra {Thing} c’è un uomo che mangia una pera. Smette di masticare."), new Line(C, "Sono un ladro. Terribile. Aiuto, mi avete preso."), new Line(O, "Dove sono gli altri ventinove?"), new Line(C, "In bagno."),
            Knows(s) ? new Line(F, $"Quanto ti dà {Who.The}?") : new Line(O, "Chi ti ha pagato?"), new Line(C, "Un quinto della colletta. Non sono portato per il crimine, si vede? Io faccio le sedie.")
        };
        protected override Line Question => new Line(O, "Il cliente ci ha mentito, e ci paga per crederci. Fosco, qui c’è solo da scegliere a chi conviene.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intrattenere, Text = "«Aprite tutto in piazza. La vergogna è uno spettacolo gratis.»", Note = "Hai fatto scoprire il finto furto in piazza", Regard = -3, Bond = 1, Nello = 1, Pay = 0.5f, Returns = true,
                Vote = new[] { new Line(F, "Lo riportiamo in piazza. Con te seduto sopra."), new Line(C, "Posso finire la pera?"), new Line(O, "Per strada.") },
                Home = new[] { new Line(G, "Li avete... trovati."), new Line(C, "Ciao."), new Line(Tale, "La piazza guarda la carriola, poi gli stivali, poi la colletta. Nessuno grida. È peggio."), new Line(N, "La colletta la portiamo a chi ne ha bisogno. Prendiamo solo il disturbo.") },
                Outcome = $"Il furto perfetto è finito in piazza. {Up(Who.The)} saluta tutti per primo, adesso."
            },
            new Close
            {
                Skill = Skill.Inganno, Text = "«Digli che sai, e che non lo dirai. Poi alza il prezzo.»", Note = "Hai fatto pagare caro il segreto del finto furto", Regard = -1, Bond = 0, Nello = -2, Pay = 2.4f, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Noi non abbiamo visto niente. Trenta volte. Fanno trenta monete."), new Line(C, "È un ricatto."), new Line(F, "È la prima volta che ne faccio uno. Vado bene?"), new Line(O, "Tieni la schiena dritta.") },
                Home = new[] { new Line(F, "I ladri erano davvero trenta. Tutti con lo stesso stivale."), new Line(Tale, $"{Up(Who.The)} diventa del colore della farina, e apre il cassetto."), new Line(G, "Quanto?"), new Line(O, "Indovini.") },
                Outcome = $"{Up(Who.The)} paga puntuale, e quando passate cambia strada."
            },
            new Close
            {
                Skill = Skill.Intuizione, Text = "«Chiedigli perché. Chi mente così male di solito affoga.»", Note = "Gli hai fatto chiedere il perché del finto furto", Kind = "Consola", Cost = 1, Power = 3, Devotion = 1, Regard = 3, Pay = 0.4f, Returns = false, Peace = true,
                Vote = new[] { new Line(F, "Perché l’ha fatto?"), new Line(C, "Sta per chiudere tutto. Non l’ha detto a nessuno: si vergogna."), new Line(N, "Così però si vergogna senza compagnia, che è peggio."), new Line(Tale, "Un filo sottile parte verso il paese. Stanotte qualcuno farà un sogno in cui chiedere aiuto è facile.") },
                Home = new[] { new Line(G, "Ho sognato che lo dicevo a tutti. Così stamattina l’ho detto a tutti."), new Line(F, "E?"), new Line(G, "Mi hanno portato delle sedie. Non so perché proprio delle sedie."), new Line(O, "Ha un amico che le fa.") },
                Outcome = $"{Up(Who.The)} ha detto la verità al paese. Adesso ha sempre la casa piena di gente, e di sedie."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond <= -1 ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Bandit("bandito1", "Ladro vero", 15), Bestiary.Bandit("bandito2", "Ladra vera", 15, "bandita"), Bestiary.Goblin("goblin1", "Goblin di passaggio", 11, "goblin-storto"), Bestiary.Archer("arciere1", "Palo", 9) };
        protected override (string, string) FightWords => ("Mettetevi in fila. Oggi rubano tutti.", "Quelli veri lavorano peggio di quelli finti.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Dal folto escono dei ladri veri. Hanno sentito parlare di una fortuna, e di trenta ladri. Si sono offesi."), new Line("bandito", "Questa è zona nostra. Chi sono i trenta?"), new Line(C, "Loro!"), new Line(O, "Tu dopo mi fai una sedia. Gratis.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Dentro {(Who.ThingFem ? "la refurtiva" : "il bottino")}, sotto uno strato di roba buona, ci sono dei sassi."), new Line(N, "Dei sassi?"), new Line(C, "Per il peso. Gliel’ho detto io che era un’idea stupida, portarli davvero."), new Line(F, "Chissà cosa c’è sotto lo strato buono delle altre persone."), new Line(O, "Sassi.")
        };
    }

    /// <summary>Per vendetta: il ladro e il derubato una volta erano soci.</summary>
    internal sealed class Grudge : Story
    {
        public override string Truth => "furto-vendetta";
        public override Fact Fact => Fact.Stolen;
        public override string[] Places => new[] { "pascoli", "santuario", "strada" };
        public override string[] Blames => new[] { "banditi", "strega", "goblin" };
        private const string R = "rivale";
        public override string Title => "Solo quello, e nient’altro";
        public override bool Suits(Folk f) => f.Id != Cast.Shepherd;
        protected override string Notice => $"Hanno portato via {Thing} {Who.Of_}, e hanno lasciato l’oro sul tavolo. {Up(Who.The)} dà la colpa {Blamed} e dice che non c’è altro da sapere. Lo dice due volte. Cercate {Where}.";
        protected override string Worse => "Stanotte hanno restituito un pezzo. Rotto. Con un fiocco.";
        public override string TooLate => $"Una notte è bruciata la porta {Who.Of_}. Quella notte, dall’altra parte del paese, qualcuno ha brindato da solo.";
        public override int Pay => base.Pay + (base.Pay < 3 ? 1 : 0);

        public override (string, string, string) Arriving => (O, "Non si nascondeva nemmeno.", "Voleva che lo trovassimo?");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Le tracce sono dritte e larghe, come quelle di chi ha ragione. A metà strada c’è un cartello piantato da poco: «ladro io? e allora tu?»."), new Line(F, "È l’inizio di una discussione."), new Line(O, "È la fine. Le discussioni con i cartelli sono sempre alla fine."), new Line(Tale, "Sotto il cartello c’è una scatola di latta. Accanto la terra è piena di orme: chi ha scritto il cartello ha portato gli amici.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Passate dietro al cartello. Chi scrive guarda chi legge.»", Note = "Gli hai fatto aggirare gli amici del rivale", Then = new[] { new Line(O, "Due uomini dietro la siepe. Guardano il cartello."), new Line(F, "Vogliono sapere se piace.") } },
            new Clue { Skill = Skill.RapiditaDiMano, Text = "«Apri la scatola, tesoro. È lì per te.»", Note = "Gli hai fatto aprire la scatola di latta", Then = new[] { new Line(F, "È un’insegna vecchia. Con due nomi. Uno è stato raschiato via."), new Line(N, "Erano soci!"), new Line(O, "E uno ha cambiato la serratura mentre l’altro era in viaggio. Lo so perché è successo a tutti.") } },
            new Clue { Skill = Skill.Atletica, Text = "«Butta giù il cartello. Così esce a protestare.»", Note = "Gli hai fatto buttare giù il cartello", Then = new[] { new Line(Tale, "Il cartello cade. Da dietro una siepe qualcuno grida «era storto prima!», e qualcun altro, stufo, torna a casa."), new Line(F, "Ne resta uno in meno.") } }
        };

        public override string Found => R;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Sulla porta di un rudere c’è qualcuno che lucida {Thing} con una manica."), new Line(R, "Vi manda lui. O lei. Insomma, vi manda quella casa."), Knows(s) ? new Line(F, "Sull’insegna c’erano due nomi.") : new Line(O, "Restituisci la roba."),
            new Line(R, $"L’abbiamo comprat{To} insieme, con i primi soldi. Poi un inverno sono andato via per un mese. Al ritorno l’insegna aveva un nome solo."), new Line(N, "E in tutti questi anni non vi siete parlati?"), new Line(R, "Ci vediamo ogni giorno. È faticosissimo.")
        };
        protected override Line Question => new Line(R, "Quindi ditemi. Chi è il ladro?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Chi paga ha ragione. È una regola semplice.»", Note = "Hai dato ragione a chi pagava", Regard = 2, Bond = 1, Nello = -1, Pay = 1.3f,
                Vote = new[] { new Line(F, "Tu, perché l’altro ci paga."), new Line(R, "Almeno sei onesto."), new Line(F, "È la cosa più brutta che mi hanno detto oggi, e sono morto da poco.") },
                Home = new[] { new Line(G, "Ha detto qualcosa?"), new Line(O, "Tante cose."), new Line(G, "Non è vero niente."), new Line(Tale, $"Poi rimette {Thing} al suo posto, si allontana di un passo, e {Tlo} raddrizza. Per molto tempo.") },
                Outcome = $"{Up(Thing)} è di nuovo al suo posto. I due si salutano ancora ogni giorno, senza salutarsi."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Riporta l’insegna, caro. Quella con due nomi.»", Note = "Hai fatto riportare la vecchia insegna", Regard = 1, Nello = 2, Pay = 1, Returns = true, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Portiamo l’insegna. E te. E la roba. In quest’ordine."), new Line(R, "Non mi apre."), new Line(F, "A me non apre mai nessuno, e poi entro lo stesso.") },
                Home = new[] { new Line(Tale, $"{Up(Who.The)} vede prima l’insegna e poi chi la porta. Resta con la mano sulla maniglia."), new Line(G, "Era storta."), new Line(R, "L’avevi appesa tu."), new Line(N, "Io vado a comprare dei chiodi."), new Line(O, "Vengo anch’io. Questi ne hanno per tutta la notte.") },
                Outcome = "Sulla bottega c’è un’insegna vecchia con due nomi. Uno è scritto da poco, e meglio dell’altro."
            },
            new Close
            {
                Skill = Skill.Inganno, Text = "«Falli litigare ancora un po’. Due che si odiano sognano forte.»", Kind = "Menti", Cost = 1, Power = 4, Devotion = -1, Note = "Hai soffiato sull’odio di due vecchi soci", Regard = -1, Bond = -1, Nello = -1, Pay = 0.8f, Peace = true,
                Vote = new[] { new Line(F, "Dice che è stato tuo fratello a chiudere la porta. No, aspetta. Che ridevano, mentre cambiavano la serratura."), new Line(R, "Ridevano."), new Line(Tale, "Restituisce la roba senza una parola, e comincia a scrivere un altro cartello. Più grande."), new Line(O, "Chi te l’ha detto che ridevano?"), new Line(F, "Non lo so. Mi è venuto.") },
                Home = new[] { new Line(G, "Vi ha ridato tutto? Così?"), new Line(F, "Così."), new Line(G, "Allora ha in mente qualcosa."), new Line(Tale, "Quella notte due persone, a cento passi l’una dall’altra, sognano la stessa porta che si chiude.") },
                Outcome = "In paese ci sono due case con le luci sempre accese, una di fronte all’altra. Tu ci mangi benissimo."
            }
        };
        protected override int Own(PhaseOneState s) => s.nello >= 1 || Knows(s) ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Thug("bandito1", "Amico del rivale", 15, "sgherro"), Bestiary.Bandit("bandito2", "Cugino del rivale", 14), Bestiary.Archer("arciere1", "Cugina del rivale", 11, "balestriera") };
        protected override (string, string) FightWords => ("Siamo d’accordo con tutti! Con tutti e due!", "Spero che almeno i cugini adesso si parlino.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Gli amici della siepe hanno perso la pazienza. Aspettano questo giorno da anni, e non è nemmeno il loro."), new Line("bandito", "Vi manda quella casa! Dategli addosso!"), new Line(R, "Aspettate, forse..."), new Line(O, "Troppo tardi. Quando c’è un cugino è sempre troppo tardi.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(O, "Ho avuto un socio anch’io. Una spada in due."), new Line(F, "E com’è finita?"), new Line(O, "La spada ce l’ho io."), new Line(Tale, "Lo dice senza guardare la spada.")
        };
    }
}
