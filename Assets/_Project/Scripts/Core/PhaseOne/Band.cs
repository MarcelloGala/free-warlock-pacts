using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un compagno preso alla gilda: chi è (<see cref="Guild"/>) e quanta vita ha.</summary>
    [Serializable]
    public sealed class Mate
    {
        public string id = "";
        public int hp;
        /// <summary>Quando è arrivato, quanti lavori hanno fatto insieme, e il suo desiderio: come per i compagni di Fosco (<see cref="Companion"/>).</summary>
        public int since, jobs, hints, hintDay, rolled;
        public bool news;
        public string bye = "";
        public int byeDay, byeJobs;
    }

    /// <summary>Il gruppo di un warlock dopo Fosco: cosa sta facendo, dov'è, e con chi. Si salva con il suo patto (<see cref="PactedState"/>).</summary>
    [Serializable]
    public sealed class BandState
    {
        /// <summary>Uno dei nomi in <see cref="Bands"/>; vuoto = il gruppo non è ancora nato.</summary>
        public string phase = "";
        /// <summary>Che ora è per loro, e quando sono cominciati e finiscono quello che fanno, in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public float clock, since, until;
        /// <summary>Da quanti secondi veri aspettano che la patrona li guardi.</summary>
        public float waited;
        /// <summary>La strada tra due città, o quella verso il lavoro.</summary>
        public List<string> route = new List<string>();
        /// <summary>Quale lavoro, quanti ne hanno fatti in questa città, e quanti ne hanno portati a termine in tutto.</summary>
        public int job = -1, jobs, wins;
        /// <summary>Quanta vita ha il warlock.</summary>
        public int hp;
        public List<Mate> mates = new List<Mate>();
        /// <summary>La roba, le monete e le pozioni di ognuno: con le stesse regole del gruppo di Fosco (<see cref="Market"/>).</summary>
        public List<Kit> kits = new List<Kit>();
        /// <summary>Chi è morto: alla gilda non si trova più.</summary>
        public List<string> fallen = new List<string>();
        /// <summary>Chi aspetta in locanda mentre uno della gilda è al suo posto per un lavoro; chi sta salutando; chi si presenta per un posto vuoto.</summary>
        public List<Mate> resting = new List<Mate>();
        public string stand = "", leaving = "";
        public List<string> offered = new List<string>();
        /// <summary>L'ultimo addio, e quanti amici hanno lasciato un ricordo.</summary>
        public int lastBye, keepsakes;
        /// <summary>I segni lasciati dalle suppliche pagate (<see cref="Bands.Marks"/>).</summary>
        public List<string> marks = new List<string>();
        /// <summary>L'ordine dato prima dello scontro: 0 = comincia tu, 1 = un filo in più, -1 = niente.</summary>
        public int order = -1;
        /// <summary>Com'è andata la prova prima dello scontro: 1 = sono arrivati bene, -1 = li hanno visti, 0 = niente.</summary>
        public int luck;
        /// <summary>Quante notti e quanti lavori ha visto: per non ripetere le stesse frasi.</summary>
        public int nights;
        /// <summary>Il lavoro è andato male: tornano a mani vuote.</summary>
        public bool failed;
        /// <summary>Lo scontro di adesso non è un lavoro: li hanno trovati gli eroi (vedi <see cref="Hunt"/>).</summary>
        public bool hunted;
        /// <summary>La loro giornata nella città in cui sono (vedi <see cref="Routine"/>).</summary>
        public TownLife life = new TownLife();
    }

    /// <summary>
    /// Il secondo gruppo. Parte da una città maggiore, trova i compagni alla gilda, prende lavori leggeri e ogni tanto cambia città. Vive con l'orologio:
    /// chi non lo guarda lo lascia fare. I momenti da vedere (il sogno, la scelta prima dello scontro, lo scontro) aspettano un poco, poi si risolvono
    /// da soli. Se cade tutto il gruppo la patrona può pagare la supplica; se non paga, è finita davvero. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Bands
    {
        /// <summary>Le fasi: in locanda fino a sera, il sogno, il sonno, la strada tra due città, l'andata, la scelta, lo scontro, il ritorno, la supplica.</summary>
        public const string Rest = "locanda", Dream = "sogno", Sleep = "sonno", Travel = "viaggio", Out = "andata", Ask = "scelta", Fight = "scontro", Home = "ritorno", Plea = "supplica", Siege = "assedio", Bye = "addio", Pick = "gilda", Together = "insieme";

        /// <summary>Quanti compagni prende, quanti lavori fa prima di cambiare città, e quante ore dura la strada verso il lavoro.</summary>
        public const int Mates = 2, JobsPerCity = 2;
        private const int NearHours = 3, FarHours = 7;
        /// <summary>Quanti secondi veri aspetta un momento da vedere, e quanto resta aperta una supplica (in ore, e comunque almeno questi secondi).</summary>
        public const float Patience = 14, PleaHours = 24, PleaPatience = 30;
        /// <summary>Il Potere di un lavoro riuscito, e quanti ce ne vogliono per salire di livello. Non supera mai Fosco.</summary>
        public const int Pay = 1, WinsPerLevel = 3;
        /// <summary>Le monete a testa per un lavoro: come quelle del gruppo di Fosco.</summary>
        private static int Fee(int level) => 3 + 2 * level;
        /// <summary>Quante volte su cento muore un compagno rimasto a terra in uno scontro vinto.</summary>
        private const int Mortal = 20;
        /// <summary>Con «Comincia tu» i nemici partono con questa parte della vita; con un filo in più il warlock ha questa vita in più per livello. Se la prova va bene i nemici ne hanno un po' meno, se va male di più.</summary>
        private const float Surprised = 0.7f, Caught = 0.95f, Awake = 1.15f;
        private const int Lent = 3;
        /// <summary>L'obbligo in più dopo una supplica pagata.</summary>
        public const int Debt = 2;
        private const float DreamAt = 22, LateUntil = 5, LeaveAt = 9;

        /// <summary>Quanto costa salvarli: pochissimo fino al livello 5, poi sale piano.</summary>
        public static int PleaCost(PactedState p) => PleaCost(p.level);
        public static int PleaCost(int level) => level <= 5 ? 1 : level - 3;

        /// <summary>Ha firmato, ed è ancora vivo.</summary>
        public static PactedState Find(PhaseOneState s, string who) => s.pacted.Find(p => p.who == who && !p.dead);
        public static IEnumerable<PactedState> Living(PhaseOneState s) => s.pacted.Where(p => !p.dead);

        /// <summary>È un momento da vedere: se la patrona lo guarda si gioca, se no dopo un poco va da solo.</summary>
        public static bool Scene(PactedState p) => p.band.phase == Dream || p.band.phase == Ask || p.band.phase == Fight || p.band.phase == Bye || p.band.phase == Pick;
        /// <summary>Vuole la patrona: un momento da vedere, o una supplica.</summary>
        public static bool Calls(PactedState p) => Scene(p) || p.band.phase == Plea;

        /// <summary>Quanto resta per rispondere, da 1 a 0.</summary>
        public static float Left(PactedState p)
        {
            var b = p.band;
            if (Scene(p)) return 1 - Math.Min(1, b.waited / Patience);
            return b.phase == Plea ? Math.Max(0, Math.Max((b.until - b.clock) / PleaHours, 1 - b.waited / PleaPatience)) : 0;
        }

        // ---------------------------------------------------------------- il tempo passa

        /// <summary>
        /// Porta il gruppo fino a <paramref name="to"/> (ore dall'inizio della partita). Rende quello che è successo, una riga per fatto.
        /// </summary>
        /// <param name="seconds">I secondi veri passati: i momenti da vedere aspettano quelli, non le ore, perché le ore saltano.</param>
        /// <param name="watched">La patrona li sta guardando: davanti a un momento da vedere ci si ferma, e lo si gioca.</param>
        public static List<string> Advance(PhaseOneState s, PactedState p, WorldMap map, float to, float seconds, bool watched = false)
        {
            var told = new List<string>();
            var b = p.band;
            if (b.phase.Length == 0) Found(s, p);
            for (var guard = 0; guard < 400 && !p.dead; guard++)
            {
                if (Scene(p))
                {
                    if (watched) break;
                    b.waited += seconds;
                    seconds = 0;
                    if (b.waited < Patience) break;
                    told.AddRange(Settle(s, p, map, Stage(s, p)));
                    continue;
                }
                if (b.phase == Plea)
                {
                    b.waited += seconds;
                    seconds = 0;
                    b.clock = Math.Max(b.clock, Math.Min(to, b.until));
                    if (to < b.until || b.waited < PleaPatience) break;
                    Lost(s, p, told);
                    break;
                }
                if (to < b.until)
                {
                    b.clock = Math.Max(b.clock, to);
                    if (b.phase == Rest) told.AddRange(Live(s, b));
                    break;
                }
                b.clock = b.until;
                if (b.phase == Rest) told.AddRange(Live(s, b));
                Next(s, p, map, told);
            }
            return told;
        }

        /// <summary>Quello che finiscono di fare in città lo fanno davvero: vendono, comprano, giocano. Agli altri si racconta solo cosa hanno comprato.</summary>
        private static List<string> Live(PhaseOneState s, BandState b) =>
            Routine.Advance(s, b.life, b.clock).Select(x => (x, told: Routine.Settle(s, x))).Where(x => x.x.habit == Habits.Buy).SelectMany(x => x.told).Concat(Routine.Shopping(s, b.life, b.clock)).ToList();

        internal static void Go(BandState b, string phase, float hours)
        {
            (b.phase, b.since, b.until, b.waited) = (phase, b.clock, b.clock + hours, 0);
        }

        /// <summary>Quanto manca alla prossima volta che sono quest'ora.</summary>
        private static float HoursTo(BandState b, float hour)
        {
            var left = hour - b.clock % 24;
            return left < -0.01f ? left + 24 : Math.Max(0, left);
        }

        /// <summary>Quanto manca al sogno: chi torna a notte fatta si addormenta subito.</summary>
        private static float Evening(BandState b) => b.clock % 24 < LateUntil ? 0 : Math.Max(0, DreamAt - b.clock % 24);

        /// <summary>Il gruppo nasce la mattina dopo la firma, alla gilda della sua città.</summary>
        private static void Found(PhaseOneState s, PactedState p)
        {
            var b = p.band;
            b.clock = Clock.Now(s);
            Hire(s, p);
            b.hp = MaxHp(p);
            Go(b, Sleep, HoursTo(b, LeaveAt));
        }

        private static void Next(PhaseOneState s, PactedState p, WorldMap map, List<string> told)
        {
            var b = p.band;
            var name = Cast.Name(p.who);
            switch (b.phase)
            {
                case Rest:
                    Go(b, Dream, 0);
                    break;
                case Sleep:
                    Mend(p);
                    if (Hunt.Summoned(s, p))
                    {
                        Hunt.Rush(s, p, map, told);
                        break;
                    }
                    if (Joint.Called(s, p))
                    {
                        Joint.March(s, p, map, told);
                        break;
                    }
                    if (Partings.Leaver(s, p, Day(b)) is { } leaver)
                    {
                        b.leaving = leaver.id;
                        Go(b, Bye, 0);
                        break;
                    }
                    if (b.mates.Count < Mates)
                    {
                        Offer(s, p);
                        Go(b, Pick, 0);
                        break;
                    }
                    if (b.life.town != p.city) Routine.Arrive(b.life, p.city);
                    // Prima il giro della città, poi i lavori; e quando hanno finito, un altro giorno se a qualcuno manca qualcosa.
                    if (Core.PhaseOne.Siege.Wants(s, p, map)) Muster(s, p, map, told);
                    else if (!Routine.Toured(b.life, Party(b, p.who))) Roam(s, p);
                    else if (b.jobs >= JobsPerCity && !b.life.stayed && Party(b, p.who).Count(who => Routine.Misses(s, who, (int)(b.clock / 24)).Count > 0) * 2 > Mates + 1)
                    {
                        b.life.stayed = true;
                        told.Add($"{name} e i suoi restano ancora un giorno a {p.cityName}: hanno votato, e ha vinto chi non aveva voglia di camminare");
                        Roam(s, p);
                    }
                    else if (b.jobs >= JobsPerCity) Leave(s, p, map);
                    else if (Joint.Calls(s, p, map) is { } letter) told.Add(letter);
                    else TakeJob(s, p, map, told);
                    break;
                case Travel:
                    p.city = b.route[b.route.Count - 1];
                    p.cityName = map.Get(p.city).Name;
                    b.jobs = 0;
                    b.route.Clear();
                    if (p.city == Scouts.Altamura && Core.PhaseOne.Siege.Ordered(s))
                    {
                        told.Add($"{name} è a {p.cityName}, e aspetta");
                        Go(b, Siege, Wait);
                        break;
                    }
                    if (Hunt.Summoned(s, p))
                    {
                        Hunt.Rush(s, p, map, told);
                        break;
                    }
                    // Era corso da Fosco in un posto senza una gilda: torna dove ci sono dei lavori.
                    if (!WorldTrip.IsCity(map.Get(p.city)))
                    {
                        Leave(s, p, map);
                        break;
                    }
                    if (Joint.Called(s, p) && p.city == s.joint.town)
                    {
                        Joint.March(s, p, map, told);
                        break;
                    }
                    told.Add($"{name} è a {p.cityName}");
                    Roam(s, p);
                    break;
                case Together:
                    // Finché l'altro gruppo c'è si sta con lui; se non se ne fa niente, domattina si ricomincia.
                    if (Hunt.Summoned(s, p)) Hunt.Rush(s, p, map, told);
                    else if (Joint.Called(s, p)) Go(b, Together, 1);
                    else if (!WorldTrip.IsCity(map.Get(p.city))) Leave(s, p, map);
                    else Go(b, Sleep, HoursTo(b, LeaveAt));
                    break;
                case Siege:
                    // Finito l'assedio, o finito male: la vita di prima, da domattina.
                    if (Core.PhaseOne.Siege.Ordered(s)) Go(b, Siege, Wait);
                    else Go(b, Sleep, HoursTo(b, LeaveAt));
                    break;
                case Out:
                    Go(b, Ask, 0);
                    break;
                case Home:
                    b.jobs++;
                    b.route.Clear();
                    var hint = Partings.Hinted(p, Day(b));
                    if (Return(b) is { } back) told.Add(back);
                    if (hint != null) told.Add(hint);
                    Roam(s, p);
                    if (b.failed)
                    {
                        b.failed = false;
                        told.Add($"{name} è di nuovo a {p.cityName}, a mani vuote. Il resto lo racconta poco");
                        break;
                    }
                    foreach (var who in Party(b, p.who)) KitOf(p, who).coins += Fee(p.level);
                    s.power += Pay;
                    told.Add($"{name} è di nuovo a {p.cityName}. {BandTales.Jobs[b.job].Done}. A te torna {Pay} di Potere");
                    Crowns.Vouch(s, p);
                    if (Won(s, p) is { } grown) told.Add(grown);
                    break;
                default: throw new InvalidOperationException("Fase sconosciuta: " + b.phase);
            }
        }

        /// <summary>Un lavoro riuscito in più: ogni tanto si cresce. Rende cosa si racconta, o null.</summary>
        private static string Won(PhaseOneState s, PactedState p)
        {
            if (++p.band.wins % WinsPerLevel != 0 || p.level >= s.level) return null;
            p.level++;
            return $"{Cast.Name(p.who)} è al livello {p.level}";
        }

        /// <summary>Hanno finito un lavoro insieme a Fosco (<see cref="Joint"/>): prendono la loro parte, e riprendono la loro vita da questa città.</summary>
        internal static void Released(PhaseOneState s, PactedState p, int coins)
        {
            foreach (var who in Company(p)) KitOf(p, who).coins += coins;
            p.band.jobs++;
            if (Partings.Hinted(p, Day(p.band)) is { } hint) s.notes.Add(hint);
            if (Won(s, p) is { } grown) s.notes.Add(grown);
            Roam(s, p);
        }

        private static List<string> Party(BandState b, string who) => b.mates.Select(m => m.id).Prepend(who).ToList();

        /// <summary>Ogni quante ore chi aspetta l'assedio guarda se è finito.</summary>
        private const float Wait = 2;

        /// <summary>C'è da prendere Altamura: partono subito, o restano lì se ci sono già.</summary>
        private static void Muster(PhaseOneState s, PactedState p, WorldMap map, List<string> told)
        {
            var b = p.band;
            if (p.city == Scouts.Altamura)
            {
                Go(b, Siege, Wait);
                return;
            }
            told.Add($"{Cast.Name(p.who)} e i suoi vanno ad Altamura. È un ordine, e lo sanno solo loro");
            b.route = map.Path(p.city, Scouts.Altamura);
            Go(b, Travel, map.PathLength(b.route) / WorldTrip.UnitsPerHour);
        }

        /// <summary>Hanno dormito: sono di nuovo interi.</summary>
        internal static void Mend(PactedState p)
        {
            p.band.hp = MaxHp(p);
            foreach (var m in p.band.mates) m.hp = Fighter(p, m.id).maxHp;
            foreach (var k in p.band.kits) k.spent.Clear();
        }

        /// <summary>Escono da uno scontro combattuto accanto a Fosco: le ferite restano, ma nessuno di loro ci muore.</summary>
        internal static void Back(PactedState p, FightState f)
        {
            foreach (var o in f.fighters.Where(o => Company(p).Contains(o.id)))
            {
                if (o.id == p.who) p.band.hp = Math.Max(1, Math.Min(MaxHp(p), o.hp));
                else p.band.mates.Find(m => m.id == o.id).hp = Math.Max(1, Math.Min(Fighter(p, o.id).maxHp, o.hp));
                KitOf(p, o.id).potions = o.potions;
                Classes.Keep(KitOf(p, o.id), o);
                Use(p, o);
            }
        }

        /// <summary>Quello che ha usato in uno scontro non c'è più.</summary>
        private static void Use(PactedState p, Fighter o)
        {
            foreach (var item in o.spent) KitOf(p, o.id).own.Remove(item);
            o.spent.Clear();
        }

        /// <summary>Girano la città fino a sera, ognuno per conto suo.</summary>
        private static void Roam(PhaseOneState s, PactedState p)
        {
            var b = p.band;
            if (b.life.town != p.city) Routine.Arrive(b.life, p.city);
            // Di notte non c'è niente da girare: ci pensano domattina.
            if (b.clock % 24 >= LateUntil) Routine.Plan(s, b.life, Party(b, p.who), b.clock);
            Go(b, Rest, Evening(b));
        }

        /// <summary>Chi c'è nel gruppo, lui per primo.</summary>
        public static List<string> Company(PactedState p) => Party(p.band, p.who);

        private static void TakeJob(PhaseOneState s, PactedState p, WorldMap map, List<string> told)
        {
            var b = p.band;
            var last = b.job;
            do b.job = s.dice.Range(0, BandTales.Jobs.Length);
            while (b.job == last);
            // Fuori porta, per una delle strade di terra.
            var near = map.Neighbors(p.city).Where(n => !map.IsSeaRoad(p.city, n)).ToList();
            b.route = near.Count > 0 ? new List<string> { p.city, near[s.dice.Range(0, near.Count)] } : new List<string> { p.city };
            b.order = -1;
            b.luck = 0;
            if (s.dice.Range(0, 100) < Partings.LoanChance && Lend(s, p) is { } swap) told.Add(swap);
            Go(b, Out, s.dice.Range(NearHours, FarHours + 1));
        }

        private static void Leave(PhaseOneState s, PactedState p, WorldMap map)
        {
            var b = p.band;
            var goals = City.Targets(map).Select(r => r.Id).Where(id => id != p.city).ToList();
            b.route = map.Path(p.city, goals[s.dice.Range(0, goals.Count)]);
            Go(b, Travel, map.PathLength(b.route) / WorldTrip.UnitsPerHour);
        }

        // ---------------------------------------------------------------- la gilda

        /// <summary>Il gruppo di un altro warlock in cui sta questa persona; null se sta con Fosco.</summary>
        public static PactedState With(PhaseOneState s, string who) => s.pacted.Find(p => p.who == who || p.band.mates.Any(m => m.id == who));

        /// <summary>Quello che ha uno del gruppo; la prima volta, la roba con cui è arrivato.</summary>
        public static Kit KitOf(PactedState p, string who)
        {
            var kit = p.band.kits.Find(k => k.who == who);
            if (kit != null) return kit;
            var mate = Guild.Find(who);
            // Il warlock parte con una pozione, come Fosco.
            p.band.kits.Add(kit = new Kit { who = who, potions = mate == null ? 1 : 0 });
            for (var i = Slot.Arma; i < Slot.Nessuno; i++) kit[i] = "";
            kit.own.AddRange(mate != null ? mate.Wears : BandTales.Voice(who).Wears);
            Wardrobe.Choose(kit, BodyOf(who));
            return kit;
        }

        /// <summary>Di cosa è capace uno che non sta con Fosco; null se non è nessuno di questi.</summary>
        internal static Body BodyOf(string who) => Guild.Find(who)?.Body ?? (BandTales.Speaks(who) ? BandTales.Voice(who).Body : null);

        /// <summary>Uno della gilda pronto a combattere, con quello che ha addosso.</summary>
        public static Fighter Fighter(PactedState p, string who)
        {
            var kit = KitOf(p, who);
            var f = Wardrobe.Dress(Guild.Fighter(who, p.level), kit, BodyOf(who));
            Guild.Grow(f, p.level);
            f.potions = kit.potions;
            return Classes.Train(f, who, p.level, kit);
        }

        /// <summary>Il giorno, per loro.</summary>
        private static int Day(BandState b) => (int)(b.clock / 24);

        /// <summary>Chi è libero alla gilda: non sta in nessun gruppo. I morti no; chi se n'è andato per la sua strada solo se non c'è altri.</summary>
        private static List<GuildMember> Free(PhaseOneState s, BandState b)
        {
            var all = Guild.All.Where(m => !Partings.Taken(s, m.Id) && !b.fallen.Contains(m.Id)).ToList();
            // Prima o poi muoiono tutti: allora arriva qualcuno che dice di essere il fratello di qualcun altro.
            if (all.Count == 0)
            {
                b.fallen.Clear();
                all = Guild.All.Where(m => !Partings.Taken(s, m.Id)).ToList();
            }
            var fresh = all.Where(m => s.gone.All(g => g.who != m.Id)).ToList();
            if (fresh.Count > 0) all = fresh;
            // Meglio uno e una: così alla gilda resta sempre qualcuno anche per gli altri gruppi.
            var other = all.Where(m => b.mates.All(o => Goals.Of(o.id).Female != Goals.Of(m.Id).Female)).ToList();
            return other.Count > 0 ? other : all;
        }

        private static GuildMember Any(PhaseOneState s, BandState b)
        {
            var free = Free(s, b);
            return free[s.dice.Range(0, free.Count)];
        }

        private static void Join(PhaseOneState s, PactedState p, GuildMember one)
        {
            p.band.mates.Add(new Mate { id = one.Id, hp = Fighter(p, one.Id).maxHp, since = Day(p.band) });
            s.gone.RemoveAll(g => g.who == one.Id);
        }

        /// <summary>La prima volta: prende chi trova, e parte.</summary>
        private static void Hire(PhaseOneState s, PactedState p)
        {
            while (p.band.mates.Count < Mates) Join(s, p, Any(s, p.band));
        }

        /// <summary>C'è un posto vuoto: chi si presenta, al massimo in due.</summary>
        private static void Offer(PhaseOneState s, PactedState p)
        {
            var free = Free(s, p.band);
            p.band.offered.Clear();
            while (free.Count > 0 && p.band.offered.Count < 2)
            {
                var one = free[s.dice.Range(0, free.Count)];
                free.Remove(one);
                p.band.offered.Add(one.Id);
            }
        }

        /// <summary>Per un lavoro solo, uno resta in locanda e uno della gilda va al suo posto. Rende cosa si racconta, o null se non cambia nessuno.</summary>
        private static string Lend(PhaseOneState s, PactedState p)
        {
            var b = p.band;
            if (b.mates.Any(m => m.bye.Length > 0)) return null;
            var stays = b.mates[s.dice.Range(0, b.mates.Count)];
            var free = Free(s, b).Where(m => Goals.Of(m.Id).Female == Goals.Of(stays.id).Female).ToList();
            if (free.Count == 0) return null;
            var one = free[s.dice.Range(0, free.Count)];
            b.mates.Remove(stays);
            b.resting.Add(stays);
            Join(s, p, one);
            b.stand = one.Id;
            return $"Per questo lavoro {Cast.Name(p.who)} porta {one.Name}, della gilda. {Cast.Name(stays.id)} resta in locanda, e dice che va benissimo";
        }

        /// <summary>Tornati: chi era in prestito, se è ancora vivo, torna alla gilda.</summary>
        private static string Return(BandState b)
        {
            if (b.resting.Count == 0) return null;
            var stood = b.mates.Find(m => m.id == b.stand);
            if (stood != null)
            {
                b.mates.Remove(stood);
                b.kits.RemoveAll(k => k.who == stood.id);
            }
            var back = b.resting[0];
            b.mates.Add(back);
            b.resting.Clear();
            b.stand = "";
            return stood == null ? null : $"{Cast.Name(stood.id)} torna alla gilda, e {Cast.Name(back.id)} si riprende la sua sedia";
        }

        // ---------------------------------------------------------------- le scene

        /// <summary>
        /// Una partita piccola e finta, con dentro solo quello che serve al momento da vedere: chi la gioca (il giocatore, o il caso) fa le sue scelte lì,
        /// e <see cref="Finish"/> riporta indietro quello che resta. Se si chiude a metà, nella partita vera non è successo ancora niente.
        /// </summary>
        public static PhaseOneState Stage(PhaseOneState s, PactedState p)
        {
            var b = p.band;
            var g = new PhaseOneState
            {
                guest = p.who, step = b.phase == Dream ? Steps.SognoBanda : b.phase == Ask ? Steps.SceltaBanda : b.phase == Bye ? Steps.AddioBanda : b.phase == Pick ? Steps.GildaBanda : Steps.ScontroBanda, power = s.power, lent = s.power, devotion = p.devotion, level = p.level,
                branch = BandTales.Voice(p.who).Branch, dice = new SavedDice(s.dice.Range(1, int.MaxValue)), errand = b.hunted ? Road : b.job.ToString(), day = (int)(b.clock / 24), Hour = b.clock % 24, potionsPacked = true
            };
            g.spells.AddRange(SpellsOf(p));
            // Nella partita finta porta le cose vere: si leggono e basta, quello che consuma lo riporta Finish.
            g.kits.Add(KitOf(p, p.who));
            if (b.phase == Ask)
            {
                // Si tira adesso, così la scena può farlo vedere; quale dei due vale lo decide la patrona.
                var (plain, helped) = Checks.Roll(p, g.dice, BandTales.Jobs[b.job].Skill);
                g.checks.Add(plain);
                g.checks.Add(helped);
            }
            if (b.phase != Fight) return g;
            var fighters = b.hunted ? Party(p).Concat(Hunt.Beside(s)).Concat(Hunt.Foes(s)).ToList() : Party(p).Concat(Foes(p)).ToList();
            var arena = ArenaOf(g.errand);
            // Nessuno comincia dentro una roccia, o nella fossa.
            for (var i = 0; i < fighters.Count; i++)
            {
                var at = fighters[i].At;
                if (arena.Pit.Has(at, 0.2f)) at = new Spot(at.X, arena.Pit.D0 - 0.4f > arena.Room.D0 + 0.4f ? arena.Pit.D0 - 0.4f : arena.Pit.D1 + 0.4f);
                PhaseOneState.Put(fighters[i], arena.Stand(at, fighters.Take(i).Select(f => f.At)));
            }
            Classes.Match(fighters, fighters.Where(o => !o.mine).ToList());
            g.fight = Core.PhaseOne.Fight.Start(arena, g.dice, fighters, p.who).S;
            g.fighting = true;
            return g;
        }

        /// <summary>Con questo margine non serve combattere; e con questo sotto zero il lavoro è già perso.</summary>
        private const int Easy = 8;
        internal static bool Smooth(Check c) => c.Margin >= Easy;
        internal static bool Slipped(Check c) => c.Margin <= -Checks.Wide;
        /// <summary>La prova del lavoro nella partita finta, con l'aiuto della patrona o senza. «Comincia tu» non ne fa: si va dritti allo scontro.</summary>
        internal static Check Check(PhaseOneState guest, bool helped) => guest.checks.Count > 1 ? guest.checks[helped ? 1 : 0] : null;

        /// <summary>Al posto del numero del lavoro, quando li trovano gli eroi.</summary>
        private const string Road = "eroi";
        /// <summary>Dove si vede quello che fanno: il luogo del lavoro, o la strada se li hanno trovati gli eroi.</summary>
        public static string PlaceOf(PactedState p) => p.band.hunted ? Arena.Road.Place : BandTales.Jobs[p.band.job].Place;

        /// <summary>Gli eroi li hanno trovati: se sono in città cominciano adesso. Falso se sono presi da altro, e allora aspettano fuori.</summary>
        internal static bool Challenge(PactedState p)
        {
            var b = p.band;
            if (b.phase != Rest && b.phase != Sleep) return false;
            b.hunted = true;
            // Quello che gli hai detto valeva per un altro scontro.
            b.order = -1;
            b.route.Clear();
            Go(b, Fight, 0);
            return true;
        }

        /// <summary>Il campo di battaglia di un lavoro, dal suo numero.</summary>
        internal static Arena ArenaOf(string job) => job == Road ? Arena.Road : BandTales.Jobs[int.Parse(job)].Arena;

        /// <summary>Le parole di questo momento, con le scelte già fatte.</summary>
        public static List<Line> Script(PactedState p, PhaseOneState guest) => p.band.phase switch
        {
            Dream => BandTales.Dream(p, guest), Bye => Partings.Farewell(p, guest), Pick => Partings.AtTheGuild(p, guest), _ => BandTales.Asks(p, guest)
        };

        /// <summary>Il momento va da solo fino alla fine, da dov'era: nessuno dice niente, e gli scontri si combattono in automatico.</summary>
        public static List<string> Settle(PhaseOneState s, PactedState p, WorldMap map, PhaseOneState guest)
        {
            if (p.band.phase == Fight) Autopilot.Fought(guest);
            else Autopilot.Hush(guest, () => Script(p, guest));
            return Finish(s, p, map, guest);
        }

        /// <summary>Il momento è finito: quello che è successo lì conta davvero, e si va avanti.</summary>
        public static List<string> Finish(PhaseOneState s, PactedState p, WorldMap map, PhaseOneState guest)
        {
            var told = new List<string>();
            var b = p.band;
            var name = Cast.Name(p.who);
            s.power = Math.Max(0, s.power + guest.power - guest.lent);
            p.devotion = guest.devotion;
            s.notes.AddRange(guest.notes);
            if (b.phase == Dream)
            {
                b.nights++;
                Go(b, Sleep, HoursTo(b, LeaveAt));
            }
            else if (b.phase == Bye)
            {
                if (Partings.Close(s, p, guest, Day(b)) is { } text) told.Add(text);
                Go(b, Sleep, 0);
            }
            else if (b.phase == Pick)
            {
                var one = Guild.Find(b.offered[guest.picks.Count > 0 && guest.picks[0] < b.offered.Count ? guest.picks[0] : 0]);
                Join(s, p, one);
                b.offered.Clear();
                told.Add($"Alla gilda di {p.cityName} {name} ha trovato {one.Name}, {one.Trade}");
                Go(b, Sleep, 0);
            }
            else if (b.phase == Ask)
            {
                b.order = guest.picks.Count > 0 && guest.picks[0] < 2 ? guest.picks[0] : -1;
                var c = b.order == 0 ? null : Check(guest, b.order == 1);
                b.luck = c == null ? 0 : c.Passed ? 1 : -1;
                if (c != null && (Smooth(c) || Slipped(c)))
                {
                    b.failed = Slipped(c);
                    told.Add(b.failed ? $"{name} ha perso il lavoro prima di cominciarlo ({Checks.Name(c.skill)}, {c.Total} su {c.target})" : $"{name} ha finito senza combattere ({Checks.Name(c.skill)}, {c.Total} su {c.target})");
                    Go(b, Home, b.route.Count > 1 ? s.dice.Range(NearHours, FarHours + 1) : 1);
                }
                else Go(b, Fight, 0);
            }
            else
            {
                var f = guest.fight;
                b.clock += Clock.Fight;
                b.hp = Math.Max(1, Math.Min(MaxHp(p), f.fighters.Find(o => o.id == p.who).hp));
                foreach (var o in f.fighters.Where(o => Company(p).Contains(o.id)))
                {
                    KitOf(p, o.id).potions = o.potions;
                    Classes.Keep(KitOf(p, o.id), o);
                    Use(p, o);
                }
                var hunted = b.hunted;
                b.hunted = false;
                if (hunted) Hunt.Close(s, f, f.won);
                if (!f.won)
                {
                    Go(b, Plea, PleaHours);
                    told.Add($"{name} e i suoi sono a terra. {BandTales.Voice(p.who).Begs}");
                    return told;
                }
                Loot.Collect(s, f);
                // Con un chierico ancora in piedi che sa come si fa, nessuno muore delle sue ferite.
                var tended = f.fighters.Any(o => o.Alive && b.mates.Any(m => m.id == o.id) && o.Knows(Act.SalvareMorenti));
                foreach (var m in b.mates.ToList())
                {
                    var o = f.fighters.Find(x => x.id == m.id);
                    m.hp = Math.Max(0, Math.Min(Fighter(p, m.id).maxHp, o.hp));
                    if (m.hp > 0) continue;
                    m.hp = 1;
                    if (s.dice.Range(0, 100) >= Mortal || tended) continue;
                    if (Relive(p, f, m) is { } back)
                    {
                        told.Add(back);
                        continue;
                    }
                    Bury(b, m);
                    told.Add($"{Cast.Name(m.id)} non si rialza più. {name} ha scritto alla gilda, e la gilda ha risposto con un modulo");
                }
                Forage(p);
                if (hunted)
                {
                    told.Add($"Gli eroi hanno trovato {name} a {p.cityName}, e se ne sono pentiti");
                    Go(b, Sleep, HoursTo(b, LeaveAt));
                    return told;
                }
                Go(b, Home, b.route.Count > 1 ? s.dice.Range(NearHours, FarHours + 1) : 1);
            }
            return told;
        }

        /// <summary>Il prezzo di un'ametista, se nessuno ne ha una in tasca.</summary>
        private const int Gem = 25;

        /// <summary>La Rinascita: un chierico vivo che la conosce e una gemma, trovata o comprata con i soldi di tutti. Rende cosa si racconta, o null se non si può.</summary>
        private static string Relive(PactedState p, FightState f, Mate dead)
        {
            var priest = f.fighters.Find(o => o.Alive && o.id != dead.id && p.band.mates.Any(m => m.id == o.id) && o.Knows(Act.Rinascita));
            if (priest == null) return null;
            var kits = Company(p).Select(who => KitOf(p, who)).ToList();
            var held = kits.Find(k => k.own.Contains("gemma"));
            if (held != null) held.own.Remove("gemma");
            else
            {
                if (kits.Sum(k => k.coins) < Gem) return null;
                var left = Gem;
                foreach (var k in kits.OrderByDescending(k => k.coins))
                {
                    var pays = Math.Min(left, k.coins);
                    k.coins -= pays;
                    left -= pays;
                }
            }
            return $"{Cast.Name(dead.id)} è morto per quasi un minuto. {priest.name} ci ha messo una gemma e una preghiera, e ha funzionato la gemma".Replace("è morto", Goals.Of(dead.id).Female ? "è morta" : "è morto");
        }

        /// <summary>Un ranger divide le sue bacche.</summary>
        private static void Forage(PactedState p)
        {
            var b = p.band;
            var ranger = b.mates.Find(m => Fighter(p, m.id).Knows(Act.Bacche));
            if (ranger == null) return;
            var missing = b.mates.Select(m => (m.id, Fighter(p, m.id).maxHp - m.hp)).Append((p.who, MaxHp(p) - b.hp));
            foreach (var (who, life) in Classes.Share(KitOf(p, ranger.id), missing))
                if (who == p.who) b.hp += life;
                else b.mates.Find(m => m.id == who).hp += life;
        }

        private static void Bury(BandState b, Mate m)
        {
            b.mates.Remove(m);
            b.kits.RemoveAll(k => k.who == m.id);
            b.fallen.Add(m.id);
        }

        // ---------------------------------------------------------------- la supplica

        /// <summary>Perché non si può salvarli; null se si può.</summary>
        public static string WhyNot(PhaseOneState s, PactedState p) => p.band.phase != Plea || p.dead ? "Non ne ha bisogno." : s.power < PleaCost(p) ? City.Short(PleaCost(p) - s.power) : null;

        /// <summary>La patrona paga: si rialzano tutti, e il warlock ha un segno in più, che lo rende più forte, e un debito. Rende cosa è successo, o null se non si può.</summary>
        public static string Save(PhaseOneState s, PactedState p)
        {
            if (WhyNot(s, p) != null) return null;
            var b = p.band;
            s.power -= PleaCost(p);
            p.devotion = Math.Max(-10, p.devotion - Debt);
            var mark = NextMark(b.marks);
            if (mark != null) b.marks.Add(mark.Id);
            b.hp = Math.Max(1, MaxHp(p) / 2);
            foreach (var m in b.mates) m.hp = 1;
            b.failed = true;
            Go(b, Home, NearHours);
            var name = Cast.Name(p.who);
            var text = $"Hai salvato {name}. {(mark != null ? mark.Told : "Di segni ormai non c’è più posto")}.";
            s.notes.Add($"Hai pagato la supplica di {name}");
            return text;
        }

        private static void Lost(PhaseOneState s, PactedState p, List<string> told)
        {
            p.dead = true;
            if (s.follow == p.who) s.follow = "";
            var name = Cast.Name(p.who);
            told.Add($"Nessuno ha risposto a {name}. Il filo si è spezzato, e questa volta non lo rifà nessuno");
            s.notes.Add($"{name} è morto a {p.cityName}, il giorno {(int)(p.band.clock / 24)}. Nessuno ha risposto alla sua supplica".Replace("è morto", BandTales.Voice(p.who).Female ? "è morta" : "è morto"));
        }

        /// <summary>Un segno della supplica: cosa si vede, e cosa cambia.</summary>
        public sealed class Mark
        {
            public string Id, Name, Told;
            public Action<Fighter, int> Apply;
        }

        /// <summary>Il segno che tocca adesso: uno per ogni parte del corpo, poi basta.</summary>
        internal static Mark NextMark(List<string> marks) => Array.Find(Marks, m => !marks.Contains(m.Id));

        public static readonly Mark[] Marks =
        {
            new Mark { Id = "occhio", Name = "Un occhio perso, che vede ancora", Told = "Ha perso un occhio. Quello che manca vede benissimo, soprattutto dove non c’è niente", Apply = (f, _) => (f.toHit, f.boltHit) = (f.toHit + 1, f.boltHit + 1) },
            new Mark { Id = "corna", Name = "Le corna", Told = "Adesso ha le corna. Per dormire sono scomode, ma buttare giù qualcuno con le corna è molto più difficile", Apply = (f, level) => f.maxHp += level },
            new Mark { Id = "zampe", Name = "Due dita di troppo", Told = "Ha due dita in più per mano. Si muovono prima delle altre", Apply = (f, _) => (f.speed, f.initiative) = (f.speed + 1, f.initiative + 3) },
            new Mark { Id = "ombra", Name = "Un’ombra con otto zampe", Told = "La sua ombra adesso ha otto zampe, e si mette in mezzo quando qualcuno lo colpisce", Apply = (f, _) => f.armor++ }
        };

        // ---------------------------------------------------------------- chi combatte

        /// <summary>Le magie che sa a questo livello, nell'ordine in cui le ha imparate.</summary>
        private static IEnumerable<string> SpellsOf(PactedState p)
        {
            var v = BandTales.Voice(p.who);
            return v.Learns.Take(p.level < 2 ? 0 : p.level < 3 ? 2 : p.level < 4 ? 4 : p.level < 5 ? 5 : v.Learns.Length).Select(a => a.ToString());
        }

        public static Fighter Warlock(PactedState p)
        {
            var v = BandTales.Voice(p.who);
            var kit = KitOf(p, p.who);
            var life = 8 + 6 * p.level + Partings.KeepsakeLife * p.band.keepsakes;
            var f = Bestiary.Fosco(life, life, kit.potions);
            (f.id, f.kind, f.name) = (p.who, p.who, Cast.Name(p.who));
            f = Wardrobe.Dress(f, kit, v.Body);
            f.spells.AddRange(SpellsOf(p));
            f.charges = Spells.Charges(p.level);
            f.branch = p.level >= 3 ? v.Branch : "";
            if (p.level >= 5) f.blasts = 2;
            foreach (var m in Marks.Where(m => p.band.marks.Contains(m.Id))) m.Apply(f, p.level);
            f.hp = f.maxHp;
            return f;
        }

        public static int MaxHp(PactedState p) => Warlock(p).maxHp;

        private static readonly Spot[] MatesAt = { new Spot(-3.4f, 1.7f), new Spot(-4.8f, 2.7f) };

        public static List<Fighter> Party(PactedState p)
        {
            var b = p.band;
            var lead = PhaseOneState.Put(Warlock(p), RoadFight.FoscoAt);
            lead.hp = Math.Max(1, Math.Min(lead.maxHp, b.hp));
            if (b.order == 1)
            {
                lead.maxHp += Lent * p.level;
                lead.hp += Lent * p.level;
            }
            var all = new List<Fighter> { lead };
            for (var i = 0; i < b.mates.Count; i++)
            {
                var f = PhaseOneState.Put(Fighter(p, b.mates[i].id), MatesAt[i]);
                f.hp = Math.Max(1, Math.Min(f.maxHp, b.mates[i].hp));
                all.Add(f);
            }
            return all;
        }

        /// <summary>Quanta vita hanno i nemici a ogni livello, e quanto colpiscono meglio: lavori leggeri, da solo ne vince circa nove su dieci.</summary>
        private static readonly float[] Force = { 1.05f, 1.2f, 1.65f, 2.1f, 2.6f };
        private static readonly int[] Harder = { 1, 1, 2, 2, 3 };

        public static List<Fighter> Foes(PactedState p)
        {
            var job = BandTales.Jobs[p.band.job];
            var foes = job.Foes();
            for (var i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                f.maxHp = Math.Max(4, (int)Math.Round(f.maxHp * Force[Math.Min(Force.Length, p.level) - 1] * (p.band.luck > 0 ? Caught : p.band.luck < 0 ? Awake : 1)));
                f.hp = Math.Max(1, (int)Math.Round(f.maxHp * (p.band.order == 0 ? Surprised : 1)));
                var harder = Harder[Math.Min(Harder.Length, p.level) - 1];
                (f.toHit, f.damageBonus) = (f.toHit + harder, f.damageBonus + harder);
                f.MoveTo(job.At[i]);
            }
            return foes;
        }

        // ---------------------------------------------------------------- sulla mappa, e a parole

        /// <summary>Sono per strada.</summary>
        public static bool Walking(PactedState p) => p.band.route.Count > 1 && (p.band.phase == Travel || p.band.phase == Out || p.band.phase == Home);

        /// <summary>Sono fermi in città, e li si può guardare.</summary>
        public static bool InTown(PactedState p) => p.band.phase.Length == 0 || p.band.phase == Rest || p.band.phase == Sleep || p.band.phase == Together;

        /// <summary>La strada come la fanno: al ritorno si legge al contrario.</summary>
        public static List<string> Route(PactedState p)
        {
            var b = p.band;
            return b.route.Count < 2 ? new List<string> { p.city } : b.phase == Home ? Enumerable.Reverse(b.route).ToList() : b.route.ToList();
        }

        public static (float x, float y, int stop) Position(PactedState p, WorldMap map)
        {
            var b = p.band;
            if (b.route.Count < 2) return (map.Get(p.city).X, map.Get(p.city).Y, 0);
            var length = map.PathLength(b.route);
            var part = b.until > b.since ? Math.Max(0, Math.Min(1, (b.clock - b.since) / (b.until - b.since))) : 1;
            if (b.phase == Travel) return WorldTrip.Along(map, b.route, length * part);
            // Il lavoro è fuori porta, non in un altro paese.
            var far = Math.Min(length * 0.85f, NearHours * WorldTrip.UnitsPerHour);
            var (x, y, stop) = WorldTrip.Along(map, b.route, b.phase == Out ? far * part : b.phase == Home ? far * (1 - part) : far);
            return (x, y, b.phase == Home ? Math.Max(0, b.route.Count - 2 - stop) : stop);
        }

        public static string Doing(PactedState p, WorldMap map)
        {
            var b = p.band;
            var name = Cast.Name(p.who);
            switch (b.phase)
            {
                case "": return $"{name} dorme a {p.cityName}. Domani passa dalla gilda.";
                case Rest when Routine.Now(b.life, p.who, b.clock) != null: return $"{name} è a {p.cityName}: {Routine.Doing(b.life, p.who, b.clock)}.";
                case Rest: return $"{name} è in locanda a {p.cityName}. {BandTales.Voice(p.who).Evenings[b.nights % 2]}";
                case Dream: return $"{name} sogna, e guarda in alto.";
                case Sleep: return $"{name} dorme a {p.cityName}.";
                case Travel: return $"{name} va a {map.Get(b.route[b.route.Count - 1]).Name}. Arriva tra {City.Span(b.until - b.clock)}.";
                case Out: return $"{name} ha un lavoro: {BandTales.Jobs[b.job].Title}. Ci arriva tra {City.Span(b.until - b.clock)}.";
                case Ask: return $"{name} aspetta una tua parola prima di cominciare.";
                case Fight: return b.hunted ? $"{name} combatte contro degli eroi veri." : $"{name} combatte.";
                case Bye: return $"{name} è a tavola a {p.cityName}, e qualcuno sta per andarsene.";
                case Pick: return $"{name} è alla gilda di {p.cityName}, davanti a una sedia vuota.";
                case Together: return $"{name} e i suoi sono con il gruppo di Fosco, o lo aspettano.";
                case Siege: return $"{name} è ad Altamura, e aspetta l’alba giusta.";
                case Home: return $"{name} torna a {p.cityName}. Arriva tra {City.Span(b.until - b.clock)}.";
                default: return $"{name} e i suoi sono a terra. Senza una risposta muoiono tra {City.Span(Math.Max(0, b.until - b.clock))}.";
            }
        }

        /// <summary>Cosa sta facendo, in due parole.</summary>
        public static string Short(PactedState p) => p.band.phase switch
        {
            "" => "dorme", Rest => "in città", Dream => "sogna", Sleep => "dorme", Travel => "in viaggio", Out => "va a un lavoro", Ask => "ti chiede una cosa", Fight => "combatte", Home => "torna a casa", Siege => "aspetta l’assedio", Together => "con Fosco", Bye => "saluta qualcuno", Pick => "è alla gilda", _ => "sta morendo"
        };

        /// <summary>Come stanno, una riga ciascuno.</summary>
        public static List<string> Report(PactedState p)
        {
            string Purse(string who) => KitOf(p, who) is var k ? $"{(k.coins == 1 ? "una moneta" : k.coins + " monete")}, {(k.potions == 1 ? "una pozione" : k.potions + " pozioni")}" : "";
            var l = new List<string> { $"{Cast.Name(p.who)}, livello {p.level}: {(p.band.phase.Length == 0 ? MaxHp(p) : p.band.hp)} / {MaxHp(p)} punti vita, {Purse(p.who)}." };
            l.AddRange(p.band.mates.Select(m => $"{Cast.Name(m.id)}: {m.hp} / {Fighter(p, m.id).maxHp} punti vita, {Purse(m.id)}."));
            l.AddRange(p.band.mates.Where(m => m.hints >= Partings.Hints).Select(m => $"{Cast.Name(m.id)} vuole {Goals.Of(m.id).Wish}."));
            if (p.band.keepsakes > 0) l.Add(p.band.keepsakes == 1 ? "Ha in tasca il ricordo di un amico." : $"Ha in tasca i ricordi di {p.band.keepsakes} amici.");
            l.AddRange(Marks.Where(m => p.band.marks.Contains(m.Id)).Select(m => "Segno: " + m.Name.ToLowerInvariant() + "."));
            return l;
        }
    }

    /// <summary>Uno della gilda degli avventurieri.</summary>
    public sealed class GuildMember
    {
        public string Id, Name, Trade;
        public Func<Fighter> Make;
        public Body Body;
        /// <summary>Con cosa arriva: poi si veste con quello che trova e che compra.</summary>
        public string[] Wears;
    }

    /// <summary>
    /// La gilda degli avventurieri: c'è in ogni città maggiore, ed è lì che si trovano i compagni quando mancano. I disegni sono quelli del gioco vecchio.
    /// </summary>
    public static class Guild
    {
        private static readonly Training[] Fights = { Training.Semplici, Training.Guerra, Training.Leggere, Training.Medie, Training.Pesanti, Training.Scudi };
        private static readonly Training[] Prays = { Training.Semplici, Training.Leggere, Training.Medie, Training.Scudi };

        private static GuildMember Fighter(string id, string name, string trade, int hp, Body body, params string[] wears) =>
            new GuildMember { Id = id, Name = name, Trade = trade, Make = () => Sturdy(hp, body), Body = Trained(id, body), Wears = wears };

        private static Fighter Sturdy(int hp, Body body)
        {
            var f = Bestiary.Ottavia();
            f.hp = f.maxHp = hp;
            // Chi tira da lontano è leggero.
            if (body.Aim > body.Might) f.weight = 0;
            return f;
        }

        private static GuildMember Priest(string id, string name, string trade, params Training[] more) =>
            new GuildMember { Id = id, Name = name, Trade = trade, Make = Bestiary.Nello, Body = Trained(id, new Body { Might = 2, Knows = Prays.Concat(more).ToArray() }), Wears = new[] { Items.OldMace, Items.ChainShirt, Items.Shield } };

        private static Body Trained(string id, Body body)
        {
            body.Class = Classes.Of(id);
            return body;
        }

        private static Body Strong(int dex) => new Body { Might = 3, Aim = 1, Dex = dex, Initiative = 1, Knows = Fights };
        private static Body Raging() => new Body { Might = 3, Aim = 1, Dex = 2, Bare = 3, Initiative = 2, Knows = new[] { Training.Semplici, Training.Guerra, Training.Leggere, Training.Medie, Training.Scudi } };
        /// <summary>Chi vive di magie o di chiacchiere: poca forza, e niente ferro addosso.</summary>
        private static Body Light(params Training[] knows) => new Body { Might = 0, Aim = 2, Dex = 2, Initiative = 2, Knows = knows };
        private static Body Sharp() => new Body { Might = 1, Aim = 3, Dex = 2, Initiative = 3, Knows = new[] { Training.Semplici, Training.Guerra, Training.Leggere, Training.Medie } };

        public static readonly GuildMember[] All =
        {
            Fighter("brunilde", "Brunilde", "guerriera, allergica ai cavalli", 18, Strong(1), "ascia", Items.ChainMail),
            Priest("teofilo", "Teofilo", "chierico di un dio che non risponde", Training.Pesanti),
            Fighter("zanna", "Zanna", "barbara, molto educata a tavola", 22, Raging(), "ascia-bipenne"),
            Fighter("silvano", "Silvano", "ranger che si perde", 14, Sharp(), "arco-corto", "cuoio-borchiato"),
            Priest("ardesia", "Ardesia", "chierica, e lo fa pesare", Training.Pesanti),
            Fighter("baldo", "Baldo", "guerriero alto un metro, dice lui", 16, Strong(2), "spada-corta", Items.ChainShirt, Items.Shield),
            Fighter("ombretta", "Ombretta", "cacciatrice di taglie, quasi mai della taglia giusta", 14, Sharp(), "balestra-leggera", "cuoio-borchiato"),
            Fighter("costanza", "Costanza", "paladina, puntuale anche nei duelli", 18, Strong(0), "martello", Items.ChainMail, Items.Shield),
            Fighter("ermete", "Ermete", "mago fuori corso da trent’anni", 12, Light(Training.Semplici), "bastone"),
            Fighter("fiorello", "Fiorello", "bardo, con una ballata per ogni fuga", 14, Light(Training.Semplici, Training.Guerra, Training.Leggere), "stocco", "cuoio-borchiato")
        };

        public static GuildMember Find(string id) => Array.Find(All, m => m.Id == id);

        /// <summary>Il suo corpo, ancora da vestire: cresce insieme al warlock (vedi <see cref="Bands.Fighter"/>).</summary>
        public static Fighter Fighter(string id, int level)
        {
            var m = Find(id);
            var f = m.Make();
            (f.id, f.kind, f.name, f.mine, f.pacted) = (id, id, m.Name, true, false);
            f.hp = f.maxHp += 4 * (level - 1);
            return f;
        }

        /// <summary>Quello che impara dopo il quarto livello, sopra a quello che ha in mano.</summary>
        internal static void Grow(Fighter f, int level)
        {
            if (level >= 4) f.toHit++;
            if (level >= 5) f.damageBonus++;
        }
    }
}
