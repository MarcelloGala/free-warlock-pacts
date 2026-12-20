using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Tools.BalanceSim
{
    /// <summary>Come gioca il giocatore finto.</summary>
    public enum Style { Passivo, Medio, Aggressivo }

    /// <summary>
    /// Simulatore di bilanciamento. Gioca il Racconto da solo, con tre giocatori finti, e scrive:
    ///  - giorni.csv: una riga ogni N giorni per te e per il rivale (Potere, voci del registro, livello, stress...)
    ///  - partite.csv: una riga per partita (primo Sigillo, prima conquista, morti...).
    /// FWP_TRACE=1 stampa ogni 5 giorni lo stato del tuo primo warlock (per capire una partita strana).
    /// Opzioni: --seeds 200 --days 365 --every 5 --out bilanciamento --balance file.json --world percorso/world.json --styles Passivo,Medio,Aggressivo --mode racconto|sandbox
    /// </summary>
    public static class Program
    {
        /// <summary>Voci di entrata (Lord.Earn) e di uscita (Lord.Spend): diventano colonne in_* e out_*.</summary>
        public static readonly string[] IncomeSources =
        {
            "tributo_giornaliero", "tributo_vittoria", "rendita_rivale", "zone", "saccheggio", "sigillo", "reliquie", "negozio_reliquie",
            "benedizioni", "ascensione", "notabili", "rimborso_preghiere", "rimborso_patti", "altro"
        };

        public static readonly string[] SpendingSources =
        {
            "preghiere", "patti", "sigilli", "reliquia_imposta", "evocazioni", "conquista", "mantenimento_zone", "mantenimento_avamposti", "mantenimento_notabili", "mantenimento_scorte", "scorte", "avamposti", "rito", "notabili", "opere", "favori", "negozio_reliquie", "benedizioni_vecchie", "altro"
        };

        public static int Main(string[] args)
        {
            var opt = Options.Parse(args);
            if (opt.BalancePath != null)
            {
                var b = JsonSerializer.Deserialize<Balance>(File.ReadAllText(opt.BalancePath), new JsonSerializerOptions { IncludeFields = true });
                Balance.Current = b ?? new Balance();
            }
            string worldJson = opt.WorldPath != null && File.Exists(opt.WorldPath) ? File.ReadAllText(opt.WorldPath) : null;
            Directory.CreateDirectory(opt.Out);
            File.WriteAllText(Path.Combine(opt.Out, "balance_usato.json"),
                JsonSerializer.Serialize(Balance.Current, new JsonSerializerOptions { IncludeFields = true, WriteIndented = true }));

            var days = new ConcurrentBag<string>();
            var games = new ConcurrentBag<string>();
            var jobs = opt.Styles.SelectMany(st => Enumerable.Range(1, opt.Seeds).Select(seed => (st, seed))).ToList();
            var started = DateTime.Now;
            Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, job =>
            {
                try
                {
                    var r = Run(job.seed, job.st, opt, worldJson);
                    foreach (var l in r.days) days.Add(l);
                    games.Add(r.game);
                }
                catch (Exception e) { Console.Error.WriteLine($"seed {job.seed} {job.st}: {e}"); }
            });

            var head = "seed,stile,giorno,lord,potere,entrate,uscite," +
                       string.Join(",", IncomeSources.Select(x => "in_" + x)) + "," + string.Join(",", SpendingSources.Select(x => "out_" + x)) +
                       ",warlock,livello,xp_totale,stress,devozione,diffidenza,dominio,marchi,zone,sigilli,trame_attive,morti,rinomanza,grado,scorte";
            File.WriteAllLines(Path.Combine(opt.Out, "giorni.csv"), new[] { head }.Concat(days.OrderBy(x => x)));
            File.WriteAllLines(Path.Combine(opt.Out, "partite.csv"),
                new[] { "seed,stile,giorni,primo_sigillo,prima_conquista,primo_marchio,sigilli,sigilli_rivale,zone,zone_rivale,morti,livello,rifiuti,ordini,ere_vinte,ere_perse,cicatrici,cicatrici_rivale,bivacchi" }
                    .Concat(games.OrderBy(x => x)));
            Console.WriteLine($"{jobs.Count} partite da {opt.Days} giorni in {(DateTime.Now - started).TotalSeconds:F0} s -> {opt.Out}/");
            return 0;
        }

        private sealed class Tally
        {
            public int FirstSeal = -1, FirstConquest = -1, FirstMark = -1, Deaths, Refusals, Orders, LastSeen;
            public int SealsTotal, RivalSealsTotal, PrevSeals, Era, ErasWon, ErasLost;
            /// <summary>Sigilli cumulativi di ogni rivale (si riporta il migliore).</summary>
            public Dictionary<string, int> RivalSeals = new Dictionary<string, int>(), PrevRival = new Dictionary<string, int>();
        }

        private static (List<string> days, string game) Run(int seed, Style style, Options opt, string worldJson)
        {
            var map = worldJson != null ? WorldMap.FromJson(worldJson, 1600f / 480f) : null;
            var setup = new SessionSetup { seed = seed, mode = opt.Mode, world = map != null ? "mondo" : "" };
            var s = Session.Create(setup, new TemplateNarrator(new SeededRandom(seed)), map);
            var rng = new Random(seed * 31 + (int)style);
            if (opt.Mode == SessionSetup.ModeStory) s.ChooseCandidate(rng.Next(s.Sim.Candidates.Count));
            var sim = s.Sim;
            var st = sim.State;
            var rows = new List<string>();
            var t = new Tally { Era = st.Era };
            var knownDead = 0;
            // FWP_EVENTS=seme: scrive la cronaca completa di quella partita (una per stile) in eventi_<seme>_<stile>.csv.
            var logEvents = Environment.GetEnvironmentVariable("FWP_EVENTS") == seed.ToString();
            var log = logEvents ? new List<string> { "giorno,tipo,lord,luogo,eroi,dettaglio,potere_tuo,potere_rivale,livello_tuo" } : null;
            var lastEvent = 0;

            for (var day = 1; day <= opt.Days; day++)
            {
                st.FocusPartyId = null;
                st.Paused = false;
                Act(s, style, rng, t);
                for (var k = 0; k < FreeWarlockPacts.Core.World.Calendar.TicksPerDay; k++)
                {
                    sim.Tick();
                    AnswerAltar(s, style, rng);
                }
                var player = st.Player;
                foreach (var e in st.Events.Where(e => e.Id > t.LastSeen && e.LordId == player.Id))
                {
                    if (e.Type == "rifiuto") { t.Refusals++; t.Orders++; }
                    else if (e.Type == "ordine" || e.Type == "sfida") t.Orders++;
                }
                if (st.Events.Count > 0) t.LastSeen = Math.Max(t.LastSeen, st.Events.Max(e => e.Id));
                if (logEvents)
                {
                    foreach (var e in st.Events.Where(e => e.Id > lastEvent))
                    {
                        string Q(string x) => "\"" + (x ?? "").Replace("\"", "'") + "\"";
                        var who = e.LordId == null ? "" : e.LordId == player.Id ? "tu" : "rivale";
                        var names = string.Join(" e ", e.Heroes.Select(h => h.TryGetValue("nome", out var n) ? n?.ToString() : "").Where(n => !string.IsNullOrEmpty(n)));
                        var lvl = st.WarlocksOf(player.Id).Select(h => h.Level).DefaultIfEmpty(0).Max();
                        log.Add(string.Join(",", e.Day, e.Type, who, Q(e.RegionName), Q(names), Q(e.Get("missione") ?? e.Get("contro") ?? e.Get("lord")),
                            player.Power, sim.Rival?.Power ?? 0, lvl));
                    }
                    lastEvent = st.Events.Count > 0 ? st.Events.Max(e => e.Id) : lastEvent;
                }
                if (Environment.GetEnvironmentVariable("FWP_TRACE") == "1" && day % 5 == 0)
                {
                    var h0 = st.WarlocksOf(player.Id).FirstOrDefault();
                    Console.Error.WriteLine($"d{day} P{player.Power} lv{h0?.Level} xp{h0?.Xp} lock{h0?.LevelLocked} pend{h0?.PendingChoices.Count} altar{st.Altar.Open.Count()} [{string.Join(";", st.Altar.Open.Select(a => a.Type + ":" + a.HeroId))}] mis{st.Party(h0?.PartyId)?.Mission}/{st.Party(h0?.PartyId)?.State} x[{string.Join(";", st.Crossings.Select(c => c.Id + ":" + c.StartDay + ":" + c.Opened + ":" + c.Resolved))}] cid{st.Party(h0?.PartyId)?.CrossingId}");
                }
                if (Environment.GetEnvironmentVariable("FWP_TRACE") == "3" && day % 60 == 0)
                    foreach (var lord in st.Lords)
                        Console.Error.WriteLine($"d{day} {lord.Id} P{lord.Power} grip{lord.Grip} tier{lord.RenownTier} scars{lord.Scars} w{st.WarlocksOf(lord.Id).Count()} cost{sim.OfferCost(null, lord)} pool{st.Alive.Count(h => !h.IsWarlock && !h.Dying && !h.IsHunter && h.RenouncedLordId != lord.Id)} oblio{lord.InOblivion} design{lord.DesignComplete}");
                if (Environment.GetEnvironmentVariable("FWP_TRACE") == "2" && day % 10 == 0 && sim.Rival != null)
                {
                    var rv = sim.Rival;
                    var rw = st.WarlocksOf(rv.Id).FirstOrDefault();
                    Console.Error.WriteLine($"d{day} R{rv.Power} lv{rw?.Level} region {rw?.RegionId} mis {st.Party(rw?.PartyId)?.Mission}/{st.Party(rw?.PartyId)?.State} seals " +
                        string.Join(" ", rv.Seals.Select(x => $"{x.Id}@{x.RegionId}:{(x.Completed ? "OK" : x.Progress.ToString())}{(rw != null && x.Qualifies(rw) ? "*" : "")}")));
                }
                if (t.FirstSeal < 0 && player.Seals.Any(x => x.Completed)) t.FirstSeal = day;
                // Sigilli cumulativi: un'Era chiusa o l'Oblio li azzerano, qui li contiamo tutti.
                var ps = player.SealsCompleted;
                t.SealsTotal += Math.Max(0, ps - t.PrevSeals);
                t.PrevSeals = ps;
                foreach (var rv in st.Rivals)
                {
                    var rs = rv.SealsCompleted;
                    t.RivalSeals[rv.Id] = (t.RivalSeals.TryGetValue(rv.Id, out var acc) ? acc : 0) + Math.Max(0, rs - (t.PrevRival.TryGetValue(rv.Id, out var pr) ? pr : 0));
                    t.PrevRival[rv.Id] = rs;
                }
                t.RivalSealsTotal = t.RivalSeals.Values.DefaultIfEmpty(0).Max();
                if (st.Era != t.Era)
                {
                    t.Era = st.Era;
                    if (player.Ascendant) t.ErasWon++;
                    else t.ErasLost++;
                }
                if (t.FirstConquest < 0 && st.Map.Regions.Any(r => r.OwnerLordId == player.Id)) t.FirstConquest = day;
                if (t.FirstMark < 0 && st.WarlocksOf(player.Id).Any(h => h.Pact.Marks.Count > 0)) t.FirstMark = day;
                var dead = st.Dead.Count(d => d.LordId == player.Id);
                t.Deaths += Math.Max(0, dead - knownDead);
                knownDead = dead;
                if (day % opt.Every == 0 || day == 1)
                {
                    rows.Add(Row(sim, seed, style, day, player, "giocatore"));
                    // "rivale" = il rivale più avanti nei Sigilli (poi nella Rinomanza); "rivale1..3" = ognuno.
                    var rivals = st.Rivals.ToList();
                    var best = rivals.OrderByDescending(l => l.SealsCompleted).ThenByDescending(l => l.Renown).FirstOrDefault();
                    if (best != null) rows.Add(Row(sim, seed, style, day, best, "rivale"));
                    for (var i = 0; i < rivals.Count; i++) rows.Add(Row(sim, seed, style, day, rivals[i], "rivale" + (i + 1)));
                }
            }

            if (logEvents) File.WriteAllLines(Path.Combine(opt.Out, $"eventi_{seed}_{style}.csv"), log);
            var p = st.Player;
            var rival = st.Rivals.OrderByDescending(l => st.Map.Regions.Count(r => r.OwnerLordId == l.Id)).FirstOrDefault();
            var top = st.WarlocksOf(p.Id).OrderByDescending(h => h.Level).FirstOrDefault();
            var game = string.Join(",", seed, style, opt.Days, t.FirstSeal, t.FirstConquest, t.FirstMark,
                t.SealsTotal, t.RivalSealsTotal,
                st.Map.Regions.Count(r => r.OwnerLordId == p.Id), rival == null ? 0 : st.Map.Regions.Count(r => r.OwnerLordId == rival.Id),
                t.Deaths, top?.Level ?? 0, t.Refusals, t.Orders, t.ErasWon, t.ErasLost, p.Scars, rival?.Scars ?? 0, st.CampfiresHeld);
            return (rows, game);
        }

        private static string Row(Simulation sim, int seed, Style style, int day, Lord lord, string label)
        {
            var st = sim.State;
            var w = st.WarlocksOf(lord.Id).Where(h => !h.IsHunter).OrderByDescending(h => h.Level).ToList();
            var top = w.FirstOrDefault();
            var ledger = IncomeSources.Select(src => lord.Income.TryGetValue(src, out var v) ? v : 0)
                .Concat(SpendingSources.Select(src => lord.Spending.TryGetValue(src, out var v) ? v : 0)).ToList();
            var cells = new List<string>
            {
                seed.ToString(), style.ToString(), day.ToString(), label, lord.Power.ToString(),
                lord.Income.Values.Sum().ToString(), lord.Spending.Values.Sum().ToString()
            };
            cells.AddRange(ledger.Select(v => v.ToString()));
            cells.Add(w.Count.ToString());
            cells.Add((top?.Level ?? 0).ToString());
            // Esperienza totale accumulata (livelli già presi + quella in corso).
            var k = Balance.Current.xpPerLevel;
            cells.Add(top == null ? "0" : (k * top.Level * (top.Level - 1) / 2 + top.Xp).ToString());
            cells.Add((top?.Stress ?? 0).ToString());
            cells.Add((top?.Pact.Devotion ?? 0).ToString());
            cells.Add((top?.Pact.Distrust ?? 0).ToString());
            cells.Add((top?.Pact.Dominion ?? 0).ToString());
            cells.Add((top?.Pact.Marks.Count ?? 0).ToString());
            cells.Add(st.Map.Regions.Count(r => r.OwnerLordId == lord.Id).ToString());
            cells.Add(lord.Seals.Count(x => x.Completed).ToString());
            cells.Add(sim.ActiveSchemes.Count(x => x.LordId == lord.Id).ToString());
            cells.Add(st.Dead.Count(d => d.LordId == lord.Id).ToString());
            cells.Add(lord.Renown.ToString());
            cells.Add(lord.RenownTier.ToString());
            cells.Add(st.Summons.Count(m => m.Task == SummonTask.Scorta && m.LordId == lord.Id).ToString());
            return string.Join(",", cells);
        }

        // ------------------------------------------------------------------ il giocatore finto

        private static void AnswerAltar(Session s, Style style, Random rng)
        {
            var st = s.Sim.State;
            foreach (var p in st.Altar.Open.ToList())
            {
                var power = st.Player.Power;
                PrayerAnswer answer;
                var choice = 0;
                switch (p.Type)
                {
                    case PrayerType.Crescita:
                        answer = PrayerAnswer.Concedi;
                        choice = rng.Next(Math.Max(1, p.Choices.Count));
                        break;
                    case PrayerType.Supplica:
                        answer = power >= PrayerRules.Cost(p, PrayerAnswer.Concedi) ? PrayerAnswer.Concedi : PrayerAnswer.Taci;
                        break;
                    case PrayerType.Tentazione:
                        answer = style != Style.Passivo && power >= PrayerRules.Cost(p, PrayerAnswer.Concedi) ? PrayerAnswer.Concedi : PrayerAnswer.Taci;
                        break;
                    case PrayerType.Ascensione:
                        answer = PrayerAnswer.Concedi;
                        break;
                    default:
                        var cost = PrayerRules.Cost(p, PrayerAnswer.Concedi);
                        var margin = style == Style.Aggressivo ? 1 : style == Style.Medio ? 2 : 99;
                        answer = cost == 0 || power >= cost * margin ? PrayerAnswer.Concedi : PrayerAnswer.Taci;
                        break;
                }
                s.Do(Command.Answer(p.Id, answer, choice, 0));
            }
        }

        private static void Act(Session s, Style style, Random rng, Tally t)
        {
            var sim = s.Sim;
            var st = sim.State;
            var me = st.Player;

            foreach (var o in st.BoonOffers.Where(o => o.LordId == me.Id).ToList()) s.Do(Command.ChooseBoon(o.Id, rng.Next(3)));
            foreach (var j in st.Judgments.Where(j => j.LordId == me.Id).ToList())
            {
                var punish = style == Style.Aggressivo || (style == Style.Medio && st.Hero(j.HeroId)?.Attitude != PowerAttitude.Tormentato);
                s.Do(Command.Judge(j.Id, punish ? 0 : 99));
            }

            // Bivacchi: il passivo tace; gli altri accolgono il compagno che chiede il patto, poi sostengono (medio) o dividono (aggressivo).
            var fire = sim.OpenCampfire;
            if (fire != null && style != Style.Passivo)
            {
                var order = style == Style.Aggressivo
                    ? new[] { WhisperKind.OffriPatto, WhisperKind.Dividi, WhisperKind.Consola }
                    : new[] { WhisperKind.OffriPatto, WhisperKind.Sostieni, WhisperKind.Avvicina, WhisperKind.Consola };
                var done = false;
                foreach (var k in order)
                {
                    var i = fire.Options.FindIndex(o => o.Kind == k);
                    if (i >= 0 && s.Do(Command.Whisper(fire.Id, i)) == null) { done = true; break; }
                }
                if (!done) s.Do(Command.Whisper(fire.Id, fire.Options.Count - 1));
            }

            // Senza warlock si cerca subito un nuovo patto.
            if (!st.WarlocksOf(me.Id).Any())
            {
                var free = st.Alive.Where(h => !h.IsWarlock && !h.IsHunter && h.RenouncedLordId != me.Id)
                    .OrderBy(h => sim.OfferCost(h)).FirstOrDefault();
                if (free != null && me.Power >= sim.OfferCost(free)) s.Do(Command.Offer(free.Id));
            }
            if (style == Style.Passivo) return;

            // Incroci: il giocatore attivo li apre subito invece di lasciarli scadere (fino a 30 giorni fermi).
            foreach (var c in st.Crossings.Where(c => !c.Resolved && !c.Opened && (c.LordAId == me.Id || c.LordBId == me.Id)).ToList())
                s.Do(Command.OpenCrossing(c.Id));

            // Altri patti quando la Presa lo permette e avanza Potere (il doppio del costo).
            if (st.Day % 7 == 0 && st.WarlocksOf(me.Id).Count() < me.Grip)
            {
                // Il più esperto che può permettersi con margine: un novellino muore al primo scontro.
                var margin = style == Style.Aggressivo ? 1 : 2;
                var free = st.Alive.Where(h => !h.IsWarlock && !h.IsHunter && !h.Dying && h.RenouncedLordId != me.Id && me.Power >= sim.OfferCost(h) * margin)
                    .OrderByDescending(h => h.Level).ThenBy(h => h.Id).FirstOrDefault();
                if (free != null) s.Do(Command.Offer(free.Id));
            }

            var hero = st.WarlocksOf(me.Id).OrderByDescending(h => h.Level).FirstOrDefault();
            var day = st.Day;

            // Sigilli: come il rivale, cerca tra tutti i suoi warlock e tutti i Sigilli (uno alla volta).
            if (!st.WarlocksOf(me.Id).Any(h => st.Party(h.PartyId)?.Mission == MissionType.Sigillo))
            {
                var pick = (from w in st.WarlocksOf(me.Id).Where(h => h.CanFight && st.Sieges.All(x => x.HeroId != h.Id))
                            from seal in me.Seals.Where(x => !x.Completed && x.Qualifies(w))
                            orderby w.Level descending, w.Id, seal.Id
                            select (w, seal)).FirstOrDefault();
                if (pick.w != null && me.Power >= Simulation.SealCost(me, pick.seal)) s.Do(Command.Seal(pick.w.Id, pick.seal.Id));
            }

            // Reliquie imposte.
            if (day % (style == Style.Aggressivo ? 5 : 10) == 0)
            {
                foreach (var q in st.RelicQuests.Where(q => !q.Completed))
                {
                    var c = sim.RelicCandidates(me.Id).FirstOrDefault(x => x.Busy == null && x.Influence >= Simulation.RequiredInfluence(q)
                        && (style == Style.Aggressivo || (x.Warlock?.Level ?? 0) >= Simulation.RecommendedLevel(q.Difficulty)));
                    if (c == null) continue;
                    var cost = sim.RequestCost(c, q);
                    if (me.Power < cost * (style == Style.Aggressivo ? 1 : 2)) continue;
                    var before = st.Judgments.Count;
                    if (s.Do(Command.Force(q.Id, c.TargetId)) == null)
                    {
                    }
                    break;
                }
            }

            // Rovine: le prende con il mostro più economico che basta.
            var claimAt = style == Style.Aggressivo ? 30 : 60;
            if (me.Power >= claimAt && day % 3 == 0)
            {
                var ruin = st.Map.Regions.Where(r => r.Category == ZoneCategory.Disabitato && r.OwnerLordId != me.Id && sim.SiegeAt(r.Id) == null)
                    .OrderBy(r => sim.Defense(r, me.Id)).FirstOrDefault();
                if (ruin != null)
                {
                    var need = sim.Defense(ruin, me.Id) * 1.2;
                    var kind = SummonKind.All.Where(k => k.Strength >= need && sim.SummonCost(me.Id, k) <= me.Power).OrderBy(k => sim.SummonCost(me.Id, k)).FirstOrDefault();
                    if (kind != null) s.Do(Command.Claim(ruin.Id, kind.Index));
                }
            }

            // Assedi: un villaggio (o di più, se aggressivo) quando c'è abbastanza Potere.
            var mine = st.Sieges.FirstOrDefault(x => x.LordId == me.Id);
            if (mine == null && hero != null && me.Power >= (style == Style.Aggressivo ? 120 : 200)
                && st.Party(hero.PartyId)?.Mission != MissionType.Sigillo)
            {
                var target = st.Map.Regions.Where(r => r.Category != ZoneCategory.Disabitato && r.OwnerLordId != me.Id
                        && (style == Style.Aggressivo || r.Category == ZoneCategory.Villaggio))
                    .OrderBy(r => sim.Defense(r, me.Id)).FirstOrDefault();
                if (target != null) s.Do(Command.Siege(hero.Id, target.Id));
            }
            else if (mine != null)
            {
                var region = st.Region(mine.RegionId);
                var attack = sim.AttackForce(mine);
                var defense = sim.Defense(region, me.Id);
                if (sim.CanAssault(mine) && attack >= defense * 1.5) s.Do(Command.Assault(mine.Id));
                else if (attack < defense * 1.5)
                {
                    var kind = SummonKind.All.Where(k => sim.SummonCost(me.Id, k) <= me.Power).OrderByDescending(k => k.Strength).FirstOrDefault();
                    if (kind != null) s.Do(Command.Summon(kind.Index, SummonTask.Assedio, mine.Id));
                }
            }

            // Favori della corte: signori e mercanti sull'assedio in corso, vescovi contro il rivale più grande.
            if (day % 5 == 1)
            {
                var siegeNow = st.Sieges.FirstOrDefault(x => x.LordId == me.Id);
                foreach (var n in sim.NotablesOf(me.Id).Where(n => day >= sim.FavorReadyDay(n)).ToList())
                {
                    if (me.Power - sim.FavorCost(n.Kind) < 60) break;
                    if (n.Kind == NotableKind.Vescovo)
                    {
                        var victim = st.Rivals.Where(l => !l.InOblivion).OrderByDescending(sim.OwnedZones).ThenBy(l => l.Id).FirstOrDefault();
                        if (victim != null && sim.OwnedZones(victim) > 0) s.Do(Command.Favor(n.Id, victim.Id));
                    }
                    else if (siegeNow != null) s.Do(Command.Favor(n.Id, siegeNow.Id));
                }
            }
            // Opere: Profezia ogni tanto, Carestia sul rivale più grande, Eclissi sul proprio assedio.
            if (day % 5 == 3 && style != Style.Passivo && sim.WorkError(me, WorkKind.Profezia) == null)
            {
                var reserve = style == Style.Aggressivo ? 80 : 150;
                var siegeNow = st.Sieges.FirstOrDefault(x => x.LordId == me.Id);
                var big = st.Rivals.Where(l => !l.InOblivion).OrderByDescending(sim.OwnedZones).ThenBy(l => l.Id).FirstOrDefault();
                if (siegeNow != null && me.Power - sim.WorkCost(WorkKind.Eclissi) >= reserve) s.Do(Command.Work(WorkKind.Eclissi, siegeNow.RegionId));
                else if (big != null && sim.OwnedZones(big) >= 3 && me.Power - sim.WorkCost(WorkKind.Carestia) >= reserve) s.Do(Command.Work(WorkKind.Carestia, big.Id));
                else if (sim.ActiveSchemes.Any(x => x.LordId != me.Id && !x.Discovered) && me.Power - sim.WorkCost(WorkKind.Profezia) >= reserve) s.Do(Command.Work(WorkKind.Profezia, null));
            }

            // Rito Finale: durante il tuo respingi i Cacciatori; con 5 Sigilli metti da parte il Potere.
            if (st.Ritual.HasValue && st.Ritual.Value.lordId == me.Id)
            {
                if (me.Power >= sim.WardCost && sim.RitualHunters().Count > 0) s.Do(Command.Ward());
                return;
            }
            // Con 5 Sigilli mette da parte il prezzo del Rito e spende solo quello che avanza.
            if (me.DesignComplete && me.Power < sim.RitualCost(me) + 150) return;

            // Potere avanzato: prima si potenzia l'avamposto più ricco, poi guardiani (contro il rivale).
            var keep = style == Style.Aggressivo ? 100 : 150;
            var outpost = st.Map.Regions.Where(r => r.OwnerLordId == me.Id && sim.SiegeAt(r.Id) == null && sim.OutpostCost(r) > 0)
                .OrderByDescending(Simulation.ZoneIncome).ThenBy(r => r.Fortification).ThenBy(r => r.Id).FirstOrDefault();
            if (outpost != null && me.Power - sim.OutpostCost(outpost) >= keep) s.Do(Command.Fortify(outpost.Id));

            // Notabili: ogni 10 giorni, prima i mercanti (rendono), poi i vescovi nelle città che vuole prendere.
            if (day % 10 == 5)
            {
                var pick = st.Notables.Where(n => n.LordId == null && me.RenownTier >= Balance.At(Balance.Current.tierForNotable, (int)n.Kind))
                    .OrderByDescending(n => st.Region(n.RegionId)?.OwnerLordId == me.Id ? 2 : n.Kind == NotableKind.Mercante ? 1 : 0)
                    .ThenBy(n => sim.NotableCost(n)).ThenBy(n => n.Id).FirstOrDefault();
                if (pick != null && me.Power - sim.NotableCost(pick) >= keep / 2) s.Do(Command.PactNotable(pick.Id));
            }
            // Scorte: il Potere che avanza diventa mostri al seguito del warlock più forte,
            // finché il mantenimento resta sotto una quota della rendita media.
            if (day % 5 == 2)
            {
                var cap = sim.EscortCap(me);
                var lead = st.WarlocksOf(me.Id).Where(h => h.CanFight && sim.EscortsOf(h.Id).Count() < cap
                                                             && st.Party(h.PartyId)?.State != PartyState.Battaglia)
                    .OrderByDescending(h => h.Level).ThenBy(h => h.Id).FirstOrDefault();
                var room = (int)(sim.AverageIncome(me) * Balance.Current.escortIncomeShare) - sim.EscortUpkeep(me);
                var kind = SummonKind.All.Where(k => sim.SummonCost(me.Id, k) <= me.Power - keep / 2 && Balance.At(Balance.Current.escortUpkeep, k.Index) <= room)
                    .OrderByDescending(k => k.Strength).FirstOrDefault();
                if (lead != null && kind != null) s.Do(Command.Escort(lead.Id, kind.Index));
            }
            if (me.Power > keep)
            {
                var zone = st.Map.Regions.Where(r => r.OwnerLordId == me.Id && !sim.GuardsAt(r.Id).Any(m => m.LordId == me.Id) && sim.SiegeAt(r.Id) == null)
                    .OrderByDescending(Simulation.ZoneIncome).ThenBy(r => r.Id).FirstOrDefault();
                var budget = me.Power - (style == Style.Aggressivo ? 100 : 150);
                var kind = SummonKind.All.Where(k => sim.SummonCost(me.Id, k) <= budget).OrderByDescending(k => k.Strength).FirstOrDefault();
                if (zone != null && kind != null) s.Do(Command.Summon(kind.Index, SummonTask.Guardia, zone.Id));
            }

            // Influenza: il medio la usa ogni tanto su una città vicina.
            if (style == Style.Medio && day % 10 == 0 && me.Power >= 80 && hero != null)
            {
                var city = st.Map.Regions.Where(r => r.Category == ZoneCategory.Citta && r.OwnerLordId != me.Id).OrderBy(r => r.Id).FirstOrDefault();
                if (city != null) s.Do(Command.Summon(0, SummonTask.Influenza, city.Id));
            }
        }
    }

    public sealed class Options
    {
        public int Seeds = 200, Days = 365, Every = 5;
        public string Mode = SessionSetup.ModeStory, Out = "bilanciamento", BalancePath, WorldPath = "Assets/_Project/Resources/Map/world.json";
        public List<Style> Styles = new List<Style> { Style.Passivo, Style.Medio, Style.Aggressivo };

        public static Options Parse(string[] args)
        {
            var o = new Options();
            for (var i = 0; i + 1 < args.Length; i += 2)
            {
                var v = args[i + 1];
                switch (args[i])
                {
                    case "--seeds": o.Seeds = int.Parse(v, CultureInfo.InvariantCulture); break;
                    case "--days": o.Days = int.Parse(v, CultureInfo.InvariantCulture); break;
                    case "--every": o.Every = int.Parse(v, CultureInfo.InvariantCulture); break;
                    case "--out": o.Out = v; break;
                    case "--mode": o.Mode = v; break;
                    case "--balance": o.BalancePath = v; break;
                    case "--world": o.WorldPath = v; break;
                    case "--styles": o.Styles = v.Split(',').Select(x => Enum.Parse<Style>(x, true)).ToList(); break;
                }
            }
            return o;
        }
    }
}
