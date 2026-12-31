using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Dove sta il gruppo sulla mappa del mondo e cosa sta per fare. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class WorldState
    {
        /// <summary>Il luogo in cui si trovano, o da cui sono partiti. Vuoto = il mondo non si è ancora aperto.</summary>
        public string at = "";
        /// <summary>Dove stanno andando; vuoto = sono fermi.</summary>
        public string target = "";
        /// <summary>Strada già fatta in questo viaggio, in unità di mappa.</summary>
        public float walked;
        /// <summary>A che punto della strada c'è l'agguato; meno di zero = nessuno.</summary>
        public float ambushAt = -1;
        public List<string> visited = new List<string>();
        /// <summary>La città scelta: non cambia finché non ci arrivano, nemmeno se perdono un agguato.</summary>
        public string goal = "";
        /// <summary>Il paesino che hanno l'ordine di prendere (vuoto = nessuno): ci vanno e basta, senza votare (vedi <see cref="Villages"/>).</summary>
        public string order = "";
        /// <summary>La strada di questo viaggio, luogo per luogo, da <see cref="at"/> alla meta; e l'ultimo luogo passato.</summary>
        public List<string> route = new List<string>();
        public string last = "";
        /// <summary>Il bivio di cui decidono stasera (vuoto = nessuno), e l'ultimo già deciso.</summary>
        public string fork = "", decided = "";
        /// <summary>Fin dove vale l'ultimo tiro degli agguati, in strada fatta.</summary>
        public float rollAt;
        /// <summary>
        /// Di cosa si vota: le città tra cui scegliere, o a un bivio il primo luogo di ogni strada.
        /// La prima la vuole Fosco, la seconda Ottavia, la terza è una voce di strada.
        /// </summary>
        public List<string> ideas = new List<string>();
        /// <summary>La meta suggerita nel sogno (vuota = lo hai lasciato scegliere) e in che modo.</summary>
        public string push = "", how = "";
        public int trips, ambushes;
        /// <summary>I lavori presi da quando sono arrivati dove si trovano.</summary>
        public int jobs;
        /// <summary>Quante volte più in fretta passa la strada: 1, 2 o 4.</summary>
        public int speed = 1;
        /// <summary>Li ha già guardati camminare da vicino: non serve più dirgli che si può.</summary>
        public bool looked;
        /// <summary>L'ultimo giorno passato in giro per Gormash.</summary>
        public int strolledOn;
        /// <summary>Quanti pareggi di fila ha perso Fosco nei voti; negativo se li ha vinti.</summary>
        public int yielded;
        /// <summary>Il pericolo della meta verso cui camminano: decide chi li aspetta per strada.</summary>
        public int threat = 15;
        /// <summary>A che ora sono arrivati dove si trovano: più è tardi, più è facile che il giorno dopo vogliano restare.</summary>
        public float arrived = TownDay.MorningHour;
        /// <summary>Da quando sono qui, e da quando possono guardare la bacheca: in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public float since, boardFrom;
        /// <summary>Hanno già dormito qui, da quando sono arrivati o tornati da un lavoro: in città lo fanno la prima notte.</summary>
        public bool slept;
        /// <summary>Adesso si vota se restare un altro giorno in città; e l'ultimo giorno in cui sono rimasti.</summary>
        public bool stay;
        public int stayedOn;
        /// <summary>Fosco si è appena rifatto: è caduto nell'ultimo agguato.</summary>
        public bool fell;
        /// <summary>Hanno perso un agguato, e vanno piano fino al luogo più vicino.</summary>
        public bool limping;
        /// <summary>Dove si fa la missione a cui sono arrivati, che di solito non è un luogo della mappa: a che punto (0-1) della strada tra questi due. Vuoto = nessuna.</summary>
        public string siteFrom = "", siteTo = "";
        public float site;
    }

    /// <summary>
    /// La vita sulla mappa del mondo. In ogni città ognuno fa il suo giro degli edifici fino a sera (<see cref="Routine"/>), si ritrovano,
    /// dormono, e la mattina dopo decidono: un lavoro della bacheca, un altro giorno lì, o la prossima meta. La meta è sempre una città, e resta quella finché non arrivano. Per strada
    /// camminano giorno e notte: si fermano a un bivio per votare, e dove si può riposare se ne hanno bisogno. Decidono loro, la patrona può
    /// suggerire solo nel sogno, cioè nei riposi lunghi. Qui stanno regole e battute, la schermata mostra soltanto.
    /// </summary>
    public sealed class WorldTrip
    {
        public const string Home = "gormash", Ruin = "resti_di_gorrok";
        /// <summary>Unità di mappa in una tappa, cioè in undici ore di cammino.</summary>
        public const float DayWalk = 42;
        public const float UnitsPerHour = DayWalk / 11;
        /// <summary>Unità di mappa al secondo, a 1x: una tappa dura quasi cinque minuti.</summary>
        public const float Speed = UnitsPerHour / Timing.IdleHour;
        /// <summary>Con loro c'è un ranger che sa dove mettere i piedi.</summary>
        private bool Guided => Partings.Trades(S).Any(cls => Classes.Guides(cls, S.level));
        private float Pace => Speed * (Guided ? Classes.GuidedPace : 1) * (S.step == Steps.DalLavoro && Quests.Find(S, S.errand)?.shortcut == true ? Shortcut : 1);
        /// <summary>Quanto fanno prima, se sulle tracce hanno trovato una scorciatoia (<see cref="Checks"/>).</summary>
        private const float Shortcut = 1.6f;
        /// <summary>Quante ore stanno almeno in un paesino, e dopo quante da quando arrivano (o tornano da un lavoro) guardano la bacheca.</summary>
        public const float CityStay = 24, BoardAfter = 2;
        /// <summary>A quest'ora la gente è in giro: si guardano i fogli. E dopo quest'altra non si comincia a votare: aspettano il mattino.</summary>
        private const float PeopleFrom = 7, PeopleTo = 20, VotesTo = 22;
        /// <summary>In città vanno a dormire tra queste ore.</summary>
        internal const float BedFrom = 21, BedTo = 5;
        /// <summary>Da quest'ora sono a tavola, e si parla di cose serie.</summary>
        private const float SupperFrom = 19;
        /// <summary>Di quante città vicine si parla quando c'è da scegliere la meta.</summary>
        private const int Heard = 6;
        /// <summary>Una strada è un'alternativa se non è più lunga della più corta di così.</summary>
        private const float Detour = 1.6f;
        /// <summary>Se si fermano a dormire per strada, nel sogno si parla già del bivio a cui arrivano entro queste ore.</summary>
        private const float ForkAhead = 14;
        /// <summary>Ogni quanta strada si tira per un agguato.</summary>
        private const float Stretched = 3 * DayWalk;
        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, Tale = "";

        public PhaseOneState S { get; }
        public WorldState W => S.world;
        public WorldMap Map { get; }

        public WorldTrip(PhaseOneState state, WorldMap map)
        {
            S = state;
            Map = map;
            Open();
            // Un racconto ripreso da Gormash in poi: la strada dalla rovina è già fatta.
            if (Leg != null && Leg.A == Home)
                foreach (var id in Map.Path(Ruin, Home)) Visit(id);
        }

        /// <summary>Il mondo si apre: da qui in poi la strada la votano loro. Finché dura il racconto non serve.</summary>
        public void Open()
        {
            Villages.Appear(S, Map);
            Truces.Tick(S, Map);
            Clashes.Tick(S, Map);
            Devourer.Tick(S, Map);
            AshKing.Tick(S, Map);
            Warden.Tick(S, Map);
            if (Leg != null || !S.InWorld && S.step != Steps.Mondo) return;
            if (W.at.Length == 0 || Map.Get(W.at) == null) Begin();
            // Partite salvate quando si andava ovunque: chi è fermo sceglie una città, chi cammina finisce il viaggio.
            else if (S.step == Steps.Mondo && W.target.Length == 0 && W.goal.Length == 0 && !W.ideas.All(IsGoal)) Plan();
            if (W.target.Length > 0 && W.route.Count == 0) (W.goal, W.route) = (W.target, Map.Path(W.at, W.target));
            SeekRefuge();
        }

        /// <summary>La strada del racconto, o di un lavoro, che si fa in questa tappa; null se sono in viaggio per conto loro.</summary>
        public StoryLeg Leg
        {
            get
            {
                if (S.step != Steps.VersoLavoro && S.step != Steps.DalLavoro) return StoryRoad.For(S.step);
                var job = S.step + S.errand;
                if (_jobFor != job) (_jobFor, _job) = (job, Quests.Leg(S, Map));
                return _job;
            }
        }

        private string _jobFor;
        private StoryLeg _job;

        /// <summary>Da dove si misurano le distanze.</summary>
        private string From => Leg != null ? Leg.A : W.at;

        /// <summary>Da capo: di nuovo a Gormash, con delle strade tra cui scegliere (vedi <see cref="Ages"/>).</summary>
        internal static void Restart(PhaseOneState s, WorldMap map) => new WorldTrip(s, map).Begin();

        /// <summary>La prima volta sono a Gormash, e conoscono solo la strada fatta dalla rovina.</summary>
        private void Begin()
        {
            W.at = Home;
            W.target = "";
            W.walked = 0;
            Settle();
            foreach (var id in Map.Path(Ruin, Home)) Visit(id);
            Visit(Home);
            Plan();
        }

        /// <summary>Da adesso sono qui.</summary>
        private void Settle()
        {
            W.arrived = S.Hour;
            W.since = Clock.Now(S);
            W.boardFrom = W.since + BoardAfter;
            W.slept = false;
        }

        private void Visit(string id)
        {
            if (!W.visited.Contains(id)) W.visited.Add(id);
        }

        // ---------------------------------------------------------------- mete

        public Region Here => Map.Get(W.at);
        /// <summary>Il nome di un luogo. A un bivio due accampamenti possono chiamarsi uguale: allora si dice anche da che parte sono.</summary>
        public string NameOf(string id)
        {
            var name = Map.Get(id)?.Name ?? "";
            if (!Deciding || !W.ideas.Contains(id) || !W.ideas.Any(o => o != id && Map.Get(o).Name == name)) return name;
            Region a = Map.Get(W.fork), b = Map.Get(id);
            var side = (int)Math.Round(Math.Atan2(a.Y - b.Y, b.X - a.X) / (Math.PI / 4) + 8) % 8;
            return $"{name} a {new[] { "est", "nord-est", "nord", "nord-ovest", "ovest", "sud-ovest", "sud", "sud-est" }[side]}";
        }

        /// <summary>I luoghi di cui hanno sentito parlare: la meta, e quelli tra cui scegliere.</summary>
        public IEnumerable<string> Told => Leg != null ? Enumerable.Empty<string>() : W.goal.Length > 0 ? W.ideas.Append(W.goal) : W.ideas;

        /// <summary>I luoghi conosciuti: dove sono stati, quelli in fondo alle strade che partono da lì, quelli di cui si parla, quelli raggiunti dalla carovana di Gormash, e i paesini lì attorno.</summary>
        public HashSet<string> Known() => new HashSet<string>(W.visited.Concat(W.visited.SelectMany(Map.Neighbors)).Concat(Told).Concat(S.city.reached).Concat(S.villages.Select(v => v.id)).Concat(S.brood.tips).Concat(Devourer.Heard(S) is { Length: > 0 } hungry ? new[] { hungry } : new string[0]).Concat(S.rite.seats.Where(x => x.heard || x.met).Select(x => x.city)));

        public float Length(string to) => Map.PathLength(Way(to));
        /// <summary>Quante ore di cammino, giorno e notte.</summary>
        public int Hours(string to) => Math.Max(1, (int)Math.Round(Length(to) / UnitsPerHour));
        private static int Marches(float length) => Math.Max(1, (int)Math.Round(length / DayWalk));
        /// <summary>Quanto è lunga una strada, a parole.</summary>
        private string Time(string to)
        {
            var hours = Hours(to);
            var days = (int)Math.Round(hours / 24f);
            return hours < 20 ? hours == 1 ? "un’ora" : $"{hours} ore" : days <= 1 ? "un giorno" : $"{days} giorni";
        }

        /// <summary>Una città maggiore: solo queste si scelgono come meta.</summary>
        public static bool IsCity(Region r) => r != null && (r.SiteType == "capitale" || r.SiteType == "citta" || r.SiteType == "porto");
        /// <summary>Una città per dormire: ci fanno solo riposi lunghi. Gormash conta.</summary>
        private static bool InCity(Region r) => IsCity(r) || r?.Id == Home;
        /// <summary>Un luogo in cui si fermano almeno un giorno anche se è solo lungo la strada: una città, o un paesino in cui c'è ancora da conoscere qualcuno.</summary>
        private bool IsStop(Region r) => IsCity(r) || r != null && Villages.Unsettled(Villages.Find(S, r.Id));
        /// <summary>A Gormash, che è un villaggio, si torna solo finché restano fili da prendere; e così negli altri paesini.</summary>
        private bool IsGoal(string id) => IsStop(Map.Get(id)) || id == Home && W.at != Home && S.threads.Count < 5;

        /// <summary>
        /// La strada più conveniente via terra, senza passare da <paramref name="avoid"/>: conta la lunghezza, e un luogo pericoloso la fa sembrare
        /// più lunga. Vuota se non c'è.
        /// </summary>
        private List<string> Route(string from, string to, ICollection<string> avoid = null)
        {
            var cost = new Dictionary<string, float> { [from] = 0 };
            var previous = new Dictionary<string, string> { [from] = null };
            var open = new HashSet<string> { from };
            while (open.Count > 0)
            {
                var here = open.OrderBy(id => cost[id]).ThenBy(id => id, StringComparer.Ordinal).First();
                if (here == to) break;
                open.Remove(here);
                foreach (var next in Map.Neighbors(here))
                {
                    if (avoid != null && avoid.Contains(next) || Map.IsSeaRoad(here, next)) continue;
                    var c = cost[here] + WorldMap.Distance(Map.Get(here), Map.Get(next)) * (next == to ? 1 : Weight(DangerOf(Map.Get(next))));
                    if (cost.TryGetValue(next, out var old) && old <= c) continue;
                    (cost[next], previous[next]) = (c, here);
                    open.Add(next);
                }
            }
            var path = new List<string>();
            if (!cost.ContainsKey(to)) return path;
            for (var id = to; id != null; id = previous[id]) path.Insert(0, id);
            return path;
        }

        private static float Weight(Danger.Grade g) => g == Danger.Grade.Easy ? 1 : g == Danger.Grade.Medium ? 1.1f : g == Danger.Grade.Hard ? 1.4f : 2.2f;

        /// <summary>Le strade che da un bivio portano alla meta senza tornare indietro, dalla più conveniente. Una sola, o due uguali, non sono un bivio.</summary>
        private List<List<string>> Ways(string fork)
        {
            var done = new HashSet<string>(W.route.Take(W.route.IndexOf(fork) + 1));
            var ways = new List<List<string>>();
            foreach (var next in Map.Neighbors(fork).OrderBy(id => id, StringComparer.Ordinal))
            {
                if (done.Contains(next) || Map.IsSeaRoad(fork, next)) continue;
                var rest = Route(next, W.goal, done);
                if (rest.Count > 0) ways.Add(rest.Prepend(fork).ToList());
            }
            if (ways.Count < 2) return ways;
            var shortest = ways.Min(Map.PathLength);
            ways = ways.Where(way => Map.PathLength(way) <= shortest * Detour)
                .OrderBy(way => Map.PathLength(way) * Weight(Grade(Threat(way, ways)))).ThenBy(way => way[1], StringComparer.Ordinal).Take(3).ToList();
            var same = ways.All(way => Marches(Map.PathLength(way)) == Marches(Map.PathLength(ways[0])) && Grade(Threat(way, ways)) == Grade(Threat(ways[0], ways)));
            return same ? ways.Take(1).ToList() : ways;
        }

        /// <summary>Il pericolo di una strada è quello del suo luogo peggiore; tra più strade contano solo i luoghi che non hanno in comune.</summary>
        private int Threat(List<string> way, List<List<string>> others = null)
        {
            var own = way.Skip(1).Where(id => others == null || !others.All(o => o.Contains(id))).ToList();
            return (own.Count > 0 ? own : way.Skip(1)).Select(id => Map.Get(id).Threat).DefaultIfEmpty(0).Max();
        }

        /// <summary>La strada per una meta di cui si parla: a un bivio, quella che comincia da lì.</summary>
        private List<string> Way(string id)
        {
            if (Deciding && W.ideas.Contains(id)) return Ways(W.fork).FirstOrDefault(way => way[1] == id) ?? new List<string> { W.fork };
            if (Walking && id == W.target) return W.route;
            var land = Route(From, id);
            return land.Count > 0 ? land : Map.Path(From, id);
        }

        private int WayThreat(string id) => Threat(Way(id), Deciding ? Ways(W.fork) : null);

        /// <summary>
        /// Di che città si parla. Fosco vuole quella più comoda, Ottavia una nuova dove serva una spada: ma non da morirci.
        /// Se la meta c'è già (hanno perso un agguato) non se ne parla nemmeno.
        /// </summary>
        private void Plan()
        {
            W.ideas.Clear();
            // Stanno accompagnando qualcuno: di altre strade non si parla.
            if (Partings.Toward(S) is { Length: > 0 } toward && toward != W.at)
            {
                W.ideas.Add(toward);
                return;
            }
            // Qualcuno li aspetta: si va lì.
            if (Joint.Toward(S) is { Length: > 0 } meeting && meeting != W.at)
            {
                W.ideas.Add(meeting);
                return;
            }
            if (W.goal.Length > 0)
            {
                W.ideas.Add(W.goal);
                return;
            }
            Suggest();
            if (S.brood.tips.Find(id => id != W.at && IsCity(Map.Get(id))) is { } tip) Scouts.Offer(W, tip);
        }

        /// <summary>Le idee di Fosco e di Ottavia, e una voce di strada.</summary>
        private void Suggest()
        {
            var all = Map.Regions.Where(r => IsCity(r) && r.Id != W.at).Select(r => (r, way: Route(W.at, r.Id))).Where(x => x.way.Count > 1)
                .Select(x => (x.r.Id, length: Map.PathLength(x.way), threat: Threat(x.way), old: W.visited.Contains(x.r.Id)))
                .OrderBy(x => x.length).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
            // Le più vicine; di quelle già viste si parla solo se non basta.
            all = all.Where(x => !x.old).Take(Heard).Concat(all.Where(x => x.old)).Take(Heard).ToList();
            // Finché c'è un paesino da conoscere Fosco vuole quello: è piccolo, è vicino, e nessuno gli chiede da dove viene.
            var small = S.villages.Where(v => Villages.Unsettled(v) && v.id != W.at).Select(v => (v.id, way: Route(W.at, v.id))).Where(x => x.way.Count > 1).OrderBy(x => Map.PathLength(x.way)).Select(x => x.id).ToList();
            // Se tra loro va male i voti li vince lei, e a un'idea di Fosco non si darebbe mai retta: allora il paesino lo propone Ottavia.
            var hers = small.Count > 0 && S.bond < 0 && all.Count > 0;
            if (small.Count > 0 && !hers) W.ideas.Add(small[0]);
            if (all.Count == 0) return;
            if (small.Count == 0 || hers) W.ideas.Add(all.OrderBy(x => x.length * Weight(Grade(x.threat)) * (x.old ? 2.5f : 1)).First().Id);
            if (hers) W.ideas.Add(small[0]);
            var rest = all.Where(x => !W.ideas.Contains(x.Id)).ToList();
            if (rest.Count == 0) return;
            if (!hers) W.ideas.Add(rest.OrderBy(x => x.old).ThenBy(x => Grade(x.threat) == Danger.Grade.Impossible).ThenByDescending(x => x.threat).ThenBy(x => x.length).First().Id);
            rest.RemoveAll(x => W.ideas.Contains(x.Id));
            if (IsGoal(Home)) W.ideas.Add(Home);
            else if (Devourer.Heard(S) is { Length: > 0 } hungry && all.Any(x => x.Id == hungry) && !W.ideas.Contains(hungry)) W.ideas.Add(hungry);
            else if (small.Count > 1) W.ideas.Add(small[1]);
            // Dove qualcuno gli deve già un favore si torna volentieri.
            else if (rest.Where(x => Crowns.Unsettled(S, x.Id) && Crowns.Fili(S, x.Id) > 0).OrderByDescending(x => Crowns.Fili(S, x.Id)).ThenBy(x => x.length).FirstOrDefault() is { Id: { } begun }) W.ideas.Add(begun);
            else if (rest.Count > 0) W.ideas.Add(rest[S.dice.Range(0, rest.Count)].Id);
        }

        /// <summary>Si decide che strada prendere. Fosco vuole la più sicura, Ottavia la più corta.</summary>
        private void PlanFork(string fork)
        {
            W.fork = fork;
            var ways = Ways(fork);
            var ideas = ways.Select(way => (id: way[1], length: Map.PathLength(way), grade: Grade(Threat(way, ways)))).ToList();
            W.ideas.Clear();
            W.ideas.Add(ideas.OrderBy(x => x.grade).ThenBy(x => x.length).First().id);
            var hers = ideas.OrderBy(x => x.grade == Danger.Grade.Impossible).ThenBy(x => x.length).First().id;
            // Se sono d'accordo la seconda resta la loro: le altre strade le può suggerire solo il sogno.
            W.ideas.Add(hers);
            W.ideas.AddRange(ideas.Select(x => x.id).Where(id => !W.ideas.Contains(id)).ToList());
        }

        /// <summary>Il prossimo bivio vero sulla strada, se è entro <paramref name="reach"/>; vuoto se non c'è.</summary>
        private string NextFork(float reach)
        {
            float at = 0;
            for (var i = 1; i < W.route.Count - 1 && at <= W.walked + reach; i++)
            {
                at += WorldMap.Distance(Map.Get(W.route[i - 1]), Map.Get(W.route[i]));
                if (at <= W.walked || at > W.walked + reach || W.route[i] == W.decided) continue;
                if (Ways(W.route[i]).Count > 1) return W.route[i];
            }
            return "";
        }

        /// <summary>Sono fermi in viaggio, e si parla di che strada prendere.</summary>
        public bool Deciding => Leg == null && W.fork.Length > 0;
        /// <summary>Il luogo in cui si trovano, o null se dormono lungo la strada.</summary>
        public Region Stop => Walking || Deciding ? AtLast ? Map.Get(W.last) : null : Here;
        /// <summary>Per strada, sono proprio nell'ultimo luogo passato.</summary>
        private bool AtLast => Leg == null && W.route.Contains(W.last) && Math.Abs(Map.PathLength(W.route.Take(W.route.IndexOf(W.last) + 1).ToList()) - W.walked) < 0.01f;

        private string Mine => W.ideas[0];
        private string Hers => W.ideas[W.ideas.Count > 1 ? 1 : 0];

        /// <summary>Chi vuole andarci, per la lista delle mete.</summary>
        public string WhoWants(string id) => id == Mine && id == Hers ? "la vogliono tutti e due" : id == Mine ? "la vuole Fosco" : id == Hers ? "la vuole " + Cast.Name(O) : Deciding ? "non la vuole nessuno" : "se ne parla in giro";

        public static string KindName(Region r) => r.SiteType switch
        {
            "capitale" => "capitale", "citta" => "città", "porto" => "porto", "castello" => "castello", "rovine" => "rovine", "dungeon" => "sotterraneo", "caverna" => "caverna",
            "villaggio" => "villaggio", "accampamento" => "accampamento", "capanna" => "capanna", "locanda" => "locanda di strada", _ => "luogo"
        };

        public Danger.Grade DangerOf(Region r) => Grade(r.Threat);

        /// <summary>Il grado per il gruppo di adesso. Per scegliere una strada serve centinaia di volte: si ricalcola solo se il gruppo cambia.</summary>
        private Danger.Grade Grade(int threat)
        {
            var party = (S.level, S.spells.Count, S.WithNello, S.wounds.Sum(w => w.lost));
            if (party != _gradedFor) _grades.Clear();
            _gradedFor = party;
            if (!_grades.TryGetValue(threat, out var grade)) _grades[threat] = grade = Danger.Of(S, threat);
            return grade;
        }

        private readonly Dictionary<int, Danger.Grade> _grades = new Dictionary<int, Danger.Grade>();
        private (int, int, bool, int) _gradedFor;

        public string About(string id)
        {
            var r = Map.Get(id);
            // Di una meta conta tutta la strada, di un luogo qualsiasi solo lui.
            var grade = Told.Contains(id) ? Grade(WayThreat(id)) : DangerOf(r);
            return $"{KindName(r)} · {Danger.Text(grade)} · {Time(id)}{(Deciding && W.ideas.Contains(id) ? " fino a " + NameOf(W.goal) : "")}";
        }

        // ---------------------------------------------------------------- la notte

        /// <summary>Dormono al chiuso, oppure attorno a un fuoco.</summary>
        public bool Indoors => Stop != null && (Stop.Inhabited || Stop.SiteType == "locanda");

        private Line[] Vision()
        {
            if (Dragged)
                return new[]
                {
                    new Line(Tale, "Fosco sogna di essere trascinato per un piede. Non fa male. È il modo in cui lo tengono che lo preoccupa."), new Line(F, "Mi hai tirato fuori. Quanto mi è costato?")
                };
            if (W.fell)
                return new[]
                {
                    new Line(Tale, "Fosco sogna la strada che ha già fatto due volte. La seconda aveva le gambe nuove."), new Line(F, "Quanti ne hai, di me? Vorrei solo sapere se ce n’è uno di scorta.")
                };
            switch ((W.trips + S.day) % 4)
            {
                case 0:
                    return new[]
                    {
                        new Line(Tale, "Fosco sogna una mappa. È cucita, e l’ago è ancora attaccato al filo."), new Line(F, "Pensavo che il mondo finisse a Gormash. Mi andava bene, un mondo così.")
                    };
                case 1:
                    return new[]
                    {
                        new Line(Tale, "Fosco sogna di camminare. Dopo un po’ si accorge che è la strada a muoversi."), new Line(F, "Almeno le scarpe si consumano meno.")
                    };
                case 2:
                    return new[]
                    {
                        new Line(Tale, "Fosco sogna una fila di porte. Dietro ognuna c’è qualcuno che dice di averlo già visto."), new Line(F, "Io apro e saluto. È questione di educazione.")
                    };
                default:
                    return new[]
                    {
                        new Line(Tale, "Fosco sogna i passi di Ottavia davanti ai suoi. Sono più grandi, e più sicuri."), new Line(F, "Se li seguo tutti arrivo da qualche parte. È questo che mi preoccupa.")
                    };
            }
        }

        /// <summary>Il sogno: se vuoi gli indichi una meta, e poi scegli come convincerlo.</summary>
        public List<Line> Night()
        {
            var end = new[] { new Line(M, "Adesso svegliati, tesoro. La strada non si cammina da sola. Non sempre.") };
            if (W.fell && W.ideas.Count == 1)
                return Dialogues.Chain(S, Vision(), new[]
                {
                    new Line(M, "Eccoti, piccolo mio. Sei tornato in un pezzo solo. Più o meno."), new Line(F, $"Tra poco si riparte. {NameOf(Mine)}, come prima. Ottavia dice che la meta non si cambia per così poco."),
                    new Line(F, "Così poco ero io.")
                }, end);
            var goals = new List<Choice>
            {
                new Choice
                {
                    Text = "«Vai dove ti portano i piedi, caro.»", Kind = "Lascialo scegliere", Devotion = 1,
                    Then = new[] { new Line(F, Deciding ? $"Allora per {NameOf(Mine)}. I miei piedi hanno paura quanto me, vanno d’accordo." : $"Allora {NameOf(Mine)}. Sembra un posto in cui non succede niente."), new Line(M, "Che bel programma. Mi annoierò con te.") }
                }
            };
            foreach (var id in Others)
                goals.Add(new Choice
                {
                    Text = Deciding ? $"«Passa per {NameOf(id)}, caro.»" : $"«{NameOf(id)}. È lì che voglio vederti andare.»", Kind = "Suggerisci",
                    Then = new[] { new Line(F, $"{NameOf(id)}? E perché proprio lì?") }
                });
            var asked = new[]
            {
                new Line(M, "Eccoti, piccolo mio. Hai fatto tanta strada, e nemmeno un passo lontano da me."),
                new Line(F, Question, goals.ToArray())
            };
            if (S.picks.Count == 0 || S.picks[0] == 0) return Dialogues.Chain(S, Vision(), asked, end);
            var way = new[]
            {
                new Line(M, "Che domanda educata.",
                    new Choice
                    {
                        Text = "«Perché te lo chiedo io, e te lo chiedo per favore.»", Kind = "Con dolcezza",
                        Then = new[] { new Line(F, "Per favore. Non me l’aspettavo."), new Line(F, "Ci penso su. Dormendo, visto che ci siamo.") }
                    },
                    new Choice
                    {
                        Text = "«Perché altrimenti ti disfo un dito alla volta.»", Kind = "Spaventa", Cost = 1, Devotion = -2, Note = "Lo hai minacciato per scegliere la strada",
                        Then = new[] { new Line(Tale, "Fosco si conta le dita. Poi se le conta di nuovo, più piano."), new Line(F, "È un bel posto. L’ho sempre detto.") }
                    },
                    new Choice
                    {
                        Text = "«Perché lì qualcuno sa come ti chiamavi prima.»", Kind = "Menti", Cost = 2, Note = "Gli hai mentito sul suo passato per scegliere la strada",
                        Then = new[] { new Line(F, "Prima di cosa?"), new Line(Tale, "Non lo sa nessuno, laggiù. Ma adesso lui ci vuole andare.") }
                    })
            };
            return Dialogues.Chain(S, Vision(), asked, way, end);
        }

        /// <summary>Le mete che gli si possono suggerire: tutte tranne la sua.</summary>
        private List<string> Others => W.ideas.Skip(1).Where(id => id != Mine).ToList();

        private string Question =>
            Deciding
                ? Hers == Mine ? $"Presto la strada si divide. Diciamo tutti e due di passare per {NameOf(Mine)}. Mi insospettisce."
                : $"Presto la strada si divide. Io passerei per {NameOf(Mine)}, che si muore meno. Ottavia per {NameOf(Hers)}, che si arriva prima."
                : Hers == Mine ? $"Presto si parte. Diciamo tutti e due {NameOf(Mine)}. Mi insospettisce." : $"Presto si vota. Io dico {NameOf(Mine)}. Ottavia dice {NameOf(Hers)}.";

        /// <summary>Finisce la notte: da chiamare prima di cambiare tappa, finché le scelte del sogno ci sono ancora.</summary>
        /// <returns>La tappa che comincia: al bivio si vota subito, in città hanno ancora la giornata.</returns>
        public string EndNight()
        {
            var goal = S.picks.Count > 0 ? S.picks[0] : 0;
            W.push = goal > 0 && goal <= Others.Count ? Others[goal - 1] : "";
            W.how = W.push.Length == 0 || S.picks.Count < 2 ? "" : new[] { Dreams.Gentle, Dreams.Fear, Dreams.Lie }[S.picks[1]];
            W.fell = false;
            Rest.WakeUp(S);
            return Deciding ? Steps.VotoMondo : Steps.Mondo;
        }

        /// <summary>Si comincia a votare. In città, prima, si guarda se a qualcuno manca qualcosa: se è almeno la metà si vota se restare.</summary>
        private string Vote()
        {
            W.stay = !Deciding && InTown && Warden.Stiff(S) || !Deciding && InTown && !S.life.stayed && Party.Count(Misses) * 2 >= Party.Count;
            return Steps.VotoMondo;
        }

        /// <summary>L'ultimo agguato l'hanno perso, ma la patrona ha pagato: Fosco è lo stesso di prima, con un segno in più.</summary>
        private bool Dragged => W.fell && Plea.Spared(S, Ambush.Lost);

        // ---------------------------------------------------------------- la vita in città

        /// <summary>Chi c'è nel gruppo.</summary>
        private List<string> Party => S.WithNello ? new List<string> { F, O, Cast.Nello } : new List<string> { F, O };
        /// <summary>Sono in una città, e ci vivono: fanno il loro giro, dormono, e decidono la mattina.</summary>
        public bool InTown => S.InWorld && !Walking && !Deciding && !Ordered && InCity(Here) && Here.CanRestHere;
        /// <summary>Hanno finito il giro e ci hanno dormito su: è ora di decidere.</summary>
        private bool Ready => !Sleepy && !S.life.extra && Routine.Toured(S.life, Party);

        private bool Misses(string who) => Routine.Misses(S, who, S.day).Count > 0;
        /// <summary>Chi vota per restare. Fosco no, se nel sogno l'hai convinto a partire.</summary>
        private bool Stays(string who) => Misses(who) && !(who == F && Convinced);

        /// <summary>Com'è finito il voto se restare: decide la maggioranza, e se sono pari se la vedono tra loro.</summary>
        private bool Staying
        {
            get
            {
                var yes = Party.Count(Stays) * 2;
                return yes == Party.Count ? FoscoWins == Stays(F) : yes > Party.Count;
            }
        }

        /// <summary>Il tempo passa in città: finiscono quello che facevano, e se la giornata è libera decidono il giro.</summary>
        private void Live()
        {
            var life = S.life;
            if (life.town != W.at) Routine.Arrive(life, W.at);
            foreach (var x in Routine.Advance(S, life, Clock.Now(S)))
            {
                var told = Routine.Settle(S, x);
                News.AddRange(told);
                S.notes.AddRange(told.Where(_ => !Habits.Find(x.habit).Gamble));
            }
            var bought = Routine.Shopping(S, life, Clock.Now(S));
            News.AddRange(bought);
            S.notes.AddRange(bought);
            if (Ready || life.plannedOn == S.day || S.Hour < BedTo) return;
            // Un altro giorno in giro, e un'altra notte: poi si decide.
            W.slept = false;
            Routine.Plan(S, life, Party, Clock.Now(S));
        }

        // ---------------------------------------------------------------- il voto

        /// <summary>Come nel primo sogno: con dolcezza solo se si fida di te, paura e bugie funzionano sempre.</summary>
        private bool Convinced => W.push.Length > 0 && (W.how != Dreams.Gentle || S.devotion >= 1);

        public string FoscoVote => Convinced ? W.push : Mine;
        public string OttaviaVote => Hers;
        /// <summary>Come l'hai convinto stanotte; vuoto se vota di testa sua.</summary>
        private string Pushed => Convinced ? W.how : "";
        /// <summary>Se votano diverso, la spunta Fosco? Lo decidono loro (vedi <see cref="Votes"/>).</summary>
        public bool FoscoWins => Votes.FoscoWins(S, Pushed, W.yielded);

        public List<Line> Morning()
        {
            if (W.stay && Warden.Stiff(S)) return Warden.Morning(S);
            string his = NameOf(FoscoVote), hers = NameOf(OttaviaVote);
            if (W.stay) return StayTalk();
            var moment = Clock.Moment(S.Hour);
            if (W.ideas.Count == 1 && !W.fell)
                return new List<Line>
                {
                    new Line(Tale, $"{moment} Ottavia paga l’oste, conta il resto e lo riconta."), new Line(O, $"{hers} è ancora di là. Qui abbiamo visto quello che c’era da vedere."),
                    new Line(F, "Abbiamo visto una locanda e un mercato."), new Line(O, "Appunto.")
                };
            if (W.ideas.Count == 1 && Dragged)
                return new List<Line>
                {
                    new Line(Tale, $"{moment} Ottavia ha già lo zaino in spalla."), new Line(O, $"{hers}. La meta è la stessa. Tu un po’ meno."),
                    new Line(F, "Me lo sono guadagnato in un agguato. Credo che si dica così.")
                };
            if (W.ideas.Count == 1)
                return new List<Line>
                {
                    new Line(Tale, $"{moment} Ottavia ha già lo zaino in spalla."), new Line(O, $"{hers}. La meta è la stessa, sono le tue gambe che sono nuove."),
                    new Line(F, "Quelle di prima mi stavano meglio.")
                };
            if (Deciding) return ForkTalk(his, hers);
            var talk = new List<Line>
            {
                new Line(Tale, Indoors ? $"{moment} la zuppa è la stessa di ieri, con meno speranze." : $"{moment} il fuoco è spento e Ottavia ha già lo zaino in spalla."),
                new Line(O, $"Voto {hers}. {(DangerOf(Map.Get(OttaviaVote)) >= Danger.Grade.Hard ? "Lì c’è bisogno di una spada." : "Non ci siamo ancora stati, e tanto basta.")}")
            };
            if (W.how == Dreams.Fear) talk.Add(new Line(F, $"{his}. Subito, se non vi dispiace. Finché ho tutte le dita."));
            else if (W.how == Dreams.Lie) talk.Add(new Line(F, $"{his}. Devo chiedere una cosa a qualcuno. Non so a chi, e nemmeno cosa."));
            else if (W.push.Length > 0 && !Convinced) talk.Add(new Line(F, $"Stanotte qualcuno mi ha chiesto per favore di andare da un’altra parte. Quindi {his}."));
            else if (W.push.Length > 0) talk.Add(new Line(F, $"{his}. Me l’hanno chiesto per favore."));
            else talk.Add(new Line(F, $"{his}. Ho sentito che lì non succede mai niente."));

            if (S.WithNello) talk.Add(new Line(Cast.Nello, "Io vengo dove andate voi. Il mio dio non ha preferenze, che io sappia."));
            if (FoscoVote == OttaviaVote) return Dialogues.Chain(S, talk.ToArray(), new[] { new Line(Tale, S.WithNello ? $"Sono tutti d’accordo: {his}." : $"Due voti su due: {his}.") });
            return Dialogues.Chain(S, talk.ToArray(), Votes.Settle(S, his, hers, Pushed, W.yielded));
        }

        private List<Line> ForkTalk(string his, string hers)
        {
            var talk = new List<Line>
            {
                new Line(Tale, $"La strada per {NameOf(W.goal)} si divide. Ottavia disegna {(W.ideas.Count > 2 ? "le strade" : "le due strade")} nella polvere con la punta della spada."),
                new Line(O, OttaviaVote == Mine ? $"Per {hers}. È la più corta e anche la meno brutta. Non capita mai." : $"Per {hers}. {Trip(OttaviaVote)}. Il resto è paura.")
            };
            if (W.how == Dreams.Fear) talk.Add(new Line(F, $"Per {his}. Subito, se non vi dispiace. Finché ho tutte le dita."));
            else if (W.how == Dreams.Lie) talk.Add(new Line(F, $"Per {his}. Devo chiedere una cosa a qualcuno. Non so a chi, e nemmeno cosa."));
            else if (W.push.Length > 0 && !Convinced) talk.Add(new Line(F, $"Stanotte qualcuno mi ha chiesto per favore di passare da un’altra parte. Quindi per {his}."));
            else if (W.push.Length > 0) talk.Add(new Line(F, $"Per {his}. Me l’hanno chiesto per favore."));
            else talk.Add(new Line(F, $"Per {his}. {(FoscoVote == OttaviaVote ? "Se lo dice anche lei, comincio ad avere paura." : Trip(FoscoVote) + ", ma ci si arriva vivi.")}"));
            if (FoscoVote == OttaviaVote) return Dialogues.Chain(S, talk.ToArray(), new[] { new Line(Tale, $"Sono d’accordo: si passa per {his}.") });
            return Dialogues.Chain(S, talk.ToArray(), Votes.Settle(S, "si passa per " + his, "si passa per " + hers, Pushed, W.yielded));
        }

        private string Trip(string id) => char.ToUpper(Time(id)[0]) + Time(id).Substring(1) + " di strada";

        /// <summary>A qualcuno manca qualcosa che non fa da troppo, e vuole restare un giorno intero.</summary>
        private List<Line> StayTalk()
        {
            var talk = new List<Line> { new Line(Tale, "La mattina la zuppa è la stessa della sera, con meno speranze.") };
            foreach (var who in Party.OrderBy(who => !Stays(who)))
            {
                if (who == F && Convinced)
                {
                    talk.Add(new Line(F, W.how == Dreams.Fear ? $"{NameOf(FoscoVote)}. Subito, se non vi dispiace. Finché ho tutte le dita." : $"Io dico {NameOf(FoscoVote)}. Non so perché, ma lo dico con convinzione."));
                    continue;
                }
                if (!Misses(who))
                {
                    talk.Add(new Line(who, who == F ? "Io ho fatto tutto quello che dovevo. Mi sembra strano anche dirlo." : who == O ? "Io ho finito quello che dovevo fare. Per me si va." : "A me non manca niente. Cioè, mi manca tutto, ma non qui."));
                    continue;
                }
                var first = Routine.Misses(S, who, S.day)[0];
                var habit = char.ToLower(first.Name[0]) + first.Name.Substring(1);
                var days = Habits.Of(S, who, S.day).Since(first.Id, S.day);
                talk.Add(new Line(who, who == F ? $"Restiamo un giorno? Sono {days} giorni che vorrei {habit}. E non mi insegue nessuno, oggi."
                    : who == O ? $"Voto per restare un giorno intero. Sono {days} giorni che dico: {habit}. E poi si cammina."
                    : $"Io resterei. {char.ToUpper(habit[0]) + habit.Substring(1)}: non succede da {days} giorni, e il mio dio dice di avere pazienza. Lui."));
            }
            string stay = $"restano a {NameOf(W.at)}", go = NameOf(Chosen);
            if (Party.Count(Stays) * 2 == Party.Count)
                return Dialogues.Chain(S, talk.ToArray(), Votes.Settle(S, Stays(F) ? stay : go, Stays(F) ? go : stay, Pushed, W.yielded));
            talk.Add(new Line(Tale, Staying ? $"Per oggi {stay}." : $"Si parte: {go}."));
            return Dialogues.Chain(S, talk.ToArray());
        }

        /// <summary>Dove si va, se si parte.</summary>
        private string Chosen => FoscoWins || FoscoVote == OttaviaVote ? FoscoVote : OttaviaVote;

        /// <summary>Il voto è chiuso: partono, o restano un altro giorno. Da chiamare prima di cambiare tappa: rende quella che comincia.</summary>
        public string Depart()
        {
            if (Warden.Stiff(S))
            {
                // Se la patrona l'ha scosso la giornata va avanti come le altre; se no ci pensa Ottavia, e intanto si è fatta sera.
                var lost = W.stay && !Warden.Moved(S);
                Warden.Loosen(S);
                if (W.stay)
                {
                    W.stay = false;
                    if (lost) (W.stayedOn, W.slept, S.life.extra) = (S.day, false, true);
                    return Steps.Mondo;
                }
            }
            var tied = W.stay && Party.Count(Stays) * 2 == Party.Count;
            var wins = FoscoWins;
            if (W.stay && Staying)
            {
                if (tied) W.yielded = wins ? Math.Min(-1, W.yielded - 1) : Math.Max(1, W.yielded + 1);
                W.stay = false;
                W.push = W.how = "";
                W.stayedOn = S.day;
                W.slept = false;
                S.life.extra = S.life.stayed = true;
                return Steps.Mondo;
            }
            var chosen = Chosen;
            W.stay = W.fell = false;
            // Chi l'ha avuta vinta, la prossima volta cede un po' prima.
            if (tied || FoscoVote != OttaviaVote) W.yielded = wins ? Math.Min(-1, W.yielded - 1) : Math.Max(1, W.yielded + 1);
            if (Deciding)
            {
                // Fino al bivio la strada è quella; da lì si cambia.
                var way = Way(chosen);
                W.route = W.route.Take(W.route.IndexOf(W.fork)).Concat(way).ToList();
                (W.decided, W.fork) = (W.fork, "");
            }
            else
            {
                // Se si erano solo fermati in una città lungo la strada, la strada è ancora quella.
                if (W.route.Count < 2 || W.route[0] != W.at || W.route[W.route.Count - 1] != chosen) W.route = Way(chosen);
                W.goal = W.target = chosen;
                W.last = W.at;
                W.decided = "";
                W.walked = 0;
            }
            W.ideas.Clear();
            W.push = W.how = "";
            Lurk();
            return Steps.Cammino;
        }

        /// <summary>
        /// Chi li aspetta nel prossimo pezzo di strada, se c'è qualcuno: dipende dai luoghi che attraversano. Il primo agguato c'è sempre, e si va piano:
        /// devono ancora imparare la strada.
        /// </summary>
        private void Lurk()
        {
            float at = 0, length = Map.PathLength(W.route);
            W.rollAt = Math.Min(length, W.walked + Stretched);
            W.threat = 0;
            for (var i = 1; i < W.route.Count; i++)
            {
                var from = at;
                at += WorldMap.Distance(Map.Get(W.route[i - 1]), Map.Get(W.route[i]));
                if (at >= W.walked && from < W.rollAt) W.threat = Math.Max(W.threat, Map.Get(W.route[i]).Threat);
            }
            var first = W.ambushes == 0;
            if (first) W.threat = Math.Min(15, W.threat);
            var chance = first ? 1 : Math.Min(0.75, 0.2 + W.threat / 100.0) * (Guided ? Classes.GuidedDanger : 1);
            W.ambushAt = S.dice.NextDouble() < chance ? W.walked + (W.rollAt - W.walked) * (0.35f + 0.3f * (float)S.dice.NextDouble()) : -1;
        }

        // ---------------------------------------------------------------- la strada

        public bool Walking => Leg != null || W.target.Length > 0 && !Deciding;
        /// <summary>Dove vanno, per le scritte.</summary>
        public string Title => Leg != null ? Leg.Title : W.limping ? "Feriti, verso " + NameOf(W.target) : "Verso " + NameOf(W.target);
        public List<string> Path() => Leg != null ? Map.Path(Leg.A, Leg.B) : W.target.Length > 0 ? W.route : AtSite ? Map.Path(W.siteFrom, W.siteTo) : new List<string> { W.at.Length > 0 ? W.at : Home };

        /// <summary>Sono sul posto di una missione, fuori dai luoghi della mappa.</summary>
        private bool AtSite => W.siteFrom.Length > 0 && !Away.OnMap(S.step);

        /// <summary>Dove sono adesso: posizione sulla mappa e ultima tappa superata della strada.</summary>
        /// <param name="behind">Quanto più indietro sulla strada: lì cammina chi viene con loro (vedi <see cref="Joint"/>).</param>
        public (float x, float y, int stop) Position(float behind = 0)
        {
            var path = Path();
            var at = Leg == null ? W.target.Length == 0 && AtSite ? W.site * Map.PathLength(path) : W.walked : Leg.From * Map.PathLength(path) + (Leg.To < Leg.From ? -W.walked : W.walked);
            return Along(Map, path, Math.Max(0, at - behind));
        }

        /// <summary>Il pezzo di strada di questo viaggio, per inquadrarlo.</summary>
        public List<(float x, float y)> Stretch()
        {
            var path = Path();
            var length = Map.PathLength(path);
            float from = Leg?.From ?? 0, to = Leg?.To ?? 1;
            return Enumerable.Range(0, 11).Select(i => Along(Map, path, length * (from + (to - from) * i / 10))).Select(p => (p.x, p.y)).ToList();
        }

        /// <summary>Un punto lungo una strada, a <paramref name="left"/> unità dall'inizio, e l'ultimo luogo superato.</summary>
        public static (float x, float y, int stop) Along(WorldMap map, IReadOnlyList<string> path, float left)
        {
            for (var i = 1; i < path.Count; i++)
            {
                Region a = map.Get(path[i - 1]), b = map.Get(path[i]);
                var l = WorldMap.Distance(a, b);
                if (left < l) return (a.X + (b.X - a.X) * left / l, a.Y + (b.Y - a.Y) * left / l, i - 1);
                left -= l;
            }
            var end = map.Get(path[path.Count - 1]);
            return (end.X, end.Y, path.Count - 1);
        }

        /// <summary>
        /// Camminano per un po', di giorno e di notte. Rende la tappa che comincia (<see cref="Steps.Agguato"/>, <see cref="Steps.Mondo"/>, un riposo, un
        /// voto), o null se sono ancora in strada.
        /// </summary>
        public string Walk(float seconds)
        {
            if (!Walking) return Steps.Mondo;
            SeekRefuge();
            if (Leg != null) return WalkStory(seconds);
            if (Hunt.Strike(S, Map)) return Steps.Cacciatori;
            if (W.limping) return Limp(seconds);
            var before = W.walked;
            var length = Map.PathLength(W.route);
            W.walked = Math.Min(length, W.walked + seconds * Pace);
            // Ridotti male evitano chiunque: l'agguato non parte.
            if (W.ambushAt >= 0 && W.walked >= W.ambushAt && !Rest.CanFight(S)) W.ambushAt = -1;
            var ambushed = W.ambushAt >= 0 && W.walked >= W.ambushAt;
            if (ambushed) W.walked = W.ambushAt;
            var halt = HaltAfter(W.route, before, W.walked);
            if (halt >= 0) (W.walked, ambushed) = (halt, false);
            var stop = Pass();
            var hour = S.Hour;
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            if (stop != null) return Reach(stop);
            if (halt >= 0) return Rest.Stop(S, Steps.Cammino);
            if (ambushed) return Steps.Agguato;
            if (W.walked < length)
            {
                if (W.walked >= W.rollAt) Lurk();
                return Bolas.Comes(S, hour) ? Steps.Gufo : null;
            }
            W.goal = "";
            Enter(W.target);
            return Steps.Mondo;
        }

        /// <summary>
        /// Il primo punto di riposo in questo pezzo di strada, se ne hanno bisogno: a che distanza dalla partenza è, o meno di uno. Lì si fa solo un
        /// riposo breve: per dormire serve un luogo vero.
        /// </summary>
        private float HaltAfter(IReadOnlyList<string> route, float from, float to)
        {
            if (!Rest.Needed(S) || Rest.LongIsNext(S)) return -1;
            float at = 0;
            for (var i = 1; i < route.Count && at <= to; i++)
            {
                var length = WorldMap.Distance(Map.Get(route[i - 1]), Map.Get(route[i]));
                foreach (var h in Map.Halts(route[i - 1], route[i]))
                {
                    var here = at + h.At * length;
                    // Appena ripartiti sono ancora sul posto. Il soffio vale ai due estremi, così a passi piccoli non lo saltano.
                    if (here > from + 0.001f && here <= to + 0.001f) return here;
                }
                at += length;
            }
            return -1;
        }

        /// <summary>Entrano in una città: la meta, o una lungo la strada. In questo caso la meta e il resto della strada non cambiano.</summary>
        private void Enter(string city)
        {
            var rest = W.goal.Length > 0 ? W.route.Skip(W.route.IndexOf(city)).ToList() : new List<string>();
            W.at = W.last = city;
            W.siteFrom = W.siteTo = "";
            W.target = W.decided = "";
            W.route = rest;
            W.walked = 0;
            W.ambushAt = -1;
            W.trips++;
            W.jobs = 0;
            Settle();
            Bolas.Arrive(S);
            Plan();
        }

        // ---------------------------------------------------------------- dopo un agguato perso

        /// <summary>Dopo un agguato perso la strada diventa quella fino al luogo più vicino, avanti o indietro.</summary>
        private void SeekRefuge()
        {
            // Una strada di due luoghi che finisce dove vanno è già quella giusta: ci stanno andando.
            if (!W.limping || W.decided == Refuge) return;
            W.decided = Refuge;
            var i = 1;
            float at = 0, length = WorldMap.Distance(Map.Get(W.route[0]), Map.Get(W.route[1]));
            while (i < W.route.Count - 1 && at + length < W.walked)
            {
                at += length;
                i++;
                length = WorldMap.Distance(Map.Get(W.route[i - 1]), Map.Get(W.route[i]));
            }
            var gone = W.walked - at;
            string behind = W.route[i - 1], ahead = W.route[i];
            var back = gone <= length - gone;
            W.route = back ? new List<string> { ahead, behind } : new List<string> { behind, ahead };
            W.walked = back ? length - gone : gone;
            W.target = back ? behind : ahead;
        }

        /// <summary>Non è un luogo: segna in <see cref="WorldState.decided"/> che la strada è già stata cambiata.</summary>
        private const string Refuge = "rifugio";

        /// <summary>Camminano feriti. Non li assale nessuno, e quando arrivano si fermano lì; la meta resta quella.</summary>
        private string Limp(float seconds)
        {
            var before = W.walked;
            var length = Map.PathLength(W.route);
            W.walked = Math.Min(length, W.walked + seconds * Pace);
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            if (W.walked < length) return null;
            W.limping = false;
            W.fell = true;
            W.last = W.target;
            Visit(W.target);
            var refuge = W.target;
            W.route = Map.Path(refuge, W.goal);
            if (refuge == W.goal) W.goal = "";
            if (W.goal.Length == 0 || IsStop(Map.Get(refuge)))
            {
                Enter(refuge);
                return Steps.Mondo;
            }
            W.at = refuge;
            W.target = W.decided = "";
            W.route.Clear();
            W.walked = 0;
            Settle();
            W.ideas.Clear();
            W.ideas.Add(W.goal);
            return Steps.Mondo;
        }

        /// <summary>Segna i luoghi passati. Rende il primo in cui si fermano, o null: una città, un posto per riposare se ne hanno bisogno, un bivio.</summary>
        private string Pass()
        {
            float at = 0;
            var from = W.route.IndexOf(W.last);
            for (var i = 1; i < W.route.Count; i++)
            {
                at += WorldMap.Distance(Map.Get(W.route[i - 1]), Map.Get(W.route[i]));
                if (at > W.walked + 0.001f) break;
                if (i <= from) continue;
                W.last = W.route[i];
                Visit(W.last);
                if (i == W.route.Count - 1) break;
                var here = Map.Get(W.last);
                // Chi ha un ordine non si ferma a guardare le botteghe, e non discute della strada. Se andava altrove, torna indietro da qui.
                var stops = Marching ? false : Ordered || IsStop(here) || IsFork(W.last);
                if (!stops && !(Rest.Needed(S) && here.CanRestHere)) continue;
                W.walked = at;
                return W.last;
            }
            return null;
        }

        private bool IsFork(string id) => id != W.decided && Ways(id).Count > 1;

        /// <summary>Si fermano in un luogo lungo la strada.</summary>
        private string Reach(string id)
        {
            var here = Map.Get(id);
            if (Ordered && !Marching)
            {
                W.goal = "";
                if (id == W.order)
                {
                    Enter(id);
                    return Steps.Mondo;
                }
                W.at = id;
                March();
                return Pause(here);
            }
            if (!Marching && IsStop(here))
            {
                Enter(id);
                return Steps.Mondo;
            }
            if (!Marching && IsFork(id)) PlanFork(id);
            return Pause(here);
        }

        /// <summary>Riposano, se serve e se si può; poi votano al bivio o riprendono la strada.</summary>
        private string Pause(Region here)
        {
            var next = Deciding ? Steps.VotoMondo : Steps.Cammino;
            if (!Rest.Needed(S) || here == null || !here.CanRestHere) return next;
            // Con un ordine passano anche dalle città senza fermarsi, ma se sono feriti ci dormono.
            if (InCity(here)) return Rest.InTown(S, next, Deciding ? Steps.SognoMondo : Steps.SognoRiposo);
            if (Rest.LongIsNext(S) && !Deciding && !Marching)
            {
                var ahead = NextFork(ForkAhead * UnitsPerHour);
                if (ahead.Length > 0) PlanFork(ahead);
                if (Deciding) next = Steps.VotoMondo;
            }
            return Rest.Stop(S, next, Deciding ? Steps.SognoMondo : Steps.SognoRiposo);
        }

        /// <summary>Un riposo breve è finito. Rende la tappa che comincia.</summary>
        /// <param name="waited">Le ore già passate mentre si riposavano.</param>
        public string Rested(float waited = 0)
        {
            Rest.Short(S, waited);
            // Si erano fermati andando a un lavoro, o tornando: la strada è quella.
            if (S.afterRest == Steps.VersoLavoro || S.afterRest == Steps.DalLavoro) return S.afterRest;
            return Walking || Deciding ? Pause(Stop) : RestHere() ?? Steps.Mondo;
        }

        // ---------------------------------------------------------------- un ordine

        /// <summary>Hanno l'ordine di prendere un paesino; e ci stanno già andando.</summary>
        private bool Ordered => W.order.Length > 0;
        /// <summary>Sono ad Altamura, e aspettano che l'esercito e gli altri siano lì.</summary>
        private bool Besieging => Ordered && !Walking && W.at == W.order && W.order == Scouts.Altamura;
        private bool Marching => Ordered && W.goal == W.order;

        /// <summary>La storia con gli eroi è finita, in un modo o nell'altro. Rende la tappa che comincia; da chiamare prima di cambiarla.</summary>
        public string Hunted()
        {
            Hunt.Settle(S);
            return W.target.Length > 0 ? Steps.Cammino : Steps.Mondo;
        }

        /// <summary>Il paesino in rivolta ha sentito Fosco. Rende la tappa che comincia; da chiamare prima di cambiarla.</summary>
        public string Parleyed()
        {
            Upkeep.Settle(S);
            return Steps.Mondo;
        }

        /// <summary>Partono per il paesino da prendere, senza votare e per la strada più conveniente.</summary>
        private string March()
        {
            var land = Route(W.at, W.order);
            W.route = land.Count > 1 ? land : Map.Path(W.at, W.order);
            W.goal = W.target = W.order;
            W.last = W.at;
            W.decided = W.fork = W.push = W.how = "";
            W.ideas.Clear();
            W.stay = W.fell = false;
            W.walked = 0;
            Lurk();
            return Steps.Cammino;
        }

        // ---------------------------------------------------------------- fermi in un luogo

        /// <summary>Cosa si è appena saputo di loro in città, da mostrare; vuoto se niente.</summary>
        public readonly List<string> News = new List<string>();

        /// <summary>Cosa stanno facendo mentre sono fermi, in una riga.</summary>
        public string Doing =>
            Dragged && Clock.Now(S) < W.since + BoardAfter ? "Sono arrivati appoggiati uno all’altro. Fosco ha qualcosa di nuovo addosso, e nessuno vuole essere il primo a dirglielo."
            : Joint.Doing(S) is { } waiting && S.Hour >= PeopleFrom && S.Hour < VotesTo ? waiting
            : W.fell && Clock.Now(S) < W.since + BoardAfter ? $"Sono arrivati zoppicando. Fosco ha le gambe nuove, {Cast.Name(O)} non ha fatto domande."
            : Besieging ? "Sono ad Altamura, e aspettano. Fosco guarda le mura, e cerca di non sembrare uno che guarda le mura."
            : InTown && S.life.town == W.at && S.Hour >= BedTo && S.Hour < BedFrom && !Ready ? string.Join(" ", Party.Select(who => $"{Cast.Name(who)} {Routine.Doing(S.life, who, Clock.Now(S))}."))
            : S.Hour < PeopleFrom || S.Hour >= VotesTo ? $"È notte. Stanno in locanda, svegli: {Cast.Name(O)} lucida la spada, Fosco la guarda lucidare."
            : Rest.Needed(S) && Sleepy ? "Si fasciano, e fanno il meno possibile. Stasera si dorme."
            : Offers ? Market.Open(S) ? "Girano il mercato. Più tardi guarderanno i fogli in bacheca." : "Le botteghe sono chiuse. Aspettano che apra il mercato."
            : StayLeft > 0 ? Market.Open(S) ? "Girano il paese, ognuno per i fatti suoi. Poi si riparte." : "Cenano senza fretta. Domani si riparte."
            : "Si preparano a ripartire.";

        /// <summary>Quanti lavori prendono al massimo qui: in un paesino o in una città da conquistare, finché non hanno abbastanza fili.</summary>
        private int JobsHere => Villages.Unsettled(Villages.Here(S)) ? Villages.Jobs : Crowns.Unsettled(S, W.at) ? Crowns.Jobs : Quests.Enough(Here);

        /// <summary>Le ore che devono ancora passare qui prima di poter ripartire: in città almeno fino a domattina, altrove un giorno intero.</summary>
        public float StayLeft => InTown ? Ready ? 0 : (24 + TownDay.MorningHour - S.Hour) % 24 : Deciding || Ordered || !(InCity(Here) || Villages.Here(S) is { taken: false }) ? 0 : Math.Max(0, W.since + CityStay - Clock.Now(S));

        /// <summary>In città devono ancora dormire: finché non l'hanno fatto non ripartono, e da feriti non prendono lavori.</summary>
        private bool Sleepy => InCity(Here) && Here.CanRestHere && (!W.slept || Rest.Needed(S));

        /// <summary>Riposano nel luogo in cui sono fermi: in città la notte, nei luoghi di passaggio appena arrivano, se sono feriti. Null se non tocca ancora.</summary>
        private string RestHere()
        {
            if (Here == null || !Here.CanRestHere) return null;
            // Chi domani è ancora in giro non ha niente da decidere stanotte: sogna e basta.
            var free = InTown && (!Routine.Toured(S.life, Party) || Joint.Waiting(S));
            var dream = free && !W.fell ? Steps.SognoRiposo : !free && Offers ? Steps.SognoFogli : !Ordered && W.ideas.Count > 1 || W.fell ? Steps.SognoMondo : Steps.SognoRiposo;
            if (!InCity(Here)) return Rest.Needed(S) ? Rest.Stop(S, Steps.Mondo, dream) : null;
            // Chi ha un ordine non aspetta la sera: dorme solo se è ferito, e subito.
            if (Ordered && !(Besieging && !Siege.Gathered(S)) ? !Rest.Needed(S) : !Sleepy || S.Hour >= BedTo && S.Hour < BedFrom) return null;
            W.slept = true;
            S.life.extra = false;
            return Rest.InTown(S, Steps.Mondo, dream);
        }

        /// <summary>
        /// Passano delle ore mentre sono fermi in un luogo, e fanno da soli: riposano, girano il mercato, guardano la bacheca, e quando hanno
        /// finito votano per ripartire. Rende la tappa che comincia, o null se per ora restano lì.
        /// </summary>
        public string Stay(float hours)
        {
            if (Deciding) return Steps.VotoMondo;
            if (Villages.Here(S) is { seen: false }) return Steps.Paesino;
            if (Hunt.Strike(S, Map)) return Steps.Cacciatori;
            if (Upkeep.Arrived(S)) return Steps.Rivolta;
            // Nessun lavoro in corso: chi era qui in prestito è già tornato alla gilda.
            Partings.Back(S);
            if (S.hiring.Length > 0) return Steps.Gilda;
            var people = S.Hour >= PeopleFrom && S.Hour < PeopleTo;
            if (InTown && people && Joint.Letter(S)) return Steps.Alleati;
            if (InTown) Live();
            // Gli addii si dicono di sera, dove c'è una gilda: prima di dormire, e con calma.
            if (InTown && S.Hour >= SupperFrom && IsCity(Here) && Partings.Tonight(S)) return Steps.Addio;
            var rest = RestHere();
            if (rest != null) return rest;
            if (Besieging)
            {
                if (Siege.Gathered(S)) return Steps.VigiliaAltamura;
                Clock.Pass(S, hours);
                return null;
            }
            // Un paesino già preso non si assale due volte: l'ordine era calmarlo, e ci hanno pensato da soli.
            if (Ordered && Villages.Ordered(S) is { taken: true } calm && !Upkeep.Rising(S, calm.id)) W.order = "";
            if (Ordered) return W.at != W.order ? March() : Crowns.Is(W.order) ? Steps.VigiliaCitta : Steps.Vigilia;
            Clock.Pass(S, hours);
            if (InTown)
            {
                Live();
                if (!Ready || S.Hour < PeopleFrom) return null;
                if (Joint.Waiting(S))
                {
                    if (Joint.Ready(S, people) is { } together) return together;
                    // Un altro giorno in giro, e un'altra notte: chi deve arrivare è per strada.
                    W.slept = false;
                    S.life.extra = true;
                    return null;
                }
                if (Warden.Stiff(S)) return S.Hour < VotesTo ? Vote() : null;
                return !Offers ? S.Hour < VotesTo ? Vote() : null : S.Hour < PeopleTo ? Steps.Bacheca : null;
            }
            if (Here != null && Here.Inhabited && Clock.Now(S) > W.since + 1) News.AddRange(Market.Visit(S));
            var hurt = Sleepy && Rest.Needed(S);
            if (Offers && !hurt)
            {
                if (Clock.Now(S) < W.boardFrom || S.Hour < PeopleFrom || S.Hour >= PeopleTo) return null;
                W.boardFrom = Clock.Now(S) + BoardAfter;
                return Steps.Bacheca;
            }
            return Sleepy || StayLeft > 0 || S.Hour < PeopleFrom || S.Hour >= VotesTo ? null : Vote();
        }

        /// <summary>Come <see cref="HaltAfter"/>, sulla strada di un lavoro, che si può fare anche al contrario.</summary>
        private float HaltOnLeg(StoryLeg leg, List<string> path, float before)
        {
            var all = Map.PathLength(path);
            if (leg.To >= leg.From) return HaltAfter(path, leg.From * all + before, leg.From * all + W.walked) is var at && at >= 0 ? at - leg.From * all : -1;
            var start = (1 - leg.From) * all;
            return HaltAfter(Enumerable.Reverse(path).ToList(), start + before, start + W.walked) is var back && back >= 0 ? back - start : -1;
        }

        private string WalkStory(float seconds)
        {
            var leg = Leg;
            var path = Path();
            var length = Math.Abs(leg.To - leg.From) * Map.PathLength(path);
            var before = W.walked;
            W.walked = Math.Min(length, W.walked + seconds * Pace);
            var halt = S.InWorld ? HaltOnLeg(leg, path, before) : -1;
            if (halt >= 0) W.walked = halt;
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            for (var i = 0; i <= Position().stop; i++) Visit(path[i]);
            if (halt >= 0)
            {
                // Mentre riposano la strada del lavoro non c'è: si segna dove sono.
                var all = Map.PathLength(path);
                (W.siteFrom, W.siteTo, W.site) = (leg.A, leg.B, leg.From + (leg.To < leg.From ? -halt : halt) / Math.Max(0.01f, all));
                return Rest.Stop(S, S.step);
            }
            if (W.walked < length) return null;
            if (Waiting)
            {
                // Con Until si arriva all'ora esatta, senza restare fuori per un soffio.
                if (seconds < ToWait) Clock.Pass(S, seconds);
                else Clock.Until(S, leg.Arrive);
                return null;
            }
            W.walked = 0;
            // Tornati in un posto del mondo si sta lì; altrimenti si resta dov'è la missione.
            if (S.InWorld && leg.To <= 0) W.siteFrom = W.siteTo = "";
            else (W.siteFrom, W.siteTo, W.site) = (leg.A, leg.B, leg.To);
            return leg.Next;
        }

        /// <summary>Da quest'ora le porte di Gormash sono chiuse fino alla mattina.</summary>
        private const float GatesClose = 20;

        /// <summary>Un viaggio che finisce di notte: dopo mezzanotte non aspettano la notte dopo.</summary>
        private bool Nightly => Leg != null && Leg.Arrive >= GatesClose;

        /// <summary>Quante ore devono aspettare fuori prima che cominci quello per cui sono venuti: sono arrivati presto, oppure di notte.</summary>
        private float ToWait
        {
            get
            {
                if (Leg == null || Leg.Arrive <= 0) return 0;
                if (S.Hour < Leg.Arrive) return Nightly && S.Hour < PeopleFrom ? 0 : Leg.Arrive - S.Hour;
                return !Nightly && S.Hour >= GatesClose ? 24 - S.Hour + Leg.Arrive : 0;
            }
        }

        /// <summary>Sono arrivati, ma non è ora: aspettano fuori.</summary>
        public bool Waiting => ToWait > 0 && W.walked >= Math.Abs(Leg.To - Leg.From) * Map.PathLength(Path()) - 0.001f;

        /// <summary>Guardano i fogli in bacheca, non la strada: sono in un luogo abitato, o in una città lungo la strada, e di lavori ne hanno presi ancora pochi.</summary>
        public bool Offers => S.InWorld && !Joint.Pending(S) && !Walking && !Deciding && !Ordered && (W.goal.Length == 0 || IsStop(Here)) && Here != null && Here.Inhabited && W.jobs < JobsHere;

        /// <summary>Per ora di lavori ne hanno presi abbastanza: si parla della strada.</summary>
        public void Enough() => W.jobs = JobsHere;

        // ---------------------------------------------------------------- Gormash

        /// <summary>Prepara la giornata del paese per chi va a guardarli. La seconda volta nello stesso giorno li ritrova dov'erano.</summary>
        public void Stroll()
        {
            if (W.strolledOn == S.day) return;
            W.strolledOn = S.day;
            var hour = S.Hour;
            var town = new TownDay(S.town, S.dice);
            S.Hour = hour;
            town.Again();
        }

        /// <summary>In paese ognuno segue il suo giro, e parte da dov'è adesso.</summary>
        public void Guide(TownDay town)
        {
            if (!InTown || S.life.town != Home) return;
            // In paese Nello si chiama ancora come quando era solo un ragazzo che prega.
            string Companion(string walker) => walker == "nello" ? Cast.Nello : walker;
            town.Rounds = walker => InTown && S.life.town == Home && Party.Contains(Companion(walker)) ? Routine.Heading(S.life, Companion(walker), Clock.Now(S)) : "";
            foreach (var who in Party)
            {
                var w = Routine.Where(S.life, who, Clock.Now(S));
                town.Join(who == Cast.Nello ? "nello" : who, w.At, w.Place);
            }
        }
    }

    /// <summary>Gli agguati in viaggio, nella radura della strada.</summary>
    public static class Ambush
    {
        private static readonly Spot NelloAt = new Spot(-4.6f, 2.7f);
        private static readonly Spot[] FoesAt = { RoadFight.GoblinAt, RoadFight.OtherGoblinAt, RoadFight.WolfAt };

        public const int Kinds = 3;
        /// <summary>Hanno perso l'ultimo agguato (vedi <see cref="Plea.Fell"/>).</summary>
        public const string Lost = "agguato-perso";

        /// <summary>Tre tipi di incontro, a turno. Quanto sono forti dipende da dove si va, non da chi arriva (vedi <see cref="Danger"/>).</summary>
        public static List<Fighter> Foes(int kind, int threat)
        {
            var force = 0.85f + threat * 0.05f;
            int Hp(int hp) => (int)Math.Round(hp * force);
            var foes = (kind % Kinds) switch
            {
                0 => new List<Fighter> { Bestiary.Bandit("bandito1", "Bandito", Hp(26)), Bestiary.Bandit("bandito2", "Bandita", Hp(26), "bandita") },
                1 => new List<Fighter> { Bestiary.Wolf("lupo1", "Lupo", Hp(11)), Bestiary.Wolf("lupo2", "Lupa", Hp(11), "lupa"), Bestiary.Goblin("goblin1", "Goblin a cavallo di niente", Hp(9)) },
                _ => new List<Fighter> { Bestiary.Goblin("goblin1", "Goblin", Hp(13)), Bestiary.Goblin("goblin2", "Goblin con l’elmo", Hp(13), "goblin-elmo"), Bestiary.Bandit("bandito1", "Bandito", Hp(13)) }
            };
            var skill = (int)Math.Round(force - 1);
            for (var i = 0; i < foes.Count; i++)
            {
                foes[i].toHit += skill;
                foes[i].damageBonus += skill;
                PhaseOneState.Put(foes[i], FoesAt[i]);
            }
            return foes;
        }

        public static List<Fighter> Party(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), RoadFight.FoscoAt), PhaseOneState.Put(s.Ottavia(), RoadFight.OttaviaAt) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), NelloAt));
            return all;
        }

        public static List<Fighter> Fighters(PhaseOneState s) => Party(s).Concat(Foes(s.world.ambushes, s.world.threat)).ToList();

        public static (string opening, string ending) Words(PhaseOneState s) => (s.world.ambushes % 3) switch
        {
            0 => ("Volete i soldi? Magari li avessi. Ve li darei volentieri.", "Li abbiamo derubati noi? No? Peccato."),
            1 => ("Lupi. Sempre lupi. Devo sapere di arrosto.", "Buoni. Seduti. Ecco, così. Per sempre."),
            _ => ("Goblin e un bandito. Si vede che c’è crisi per tutti.", "Abbiamo vinto ancora. Comincia a sembrarmi un mestiere.")
        };

        /// <summary>
        /// Com'è andata. Se vincono riprendono la strada da lì; se perdono la patrona ricuce Fosco dov'è caduto, e vanno a piedi fino al luogo più
        /// vicino (<see cref="WorldTrip.Walk"/>). La meta resta quella.
        /// </summary>
        internal static string Close(PhaseOneState s, bool won)
        {
            var w = s.world;
            w.ambushes++;
            w.ambushAt = -1;
            if (won) return Steps.Cammino;
            w.limping = true;
            Plea.Fell(s, Lost);
            s.notes.Add(s.spared ? "Hanno perso un agguato, e li hai trascinati via per i fili" : "Fosco è caduto in un agguato, e lo hai ricucito sul ciglio della strada");
            return Steps.Cammino;
        }
    }
}
