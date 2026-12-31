using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Qualcuno che potrebbe firmare un patto: com'è fatto, cosa vuole, e come parla.</summary>
    public sealed class Candidate
    {
        public string Id;
        /// <summary>La razza e gli anni il giorno della firma: dicono se tra un secolo ci sarà ancora.</summary>
        public string Race;
        public int Age;
        /// <summary>Quello che si legge nella schermata della scelta: chi è, come si comporta, cosa sa fare.</summary>
        public string Trade, Manners, Skill;
        /// <summary>Cosa ne racconta un ragno, senza dire il nome.</summary>
        public string Rumour;
        /// <summary>Come vuole che gli si parli nel sogno, e come no: si capisce da come si comporta.</summary>
        public Rite.Manner Likes, Hates;
        /// <summary>Il desiderio, com'è ricordato; quanto Potere costa; e com'è chiesto nel sogno.</summary>
        public string Wish, Asks;
        public int Price;
        /// <summary>Cosa si risponde accettando, e mentendo; e cosa succede quando scopre la bugia.</summary>
        public string Yes, Lie, Betrayed;
        /// <summary>Il sogno in cui lo si trova.</summary>
        public string Vision;
        public Line[] Reads, ReadsAgain, Pleased, Offended, Unmoved, Signs, Refuses;
        /// <summary>L'incontro in locanda, fino al momento in cui Fosco ti guarda; e cosa risponde se gli chiede cosa vuole.</summary>
        public Line[] Meeting, Told;
    }

    /// <summary>
    /// I candidati per il secondo patto. Ognuno abita una città maggiore, decisa quando il gruppo (o un ragno) ci arriva. In quella città un foglio
    /// della bacheca è appeso a un filo: chi fa quel lavoro, la sera, in locanda, lo incontra.
    /// </summary>
    public static class Candidates
    {
        public const string Isotta = "isotta", Grumo = "grumo", Pepita = "pepita", Corvino = "corvino";
        private const string F = Cast.Fosco, O = Cast.Ottavia, Tale = "";

        private static Line L(string who, string text) => new Line(who, text);

        public static readonly Candidate[] All =
        {
            new Candidate
            {
                Id = Isotta, Race = "umani", Age = 34, Trade = "Maga senza cattedra", Manners = "Corregge i cartelli delle botteghe. Le minacce le annota, con la data. Preferisce una brutta notizia detta bene.",
                Skill = "Ha letto tutto quello che le hanno vietato di leggere.", Rumour = "una maga è stata cacciata dalla biblioteca perché aveva ragione",
                Likes = Rite.Manner.Truth, Hates = Rite.Manner.Fear, Wish = "l’ultima pagina di un libro bruciato", Price = 4,
                Asks = "Voglio l’ultima pagina di un libro che hanno bruciato. Ho letto le altre quattrocento, e nessuno sa come finisce.",
                Yes = "«La avrai. Chi l’ha scritta sogna ancora.»", Lie = "«La pagina? L’ho io, tesoro. Da anni.»", Betrayed = "Ti ha scritto una lettera di sei pagine. Le note sono la parte peggiore",
                Vision = "Isotta sogna una biblioteca. Gli scaffali sono di filo, e i libri si voltano da soli per guardarla.",
                Meeting = new[]
                {
                    L(Tale, "Al tavolo accanto una donna sta correggendo il menu. A penna, e con delle note."), L(Isotta, "«Stufato di coniglio.» È gatto, e «coniglio» ha una g sola perché non ne ha nessuna."),
                    L(O, "Mangiala lo stesso. Il gatto non sa come lo scrivono."), L(Isotta, "Voi siete quelli del foglio. Avevate torto sul movente, ma ci siete arrivati. Succede.")
                },
                Told = new[] { L(F, "Posso farti una domanda? Cosa vuoi, più di tutto?"), L(Isotta, "L’ultima pagina di un libro. L’hanno bruciato mentre lo leggevo. E vorrei che per una volta qualcuno mi dicesse le cose come stanno.") },
                Reads = new[] { L(Isotta, "«Gentile Isotta.» Comincia male, nessuno mi scrive così. La punteggiatura però è impeccabile."), L(Isotta, "La firma è una ragnatela. Sessantaquattro nodi. Li ho contati, e adesso ho sonno.") },
                ReadsAgain = new[] { L(Isotta, "Stessa carta, stessa mano. Hanno corretto l’errore della terza riga."), L(Isotta, "Allora le mie lettere le leggono.") },
                Pleased = new[] { L(Isotta, "Un ragno molto vecchio che paga. Finalmente una frase senza aggettivi inutili.") },
                Offended = new[] { L(Isotta, "Una minaccia. Me la segno. Questa è la numero trentuno.") },
                Unmoved = new[] { L(Isotta, "«Tesoro.» Non lo uso nemmeno nelle citazioni.") },
                Signs = new[] { L(Isotta, "Ho letto le clausole. Anche quella in fondo, scritta in seta su seta. È terribile, e almeno c’è."), L(Isotta, "Dove si firma?") },
                Refuses = new[] { L(Isotta, "No. Non perché sia pericoloso. Perché è scritto male.") }
            },
            new Candidate
            {
                Id = Grumo, Race = "orchi", Age = 29, Trade = "Paladino, ex", Manners = "Obbedisce a chi alza la voce, e dopo sembra sollevato. Se gli fanno un complimento controlla di avere ancora la borsa.",
                Skill = "Ha giurato fedeltà a tre padroni diversi, ed è sopravvissuto a tutti e tre.", Rumour = "un paladino ha restituito il giuramento, e ha chiesto la ricevuta",
                Likes = Rite.Manner.Fear, Hates = Rite.Manner.Gentle, Wish = "un giuramento che nessuno possa sciogliere", Price = 3,
                Asks = "Voglio un ordine che non cambia. I miei padroni cambiavano idea ogni inverno, e io ogni inverno dovevo ricominciare a credere.",
                Yes = "«Uno solo, per sempre. Lo cucio io.»", Lie = "«Io non cambio mai idea. Chiedi a chiunque.»", Betrayed = "Non ha detto niente. Ha solo smesso di lucidare l’armatura",
                Vision = "Grumo sogna una sala del trono. Il trono è vuoto, e lui è in ginocchio da un pezzo.",
                Meeting = new[]
                {
                    L(Tale, "Vicino alla porta c’è un orco enorme, seduto dritto su uno sgabello troppo piccolo. Nessuno gli ha detto che può andare."), L(Grumo, "Il posto è libero. Anche il mio. Se serve mi alzo."),
                    L(O, "Tu sei un paladino."), L(Grumo, "Lo ero. Ho restituito il giuramento. Mi hanno detto che non si può, e intanto lo mettevano in un cassetto.")
                },
                Told = new[] { L(F, "E adesso cosa vorresti?"), L(Grumo, "Qualcuno che dia un ordine e non lo cambi. Che lo dica forte. A quelli che parlano piano non credo più.") },
                Reads = new[] { L(Grumo, "«Al paladino Grumo.» Hanno sbagliato. Non lo sono più."), L(Grumo, "Dice «dormi». È un ordine. È da mesi che nessuno me ne dà uno.") },
                ReadsAgain = new[] { L(Grumo, "Di nuovo. Insiste."), L(Grumo, "Gli altri padroni non insistevano. Dice «dormi», e io dormo.") },
                Pleased = new[] { L(Tale, "Grumo raddrizza la schiena. Sembra quasi contento."), L(Grumo, "Sì. Così. Così si capisce chi comanda.") },
                Offended = new[] { L(Grumo, "L’ultimo che mi ha chiamato tesoro mi ha mandato da solo contro un drago.") },
                Unmoved = new[] { L(Grumo, "Mi basta sapere cosa devo fare. Il resto lo tenga pure.") },
                Signs = new[] { L(Grumo, "Allora giuro. È il quarto. Dicono che il quarto tiene.") },
                Refuses = new[] { L(Grumo, "No. Se lo firmo e poi cambia, io non mi rialzo più. Resto in ginocchio qui, che almeno la conosco.") }
            },
            new Candidate
            {
                Id = Pepita, Race = "halfling", Age = 31, Trade = "Barda, quasi famosa", Manners = "Racconta ogni storia due volte, e la seconda è più bella. Vive di applausi. Le critiche le ricorda tutte, con il nome e l’indirizzo.",
                Skill = "Entra ovunque, e quando esce le devono dei soldi.", Rumour = "una barda ha venduto tre volte lo stesso teatro, e il teatro non è suo",
                Likes = Rite.Manner.Gentle, Hates = Rite.Manner.Truth, Wish = "una sala piena che si alzi in piedi", Price = 3,
                Asks = "Voglio una sala piena. In piedi, tutti. Una volta sola, ma che se la ricordino i nipoti.",
                Yes = "«Li sveglierò io, uno per uno, e verranno.»", Lie = "«È già tutto esaurito, cara. Aspettano solo te.»", Betrayed = "Ha già scritto una ballata su di te. La canta male apposta",
                Vision = "Pepita sogna un palco. In platea ci sono mille occhi, sempre a gruppi di otto.",
                Meeting = new[]
                {
                    L(Tale, "Sul tavolo in fondo una halfling sta raccontando il loro lavoro. Il loro, di oggi. Nella sua versione c’era anche un drago."), L(Pepita, "Ed ecco gli eroi! Tu devi essere quello che è morto tra le mie braccia."),
                    L(F, "Oggi no. Credo."), L(Pepita, "Peccato, è il pezzo che piace di più. Fanno due monete, per i diritti.")
                },
                Told = new[] { L(F, "Ma tu cosa vuoi davvero?"), L(Pepita, "Che si alzino in piedi. Tutti, una volta. E che qualcuno mi dica che sono stata brava, senza un «però» dopo.") },
                Reads = new[] { L(Pepita, "Un’ammiratrice! Lo sapevo. Scrive da Gormash, dove non ho mai cantato."), L(Pepita, "«La sua voce arriva fin qui.» Che brava persona. Che carta. Che sonno.") },
                ReadsAgain = new[] { L(Pepita, "Mi ha riscritto. Dopo che le ho detto di no. Questa sì che è un’ammiratrice."), L(Pepita, "La leggo a letto. Le recensioni belle si leggono a letto.") },
                Pleased = new[] { L(Pepita, "Oh. Mi siedo subito. Vicino quanto?") },
                Offended = new[] { L(Pepita, "«Mi servi.» «Ti pago.» E la voce? Nemmeno una parola sulla voce?") },
                Unmoved = new[] { L(Pepita, "Un’ammiratrice insistente. Ne ho avute altre. Una sta ancora sotto la finestra.") },
                Signs = new[] { L(Pepita, "Firmo grande, così si legge anche dall’ultima fila.") },
                Refuses = new[] { L(Pepita, "No, guarda. Il pubblico c’è, ma non applaude. Si sente che non è convinto.") }
            },
            new Candidate
            {
                Id = Corvino, Race = "tiefling", Age = 38, Trade = "Ladro con una lista", Manners = "Si siede sempre con le spalle al muro. Lo minacciano da quando è nato, e ormai si annoia. Se uno è gentile non sa dove mettere le mani.",
                Skill = "Apre qualunque porta, tranne quella di casa sua.", Rumour = "un ladro ruba solo a chi è scritto su una lista, e la lista è di famiglia",
                Likes = Rite.Manner.Gentle, Hates = Rite.Manner.Fear, Wish = "l’ultimo nome della sua lista", Price = 4,
                Asks = "Ho una lista di chi ha venduto mio fratello. Manca un nome, l’ultimo. Voglio quello.",
                Yes = "«Il nome lo so già. Te lo darò quando sarai pronto.»", Lie = "«È un mercante, tesoro. È morto l’inverno scorso. Puoi riposare.»", Betrayed = "Alla lista ha aggiunto un nome. È il tuo",
                Vision = "Corvino sogna un corridoio pieno di porte. Sono tutte aperte, e lui le richiude una per una.",
                Meeting = new[]
                {
                    L(Tale, "Nell’angolo un tiefling mangia con il coltello sbagliato. È quello che usano per lanciare."), L(Corvino, "La vostra borsa è a terra. Non l’ho toccata. Volevo che lo sapeste, perché di solito sì."),
                    L(O, "Grazie?"), L(Corvino, "Quello del vostro foglio era sulla mia lista. In fondo, quasi per sbaglio. Mi avete risparmiato una giornata.")
                },
                Told = new[] { L(F, "Vuoi un po’ di pane? È buono. E poi, se posso, cosa cerchi?"), L(Corvino, "Un nome. L’ultimo. E... del pane. Nessuno me ne offre mai prima di sapere chi sono.") },
                Reads = new[] { L(Corvino, "Chi sa che dormo qui? Io non lo dico a nessuno."), L(Corvino, "Niente veleno sulla carta. Solo filo. Mio fratello annodava così le reti.") },
                ReadsAgain = new[] { L(Corvino, "Ho cambiato locanda due volte, e la lettera mi ha trovato lo stesso."), L(Corvino, "Va bene. Ti ascolto. Dormendo, così ho una scusa.") },
                Pleased = new[] { L(Tale, "Corvino guarda il posto accanto a te come si guarda una trappola. Poi si siede."), L(Corvino, "Solo un momento.") },
                Offended = new[] { L(Corvino, "Lo sapevano anche gli altri, dove dormo. Adesso dormono loro.") },
                Unmoved = new[] { L(Corvino, "Almeno non fai finta di volermi bene. È un inizio.") },
                Signs = new[] { L(Corvino, "Firmo. Se è una trappola, è la prima in cui mi hanno fatto sedere.") },
                Refuses = new[] { L(Corvino, "No. Ho già lavorato per gente che sapeva dove dormivo.") }
            }
        };

        public static Candidate Find(string id) => Array.Find(All, c => c.Id == id) ?? All[0];

        /// <summary>
        /// Chi abita in questa città, se è una di quelle maggiori: la prima volta che qualcuno ci arriva si decide, finché ci sono candidati. Null se
        /// lì non c'è nessuno, o se Gormash non è ancora presa.
        /// </summary>
        public static Seat In(PhaseOneState s, WorldMap map, string city)
        {
            var seat = s.rite.seats.Find(x => x.city == city);
            if (seat != null || !City.Open(s) || !(map?.Get(city) is { } r) || !WorldTrip.IsCity(r)) return seat;
            var free = All.Where(c => s.rite.seats.All(x => x.who != c.Id)).ToList();
            if (free.Count == 0) return null;
            s.rite.seats.Add(seat = new Seat { who = free[s.dice.Range(0, free.Count)].Id, city = city, cityName = r.Name });
            return seat;
        }

        /// <summary>Se qui c'è qualcuno da incontrare, uno dei fogli in bacheca porta da lui: è appeso a un filo.</summary>
        internal static void Hang(PhaseOneState s, WorldMap map)
        {
            var seat = In(s, map, Quests.Town(s));
            if (seat == null || seat.met) return;
            var sheets = Quests.Here(s).ToList();
            if (sheets.Count > 0 && sheets.All(q => q.meets.Length == 0)) sheets[sheets.Count - 1].meets = seat.who;
        }

        // ---------------------------------------------------------------- l'incontro

        private static Seat Passing(PhaseOneState s) => s.rite.seats.Find(x => x.who == s.rite.passing);

        /// <summary>Tornati dal lavoro, la sera, in locanda. Alla fine Fosco si volta verso la patrona, e si può fargli fare una domanda.</summary>
        public static List<Line> Meet(PhaseOneState s)
        {
            var c = Find(s.rite.passing);
            var name = Cast.Name(c.Id);
            return Dialogues.Chain(s, c.Meeting, new[]
            {
                new Line(F, $"Sento tirare un filo. Va da {name} fino a te. Cosa faccio?",
                    new Choice { Text = "«Chiedi cosa vuole, più di tutto.»", Kind = "Chiedi", Fact = Asked(c.Id), Note = $"Sai cosa desidera {name}", Then = c.Told },
                    new Choice { Text = "Resta in silenzio.", Kind = "Aspetta", Then = new[] { new Line(F, "Niente. Era una corrente d’aria. Buona serata.") } })
            }, new[] { new Line(Tale, $"{name} torna alle sue cose. Adesso però lo sai dove trovare quel filo.") });
        }

        /// <summary>Quello che se ne sa, in una riga.</summary>
        public static string Report(PhaseOneState s, Seat x)
        {
            var c = Find(x.who);
            return $"{Cast.Name(c.Id)}, a {x.cityName}. {c.Trade}. {(s.pacted.Any(p => p.who == x.who) ? "Ha firmato." : x.refused > 0 ? "Ha detto di no, e se lo ricorda." : x.asked ? $"Vuole {c.Wish}." : c.Manners)}";
        }

        private static string Asked(string who) => "chiesto-" + who;

        /// <summary>L'incontro è finito: da adesso gli si può scrivere.</summary>
        public static void Met(PhaseOneState s)
        {
            var seat = Passing(s);
            if (seat != null)
            {
                seat.met = true;
                seat.day = s.day;
                seat.asked = s.Has(Asked(seat.who));
                s.notes.Add($"A {seat.cityName} avete incontrato {Cast.Name(seat.who)}");
            }
            s.rite.passing = "";
        }
    }
}
