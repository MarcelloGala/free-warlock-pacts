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
        /// <summary>È sparito dalla bacheca, e la mattina dopo se ne accorgono.</summary>
        public bool missed;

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
    /// trovano, fa peggiorare i problemi che nessuno prende, e dice quando arriva una delle missioni scritte a mano.
    /// </summary>
    public static class Quests
    {
        /// <summary>Come cominciano i nomi delle missioni generate.</summary>
        internal const string Prefix = "foglio-";
        /// <summary>Quanti fogli ci sono in bacheca, contando quelli scritti a mano.</summary>
        public const int Sheets = 3;
        /// <summary>Dopo quanti giorni un problema ignorato peggiora, e dopo quanti nessuno chiede più aiuto.</summary>
        public const int WorseAfter = 4, GoneAfter = 8;
        /// <summary>Quante verità diverse passano prima di risentire la stessa.</summary>
        private const int Memory = 7;
        /// <summary>Quanta strada si fa al massimo per un lavoro, in unità di mappa.</summary>
        private const float Reach = 0.8f * WorldTrip.DayWalk;
        /// <summary>E quello che si fa se è a due passi.</summary>
        private const float CloseBy = 0.25f * WorldTrip.DayWalk;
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
            foreach (var q in Here(s).ToList())
            {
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
            Post(s);
            if (Errands.ChiefCalls(s) && s.calledOn == 0) s.calledOn = s.day;
            for (var left = Sheets - Waiting(s).Count() - Here(s).Count(); left > 0; left--)
            {
                var q = Invent(s, map);
                if (q == null) break;
                s.quests.Add(q);
            }
        }

        /// <summary>I fogli della seta appesi e non ancora presi. Dopo il capo non li prende più nessuno.</summary>
        internal static IEnumerable<string> Waiting(PhaseOneState s) => s.InWorld ? Enumerable.Empty<string>() : s.posted.Where(id => !s.threads.Contains(id));

        /// <summary>Quanti lavori prendono in un luogo prima di aver voglia di ripartire: più è grande, più c'è da fare.</summary>
        internal static int Enough(Region r) => r.SiteType == "capitale" ? 3 : WorldTrip.IsCity(r) ? 2 : 1;

        /// <summary>
        /// Le missioni scritte a mano non arrivano una dietro l'altra: tra l'una e l'altra c'è sempre almeno un lavoro qualunque, e se ne appende
        /// una alla volta. Una volta appesa resta lì finché non la prendono.
        /// </summary>
        private static void Post(PhaseOneState s)
        {
            if (s.InWorld || !s.WithNello || s.sinceSilk < 1 || Waiting(s).Any()) return;
            var next = Errands.All.Where(e => !s.threads.Contains(e.Id)).ToList();
            if (next.Count == 0) return;
            var one = next[s.dice.Range(0, next.Count)];
            s.posted.Add(one.Id);
            s.postedOn = s.day;
        }

        /// <summary>La tappa che comincia quando a Gormash finisce una giornata: un altro foglio, oppure qualcuno che bussa.</summary>
        public static string Next(PhaseOneState s)
        {
            if (s.InWorld) return Steps.Mondo;
            if (!s.WithNello) return s.sinceSilk < 1 ? Steps.Bacheca : Steps.Mattina;
            return s.potions < OddJobs.Potions ? Steps.MattinaLavori : Steps.Bacheca;
        }

        /// <summary>
        /// La giornata a Gormash è finita. Rende la tappa che comincia: un riposo, se sono feriti, oppure la mattina dopo, passata la notte in locanda
        /// senza sogni.
        /// </summary>
        public static string EndOfDay(PhaseOneState s)
        {
            var next = Next(s);
            return next == Steps.Mondo ? next : Rest.Stop(s, next, next == Steps.Bacheca ? Steps.SognoFogli : Steps.SognoRiposo);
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
        public static Quest Invent(PhaseOneState s, WorldMap map)
        {
            var town = Town(s);
            var open = Here(s).ToList();
            var stories = new List<Story>();
            for (var memory = Memory; memory >= 0 && stories.Count == 0; memory--)
            {
                var heard = s.quests.Skip(Math.Max(0, s.quests.Count - memory)).Select(q => q.story).ToList();
                stories = Story.All.Where(t => !heard.Contains(t.Truth) && t.Fits(s) && open.All(q => Story.Of(q).Fact != t.Fact)).ToList();
            }
            if (stories.Count == 0) return null;
            var story = stories[s.dice.Range(0, stories.Count)];
            var givers = Folk.Of(town).Where(f => story.Suits(f) && open.All(q => q.giver != f.Id)).ToList();
            if (givers.Count == 0) return null;
            var places = story.Places;
            var q1 = new Quest
            {
                id = Prefix + (s.quests.Count + 1), story = story.Truth, town = town, giver = givers[s.dice.Range(0, givers.Count)].Id,
                place = places[s.dice.Range(0, places.Length)], born = s.day
            };
            q1.blame = Blame(s, story);
            var toward = Toward(map, town, q1.place, s.dice);
            if (toward != null) (q1.toward, q1.towardName) = (toward.Id, toward.Name);
            // Di solito sono alla loro portata; ogni tanto uno è comodo, uno fa paura, e uno conviene lasciarlo lì finché non crescono.
            var roll = s.dice.NextDouble();
            var target = roll < 0.35 ? 1.75f : roll < 0.8 ? 1.25f : roll < 0.95 ? 0.85f : 0.55f;
            q1.force = Story.Of(q1).ForceFor(s, target);
            return q1;
        }

        /// <summary>A chi dà la colpa la gente. Se a Gormash hanno rimesso in piedi l'orsa, è sempre stata lei.</summary>
        private static string Blame(PhaseOneState s, Story t)
        {
            var all = t.Blames.ToList();
            if (!s.InWorld && s.WithNello && Beast.Result(s) == Beast.Ending.Heal && t.Fact != Fact.Haunted) all.Add("orsa");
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
