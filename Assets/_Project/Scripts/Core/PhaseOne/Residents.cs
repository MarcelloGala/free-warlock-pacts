using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un luogo abitato che vive dentro la partita: la sua gente (<see cref="Town"/>), e cosa ne sa il giocatore.</summary>
    [Serializable]
    public sealed class LivingTown
    {
        /// <summary>Il luogo sulla mappa, e che giorno della partita era quando il paese ha cominciato a vivere.</summary>
        public string id = "";
        public int start;
        public Town town = new Town();
        /// <summary>Quanto qui si parla del gruppo a bassa voce, da 0 a 10. Sale quando un piano della patrona va storto, scende con il tempo.</summary>
        public int suspicion;
        /// <summary>L'ultimo fatto già raccontato, e quelli da raccontare stamattina.</summary>
        public int told = -1;
        public List<string> news = new List<string>();
    }

    /// <summary>Un abitante com'era quando ha appeso il foglio: le parole del foglio non cambiano se poi cambia lui.</summary>
    [Serializable]
    public sealed class Role
    {
        public int id = -1;
        /// <summary>Come parla e che faccia ha (vedi <see cref="Residents.Voice"/>).</summary>
        public string voice = "";
        public string name = "", job = "", race = "";
        public bool female;

        public string O => female ? "a" : "o";
        public string Lo => female ? "la" : "lo";
        public string Gli => female ? "le" : "gli";
        public string Lui => female ? "lei" : "lui";
        public string E(string male, string fem) => female ? fem : male;
        /// <summary>"a Brogh", "ad Ada"; "di Brogh".</summary>
        public string Ad => name.Length > 0 && name[0] == 'A' ? "ad " + name : "a " + name;
        public string Di => "di " + name;
    }

    /// <summary>
    /// Un sussurro che sta ancora crescendo: la patrona ha detto a Fosco come finire un lavoro, e adesso tocca alla gente. Si vede dopo giorni
    /// se ha preso (<see cref="Plots"/>).
    /// </summary>
    [Serializable]
    public sealed class Plot
    {
        public string town = "", title = "";
        /// <summary>Il fatto da cui parte, nel paese; il finale suggerito; il giorno della partita in cui è cominciato e quello in cui si tirano le somme.</summary>
        public int deed, aim, day, due;
        public bool late, over;
        /// <summary>1 = ha preso, -1 = si è rivoltato contro, 0 = si è spento.</summary>
        public int result;
        /// <summary>Cosa è successo, in una frase.</summary>
        public string told = "";

        /// <summary>È nato nel sogno di un abitante (vedi <see cref="Sleepers"/>): chi, cosa deve fare, a chi o a che cosa, e quante volte su cento va storta.</summary>
        public bool dreamt, begun;
        public int dreamer = -1, target = -1, risk;
        public string act = "", the = "";
        /// <summary>Gli è stato promesso quello che desidera; e chi doveva accorgersi di lui, se era amore.</summary>
        public bool price;
        public Desire wants;
        public int loved = -1;
    }

    /// <summary>
    /// La gente vera dentro la partita. Un paese comincia a vivere quando il gruppo ci arriva (Gormash da prima), e da lì va avanti un giorno alla
    /// volta: se il gruppo è lontano i giorni si recuperano tutti insieme al ritorno, e le conseguenze si trovano già fatte.
    /// </summary>
    public static class Residents
    {
        /// <summary>Quanti abitanti ha un paese e quanti una città, e da quanti giorni ci succedono cose quando ci si arriva la prima volta.</summary>
        public const int Village = 30, City = 100, Before = 60;
        /// <summary>Quanti fogli al massimo vengono dagli abitanti: gli altri restano i guai di chi passa.</summary>
        public const int Sheets = 2;
        /// <summary>Da quando la gente chiede meno volentieri, e da quando non chiede più.</summary>
        public const int Wary = 4, Shut = 8, Full = 10;
        /// <summary>Ogni quanti giorni il sospetto cala di uno.</summary>
        private const int Cooling = 8;
        /// <summary>E se Fosco ha il bottone di uno che si è dimenticato di lui.</summary>
        private const int Quicker = 5;
        internal const string Prefix = "gente:";

        /// <summary>Chi a Gormash si vede già in giro, nell'ordine di <see cref="Settlers.Gormash"/>: parla con la faccia che ha lì.</summary>
        private static readonly string[] Seen = { "capo", "fabbro", "erborista", "mugnaio", Cast.Dagna, "oste", "ortolana", "mercante", "guardia" };

        public static LivingTown Find(PhaseOneState s, string id) => s.towns.Find(t => t.id == id);

        /// <summary>Il paese, con tutti i giorni recuperati fino a oggi. Null dove non abita nessuno.</summary>
        public static LivingTown Open(PhaseOneState s, WorldMap map, string id)
        {
            var t = Find(s, id);
            if (t == null)
            {
                var home = id == WorldTrip.Home;
                var r = map?.Get(id);
                if (!home && (r == null || !r.Inhabited)) return null;
                var seed = Seed(s, id);
                t = new LivingTown
                {
                    id = id, start = s.day - Before,
                    town = home ? Settlers.Found("Gormash", "orchi", Village, seed, Settlers.Gormash) : Settlers.Found(r.Name, Races.All.Contains(r.Race) ? r.Race : "umani", WorldTrip.IsCity(r) ? City : Village, seed)
                };
                Devourer.Afflict(s, t);
                AshKing.Afflict(s, t);
                Warden.Afflict(s, t);
                Truces.Hush(s, t);
                Clashes.Hush(s, t);
                s.towns.Add(t);
            }
            CatchUp(s, t);
            return t;
        }

        /// <summary>Ogni partita ha la sua gente, sempre la stessa anche se si ricarica.</summary>
        private static int Seed(PhaseOneState s, string id)
        {
            if (s.folkSeed == 0) s.folkSeed = s.dice.Range(1, 1 << 30);
            return id.Aggregate(s.folkSeed, (n, c) => unchecked(n * 31 + c)) & 0x3fffffff;
        }

        /// <summary>
        /// Sono passati cento anni. Ogni paese già visto ha i suoi sopravvissuti e i suoi nipoti, e di quello che si mormorava ne resta metà; quelli mai visti
        /// si popolano quando ci si arriva, come sempre.
        /// </summary>
        internal static void Later(PhaseOneState s, WorldMap map)
        {
            s.folkSeed = Math.Max(1, unchecked(s.folkSeed * 31 + 7919) & 0x3fffffff);
            foreach (var t in s.towns)
            {
                var home = t.id == WorldTrip.Home;
                t.town = Settlers.Later(t.town, Ages.Years, home ? Village : WorldTrip.IsCity(map?.Get(t.id)) ? City : Village, Seed(s, t.id), home ? Settlers.Gormash : null);
                (t.start, t.told, t.suspicion) = (s.day - Before, -1, t.suspicion / 2);
                t.news.Clear();
                Devourer.Afflict(s, t);
                AshKing.Afflict(s, t);
                Warden.Afflict(s, t);
                CatchUp(s, t);
            }
        }

        private static void CatchUp(PhaseOneState s, LivingTown t) => Reach(s, t, s.day);

        /// <summary>Il paese vive fino a quel giorno della partita, anche se il gruppo è altrove.</summary>
        internal static void Reach(PhaseOneState s, LivingTown t, int day)
        {
            Bind(s, t);
            var cooling = Keepsakes.Carries(s, Items.Button) ? Quicker : Cooling;
            // Un eroe con un patto dice a tutti che è una volpe.
            if (Hunt.Covered(s, t.id)) cooling = Math.Max(1, cooling / 2);
            t.town.play.guarded = s.quests.Any(q => q.id == s.errand && q.Open && q.story == Trouble.Lines && q.town == t.id);
            t.town.still.guarded = s.quests.Any(q => q.id == s.errand && q.Open && q.story == Trouble.Stone && q.town == t.id);
            while (t.town.day < day - t.start)
            {
                t.town.Pass();
                if (t.town.day % cooling == 0 && t.suspicion > 0) t.suspicion--;
            }
            t.town.Forget();
        }

        /// <summary>Finché dura il racconto di Gormash, a chi ci recita dentro non può succedere niente di definitivo. Dagna resta anche dopo.</summary>
        private static void Bind(PhaseOneState s, LivingTown t)
        {
            if (t.id != WorldTrip.Home) return;
            for (var i = 0; i < Seen.Length; i++) t.town.people[i].bound = !s.InWorld || Seen[i] == Cast.Dagna;
        }

        // ---------------------------------------------------------------- facce e nomi

        /// <summary>Chi è, come lo capisce chi mette in scena: chi a Gormash ha già una faccia tiene quella, gli altri portano con sé disegno e nome.</summary>
        public static string Voice(string town, Person p)
        {
            if (town == WorldTrip.Home && p.id < Seen.Length) return Seen[p.id];
            var g = p.female ? "f" : "m";
            return Prefix + (p.cls.Length == 0 || p.level < 3 ? $"popolano-{p.race}-{g}" : $"avv-{p.cls}-{p.race}-{g}") + ":" + p.name;
        }

        /// <summary>Il disegno di una voce; null se non è un abitante.</summary>
        public static string SpriteOf(string voice) => voice != null && voice.StartsWith(Prefix, StringComparison.Ordinal) ? voice.Substring(Prefix.Length, voice.LastIndexOf(':') - Prefix.Length) : null;
        public static string NameOf(string voice) => voice != null && voice.StartsWith(Prefix, StringComparison.Ordinal) ? voice.Substring(voice.LastIndexOf(':') + 1) : null;

        internal static Role Of(string town, Person p) => p == null ? new Role() : new Role { id = p.id, voice = Voice(town, p), name = p.name, job = p.job, race = p.race, female = p.female };

        /// <summary>Dove lo si ritrova a Gormash.</summary>
        internal static string Door(string voice) => voice == "fabbro" || voice == "erborista" || voice == "ortolana" ? voice : voice == "mugnaio" || voice == Cast.Dagna ? "mulino" : "bacheca";

        // ---------------------------------------------------------------- i fogli

        /// <summary>
        /// La sera: passano i giorni che mancano, si raccolgono le voci, e i fogli di chi se l'è cavata da solo spariscono.
        /// </summary>
        internal static void Evening(PhaseOneState s, WorldMap map, string town)
        {
            var t = Open(s, map, town);
            if (t == null) return;
            var open = Rules.Troubles(t.town);
            foreach (var q in s.quests.Where(q => q.Open && q.lived && q.town == town))
            {
                if (open.Any(x => Same(x, q))) continue;
                q.gone = q.missed = true;
                var after = Rules.Grown(t.town, q.deed).LastOrDefault(d => !d.hidden && d.text.Length > 0 && (d.cast.Contains(q.asks.id) || d.cast.Contains(q.other.id)));
                q.after = after != null ? "Ci hanno pensato loro. " + after.text : "Chi l’aveva appeso è venuto a riprenderselo, e non ha voluto dire perché.";
            }
            News(t);
            if ((Truces.Rumour(s) ?? Clashes.Rumour(s, town) ?? Devourer.Rumour(s, map, town) ?? AshKing.Rumour(s, map, town) ?? Warden.Rumour(s, map, town) ?? Ages.Rumour(s)) is { } far) t.news.Add(far);
            if (Hunt.Rumour(s, town) is { } letter) t.news.Add(letter);
        }

        // Di pozzi ce n'è uno solo: resta quello anche se intanto è arrivata la fame.
        private static bool Same(Trouble x, Quest q) => x.Kind == q.story && (Trouble.OfHim(x.Kind) || x.Deed.id == q.deed && x.Giver != null && (x.Other?.id ?? -1) == q.other.id);

        /// <summary>Le voci di stamattina: al massimo due, le più grosse da quando se n'è parlato l'ultima volta.</summary>
        private static void News(LivingTown t)
        {
            t.news.Clear();
            var fresh = t.town.deeds.Skip(Math.Max(0, t.told + 1)).Where(d => !d.hidden && d.weight >= 5 && d.kind != "spedizione" && d.day > t.town.day - 15).ToList();
            t.told = t.town.deeds.Count - 1;
            t.news.AddRange(fresh.OrderByDescending(d => Rules.OfBlight(d) || Rules.OfTale(d) || Rules.OfStill(d)).ThenByDescending(d => d.weight).ThenByDescending(d => d.id).Take(2).OrderBy(d => d.id).Select(d => d.text));
        }

        /// <summary>Chi ha le maschere sotto casa e non ha ancora appeso il suo foglio; null se non c'è nessuno.</summary>
        internal static string Urgent(PhaseOneState s, string town)
        {
            var t = Find(s, town);
            if (t == null || t.suspicion >= Shut) return null;
            var x = Rules.Troubles(t.town).Find(y => y.Kind == Trouble.Lines);
            return x == null || s.quests.Any(q => q.lived && q.town == town && q.deed == x.Deed.id) ? null : Voice(town, x.Giver);
        }

        /// <summary>Un foglio nato da un guaio vero, o null se adesso nessuno ne ha uno da appendere.</summary>
        internal static Quest Sheet(PhaseOneState s, WorldMap map, string town, Func<string, Region> toward)
        {
            var t = Find(s, town);
            if (t == null || t.suspicion >= Shut) return null;
            var open = s.quests.Where(q => q.Open && q.town == town).ToList();
            // In un paesino da conquistare i fili li tengono i mestieri: lì la gente chiede una cosa alla volta.
            var most = t.suspicion >= Wary || Villages.Unsettled(Villages.Find(s, town)) ? 1 : Sheets;
            if (open.Count(q => q.lived) >= most && Urgent(s, town) == null) return null;
            var used = s.quests.Where(q => q.lived && q.town == town).ToList();
            // Il foglio del pozzo, se nessuno l'ha preso, qualcuno lo riappende.
            var all = Rules.Troubles(t.town).Where(x => used.All(q => q.deed != x.Deed.id || Trouble.OfHim(x.Kind) && (q.gone || q.failed)) && Fits(s, town, x)).ToList();
            all.RemoveAll(x => open.Any(q => q.giver == Voice(town, x.Giver) || Story.Of(q).Fact == LifeStory.FactOf(x.Kind)));
            if (all.Count == 0) return null;
            // Prima i generi che non si sentono da un po'.
            var last = used.Skip(Math.Max(0, used.Count - 2)).Select(q => q.story).ToList();
            if (all.Any(x => !last.Contains(x.Kind))) all.RemoveAll(x => last.Contains(x.Kind) && !Trouble.OfHim(x.Kind) && x.Kind != Trouble.Lines);
            // Un guaio per genere, il più grosso: se no le vendette, che non mancano mai, coprirebbero tutto il resto.
            var heavy = all.OrderByDescending(x => x.Deed.weight).ThenByDescending(x => x.Deed.id).GroupBy(x => x.Kind).Select(g => g.First()).ToList();
            // Se nessuno può più bere, il resto aspetta.
            var y = heavy.Find(x => x.Kind == Trouble.Lines) ?? heavy.Find(x => Trouble.OfHim(x.Kind)) ?? heavy[s.dice.Range(0, heavy.Count)];
            var story = LifeStory.Find(y.Kind);
            var place = story.Places[s.dice.Range(0, story.Places.Length)];
            var q1 = new Quest
            {
                id = Quests.Prefix + (s.quests.Count + 1), story = y.Kind, town = town, giver = Voice(town, y.Giver), place = place, born = s.day, blame = story.Blames[0], lived = true,
                deed = y.Deed.id, asks = Of(town, y.Giver), other = Of(town, y.Other), third = Of(town, y.Third), sum = y.Sum, what = y.Kind == Trouble.Threat ? t.town.threat.the : y.Kind == Trouble.Missing ? t.town.trips.First(r => r.deed == y.Deed.id).goal : ""
            };
            var way = toward(place);
            if (way != null) (q1.toward, q1.towardName) = (way.Id, way.Name);
            if (y.Kind == Trouble.Well && Devourer.Returned(s, town)) q1.what = LifeWell.Again;
            Quests.Weigh(s, q1);
            if (q1.what == LifeWell.Again) q1.force *= Devourer.Ready;
            if (Lord(q1.story) != null && (Truces.On(s, town) || Clashes.On(s, town))) q1.force *= Truces.Unready;
            return q1;
        }

        /// <summary>Contro quale Lord è questo foglio; null se è un guaio come gli altri.</summary>
        internal static string Lord(string story) => Trouble.OfHim(story) ? Rivals.Hunger : story == Trouble.Lines ? Rivals.Ash : story == Trouble.Stone ? Rivals.Stone : null;

        /// <summary>Durante il racconto il capo e Dagna hanno già la loro parte; dopo la conquista il capo di prima non chiede più niente a nessuno.</summary>
        private static bool Fits(PhaseOneState s, string town, Trouble x)
        {
            if (town != WorldTrip.Home) return true;
            bool Busy(Person p) => p != null && (p.id == 0 || !s.InWorld && Seen.Length > p.id && Seen[p.id] == Cast.Dagna);
            return !Busy(x.Giver) && !Busy(x.Other);
        }

        /// <summary>Il lavoro è finito: quello che hanno deciso entra nella vita del paese. Se l'ha suggerito la patrona, è un piano che comincia.</summary>
        /// <param name="aimed">Il finale l'aveva suggerito la patrona.</param>
        internal static void Finish(PhaseOneState s, Quest q, int end, bool aimed)
        {
            var t = Find(s, q.town);
            var x = t == null ? null : Rules.Troubles(t.town).FirstOrDefault(y => Same(y, q));
            if (Trouble.OfHim(q.story)) Devourer.Settle(s, q, end);
            if (q.story == Trouble.Lines) AshKing.Settle(s, q, end);
            if (q.story == Trouble.Stone) s.Remember(Warden.Known);
            if (Lord(q.story) is { } lord && end != LifeStory.Dark) Truces.Break(s, lord, q.town);
            if (x == null) return;
            var d = Rules.Settle(t.town, x, end, s.WithNello ? "Fosco e gli altri" : "Fosco e Ottavia");
            // Il rumore del gruppo si sente: la prossima notte la statua guarda la loro finestra.
            if (q.story != Trouble.Stone && !t.town.still.stopped) Rules.Plant(t.town, d, end == LifeStory.Dark);
            if (end == (q.story == Trouble.Stone ? 0 : LifeStory.Dark)) Warden.Watch(s, t);
            t.told = Math.Max(t.told, d.id);
            s.notes.Add(d.text);
            if (!aimed) return;
            s.plots.Add(new Plot { town = q.town, title = Story.Of(q).Title, deed = d.id, aim = end, day = s.day, due = s.day + s.dice.Range(Plots.Soonest, Plots.Latest + 1) });
        }
    }

    /// <summary>I piani della patrona: cominciano con un sussurro, li portano avanti gli abitanti, e finiscono bene o male senza chiederle il permesso.</summary>
    public static class Plots
    {
        /// <summary>Dopo quanti giorni si tirano le somme, e quanto si aspetta ancora se non è successo niente.</summary>
        public const int Soonest = 9, Latest = 16, More = 14;
        /// <summary>Quanti giorni passano prima che il sogno offra di nuovo di scegliere un finale: non tutte le notti.</summary>
        public const int Pause = 3;

        public static IEnumerable<Plot> Growing(PhaseOneState s) => s.plots.Where(p => !p.over);
        /// <summary>Stanotte la patrona può dire anche come finire il lavoro.</summary>
        internal static bool Ready(PhaseOneState s) => s.plots.All(p => p.dreamt || s.day - p.day >= Pause);

        /// <summary>Ogni tanto si guarda se qualcosa è maturo, anche lontano da lì: il paese vive fino a quel giorno.</summary>
        internal static void Ripen(PhaseOneState s)
        {
            if (s.plots.Count == 0) return;
            foreach (var p in Growing(s).Where(p => p.due <= s.day).ToList())
            {
                var t = Residents.Find(s, p.town);
                // Se stanno lavorando proprio lì si aspetta che tornino: il guaio di cui si occupano non deve muoversi sotto i loro piedi.
                if (t == null || s.quests.Any(q => q.id == s.errand && q.Open && q.lived && q.town == p.town)) continue;
                Residents.Reach(s, t, p.due);
                if (p.dreamt && !p.begun) Sleepers.Begin(s, t, p);
                else Close(s, t, p);
            }
        }

        private static void Close(PhaseOneState s, LivingTown t, Plot p)
        {
            var grown = Rules.Grown(t.town, p.deed);
            var (bad, good) = Rules.Weigh(grown);
            var dark = p.aim == LifeStory.Dark;
            // Un agguato o una partenza sono già un raccolto, anche se piccolo: per rovinarlo serve che ne nasca qualcosa di buono.
            var root = t.town.deeds[p.deed];
            if (dark) bad += Rules.Weigh(new[] { root }).bad / 2;
            var most = grown.Where(d => d.weight >= 3 && d.text.Length > 0).OrderByDescending(d => d.weight).ThenBy(d => d.id).FirstOrDefault() ?? (dark && root.text.Length > 0 ? root : null);
            // Un consiglio buono non deve fare rumore: se alla fine non è successo niente di male ha tenuto, e non è poco.
            var held = !dark && p.late && bad <= good;
            if (!held && (bad == good || most == null))
            {
                if (!p.late)
                {
                    (p.late, p.due) = (true, p.due + More);
                    return;
                }
                (p.over, p.told) = (true, "Non è successo niente. Il filo si è seccato da solo.");
                s.notes.Add($"{(p.dreamt ? "Il piano" : "Il sussurro su")} «{p.title}» si è spento. {p.told}");
                return;
            }
            p.over = true;
            p.result = held || bad > good == dark ? 1 : -1;
            p.told = held && (most == null || bad == good) ? $"A {t.town.name} non ne parla più nessuno. È così che finiscono le cose finite bene." : most.text;
            var power = 0;
            if (p.result > 0)
            {
                power = dark ? 3 + Math.Min(3, bad / 8) : 2;
                s.power += power;
                if (p.dreamt && !dark) t.suspicion = Math.Max(0, t.suspicion - 1);
                else if (!dark) s.devotion = Math.Min(10, s.devotion + 1);
                else t.suspicion = Math.Min(Residents.Full, t.suspicion + 1);
            }
            else
            {
                power = Math.Min(s.power, 1);
                s.power -= power;
                if (!dark && !p.dreamt) s.devotion = Math.Max(-10, s.devotion - 1);
                t.suspicion = Math.Min(Residents.Full, t.suspicion + (dark ? 3 : 1));
            }
            if (p.dreamt)
            {
                s.notes.Add($"Il piano «{p.title}» {(p.result > 0 ? "ha dato i suoi frutti" : "ti si è rivoltato contro")}. {p.told} " + (p.result > 0 ? $"A te tornano {power} di Potere" + (dark ? "" : $", e a {t.town.name} sono tutti un po’ più tranquilli")
                    : (power > 0 ? "Perdi 1 di Potere, e " : "Per fortuna Potere da perdere non ne avevi, ma ") + $"a {t.town.name} qualcuno fa domande"));
                return;
            }
            s.notes.Add(p.result > 0
                ? $"Il sussurro su «{p.title}» ha preso. {p.told} A te tornano {power} di Potere" + (dark ? "" : ", e Fosco si fida un po’ di più")
                : $"Il sussurro su «{p.title}» ti si è rivoltato contro. {p.told} " + (power > 0 ? "Perdi 1 di Potere, e " : "Per fortuna Potere da perdere non ne avevi, ma ") + (dark ? $"a {t.town.name} qualcuno fa domande" : "Fosco si fida un po’ meno"));
        }
    }
}
