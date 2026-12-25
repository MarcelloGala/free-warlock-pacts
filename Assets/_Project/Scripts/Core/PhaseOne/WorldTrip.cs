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
        /// <summary>Stamattina a Gormash si vota se restare; e l'ultimo giorno in cui sono rimasti.</summary>
        public bool stay;
        public int stayedOn;
        /// <summary>Fosco si è appena rifatto: è caduto nell'ultimo agguato.</summary>
        public bool fell;
        /// <summary>Hanno perso un agguato, e vanno piano fino al luogo più vicino.</summary>
        public bool limping;
    }

    /// <summary>
    /// La vita sulla mappa del mondo: di notte il sogno, la mattina il voto, poi la strada. La meta è sempre una città, e resta quella finché non
    /// arrivano; per strada votano solo la sera prima di un bivio, pesando quanto è lunga e quanto è pericolosa ogni strada. Decidono loro,
    /// la patrona può solo suggerire. Qui stanno regole e battute, la schermata mostra soltanto.
    /// </summary>
    public sealed class WorldTrip
    {
        public const string Home = "gormash", Ruin = "resti_di_gorrok";
        /// <summary>Unità di mappa in un giorno di cammino.</summary>
        public const float DayWalk = 42;
        /// <summary>Unità di mappa al secondo: un giorno di strada dura un minuto.</summary>
        public const float Speed = 0.7f;
        /// <summary>Un giorno di cammino sono undici ore; a <see cref="Halt"/> si accampano, a <see cref="Wake"/> ripartono.</summary>
        private const float UnitsPerHour = DayWalk / 11;
        public const float Halt = 20, Wake = 8;
        /// <summary>Ore al secondo mentre dormono accampati.</summary>
        private const float NightPace = 3;
        /// <summary>Di quante città vicine si parla quando c'è da scegliere la meta.</summary>
        private const int Heard = 6;
        /// <summary>Una strada è un'alternativa se non è più lunga della più corta di così.</summary>
        private const float Detour = 1.6f;
        /// <summary>A un bivio dopo quest'ora si fermano a dormirci; a uno più vicino di così, domani, ci pensano già stasera.</summary>
        private const float ForkHour = 14;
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

        /// <summary>La prima volta sono a Gormash, e conoscono solo la strada fatta dalla rovina.</summary>
        private void Begin()
        {
            W.at = Home;
            W.target = "";
            W.walked = 0;
            W.arrived = S.Hour;
            foreach (var id in Map.Path(Ruin, Home)) Visit(id);
            Visit(Home);
            Plan();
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

        /// <summary>I luoghi conosciuti: dove sono stati, quelli in fondo alle strade che partono da lì, e quelli di cui si parla.</summary>
        public HashSet<string> Known() => new HashSet<string>(W.visited.Concat(W.visited.SelectMany(Map.Neighbors)).Concat(Told));

        public float Length(string to) => Map.PathLength(Way(to));
        public int Days(string to) => DaysFor(Length(to));
        private static int DaysFor(float length) => Math.Max(1, (int)Math.Round(length / DayWalk));

        /// <summary>Una città maggiore: solo queste si scelgono come meta.</summary>
        public static bool IsCity(Region r) => r != null && (r.SiteType == "capitale" || r.SiteType == "citta" || r.SiteType == "porto");
        /// <summary>A Gormash, che è un villaggio, si torna solo finché restano fili da prendere.</summary>
        private bool IsGoal(string id) => IsCity(Map.Get(id)) || id == Home && W.at != Home && S.threads.Count < 5;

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
            var same = ways.All(way => DaysFor(Map.PathLength(way)) == DaysFor(Map.PathLength(ways[0])) && Grade(Threat(way, ways)) == Grade(Threat(ways[0], ways)));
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
            if (W.goal.Length > 0)
            {
                W.ideas.Add(W.goal);
                return;
            }
            var all = Map.Regions.Where(r => IsCity(r) && r.Id != W.at).Select(r => (r, way: Route(W.at, r.Id))).Where(x => x.way.Count > 1)
                .Select(x => (x.r.Id, length: Map.PathLength(x.way), threat: Threat(x.way), old: W.visited.Contains(x.r.Id)))
                .OrderBy(x => x.length).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
            // Le più vicine; di quelle già viste si parla solo se non basta.
            all = all.Where(x => !x.old).Take(Heard).Concat(all.Where(x => x.old)).Take(Heard).ToList();
            if (all.Count == 0) return;
            W.ideas.Add(all.OrderBy(x => x.length * Weight(Grade(x.threat)) * (x.old ? 2.5f : 1)).First().Id);
            var rest = all.Where(x => !W.ideas.Contains(x.Id)).ToList();
            if (rest.Count == 0) return;
            W.ideas.Add(rest.OrderBy(x => x.old).ThenBy(x => Grade(x.threat) == Danger.Grade.Impossible).ThenByDescending(x => x.threat).ThenBy(x => x.length).First().Id);
            rest.RemoveAll(x => W.ideas.Contains(x.Id));
            if (IsGoal(Home)) W.ideas.Add(Home);
            else if (rest.Count > 0) W.ideas.Add(rest[S.dice.Range(0, rest.Count)].Id);
        }

        /// <summary>Stasera si decide che strada prendere. Fosco vuole la più sicura, Ottavia la più corta.</summary>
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

        /// <summary>Sono fermi in viaggio, e stasera si parla di che strada prendere.</summary>
        public bool Deciding => Leg == null && W.fork.Length > 0;
        /// <summary>Il luogo in cui si trovano, o null se dormono lungo la strada.</summary>
        public Region Stop => !Deciding ? Here : W.last == W.fork ? Map.Get(W.fork) : null;

        private string Mine => W.ideas[0];
        private string Hers => W.ideas[W.ideas.Count > 1 ? 1 : 0];

        /// <summary>Chi vuole andarci, per la lista delle mete.</summary>
        public string WhoWants(string id) => id == Mine && id == Hers ? "la vogliono tutti e due" : id == Mine ? "la vuole Fosco" : id == Hers ? "la vuole Ottavia" : Deciding ? "non la vuole nessuno" : "se ne parla in giro";

        public static string KindName(Region r) => r.SiteType switch
        {
            "capitale" => "capitale", "citta" => "città", "porto" => "porto", "castello" => "castello", "rovine" => "rovine", "dungeon" => "sotterraneo", "caverna" => "caverna",
            "villaggio" => "villaggio", "accampamento" => "accampamento", "capanna" => "capanna", "locanda" => "locanda di strada", _ => "luogo"
        };

        public Danger.Grade DangerOf(Region r) => Grade(r.Threat);

        /// <summary>Il grado per il gruppo di adesso. Per scegliere una strada serve centinaia di volte: si ricalcola solo se il gruppo cambia.</summary>
        private Danger.Grade Grade(int threat)
        {
            var party = (S.level, S.spells.Count, S.WithNello);
            if (party != _gradedFor) _grades.Clear();
            _gradedFor = party;
            if (!_grades.TryGetValue(threat, out var grade)) _grades[threat] = grade = Danger.Of(S, threat);
            return grade;
        }

        private readonly Dictionary<int, Danger.Grade> _grades = new Dictionary<int, Danger.Grade>();
        private (int, int, bool) _gradedFor;

        public string About(string id)
        {
            var r = Map.Get(id);
            var days = Days(id);
            // Di una meta conta tutta la strada, di un luogo qualsiasi solo lui.
            var grade = Told.Contains(id) ? Grade(WayThreat(id)) : DangerOf(r);
            return $"{KindName(r)} · {Danger.Text(grade)} · {(days == 1 ? "un giorno" : days + " giorni")}{(Deciding && W.ideas.Contains(id) ? " fino a " + NameOf(W.goal) : "")}";
        }

        // ---------------------------------------------------------------- la notte

        /// <summary>Dormono al chiuso, oppure attorno a un fuoco.</summary>
        public bool Indoors => Stop != null && (Stop.Inhabited || Stop.SiteType == "locanda");

        private Line[] Vision()
        {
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
            if (W.ideas.Count == 1)
                return Dialogues.Chain(S, Vision(), new[]
                {
                    new Line(M, "Eccoti, piccolo mio. Sei tornato in un pezzo solo. Più o meno."), new Line(F, $"Domani si riparte. {NameOf(Mine)}, come prima. Ottavia dice che la meta non si cambia per così poco."),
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
                    Text = Deciding ? $"«Passa per {NameOf(id)}, caro.»" : $"«{NameOf(id)}. Domani voglio vederti in cammino.»", Kind = "Suggerisci",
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
                ? Hers == Mine ? $"Domani la strada si divide. Diciamo tutti e due di passare per {NameOf(Mine)}. Mi insospettisce."
                : $"Domani la strada si divide. Io passerei per {NameOf(Mine)}, che si muore meno. Ottavia per {NameOf(Hers)}, che si arriva prima."
                : Hers == Mine ? $"Domani si parte. Diciamo tutti e due {NameOf(Mine)}. Mi insospettisce." : $"Domani si vota. Io dico {NameOf(Mine)}. Ottavia dice {NameOf(Hers)}.";

        /// <summary>Finisce la notte: da chiamare prima di cambiare tappa, finché le scelte del sogno ci sono ancora.</summary>
        public void EndNight()
        {
            var goal = S.picks.Count > 0 ? S.picks[0] : 0;
            W.push = goal > 0 && goal <= Others.Count ? Others[goal - 1] : "";
            W.how = W.push.Length == 0 || S.picks.Count < 2 ? "" : new[] { Dreams.Gentle, Dreams.Fear, Dreams.Lie }[S.picks[1]];
            W.fell = false;
            Clock.Sleep(S);
            W.stay = !Deciding && W.at == Home && S.dice.NextDouble() < StayChance;
        }

        /// <summary>Quanto è facile che domani restino a Gormash: poco se hanno avuto la giornata, molto se sono arrivati di sera.</summary>
        public float StayChance => W.at != Home || Deciding ? 0 : 0.1f + 0.65f * Math.Max(0, Math.Min(1, (W.arrived - 10) / 9));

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
            string his = NameOf(FoscoVote), hers = NameOf(OttaviaVote);
            if (W.stay) return StayTalk(his);
            if (W.ideas.Count == 1)
                return new List<Line>
                {
                    new Line(Tale, "La mattina Ottavia ha già lo zaino in spalla."), new Line(O, $"{hers}. La meta è la stessa, sono le tue gambe che sono nuove."),
                    new Line(F, "Quelle di prima mi stavano meglio.")
                };
            if (Deciding) return ForkTalk(his, hers);
            var talk = new List<Line>
            {
                new Line(Tale, Indoors ? "La mattina la zuppa è la stessa della sera, con meno speranze." : "La mattina il fuoco è spento e Ottavia ha già lo zaino in spalla."),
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

        private string Trip(string id) => Days(id) == 1 ? "Un giorno di strada" : $"{Days(id)} giorni di strada";

        /// <summary>Ottavia vuole un altro giorno in paese. Fosco anche, a meno che tu non l'abbia convinto a partire: allora la decidono tra loro.</summary>
        private List<Line> StayTalk(string his)
        {
            var talk = new List<Line>
            {
                new Line(Tale, "La mattina la zuppa è la stessa della sera, con meno speranze."),
                new Line(O, W.arrived >= 17 ? "Ieri siamo arrivati che chiudevano le porte. Io voto per restare un giorno. Uno vero, con la luce." : "Voto per restare un altro giorno. Ho un conto aperto con il fabbro.")
            };
            if (!Convinced)
            {
                talk.Add(new Line(F, "Un giorno senza camminare. Posso votare due volte?"));
                talk.Add(new Line(Tale, "Per oggi restano a Gormash."));
                return Dialogues.Chain(S, talk.ToArray());
            }
            talk.Add(new Line(F, W.how == Dreams.Fear ? $"{his}. Subito, se non vi dispiace. Finché ho tutte le dita." : $"Io dico {his}. Non so perché, ma lo dico con convinzione."));
            return Dialogues.Chain(S, talk.ToArray(), Votes.Settle(S, his, "restano a Gormash", Pushed, W.yielded));
        }

        /// <summary>Il voto è chiuso: partono, o restano un altro giorno. Da chiamare prima di cambiare tappa: rende quella che comincia.</summary>
        public string Depart()
        {
            if (W.stay)
            {
                if (!Convinced || !FoscoWins)
                {
                    if (Convinced) W.yielded = Math.Max(1, W.yielded + 1);
                    W.stay = false;
                    W.push = W.how = "";
                    W.stayedOn = S.day;
                    W.arrived = S.Hour;
                    return Steps.Mondo;
                }
            }
            var (wins, stayed) = (FoscoWins, W.stay);
            W.stay = false;
            var chosen = wins || FoscoVote == OttaviaVote ? FoscoVote : OttaviaVote;
            // Chi l'ha avuta vinta, la prossima volta cede un po' prima.
            if (stayed || FoscoVote != OttaviaVote) W.yielded = wins ? Math.Min(-1, W.yielded - 1) : Math.Max(1, W.yielded + 1);
            if (Deciding)
            {
                // Fino al bivio la strada è quella; da lì si cambia.
                var way = Way(chosen);
                W.route = W.route.Take(W.route.IndexOf(W.fork)).Concat(way).ToList();
                (W.decided, W.fork) = (W.fork, "");
            }
            else
            {
                W.route = Way(chosen);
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
            var chance = first ? 1 : Math.Min(0.75, 0.2 + W.threat / 100.0);
            W.ambushAt = S.dice.NextDouble() < chance ? W.walked + (W.rollAt - W.walked) * (0.35f + 0.3f * (float)S.dice.NextDouble()) : -1;
        }

        // ---------------------------------------------------------------- la strada

        public bool Walking => Leg != null || W.target.Length > 0 && !Deciding;
        /// <summary>Dove vanno, per le scritte.</summary>
        public string Title => Leg != null ? Leg.Title : W.limping ? "Feriti, verso " + NameOf(W.target) : "Verso " + NameOf(W.target);
        public List<string> Path() => Leg != null ? Map.Path(Leg.A, Leg.B) : W.target.Length > 0 ? W.route : new List<string> { W.at };

        /// <summary>Dove sono adesso: posizione sulla mappa e ultima tappa superata della strada.</summary>
        public (float x, float y, int stop) Position()
        {
            var path = Path();
            return At(path, Leg == null ? W.walked : Leg.From * Map.PathLength(path) + (Leg.To < Leg.From ? -W.walked : W.walked));
        }

        /// <summary>Il pezzo di strada di questo viaggio, per inquadrarlo.</summary>
        public List<(float x, float y)> Stretch()
        {
            var path = Path();
            var length = Map.PathLength(path);
            float from = Leg?.From ?? 0, to = Leg?.To ?? 1;
            return Enumerable.Range(0, 11).Select(i => At(path, length * (from + (to - from) * i / 10))).Select(p => (p.x, p.y)).ToList();
        }

        private (float x, float y, int stop) At(List<string> path, float left)
        {
            for (var i = 1; i < path.Count; i++)
            {
                Region a = Map.Get(path[i - 1]), b = Map.Get(path[i]);
                var l = WorldMap.Distance(a, b);
                if (left < l) return (a.X + (b.X - a.X) * left / l, a.Y + (b.Y - a.Y) * left / l, i - 1);
                left -= l;
            }
            var end = Map.Get(path[path.Count - 1]);
            return (end.X, end.Y, path.Count - 1);
        }

        /// <summary>L'ultima sera in cui hanno guardato se domani c'è un bivio.</summary>
        private int _looked = -1;

        /// <summary>Camminano per un po'. Rende la tappa che comincia (<see cref="Steps.Agguato"/> o <see cref="Steps.Mondo"/>), o null se sono ancora in strada.</summary>
        public string Walk(float seconds)
        {
            if (!Walking) return Steps.Mondo;
            SeekRefuge();
            if (Camping)
            {
                // Domani c'è un bivio: se ne parla stasera, attorno al fuoco.
                if (Leg == null && !W.limping && S.Hour >= Halt && _looked != S.day)
                {
                    _looked = S.day;
                    var ahead = NextFork((ForkHour - Wake) * UnitsPerHour);
                    if (ahead.Length > 0)
                    {
                        PlanFork(ahead);
                        return Steps.Mondo;
                    }
                }
                var hour = S.Hour;
                Camp(seconds);
                return Leg == null && Bolas.Comes(S, hour) ? Steps.Gufo : null;
            }
            if (Leg != null) return WalkStory(seconds);
            if (W.limping) return Limp(seconds);
            var before = W.walked;
            var length = Map.PathLength(W.route);
            W.walked = Math.Min(length, W.walked + seconds * Speed);
            var stopped = W.ambushAt >= 0 && W.walked >= W.ambushAt;
            if (stopped) W.walked = W.ambushAt;
            var fork = Pass(ref stopped);
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            if (fork) return Steps.Mondo;
            if (stopped) return Steps.Agguato;
            if (W.walked < length)
            {
                if (W.walked >= W.rollAt) Lurk();
                return null;
            }
            return Arrive();
        }

        private string Arrive()
        {
            W.at = W.target;
            W.target = W.goal = W.decided = "";
            W.route.Clear();
            W.walked = 0;
            W.trips++;
            W.jobs = 0;
            W.arrived = S.Hour;
            Bolas.Arrive(S);
            Plan();
            return Steps.Mondo;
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
            W.walked = Math.Min(length, W.walked + seconds * Speed);
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            if (W.walked < length) return null;
            W.limping = false;
            W.fell = true;
            W.last = W.target;
            Visit(W.target);
            if (W.target == W.goal) return Arrive();
            W.at = W.target;
            W.target = W.decided = "";
            W.route.Clear();
            W.walked = 0;
            W.arrived = S.Hour;
            W.ideas.Clear();
            W.ideas.Add(W.goal);
            return Steps.Mondo;
        }

        /// <summary>Segna i luoghi passati. Se uno è un bivio, e ormai è sera, si fermano lì a parlarne: allora rende vero.</summary>
        private bool Pass(ref bool stopped)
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
                if (S.Hour < ForkHour || i == W.route.Count - 1 || W.last == W.decided || Ways(W.last).Count < 2) continue;
                W.walked = at;
                stopped = false;
                PlanFork(W.last);
                return true;
            }
            return false;
        }

        private string WalkStory(float seconds)
        {
            var leg = Leg;
            var path = Path();
            var length = Math.Abs(leg.To - leg.From) * Map.PathLength(path);
            var before = W.walked;
            W.walked = Math.Min(length, W.walked + seconds * Speed);
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            for (var i = 0; i <= Position().stop; i++) Visit(path[i]);
            if (W.walked < length) return null;
            if (Waiting)
            {
                S.Hour = Math.Min(leg.Arrive, S.Hour + seconds);
                return null;
            }
            W.walked = 0;
            return leg.Next;
        }

        /// <summary>Un viaggio che finisce di notte: non si accampano, e dopo mezzanotte non aspettano la notte dopo.</summary>
        private bool Nightly => Leg != null && Leg.Arrive >= Halt;

        /// <summary>Sono arrivati, ma è presto: aspettano fuori.</summary>
        public bool Waiting => Leg != null && S.Hour < Leg.Arrive && !(Nightly && S.Hour < Wake) && W.walked >= Math.Abs(Leg.To - Leg.From) * Map.PathLength(Path()) - 0.001f;

        /// <summary>È notte: si sono accampati lungo la strada.</summary>
        public bool Camping => Walking && !Nightly && (S.Hour >= Halt || S.Hour < Wake);

        private void Camp(float seconds)
        {
            var left = S.Hour >= Halt ? 24 - S.Hour + Wake : Wake - S.Hour;
            if (seconds * NightPace < left) Clock.Pass(S, seconds * NightPace);
            else Clock.Until(S, Wake);
        }

        /// <summary>Stasera si parla dei fogli in bacheca, non della strada: sono in un luogo abitato, senza una meta, e di lavori ne hanno presi ancora pochi.</summary>
        public bool Offers => S.InWorld && !Walking && !Deciding && W.goal.Length == 0 && Here != null && Here.Inhabited && W.jobs < Quests.Enough(Here);

        /// <summary>Per ora di lavori ne hanno presi abbastanza: stasera si parla della strada.</summary>
        public void Enough() => W.jobs = Quests.Enough(Here);

        // ---------------------------------------------------------------- Gormash

        /// <summary>Una volta al giorno si può scendere in paese.</summary>
        public bool CanStroll => !Walking && !Deciding && W.at == Home && W.strolledOn != S.day && S.Hour < LastStroll;
        /// <summary>Dopo quest'ora in paese dormono tutti.</summary>
        private const float LastStroll = 21.5f;

        public void Stroll()
        {
            W.strolledOn = S.day;
            var hour = S.Hour;
            var town = new TownDay(S.town, S.dice);
            S.Hour = hour;
            town.Again();
        }
    }

    /// <summary>Gli agguati in viaggio, nella radura della strada.</summary>
    public static class Ambush
    {
        private static readonly Spot NelloAt = new Spot(-4.6f, 2.7f);
        private static readonly Spot[] FoesAt = { RoadFight.GoblinAt, RoadFight.OtherGoblinAt, RoadFight.WolfAt };

        public const int Kinds = 3;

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
            s.notes.Add("Fosco è caduto in un agguato, e lo hai ricucito sul ciglio della strada");
            return Steps.Cammino;
        }
    }
}
