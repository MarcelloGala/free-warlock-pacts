using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Uno ha giurato di farla pagare a un altro, e stanotte ha deciso dove.</summary>
    internal sealed class LifeBlood : LifeStory
    {
        public override string Truth => Life.Trouble.Blood;
        public override Fact Fact => Fact.Blood;
        public override string[] Places => new[] { "strada", "bosco", "pascoli" };
        private bool Himself => Z.id == R.id;
        public override string Title => $"Qualcuno aspetta {Z.name}";
        protected override string Notice => (Himself ? $"{Tag(R)}, dice che qualcuno {R.Lo} vuole mort{R.O}, e per una volta non esagera." : $"{Tag(R)}, teme per {Z.name}: qualcuno ha giurato di fargliela pagare.") + $" L’hanno visto affilare un coltello {Where}.";
        protected override string Worse => "Sotto, con un’altra penna: «Stavolta ha affilato anche l’altro».";
        protected override string Late => $"{Z.name} non esce più dopo il tramonto. In paese hanno smesso di chiedere perché.";
        public override string Secret => $"{X.name} sogna {Z.name} ogni notte, sempre nello stesso punto della strada. Si sveglia un momento prima. Le mani, invece, no.";
        public override string Lure => $"«Quello del coltello, tesoro. {X.name} ha un sogno solo, e io lo conosco a memoria.»";
        public override int Heart => 2;

        public override (string, string, string) Arriving => (O, "Qui l’erba è schiacciata. È rimasto fermo per ore.", "Chi aspetta così tanto o ama, o il contrario.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Dietro un tronco ci sono sette noccioli di ciliegia, in fila, e il segno di una pietra per affilare."), L(O, "Sette sere."), L(F, "O una sera e sette ciliegie."), L(O, "No. Sono secchi in modo diverso."), L(Tale, $"Da qui si vede bene la strada che {Z.name} fa per tornare a casa.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Sedetevi al suo posto, e aspettate che torni.»", Note = "Li hai fatti sedere al posto di chi aspettava", Then = new[] { L(F, "È anche comodo."), L(Tale, "Quando l’ombra arriva, trova il posto occupato.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Cerca cosa c’è inciso sul manico, caro.»", Note = "Gli hai fatto leggere il manico del coltello", Then = new[] { L(F, $"C’è un altro coltello, qui. Sul manico c’è scritto «a {X.name}». E una data."), L(O, "Un regalo."), L(N, "Allora è di quando le cose andavano bene. Gli si può ancora parlare.") } },
            new Clue { Skill = Skill.Intrattenere, Text = $"«Fingi di essere {Z.name}, e passa cantando.»", Note = "Hai mandato Fosco a fare da esca", Then = new[] { L(Tale, "Fosco canta. Canta male, e molto forte."), L(O, "Così non ammazzano te. Ammazzano la canzone.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, $"È {X.name}. Ha il coltello in mano, tenuto basso, come chi ha fatto le prove."), L(A, $"Non siete {Z.name}."), L(F, "No. Ce lo dicono spesso."), Knows(s) ? L(N, "Quel coltello te l’avevano regalato.") : L(O, "Mettilo giù."), L(A, $"Voi non sapete cosa mi ha fatto {Z.name}."), L(O, "No. Però so com’è, dopo. Dopo non cambia niente, e devi anche lavarti.")
        };
        protected override Line Question => L(O, $"{Z.name} passa di qui tra poco. Cosa trova?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Dal capo, con il coltello bene in vista. Che lo pesino loro.»", Note = $"Hai fatto consegnare {X.name} al capo", Regard = 1, Pay = 1.2f, Returns = true,
                Vote = new[] { L(O, "Cammina davanti a me. Il coltello lo tengo io."), L(A, $"Quando toccava a me, il capo non ha chiamato nessuno."), L(Tale, "Nessuno trova una risposta buona. Camminano.") },
                Home = new[] { L(G, $"Era {X.name}?"), L(A, $"Sì. Ero io."), L(Tale, "Lo dice guardando per terra, ma a voce alta."), L(G, "Io pensavo a uno di fuori. Era meglio uno di fuori.") },
                Outcome = $"{X.name} è finit{X.O} davanti al capo, prima di finire quello che aveva cominciato."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Fateli sedere. Due che si odiano così hanno ancora molto da dirsi.»", Note = $"Hai fatto parlare {X.name} e {Z.name}", Regard = 2, Bond = 1, Nello = 2, Pay = 0.9f, Returns = true, PeaceIfKnown = true,
                Vote = new[] { L(N, $"Quando {Z.name} passa, ci sediamo tutti. Per terra. Per terra è più difficile litigare."), L(A, "E se non viene?"), L(F, "Allora stasera hai solo mangiato ciliegie. Non è un reato.") },
                Home = new[] { L(Tale, Himself ? $"{X.name} e {Z.name} sono seduti allo stesso tavolo. In mezzo c’è il pane, e nessuno taglia." : $"{X.name} e {Z.name} entrano dalla stessa porta. Non insieme, ma dalla stessa porta."), L(A, "Il coltello lo tengo in casa. Per il pane."), L(G, "Per il pane va bene."), L(N, "Ecco. È già qualcosa.") },
                Outcome = $"{X.name} e {Z.name} si sono parlati. Il coltello adesso taglia il pane."
            },
            Set(Tempt($"«Regg{X.E("igli", "ile")} la lanterna, caro. Aspetta da sette sere: sarebbe crudele fermarl{X.O} adesso.»", $"Hai retto la lanterna {X.Ad}"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-2, -3, -1, 0, true, true);
                c.Vote = new[] { L(Tale, "Fosco non dice niente. Prende la lanterna, la abbassa, e si mette dove la luce serve."), L(N, "Fosco? Fosco, cosa fai?"), L(O, "Andiamo via, Nello. Adesso. Non girarti."), L(Tale, "Sulla strada, qualcuno arriva fischiettando.") };
                c.Home = new[] { L(G, Himself ? "Io vi avevo pagati per aiutarmi." : $"E {Z.name}?"), L(F, "Era buio."), L(Tale, $"Nessuno chiede altro. {(Himself ? R.name + " ha una benda fresca, e non lo invita a sedersi" : "Ottavia lascia le monete sul tavolo")}.") };
                c.Outcome = $"Una notte {X.name} ha smesso di aspettare. Qualcuno gli reggeva la lanterna.".Replace("gli reggeva", X.E("gli reggeva", "le reggeva"));
            })
        };
        protected override int Own(PhaseOneState s) => s.WithNello || s.bond >= 1 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Amico pagato", "Altro amico pagato");
        protected override (string, string) FightWords => ("Non è una vendetta se si è in quattro! È una riunione!", "Li aveva pagati in ciliegie, credo.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(Tale, $"Dal buio escono altri. {X.name} non era venut{X.O} da sol{X.O}."), L("bandito", "Siamo stati pagati per una persona. Per voi facciamo a parte."), L(A, "Aspettate. Forse non..."), L("bandito", "Già pagati, ho detto.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "La lanterna è rimasta accesa per terra. Fosco la guarda come se fosse di un altro."), L(F, "Io l’ho solo retta."), L(M, "E l’hai retta benissimo.") }
            : new[] { L(Tale, $"{X.name} si siede, e per un po’ respira e basta."), L(A, "Adesso che faccio, la sera?"), L(F, "Io guardo il fuoco. Aiuta. Anche se è il fuoco degli altri.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }

    /// <summary>Un morto in paese, e chi l'ha ucciso ha aiutato a cercare il colpevole.</summary>
    internal sealed class LifeMurder : LifeStory
    {
        public override string Truth => Life.Trouble.Murder;
        public override Fact Fact => Fact.Blood;
        public override string[] Places => new[] { "santuario", "bosco", "strada" };
        public override string Title => $"Chi ha ucciso {Z.name}";
        protected override string Notice => $"{Z.name} è mort{Z.O}, e in paese dicono che è stata una disgrazia. {Tag(R)}, dice di no. L’ultima volta {Z.Lo} hanno vist{Z.O} viv{Z.O} {Where}.";
        protected override string Worse => $"Qualcuno ha scritto «lascia stare» in fondo al foglio. {R.name} ci ha scritto sotto «no».";
        protected override string Late => $"{R.name} ha smesso di chiedere di {Z.name}. Adesso guarda le mani della gente.";
        public override string Secret => $"È stat{X.O} {X.name}. Lo sogna ogni notte dalla parte sbagliata: nel sogno a cadere è {X.Lui}.";
        public override string Lure => $"«Il morto, tesoro. Chi l’ha ucciso prega ad alta voce, la notte, e non sa chi ascolta.»";
        public override int Heart => 2;
        public override int Fear => 1;

        public override (string, string, string) Arriving => (O, "Qualcuno ha pulito.", "Allora qualcuno ha sporcato.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "L’erba è stata pettinata con un ramo, da una parte sola. Dall’altra è ancora piegata."), L(O, "Erano in due. Uno è arrivato camminando accanto all’altro."), L(N, "Si conoscevano."), L(F, "Nei paesi si conoscono tutti. È per questo che si chiudono a chiave.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Chi pulisce torna a controllare. Nascondetevi.»", Note = "Gli hai fatto aspettare il colpevole", Then = new[] { L(Tale, "Aspettano finché la luna gira l’angolo. Poi qualcuno arriva, in punta di piedi, a guardare un punto preciso.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Sotto il ramo, caro. Le cose piccole si dimenticano sempre.»", Note = "Gli hai fatto trovare il bottone", Then = new[] { L(F, "Un bottone. Con il filo ancora attaccato."), L(O, $"Manca un bottone uguale alla giacca di {X.name}. L’ho visto al funerale. Stava in prima fila."), L(N, "Piangeva più di tutti.") } },
            new Clue { Skill = Skill.Inganno, Text = $"«Dite in giro che {Z.name}, prima di morire, ha parlato.»", Note = "Hai fatto spargere una voce sul morto", Then = new[] { L(F, "E cosa ha detto?"), L(O, "Non serve. Chi deve saperlo lo inventa da solo."), L(Tale, "Quella sera arriva qualcuno. E non è venuto da solo.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, $"È {X.name}. Quando li vede, non scappa. Sembra quasi sollevat{X.O}."), Knows(s) ? L(F, "Hai perso un bottone.") : L(O, "Che ci fai qui, a quest’ora?"), L(A, "Vengo a vedere se è ancora tutto come l’ho lasciato."), L(A, $"Con {Z.name} dovevamo solo parlare. L’ho detto anche a {Z.Lui}: parliamo e basta."), L(Tale, "Si guarda le mani, prima una e poi l’altra, come se una delle due sapesse di più.")
        };
        protected override Line Question => L(O, $"{R.name} vuole un nome. Ce l’abbiamo davanti.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Indagare, Text = $"«Il nome {R.Ad}, e basta. Quello che ne fa è affar suo.»", Note = $"Hai fatto dire {R.Ad} chi è stato", Regard = 2, Pay = 1.4f, Leaves = true,
                Vote = new[] { L(F, "Ci hanno chiesto un nome. Lo portiamo."), L(A, "Datemi una notte."), L(O, $"{Z.name} non l’ha avuta.") },
                Home = new[] { L(O, $"{X.name}."), L(Tale, $"{R.name} non dice niente per molto tempo."), L(G, $"Mi ha portato la zuppa. Tutte le sere, da quando {Z.name}..."), L(Tale, "Si alza, prende il piatto pulito, e lo rompe con calma.") },
                Outcome = $"{R.name} sa chi ha ucciso {Z.name}. In paese adesso lo sanno tutti, e tutti dicono di averlo sempre saputo."
            },
            new Close
            {
                Skill = Skill.Intuizione, Text = "«Che lo dica con la sua bocca. Certe parole pesano meno, se le porti da sol" + X.O + ".»", Note = $"Hai fatto confessare {X.name}", Regard = 1, Bond = 1, Nello = 2, Pay = 0.9f, Returns = true, PeaceIfKnown = true,
                Vote = new[] { L(N, "Ti accompagniamo. Fino alla porta. Poi bussi tu."), L(A, "Non ci riesco."), L(N, "No. Ma si bussa lo stesso."), L(O, "E se scappi, corro più di te.") },
                Home = new[] { L(A, $"Devo dirti una cosa. Di {Z.name}."), L(G, "Lo so."), L(A, "Lo sai?"), L(G, "Da adesso."), L(Tale, "I tre aspettano fuori. Da dentro non si sente gridare, ed è quasi peggio.") },
                Outcome = $"{X.name} ha detto tutto {R.Ad}, da sol{X.O}. La porta è rimasta aperta tutta la notte."
            },
            Set(Tempt($"«{R.Ad.Substring(0, 1).ToUpperInvariant() + R.Ad.Substring(1)} porta un altro nome. E {X.Ad} di’ che adesso siamo in tre a saperlo.»", $"Hai coperto un delitto, e {X.name} te lo deve"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-2, -3, 1, 1, true, true);
                c.Vote = new[] { L(Tale, $"Fosco parla all’orecchio {X.Ad}. Dura poco."), L(A, "E in cambio?"), L(F, "Niente. Solo, se una notte senti una voce, rispondi."), L(O, "Io questa parte non l’ho sentita."), L(N, "Io sì.") };
                c.Home = new[] { L(G, "Avete un nome?"), L(Tale, "Fosco lo dice. È un nome qualunque, di una persona qualunque, che a quell’ora dormiva."), L(G, "Grazie."), L(Tale, "È il grazie peggiore che gli abbiano mai detto.") };
                c.Outcome = $"{R.name} cerca vendetta dalla parte sbagliata. {X.name} ogni notte, prima di dormire, chiede se c’è qualcuno.";
            })
        };
        protected override int Own(PhaseOneState s) => s.WithNello && s.nello >= 0 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Cugino zitto", "Cugino che annuisce");
        protected override (string, string) FightWords => ("Un morto basta! Per questo mese basta!", "Era una faccenda di famiglia. Adesso è una famiglia più tranquilla.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(Tale, $"Dietro {X.Ad} si accende una lanterna. Poi due."), L("bandito", "Avevamo detto che non lo sapeva nessuno."), L(O, "Eravate in tanti a non saperlo."), L("bandito", "Adesso torniamo quelli di prima.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, $"{X.name} va via legger{X.O}, quasi di corsa."), L(O, "Il bottone dov’è?"), L(F, "Quale bottone?") }
            : new[] { L(Tale, "Nello rimette l’erba com’era, con la mano, dalla parte giusta."), L(N, $"Così {Z.name} può riposare. Non so se funziona. Lo faccio sempre."), L(F, "Funziona. Credo. Con me ci hanno messo di più.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }

    /// <summary>Un debito che uno non può pagare, e l'altro non vuole dimenticare.</summary>
    internal sealed class LifeDebt : LifeStory
    {
        public override string Truth => Life.Trouble.Debt;
        public override Fact Fact => Fact.Owed;
        public override string[] Places => new[] { "strada", "pascoli", "bosco" };
        public override string Title => $"{Q.sum} monete";
        protected override string Notice => $"{X.name} deve {Q.sum} monete {R.Ad}, e da qualche giorno non si fa trovare. {Tag(R)}, vuole le monete. {X.name}, se avanza. Era {Where}.";
        protected override string Worse => "La cifra è stata corretta. Nei fogli i debiti crescono anche se nessuno li annaffia.";
        protected override string Late => $"{R.name} ha appeso il nome {X.Di} sopra il bancone, con la cifra accanto.";
        public override string Secret => $"{X.name} sogna numeri. Li mette in fila, e l’ultimo è sempre più grande {(X.female ? "di lei" : "di lui")}.";
        public override string Lure => "«Il debito, tesoro. Adoro chi deve qualcosa: ha già imparato a dire di sì.»";
        public override int Pay => 3;

        public override (string, string, string) Arriving => (O, "Dorme qui. C’è una coperta, e nessun fuoco.", "Chi non accende il fuoco si vergogna di qualcosa.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Sotto un riparo di rami c’è un foglio pieno di conti. Le somme sono giuste. È il risultato che è sbagliato."), L(F, "Qui ha scritto «vendere la capra». Poi «non ho una capra»."), L(O, "Non sta scappando con i soldi. Non li ha mai avuti."), L(Tale, "Poco più in là qualcuno spacca legna, a colpi piccoli, per non farsi sentire.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Persuasione, Text = "«Portagli del pane. Chi mangia non corre.»".Replace("Portagli", X.E("Portagli", "Portale")), Note = "Li hai fatti arrivare con del pane", Then = new[] { L(O, "Il mio pane?"), L(F, "È per il lavoro."), L(O, "È sempre per il lavoro. È sempre il mio.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Leggi bene quei conti, caro. L’ultima riga.»", Note = "Gli hai fatto leggere i conti", Then = new[] { L(F, $"Gli interessi. {R.name} li conta ogni notte di luna, e anche quando è nuvolo."), L(O, "Allora il debito vero è la metà."), L(N, "Allora se ne può parlare.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Fai suonare delle monete. Vedrai chi esce.»", Note = "Gli hai fatto suonare le monete", Then = new[] { L(Tale, "Fosco scuote la borsa. Esce chi cercavano. Escono anche degli altri, che non cercava nessuno.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, $"{X.name} ha un’ascia piccola e una pila di legna grande."), L(A, $"Se la vendo tutta fanno nove monete. Ne mancano {Math.Max(1, Q.sum - 9)}."), Knows(s) ? L(F, "Ho visto i conti. Metà sono interessi.") : L(O, $"{R.name} le vuole adesso."), L(A, "Lo so. Lo sogno."), L(Tale, "Fosco annuisce più di quanto servirebbe. Di debiti se ne intende.")
        };
        protected override Line Question => L(O, "Ci pagano a percentuale. Lo dico e basta.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Prendete tutto quello che ha. Un debito non diventa più piccolo guardandolo.»", Note = $"Hai fatto pagare {X.name}", Regard = 2, Nello = -2, Pay = 1.4f, Devotion = -1, Leaves = true,
                Vote = new[] { L(F, "L’ascia. La coperta. Quello che hai in tasca."), L(A, "In tasca ho un bottone."), L(O, "Quello tienilo."), L(Tale, "Fosco evita di guardare il foglio dei conti. Somiglia a uno che conosce.") },
                Home = new[] { L(Tale, $"{R.name} conta due volte."), L(G, $"E {X.name}?"), L(O, "Ha le scarpe."), L(G, "Che scarpe sono?") },
                Outcome = $"{R.name} ha avuto le sue monete. {X.name} ha tenuto le scarpe, e la memoria."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Metà, un po’ alla volta. Scrivetelo voi, che non l’avete mai fatto da quella parte.»", Note = $"Hai fatto trovare un accordo {X.Ad}", Regard = 0, Bond = 1, Nello = 1, Pay = 0.8f, Returns = true, PeaceIfKnown = true,
                Vote = new[] { L(F, "Lo scrivo io. Ho visto come si fa. Dal basso."), L(A, "E gli interessi?"), L(F, "Non ci sono. È un contratto brutto, senza niente nascosto."), L(O, "Allora è bello.") },
                Home = new[] { L(G, "Due monete a settimana?"), L(A, "E la legna."), L(G, "Quanta legna?"), L(O, "Tanta. L’ho portata io. Dica di sì.") },
                Outcome = $"{X.name} paga due monete a settimana, e la legna. Il contratto l’ha scritto Fosco, e non c’è nessun trucco. L’hanno riletto in quattro."
            },
            Set(Tempt("«Compralo tu, quel debito. Con la mia firma. Io so aspettare.»", $"Hai comprato il debito {X.Di}"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-1, -1, 1, 1, true, true);
                c.Vote = new[] { L(Tale, "Fosco volta il foglio dei conti, e dietro scrive una riga sola. L’inchiostro è viola, e lui non ha un calamaio."), L(A, "Non c’è scritto quanto devo."), L(F, "No. Dice solo a chi."), L(O, "Chi è «la Signora»?"), L(F, "Una che non passa mai a riscuotere. È questo il problema.") };
                c.Home = new[] { L(Tale, $"Sul tavolo {R.Di} le monete ci sono tutte. Sono vecchie, e fredde."), L(G, "Da dove vengono?"), L(F, "Erano in giro."), L(Tale, $"{R.name} le mette via. La notte, dal cassetto, si sente un piccolo rumore di zampe.") };
                c.Outcome = $"{X.name} non deve più niente {R.Ad}. Ha già dimenticato a chi deve, invece, ed è meglio così.";
            })
        };
        protected override int Own(PhaseOneState s) => s.bond + s.nello >= 0 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Altro creditore", "Creditore paziente");
        protected override (string, string) FightWords => ("Mettetevi in fila! C’è prima il debito di prima!", "Volevano essere pagati. Adesso siamo pari.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(Tale, "Dalla strada arrivano altri tre. Anche loro hanno un foglio, e la cifra è più grande."), L("bandito", $"{X.name} deve anche a noi."), L(O, "A quanti devi?"), L(A, "Voi quanti ne vedete?")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "Il foglio si piega da solo, e sparisce nella manica di Fosco."), L(O, "Hai firmato per conto di chi?"), L(F, "Non mi ricordo di aver firmato.") }
            : new[] { L(Tale, "Il foglio dei conti è finito nel fuoco. È il primo fuoco che accendono qui."), L(F, "Scalda bene."), L(O, "I debiti bruciano sempre bene. È spegnerli che è difficile.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }
}
