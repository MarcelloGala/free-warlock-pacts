using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Il generatore di missioni, la bacheca e il ritmo con cui arrivano i fili.</summary>
    public partial class QuestTests
    {
        private static WorldMap _map;

        private static WorldMap Map
        {
            get
            {
                if (_map != null) return _map;
                for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                {
                    var p = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Map", "world.json");
                    if (File.Exists(p)) return _map = WorldMap.FromJson(File.ReadAllText(p), 1600f / 480f);
                }
                Assert.Ignore("world.json non trovato");
                return null;
            }
        }

        /// <summary>Fosco al livello che si vuole, con o senza Nello.</summary>
        private static PhaseOneState At(string step, int seed = 1, int level = 3, bool nello = true)
        {
            var s = PhaseOneState.New(seed);
            s.power = 9;
            s.threads.Add(Dagna.MillThread);
            if (nello) s.threads.Add(Beast.PoacherThread);
            for (s.Learn(new[] { 0, 0, 600, 1800, 3600, 6000 }[level]); s.level < level;) Dream(s, seed);
            s.GoTo(step);
            return s;
        }

        private static void Dream(PhaseOneState s, int seed)
        {
            s.Sleep(Steps.Mattina);
            Choose(s, seed);
        }

        private static void Choose(PhaseOneState s, int seed)
        {
            var b = Spells.BranchOf(s.branch) ?? Spells.Branches[seed % Spells.Branches.Length];
            if (s.step == Steps.Notte)
            {
                Spells.Learn(s, Spells.Cantrips[seed % 5].Act, Spells.Common[seed % 5].Act);
                s.GoTo(Steps.DopoProva);
            }
            else if (s.step == Steps.TerzaNotte)
            {
                Spells.Specialize(s, b.Id, Spells.Common[seed % 5].Act, b.Others[seed % 4].Act);
                s.GoTo(Steps.DopoRamo);
            }
            else if (s.step == Steps.QuartaNotte)
            {
                Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips.First(c => !s.spells.Contains(c.Act.ToString())).Act, Spells.Choices(b).Take(3).Select(x => x.Act).ToArray());
                s.GoTo(Steps.DopoCrescita);
            }
            else if (s.step == Steps.SognoQuinto)
            {
                Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
                s.GoTo(Steps.DopoUltima);
            }
            else return;
            s.AfterLevel();
        }

        private static readonly HashSet<string> Seen = new HashSet<string>();

        /// <summary>Legge una scena fino in fondo; quello che è già stato detto non deve cambiare, e nessuno parla se non c'è.</summary>
        private static void Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, params int[] picks)
        {
            var said = new List<string>();
            var n = 0;
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said));
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                if (!s.WithNello) Assert.That(line.Who, Is.Not.EqualTo(Cast.Nello), line.Text);
                foreach (var text in line.Choices.Select(c => c.Text).Append(line.Text))
                {
                    Assert.That(text, Does.Not.Contain("{").And.Not.Contain("  ").And.Not.Contain("—"));
                    Assert.That(text.Trim(), Is.Not.Empty);
                    Seen.Add(text);
                }
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, n < picks.Length ? picks[n++] : 0), Is.True);
                else s.line++;
            }
        }

        private static bool Fight(PhaseOneState s, Arena arena)
        {
            var f = s.OpenFight();
            foreach (var a in f.S.fighters) Assert.That(arena.Blocked(a.At), Is.False, s.errand + " " + a.name);
            Assert.That(f.S.fighters.Select(x => x.id).Distinct().Count(), Is.EqualTo(f.S.fighters.Count));
            for (f.NextTurn(); !f.S.over; f.NextTurn()) f.AutoTurn();
            s.CloseFight();
            return f.S.won;
        }

        /// <summary>Un lavoro dalle tracce al ritorno. Rende se hanno vinto (o non hanno combattuto).</summary>
        /// <param name="lucky">La prova del bivio riesce comunque: serve a vedere i finali, non i dadi (quelli sono in QuestTests.Checks).</param>
        private static bool Do(PhaseOneState s, int trace, int end, bool lucky = true)
        {
            var errand = Errands.Of(s);
            var won = true;
            s.GoTo(Steps.Lavoro);
            Read(s, () => Errands.Of(s).Approach(s), trace);
            s.GoTo(Steps.Bivio);
            Read(s, () => Errands.Of(s).Decide(s), end);
            if (lucky && Quests.Find(s, s.errand)?.checks.Find(c => c.what == Checks.Turning) is { } turn) turn.roll = Math.Max(turn.roll, turn.target);
            Assert.That(errand.End(s), Is.InRange(0, 2));
            if (!errand.Peaceful(s))
            {
                s.GoTo(Steps.AttesaLavoro);
                Read(s, () => Errands.Of(s).Before(s));
                won = Fight(s, errand.Arena);
            }
            s.GoTo(Steps.DopoLavoro);
            Read(s, () => Errands.Of(s).After(s));
            Clock.Sleep(s);
            s.GoTo(Steps.RitornoLavoro);
            Clock.Until(s, TownDay.HomeHour);
            Read(s, () => Errands.Of(s).Home(s));
            errand.Finish(s);
            return won;
        }

        /// <summary>La sera a Gormash: dormono sempre, e sognano. Rende quanti sogni hanno fatto, fogli esclusi.</summary>
        private static int Evening(PhaseOneState s, int seed, Rests count)
        {
            s.GoTo(Quests.EndOfDay(s));
            if (s.step == Steps.SeraFilo)
            {
                // Di solito il giocatore dice di sì; ogni tanto no, e ogni tanto non risponde.
                var roll = s.dice.NextDouble();
                Read(s, () => Silk.Evening(s), roll < 0.7 ? 0 : roll < 0.85 ? 1 : 2);
                s.GoTo(Quests.EndOfDay(s));
            }
            Assert.That(s.step, Is.EqualTo(Steps.RiposoLungo), "a Gormash si dorme ogni sera");
            count.Long++;
            s.GoTo(Rest.FallAsleep(s));
            var dreams = s.step == Steps.SognoFogli ? 0 : 1;
            Choose(s, seed);
            if (s.step == Steps.SognoRiposo)
            {
                Read(s, () => Rest.Dream(s), seed % 3);
                Rest.WakeUp(s);
                s.GoTo(s.afterRest);
            }
            Assert.That(s.wounds.Count == 0 || s.step == Steps.SognoFogli);
            return dreams;
        }

        private sealed class Rests
        {
            public int Long;
        }

        /// <summary>La mattina in bacheca; se la notte non hanno sognato i fogli il giocatore non dice niente.</summary>
        private static string Vote(PhaseOneState s, int whisper = 0, bool dream = true)
        {
            if (!dream)
            {
                Quests.Dawn(s);
                Quests.Look(s, Map);
                Read(s, () => Errands.Board(s));
                return s.errand;
            }
            s.GoTo(Steps.SognoFogli);
            Errands.Clear(s);
            Quests.Refresh(s, Map);
            Read(s, () => Errands.Night(s), whisper);
            Rest.WakeUp(s);
            s.GoTo(Steps.Bacheca);
            Read(s, () => Errands.Board(s));
            return s.errand;
        }

        // ---------------------------------------------------------------- le storie

        [Test]
        public void EveryStory_ReachesTheEnd_Everywhere([Values] bool nello)
        {
            var ends = new HashSet<(string, int)>();
            foreach (var story in Story.All)
            foreach (var place in story.Places)
            for (var trace = 0; trace < 3; trace++)
            for (var end = 0; end < 4; end++)
            {
                var givers = Folk.Of("altrove").Where(story.Suits).ToList();
                var n = trace * 4 + end;
                var s = At(Steps.Lavoro, 1 + n, nello ? 3 : 2, nello);
                (s.bond, s.nello) = (n % 5 - 2, n % 3 - 1);
                var q = new Quest { id = "foglio-1", story = story.Truth, town = WorldTrip.Home, giver = givers[n % givers.Count].Id, place = place, blame = story.Blames[n % story.Blames.Length], born = 1, worse = n % 2 };
                s.quests.Add(q);
                s.errand = q.id;
                var errand = Story.Of(q);
                foreach (var text in new[] { errand.Title, errand.Sheet, errand.TooLate, errand.OnTheWay(s) }) Seen.Add(text);
                Assert.That(Cast.Name(errand.Found).Length > 0 || errand.Found == "lupo", Is.True, errand.Found);
                var (xp, coins) = (s.Experience, s.KitOf(Cast.Ottavia).coins);
                var paid = 0;
                Do(s, trace, end, n % 3 > 0);
                paid = s.KitOf(Cast.Ottavia).coins - coins;
                ends.Add((story.Truth, errand.End(s)));
                Assert.That(q.done, Is.True);
                Assert.That(paid, Is.GreaterThanOrEqualTo(0));
                Assert.That(s.Experience, Is.GreaterThan(xp));
                Assert.That(errand.Outcome(s), Is.Not.Empty);
                Assert.That(s.threads.Count, Is.EqualTo(nello ? 2 : 1), "un lavoro qualunque non dà fili");
                Assert.That(Journal.Quests(s).Any(e => e.Title == errand.Title), Is.True);
            }
            Assert.That(Story.All.SelectMany(t => Enumerable.Range(0, 3).Select(e => (t.Truth, e))).Where(e => !ends.Contains(e)), Is.Empty);
            TestContext.WriteLine($"{Seen.Count} frasi diverse");
            if (Environment.GetEnvironmentVariable("FRASI") is { } file) File.WriteAllLines(file, Seen);
        }

        [Test]
        public void TheTruth_IsHiddenByTheSheet_AndFoundInTheTraces()
        {
            // Chi legge le tracce con attenzione evita lo scontro in almeno un finale che agli altri costa caro.
            foreach (var story in Story.All)
            {
                bool Peace(int trace, int end)
                {
                    var s = At(Steps.Lavoro);
                    s.quests.Add(new Quest { id = "foglio-1", story = story.Truth, town = WorldTrip.Home, giver = "oste", place = story.Places[0], blame = story.Blames[0] });
                    s.errand = "foglio-1";
                    Read(s, () => Errands.Of(s).Approach(s), trace);
                    s.GoTo(Steps.Bivio);
                    Read(s, () => Errands.Of(s).Decide(s), end);
                    return Errands.Of(s).Peaceful(s);
                }
                Assert.That(Enumerable.Range(1, 3).Count(e => Peace(1, e)), Is.GreaterThanOrEqualTo(Enumerable.Range(1, 3).Count(e => Peace(0, e))), story.Truth);
            }
        }

        // ---------------------------------------------------------------- la bacheca

        [Test]
        public void TheBoard_NeverRepeatsItself_AndPointsToRealPlaces()
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var s = At(Steps.SognoFogli, seed);
                Quests.Refresh(s, Map);
                var sheets = Quests.Here(s).ToList();
                Assert.That(sheets.Count, Is.EqualTo(3));
                Assert.That(sheets.Select(q => q.giver).Distinct().Count(), Is.EqualTo(3));
                Assert.That(sheets.Select(q => Story.Of(q).Fact).Distinct().Count(), Is.EqualTo(3));
                foreach (var q in sheets)
                {
                    Assert.That(Map.Neighbors(WorldTrip.Home), Does.Contain(q.toward));
                    Assert.That(Story.Of(q).Sheet, Does.Contain(q.towardName).Or.Not.Contain("verso"));
                    s.errand = q.id;
                    var leg = Quests.Leg(s, Map);
                    Assert.That(leg.To, Is.InRange(0.01f, 0.9f));
                }
                var before = sheets.Select(q => q.id).ToList();
                Quests.Refresh(s, Map);
                Assert.That(Quests.Here(s).Select(q => q.id), Is.EqualTo(before), "nella stessa sera non cambia");
            }
        }

        [Test]
        public void IgnoredTroubles_GetWorse_AndThenItIsTooLate()
        {
            var s = At(Steps.SognoFogli, 3);
            Quests.Refresh(s, Map);
            var q = Quests.Here(s).First();
            var (sheet, force) = (Story.Of(q).Sheet, q.force);
            s.day += Quests.WorseAfter;
            Quests.Refresh(s, Map);
            Assert.That((q.worse, q.force > force, Story.Of(q).Sheet.Length > sheet.Length), Is.EqualTo((1, true, true)));
            s.day += Quests.GoneAfter - Quests.WorseAfter;
            Quests.Refresh(s, Map);
            Assert.That((q.gone, q.missed, Quests.RegardOf(s, q.giver)), Is.EqualTo((true, true, -1)));
            s.GoTo(Steps.Bacheca);
            Assert.That(Errands.Board(s).Any(l => l.Text.Contains(Story.Of(q).TooLate)), Is.True);
            s.day++;
            Quests.Refresh(s, Map);
            Assert.That(q.missed, Is.False);
        }

        [Test]
        public void ASheet_GetsEasier_WhenTheyGrow()
        {
            var s = At(Steps.SognoFogli, 5, 2, false);
            Quests.Refresh(s, Map);
            var q = Quests.Here(s).First();
            var before = Danger.Ratio(s, Story.Of(q).Others(s));
            var grown = At(Steps.SognoFogli, 5, 4);
            Assert.That(Danger.Ratio(grown, Story.Of(q).Others(grown)), Is.GreaterThan(before * 1.5f));
        }

        [Test]
        public void AWhisper_OftenMovesTheVote_ButNotAlways()
        {
            int moved = 0, all = 0, against = 0;
            for (var seed = 1; seed <= 60; seed++)
            for (var whisper = 1; whisper <= 3; whisper++)
            {
                string Try(int devotion, out string wanted)
                {
                    var s = At(Steps.SognoFogli, seed);
                    s.devotion = devotion;
                    Quests.Refresh(s, Map);
                    wanted = Errands.Open(s)[whisper - 1];
                    return Vote(s, whisper);
                }
                all++;
                if (Try(2, out var w) == w) moved++;
                if (Try(-5, out var x) == x) against++;
            }
            TestContext.WriteLine($"ascoltato {moved} su {all}; da chi non ti dà più retta {against}");
            Assert.That(moved / (float)all, Is.InRange(0.55f, 0.92f));
            Assert.That(against, Is.LessThan(all / 4));
        }

        [Test]
        public void InTheWorld_TheyWorkAWhile_ThenVoteTheRoad()
        {
            for (var seed = 1; seed <= 12; seed++)
            {
                var s = At(Steps.Mondo, seed, 5);
                s.Remember(Conquest.Finished);
                var trip = new WorldTrip(s, Map);
                Assert.That(s.InWorld, Is.True);
                var city = Map.Regions.Where(WorldTrip.IsCity).OrderBy(r => r.Id).ElementAt(seed);
                s.world.at = city.Id;
                s.world.trips = 1;
                var jobs = 0;
                while (trip.Offers)
                {
                    if (Vote(s) == Errands.Leave)
                    {
                        trip.Enough();
                        s.GoTo(Steps.Mondo);
                        break;
                    }
                    Assert.That(Quests.Find(s, s.errand).town, Is.EqualTo(city.Id));
                    if (Errands.Of(s).Walk is { } walk)
                    {
                        s.GoTo(walk);
                        Assert.That(trip.Leg, Is.Not.Null);
                        Assert.That(trip.Skip(), Is.EqualTo(Steps.Lavoro));
                    }
                    Do(s, seed % 3, seed % 4);
                    s.GoTo(Quests.Next(s));
                    Assert.That((s.step, s.world.at), Is.EqualTo((Steps.Mondo, city.Id)));
                    Assert.That(++jobs, Is.LessThanOrEqualTo(3));
                }
                Assert.That(trip.Offers, Is.False);
                Assert.That(trip.Night(), Is.Not.Empty);
            }
        }

        // ---------------------------------------------------------------- il ritmo

        /// <summary>
        /// Gormash dall'inizio alla fine, giocata dai dadi: i cinque fili arrivano uno alla volta con altri lavori in mezzo, e chi non li prende
        /// tutti arriva comunque dal capo.
        /// </summary>
        [Test]
        public void TheSilk_ComesLittleByLittle_AmongOtherJobs()
        {
            var levels = new Dictionary<string, List<int>>();
            var others = new List<int>();
            var days = new List<int>();
            var purse = new List<int>();
            var threads = new List<int>();
            var dreams = 0;
            int longs = 0, evenings = 0;
            List<int> before = new List<int>(), first = new List<int>();
            var reached = Enumerable.Range(0, 5).Select(_ => new Dictionary<int, int>()).ToArray();
            int won = 0, fought = 0;
            var span = 0;
            var waits = new List<int>();
            int bought = 0, drunk = 0, dry = 0;
            var grades = new (int won, int all)[4];
            for (var seed = 1; seed <= 40; seed++)
            {
                var s = PhaseOneState.New(seed);
                s.power = 5;
                void Note(string when)
                {
                    if (!levels.TryGetValue(when, out var l)) levels[when] = l = new List<int>();
                    l.Add(s.level);
                }
                void Story(string step)
                {
                    s.GoTo(step);
                    var f = s.OpenFight();
                    for (f.NextTurn(); !f.S.over; f.NextTurn()) f.AutoTurn();
                    s.CloseFight();
                }
                var rests = new Rests();
                void Night()
                {
                    dreams += Evening(s, seed, rests);
                }
                do Story(Steps.Soglia);
                while (s.goblinHp > 0 && s.xp == 0);
                Story(Steps.Strada);
                Story(Steps.Bosco);
                Beast.Join(s);
                Dagna.Finish(s);
                Night();
                var order = new List<string>();
                var readyOn = int.MaxValue;
                for (var turn = 0; turn < 120; turn++)
                {
                    if (s.step == Steps.MattinaLavori)
                    {
                        Clock.Until(s, TownDay.EveningHour);
                        OddJobs.Finish(s);
                        order.Add("lavoro");
                        Night();
                        continue;
                    }
                    Assert.That(s.step, Is.EqualTo(Steps.SognoFogli).Or.EqualTo(Steps.Bacheca));
                    var open = s.threads.Count + 1;
                    Vote(s, seed % 2 == 0 ? 0 : s.dice.Range(0, 3), s.step == Steps.SognoFogli);
                    var had = s.Count(Items.Potion);
                    Market.Visit(s);
                    bought += s.Count(Items.Potion) - had;
                    had = s.Count(Items.Potion);
                    if (had == 0) dry++;
                    if (s.errand == Relic.Name) break;
                    if (s.errand == Beast.PoacherThread)
                    {
                        Note("bestia");
                        before.Add(order.Count);
                        first.Add(s.day);
                        Story(Steps.Attesa);
                        Beast.Finish(s);
                        order.Add("filo");
                    }
                    else
                    {
                        var silk = Errands.All.Any(e => e.Id == s.errand);
                        if (silk) Note($"filo {open}");
                        var grade = Errands.Of(s).Grade(s);
                        var ok = Do(s, s.dice.Range(0, 3), s.dice.Range(0, 4));
                        var peace = Errands.Of(s).Peaceful(s);
                        if (!peace) fought++;
                        if (!peace && ok) won++;
                        if (!peace) (grades[(int)grade].all, grades[(int)grade].won) = (grades[(int)grade].all + 1, grades[(int)grade].won + (ok ? 1 : 0));
                        order.Add(silk ? "filo" : "lavoro");
                    }
                    drunk += Math.Max(0, had - s.Count(Items.Potion));
                    var ready = s.LevelReady ? readyOn = Math.Min(readyOn, s.day) : int.MaxValue;
                    var level = s.level;
                    Night();
                    if (s.level > level && ready < int.MaxValue)
                    {
                        waits.Add(s.day - ready);
                        readyOn = int.MaxValue;
                    }
                    for (var l = 2; l <= 4; l++) if (s.level == l && !reached[l].ContainsKey(seed)) reached[l][seed] = order.Count;
                }
                Assert.That(s.errand, Is.EqualTo(Relic.Name), "prima o poi il capo li chiama, e ci vanno");
                Assert.That(s.threads.Count, Is.GreaterThanOrEqualTo(3));
                for (var i = 1; i < order.Count; i++) Assert.That(order[i] == "filo" && order[i - 1] == "filo", Is.False, "mai due fili di seguito");
                Note("capo");
                span += s.day;
                (longs, evenings) = (longs + rests.Long, evenings + order.Count);
                Story(Steps.Cripta);
                Rest.Mend(s);
                Story(Steps.Scorta);
                Relic.Finish(s);
                s.Sleep(Steps.Consiglio);
                Note("ordine");
                others.Add(order.Count(o => o == "lavoro"));
                threads.Add(s.threads.Count);
                days.Add(s.day);
                purse.Add(s.KitOf(Cast.Fosco).coins);
            }
            foreach (var l in levels) TestContext.WriteLine($"{l.Key}: " + string.Join(", ", l.Value.GroupBy(x => x).OrderBy(g => g.Key).Select(g => $"livello {g.Key} {g.Count()}")));
            TestContext.WriteLine($"{evenings / 40f:0.0} sere, {longs / 40f:0.0} riposi lunghi, {dreams / 40f:0.0} sogni oltre ai fogli");
            TestContext.WriteLine($"altri lavori {others.Min()}-{others.Max()} (media {others.Average():0.0}), giorni {days.Min()}-{days.Max()} (media {days.Average():0}), fili dal capo: {string.Join(", ", threads.GroupBy(x => x).OrderBy(g => g.Key).Select(g => $"{g.Key}×{g.Count()}"))}; scontri vinti {won} su {fought}: {string.Join(", ", grades.Select((g, i) => $"{Danger.Name((Danger.Grade)i)} {g.won}/{g.all}"))}");
            TestContext.WriteLine($"un riposo lungo ogni {span / (float)longs:0.0} giorni; un livello pronto aspetta il sogno {waits.DefaultIfEmpty().Average():0.0} giorni, al massimo {waits.DefaultIfEmpty().Max()}");
            TestContext.WriteLine($"pozioni: {bought / 40f:0.0} comprate, almeno {drunk / 40f:0.0} bevute, {dry / 40f:0.0} partenze senza; monete di Fosco alla fine {purse.Average():0}");
            TestContext.WriteLine($"lavori prima della bestia {before.Average():0.0} (giorno {first.Average():0}); lavori fatti al livello " + string.Join(", ", Enumerable.Range(2, 3).Select(l => $"{l}: {reached[l].Values.DefaultIfEmpty().Average():0.0}")));
            foreach (var (when, level) in new[] { ("bestia", 2), ("filo 4", 3), ("ordine", 5) })
                Assert.That(levels[when].Count(x => x >= level) / (float)levels[when].Count, Is.GreaterThan(0.8f), when);
            Assert.That(threads.Count(t => t == 5), Is.GreaterThan(5), "chi aspetta li trova tutti e cinque");
        }
    }
}
