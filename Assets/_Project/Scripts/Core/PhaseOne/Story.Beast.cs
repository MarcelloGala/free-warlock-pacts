using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>La bestia difende i piccoli: qualcuno le ha costruito un recinto sopra la tana.</summary>
    internal sealed class Mother : Story
    {
        public override string Truth => "cuccioli";
        public override Fact Fact => Fact.Beast;
        public override string[] Places => new[] { "bosco", "pascoli" };
        public override string[] Blames => new[] { "lupi", "strega" };
        public override string Title => "I denti nel recinto";
        protected override string Notice => $"Di notte qualcosa salta il recinto {Who.Of_}, {Where}. Non mangia niente: morde e se ne va. {Up(Who.The)} dà la colpa {Blamed}, e paga a pelliccia.";
        protected override string Worse => "Una riga nuova dice che stavolta ha morso un cane. Il cane sta bene. Il cane non vuole più uscire.";
        public override string TooLate => $"{Up(Who.The)} ha dato fuoco alla macchia. La bestia non si è più vista. Nemmeno i passeri.";

        public override (string, string, string) Arriving => (O, "Il recinto è nuovo.", "I morsi pure.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Il recinto è di legno fresco. È stato morso in un punto solo, sempre lo stesso, vicino a terra."), new Line(O, "Se voleva le bestie saltava dall’altra parte. Lì è basso."),
            new Line(F, "Quindi non vuole entrare."), new Line(N, "O vuole entrare proprio lì."), new Line(Tale, "Sotto le assi rotte la terra è smossa, e c’è un buco largo quanto un braccio.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Aspettate che esca. Le madri escono sempre alla stessa ora.»", Note = "Gli hai fatto aspettare l’ora giusta", Then = new[] { new Line(F, "Come fai a sapere che è una... Niente. Aspettiamo."), new Line(Tale, "Al tramonto un’ombra passa, e i tre le vanno dietro senza farsi sentire.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Metti l’orecchio nel buco, caro.»", Note = "Gli hai fatto sentire i cuccioli sotto il recinto", Then = new[] { new Line(F, "Piange. Sono in tre. No, quattro."), new Line(N, "Ci hanno costruito il recinto sopra la tana! Vuole solo tornare in casa sua."), new Line(O, "E morde l’unica porta che trova.") } },
            new Clue { Skill = Skill.Intimidire, Text = "«Battete sulle assi. Se è lì sotto, si presenta.»", Note = "Gli hai fatto battere sulle assi del recinto", Then = new[] { new Line(Tale, "Ottavia batte tre volte. Dal folto rispondono in tanti, e uno scappa."), new Line(F, "Ha risposto una famiglia intera.") } }
        };

        public override string Found => "lupo";
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "È una lupa grigia, magra, con il muso scorticato dalle assi. Si mette tra loro e la terra smossa, e non ringhia. Trema."),
            Knows(s) ? new Line(N, "Sotto ci sono i piccoli. Sono due giorni che non riesce a raggiungerli.") : new Line(N, "Perché non attacca? Sta tra noi e quel buco. C’è qualcosa là sotto."),
            new Line(O, "Il foglio dice una pelliccia."), new Line(F, "Il foglio non dice di chi.")
        };
        protected override Line Question => new Line(O, "Il resto del branco è qui attorno. Si decide adesso.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Sopravvivenza, Text = "«Il foglio dice pelliccia, tesoro. Leggi bene i contratti.»", Note = "Hai voluto la pelliccia della lupa", Regard = 1, Bond = 1, Nello = -2, Pay = 1.4f, Leaves = true, Devotion = -1,
                Vote = new[] { new Line(F, "Ho firmato. Di solito quando firmo va a finire male a me. Stavolta no."), new Line(N, "Fosco, no."), new Line(O, "Voltati, Nello.") },
                Home = new[] { new Line(G, "Bella pelliccia."), new Line(F, "Era più bella prima."), new Line(Tale, "Nello ha qualcosa che si muove sotto il mantello. Quattro cose. Nessuno gli chiede niente.") },
                Outcome = "La lupa è diventata una pelliccia. Quattro lupacchiotti hanno trovato casa in un santuario."
            },
            new Close
            {
                Skill = Skill.AddestrareAnimali, Text = "«Spostate quel recinto di tre passi. È tutto qui.»", Note = "Gli hai fatto spostare il recinto", Nello = 2, Regard = 0, Pay = 0.7f, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Tre passi. Tutto questo per tre passi."), new Line(O, "Le guerre che ho fatto io erano per due."), new Line(N, "Prendo le assi!") },
                Home = new[] { new Line(G, "Avete spostato il mio recinto."), new Line(O, "Di tre passi. Era costruito su una porta."), new Line(G, "E la pelliccia?"), new Line(F, "La sta ancora usando.") },
                Outcome = "Il recinto è tre passi più in là. La lupa passa ogni sera, guarda, e non morde."
            },
            new Close
            {
                Skill = Skill.AddestrareAnimali, Text = "«Falle vedere che i fili sono miei. Una madre capisce un’altra madre.»", Kind = "Mostrati", Cost = 1, Power = 3, Devotion = 1, Note = "Ti sei mostrata alla lupa", Regard = 1, Peace = true,
                Vote = new[] { new Line(Tale, "Fosco si inginocchia. Tra le sue dita passa un filo, e la lupa lo annusa a lungo."), new Line(M, "Anch’io ho i piccoli sotto terra, cara. Anch’io aspetto."), new Line(Tale, "La lupa abbassa la testa. Il branco, nel folto, si siede."), new Line(O, "Cosa le hai detto?"), new Line(F, "Io niente.") },
                Home = new[] { new Line(G, "Stanotte una lupa ha dormito davanti alla mia porta."), new Line(F, "Le ha dato fastidio?"), new Line(G, "Ha tenuto lontane le volpi."), new Line(Tale, $"{Up(Who.The)} paga, e non sa bene per cosa.") },
                Outcome = "Una lupa fa la guardia a una casa. Nessuno le ha chiesto per conto di chi."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond >= 3 && !Knows(s) ? 0 : 1;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Wolf("lupo1", "Lupo grigio", 13), Bestiary.Wolf("lupo2", "Lupo con un occhio", 13), Bestiary.Wolf("lupo3", "Lupo giovane", 9, "lupa") };
        protected override (string, string) FightWords => ("Bravo. Seduto. Siete in tre? Seduti.", "Avevano ragione loro. Succede spesso, a chi perde.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Il branco esce dal folto. Non sanno dei tre passi, né del contratto. Sanno che c’è gente vicino ai piccoli."), new Line(F, "Possiamo spiegare."), new Line(O, "Dopo.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, End(s) == 0 ? "Resta il buco sotto il recinto, e quello che ci piange dentro. Nello ci infila il braccio fino alla spalla." : "La lupa scende nel buco di muso, come chi entra in casa dopo un viaggio lungo."),
            new Line(N, End(s) == 0 ? "Venite. Venite, su. Io sono piccolo come voi." : "Quattro. Li ho contati dalle code."), new Line(F, "Nessuno ha mai morso un recinto per me."), new Line(O, "Nessuno ti ha mai messo in un recinto."), new Line(M, "Non ancora.")
        };
    }

    /// <summary>Il branco ha fame: i cacciatori gli hanno svuotato il bosco.</summary>
    internal sealed class Hungry : Story
    {
        public override string Truth => "fame-bestia";
        public override Fact Fact => Fact.Beast;
        public override string[] Places => new[] { "strada", "pascoli", "bosco" };
        public override string[] Blames => new[] { "strega", "lupi", "spiriti" };
        public override string Title => "I lupi in dispensa";
        protected override string Notice => $"Un branco è arrivato fin dentro la dispensa {Who.Of_}. Girano {Where}. Qualcuno dà la colpa {Blamed}, ma tutti hanno sprangato la porta.";
        protected override string Worse => "Hanno aggiunto: «adesso vengono anche di giorno».";
        public override string TooLate => "Il branco se n’è andato verso un altro paese. Lì hanno appeso un foglio uguale a questo.";

        public override (string, string, string) Arriving => (O, "Orme di lupo. Tante, e leggere.", "Leggere è una buona notizia?");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Ci sono orme dappertutto. Tra le orme, un osso di prosciutto pulito così bene che sembra lavato."), new Line(O, "Troppo leggere. Sono lupi che pesano la metà."), new Line(N, "Non sono cattivi. Sono a dieta."),
            new Line(Tale, "Più avanti il sottobosco è pieno di trappole vuote, vecchie di una stagione. Non c’è una lepre, né un verso di lepre.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Avvicinati piano. La fame ha l’orecchio fino.»", Note = "Gli hai fatto prendere il branco nel sonno", Then = new[] { new Line(F, "Se mi brontola la pancia ci scoprono."), new Line(O, "Allora falla stare zitta.") } },
            new Clue { Skill = Skill.Sopravvivenza, Text = "«Conta le trappole, caro. Di chi è quel nome sul ferro?»", Note = "Gli hai fatto leggere il nome sulle trappole", Then = new[] { new Line(F, $"C’è un marchio. È quello {Who.Of_}."), new Line(O, "Hanno preso tutte le lepri, e poi si sono stupiti dei lupi."), new Line(N, "La gente fa i conti con una mano sola.") } },
            new Clue { Skill = Skill.AddestrareAnimali, Text = "«Lancia un po’ di pane lontano. Qualcuno ci casca.»", Note = "Gli hai fatto lanciare il pane", Then = new[] { new Line(F, "Era il mio pranzo."), new Line(Tale, "Un’ombra si stacca dal gruppo e corre dietro al pane. Le altre restano, e adesso sanno che ce n’era.") } }
        };

        public override string Found => "lupo";
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "Il capobranco è vecchio, e gli si contano le costole. Li guarda come si guarda l’ultimo piatto."), new Line(F, "Conosco quello sguardo. Ce l’avevo io la prima mattina."),
            Knows(s) ? new Line(O, "Gli hanno svuotato il bosco, e poi hanno messo il foglio.") : new Line(O, "Se scappano, tornano. Se restano, pure."), new Line(N, "Nella borsa abbiamo la spesa di una settimana.")
        };
        protected override Line Question => new Line(O, "La nostra spesa, Nello. Fosco, digli che è la nostra spesa.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Atletica, Text = "«Hanno perso la partita. Finiscila in fretta, almeno questo.»", Note = "Hai voluto che finissero il branco", Regard = 2, Bond = 1, Nello = -1, Pay = 1.2f, Leaves = true,
                Vote = new[] { new Line(F, "Fame noi, fame loro. Ha ragione chi ha la spada."), new Line(O, "Non ha ragione. Ha la spada."), new Line(N, "È diverso, sì. Grazie di averlo detto.") },
                Home = new[] { new Line(G, "Adesso si dorme."), new Line(O, "Le vostre trappole sono vuote."), new Line(G, "Lo so. Non c’è più niente da prendere."), new Line(F, "L’avevamo notato. Anche i lupi.") },
                Outcome = "Il branco non c’è più, e nemmeno le lepri. Il bosco è silenziosissimo."
            },
            new Close
            {
                Skill = Skill.AddestrareAnimali, Text = "«Dagli la spesa e portali lontano. Un favore a una bestia vale doppio.»", Note = "Hai fatto dare la spesa ai lupi", Bond = -1, Nello = 2, Pay = 0.8f, PeaceIfKnown = true,
                Vote = new[] { new Line(F, "Addio, formaggio."), new Line(O, "Non il formaggio."), new Line(Tale, "Il vecchio lupo prende il formaggio dalle mani di Fosco con una delicatezza offensiva."), new Line(N, "Di là dal passo c’è ancora selvaggina. Li porto io, con le salsicce.") },
                Home = new[] { new Line(G, "E non torneranno?"), new Line(N, "Non se lasciate stare le lepri per un anno."), new Line(G, "Un anno!"), new Line(O, "Oppure tornano. E noi per allora saremo altrove, con il formaggio.") },
                Outcome = "I lupi sono di là dal passo. Ottavia non ha ancora perdonato il formaggio."
            },
            new Close
            {
                Skill = Skill.AddestrareAnimali, Text = "«Lascia che abbiano fame. Ma solo di quello che dico io.»", Kind = "Spaventa", Cost = 1, Power = 3, Devotion = -1, Note = "Hai legato il branco a un filo", Regard = 0, Bond = -1,
                Vote = new[] { new Line(Tale, "Un filo si tende dalla mano di Fosco al collo del vecchio lupo. Il lupo si siede."), new Line(F, "È come me. Uguale."), new Line(O, "Cosa hai fatto?"), new Line(F, "Gli ho trovato un padrone. Non so se è una bella cosa.") },
                Home = new[] { new Line(G, "Li sento ancora, la notte. Ma non entrano."), new Line(F, "Fanno la guardia."), new Line(G, "A chi?"), new Line(Tale, "Fosco beve, così non deve rispondere.") },
                Outcome = "Il branco gira ancora attorno al paese. Non entra e non se ne va: aspetta."
            }
        };
        protected override int Own(PhaseOneState s) => s.nello > s.bond ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Wolf("lupo1", "Lupo vecchio", 12), Bestiary.Wolf("lupo2", "Lupa magra", 11, "lupa"), Bestiary.Wolf("lupo3", "Lupo magro", 10), Bestiary.Wolf("lupo4", "Lupo magrissimo", 8) };
        protected override (string, string) FightWords => ("Io sono tutto osso. Ve lo giuro. Ottavia invece mangia.", "Avevamo fame uguale. Noi avevamo Ottavia.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, End(s) == 0 ? "Il vecchio lupo capisce prima degli altri. Alza il muso, e il resto del branco arriva." : "Il vecchio lupo ha capito. Gli altri no: hanno sentito solo l’odore delle borse."), new Line(O, "Schiena contro schiena. Nello, le salsicce in mezzo."), new Line(F, "Le salsicce sono protette meglio di me.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "Quando è finita Fosco si siede e guarda le trappole vuote. Le chiude una per una con un bastone."), new Line(N, "Perché?"), new Line(F, "Perché se passo di qui da morto non voglio inciamparci."), new Line(O, "Succede più spesso di quanto dovrebbe.")
        };
    }

    /// <summary>Qualcuno aizza la bestia, e poi vende la protezione.</summary>
    internal sealed class Tamed : Story
    {
        public override string Truth => "aizzata";
        public override Fact Fact => Fact.Beast;
        public override string[] Places => new[] { "strada", "bosco" };
        public override string[] Blames => new[] { "strega", "lupi" };
        private const string T = "domatore";
        public override string Title => "La bestia puntuale";
        protected override string Notice => $"Ogni sette giorni, alla stessa ora, una bestia assalta la porta {Who.Of_}. Poi torna {Where}. {Up(Who.The)} dà la colpa {Blamed}. Un signore gentile ha già offerto un rimedio, ma costa caro.";
        protected override string Worse => "«Ogni sette» è stato corretto in «ogni tre».";
        public override string TooLate => $"{Up(Who.The)} paga il signore gentile tutte le settimane. La bestia non si vede più, e il signore ha comprato un cappello.";

        public override (string, string, string) Arriving => (O, "Le orme seguono la strada. Tengono la destra.", "Una bestia educata.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Accanto alle zampate ci sono impronte di stivali. Camminano insieme, e ogni tanto si fermano insieme."), new Line(O, "Qualcuno la porta a spasso."), new Line(Tale, "Contro un tronco c’è una ciotola. C’è scritto un nome: «Tesoro»."), new Line(F, "Chiama così anche me.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Aspettate che le dia da mangiare. Avrà le mani occupate.»", Note = "Gli hai fatto aspettare l’ora della pappa", Then = new[] { new Line(O, "Ha le mani occupate, e noi no. Mi piace."), new Line(F, "Io ho sempre le mani occupate. Tremano.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Annusa la ciotola. Che cosa le mette?»", Note = "Gli hai fatto annusare la ciotola", Then = new[] { new Line(F, "Peperoncino. Tantissimo."), new Line(N, "Povera bestia! La fa impazzire e poi vende la cura."), new Line(O, "Il signore gentile. Ha anche un cappello, scommetto.") } },
            new Clue { Skill = Skill.AddestrareAnimali, Text = "«Chiamala, tesoro. Per nome.»", Note = "Gli hai fatto chiamare la bestia per nome", Then = new[] { new Line(F, "Tesoro! Vieni, Tesoro!"), new Line(Tale, "Qualcosa di grosso arriva, gli lecca una mano e se ne va contento. Il padrone invece adesso lo sa.") } }
        };

        public override string Found => T;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "Il signore gentile ha un cappello, una frusta e un sacchetto rosso. Attorno, tre lupi seduti in fila."), new Line(T, "Clienti! Avete sentito della bestia? Terribile. Ho proprio il rimedio."),
            Knows(s) ? new Line(F, "È peperoncino. Glielo mette lei nella ciotola.") : new Line(O, "La bestia ce l’ha seduta accanto."), new Line(T, "Ah. Tecnicamente sì. Ma il rimedio funziona: smetto di portarla."), new Line(N, "È la cosa più disonesta che abbia mai sentito!"), new Line(T, "La ringrazio. Siamo un’azienda di famiglia.")
        };
        protected override Line Question => new Line(T, "Parliamo d’affari. Il dieci per cento, e i signori non hanno visto niente. Il quindici?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Portatelo in paese. Con il cappello.»", Note = "Hai voluto che portassero il domatore in paese", Regard = 2, Nello = 1, Returns = true,
                Vote = new[] { new Line(F, "Venti per cento, e lei viene con noi a spiegarlo in piazza."), new Line(T, "In piazza?"), new Line(O, "C’è più pubblico."), new Line(Tale, "Il signore gentile smette di essere gentile, e fischia.") },
                Home = new[] { new Line(T, "Signori, c’è un equivoco."), new Line(Tale, "Nessuno in paese ha voglia di equivoci. Gli fanno assaggiare la ciotola."), new Line(G, "Le restituiremo il cappello. Un giorno."), new Line(N, "Tesoro sta bene. Dorme con le pecore. Le pecore non dormono.") },
                Outcome = "Il signore gentile ha assaggiato la sua medicina. I lupi adesso mangiano senza peperoncino."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Il venti, caro. E una volta al mese, per sempre.»", Note = "Gli hai fatto prendere una parte degli affari del domatore", Regard = 0, Bond = -1, Nello = -2, Pay = 1.8f, Peace = true, Leaves = true,
                Vote = new[] { new Line(F, "Il venti. E lei cambia paese."), new Line(T, "Lei è portato per gli affari."), new Line(F, "È la prima cosa bella che mi dice qualcuno oggi. Mi vergogno un po’."), new Line(N, "Solo un po’?") },
                Home = new[] { new Line(F, "La bestia non torna più."), new Line(G, "L’avete uccisa?"), new Line(F, "Trasferita."), new Line(Tale, "Pagano loro, e ha già pagato il signore gentile. Nello conta le monete e poi si lava le mani.") },
                Outcome = "La bestia puntuale assalta un altro paese. Una volta al mese a Fosco arriva una busta."
            },
            new Close
            {
                Skill = Skill.AddestrareAnimali, Text = "«Sussurra alla bestia chi le mette il peperoncino.»", Kind = "Spaventa", Cost = 1, Power = 3, Devotion = -1, Note = "Hai detto ai lupi chi li faceva soffrire", Regard = 1, Peace = true, Leaves = true,
                Vote = new[] { new Line(Tale, "Un filo tocca il lupo più grosso, dietro l’orecchio. Il lupo gira la testa verso il cappello."), new Line(T, "Tesoro? Tesoro, seduto."), new Line(Tale, "Tesoro non si siede."), new Line(O, "Andiamo. Questa non serve guardarla.") },
                Home = new[] { new Line(G, "E il signore che vendeva il rimedio?"), new Line(F, "Ha cambiato lavoro. Di colpo."), new Line(Tale, "Un lupo attraversa la strada con un cappello in bocca. Nessuno commenta.") },
                Outcome = "Del signore gentile è rimasto il cappello. Lo porta in giro un lupo che si chiama Tesoro."
            }
        };
        protected override int Own(PhaseOneState s) => s.bond <= -2 ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Wolf("lupo1", "Tesoro", 14), Bestiary.Thug("bandito1", "Il cugino", 14, "compare"), Bestiary.Wolf("lupo2", "Amore", 11, "lupa"), Bestiary.Archer("arciere1", "La contabile", 10, "balestriera") };
        protected override (string, string) FightWords => ("Tesoro, buono. No, non dicevo a me.", "Azienda chiusa per ferie.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Dagli alberi esce il resto dell’azienda di famiglia: un cugino grosso e una signora con la balestra e un registro."), new Line(T, "Tesoro, Amore: al lavoro!"), new Line(O, "Il cappello è mio.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "Nello svuota il sacchetto rosso in un fosso. Dal fosso, dopo un po’, starnutisce una rana."), new Line(F, "Lei la chiama Tesoro e poi le fa del male."), new Line(O, "Chi?"), new Line(F, "Il signore. Dicevo il signore."), new Line(M, "Certo, tesoro.")
        };
    }

    /// <summary>L'ha fatta impazzire la Tessitrice, con un incubo caduto dal filo sbagliato.</summary>
    internal sealed class Nightmare : Story
    {
        public override string Truth => "incubo";
        public override Fact Fact => Fact.Beast;
        public override string[] Places => new[] { "bosco", "pascoli" };
        public override string[] Blames => new[] { "strega", "spiriti" };
        protected override bool HerFault => true;
        public override int Fear => 1;
        public override string Title => "La bestia che non dorme";
        protected override string Notice => $"Un lupo gira {Where} e ulula da sette notti di fila, senza fermarsi. {Up(Who.The)} dà la colpa {Blamed}. Nessuno chiude occhio, nemmeno le galline.";
        protected override string Worse => "La scrittura delle aggiunte è sempre più storta. L’ultima dice solo «zzz».";
        public override string TooLate => "L’ululato si è fermato da solo, una mattina. In paese hanno detto una preghiera, e poi hanno dormito due giorni.";

        public override (string, string, string) Arriving => (O, "Lo senti?", "Lo sento da ieri. Adesso ha anche il ritmo.");
        protected override Line[] Traces => new[]
        {
            new Line(Tale, "Le orme girano in tondo, sempre attorno allo stesso albero, e hanno scavato un solco."), new Line(N, "Ha paura di qualcosa che non c’è."), new Line(Tale, "Dal ramo più basso pende un filo bianco, corto, strappato in fondo. Lo vede solo Fosco. E tu."),
            new Line(M, "Questo era per il cacciatore. Dev’essere caduto."), new Line(F, "Caduto. Come le briciole.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Cammina quando ulula. Quando tace, ascolta.»", Note = "Gli hai insegnato a camminare sotto l’ululato", Then = new[] { new Line(F, "Uno, due, tre, adesso."), new Line(O, "Lo stai contando come una canzone.") } },
            new Clue { Skill = Skill.Arcano, Text = "«Tocca il filo, caro. Guarda cosa vede lui.»", Note = "Gli hai fatto vedere l’incubo del lupo", Then = new[] { new Line(Tale, "Fosco lo sfiora. Per un attimo ha quattro zampe, e davanti c’è un uomo con la faccia vuota che carica la balestra."), new Line(F, "Sogna di essere cacciato. Da sveglio. Da sette giorni."), new Line(O, "E tu come lo sai?"), new Line(F, "Si vede. Dagli occhi. Da lontano.") } },
            new Clue { Skill = Skill.Intimidire, Text = "«Svegliatelo voi. Con le pentole.»", Note = "Gli hai fatto battere le pentole", Then = new[] { new Line(Tale, "Battono le pentole. L’ululato si ferma, poi riprende più forte, e più vicino."), new Line(F, "Non era una buona idea."), new Line(O, "Però adesso sappiamo dov’è.") } }
        };

        public override string Found => "lupo";
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            new Line(Tale, "Il lupo ha gli occhi aperti e non vede nessuno. Attorno a lui le ombre hanno la forma di quello che teme."), new Line(N, "Sta soffrendo. Fate qualcosa."), new Line(O, "Le ombre si muovono. Le vedete anche voi?"),
            new Line(F, "Io le vedo da quando mi sono svegliato la prima volta. Queste però sono più grosse.")
        };
        protected override Line Question => new Line(M, "Va bene, è colpa mia. Capita, quando si lavora di notte. Che facciamo?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Arcano, Text = "«Taglia il filo. Quel sogno era venuto male.»", Note = "Hai ripreso l’incubo caduto sul lupo", Devotion = 1, Nello = 1, Regard = 1, PeaceIfKnown = true,
                Vote = new[] { new Line(Tale, "Fosco taglia l’aria sopra la testa del lupo. Ottavia e Nello non vedono cosa."), new Line(F, "Dormi. Lo so com’è. Dormi."), new Line(N, "Che preghiera era?"), new Line(F, "Una corta.") },
                Home = new[] { new Line(G, "Silenzio. Lo sentite? Silenzio!"), new Line(Tale, "Tutto il paese dorme in pieno giorno, chi sulla sedia, chi sul banco. Qualcuno ha pagato e si è addormentato con la mano aperta."), new Line(O, "Contate le monete. Piano.") },
                Outcome = "Il lupo dorme, e il paese pure. Nessuno sa chi ringraziare, e tu non lo dici."
            },
            new Close
            {
                Skill = Skill.RapiditaDiMano, Text = "«Un incubo così grosso non si butta. Mettilo via.»", Note = "Hai conservato l’incubo del lupo", Devotion = -1, Power = 3, Nello = -1, Regard = 1,
                Vote = new[] { new Line(F, "Vuole tenerlo. L’incubo. Vuole che lo arrotoli."), new Line(O, "Chi vuole?"), new Line(F, "Ho detto «voglio». Voglio tenerlo."), new Line(Tale, "Se lo mette in tasca. La tasca trema.") },
                Home = new[] { new Line(G, "Com’era?"), new Line(F, "Nero. Lungo. Sta in una tasca."), new Line(G, "Parlavo del lupo."), new Line(F, "Ah. Grigio.") },
                Outcome = "L’incubo è tornato sulla tela, piegato con cura. Prima o poi servirà."
            },
            new Close
            {
                Skill = Skill.Arcano, Text = "«Fagli sognare di essere lui il cacciatore.»", Kind = "Menti", Cost = 2, Power = 5, Note = "Hai rovesciato l’incubo del lupo", Bond = 1, Nello = -1, Regard = -1, Leaves = true, Peace = true,
                Vote = new[] { new Line(Tale, "Il filo cambia colore. Il lupo smette di tremare, si alza, e sembra più grande."), new Line(O, "Adesso è peggio."), new Line(F, "Adesso è felice."), new Line(Tale, "Il lupo se ne va senza voltarsi. Nella direzione dei cacciatori.") },
                Home = new[] { new Line(G, "Il lupo non ulula più. Però nessun cacciatore vuole più uscire."), new Line(F, "Saranno stanchi."), new Line(G, "Dicono che li guarda."), new Line(O, "Chi guarda fa meno rumore. Il lavoro era quello.") },
                Outcome = "Nei boschi c’è un lupo che caccia i cacciatori. Sogna benissimo."
            }
        };
        protected override int Own(PhaseOneState s) => s.devotion <= -3 ? 1 : 0;

        protected override List<Fighter> Foes() => new List<Fighter> { Bestiary.Wolf("lupo1", "Ombra con i denti", 13), Bestiary.Wolf("lupo2", "Ombra con le zampe", 12), Bestiary.Thug("bandito1", "Uomo senza faccia", 15, "compare-zitto"), Bestiary.Archer("arciere1", "Balestra senza uomo", 9) };
        protected override (string, string) FightWords => ("Quello senza faccia è mio. Cioè, no. Non lo voglio.", "Spariti. Anche i miei spariscono così, se ti svegli in tempo.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            new Line(Tale, "Le ombre si accorgono di loro, e si alzano in piedi."), new Line(N, "I sogni non possono farti male. Vero?"), new Line(F, "Dipende da chi li fa."), new Line(O, "Se sanguinano, a me basta.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => new[]
        {
            new Line(Tale, "Dove c’erano le ombre resta un po’ di polvere bianca. Fosco ci soffia sopra."), new Line(O, "Tu queste cose le conosci troppo bene."), new Line(F, "Ho il sonno leggero."), new Line(M, "Non è vero. Dormi come un sasso, piccolo mio. Lo so io.")
        };
    }
}
