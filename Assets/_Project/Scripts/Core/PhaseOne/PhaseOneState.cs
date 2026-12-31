using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le tappe della Fase 1, in ordine. Si salvano come testo (<see cref="PhaseOneState.step"/>), così aggiungerne in mezzo
    /// non rompe i salvataggi.
    /// </summary>
    public static class Steps
    {
        public const string Buio = "buio", Risveglio = "risveglio", Patto = "patto", Soglia = "soglia", Scontro = "scontro", Rinascita = "rinascita", Vittoria = "vittoria";
        public const string Partenza = "partenza", Strada = "strada", ScontroStrada = "scontro-strada", Fuoco = "fuoco";
        public const string VersoGormash = "verso-gormash", Arrivo = "arrivo", Gormash = "gormash", Sera = "sera";
        public const string Sogno = "sogno", Colazione = "colazione";
        public const string Pentole = "pentole", VersoBosco = "verso-bosco", Bosco = "bosco", ScontroBosco = "scontro-bosco", Capanna = "capanna", DalBosco = "dal-bosco", Ritorno = "ritorno";
        public const string Notte = "seconda-notte", Poteri = "poteri", Prova = "prova", ScontroProva = "scontro-prova", DopoProva = "dopo-prova";
        public const string Mattina = "mattina-pastore", VersoPascoli = "verso-pascoli", Pascoli = "pascoli", Tana = "tana", Attesa = "attesa", ScontroPascoli = "scontro-pascoli", Cuccioli = "cuccioli", DaiPascoli = "dai-pascoli", RitornoPascoli = "ritorno-pascoli";
        public const string TerzaNotte = "terza-notte", Ramo = "ramo", ProvaRamo = "prova-ramo", ScontroRamo = "scontro-ramo", DopoRamo = "dopo-ramo";
        public const string MattinaLavori = "mattina-lavori", GiroLavori = "giro-lavori", SeraLavori = "sera-lavori";
        /// <summary>La sera in cui propongono una missione con un filo e Fosco chiede alla patrona se sono pronti (<see cref="Silk"/>).</summary>
        public const string SeraFilo = "sera-filo";
        /// <summary>Un lavoro della bacheca (<see cref="Errand"/>): quale, lo dice <see cref="PhaseOneState.errand"/>.</summary>
        public const string SognoFogli = "sogno-fogli", Bacheca = "bacheca", VersoCarro = "verso-carro", VersoLavoro = "verso-lavoro", VersoTana = "verso-tana", Lavoro = "lavoro", Bivio = "bivio", AttesaLavoro = "attesa-lavoro", ScontroLavoro = "scontro-lavoro", DopoLavoro = "dopo-lavoro", DalLavoro = "dal-lavoro", RitornoLavoro = "ritorno-lavoro";
        public const string QuartaNotte = "quarta-notte", Crescita = "crescita", DopoCrescita = "dopo-crescita";
        /// <summary>La missione del capo (<see cref="Relic"/>), e la quinta notte.</summary>
        public const string DalCapo = "dal-capo", VersoRovina = "verso-rovina", Cripta = "di-nuovo-cripta", ScontroCripta = "scontro-cripta", Reliquia = "reliquia", VersoCapo = "verso-capo";
        public const string Tradimento = "tradimento", Scorta = "scorta", ScontroScorta = "scontro-scorta", FuocoScorta = "fuoco-scorta";
        public const string QuintaNotte = "quinta-notte", SognoQuinto = "sogno-quinto", UltimaCrescita = "ultima-crescita", DopoUltima = "dopo-ultima", ProvaUltima = "prova-ultima", ScontroUltima = "scontro-ultima";
        /// <summary>La conquista di Gormash (<see cref="Conquest"/>): il consiglio, i tre scontri o la strada di nascosto, la culla, e la mattina dopo.</summary>
        public const string Consiglio = "consiglio", Ingresso = "ingresso", ScontroIngresso = "scontro-ingresso", Piazza = "piazza", ScontroPiazza = "scontro-piazza", Salone = "salone", ScontroSalone = "scontro-salone";
        public const string DiNascosto = "di-nascosto", Culla = "culla", Saluto = "saluto", Ritirata = "ritirata";
        public const string Fine = "fine-gormash";
        /// <summary>Dove finivano le partite salvate prima che ci fosse la ricerca di Dagna, della seconda notte, della bestia dei pascoli, dei rami, dei lavori, della missione del capo e della conquista.</summary>
        public const string OldEnd = "fine", DagnaEnd = "fine-dagna", PowersEnd = "fine-poteri", BeastEnd = "fine-bestia", BranchEnd = "fine-rami", JobsEnd = "fine-lavori", RelicEnd = "fine-reliquia";
        /// <summary>Il mondo aperto, dopo la fine del racconto (vedi <see cref="WorldTrip"/>): fermi sulla mappa, il sogno, il voto, la strada, l'agguato, un giro a Gormash.</summary>
        public const string Mondo = "mondo", SognoMondo = "sogno-mondo", VotoMondo = "voto-mondo", Cammino = "cammino", Agguato = "agguato", Giro = "giro";
        /// <summary>Il gufo arriva all'accampamento, in viaggio (vedi <see cref="Bolas"/>).</summary>
        public const string Gufo = "gufo";
        /// <summary>I riposi (vedi <see cref="Rest"/>): breve, lungo, e il sogno di quello lungo quando non c'è altro da sognare.</summary>
        public const string Riposo = "riposo", RiposoLungo = "riposo-lungo", SognoRiposo = "sogno-riposo";
        /// <summary>I paesini (vedi <see cref="Villages"/>): la prima volta che ci entrano, la vigilia dell'assalto, l'assalto, la culla nel pozzo, e se va male.</summary>
        public const string Paesino = "paesino", Vigilia = "vigilia", Assalto = "assalto", ScontroPaesino = "scontro-paesino", CullaPaesino = "culla-paesino", RitirataPaesino = "ritirata-paesino";
        /// <summary>Il secondo patto (vedi <see cref="Rite"/>): l'incontro in locanda, la sera della lettera, e il sogno in cui si firma.</summary>
        public const string Incontro = "incontro", Lettera = "lettera", SognoPatto = "sogno-patto";
        /// <summary>L'assedio di Altamura (vedi <see cref="Siege"/>): la vigilia, l'esercito alle mura, la piazza, la sala del trono, il re deposto, e se va male.</summary>
        public const string VigiliaAltamura = "vigilia-altamura", Mura = "mura", ScontroMura = "scontro-mura", PiazzaAltamura = "piazza-altamura", Trono = "trono", ScontroTrono = "scontro-trono", ReDeposto = "re-deposto", RitirataAltamura = "ritirata-altamura";
        /// <summary>Le altre grandi città (vedi <see cref="Crowns"/>): la vigilia, il palazzo, lo scontro, chi si siede sul trono, e se va male.</summary>
        public const string VigiliaCitta = "vigilia-citta", Palazzo = "palazzo", ScontroPalazzo = "scontro-palazzo", Corona = "corona", RitirataCitta = "ritirata-citta";
        /// <summary>I momenti del secondo gruppo (vedi <see cref="Bands"/>): stanno solo nella partita piccola che li contiene, mai in quella vera.</summary>
        public const string SognoBanda = "sogno-banda", SceltaBanda = "scelta-banda", ScontroBanda = "scontro-banda", AddioBanda = "addio-banda", GildaBanda = "gilda-banda";
        /// <summary>Qualcuno se ne va per la sua strada, e poi alla gilda si sceglie chi viene dopo, o si fa cambio per un lavoro (vedi <see cref="Partings"/>).</summary>
        public const string Addio = "addio", Gilda = "gilda", Alleati = "alleati";
        /// <summary>Qualcuno ha cinque grandi città, un altro Lord o la patrona: il sogno dei cento anni (vedi <see cref="Ages"/>).</summary>
        public const string CentoAnni = "cento-anni";
        /// <summary>Gli eroi trovano Fosco (vedi <see cref="Hunt"/>), si combatte, e si decide dell'ultimo rimasto; e il paesino in rivolta (vedi <see cref="Upkeep"/>).</summary>
        public const string Cacciatori = "cacciatori", ScontroCacciatori = "scontro-cacciatori", DopoCacciatori = "dopo-cacciatori", Rivolta = "rivolta";
    }

    /// <summary>
    /// Tutta la partita della Fase 1: una fotografia, non un registro da rigiocare. Cambiando le regole i salvataggi restano buoni.
    /// Solo campi pubblici e semplici: li scrive JsonUtility, e un campo nuovo parte dal valore che ha qui.
    /// </summary>
    [Serializable]
    public sealed partial class PhaseOneState
    {
        /// <summary>Cambia solo se una fotografia vecchia non si può proprio più leggere.</summary>
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;
        public string step = Steps.Buio;
        /// <summary>A che battuta è il dialogo in corso, e cosa ha scelto finora il giocatore in quel dialogo.</summary>
        public int line;
        public List<int> picks = new List<int>();
        public SavedDice dice = new SavedDice();
        public int day = 1;
        /// <summary>Che ora è, da 0 a 24. È anche l'ora del paese: ce n'è una sola (vedi <see cref="Clock"/>).</summary>
        public float Hour
        {
            get => town.hour;
            set => town.hour = value;
        }

        public int level = 1;
        public int MaxHp => 8 + 6 * level + (gift == Gifts.Constitution ? level : 0) + Partings.Life(this);
        public int power;
        /// <summary>Verso la patrona: da -10 (Obbligato) a +10 (Devoto).</summary>
        public int devotion;
        /// <summary>Tra Fosco e Ottavia.</summary>
        public int bond;
        /// <summary>Tra Fosco e Nello, da quando si è unito.</summary>
        public int nello;
        /// <summary>Quante volte si è disfatto ed è rinato dal bozzolo.</summary>
        public int deaths;
        /// <summary>I segni lasciati dalle suppliche pagate (vedi <see cref="Plea"/>); e se la patrona ha appena pagato, prima che lo scontro si chiuda.</summary>
        public List<string> marks = new List<string>();
        public bool spared;
        /// <summary>Chi sta ai due posti accanto a Fosco (vedi <see cref="Partings"/>), e chi se n'è andato, da tutti i gruppi.</summary>
        public List<Companion> company = new List<Companion>();
        public List<Gone> gone = new List<Gone>();
        /// <summary>Il posto di chi sta salutando stasera, quello rimasto vuoto, e chi si presenta alla gilda. Vuoti = niente di tutto questo.</summary>
        public string leaving = "", hiring = "";
        public List<string> offered = new List<string>();
        /// <summary>Il giorno dell'ultimo addio.</summary>
        public int lastBye;
        /// <summary>Il lavoro che si fa con un altro gruppo, se ce n'è uno (vedi <see cref="Joint"/>).</summary>
        public JointState joint = new JointState();
        /// <summary>Le scelte fatte, da rileggere alla fine.</summary>
        public List<string> notes = new List<string>();
        /// <summary>Vita del goblin della cripta, se Fosco è morto lasciandolo ferito. 0 = intero.</summary>
        public int goblinHp;
        public bool roadWon, ottaviaFell;

        public TownState town = new TownState();
        // Cosa è successo nel sogno, da far vedere a colazione.
        public string forest = "";
        public bool upset;
        public int nightBond;

        /// <summary>Quello che è successo nelle missioni, una parola per fatto (vedi <see cref="Dagna"/>).</summary>
        public List<string> facts = new List<string>();
        /// <summary>Le prove tirate nelle missioni con un filo (vedi <see cref="ThreadChecks"/>). Quelle dei fogli stanno nel foglio.</summary>
        public List<Check> checks = new List<Check>();
        /// <summary>I poteri imparati nel sogno, per nome (vedi <see cref="Spells"/>). La Deflagrazione è sottintesa.</summary>
        public List<string> spells = new List<string>();
        /// <summary>La strada presa al livello 3 (<see cref="Branch.Id"/>), vuota finché non sceglie.</summary>
        public string branch = "";
        /// <summary>Le magie che in automatico non usa mai, e quelle che tiene per i nemici forti (vedi <see cref="Spells.SetHabit"/>).</summary>
        public List<string> never = new List<string>(), strongOnly = new List<string>();
        /// <summary>I fili di Gormash già in mano alla patrona: ne servono 3 su 5 per la missione del capo.</summary>
        public List<string> threads = new List<string>();
        /// <summary>Quelli che si sono spezzati in un assalto andato male: ci sono ancora, ma non aiutano più.</summary>
        public List<string> broken = new List<string>();
        /// <summary>Il giorno dell'ultima volta che il nido ha reso (<see cref="Nest"/>).</summary>
        public int nestDay;
        /// <summary>Gormash da governare, dopo la conquista (vedi <see cref="City"/>).</summary>
        public CityState city = new CityState();
        /// <summary>I paesini vicini, da quando Gormash è presa (vedi <see cref="Villages"/>).</summary>
        public List<VillageState> villages = new List<VillageState>();
        /// <summary>Il Lord che affama le città (vedi <see cref="Devourer"/>).</summary>
        public DevourerState devourer = new DevourerState();
        /// <summary>Il secondo Lord rivale (vedi <see cref="AshKing"/>).</summary>
        public AshKingState ashKing = new AshKingState();
        /// <summary>Il terzo Lord rivale (vedi <see cref="Warden"/>).</summary>
        public WardenState warden = new WardenState();
        /// <summary>Quante volte ha vinto uno di loro, e sono passati cento anni (vedi <see cref="Ages"/>).</summary>
        public AgeState age = new AgeState();
        /// <summary>Le tregue con loro (vedi <see cref="Truces"/>).</summary>
        public List<Truce> truces = new List<Truce>();
        /// <summary>La città che due di loro si litigano (vedi <see cref="Clashes"/>).</summary>
        public ClashState clash = new ClashState();
        /// <summary>Il rito del nuovo patto (vedi <see cref="Rite"/>), i warlock dopo Fosco, e i ragni ricognitori (vedi <see cref="Scouts"/>).</summary>
        public RiteState rite = new RiteState();
        public List<PactedState> pacted = new List<PactedState>();
        public BroodState brood = new BroodState();
        /// <summary>I soldati e l'ariete della patrona (vedi <see cref="Army"/>), e l'assedio di Altamura (vedi <see cref="Siege"/>).</summary>
        public List<TroopState> army = new List<TroopState>();
        public SiegeState siege = new SiegeState();
        /// <summary>Le grandi città dopo Altamura in cui è già successo qualcosa (vedi <see cref="Crowns"/>).</summary>
        public List<CrownState> crowns = new List<CrownState>();
        /// <summary>Gli eroi chiamati dalla gente (vedi <see cref="Hunt"/>), e i conti dell'esercito (vedi <see cref="Upkeep"/>).</summary>
        public HuntState hunt = new HuntState();
        public UpkeepState upkeep = new UpkeepState();
        /// <summary>Quale warlock si sta guardando: vuoto = Fosco, se no il nome di uno in <see cref="pacted"/>.</summary>
        public string follow = "";
        /// <summary>Questa non è la partita, ma un momento di un altro warlock (vedi <see cref="Bands.Stage"/>): chi è, e il Potere che c'era all'inizio.</summary>
        public string guest = "";
        public int lent;
        /// <summary>Le chiacchiere dei fumetti già sentite (vedi <see cref="Chatter"/>), per non ripeterle.</summary>
        public List<string> said = new List<string>();
        /// <summary>Il lavoro della bacheca in corso, o l'ultimo fatto (<see cref="Errand.Id"/>).</summary>
        public string errand = "";
        /// <summary>Le missioni nate dal generatore, tutte, e come la pensa del gruppo chi le ha chieste (vedi <see cref="Quests"/>).</summary>
        public List<Quest> quests = new List<Quest>();
        public List<Regard> regards = new List<Regard>();
        /// <summary>I paesi con la loro gente (vedi <see cref="Residents"/>), il seme di tutti, e i sussurri che stanno ancora crescendo (vedi <see cref="Plots"/>).</summary>
        public List<LivingTown> towns = new List<LivingTown>();
        public int folkSeed;
        public List<Plot> plots = new List<Plot>();
        /// <summary>In prova: quello che la patrona e gli abitanti si sono detti nel sonno (vedi <see cref="Sleepers"/>).</summary>
        public List<SleepTalk> sleepers = new List<SleepTalk>();
        /// <summary>La missione con un filo di cui hanno parlato l'ultima sera, e il giorno (vedi <see cref="Silk"/>); vuoto = nessuna.</summary>
        public string asked = "";
        public int askedOn;
        /// <summary>Le missioni con un filo rimandate.</summary>
        public List<Postponed> postponed = new List<Postponed>();
        /// <summary>Quanti altri lavori hanno fatto dall'ultimo filo.</summary>
        public int sinceSilk;
        /// <summary>L'ultima volta che la bacheca è stata aggiornata: giorno e luogo.</summary>
        public int boardDay;
        public string boardTown = "";
        /// <summary>Le tasche della cintura: quante pozioni Fosco tiene di scorta, oltre a una (vedi <see cref="PotionsWanted"/>). Quelle vere stanno nell'inventario.</summary>
        public int potions = 1;
        /// <summary>Le pozioni sono già nell'inventario: nelle partite di prima erano a parte, e non finivano mai.</summary>
        public bool potionsPacked;
        /// <summary>Il dono scelto al livello 4 (<see cref="Gift.Id"/>), vuoto finché non sceglie.</summary>
        public string gift = "";
        /// <summary>Quante volte ha obbedito a un ordine controvoglia. I segni restano.</summary>
        public int corruption;
        /// <summary>Il gruppo sulla mappa del mondo.</summary>
        public WorldState world = new WorldState();
        /// <summary>Gli incontri e gli scambi con il gufo dell'alba.</summary>
        public BolasState bolas = new BolasState();
        /// <summary>Le abitudini di ognuno, e la giornata nella città in cui sono (vedi <see cref="Routine"/>).</summary>
        public List<Habits> habits = new List<Habits>();
        public TownLife life = new TownLife();

        /// <summary>Le ferite che si portano dietro (vedi <see cref="Rest"/>), e quanti riposi brevi hanno già fatto.</summary>
        public List<Wound> wounds = new List<Wound>();
        public int naps;
        /// <summary>Cosa viene dopo il riposo, e il sogno che fanno se è lungo.</summary>
        public string afterRest = "", afterDream = "";
        /// <summary>I fogli della bacheca li ha già visti in sogno, e lì il giocatore ha potuto dire la sua.</summary>
        public bool sheetsDreamt;
        /// <summary>L'ultimo giorno in cui hanno fatto il giro del mercato.</summary>
        public int tradedOn;

        /// <summary>JsonUtility non sa salvare un campo nullo: questo dice se <see cref="fight"/> vale.</summary>
        public bool fighting;
        public FightState fight = new FightState();

        /// <summary>Il filo è teso: Fosco lo gioca il giocatore.</summary>
        public bool taut = true;

        public static PhaseOneState New(int seed)
        {
            var s = new PhaseOneState { dice = new SavedDice(seed), Hour = 10 };
            s.PackPotions();
            Cast.Sit(s);
            return s;
        }

        public string DevotionText => devotion >= 4 ? "Pende verso Devoto" : devotion <= -2 ? "Pende verso Obbligato" : "A metà tra Devoto e Obbligato";
        /// <summary>Nello viaggia con loro: dalla prima missione, e in ogni caso dopo la bestia dei pascoli.</summary>
        public bool WithNello => Has(Beast.Joined) || threads.Contains(Beast.PoacherThread);

        public string BondText => Between(bond);
        public string NelloText => Between(nello);
        private static string Between(int bond) => bond >= 3 ? "Amicizia" : bond <= -3 ? "Rancore" : "Compagni";

        /// <summary>Il racconto è finito: il gruppo gira il mondo.</summary>
        public bool InWorld => world.at.Length > 0;

        public bool Has(string fact) => facts.Contains(fact);

        /// <summary>Segna un fatto, una volta sola.</summary>
        public void Remember(string fact)
        {
            if (!string.IsNullOrEmpty(fact) && !Has(fact)) facts.Add(fact);
        }

        /// <summary>Una partita finita quando il gioco era più corto riparte da lì: dal voto, se era rimasto in sospeso.</summary>
        public void CatchUp()
        {
            PackPotions();
            Cast.Sit(this);
            if (step == Steps.OldEnd) GoTo(Dreams.VotesForest(this) ? Steps.VersoBosco : Steps.Colazione);
            else if (step == Steps.DagnaEnd) GoTo(Steps.Notte);
            else if (step == Steps.PowersEnd) GoTo(Steps.Mattina);
            else if (step == Steps.BeastEnd) GoTo(Steps.TerzaNotte);
            else if (step == Steps.BranchEnd) GoTo(Steps.MattinaLavori);
            else if (step == Steps.JobsEnd) GoTo(Steps.SognoFogli);
            else if (step == Steps.RelicEnd) Conquest.Begin(this);
        }

        /// <summary>Passa alla tappa dopo, con il dialogo da capo.</summary>
        public void GoTo(string next)
        {
            step = next;
            line = 0;
            picks.Clear();
            Nest.Collect(this);
            Plots.Ripen(this);
        }

        /// <summary>Il giocatore ha scelto: gli effetti contano subito. Falso se non ha abbastanza Potere.</summary>
        /// <param name="alone">Il giocatore non ha detto niente e hanno deciso loro: succede lo stesso, ma non costa Potere e non cambia niente tra lui e Fosco.</param>
        public bool Pick(Line from, int index, bool alone = false)
        {
            var c = from.Choices[index];
            if (!alone)
            {
                if (c.Cost > power) return false;
                power -= c.Cost;
                if (step == Steps.SognoPatto) rite.spent += c.Cost;
                devotion = Math.Max(-10, Math.Min(10, devotion + c.Devotion));
            }
            bond += c.Bond;
            if (step == Steps.Sogno)
            {
                nightBond += c.Bond;
                upset |= c.Upset;
                if (!string.IsNullOrEmpty(c.Forest)) forest = c.Forest;
            }
            Remember(c.Fact);
            if (step == Steps.Capanna) Dagna.Settle(this);
            if (step == Steps.Tana) Beast.Settle(this);
            if (step == Steps.Lavoro && Errands.Of(this) is Story story) story.Track(this, index);
            else if (step == Steps.Lavoro) ThreadChecks.Track(this, errand, index, c.Fact);
            if (step == Steps.Bosco) ThreadChecks.Track(this, Dagna.MillThread, index, c.Fact);
            if (step == Steps.Pascoli) ThreadChecks.Track(this, Beast.PoacherThread, index, c.Fact);
            if (step == Steps.Bivio) Errands.Of(this).Settle(this);
            if (step == Steps.Reliquia) Relic.Settle(this);
            if (step == Steps.QuintaNotte) Relic.Obey(this);
            if (step == Steps.PiazzaAltamura) Siege.Settle(this);
            if (!alone && !string.IsNullOrEmpty(c.Note)) notes.Add(c.Note);
            picks.Add(index);
            line++;
            return true;
        }

        // ---------------------------------------------------------------- scontri

        /// <summary>Lo scontro in corso, o quello nuovo della tappa: il goblin alla porta, la strada con Ottavia, i lupi attorno alla capanna, l'orsa o il bracconiere, chi si mette in mezzo a un lavoro.</summary>
        /// <param name="foscoAt">Da dove parte Fosco nella cripta (dove l'ha portato il giocatore).</param>
        public Fight OpenFight(Spot? foscoAt = null)
        {
            var road = step == Steps.Strada || step == Steps.ScontroStrada;
            var trial = step == Steps.Prova || step == Steps.ScontroProva;
            var mirror = step == Steps.ProvaRamo || step == Steps.ScontroRamo;
            var woods = trial || step == Steps.Bosco || step == Steps.ScontroBosco;
            var pastures = step == Steps.Attesa || step == Steps.ScontroPascoli;
            var ambush = step == Steps.Cammino || step == Steps.Agguato;
            var job = step == Steps.AttesaLavoro || step == Steps.ScontroLavoro ? Errands.Of(this) : null;
            var dead = step == Steps.Cripta || step == Steps.ScontroCripta;
            var last = step == Steps.ProvaUltima || step == Steps.ScontroUltima;
            var escort = step == Steps.Scorta || step == Steps.ScontroScorta;
            var siege = Besieging;
            var village = step == Steps.Assalto || step == Steps.ScontroPaesino;
            var walls = step == Steps.Mura || step == Steps.ScontroMura;
            var throne = step == Steps.Trono || step == Steps.ScontroTrono;
            var palace = step == Steps.Palazzo || step == Steps.ScontroPalazzo;
            var hunted = step == Steps.Cacciatori || step == Steps.ScontroCacciatori;
            if (guest.Length > 0) return new Fight(fight, Bands.ArenaOf(errand), dice);
            var arena = palace ? Arena.Throne : walls || throne ? SiegeFight.ArenaOf(step) : village ? Arena.Village : siege ? ConquestFight.ArenaOf(step) : job != null ? job.Arena : road || ambush || escort || hunted ? Arena.Road : woods ? Arena.Woods : pastures ? Arena.Pastures : Arena.Crypt;
            if (fighting) return new Fight(fight, arena, dice);
            // In questi scontri i nemici hanno meno vita del normale: da solo Fosco deve vincere circa sette volte su dieci.
            var fighters = palace ? CrownFight.Party(this).Concat(CrownFight.Foes(this)).ToList() : walls ? SiegeFight.Column(this).Concat(SiegeFight.OnTheWalls(this)).ToList() : throne ? SiegeFight.Party(this).Concat(SiegeFight.InTheHall(this)).ToList() : village ? VillageFight.Party(this).Concat(VillageFight.Foes(this)).ToList() : siege ? ConquestFight.Party(this, step).Concat(ConquestFight.Foes(this, step)).ToList() : job != null ? job.Fighters(this) : dead || last ? RelicFight.Fighters(this, RelicFight.Dead(this, last)) : escort ? RelicFight.Fighters(this, RelicFight.Escort(this)) : mirror ? DoubleFight.Fighters(this) : trial ? WoodsFight.Nightmare(this) : pastures ? PastureFight.Fighters(this) : woods ? WoodsFight.Fighters(this) : ambush ? Ambush.Fighters(this) : hunted ? Hunt.Fighters(this) : road
                ? new List<Fighter>
                {
                    Put(Fosco(), RoadFight.FoscoAt), Put(Ottavia(), RoadFight.OttaviaAt), Put(Bestiary.Goblin("goblin1", "Goblin", 7), RoadFight.GoblinAt),
                    Put(Bestiary.Goblin("goblin2", "Goblin storto", 7, "goblin-storto"), RoadFight.OtherGoblinAt), Put(Bestiary.Wolf("lupo", "Lupo", 11), RoadFight.WolfAt)
                }
                : new List<Fighter> { Put(Fosco(), foscoAt ?? FirstFight.FoscoAt), Put(Bestiary.Goblin("goblin", "Goblin", 7), FirstFight.GoblinAt) };
            // Nessuno comincia dentro una roccia, o dentro un altro.
            for (var i = 0; i < fighters.Count; i++)
                if (!fighters[i].Absent) Put(fighters[i], arena.Stand(fighters[i].At, fighters.Take(i).Select(f => f.At)));
            var crypt = !road && !woods && !pastures && !ambush && !mirror && !dead && !last && !escort && !siege && !village && !walls && !throne && !hunted && !palace && job == null;
            if (crypt && goblinHp > 0) fighters[1].hp = goblinHp;
            if (road || woods && !trial || pastures || ambush || job != null || dead || escort || village || throne || hunted || palace) Rest.Carry(this, fighters);
            Classes.Match(fighters, fighters.Where(o => !o.mine).ToList());
            var f = Fight.Start(arena, dice, fighters, Cast.Fosco);
            f.S.lessons = crypt && deaths == 0;
            if (arena == Arena.Hall) 
            {
                f.S.reserves = ConquestFight.Reserves(this);
                Classes.Match(fighters, f.S.reserves);
            }
            fight = f.S;
            fighting = true;
            GoTo(palace ? Steps.ScontroPalazzo : hunted ? Steps.ScontroCacciatori : walls ? Steps.ScontroMura : throne ? Steps.ScontroTrono : village ? Steps.ScontroPaesino : siege ? arena == Arena.Gate ? Steps.ScontroIngresso : arena == Arena.Square ? Steps.ScontroPiazza : Steps.ScontroSalone : job != null ? Steps.ScontroLavoro : dead ? Steps.ScontroCripta : last ? Steps.ScontroUltima : escort ? Steps.ScontroScorta : road ? Steps.ScontroStrada : trial ? Steps.ScontroProva : woods ? Steps.ScontroBosco : pastures ? Steps.ScontroPascoli : ambush ? Steps.Agguato : mirror ? Steps.ScontroRamo : Steps.Scontro);
            return f;
        }

        /// <summary>È uno dei tre scontri dell'assalto, o sta per cominciare.</summary>
        private bool Besieging => step == Steps.Ingresso || step == Steps.ScontroIngresso || step == Steps.Piazza || step == Steps.ScontroPiazza || step == Steps.Salone || step == Steps.ScontroSalone;

        /// <summary>Fosco pronto a combattere: sano, con i suoi poteri e le cariche piene.</summary>
        public Fighter Fosco()
        {
            var f = Wardrobe.Dress(Bestiary.Fosco(MaxHp, MaxHp, PotionsForFight), KitOf(Cast.Fosco), Wardrobe.BodyOf(this, Cast.Fosco));
            Supplies.Pack(f, bag.Where(x => !x.Empty).SelectMany(x => Enumerable.Repeat(x.item, x.count)));
            f.spells.AddRange(spells);
            f.charges = spells.Count > 0 ? Spells.Charges(level) : 0;
            f.branch = branch;
            if (level >= 5) f.blasts = 2;
            f.TakeHabits(this);
            Gifts.Find(gift)?.Apply(f);
            var whole = f.maxHp;
            foreach (var m in Bands.Marks.Where(m => marks.Contains(m.Id))) m.Apply(f, level);
            f.hp += f.maxHp - whole;
            return f;
        }

        /// <summary>I compagni crescono con lui, dal livello 4, e di nuovo al 5.</summary>
        public Fighter Ottavia() => Partings.Fighter(this, Cast.Ottavia) ?? Trained(Grown(Dressed(Bestiary.Ottavia(), Cast.Ottavia)));
        public Fighter Nello() => Partings.Fighter(this, Cast.Nello) ?? Trained(Grown(Dressed(Bestiary.Nello(), Cast.Nello)));
        private Fighter Trained(Fighter f) => Classes.Train(f, f.id, level, KitOf(f.id));

        private Fighter Dressed(Fighter f, string who)
        {
            f.potions = KitOf(who).potions;
            return Wardrobe.Dress(f, KitOf(who), Wardrobe.BodyOf(this, who));
        }

        private static bool Friend(string id) => id == Cast.Ottavia || id == Cast.Nello;

        private Fighter Grown(Fighter f)
        {
            if (level < 4) return f;
            f.maxHp += 6;
            f.hp = f.maxHp;
            f.toHit++;
            if (level < 5) return f;
            f.hp = f.maxHp += 6;
            f.damageBonus++;
            return f;
        }

        internal static Fighter Put(Fighter f, Spot at)
        {
            f.MoveTo(at);
            return f;
        }

        /// <summary>
        /// Chiude lo scontro. Nella cripta, se Fosco cade, rinasce nel bozzolo e il goblin resta ferito; sulla strada non si ripete:
        /// si riforma, rifà il cammino, e Ottavia lo ha visto morire.
        /// </summary>
        /// <returns>Quello che si è guadagnato, o null se non c'è niente da prendere.</returns>
        public Spoils CloseFight()
        {
            if (!fighting) return null;
            if (guest.Length > 0)
            {
                // Quello che è successo lo legge Bands.Finish, dallo scontro finito.
                fighting = false;
                return null;
            }
            var road = step == Steps.ScontroStrada;
            var woods = step == Steps.ScontroBosco;
            var pastures = step == Steps.ScontroPascoli;
            var ambush = step == Steps.Agguato;
            var job = step == Steps.ScontroLavoro ? Errands.Of(this) : null;
            var won = fight.won;
            var dead = step == Steps.ScontroCripta;
            var escort = step == Steps.ScontroScorta;
            var siege = Besieging;
            var village = step == Steps.ScontroPaesino;
            var throne = step == Steps.ScontroTrono;
            var palace = step == Steps.ScontroPalazzo;
            var hunted = step == Steps.ScontroCacciatori;
            if (step == Steps.ScontroMura)
            {
                // Qui Fosco non c'è: ha combattuto l'esercito, e il bottino resta a chi abita lì.
                Siege.CloseGate(this, fight, won);
                fighting = false;
                fight = new FightState();
                Clock.Pass(this, Clock.Fight);
                GoTo(won ? Steps.PiazzaAltamura : Steps.RitirataAltamura);
                return null;
            }
            if (step == Steps.ScontroProva || step == Steps.ScontroRamo || step == Steps.ScontroUltima)
            {
                // È un sogno: non si guadagna e non si perde niente.
                facts.Remove(Lesson.Won);
                if (won) Remember(Lesson.Won);
                fighting = false;
                fight = new FightState();
                GoTo(step == Steps.ScontroUltima ? Steps.DopoUltima : step == Steps.ScontroRamo ? Steps.DopoRamo : Steps.DopoProva);
                return null;
            }
            var fosco = fight.fighters.Find(f => f.id == Cast.Fosco);
            // Al primo scontro si impara: se Fosco si disfa, al secondo tentativo la pozione c'è di nuovo.
            if (fosco != null && (won || step != Steps.Scontro))
                for (var left = Count(Items.Potion) - fosco.potions; left > 0; left--) Take(Items.Potion);
            foreach (var f in fight.fighters.Where(f => f.mine && !f.pacted && Friend(f.id)))
            {
                KitOf(f.id).potions = f.potions;
                Classes.Keep(KitOf(f.id), f);
            }
            foreach (var f in fight.fighters.Where(f => f == fosco || f.mine && Friend(f.id))) Supplies.Used(this, f.id, f);
            Clock.Pass(this, Clock.Fight);
            var afterAmbush = ambush ? Ambush.Close(this, won) : null;
            if (woods)
            {
                if (won) bond++;
                else
                {
                    // Ottavia finisce i lupi dalla capanna; lui deve rifare la strada dalla rovina.
                    Plea.Fell(this, Dagna.Lost);
                    if (!spared) day += 2;
                    notes.Add(spared ? "I lupi hanno vinto davanti alla capanna, ma non hanno mangiato nessuno" : "I lupi hanno disfatto Fosco davanti alla capanna");
                }
            }
            else if (pastures)
            {
                if (won) nello++;
                else
                {
                    Plea.Fell(this, Beast.Lost);
                    if (!spared) day += 2;
                    if (!spared) notes.Add(Beast.Result(this) == Beast.Ending.Hunt ? "Il bracconiere ha disfatto Fosco davanti alla tana" : "L’orsa ha disfatto Fosco davanti alla tana");
                }
            }
            else if (job != null)
            {
                Joint.Close(this, fight);
                if (!won)
                {
                    Plea.Fell(this, job.Lost);
                    if (!spared) day += 2;
                    notes.Add(spared ? $"Il lavoro «{job.Title}» è quasi finito male" : $"Fosco è stato disfatto durante il lavoro «{job.Title}»");
                }
            }
            else if (hunted)
            {
                Hunt.Close(this, fight, won);
                if (won) bond++;
                else
                {
                    Plea.Fell(this, HuntTales.Fell);
                    world.limping = world.target.Length > 0;
                    if (!spared) day += 2;
                }
            }
            else if (siege) Conquest.Close(this, won);
            else if (village) Villages.Close(this, won);
            else if (palace)
            {
                if (won) bond++;
                Crowns.Close(this, won);
            }
            else if (throne)
            {
                if (won) bond++;
                else Plea.Fell(this, SiegeTales.Fell);
                Siege.CloseThrone(this, fight, won);
            }
            else if (dead)
            {
                // Il bozzolo è lì accanto: per una volta non deve rifare la strada.
                if (!won)
                {
                    Remember(Relic.LostCrypt);
                    notes.Add("Gorrok ha disfatto Fosco a tre passi dal bozzolo");
                }
            }
            else if (escort)
            {
                if (won) bond++;
                // Si decide qui, perché quello che si sussurra al fuoco può ancora cambiare il legame.
                if (bond >= 2) Remember(Relic.OneOfHers);
                if (!won)
                {
                    Plea.Fell(this, Relic.LostEscort);
                    if (!spared) day += 2;
                    notes.Add(spared ? "Le guardie del capo hanno vinto sulla strada, e si sono fidate troppo" : "Le guardie del capo hanno disfatto Fosco sulla strada");
                }
            }
            else if (road)
            {
                roadWon = won;
                ottaviaFell = !fight.fighters.First(f => f.id == Cast.Ottavia).Alive;
                if (won) bond++;
                else notes.Add("Fosco è morto davanti a Ottavia, ed è tornato");
            }
            else if (!ambush && !won) goblinHp = Math.Max(3, fight.fighters.First(f => !f.mine).hp);
            // L'assalto a Gormash è una battaglia sola in tre parti, e nella prima cripta il bozzolo è lì accanto: lì le ferite non restano.
            if (road || woods || pastures || ambush || job != null || dead || escort || village || throne || hunted || palace)
            {
                if (!won && spared) Rest.Halve(this);
                else if (won || road || dead) Rest.Hurt(this, fight.fighters);
                // Chi perde per strada ci mette giorni a ritrovarsi, e intanto guarisce.
                else Rest.Mend(this);
                if (!won && !spared) Rest.Reborn(this);
                if (won) Rest.Forage(this, fight.fighters);
            }
            Spoils spoils = null;
            if (won)
            {
                var kit = KitOf(Cast.Fosco);
                spoils = Loot.Collect(this, fight);
                spoils.Power = 1 + (kit.Worn.Any(i => i.Perk == Items.Vigil) ? 1 : 0) + (kit.Worn.Any(i => i.Perk == Items.Plot) ? 2 : 0);
                power += spoils.Power;
            }
            else if (!spared) deaths++;
            spared = false;
            fighting = false;
            fight = new FightState();
            GoTo(palace ? won ? Steps.Corona : Steps.RitirataCitta : hunted ? Steps.DopoCacciatori : throne ? won ? Steps.ReDeposto : Steps.RitirataAltamura : village ? won ? Steps.CullaPaesino : Steps.RitirataPaesino : siege ? won ? Conquest.Next(this) : Steps.Ritirata : job != null ? Steps.DopoLavoro : dead ? Steps.Reliquia : escort ? Steps.FuocoScorta : ambush ? afterAmbush : woods ? Steps.Capanna : pastures ? Steps.Cuccioli : road ? Steps.Fuoco : won ? Steps.Vittoria : Steps.Rinascita);
            return spoils;
        }
    }

    /// <summary>Dove stanno i due del primo scontro.</summary>
    public static class FirstFight
    {
        public static readonly Spot CocoonAt = new Spot(-6.5f, -3.2f);
        /// <summary>La porta: quando Fosco arriva a meno di <see cref="DoorReach"/> da qui spunta il goblin.</summary>
        public static readonly Spot DoorAt = new Spot(-1.4f, 1.2f);
        public const float DoorReach = 3.6f;
        public static readonly Spot FoscoAt = new Spot(-3.2f, 1.2f);
        public static readonly Spot GoblinFrom = new Spot(8.2f, 2.2f), GoblinAt = new Spot(5.9f, 1f);
    }

    /// <summary>Dove stanno i cinque dello scontro sulla strada.</summary>
    public static class RoadFight
    {
        public static readonly Spot FoscoAt = new Spot(-6.2f, 1.1f), OttaviaAt = new Spot(-1.6f, 1.7f);
        public static readonly Spot GoblinAt = new Spot(4, 0.2f), OtherGoblinAt = new Spot(5.7f, -2.9f), WolfAt = new Spot(7.6f, 0.6f);
        public static readonly Spot CampAt = new Spot(20, 0.6f);
    }

    /// <summary>I lupi attorno alla capanna, e da dove arrivano Fosco e Ottavia.</summary>
    public static class WoodsFight
    {
        public static readonly Spot TraceAt = new Spot(-18, 1.5f);
        public static readonly Spot FoscoAt = new Spot(-6.6f, 0.4f), OttaviaAt = new Spot(-4.2f, 0.8f), NelloAt = new Spot(-5.6f, -1);
        /// <summary>Nel sogno parte un passo più avanti: il primo lupo è già a tiro di ragnatela.</summary>
        public static readonly Spot DreamerAt = new Spot(-5.5f, 0.2f);
        /// <summary>Davanti alla porta, sulla veranda.</summary>
        public static readonly Spot DoorAt = new Spot(6.6f, -3.6f);
        private static readonly Spot[] WolvesAt = { new Spot(4, 0.6f), new Spot(5.4f, 3.2f), new Spot(7.6f, 0.2f), new Spot(7.5f, 3.6f) };
        private static readonly string[] Looks = { "lupo", "lupa", "lupo", "lupa" };

        /// <summary>I lupi che ci sono: due se sono arrivati in silenzio, tre se li hanno sentiti. Con Nello, uno in più.</summary>
        public static List<Fighter> Wolves(PhaseOneState s)
        {
            var names = new[] { "Lupo", "Lupa", "Lupo zoppo", "Lupa vecchia" };
            var all = new List<Fighter>();
            var quiet = s.Has(Dagna.Quiet);
            var hp = s.WithNello ? quiet ? 22 : 13 : quiet ? 13 : 8;
            for (var i = 0; i < (quiet ? 2 : 3) + (s.WithNello ? 1 : 0); i++) all.Add(PhaseOneState.Put(Bestiary.Wolf("lupo" + (i + 1), names[i], hp, Looks[i]), WolvesAt[i]));
            return all;
        }

        /// <summary>Gli stessi lupi come li ricorda Fosco nel sogno: tre, e più grossi.</summary>
        public static List<Fighter> Nightmare(PhaseOneState s)
        {
            var names = new[] { "Lupo sognato", "Lupa sognata", "Lupo con troppi denti", "Lupa con la voce di Ottavia" };
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), DreamerAt), PhaseOneState.Put(s.Ottavia(), OttaviaAt) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), NelloAt));
            for (var i = 0; i < (s.WithNello ? 4 : 3); i++) all.Add(PhaseOneState.Put(Bestiary.Wolf("lupo" + (i + 1), names[i], s.WithNello ? 19 : 11, Looks[i]), WolvesAt[i]));
            return all;
        }

        public static List<Fighter> Fighters(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), FoscoAt), PhaseOneState.Put(s.Ottavia(), OttaviaAt) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), NelloAt));
            all.AddRange(Wolves(s));
            ThreadChecks.Match(s, Dagna.MillThread, all);
            return all;
        }
    }

    /// <summary>La cripta sognata nella terza notte: tutto il gruppo contro uno uguale a Fosco e i lupi che si porta dietro.</summary>
    public static class DoubleFight
    {
        public static readonly Spot FoscoAt = new Spot(-5.4f, 0.9f), OttaviaAt = new Spot(-2.6f, 1.6f), NelloAt = new Spot(-4, 2.9f), DoubleAt = new Spot(5.6f, 0.9f);
        private static readonly Spot[] WolvesAt = { new Spot(6.6f, 3.2f), new Spot(7.6f, 1.6f) };

        /// <summary>Se Nello non c'è ancora, sono in due contro due.</summary>
        private static List<Fighter> Foes(bool withNello)
        {
            var all = new List<Fighter> { PhaseOneState.Put(Bestiary.Double(withNello ? 46 : 38), DoubleAt), PhaseOneState.Put(Bestiary.Wolf("lupo1", "Lupo sognato", withNello ? 27 : 20), WolvesAt[0]) };
            if (withNello) all.Add(PhaseOneState.Put(Bestiary.Wolf("lupo2", "Lupa sognata", 27, "lupa"), WolvesAt[1]));
            return all;
        }

        public static List<Fighter> Fighters(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), FoscoAt), PhaseOneState.Put(s.Ottavia(), OttaviaAt) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), NelloAt));
            all.AddRange(Foes(s.WithNello));
            return all;
        }
    }

    /// <summary>I pascoli: dove sono le tracce, la tana, e chi si combatte.</summary>
    public static class PastureFight
    {
        public static readonly Spot TraceAt = new Spot(-18, 1.5f);
        public static readonly Spot FoscoAt = new Spot(-5, 0.6f), OttaviaAt = new Spot(-2.6f, 1.2f), NelloAt = new Spot(-4.4f, 2.7f);
        /// <summary>Sulla roccia, se gli hai fatto preparare l'agguato.</summary>
        public static readonly Spot LedgeAt = new Spot(-5.3f, -2.6f);
        public static readonly Spot DenAt = new Spot(7, -4.2f), BearAt = new Spot(5.6f, -0.6f);
        public static readonly Spot[] CubsAt = { new Spot(6.6f, -3.9f), new Spot(7.7f, -3.6f) };
        private static readonly Spot[] PoachersAt = { new Spot(5.8f, 0.2f), new Spot(7.2f, 2.4f), new Spot(7.8f, -1.4f) };
        /// <summary>Sotto questa parte della sua vita l'orsa smette, se la vogliono curare.</summary>
        private const float Tired = 0.35f;

        public static Spot FoscoFrom(PhaseOneState s) => s.Has(Beast.Ambush) ? LedgeAt : FoscoAt;

        public static List<Fighter> Foes(PhaseOneState s)
        {
            if (Beast.Result(s) == Beast.Ending.Hunt)
            {
                var alone = s.Has(Beast.Arrow);
                var boss = Bestiary.Poacher(27);
                boss.yields = 4;
                var all = new List<Fighter> { PhaseOneState.Put(boss, PoachersAt[0]), PhaseOneState.Put(Bestiary.Thug("compare1", "Compare", alone ? 41 : 16, "compare"), PoachersAt[1]) };
                if (!alone) all.Add(PhaseOneState.Put(Bestiary.Thug("compare2", "Compare zitto", 16, "compare-zitto"), PoachersAt[2]));
                return all;
            }
            var bear = Bestiary.Bear(56);
            // Con l'agguato il primo sasso è già andato a segno.
            if (s.Has(Beast.Ambush)) bear.hp -= 3;
            if (Beast.Result(s) == Beast.Ending.Heal) bear.yields = (int)(bear.maxHp * Tired);
            return new List<Fighter> { PhaseOneState.Put(bear, BearAt) };
        }

        public static List<Fighter> Fighters(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), FoscoFrom(s)), PhaseOneState.Put(s.Ottavia(), OttaviaAt), PhaseOneState.Put(s.Nello(), NelloAt) };
            all.AddRange(Foes(s));
            ThreadChecks.Match(s, Beast.PoacherThread, all);
            return all;
        }
    }
}
