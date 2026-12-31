using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Una missione nata dal generatore, com'è salvata: la verità scelta, chi ne soffre, dove succede e chi ne ha avuto la colpa.
    /// Le parole e i finali stanno nel suo <see cref="Story"/>.
    /// </summary>
    [Serializable]
    public sealed class Quest
    {
        public string id = "";
        /// <summary>Quale verità è (<see cref="Story.Truth"/>).</summary>
        public string story = "";
        /// <summary>Il luogo abitato in cui è nata, e il luogo vero della mappa verso cui si va.</summary>
        public string town = "", toward = "", towardName = "";
        /// <summary>Chi chiede aiuto, il luogo 3D, e a chi dà la colpa la gente.</summary>
        public string giver = "", place = "", blame = "";
        /// <summary>Il giorno in cui è comparso il foglio, e quanto è peggiorata da allora.</summary>
        public int born, worse;
        /// <summary>Quanto sono forti i nemici, deciso quando è nata: se il gruppo cresce diventa più facile.</summary>
        public float force = 1;
        public bool done, gone;
        /// <summary>È finita, ma male.</summary>
        public bool failed;
        /// <summary>Le prove tirate finora (vedi <see cref="Checks"/>), e se hanno trovato una strada più corta per tornare.</summary>
        public List<Check> checks = new List<Check>();
        public bool shortcut;
        /// <summary>È sparito dalla bacheca, e la mattina dopo se ne accorgono.</summary>
        public bool missed;

        /// <summary>L'ha scoperta un ragno (<see cref="Scouts"/>), e sa già dove guardare: è un po' più facile, e non invecchia finché non arrivano.</summary>
        public bool whispered;
        /// <summary>Il foglio è appeso a un filo: finito il lavoro incontrano questo candidato (<see cref="Candidates"/>).</summary>
        public string meets = "";
        /// <summary>È troppo grosso per un gruppo solo (vedi <see cref="Joint"/>).</summary>
        public bool big;

        /// <summary>
        /// È nata da un guaio vero di un abitante (<see cref="Residents"/>): il fatto da cui viene, chi chiede, chi c'è dietro, un terzo se c'entra,
        /// le monete e la cosa di cui si parla.
        /// </summary>
        public bool lived;
        public int deed, sum;
        public Role asks = new Role(), other = new Role(), third = new Role();
        public string what = "";
        /// <summary>Com'è andata a finire, se ci hanno pensato loro.</summary>
        public string after = "";

        public bool Open => !done && !gone;
    }

    /// <summary>Come la pensa del gruppo qualcuno che ha chiesto aiuto.</summary>
    [Serializable]
    public sealed class Regard
    {
        public string who = "";
        public int value;
    }

    /// <summary>
    /// Il generatore: parte dalla verità e costruisce l'apparenza dopo, così gli indizi tornano sempre. Tiene la bacheca del luogo in cui si
    /// trovano, e fa peggiorare i problemi che nessuno prende. Le missioni con un filo le propone il gruppo (<see cref="Silk"/>).
    /// </summary>
    public static class Quests
    {
        /// <summary>Come cominciano i nomi delle missioni generate.</summary>
        internal const string Prefix = "foglio-";
        /// <summary>Quanti fogli ci sono in bacheca.</summary>
        public const int Sheets = 3;
        /// <summary>Dopo quanti giorni un problema ignorato peggiora, e dopo quanti nessuno chiede più aiuto.</summary>
        public const int WorseAfter = 4, GoneAfter = 8;
        /// <summary>Quante verità diverse passano prima di risentire la stessa.</summary>
        private const int Memory = 7;
        /// <summary>Quanta strada si fa al massimo per un lavoro, in unità di mappa.</summary>
        private const float Reach = 0.8f * WorldTrip.DayWalk;
        /// <summary>E quello che si fa se è a due passi.</summary>
        private const float CloseBy = 0.25f * WorldTrip.DayWalk;
        /// <summary>Quanto è più facile un lavoro di cui un ragno ha già visto i colpevoli.</summary>
        private const float Easier = 0.3f;
        /// <summary>Quando comincia un lavoro che si fa di notte.</summary>
        private const float NightFalls = 21;

        /// <summary>Dove si trovano: a Gormash finché dura il racconto, poi dove li porta la strada.</summary>
        public static string Town(PhaseOneState s) => s.InWorld ? s.world.at : WorldTrip.Home;

        public static IEnumerable<Quest> Here(PhaseOneState s) => s.quests.Where(q => q.Open && q.town == Town(s));
        public static Quest Find(PhaseOneState s, string id) => s.quests.Find(q => q.id == id);

        public static int RegardOf(PhaseOneState s, string giver) => s.regards.Find(r => r.who == Town(s) + "/" + giver)?.value ?? 0;

        internal static void Like(PhaseOneState s, string town, string giver, int by)
        {
            if (by == 0) return;
            var who = town + "/" + giver;
            var r = s.regards.Find(x => x.who == who);
            if (r == null) s.regards.Add(r = new Regard { who = who });
            r.value = Math.Max(-3, Math.Min(3, r.value + by));
        }

        // ---------------------------------------------------------------- la bacheca

        /// <summary>La sera la bacheca si aggiorna, una volta al giorno: i fogli vecchi peggiorano o spariscono, quelli nuovi riempiono i posti.</summary>
        public static void Refresh(PhaseOneState s, WorldMap map)
        {
            if (s.boardDay == s.day && s.boardTown == Town(s)) return;
            (s.boardDay, s.boardTown) = (s.day, Town(s));
            foreach (var q in s.quests) q.missed = false;
            Truces.Tick(s, map);
            Clashes.Tick(s, map);
            Devourer.Tick(s, map);
            AshKing.Tick(s, map);
            Warden.Tick(s, map);
            Residents.Evening(s, map, Town(s));
            Keepsakes.Evening(s, Town(s));
            foreach (var q in Here(s).ToList())
            {
                if (q.whispered && q.born == 0) q.born = s.day;
                var age = s.day - q.born;
                if (age >= GoneAfter)
                {
                    q.gone = q.missed = true;
                    Like(s, q.town, q.giver, -1);
                    s.notes.Add($"Nessuno ha risposto al foglio «{Story.Of(q).Title}»");
                }
                else if (age >= WorseAfter && q.worse == 0)
                {
                    q.worse = 1;
                    q.force *= 1.15f;
                }
            }
            // Chi ha cinque giorni di tempo non aspetta che si liberi un posto: copre un foglio suo, o il più vecchio.
            if (Residents.Urgent(s, Town(s)) is { } giver && Here(s).Where(q => q.id != s.errand && !q.big && q.meets.Length == 0).OrderByDescending(q => q.giver == giver).ThenBy(q => q.born).FirstOrDefault() is { } under && (under.giver == giver || Here(s).Count() >= Sheets)) under.gone = true;
            for (var left = Sheets - Here(s).Count(); left > 0; left--)
            {
                var q = Residents.Sheet(s, map, Town(s), place => Toward(map, Town(s), place, s.dice)) ?? Invent(s, map);
                if (q == null) break;
                s.quests.Add(q);
            }
            Candidates.Hang(s, map);
            Joint.Hang(s, map);
        }

        /// <summary>Quanti lavori prendono in un luogo prima di aver voglia di ripartire: più è grande, più c'è da fare.</summary>
        internal static int Enough(Region r) => r.SiteType == "capitale" ? 3 : WorldTrip.IsCity(r) ? 2 : 1;

        /// <summary>La tappa che comincia quando finisce una giornata: a Gormash, se la borsa è vuota, un giorno di lavoretti; se no la bacheca.</summary>
        public static string Next(PhaseOneState s) => s.InWorld ? Steps.Mondo : s.threads.Contains(Beast.PoacherThread) && s.potions < OddJobs.Potions ? Steps.MattinaLavori : Steps.Bacheca;

        /// <summary>
        /// La giornata a Gormash è finita. Rende la tappa che comincia: in città dormono e sognano sempre. Nel resto del mondo ci pensa
        /// <see cref="WorldTrip.Stay"/>: tornati da un lavoro, la prossima notte dormono di nuovo. Se sono pronti per una missione con un filo, prima ne parlano (<see cref="Silk.Propose"/>).
        /// </summary>
        public static string EndOfDay(PhaseOneState s)
        {
            if (s.rite.passing.Length > 0) return Steps.Incontro;
            var next = Next(s);
            if (next == Steps.Bacheca && Silk.Propose(s)) return Steps.SeraFilo;
            if (next == Steps.Mondo)
            {
                s.world.slept = false;
                return next;
            }
            return Rest.InTown(s, next, next == Steps.Bacheca ? Steps.SognoFogli : Steps.SognoRiposo);
        }

        /// <summary>A Gormash la giornata comincia di mattina: se non hanno dormito, la notte è passata in locanda e basta.</summary>
        public static void Dawn(PhaseOneState s)
        {
            if (!s.InWorld) Clock.Until(s, TownDay.MorningHour);
        }

        /// <summary>Guardano la bacheca da svegli, senza averne sognato i fogli.</summary>
        public static void Look(PhaseOneState s, WorldMap map)
        {
            if (s.sheetsDreamt) return;
            Errands.Clear(s);
            Refresh(s, map);
        }

        // ---------------------------------------------------------------- inventare

        /// <summary>
        /// Un problema nuovo. Scarta le verità sentite da poco, un fatto uguale a uno già in bacheca e chi ha già un foglio appeso. Null se non
        /// resta niente di buono.
        /// </summary>
        public static Quest Invent(PhaseOneState s, WorldMap map) => Invent(s, map, Town(s), false);

        /// <param name="whispered">L'ha sentita un ragno, prima che ci arrivi il gruppo.</param>
        internal static Quest Invent(PhaseOneState s, WorldMap map, string town, bool whispered)
        {
            // In un paesino chi è già legato a un filo non ha altro da chiedere.
            var village = Villages.Find(s, town);
            var open = s.quests.Where(q => q.Open && q.town == town).ToList();
            var stories = new List<Story>();
            for (var memory = Memory; memory >= 0 && stories.Count == 0; memory--)
            {
                var heard = s.quests.Skip(Math.Max(0, s.quests.Count - memory)).Select(q => q.story).ToList();
                stories = Story.All.Where(t => !heard.Contains(t.Truth) && t.Fits(s) && open.All(q => Story.Of(q).Fact != t.Fact)).ToList();
            }
            if (stories.Count == 0) return null;
            var story = stories[s.dice.Range(0, stories.Count)];
            var givers = Folk.Of(town).Where(f => story.Suits(f) && open.All(q => q.giver != f.Id) && !(village != null && village.threads.Contains(f.Id))).ToList();
            if (givers.Count == 0) return null;
            var places = story.Places;
            var q1 = new Quest
            {
                id = Prefix + (s.quests.Count + 1), story = story.Truth, town = town, giver = givers[s.dice.Range(0, givers.Count)].Id,
                place = places[s.dice.Range(0, places.Length)], born = whispered ? 0 : s.day, whispered = whispered
            };
            q1.blame = Blame(s, story);
            var toward = Toward(map, town, q1.place, s.dice);
            if (toward != null) (q1.toward, q1.towardName) = (toward.Id, toward.Name);
            Weigh(s, q1);
            return q1;
        }

        /// <summary>Quanto è difficile, deciso quando nasce.</summary>
        internal static void Weigh(PhaseOneState s, Quest q)
        {
            // Di solito sono alla loro portata; ogni tanto uno è comodo, uno fa paura, e uno conviene lasciarlo lì finché non crescono.
            var roll = s.dice.NextDouble();
            var target = roll < 0.35 ? 1.75f : roll < 0.8 ? 1.25f : roll < 0.95 ? 0.85f : 0.55f;
            if (q.whispered) target += Easier;
            q.force = Story.Of(q).ForceFor(s, target);
        }

        /// <summary>A chi dà la colpa la gente. Se a Gormash hanno rimesso in piedi l'orsa, è sempre stata lei.</summary>
        private static string Blame(PhaseOneState s, Story t)
        {
            var all = t.Blames.ToList();
            if (!s.InWorld && s.threads.Contains(Beast.PoacherThread) && Beast.Result(s) == Beast.Ending.Heal && t.Fact != Fact.Haunted) all.Add("orsa");
            return all[s.dice.Range(0, all.Count)];
        }

        /// <summary>Un luogo vero in fondo a una strada che parte da qui, il più adatto a quello che è successo.</summary>
        private static Region Toward(WorldMap map, string town, string place, SavedDice dice)
        {
            if (map == null) return null;
            var near = map.Neighbors(town).Where(id => !map.IsSeaRoad(town, id)).Select(map.Get).Where(r => r != null).OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
            bool Suits(Region r) => place == "santuario" ? !r.Inhabited && !r.IsRestStop : place == "pascoli" ? r.SiteType == "villaggio" || r.SiteType == "capanna" : place == "bosco" ? r.SiteType == "capanna" || r.SiteType == "accampamento" : r.Inhabited;
            var good = near.Where(Suits).ToList();
            if (good.Count == 0) good = near;
            return good.Count == 0 ? null : good[dice.Range(0, good.Count)];
        }

        /// <summary>
        /// La strada del lavoro in corso, all'andata o al ritorno, sulla mappa del mondo. Se il posto non è verso nessun luogo è a due passi: si fa un
        /// pezzetto della strada più vicina (su un'isola, quella del porto).
        /// </summary>
        public static StoryLeg Leg(PhaseOneState s, WorldMap map)
        {
            var errand = Errands.Of(s);
            if (errand == null) return null;
            var back = s.step == Steps.DalLavoro;
            var home = Town(s);
            var leg = StoryRoad.For(errand.Walk);
            string b;
            float far;
            if (leg != null) (b, far) = (leg.B, leg.To);
            else
            {
                var q = Find(s, s.errand);
                b = q?.toward ?? "";
                var near = b.Length == 0 || map.Get(b) == null;
                if (near) b = map.Neighbors(home).OrderBy(id => map.IsSeaRoad(home, id)).ThenBy(id => WorldMap.Distance(map.Get(home), map.Get(id))).ThenBy(id => id, StringComparer.Ordinal).FirstOrDefault();
                if (b == null) return null;
                far = Math.Min(0.9f, (near ? CloseBy : Reach) / map.PathLength(map.Path(home, b)));
            }
            var town = map.Get(home).Name;
            return back
                ? new StoryLeg
                {
                    Step = s.step, Next = Steps.RitornoLavoro, A = home, B = b, From = far, To = 0, Arrive = home == WorldTrip.Home ? TownDay.HomeHour : 0, Title = $"Ritorno a {town}",
                    Text = "Tornano a raccontare com’è andata. Fosco prova le parole ad alta voce, e a ogni curva le cambia.",
                    Waiting = $"{town} è già in vista. Si fermano fuori, a mettersi d’accordo su cosa dire."
                }
                : new StoryLeg
                {
                    Step = s.step, Next = Steps.Lavoro, A = home, B = b, To = far, Arrive = errand.ByNight ? NightFalls : 0, Title = errand.Title, Text = errand.OnTheWay(s),
                    Waiting = "Aspettano che faccia buio. Fosco propone di aspettare anche che faccia di nuovo giorno."
                };
        }
    }

    /// <summary>Chi può chiedere aiuto, con le parole che servono per nominarlo: chi gli può sparire e cosa gli possono rubare.</summary>
    public sealed class Folk
    {
        public string Id, The, Of_, To;
        /// <summary>Dove lo si ritrova a Gormash (<see cref="TownPlace.Id"/>).</summary>
        public string Door = "bacheca";
        /// <summary>Chi gli è sparito: «il nipote», e se è una ragazza.</summary>
        public string Kin;
        public bool KinFem;
        /// <summary>Cosa gli hanno rubato, e se è femminile.</summary>
        public string Thing;
        public bool ThingFem;

        private static readonly Folk[] All =
        {
            new Folk { Id = "oste", The = "l’oste", Of_ = "dell’oste", To = "all’oste", Kin = "il nipote", Thing = "la botte buona", ThingFem = true },
            new Folk { Id = "fabbro", The = "il fabbro", Of_ = "del fabbro", To = "al fabbro", Door = "fabbro", Kin = "la figlia", KinFem = true, Thing = "l’incudine piccola", ThingFem = true },
            new Folk { Id = "erborista", The = "l’erborista", Of_ = "dell’erborista", To = "all’erborista", Door = "erborista", Kin = "l’allieva", KinFem = true, Thing = "il baule delle erbe" },
            new Folk { Id = "ortolana", The = "l’ortolana", Of_ = "dell’ortolana", To = "all’ortolana", Door = "ortolana", Kin = "la sorella piccola", KinFem = true, Thing = "la carriola", ThingFem = true },
            new Folk { Id = "mugnaio", The = "il mugnaio", Of_ = "del mugnaio", To = "al mugnaio", Door = "mulino", Kin = "il cugino", Thing = "il sacco delle monete" },
            new Folk { Id = Cast.Shepherd, The = "il pastore", Of_ = "del pastore", To = "al pastore", Kin = "il figlio", Thing = "l’ariete" },
            new Folk { Id = "mercante", The = "il mercante", Of_ = "del mercante", To = "al mercante", Kin = "il figlio", Thing = "il cofanetto" },
            new Folk { Id = Cast.Trader, The = "la carovaniera", Of_ = "della carovaniera", To = "alla carovaniera", Kin = "la nipote", KinFem = true, Thing = "la cassa del sale", ThingFem = true }
        };

        public static Folk Find(string id) => Array.Find(All, f => f.Id == id) ?? All[0];
        /// <summary>A Gormash il mugnaio ha già avuto la sua storia, e il pastore bussa quando tocca a lui; altrove c'è chiunque.</summary>
        public static IEnumerable<Folk> Of(string town) => town == WorldTrip.Home ? All.Where(f => f.Id != Cast.Shepherd && f.Id != Cast.Trader) : All;
    }
}
