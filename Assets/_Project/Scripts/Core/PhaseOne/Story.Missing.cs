using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Qualcuno è sparito, e in realtà è scappato: a casa aveva già il futuro apparecchiato.</summary>
    internal sealed class Runaway : Story
    {
        public override string Truth => "scappato";
        public override Fact Fact => Fact.Missing;
        public override string[] Places => new[] { "strada", "bosco" };
        public override string[] Blames => new[] { "goblin", "banditi", "stranieri" };
        public override string Title => $"{Up(Kin)} {Who.Of_}";
        protected override string Notice => $"È sparit{Ko} da tre giorni {Where}. {Up(Who.The)} dà la colpa {Blamed}.";
        protected override string Worse => "Sotto, con un’altra penna: «chi l’ha vist" + Ko + " si vergogni».";
        public override string TooLate => $"{Up(Kin)} {Who.Of_} non è più tornat{Ko}. Dicono che scriva, ma che scriva poco.";

        public override (string, string, string) Arriving => (O, "Nessuna traccia di lotta.", "Allora posso camminare davanti.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "C’è un fuoco spento, coperto di terra per bene. Accanto, un torsolo di mela e una fila di sassi in ordine di grandezza."),
            new Line(O, "Chi viene rapito non mette in fila i sassi."), new Line(F, "Io sì. Mi calma."), new Line(N, "Qui ha dormito una persona sola. Da sola, voglio dire."),
            new Line(Tale, "Le orme riprendono più avanti. Non corrono.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Vai piano, caro. Non spaventare chi ha appena smesso di avere paura.»", Note = "Gli hai fatto seguire le orme in silenzio", Then = new[] { new Line(F, "Cammino come un gatto."), new Line(O, "Come un gatto con gli stivali. Va bene lo stesso.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Fruga nella cenere. La gente ci brucia quello che non vuole dire.»", Note = "Gli hai fatto trovare la lettera nella cenere", Then = new[] { new Line(F, "Mezza lettera. «Non cercatemi, sto bene, il pane l’ho preso io»."), new Line(O, $"Non l’hanno rapit{Ko}. Se n’è andat{Ko}."), new Line(N, "E ha confessato il pane. È una brava persona.") } },
            new Clue { Skill = Skill.Persuasione, Text = "«Chiama forte. Se vuole farsi trovare, risponde.»", Note = "Gli hai fatto chiamare ad alta voce", Then = new[] { new Line(F, "Siamo amici! Più o meno! Dipende da chi ci paga!"), new Line(Tale, "Non risponde nessuno. Però qualcuno, più lontano, si è fermato ad ascoltare.") } }
        };

        public override string Found => KinId;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"{Up(Kin)} {Who.Of_} sta cucendo uno zaino. Quando {Klo} trovano non scappa: sospira."), new Line(KinId, "Vi manda a casa mia, vero?"),
            Knows(s) ? new Line(F, "Abbiamo letto la lettera. Metà.") : new Line(O, "Ci hanno detto che ti avevano rapit" + Ko + "."),
            new Line(KinId, $"Rapit{Ko}! Per ammettere che me ne sono andat{Ko} dovrebbe chiedersi perché."), new Line(O, "E perché?"),
            new Line(KinId, "Perché so già che faccia avrò a cinquant’anni. È appesa in cucina.")
        };
        protected override Line Question => new Line(O, "Se non torna, noi non siamo pagati. Lo dico e basta. Fosco?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Riportal" + Ko + " a casa. La strada resta dov’è.»", Note = $"Hai voluto che riportassero {Kin} {Who.Of_}", Regard = 2, Nello = -1, Returns = true,
                Vote = new[] { new Line(F, "Torna a dirglielo in faccia. Poi, se vuoi, scappi meglio."), new Line(KinId, "È il consiglio peggiore che mi abbiano mai dato."), new Line(O, "Però ha ragione. Capita.") },
                Home = new[] { new Line(G, "Dov’eri?"), new Line(KinId, "Fuori."), new Line(Tale, "Restano a guardarsi. Poi qualcuno sposta una sedia, e l’altro ci si siede."), new Line(F, "È andata bene?"), new Line(O, "È andata. Il bene arriva dopo, se arriva.") },
                Outcome = $"{Up(Kin)} {Who.Of_} è tornat{Ko} a casa. Lo zaino è ancora vicino alla porta."
            },
            new Close
            {
                Skill = Skill.Furtivita, Text = "«Lascial" + Ko + " andare, tesoro. Tu non hai potuto.»", Note = $"Hai voluto che lasciassero andare {Kin} {Who.Of_}", Devotion = 1, Regard = -1, Nello = 1, Pay = 0.3f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Noi non abbiamo trovato nessuno. Siamo famosi per questo."), new Line(KinId, "Perché lo fate?"), new Line(F, "Perché una volta anch’io volevo andarmene. Credo. Non me lo ricordo.") },
                Home = new[] { new Line(F, $"Non l’abbiamo trovat{Ko}."), new Line(G, "Però state mentendo."), new Line(F, "Sì."), new Line(G, "Sta bene?"), new Line(N, "Sì."), new Line(Tale, "Non fa altre domande. Paga quello che ha in tasca, che è poco.") },
                Outcome = $"{Up(Kin)} {Who.Of_} se n’è andat{Ko} per la sua strada. A casa lo sanno, e non lo dicono."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Di" + (Who.KinFem ? "lle" : "gli") + " che di notte non sarà mai sol" + Ko + ". Ci penso io.»", Kind = "Tenta", Cost = 1, Power = 3, Note = $"Hai promesso i tuoi sogni {(Who.KinFem ? "alla" : "al")} giovane in fuga", Bond = -1, Regard = -1, Pay = 0.3f, Leaves = true,
                Vote = new[] { new Line(F, "C’è una signora che... Quando dormi, non sarai mai sol" + Ko + "."), new Line(KinId, "È una minaccia?"), new Line(F, "Me lo sono chiesto anch’io."), new Line(Tale, "Un filo " + (Who.KinFem ? "le" : "gli") + " resta sulla manica. Non lo scuote via.") },
                Home = new[] { new Line(G, "Niente?"), new Line(F, "Niente. Però ha buoni sogni. Cioè: avrà. Spero."), new Line(O, "Fosco, cammina.") },
                Outcome = $"{Up(Kin)} {Who.Of_} è lontan{Ko}, e dorme benissimo. Troppo."
            }
        };
        protected override int Own(PhaseOneState s) => s.devotion >= 2 ? 1 : 0;

        protected override List<Fighter> Foes() => Gang("Uomo con la corda", "Uomo con il sacco");
        protected override (string, string) FightWords => ("Noi qui non c’entriamo. Se volete ce ne andiamo. No?", "La corda la tengo io. Non si sa mai.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Dagli alberi escono degli uomini con una corda e un sacco. Chi viaggia da solo, sulla strada, ha un prezzo."), new Line("bandito", $"Eccol{Ko}. Ve l’avevo detto che dormiva qui."),
            new Line(KinId, "Ecco. Adesso è un rapimento."), new Line(O, "Mettiti dietro a me. E guarda come si fa a non tornare a casa.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            Peaceful(s) ? new Line(Tale, $"{Up(Kin)} {Who.Of_} chiude lo zaino, saluta, e si volta due volte. La terza no.") : new Line(KinId, "Se eravate in ritardo di un’ora, la bugia di casa mia diventava vera."),
            new Line(O, "Io avevo la sua età. Sono uscita a prendere l’acqua."), new Line(F, "E poi?"), new Line(O, "E poi l’acqua era lontana.")
        };
    }

    /// <summary>È sparito perché si è fatto male, e si vergogna del motivo.</summary>
    internal sealed class Broken : Story
    {
        public override string Truth => "ferito";
        public override Fact Fact => Fact.Missing;
        public override string[] Places => new[] { "bosco", "pascoli" };
        public override string[] Blames => new[] { "lupi", "goblin", "strega" };
        public override string Title => "Uscire e non tornare";
        protected override string Notice => $"{Up(Kin)} {Who.Of_} è uscit{Ko} due sere fa {Where}. In paese danno la colpa {Blamed}, e intanto nessuno va a vedere.";
        protected override string Worse => "Qualcuno ha aggiunto: «portate una barella». Qualcun altro ha cancellato.";
        public override string TooLate => $"{Up(Kin)} {Who.Of_} l’hanno trovat{Ko} i cacciatori. Tardi. In paese parlano piano, quando passate.";

        public override (string, string, string) Arriving => (O, "Sangue. Poco. Vecchio.", "Preferivo quando non c’era niente.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "C’è un ramo spezzato molto in alto, e sotto un cestino rovesciato. Le orme arrivano fin lì con due piedi, e ripartono con uno."),
            new Line(F, "Da qui in poi saltava."), new Line(O, "Da qui in poi strisciava. Ma se vuoi credere che saltasse, va bene."), new Line(Tale, "Attorno ci sono altre orme, più piccole, con le unghie. Girano larghe. Aspettano.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Sottovento, tesoro. Chi aspetta ha il naso buono.»", Note = "Gli hai fatto prendere i lupi sottovento", Then = new[] { new Line(F, "Come si fa a sapere dov’è il vento?"), new Line(O, "Se senti il tuo odore, è dalla parte sbagliata.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Guarda cosa c’è in cima al ramo.»", Note = "Gli hai fatto guardare in cima al ramo", Then = new[] { new Line(Tale, "Lassù c’è un nido. Dentro, tra le uova, un anello legato a un nastro."), new Line(F, "L’ha messo lì apposta. E poi è cadut" + Ko + "."), new Line(N, "Voleva farlo trovare a qualcuno. È la cosa più scema e più bella che ho visto da mesi.") } },
            new Clue { Skill = Skill.Intimidire, Text = "«Fate chiasso. Le bestie contano le voci.»", Note = "Gli hai fatto fare chiasso contro i lupi", Then = new[] { new Line(F, "Siamo in venti! Venti e mezzo!"), new Line(Tale, "Una delle orme più fresche se ne va. Le altre no.") } }
        };

        public override string Found => KinId;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"{Up(Kin)} {Who.Of_} è sedut{Ko} contro una roccia, con un bastone in mano e una gamba che punta dalla parte sbagliata."), new Line(KinId, "Se siete lupi, siete vestiti benissimo."),
            new Line(N, "Non ti muovere. Ho le bende. Ho anche delle preghiere, ma le bende funzionano sempre."), Knows(s) ? new Line(F, "Abbiamo visto l’anello. Nel nido.") : new Line(O, "Cosa ci facevi qui di notte?"),
            new Line(KinId, "Non lo dite in paese. Vi prego. Dite che erano dieci goblin."), new Line(O, "Sei cadut" + Ko + " da un albero."), new Line(KinId, "Dieci goblin grossi.")
        };
        protected override Line Question => new Line(N, "La gamba la sistemo. L’orgoglio non so. Fosco, cosa diciamo a casa?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Persuasione, Text = "«La verità. Una risata guarisce prima di una bugia.»", Note = "Hai voluto che dicessero la verità sull’albero", Regard = 1, Bond = 1, Returns = true,
                Vote = new[] { new Line(F, "Diciamo che sei cadut" + Ko + ". Però da un albero altissimo."), new Line(KinId, "Quanto alto?"), new Line(F, "Quanto vuoi.") },
                Home = new[] { new Line(G, "Un albero."), new Line(KinId, "Altissimo."), new Line(Tale, $"{Up(Who.The)} ride finché non deve sedersi. Poi piange un po’, ma dando la colpa al ridere."), new Line(N, "È la medicina migliore. Dopo le bende.") },
                Outcome = $"{Up(Kin)} {Who.Of_} è tornat{Ko} a casa su una barella, e in paese gli alberi adesso si salutano."
            },
            new Close
            {
                Skill = Skill.Inganno, Text = "«Dieci goblin, caro. Tieni il segreto: i segreti si pagano.»", Note = "Hai fatto tenere il segreto della caduta", Regard = 1, Nello = -1, Pay = 1.6f, Returns = true,
                Vote = new[] { new Line(F, "Erano dodici. Se dobbiamo mentire, facciamolo bene."), new Line(KinId, "Siete degli eroi."), new Line(N, "Siamo dei bugiardi con le bende.") },
                Home = new[] { new Line(G, "Dodici goblin!"), new Line(F, "Grossi."), new Line(Tale, $"{Up(Who.The)} mette sul tavolo il doppio di quello che aveva promesso. Nello guarda per terra."), new Line(N, "Dodici mi sembrano tanti, Fosco. Bastavano tre.") },
                Outcome = $"In paese raccontano di {Kin} {Who.Of_} e dei dodici goblin. Ogni volta sono di più."
            },
            new Close
            {
                Skill = Skill.Intuizione, Text = "«Mando un sogno a chi doveva trovare l’anello. Voglio vedere come va a finire.»", Kind = "Mostrati", Cost = 1, Power = 3, Note = "Hai mandato un sogno a chi doveva trovare l’anello", Nello = 1, Returns = true,
                Vote = new[] { new Line(F, "Non dico niente a nessuno. Però credo che stanotte qualcuno sognerà un nido."), new Line(KinId, "Come fai a..."), new Line(F, "Conosco una persona. Diciamo persona.") },
                Home = new[] { new Line(Tale, $"Davanti alla porta {Who.Of_} c’è già qualcuno che aspetta. Ha un anello al dito, un nastro nei capelli e le ginocchia sbucciate."), new Line(G, "Ma chi è?"), new Line(KinId, "Uno dei goblin."), new Line(F, "Ha funzionato. Non funziona mai niente.") },
                Outcome = $"Qualcuno ha sognato un nido, ed è salit{Ko} a guardare. In paese preparano una festa."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond >= 1 ? 0 : 1;

        protected override List<Fighter> Foes() => Pack();
        protected override (string, string) FightWords => ("Lui non corre. Io sì. Fate voi i conti.", "Dieci goblin. Grossi. Va bene, lupi.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Le orme con le unghie hanno smesso di girare larghe."), new Line(KinId, "Sono due notti che vengono a vedere se dormo."), new Line(O, "Stanotte trovano qualcuno di sveglio.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(N, "Mordi questo. Conto fino a tre."), new Line(Tale, "Nello tira all’uno. Si sente un rumore, poi un silenzio, poi una parolaccia molto vecchia."), new Line(F, "Avevi detto tre."), new Line(N, "Se dico tre si preparano. È peggio.")
        };
    }

    /// <summary>L'hanno rapito davvero, per una volta. Il problema è chi ha indicato la casa.</summary>
    internal sealed class Kidnapped : Story
    {
        public override string Truth => "rapito";
        public override Fact Fact => Fact.Missing;
        public override string[] Places => new[] { "strada", "pascoli", "bosco" };
        public override string[] Blames => new[] { "spiriti", "strega" };
        public override string Title => "Una lettera senza firma";
        protected override string Notice => $"{Up(Who.The)} cerca {Kin}. C’è anche una lettera, scritta male, con una cifra scritta benissimo. In giro però danno la colpa {Blamed}, che di solito non scrive.";
        protected override string Worse => "Accanto è comparsa una seconda lettera. La cifra è più alta, la scrittura è peggiorata.";
        public override string TooLate => $"{Up(Who.The)} ha pagato il riscatto vendendo la casa. Il foglio l’ha tolto da sé.";
        public override int Pay => base.Pay + (base.Pay < 3 ? 1 : 0);

        public override (string, string, string) Arriving => (O, "Quattro uomini. Un sacco che scalcia.", "Chi scalciava? Il sacco?");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Le orme sono di stivali buoni, e vanno tutte nella stessa direzione. Ogni venti passi c’è un bottone."), new Line(N, "Qualcuno si sta staccando i bottoni apposta. Che testa!"),
            new Line(F, "Sono sette. Speriamo che avesse la camicia lunga."), new Line(Tale, "L’ultimo bottone è vicino a un bivio. Da una parte il fumo di un fuoco, dall’altra un sentiero che gira attorno.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Il sentiero, caro. I rapitori guardano sempre la strada.»", Note = "Gli hai fatto girare attorno ai rapitori", Then = new[] { new Line(O, "Buona idea. Di chi è?"), new Line(F, "Mia. Credo.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Guarda meglio la lettera. L’inchiostro.»", Note = "Gli hai fatto riconoscere l’inchiostro della lettera", Then = new[] { new Line(F, "È violetto. In paese ce l’ha solo chi ci ha dato il foglio da firmare."), new Line(O, "Quello che tiene i conti in bacheca?"), new Line(F, "Quello. Sapeva quanto poteva pagare. Al soldo.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Fatti vedere, tesoro. Uno solo che viene a contrattare non spaventa nessuno.»", Note = "Hai mandato Fosco avanti a contrattare", Then = new[] { new Line(F, "Vado io? Da solo? Con questa faccia?"), new Line(O, "È la faccia giusta. Sembri uno che ha già perso.") } }
        };

        public override string Found => KinId;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"{Up(Kin)} {Who.Of_} è legat{Ko} a un palo e parla senza fermarsi. Quello che fa la guardia si tiene le orecchie."), new Line("bandito", "Avete i soldi? Vi prego, ditemi che avete i soldi."),
            new Line(KinId, "Ha sbagliato anche il nodo. Glielo sto spiegando da ieri."), Knows(s) ? new Line(F, "Sappiamo chi vi ha detto dove abitava. L’inchiostro è violetto.") : new Line(O, "Chi vi ha detto quanto chiedere?"),
            new Line("bandito", "Gente. In paese c’è sempre qualcuno che sa far di conto."), new Line(Tale, "Gli altri stanno tornando. Si sentono ridere, giù per il sentiero.")
        };
        protected override Line Question => new Line(O, "Adesso, prima che arrivino. Come la chiudiamo?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.RapiditaDiMano, Text = "«Liberat" + (Who.KinFem ? "ela" : "elo") + " e basta. Poi in paese si fanno i nomi.»", Note = "Hai voluto che facessero i nomi in paese", Regard = 2, Bond = 1, Returns = true,
                Vote = new[] { new Line(F, "Riportiamo a casa te, i bottoni, e un nome."), new Line(KinId, "I bottoni sono sette."), new Line(F, "Sette. Li ho contati anch’io.") },
                Home = new[] { new Line(KinId, "Sto bene. Ho anche insegnato un nodo."), new Line(Tale, "Quello che teneva i conti in bacheca oggi non è venuto. Ha lasciato la penna, il calamaio violetto e la porta aperta."), new Line(G, "Gli ho anche fatto gli auguri, a primavera."), new Line(O, "Gli auguri non si possono riprendere. Ci ho provato.") },
                Outcome = $"{Up(Kin)} {Who.Of_} è a casa. Chi aveva indicato la porta è scappato dalla sua."
            },
            new Close
            {
                Skill = Skill.Inganno, Text = "«Il riscatto prendetelo voi. A lui non cambia niente.»", Note = "Hai suggerito di tenersi il riscatto", Bond = -1, Nello = -2, Regard = -1, Pay = 2.2f, PeaceIfKnown = true, Returns = true,
                Vote = new[] { new Line(F, "Facciamo a metà. Voi tenete la metà che avete già, noi quella che ci danno in paese."), new Line("bandito", "E noi che ci guadagniamo?"), new Line(F, "Che vi riprendiamo " + (Who.KinFem ? "lei" : "lui") + "."), new Line("bandito", "Ci sto. Ci sto subito.") },
                Home = new[] { new Line(G, "Avete dovuto pagare?"), new Line(F, "Tutto. Fino all’ultima moneta."), new Line(KinId, "Io veramente..."), new Line(N, "Io vado fuori."), new Line(Tale, "Nello resta fuori fino a sera. Quando rientra non chiede quanto c’è nella borsa.") },
                Outcome = $"{Up(Kin)} {Who.Of_} è a casa, e il riscatto è nella borsa di Fosco. Nello lo sa."
            },
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Quello con il calamaio lascialo a me. Dormirà pochissimo.»", Kind = "Spaventa", Cost = 1, Devotion = -1, Power = 3, Note = "Ti sei presa chi aveva indicato la casa", Regard = 1, Returns = true,
                Vote = new[] { new Line(F, "Chi vi ha fatto il nome non lo denunciamo. Lo... lo cerca una signora."), new Line("bandito", "È peggio?"), new Line(F, "Io glielo chiederei a lui, tra una settimana.") },
                Home = new[] { new Line(G, "Siete arrivati in tempo!"), new Line(Tale, "In fondo alla piazza un uomo con le dita violette guarda la scena. Ha gli occhi rossi. Appena sbatte le palpebre, trasalisce."), new Line(O, "Quello sta male."), new Line(F, "Non dorme bene. Così ho sentito.") },
                Outcome = "In paese c’è un uomo con le dita violette che ha paura di chiudere gli occhi. Fa tutto quello che sogna."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond <= -2 ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Thug("bandito1", "Rapitore", 16, "compare"), Bestiary.Thug("bandito2", "Rapitore stanco", 14, "compare-zitto"), Bestiary.Archer("arciere1", "Rapitrice", 11, "balestriera"), Bestiary.Bandit("bandito3", "Quello del nodo", 10) };
        protected override (string, string) FightWords => ("Siamo qui per il pagamento. Quale? Bella domanda.", "Il nodo era davvero sbagliato.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Gli altri arrivano con la cena. Vedono il palo, vedono i tre, e posano la pentola con molta cura."), new Line("bandito", "Allora niente soldi."), new Line(KinId, "Ve l’avevo detto che andava così. Al primo giorno, ve l’avevo detto."), new Line(O, "Giù la testa.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            Peaceful(s) ? new Line(Tale, "I rapitori salutano con la mano. Uno dice «buona fortuna», e guarda " + (Who.KinFem ? "la ragazza" : "il ragazzo") + ".") : new Line(Tale, "La pentola è rimasta in piedi. Dentro c’è uno stufato onesto."),
            new Line(KinId, "Adesso vi racconto tutto dall’inizio."), new Line(O, "Quant’è lunga la strada?"), new Line(F, "Abbastanza.")
        };
    }

    /// <summary>Dorme in un bozzolo della Tessitrice, che se n'era dimenticata.</summary>
    internal sealed class Asleep : Story
    {
        public override string Truth => "bozzolo";
        public override Fact Fact => Fact.Missing;
        public override string[] Places => new[] { "bosco", "santuario" };
        public override string[] Blames => new[] { "strega", "goblin", "spiriti" };
        protected override bool HerFault => true;
        public override string Title => "Chi dorme troppo";
        protected override string Notice => $"{Up(Kin)} {Who.Of_} si è addormentat{Ko} {Where}, e la mattina non c’era più. In paese danno la colpa {Blamed}.";
        protected override string Worse => "Qualcuno ha disegnato un ragno in un angolo. Non è un disegno minaccioso: sorride.";
        public override string TooLate => $"{Up(Kin)} {Who.Of_}: in paese ne parlano ormai come di chi è morto. Tu sai che non è vero, e sai anche dov’è.";
        public override int Fear => 1;

        public override (string, string, string) Arriving => (O, "Ragnatele. Grosse.", "Casa. Cioè, no. Ho detto casa?");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Tra i tronchi ci sono dei fili bianchi, tesi bene. Tu questo lavoro lo riconosci."), new Line(N, "Che ragno fa una cosa così?"), new Line(F, "Uno grande. E ordinato."),
            new Line(M, "Ah. Sì. Potrei averlo lasciato qui io, e poi essermi distratta."), new Line(Tale, "Fosco si ferma con un piede a mezz’aria. Gli altri non hanno sentito niente.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Non toccare i fili, tesoro. Suonano.»", Note = "Gli hai insegnato a passare tra i tuoi fili", Then = new[] { new Line(F, "Mettete i piedi dove li metto io."), new Line(O, "E tu come fai a saperlo?"), new Line(F, "Li sento sotto le unghie. Non chiedere.") } },
            new Clue { Skill = Skill.Arcano, Text = "«Segui quello più spesso. Porta sempre alla dispensa.»", Note = "Gli hai detto qual era il filo giusto", Then = new[] { new Line(F, "Questo. Porta alla... Porta di là."), new Line(O, "Stavi per dire un’altra parola."), new Line(F, "Era una brutta parola.") } },
            new Clue { Skill = Skill.Atletica, Text = "«Tagliateli pure. Ne ho altri.»", Note = "Hai lasciato che tagliassero i tuoi fili", Then = new[] { new Line(Tale, "Ottavia taglia. Ogni filo che cade fa una nota, e Fosco fa la stessa smorfia ogni volta."), new Line(N, "Ti fanno male?"), new Line(F, "No. È come quando qualcuno dice il tuo nome in un’altra stanza.") } }
        };

        public override string Found => KinId;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Nel bozzolo c’è {Kin} {Who.Of_}. Sorride, con i pugni chiusi, come i bambini."), new Line(N, "Respira! Dorme e basta."), new Line(O, "Tiralo fuori. Subito."),
            new Line(Tale, "Fosco posa una mano sulla seta. È tiepida. È la stessa della sua."), new Line(F, "Se si sveglia di colpo si spaventa. Io mi sono spaventato."), new Line(O, "Tu?")
        };
        protected override Line Question => new Line(F, "Voglio dire... mi immagino. Cosa faccio?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Medicina, Text = "«Svegliat" + (Who.KinFem ? "ela" : "elo") + ". Ho già mangiato.»", Note = $"Hai restituito {Kin} {Who.Of_}", Devotion = 1, Regard = 2, Nello = 1, Returns = true, Power = 1,
                Vote = new[] { new Line(Tale, "Fosco taglia la seta con due dita. Piano, dal lato giusto, senza cercarlo."), new Line(KinId, "Che ore sono?"), new Line(O, "Tardi."), new Line(N, "Come hai fatto a non sbagliare?"), new Line(F, "Fortuna.") },
                Home = new[] { new Line(KinId, "Ho fatto un sogno bellissimo. C’era una signora con tante mani."), new Line(G, "Tante quante?"), new Line(KinId, "Abbastanza."), new Line(Tale, "Ottavia guarda Fosco. Fosco guarda una nuvola.") },
                Outcome = $"{Up(Kin)} {Who.Of_} è a casa. Dice che era più comodo prima."
            },
            new Close
            {
                Skill = Skill.Inganno, Text = "«Lascial" + Ko + " dormire ancora un po’. È quasi finit" + Ko + ".»", Note = $"Hai tenuto per te {Kin} {Who.Of_}", Devotion = -1, Bond = -1, Nello = -2, Regard = -2, Pay = 0, Power = 4,
                Vote = new[] { new Line(F, "È troppo tardi. Se " + Klo + " svegliamo muore."), new Line(N, "Respira benissimo!"), new Line(F, "È troppo tardi, Nello."), new Line(Tale, "È la prima volta che mente senza balbettare. Se ne accorge anche lui.") },
                Home = new[] { new Line(F, $"Non l’abbiamo trovat{Ko}."), new Line(G, "Nemmeno un segno?"), new Line(F, "No."), new Line(Tale, "Nello tiene gli occhi bassi. Ottavia no: li tiene su Fosco."), new Line(O, "Un giorno questa cosa me la racconti.") },
                Outcome = $"{Up(Kin)} {Who.Of_} dorme ancora. Ogni notte ti arriva un sogno in più."
            },
            new Close
            {
                Skill = Skill.Arcano, Text = "«Svegliat" + (Who.KinFem ? "ela" : "elo") + " tu, da dentro. Fagli vedere come si esce.»", Kind = "Mostrati", Cost = 1, Power = 3, Devotion = 2, Note = "Hai mandato Fosco nel sogno di un altro", Regard = 1, Bond = 1, Returns = true,
                Vote = new[] { new Line(Tale, "Fosco chiude gli occhi. Per un minuto respirano insieme, lui fuori e l’altr" + Ko + " dentro."), new Line(KinId, "C’eri tu. Mi hai detto di spingere."), new Line(F, "Con i gomiti. Funziona meglio con i gomiti."), new Line(O, "Fosco. Siediti. Sei bianco."), new Line(F, "Più del solito?") },
                Home = new[] { new Line(KinId, "È stato lui. È entrato e mi ha portat" + Ko + " fuori."), new Line(G, "Entrato dove?"), new Line(F, "Nel bosco."), new Line(O, "Nel bosco. Certo.") },
                Outcome = $"Fosco ha tirato fuori {Kin} {Who.Of_} da un sogno. Adesso sa di poterlo fare."
            }
        };
        protected override int Own(PhaseOneState s) => s.devotion <= -3 || s.devotion >= 2 ? 2 : 0;

        protected override List<Fighter> Foes() => Goblins();
        protected override (string, string) FightWords => ("Quella non è da mangiare. Ve lo dico per esperienza.", "Goblin golosi. Non l’avevo ancora visto.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Dalle ombre arrivano dei goblin con i cucchiai. Hanno trovato il bozzolo prima di loro, e stavano aspettando che maturasse."), new Line(F, "Pensano che sia un frutto."), new Line(O, "Allora gli spieghiamo che è una persona. Con calma. Con questa.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "I fili rimasti si muovono, anche se non c’è vento."), new Line(N, "Chi l’ha fatto torna, secondo voi?"), new Line(F, "Credo che non se ne sia mai andata."), new Line(M, "Che cosa carina da dire.")
        };
    }
}
