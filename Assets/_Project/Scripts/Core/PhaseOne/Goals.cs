using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che uno vuole più di tutto, e per cui un giorno se ne andrà: come viene fuori, come saluta, e cosa ne sarà.</summary>
    public sealed class Goal
    {
        /// <summary>Il livello del gruppo da cui si sente all'altezza, e dopo quanti giorni insieme comincia a pensarci sul serio.</summary>
        public int Level = 4, Days = 330;
        /// <summary>In due parole, per il diario: "vuole ...".</summary>
        public string Wish;
        /// <summary>Tre pezzi buttati lì tornando dai lavori: solo il terzo lo dice chiaro.</summary>
        public string[] Hints;
        /// <summary>La notizia che può anticipare tutto; e come lo dice agli altri.</summary>
        public string News, Asks;
        /// <summary>Come saluta: se gli vuole bene, se erano solo compagni, se è finita male.</summary>
        public string Warm, Plain, Sour;
        /// <summary>Cosa lascia a chi vuole bene, e cosa si sa di lui mesi dopo.</summary>
        public string Keepsake, After;
        /// <summary>Come si presenta alla gilda, e cosa dice quando si contano le monete.</summary>
        public string Hello, Coins;
        public bool Female;
    }

    public static class Goals
    {
        private static readonly Dictionary<string, Goal> All = new Dictionary<string, Goal>
        {
            [Cast.Ottavia] = new Goal
            {
                Female = true, Level = 5, Days = 330, Wish = "una casa sua, con il pozzo",
                Hints = new[]
                {
                    "Quella casa in fondo aveva il tetto dritto. Non la stavo guardando.",
                    "Il capo di Gormash mi aveva promesso una casa. Con il pozzo. Non che me ne importi.",
                    "Ho dormito in quarantuno locande. Vorrei una porta che si chiude da dentro, e che sia la mia."
                },
                News = "Vendono una casa. Tetto dritto, pozzo asciutto. Chi scrive dice che il pozzo si può discutere.",
                Asks = "C’è una casa. Ho i soldi. Li ho contati tre volte, e tre volte bastavano. È una cosa stupida, lo so.",
                Warm = "Se passate di lì, bussate. Se non bussate vi sento lo stesso. Ho lasciato una sedia in più, ma è per i piedi.",
                Plain = "Allora vado. Non lucidate le spade con la manica, si vede.",
                Sour = "Per mesi ho dormito con la spada in mano. Non era per i lupi, Fosco.",
                Keepsake = "la chiave di scorta, legata con lo spago", After = "ha una casa con il tetto dritto. Il pozzo adesso funziona, e nessuno osa chiedere come",
                Hello = "", Coins = ""
            },
            [Cast.Nello] = new Goal
            {
                Level = 5, Days = 480, Wish = "un posto dove qualcuno risponda alle preghiere",
                Hints = new[]
                {
                    "Stanotte ho pregato, e ho sentito un colpo di tosse. Era Fosco. Però per un attimo ci ho creduto.",
                    "Dicono che c’è un tempio dove le candele si accendono da sole. Di solito è uno spiffero, vero?",
                    "Vorrei sentire una risposta. Una sola, anche no. Poi non chiederei più niente a nessuno."
                },
                News = "In un tempio lontano qualcuno ha risposto. Non si capisce cosa, però ha risposto. Cercano un chierico che sappia ascoltare.",
                Asks = "C’è un tempio dove si sente qualcosa. Forse è l’acqua nei tubi. Io però, se non ci vado, resto uno che non è andato.",
                Warm = "Prego per voi tutte le sere, lo sapevate? Continuo a farlo da lì. Magari da lì la linea è migliore.",
                Plain = "Grazie della compagnia. Vi ho lasciato le bende piegate, quelle corte sotto.",
                Sour = "Ho pregato perché diventassi una persona migliore, Fosco. È un’altra preghiera a cui non ha risposto nessuno.",
                Keepsake = "il campanello che suonava prima di pregare", After = "ha sentito una voce nel tempio. Erano i tubi. Adesso li aggiusta lui, e la gente dice che lì si prega bene",
                Hello = "", Coins = ""
            },
            ["brunilde"] = new Goal
            {
                Female = true, Days = 330, Wish = "vincere un torneo senza cavallo",
                Hints = new[]
                {
                    "Non è il cavallo che non mi piace. È che starnutisco, e lui si offende.", "Ai tornei mi fanno sedere con il pubblico. Io la lancia ce l’ho.",
                    "Un giorno vinco un torneo a piedi. Contro quelli a cavallo. Voglio vedere la faccia del cavallo."
                },
                News = "Hanno aperto un torneo anche a chi va a piedi. È un errore di stampa, ma ormai è appeso.",
                Asks = "C’è un torneo a piedi. Per sbaglio. Se non mi iscrivo prima che lo correggano, non ne fanno un altro.",
                Warm = "Il primo colpo lo dedico a voi. Il secondo al cavallo.", Plain = "Vado. Se sentite uno starnuto molto forte, ho vinto.", Sour = "Preferisco i cavalli. Pensate un po’.",
                Keepsake = "un fazzoletto grande come una bandiera", After = "ha vinto un torneo a piedi. Il regolamento adesso ha una pagina in più, e la pagina parla di lei",
                Hello = "Brunilde. Ascia, armatura, niente cavalli. Se avete un cavallo lo dite adesso.", Coins = "Sono giuste. Le ho contate da lontano, che una odorava di stalla."
            },
            ["teofilo"] = new Goal
            {
                Days = 440, Wish = "consegnare di persona un reclamo al suo dio",
                Hints = new[]
                {
                    "Ho scritto un’altra lettera al mio dio. La spedisco bruciandola. Forse è per questo che non risponde.", "Il reclamo è arrivato a quaranta pagine. Ho aggiunto un indice.",
                    "Un giorno trovo la porta giusta, busso, e glielo consegno a mano. Voglio la ricevuta."
                },
                News = "Al santuario grande hanno aperto uno sportello. C’è già la fila.", Asks = "Al santuario grande ricevono i reclami. Di persona, il primo del mese. Ho quaranta pagine, e un indice.",
                Warm = "Nel reclamo c’è un capitolo su di voi. È l’unico in cui ringrazio.", Plain = "Arrivederci. Se vi risponde qualcuno mentre non ci sono, prendete nota dell’ora.", Sour = "Ho dovuto aggiungere quattro pagine. Parlano di voi.",
                Keepsake = "una copia del reclamo, rilegata", After = "ha consegnato il reclamo. Gli hanno detto che gli faranno sapere, e lui ha pianto di gioia",
                Hello = "Teofilo. Curo, picchio, e scrivo lettere. Il mio dio non risponde, quindi se volete parlare con qualcuno ci sono io.", Coins = "Le ho benedette. Non è cambiato niente, ma adesso sono benedette."
            },
            ["zanna"] = new Goal
            {
                Female = true, Days = 330, Wish = "aprire una trattoria con le tovaglie",
                Hints = new[]
                {
                    "Il coltello va a destra. Non lo dico per criticare. Lo dico con l’ascia in mano.", "In questa locanda la zuppa va bene, ma la servono con rancore.",
                    "Io aprirei un posto con le tovaglie. Chi le macchia lava i piatti. Chi si lamenta, pure."
                },
                News = "L’oste di una trattoria va in pensione. Cerca qualcuno che sappia farsi ascoltare in sala.", Asks = "Mi vendono una trattoria. Ci sono dodici tavoli e nessuna tovaglia. Capite anche voi che non posso ignorarlo.",
                Warm = "Per voi c’è sempre un tavolo. Vicino al camino, con le posate giuste. Mangiate con calma, per una volta.", Plain = "È stato un piacere. Pulitevi la bocca.", Sour = "Vi ho visti mangiare per settimane. Non dirò altro, perché sono educata.",
                Keepsake = "un tovagliolo ricamato, con sopra una macchia che non è vino", After = "ha una trattoria. Le tovaglie sono bianchissime, e nessuno ha mai osato chiedere il sale",
                Hello = "Buonasera. Zanna. Quella grossa è un’ascia, quella piccola è per il pesce. A che ora si cena?", Coins = "Grazie. Si dice grazie, quando si prendono i soldi. Riproviamo."
            },
            ["silvano"] = new Goal
            {
                Days = 300, Wish = "ritrovare la strada di casa",
                Hints = new[]
                {
                    "Di qua. No, scusate, di là. Era un albero che conoscevo, ma si è spostato.", "Sei anni fa sono uscito a prendere il pane. Il pane ce l’ho ancora.",
                    "Casa mia ha una porta azzurra. Se la vedete, ditemelo. Io ci sono già passato davanti due volte, mi sa."
                },
                News = "Qualcuno ha visto una porta azzurra. Ha chiesto lì, e una signora ha detto: «Il pane?»", Asks = "Hanno trovato casa mia. Mi hanno fatto un disegno. È sempre dritto. Ho un po’ paura, è la prima volta che è sempre dritto.",
                Warm = "Mi sono perso tante volte, e questa con voi è stata la migliore.", Plain = "Allora vado. È da quella parte. ...L’altra. Grazie.", Sour = "Io mi perdo, è vero. Voi però vi ci siete messi d’impegno.",
                Keepsake = "una mappa disegnata da lui, da usare al contrario", After = "è arrivato a casa. Ci ha messo un mese e mezzo, ed era sempre dritto",
                Hello = "Silvano. Arciere e guida. Cercavo l’uscita, ma visto che sono qui.", Coins = "Quante! Ne avevo altrettante, una volta. Devono essere ancora in quel bosco."
            },
            ["ardesia"] = new Goal
            {
                Female = true, Days = 410, Wish = "diventare badessa",
                Hints = new[]
                {
                    "Vi ho curati tutti. Non serve ringraziare. Però si potrebbe.", "In convento mi hanno detto che ero severa. Con il tono sbagliato, per giunta.",
                    "Il giorno che divento badessa la sveglia è alle quattro. Per tutti. Anche per chi non abita lì."
                },
                News = "Cercano una badessa. L’ultima è scappata dalla finestra, e il convento chiede una con più polso.", Asks = "Mi vogliono badessa. Era ora. Partirei anche subito, ma qualcuno prima deve dirmi che gli mancherò.",
                Warm = "Vi ho preparato un elenco di cose da non fare. È lungo. Vuol dire che vi voglio bene.", Plain = "Siete stati un esercizio di pazienza. L’ho superato.", Sour = "Pregherò per voi. Sapete benissimo cosa intendo.",
                Keepsake = "un elenco di quarantasei divieti, con un cuore in fondo", After = "è badessa. Il convento si sveglia alle quattro, e da un po’ anche il paese accanto",
                Hello = "Ardesia. Curo le ferite e correggo il carattere. La prima cosa è compresa nel prezzo.", Coins = "Conto io, che a contare voi ci ho già provato ieri."
            },
            ["baldo"] = new Goal
            {
                Days = 330, Wish = "farsi misurare da qualcuno di ufficiale",
                Hints = new[]
                {
                    "Un metro esatto. Scrivetelo, se vi capita.", "Il sarto ha detto novantotto. Era un sarto di parte.", "Esiste un ufficio che misura le persone, con il timbro. Un giorno ci vado, e poi ne parliamo."
                },
                News = "L’ufficio dei pesi e delle misure ha aperto uno sportello per le persone. Danno anche il timbro.", Asks = "Mi misurano. Ufficialmente, con il timbro. Sono sveglio da ieri: da sdraiati ci si allunga, ma poi bisogna arrivarci riposati.",
                Warm = "Voi non mi avete mai chiesto quanto sono alto. L’ho notato, e non me lo scordo.", Plain = "Vado a farmi misurare. Se torno con il certificato, preparatevi.", Sour = "Vi ho sempre guardati dall’alto in basso. Adesso lo sapete.",
                Keepsake = "un metro da sarto, con una tacca corretta a penna", After = "ha il certificato, un metro e uno. Dicono che i tacchi non li abbia guardati nessuno",
                Hello = "Baldo. Spada, scudo, un metro. Prego, dite quello che dovete dire e poi andiamo.", Coins = "La mia parte è uguale alla vostra. Volevo solo sentirlo dire ad alta voce."
            },
            ["ombretta"] = new Goal
            {
                Female = true, Days = 370, Wish = "prendere la taglia giusta, una volta",
                Hints = new[]
                {
                    "Quello all’angolo somiglia a un ricercato. Anche quello accanto. È una brutta giornata per avere una faccia.", "Ho consegnato undici persone sbagliate. Tre mi mandano ancora gli auguri.",
                    "Ce n’è uno che inseguo da otto anni. Ha il mio stesso cappello. Il giorno che lo prendo, smetto."
                },
                News = "Hanno visto un uomo con il suo stesso cappello. Stavolta c’era anche la testa sotto.", Asks = "L’hanno trovato. Quello vero. Cioè, lo dicevano anche delle altre volte. Ma questa volta ho una sensazione.",
                Warm = "Il vostro foglio di taglia l’ho strappato settimane fa. Era sbagliato, ma mi andava di dirvelo.", Plain = "Vado a prenderlo. Se vi arrestano per sbaglio, sono stata io.", Sour = "Lo sapete che su di voi c’è una taglia? No? Meglio.",
                Keepsake = "un manifesto con la faccia di Fosco, e sotto scritto «non è lui»", After = "ha preso l’uomo giusto. Era il postino, ma era anche l’uomo giusto",
                Hello = "Ombretta. Caccio taglie. Tu, girati un momento. ...No, niente, mi ero confusa.", Coins = "Non è una taglia intera, ma almeno questa volta era il lavoro giusto."
            },
            ["costanza"] = new Goal
            {
                Female = true, Days = 390, Wish = "restituire un libro alla biblioteca del suo ordine",
                Hints = new[]
                {
                    "Un paladino non mente, non ruba e non fa tardi. Due su tre le ho sempre rispettate.", "Ho in borsa un libro del mio ordine. È in prestito. Da undici anni.",
                    "Un giorno torno in quella biblioteca, lo poso sul banco e pago la multa. Ho combattuto draghi più piccoli di quella multa."
                },
                News = "La biblioteca dell’ordine perdona i ritardi, per una settimana sola. È scritto in piccolo, ma è scritto.", Asks = "Per sette giorni non si paga la multa. Devo partire oggi. Ho già spolverato la copertina, e non ho dormito.",
                Warm = "Se fate un giuramento fatelo su di me: io almeno arrivo in orario.", Plain = "Vado. Sono in anticipo, quindi vi saluto con calma.", Sour = "Ho giurato di proteggere gli innocenti. Con voi mi annoiavo.",
                Keepsake = "un segnalibro, con il timbro dell’ordine", After = "ha restituito il libro. Mancava l’ultima pagina, e adesso cerca quella",
                Hello = "Costanza. Martello, scudo, un giuramento. Avevate detto alle nove, e sono le nove.", Coins = "La decima all’ordine, il resto a me. No, non si può fare il contrario, ho chiesto."
            },
            ["ermete"] = new Goal
            {
                Days = 420, Wish = "dare l’ultimo esame, che rimanda da trent’anni",
                Hints = new[]
                {
                    "Quando studiavo all’accademia... Cioè, studio all’accademia. Tecnicamente.", "Mi manca un esame. Uno solo. Il professore intanto è diventato una statua: non per colpa mia, era anziano.",
                    "Un giorno lo do, quell’esame. Tanto le domande le so tutte. È la prima, quella dove chiedono il nome, che mi agita."
                },
                News = "All’accademia hanno fissato un appello straordinario. Si è iscritto solo lui, trent’anni fa, e nessuno l’ha mai cancellato.", Asks = "C’è l’appello. Posso anche non andarci: è quello che faccio di solito. Però stavolta ho comprato la penna.",
                Warm = "Nella tesi vi ho citati. In una nota, ma è una nota lunga.", Plain = "Vado a farmi interrogare. Se sentite un botto, era la parte pratica.", Sour = "Ho preso appunti su di voi. Finiscono nel capitolo degli errori.",
                Keepsake = "la sua penna porta fortuna, mai usata", After = "ha passato l’esame con il minimo. Lo ha fatto incorniciare più grande della finestra",
                Hello = "Ermete, mago. Quasi. Cioè, il fuoco è vero, è il diploma che manca.", Coins = "Interessante. In teoria dovevano essere di più. Rifaccio il conto, in teoria."
            },
            ["fiorello"] = new Goal
            {
                Days = 330, Wish = "finire una ballata in cui non scappa nessuno",
                Hints = new[]
                {
                    "Questa l’ho scritta dopo un assedio. Si intitola «Ritirata in la minore».", "Ho quarantadue ballate, e in tutte alla fine corriamo. Il pubblico comincia a chiedere.",
                    "Ne vorrei scrivere una dove l’eroe resta. Mi manca il finale, perché non sono mai rimasto a guardarlo."
                },
                News = "Un teatro vero cerca una ballata con il lieto fine. Pagano in anticipo, quindi hanno già sbagliato qualcosa.", Asks = "Mi danno un teatro. Con il tetto. Però vogliono un finale in cui si resta, e per scriverlo devo provare a restare da qualche parte.",
                Warm = "L’eroe della ballata ha un po’ di tutti voi. Le gambe sono le mie.", Plain = "Vado. Per una volta cammino, così vedete la differenza.", Sour = "Vi metto in una ballata. Vi riconoscerete, e anche gli altri.",
                Keepsake = "una corda di liuto, legata a braccialetto", After = "ha un teatro. La sera della prima è rimasto fino in fondo, soprattutto perché avevano chiuso le porte",
                Hello = "Fiorello! Canto, incoraggio, e so sempre dov’è l’uscita. È lì, per dire.", Coins = "Così poche? Meglio. Si corre più leggeri."
            }
        };

        public static Goal Of(string who) => All[who];
        public static IEnumerable<string> Known => All.Keys;
    }
}
