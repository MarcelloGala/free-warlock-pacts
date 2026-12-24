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
        /// <summary>Le mete di cui si parla: la prima la vuole Fosco, la seconda Ottavia, la terza è una voce di strada.</summary>
        public List<string> ideas = new List<string>();
        /// <summary>La meta suggerita nel sogno (vuota = lo hai lasciato scegliere) e in che modo.</summary>
        public string push = "", how = "";
        public int trips, ambushes;
        /// <summary>Quante volte più in fretta passa la strada: 1, 2, 4 o 8.</summary>
        public int speed = 1;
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
    }

    /// <summary>
    /// La vita sulla mappa del mondo: di notte il sogno, la mattina il voto, poi la strada. Dove andare lo decidono loro;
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
        private const float LongestTrip = 4 * DayWalk;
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
            if (Leg == null && (W.at.Length == 0 || Map.Get(W.at) == null)) Begin();
        }

        /// <summary>La strada del racconto che si fa in questa tappa, o null se il mondo è già aperto.</summary>
        private StoryLeg Leg => StoryRoad.For(S.step);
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
        public string NameOf(string id) => Map.Get(id)?.Name ?? "";

        /// <summary>I luoghi conosciuti: dove sono stati, e quelli in fondo alle strade che partono da lì.</summary>
        public HashSet<string> Known() => new HashSet<string>(W.visited.Concat(W.visited.SelectMany(Map.Neighbors)));

        public float Length(string to) => Map.PathLength(Map.Path(From, to));
        public int Days(string to) => DaysFor(Length(to));
        private static int DaysFor(float length) => Math.Max(1, (int)Math.Round(length / DayWalk));

        private bool BySea(string to)
        {
            var path = Map.Path(W.at, to);
            for (var i = 1; i < path.Count; i++)
                if (Map.IsSeaRoad(path[i - 1], path[i])) return true;
            return false;
        }

        /// <summary>Di cosa si parla stasera. Fosco vuole stare tranquillo, Ottavia vuole vedere posti nuovi, meglio se pericolosi: ma non da morirci.</summary>
        private void Plan()
        {
            var all = Known().Where(id => id != W.at && Map.Neighbors(id).Count > 0).Where(id => Map.Path(W.at, id).Count > 1 && Length(id) <= LongestTrip && !BySea(id))
                .Select(Map.Get).OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
            // Un luogo sperduto: si torna almeno a quello più vicino.
            if (all.Count < 2)
                all = Known().Where(id => id != W.at && Map.Path(W.at, id).Count > 1).Select(Map.Get).OrderBy(r => Length(r.Id)).ThenBy(r => r.Id, StringComparer.Ordinal).Take(3).ToList();
            W.ideas.Clear();
            void Add(Region r)
            {
                if (r != null && !W.ideas.Contains(r.Id)) W.ideas.Add(r.Id);
            }
            bool New(Region r) => !W.visited.Contains(r.Id);
            Add(all.OrderByDescending(r => r.Inhabited || r.IsRestStop).ThenBy(r => r.Threat + (New(r) ? 0 : 6)).FirstOrDefault());
            Add(all.Where(r => !W.ideas.Contains(r.Id)).OrderBy(r => DangerOf(r) == Danger.Grade.Impossible).ThenByDescending(r => r.Threat + (New(r) ? 40 : 0)).FirstOrDefault());
            var rest = all.Where(r => !W.ideas.Contains(r.Id)).ToList();
            var fresh = rest.Where(New).ToList();
            if (rest.Count > 0) Add((fresh.Count > 0 ? fresh : rest)[S.dice.Range(0, fresh.Count > 0 ? fresh.Count : rest.Count)]);
        }

        private string Mine => W.ideas[0];
        private string Hers => W.ideas[W.ideas.Count > 1 ? 1 : 0];

        /// <summary>Chi vuole andarci, per la lista delle mete.</summary>
        public string WhoWants(string id) => id == Mine ? "la vuole Fosco" : id == Hers ? "la vuole Ottavia" : "se ne parla in giro";

        public static string KindName(Region r) => r.SiteType switch
        {
            "capitale" => "capitale", "citta" => "città", "porto" => "porto", "castello" => "castello", "rovine" => "rovine", "dungeon" => "sotterraneo", "caverna" => "caverna",
            "villaggio" => "villaggio", "accampamento" => "accampamento", "capanna" => "capanna", "locanda" => "locanda di strada", _ => "luogo"
        };

        public Danger.Grade DangerOf(Region r) => Danger.Of(S, r.Threat);

        public string About(string id)
        {
            var r = Map.Get(id);
            var days = Days(id);
            return $"{KindName(r)} · {Danger.Text(DangerOf(r))} · {(days == 1 ? "un giorno" : days + " giorni")}";
        }

        // ---------------------------------------------------------------- la notte

        /// <summary>Dormono al chiuso, oppure attorno a un fuoco.</summary>
        public bool Indoors => Here.Inhabited || Here.SiteType == "locanda";

        private Line[] Vision()
        {
            if (W.fell)
                return new[]
                {
                    new Line(Tale, "Fosco sogna la strada che ha già fatto due volte. La seconda aveva le gambe nuove."), new Line(F, "Quanti ne hai, di me? Vorrei solo sapere se ce n’è uno di scorta.")
                };
            switch (W.trips % 4)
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
            var goals = new List<Choice>
            {
                new Choice
                {
                    Text = "«Vai dove ti portano i piedi, caro.»", Kind = "Lascialo scegliere", Devotion = 1,
                    Then = new[] { new Line(F, $"Allora {NameOf(Mine)}. Sembra un posto in cui non succede niente."), new Line(M, "Che bel programma. Mi annoierò con te.") }
                }
            };
            foreach (var id in W.ideas.Skip(1))
                goals.Add(new Choice { Text = $"«{NameOf(id)}. Domani voglio vederti lì.»", Kind = "Suggerisci", Then = new[] { new Line(F, $"{NameOf(id)}? E perché proprio lì?") } });
            var asked = new[]
            {
                new Line(M, "Eccoti, piccolo mio. Hai fatto tanta strada, e nemmeno un passo lontano da me."),
                new Line(F, Hers == Mine ? $"Domani si riparte. Diciamo tutti e due {NameOf(Mine)}. Mi insospettisce." : $"Domani si vota. Io dico {NameOf(Mine)}. Ottavia dice {NameOf(Hers)}.", goals.ToArray())
            };
            var end = new[] { new Line(M, "Adesso svegliati, tesoro. La strada non si cammina da sola. Non sempre.") };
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

        /// <summary>Finisce la notte: da chiamare prima di cambiare tappa, finché le scelte del sogno ci sono ancora.</summary>
        public void EndNight()
        {
            var goal = S.picks.Count > 0 ? S.picks[0] : 0;
            W.push = goal > 0 && goal < W.ideas.Count ? W.ideas[goal] : "";
            W.how = W.push.Length == 0 || S.picks.Count < 2 ? "" : new[] { Dreams.Gentle, Dreams.Fear, Dreams.Lie }[S.picks[1]];
            W.fell = false;
            Clock.Sleep(S);
            W.stay = W.at == Home && S.dice.NextDouble() < StayChance;
        }

        /// <summary>Quanto è facile che domani restino a Gormash: poco se hanno avuto la giornata, molto se sono arrivati di sera.</summary>
        public float StayChance => W.at != Home ? 0 : 0.1f + 0.65f * Math.Max(0, Math.Min(1, (W.arrived - 10) / 9));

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
            W.target = wins || FoscoVote == OttaviaVote ? FoscoVote : OttaviaVote;
            // Chi l'ha avuta vinta, la prossima volta cede un po' prima.
            if (stayed || FoscoVote != OttaviaVote) W.yielded = wins ? Math.Min(-1, W.yielded - 1) : Math.Max(1, W.yielded + 1);
            W.push = W.how = "";
            W.walked = 0;
            // Il primo viaggio ha sempre un agguato; dopo dipende da quanto è pericolosa la meta.
            var chance = W.trips == 0 ? 1 : Math.Min(0.75, 0.2 + Map.Get(W.target).Threat / 100.0);
            // Al primo si va piano: devono ancora imparare la strada.
            W.threat = W.trips == 0 ? Math.Min(15, Map.Get(W.target).Threat) : Map.Get(W.target).Threat;
            W.ambushAt = S.dice.NextDouble() < chance ? Length(W.target) * (0.35f + 0.3f * (float)S.dice.NextDouble()) : -1;
            return Steps.Cammino;
        }

        // ---------------------------------------------------------------- la strada

        public bool Walking => Leg != null || W.target.Length > 0;
        /// <summary>Dove vanno, per le scritte.</summary>
        public string Title => Leg != null ? Leg.Title : "Verso " + NameOf(W.target);
        public List<string> Path() => Leg != null ? Map.Path(Leg.A, Leg.B) : Walking ? Map.Path(W.at, W.target) : new List<string> { W.at };

        /// <summary>Dove sono adesso: posizione sulla mappa e ultima tappa superata della strada.</summary>
        public (float x, float y, int stop) Position()
        {
            var path = Path();
            return At(path, W.walked + (Leg != null ? Leg.From * Map.PathLength(path) : 0));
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

        /// <summary>Camminano per un po'. Rende la tappa che comincia (<see cref="Steps.Agguato"/> o <see cref="Steps.Mondo"/>), o null se sono ancora in strada.</summary>
        public string Walk(float seconds)
        {
            if (!Walking) return Steps.Mondo;
            if (Camping)
            {
                var hour = S.Hour;
                Camp(seconds);
                return Leg == null && Bolas.Comes(S, hour) ? Steps.Gufo : null;
            }
            if (Leg != null) return WalkStory(seconds);
            var before = W.walked;
            W.walked += seconds * Speed;
            var stopped = W.ambushAt >= 0 && W.walked >= W.ambushAt;
            if (stopped) W.walked = W.ambushAt;
            var length = Length(W.target);
            W.walked = Math.Min(W.walked, length);
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            if (stopped) return Steps.Agguato;
            if (W.walked < length) return null;
            foreach (var id in Path()) Visit(id);
            W.at = W.target;
            W.target = "";
            W.walked = 0;
            W.trips++;
            W.arrived = S.Hour;
            Bolas.Arrive(S);
            Plan();
            return Steps.Mondo;
        }

        private string WalkStory(float seconds)
        {
            var leg = Leg;
            var path = Path();
            var length = (leg.To - leg.From) * Map.PathLength(path);
            var before = W.walked;
            W.walked = Math.Min(length, W.walked + seconds * Speed);
            Clock.Pass(S, (W.walked - before) / UnitsPerHour);
            for (var i = 0; i <= Position().stop; i++) Visit(path[i]);
            if (W.walked < length) return null;
            if (S.Hour < leg.Arrive)
            {
                // Le porte sono ancora chiuse.
                S.Hour = Math.Min(leg.Arrive, S.Hour + seconds);
                return null;
            }
            W.walked = 0;
            return leg.Next;
        }

        /// <summary>È notte: si sono accampati lungo la strada.</summary>
        public bool Camping => Walking && (S.Hour >= Halt || S.Hour < Wake);

        private void Camp(float seconds)
        {
            var left = S.Hour >= Halt ? 24 - S.Hour + Wake : Wake - S.Hour;
            if (seconds * NightPace < left) Clock.Pass(S, seconds * NightPace);
            else Clock.Until(S, Wake);
        }

        /// <summary>Arriva subito in fondo a un viaggio del racconto.</summary>
        public string Skip()
        {
            string next = null;
            while (next == null) next = Walk(1);
            return next;
        }

        // ---------------------------------------------------------------- Gormash

        /// <summary>Una volta al giorno si può scendere in paese.</summary>
        public bool CanStroll => !Walking && W.at == Home && W.strolledOn != S.day && S.Hour < LastStroll;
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
            var force = 0.9f + threat * 0.038f;
            int Hp(int hp) => (int)Math.Round(hp * force);
            var foes = (kind % Kinds) switch
            {
                0 => new List<Fighter> { Bestiary.Bandit("bandito1", "Bandito", Hp(26)), Bestiary.Bandit("bandito2", "Bandita", Hp(26)) },
                1 => new List<Fighter> { Bestiary.Wolf("lupo1", "Lupo", Hp(11)), Bestiary.Wolf("lupo2", "Lupa", Hp(11)), Bestiary.Goblin("goblin1", "Goblin a cavallo di niente", Hp(9)) },
                _ => new List<Fighter> { Bestiary.Goblin("goblin1", "Goblin", Hp(13)), Bestiary.Goblin("goblin2", "Goblin con l’elmo", Hp(13)), Bestiary.Bandit("bandito1", "Bandito", Hp(13)) }
            };
            var skill = (int)Math.Round((force - 1) * 1.3f);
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
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), RoadFight.FoscoAt), PhaseOneState.Put(Bestiary.Ottavia(), RoadFight.OttaviaAt) };
            if (s.WithNello) all.Add(PhaseOneState.Put(Bestiary.Nello(), NelloAt));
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
        /// Com'è andata. Se vincono riprendono la strada da lì; se perdono Fosco si rifà nella rovina e raggiunge Ottavia dove erano partiti,
        /// con i giorni che ci vogliono.
        /// </summary>
        internal static string Close(PhaseOneState s, bool won)
        {
            var w = s.world;
            w.ambushes++;
            w.ambushAt = -1;
            if (won) return Steps.Cammino;
            w.target = "";
            w.walked = 0;
            w.fell = true;
            s.day += 3;
            w.arrived = s.Hour;
            s.notes.Add("Fosco è caduto in un agguato, e si è rifatto nella rovina");
            return Steps.Mondo;
        }
    }
}
