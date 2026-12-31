using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Il luogo fa paura perché ci si nasconde qualcuno, che ha più paura di tutti.</summary>
    internal sealed class Hidden : Story
    {
        public override string Truth => "nascondiglio";
        public override Fact Fact => Fact.Haunted;
        public override string[] Places => new[] { "santuario", "bosco" };
        public override string[] Blames => new[] { "spiriti", "strega", "morti" };
        private const string A = "fuggiasca";
        public override string Title => "Le voci che tossiscono";
        protected override string Notice => $"{AtWhere} di notte si sentono dei lamenti. {Up(Who.The)} dà la colpa {Blamed}, e intanto fa il giro lungo.";
        protected override string Worse => "Qualcuno ha lasciato un’offerta. La mattina dopo l’offerta era stata mangiata, e il piatto lavato.";
        public override string TooLate => "Una notte sono arrivati dei soldati, e i lamenti sono finiti. Nessuno in paese ha chiesto perché.";
        public override int Heart => 1;

        public override (string, string, string) Arriving => (O, "Ha tossito.", "I morti non tossiscono. Ho provato.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Un lamento, poi un altro. Poi uno starnuto, e un «accidenti» detto piano."), new Line(N, "Salute!"), new Line(Tale, "Silenzio. Poi una voce, con molta dignità, fa: «uuuh»."), new Line(O, "Il fantasma più raffreddato del regno."), new Line(Tale, "Per terra c’è una catena, nuova, legata a un bastone. Serve per fare rumore senza alzarsi.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Lasciale credere di spaventarvi. E intanto girate attorno.»", Note = "Gli hai fatto fingere paura", Then = new[] { new Line(F, "Aiuto! Che paura! Ottavia, che paura!"), new Line(O, "Sei bravissimo."), new Line(F, "Grazie. Sto fingendo solo a metà.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Guarda la catena, caro. Il lucchetto.»", Note = "Gli hai fatto guardare la catena del fantasma", Then = new[] { new Line(F, "È da caviglia. L’ha aperta con una forcina."), new Line(O, "Il marchio è di un signore del nord. Uno che le persone le compra."), new Line(N, "Allora non deve sapere nessuno che è qui.") } },
            new Clue { Skill = Skill.Intrattenere, Text = "«Fate uuuh anche voi. Più forte.»", Note = "Gli hai fatto spaventare il fantasma", Then = new[] { new Line(F, "UUUH!"), new Line(Tale, "Si sente un grido, una pentola che rotola, e in lontananza un cane che comincia ad abbaiare. Poi un altro."), new Line(O, "Ci hanno sentiti anche altri.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "Sotto un lenzuolo c’è una donna con il naso rosso e una caviglia segnata."), new Line(A, "Sono lo spirito del luogo. Andatevene. Avete un fazzoletto?"), new Line(N, "Tenga. È pulito. Quasi."), Knows(s) ? new Line(F, "Abbiamo visto la catena. Chi la cerca?") : new Line(O, "Da chi si nasconde?"),
            new Line(A, "Dal mio signore. Dice che sono sua, ha anche un foglio. Finché la gente ha paura di qui, nessuno viene a guardare."), new Line(F, "Un foglio."), new Line(A, "Firmato. Non da me. Cioè sì, ma non sapevo cosa firmavo."), new Line(Tale, "Fosco si tocca il petto, dove non ha più niente di suo da un pezzo.")
        };
        protected override Line Question => new Line(O, "Sento dei cani. Chiunque fosse a cercarla, ci ha seguiti. Fosco?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Atletica, Text = "«Un contratto è un contratto. Consegnala.»", Note = "Hai fatto consegnare la fuggiasca", Regard = 1, Bond = -2, Nello = -3, Devotion = -1, Pay = 2.5f, Power = 2, Peace = true, Leaves = true,
                Vote = new[] { new Line(F, "Il foglio... se c’è un foglio, allora..."), new Line(O, "Dillo guardandola."), new Line(F, "Se c’è un foglio, io non posso farci niente. Non si può fare niente, con i fogli."), new Line(Tale, "Dà l’idea di parlare a qualcun altro.") },
                Home = new[] { new Line(G, "Niente più lamenti!"), new Line(F, "No."), new Line(G, "E la paga? Chi vi ha dato tutti quei soldi?"), new Line(Tale, "Ottavia ha preso un altro tavolo. Nello ha preso un altro paese, ma solo fino a sera.") },
                Outcome = "Hanno consegnato la donna sotto il lenzuolo. La notte Fosco sente ancora tossire."
            },
            new Close
            {
                Skill = Skill.Furtivita, Text = "«Fatela scappare. E tu, uuuh. Bene, stavolta.»", Note = "Hai fatto scappare la fuggiasca", Regard = 1, Bond = 1, Nello = 2, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Mi dia il lenzuolo."), new Line(A, "Cosa vuole fare?"), new Line(F, "Quello che so fare. Il morto."), new Line(O, "Io gli reggo la catena. Questo non lo perdo.") },
                Home = new[] { new Line(G, "Quindi non era niente?"), new Line(F, "Era un raffreddore."), new Line(G, "Un raffreddore!"), new Line(O, "Contagioso. Per una settimana non andateci."), new Line(Tale, "Una settimana basta per arrivare al mare.") },
                Outcome = "La fuggiasca è arrivata al mare. Ha spedito un fazzoletto, pulito davvero."
            },
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Chi l’ha comprata tiene tanto ai fogli? Gliene faccio firmare uno io.»", Kind = "Spaventa", Cost = 2, Power = 5, Devotion = 1, Note = "Hai fatto firmare un foglio al signore del nord", Regard = 1, Bond = 0, Nello = -1, Leaves = true, Peace = true,
                Vote = new[] { new Line(Tale, "Fosco va incontro ai cani. Torna dopo un po’, e i cani tornano a casa."), new Line(O, "Cosa gli hai detto?"), new Line(F, "Che il loro signore stanotte sognerà un contratto. E che è meglio se lo legge bene, prima di svegliarsi."), new Line(N, "E lui lo leggerà?"), new Line(F, "Nessuno li legge mai.") },
                Home = new[] { new Line(G, "Silenzio perfetto. Bravi!"), new Line(F, "Prego."), new Line(Tale, "Lontano, al nord, un signore si sveglia sudato. Ha un segno sul palmo, e non si ricorda di aver detto di sì."), new Line(M, "Tu almeno te lo ricordi, piccolo mio.") },
                Outcome = "Al nord c’è un signore che ha liberato tutti quelli che aveva comprato. Adesso è tuo lui."
            }
        };
        protected override int Own(PhaseOneState s) => s.devotion <= -4 && s.bond < 0 ? 0 : 1;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Thug("bandito1", "Cacciatore di gente", 16, "compratore"), Bestiary.Wolf("lupo1", "Mastino", 12), Bestiary.Archer("arciere1", "Quello con il foglio", 11), Bestiary.Wolf("lupo2", "Mastina", 10, "lupa") };
        protected override (string, string) FightWords => ("Uuuh. No, eh? Va bene, allora picchiamoci.", "Il foglio l’ho strappato io. Mi è piaciuto tantissimo.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Arrivano con i cani e una lanterna. Uno ha un foglio in mano, e lo tiene davanti come uno scudo."), new Line("bandito", "Proprietà privata. È scritto qui."), new Line(O, "Non so leggere."), new Line(N, "Ma se ieri..."), new Line(O, "Oggi non so leggere.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "Resta il lenzuolo, piegato bene, con due buchi per gli occhi."), new Line(F, "Se uno firma senza sapere cosa, vale?"), new Line(N, "Io direi di no."), new Line(O, "Io direi che dipende da chi viene a riprenderti."), new Line(M, "Domanda interessante, tesoro. Dormi.")
        };
    }

    /// <summary>C'è davvero un morto che non sta fermo. Solo che nessuno gliel'ha detto.</summary>
    internal sealed class Undead : Story
    {
        public override string Truth => "non-morto";
        public override Fact Fact => Fact.Haunted;
        public override string[] Places => new[] { "santuario" };
        public override string[] Blames => new[] { "strega", "spiriti", "stranieri" };
        private const string D = "scheletro";
        public override int Fear => 2;
        public override string Title => "Il custode";
        protected override string Notice => $"{AtWhere} qualcuno spazza, ogni notte, e la mattina è tutto pulito. {Up(Who.The)} dà la colpa {Blamed}. Vuole che smetta.";
        protected override string Worse => "Adesso spazza anche davanti alle case. Chi si è affacciato non vuole dire chi teneva la scopa.";
        public override string TooLate => "Il paese ha murato la porta del santuario. Da dentro, ogni notte, si sente spazzare.";

        public override (string, string, string) Arriving => (O, "È pulitissimo.", "È la cosa più spaventosa che ho visto.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Nemmeno una foglia per terra. Le candele sono nuove, le panche in fila. Da qualche parte una scopa va avanti e indietro."), new Line(N, "Qualcuno tiene in ordine la casa di un dio. Io gli voglio già bene."), new Line(O, "Le orme nella polvere. Guardale."), new Line(F, "Non c’è polvere."), new Line(O, "Appunto. C’erano, e le ha spazzate. Tranne questa."), new Line(Tale, "È l’impronta di un piede. Si contano le ossa.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Religione, Text = "«Pulitevi le scarpe, prima di entrare. Le buone maniere non muoiono.»", Note = "Gli hai fatto pulire le scarpe", Then = new[] { new Line(Tale, "Si puliscono le scarpe. La scopa si ferma un attimo, come chi approva, e riprende."), new Line(F, "Ha funzionato?"), new Line(O, "Non ci ha ancora uccisi nessuno.") } },
            new Clue { Skill = Skill.Storia, Text = "«Leggi il registro all’ingresso. L’ultima firma.»", Note = "Gli hai fatto leggere il registro del custode", Then = new[] { new Line(F, "«Oggi non è venuto nessuno». E poi ancora. Per... novant’anni."), new Line(N, "Sta aspettando il cambio. Nessuno gli ha mai detto che poteva smettere.") } },
            new Clue { Skill = Skill.Intrattenere, Text = "«Suonate la campana. Chi ci abita verrà ad aprire.»", Note = "Gli hai fatto suonare la campana", Then = new[] { new Line(Tale, "La campana suona. Sotto il pavimento qualcosa si alza, si aggiusta l’elmo e comincia a salire le scale. Più di uno."), new Line(F, "Ho sbagliato campana.") } }
        };

        public override string Found => D;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "Il custode è uno scheletro con il grembiule. Appoggia la scopa al muro, e si inchina."), new Line(D, "Benvenuti. Scusate il disordine."), new Line(F, "Buonasera. Lei lo sa che..."), new Line(D, "Che?"), new Line(O, "Fosco."),
            Knows(s) ? new Line(N, "Siamo... il cambio. Per il registro.") : new Line(F, "Che è molto pulito."), new Line(D, "Mi hanno detto di tenere tutto in ordine finché non arrivava il cambio. Sono un po’ in ritardo, credo.")
        };
        protected override Line Question => new Line(N, "Non lo sa. Fosco, non sa di essere morto. Cosa si dice a uno così?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Religione, Text = "«Digli che ha finito. È una frase che non sente nessuno.»", Note = "Hai fatto dire al custode che aveva finito", Regard = 1, Nello = 2, Devotion = 1, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Il cambio siamo noi. Ha finito. È tutto bellissimo."), new Line(D, "Finito."), new Line(Tale, "Se lo ripete un paio di volte, per sentire com’è. Poi si toglie il grembiule e lo piega.") },
                Home = new[] { new Line(G, "E adesso chi pulisce?"), new Line(N, "Ho fatto un elenco dei turni. Lei è il martedì."), new Line(G, "Io?"), new Line(Tale, "Nello ha già appeso il foglio in bacheca. Ha una scrittura molto convincente.") },
                Outcome = "Il custode ha smontato dal turno dopo novant’anni. Il paese spazza a giorni alterni."
            },
            new Close
            {
                Skill = Skill.Atletica, Text = "«Il lavoro è che smetta. Fallo smettere.»", Note = "Hai fatto finire il custode con la forza", Regard = 2, Nello = -2, Bond = 1, Pay = 1.2f, Leaves = true,
                Vote = new[] { new Line(F, "Mi dispiace. Lei è morto. Da un po’."), new Line(D, "No. Io ho da fare."), new Line(O, "Indietro, Fosco. Si è ricordato di avere un’ascia."), new Line(N, "Potevamo dirglielo meglio.") },
                Home = new[] { new Line(G, "Era davvero un morto?"), new Line(O, "Era davvero un custode."), new Line(Tale, "Il giorno dopo al santuario c’è già una foglia per terra. La guardano tutti.") },
                Outcome = "Nessuno spazza più il santuario. In paese dicono che era meglio prima, ma a bassa voce."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Un guardiano che non dorme e non chiede. Assumilo.»", Kind = "Tenta", Cost = 1, Power = 4, Note = "Hai preso il custode al tuo servizio", Regard = 0, Nello = -1, Devotion = -1, Pay = 0.8f, Peace = true,
                Vote = new[] { new Line(F, "Il cambio non viene. Però c’è una signora che cerca qualcuno per... un posto simile."), new Line(D, "Ci sarà da spazzare?"), new Line(F, "Ragnatele. Anzi, no. Quelle le lasci."), new Line(D, "Curioso. Accetto.") },
                Home = new[] { new Line(G, "Ha smesso?"), new Line(F, "Ha cambiato orario."), new Line(Tale, "Da quella notte al santuario è tutto pulito, tranne gli angoli. Gli angoli sono pieni di ragnatele tenute benissimo.") },
                Outcome = "Il custode adesso lavora per te. Spolvera le ragnatele senza romperne una."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond > s.nello + 1 ? 1 : 0;

        protected override List<Fighter> Foes() => Bones();
        protected override (string, string) FightWords => ("Colleghi. Piano. Anch’io sono morto, e guardate come sto bene.", "Riposate. Sul serio. Ve lo consiglio.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Dalle scale salgono le vecchie guardie del santuario. A loro nessuno ha dato una scopa."), new Line(D, "Loro si agitano, quando c’è gente. Abbiano pazienza."), new Line(F, "Io ne ho. È il resto che mi manca.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "Sul registro, sotto novant’anni di «nessuno», Fosco scrive tre nomi. Ci pensa, e lascia lo spazio per un quarto."), new Line(O, "Per chi è?"), new Line(F, "Per chi sta sempre con noi e non firma mai."), new Line(M, "Che pensiero gentile. Scrivo io, più tardi.")
        };
    }

    /// <summary>I contrabbandieri fanno i fantasmi, così nessuno viene a contare le casse.</summary>
    internal sealed class Smugglers : Story
    {
        public override string Truth => "contrabbando";
        public override Fact Fact => Fact.Haunted;
        public override string[] Places => new[] { "santuario", "strada", "bosco" };
        public override string[] Blames => new[] { "spiriti", "morti", "strega" };
        private const string C = "contrabbandiere";
        public override string Title => "Fantasmi con orario";
        protected override string Notice => $"{AtWhere} si vedono fantasmi, ma solo quando arriva un carro. {Up(Who.The)} dà la colpa {Blamed}. Il carro, dice, è una coincidenza.";
        protected override string Worse => "Qualcuno ha appeso accanto un volantino: «i fantasmi consigliano di stare a casa».";
        public override string TooLate => "I fantasmi hanno traslocato. In compenso in paese girano spezie a metà prezzo, e nessuno fa domande.";
        public override int Pay => base.Pay + (base.Pay < 3 ? 1 : 0);

        public override (string, string, string) Arriving => (O, "I fantasmi hanno lasciato i solchi di un carro.", "Forse non gli piace volare.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Un lenzuolo bianco pende da un ramo, con una carrucola. Tirando una corda si alza, e fa anche un fischio."), new Line(N, "È fatto bene."), new Line(O, "Troppo. Chi si dà tanto da fare per spaventare la gente ha qualcosa da coprire."), new Line(Tale, "Ci sono casse impilate dietro una siepe, e una lanterna schermata che gira da sola. O quasi.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Inganno, Text = "«Mettiti il lenzuolo, caro. Un fantasma in più non lo conta nessuno.»", Note = "Gli hai fatto mettere un lenzuolo da fantasma", Then = new[] { new Line(Tale, "Passano davanti a una sentinella, tutti e tre bianchi. La sentinella dice «cambio alle due»."), new Line(F, "Grazie."), new Line(O, "Non rispondere!") } },
            new Clue { Skill = Skill.RapiditaDiMano, Text = "«Apri una cassa. Solo un dito.»", Note = "Gli hai fatto aprire una cassa", Then = new[] { new Line(F, "Sale. E stoffa. E... formaggio?"), new Line(O, "Formaggio senza bollo. È un crimine, ma un crimine buono."), new Line(N, "Non sono assassini. Non pagano la tassa del signore, che è altissima.") } },
            new Clue { Skill = Skill.Atletica, Text = "«Taglia la corda. Voglio sentirli urlare davvero.»", Note = "Gli hai fatto tagliare la corda del fantasma", Then = new[] { new Line(Tale, "Il lenzuolo cade addosso alla sentinella, che scappa gridando al fantasma."), new Line(F, "Uno in meno."), new Line(O, "E gli altri svegli.") } }
        };

        public override string Found => C;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "Un uomo in lenzuolo sta contando casse. Si volta, li vede, e per abitudine alza le braccia."), new Line(C, "Uuuh."), new Line(O, "No."), new Line(C, "No, eh? Funziona con quasi tutti."), Knows(s) ? new Line(F, "Il formaggio è buono. Ne ho assaggiato un dito.") : new Line(O, "Cosa c’è nelle casse?"),
            new Line(C, "Sale. Il signore di qui ci mette sopra una tassa che costa più del sale. Noi lo vendiamo a chi non ce la fa. E a chi ce la fa, ma è tirchio."), new Line(C, "Una cassa per voi, e i fantasmi vi salutano per nome.")
        };
        protected override Line Question => new Line(O, "Formaggio, Fosco. Senza influenzarti.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Furtivita, Text = "«Denunciali. Il signore paga, e si ricorda.»", Note = "Hai fatto denunciare i contrabbandieri", Regard = 1, Bond = -1, Nello = -1, Pay = 2, Leaves = true,
                Vote = new[] { new Line(F, "Dobbiamo dirlo. C’è un foglio, e una paga."), new Line(C, "Che peccato. Era un bel gruppo."), new Line(Tale, "Altri lenzuoli escono dal buio. Sotto si vedono gli stivali.") },
                Home = new[] { new Line(G, "Niente fantasmi! E il sale?"), new Line(O, "Sequestrato."), new Line(G, "Ah. Quindi torna a costare come prima."), new Line(Tale, "La cena, quella sera, non sa di niente.") },
                Outcome = "I fantasmi sono in prigione e il sale costa il doppio. Il signore ha mandato un biglietto di ringraziamento."
            },
            new Close
            {
                Skill = Skill.Inganno, Text = "«Prendi la cassa e impara il fischio. I fantasmi sono utili.»", Note = "Hai fatto prendere una cassa dai contrabbandieri", Regard = 0, Bond = 2, Nello = 0, Pay = 1.3f, Peace = true,
                Vote = new[] { new Line(F, "Una cassa. E il fischio, se si può."), new Line(C, "Si mettono due dita così."), new Line(Tale, "Fosco ci prova. Un gufo, da qualche parte, si offende."), new Line(O, "Io porto il formaggio. Non fidarti di nessuno con il formaggio.") },
                Home = new[] { new Line(F, "Sono fantasmi veri. Pericolosissimi. Meglio lasciarli lavorare."), new Line(G, "Lavorare?"), new Line(O, "Infestare. È un lavoro."), new Line(Tale, "In cucina qualcuno assaggia la zuppa, ci trova il sale, e decide di crederci.") },
                Outcome = "I fantasmi lavorano ancora, e salutano. Ottavia ha una scorta di formaggio."
            },
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Fagli vedere un fantasma vero. Poi tratta.»", Kind = "Spaventa", Cost = 1, Power = 4, Devotion = -1, Note = "Hai mostrato ai contrabbandieri un fantasma vero", Regard = 2, Pay = 1.2f, Leaves = true, Peace = true,
                Vote = new[] { new Line(Tale, "Le lanterne si spengono tutte insieme. Dietro Fosco si alza qualcosa con troppe gambe, e un lenzuolo non basterebbe."), new Line(C, "Uuuh?"), new Line(M, "Uuuh."), new Line(Tale, "Quando le lanterne si riaccendono ci sono solo le casse."), new Line(O, "Fosco. Che cos’era?"), new Line(F, "Una carrucola. Grande.") },
                Home = new[] { new Line(G, "Dicono che sono scappati gridando «è vero, è vero»."), new Line(F, "Chissà cosa."), new Line(O, "Una carrucola."), new Line(Tale, "Lo dice piano, guardando Fosco come si guarda un ponte vecchio.") },
                Outcome = "I contrabbandieri hanno cambiato mestiere. La notte lasciano una candela accesa, e una cassa per te."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond >= -1 ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Thug("bandito1", "Fantasma con gli stivali", 15, "sgherro-2"), Bestiary.Bandit("bandito2", "Fantasma basso", 13), Bestiary.Archer("arciere1", "Fantasma con la balestra", 11), Bestiary.Bandit("bandito3", "Fantasma raffreddato", 10) };
        protected override (string, string) FightWords => ("Di fantasmi me ne intendo. Voi respirate.", "Adesso sì che potrebbero fare i fantasmi. No, scherzo. Respirano.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line("bandito", "Capo, dobbiamo fare uuuh?"), new Line(C, "No. L’altra cosa."), new Line(Tale, "Sotto i lenzuoli spuntano le mazze.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "La lanterna gira ancora, e fa passare sugli alberi l’ombra di un fantasma. Nello la saluta con la mano."), new Line(F, "Tutti hanno paura di quello sbagliato."), new Line(O, "E quello giusto qual è?"), new Line(Tale, "Fosco non risponde. È una risposta anche quella.")
        };
    }

    /// <summary>Il luogo fa paura perché lo sognano tutti, ed è un sogno della Tessitrice finito in troppe teste.</summary>
    internal sealed class SameDream : Story
    {
        public override string Truth => "sogno-di-tutti";
        public override Fact Fact => Fact.Haunted;
        public override string[] Places => new[] { "santuario", "bosco", "strada" };
        public override string[] Blames => new[] { "spiriti", "strega" };
        protected override bool HerFault => true;
        private const string W = "sonnambulo";
        public override string Title => "Lo stesso sogno";
        protected override string Notice => $"Tutto il paese sogna lo stesso posto: {Where}. La mattina c’è gente che si sveglia lì in camicia. {Up(Who.The)} dà la colpa {Blamed}, e dorme legato al letto.";
        protected override string Worse => "Il foglio è firmato da venti persone, tutte con la stessa scrittura. L’hanno scritto dormendo.";
        public override string TooLate => "Il sogno è finito da solo. In paese però, a un’ora precisa della notte, ancora oggi si alzano tutti e guardano dalla stessa parte.";
        public override int Heart => 1;

        public override (string, string, string) Arriving => (O, "Orme di piedi nudi. Di mezzo paese.", "Ci sono già stato qui. Dormendo, credo.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Le orme arrivano da tutte le case e formano una fila ordinata, come davanti al pane. In fondo si fermano, e tornano indietro."), new Line(N, "Vengono qui, guardano qualcosa, e tornano a letto."), new Line(F, "Aspettano il loro turno."), new Line(M, "Avevo fatto un sogno bellissimo per uno solo. Dev’essermi scappata la mano."), new Line(F, "A lei scappano tante cose, dalla mano."), new Line(O, "A chi?")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Mettetevi in fila anche voi. Occhi socchiusi.»", Note = "Gli hai fatto fingere di dormire", Then = new[] { new Line(Tale, "Si mettono in fila tra i sonnambuli. Nello si addormenta davvero, e Ottavia lo porta per il colletto."), new Line(F, "Nessuno ci guarda."), new Line(O, "Nessuno guarda niente. È questo che non mi piace.") } },
            new Clue { Skill = Skill.Intuizione, Text = "«Chiedi a uno che cosa vede. Parlano, se glielo chiedi piano.»", Note = "Gli hai fatto interrogare un sonnambulo", Then = new[] { new Line(W, "C’è una porta. E dietro c’è chi mi manca."), new Line(F, "Tutti la stessa porta, e dietro ognuno il suo."), new Line(N, "Allora non è un incubo. È per questo che tornano.") } },
            new Clue { Skill = Skill.Medicina, Text = "«Svegliane uno. Vediamo cosa succede agli altri.»", Note = "Gli hai fatto svegliare un sonnambulo", Then = new[] { new Line(Tale, "Ottavia schiocca le dita davanti a un signore in camicia. Lui urla, e la fila si volta tutta insieme."), new Line(O, "Rimettiti a dormire. Scusa. Buonanotte.") } }
        };

        public override string Found => W;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "In testa alla fila c’è un vecchio in camicia da notte. Parla a una porta che non c’è."), new Line(W, "Ancora un minuto. Stava per raccontarmi com’è finita."), Knows(s) ? new Line(F, "Dietro la porta c’è chi gli manca. A tutti.") : new Line(N, "Con chi parla?"),
            new Line(Tale, "Attorno alla porta le ombre sono più fitte. Dove c’è un sogno così grande, qualcosa viene sempre a mangiare."), new Line(F, "Se io mi mettessi in fila, chi ci sarebbe?"), new Line(M, "Non metterti in fila, piccolo mio.")
        };
        protected override Line Question => new Line(F, "Non mi ha risposto. Cioè. Non mi avete risposto. Cosa facciamo?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Religione, Text = "«Chiudi la porta, tesoro. Piano. Salutandoli.»", Note = "Hai chiuso il sogno di tutto il paese", Regard = 1, Nello = 1, Devotion = 1, Returns = true,
                Vote = new[] { new Line(F, "Signori, si chiude. Un minuto per i saluti."), new Line(Tale, "È un minuto lungo. Nessuno piange forte."), new Line(W, "Ha detto che è finita bene."), new Line(F, "Cosa?"), new Line(W, "La storia.") },
                Home = new[] { new Line(G, "Ho dormito nel mio letto! Senza corde!"), new Line(Tale, "Però quella sera in locanda parlano tutti di qualcuno che non c’è più, e nessuno abbassa la voce."), new Line(N, "È andata bene. Credo che sia andata molto bene.") },
                Outcome = "La porta è chiusa. In paese hanno ripreso a raccontare le storie dei morti, e sono quasi tutte divertenti."
            },
            new Close
            {
                Skill = Skill.Arcano, Text = "«Lasciala aperta una notte alla settimana. Fa bene a loro, e anche a me.»", Note = "Hai lasciato aperto il sogno una notte alla settimana", Regard = 0, Power = 4, Bond = -1, Nello = 0, Pay = 0.8f, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Una volta alla settimana. Il giovedì. Va bene il giovedì?"), new Line(W, "Il giovedì va benissimo."), new Line(O, "Con chi stai trattando?"), new Line(F, "Con tutti e due i lati della porta.") },
                Home = new[] { new Line(G, "Adesso succede solo il giovedì."), new Line(O, "E le dà fastidio?"), new Line(G, "Il giovedì mi metto la camicia buona."), new Line(Tale, "Ti arrivano cento sogni in una notte sola. Sono tutti gentili. Non ci sei abituata.") },
                Outcome = "Il giovedì notte il paese si mette in fila, con la camicia buona. Tu tieni la porta."
            },
            new Close
            {
                Skill = Skill.Arcano, Text = "«Fammi stare dietro quella porta. Voglio che manco io, a loro.»", Kind = "Menti", Cost = 2, Power = 6, Devotion = -2, Note = "Hai preso il posto dei morti nel sogno del paese", Regard = 1, Bond = -1, Nello = -2, Peace = true, Returns = true,
                Vote = new[] { new Line(Tale, "La porta cambia di poco. Dietro, adesso, c’è una sola voce, e le fa tutte."), new Line(W, "Sei proprio tu?"), new Line(M, "Certo, caro. Chi altri?"), new Line(N, "Fosco, il vecchio sorride in un modo strano."), new Line(F, "Lo so. È come sorrido io.") },
                Home = new[] { new Line(G, "Si sogna ancora, ma nel proprio letto. Mia madre mi ha detto di comprare più candele, e di lasciare stare i ragni."), new Line(O, "Sua madre?"), new Line(G, "È morta da vent’anni. Però adesso dà consigli."), new Line(Tale, "Fosco paga da bere a tutti. Non l’aveva mai fatto.") },
                Outcome = "In quel paese nessuno schiaccia più i ragni. Gliel’hanno chiesto i loro morti."
            }
        };
        protected override int Own(PhaseOneState s) => s.devotion >= 3 ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Wolf("lupo1", "Cosa che mangia i sogni", 13), Bestiary.Goblin("goblin1", "Cosa con il piatto", 12), Bestiary.Wolf("lupo2", "Cosa piccola", 10, "lupa"), Bestiary.Goblin("goblin2", "Cosa con il tovagliolo", 10, "goblin-storto") };
        protected override (string, string) FightWords => ("Questo sogno è prenotato.", "Se tornate, prendete il numero.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Le ombre attorno alla porta hanno trovato posate. Guardano la fila come un menu."), new Line(O, "Quelle non dormono."), new Line(N, "E non sono in fila."), new Line(F, "Vengono da dove vengono i miei sogni. Non chiedetemi come lo so.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "I sonnambuli tornano a casa in fila, ognuno alla sua porta. Uno rimbocca le coperte a un cane."), new Line(O, "Io in fila ci sono stata un attimo."), new Line(N, "E chi c’era?"), new Line(O, "Mio fratello. Mi doveva ancora dei soldi."), new Line(Tale, "Non aggiunge altro, e per strada nessuno le chiede niente.")
        };
    }
}
