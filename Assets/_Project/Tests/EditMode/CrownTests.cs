using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le grandi città dopo Altamura: i fili, quelli tolti ai rivali, l'ordine, il palazzo, il sovrano, e la vittoria a cinque.</summary>
    public class CrownTests
    {
        private const string Zuggul = "zuggul";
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

        private static IEnumerable<string> Cities => CrownTales.Rulers.Select(r => r.City);

        /// <summary>Altamura è presa, Fosco è al livello 5, e il gruppo sta in questa città.</summary>
        private static WorldTrip After(int seed = 1, string at = Zuggul, int power = 100, bool nello = true)
        {
            var s = PhaseOneState.New(seed);
            s.power = power;
            s.day = 200;
            s.Give(Items.Potion);
            s.threads.AddRange(new[] { Dagna.MillThread, StolenCart.Name, ShrineLights.Name, MissingBoy.Name });
            if (nello) s.threads.Add(Beast.PoacherThread);
            var b = Spells.Branches[Math.Abs(seed) % Spells.Branches.Length];
            Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
            Spells.Specialize(s, b.Id, Spells.Common[0].Act, b.Others[0].Act);
            Spells.Grow(s, Gifts.All[seed % Gifts.All.Length].Id, Spells.Cantrips[1 + seed % 4].Act, Spells.Common[0].Act, Spells.Common[4].Act, b.Others[0].Act);
            s.level = 5;
            Spells.Crown(s, Spells.LastChoices(b).Take(Spells.ChosenLast).Select(x => x.Act).ToArray());
            Conquest.Plant(s);
            s.Remember(Conquest.Finished);
            (s.siege.taken, s.siege.day, s.siege.nestDay) = (true, s.day, s.day);
            s.nestDay = s.day;
            s.GoTo(Steps.Mondo);
            var t = new WorldTrip(s, Map);
            foreach (var v in s.villages) (v.seen, v.taken, v.nestDay) = (true, true, s.day);
            s.world.at = at;
            return t;
        }

        private static readonly string[] Three = { "oste", "fabbro", "mercante" };

        /// <summary>Come <see cref="After"/>, con questi fili e l'ordine già dato.</summary>
        private static PhaseOneState Ready(int seed = 1, string at = Zuggul, string[] threads = null, bool nello = true, int taken = 0)
        {
            var s = After(seed, at, nello: nello).S;
            foreach (var id in Cities.Where(c => c != at).Take(taken)) s.crowns.Add(new CrownState { id = id, taken = true, nestDay = s.day });
            s.crowns.Add(new CrownState { id = at, threads = (threads ?? Three).ToList() });
            Assert.That(Crowns.Order(s, at), Is.True, Crowns.WhyNot(s, at));
            return s;
        }

        private static List<string> Read(PhaseOneState s, Func<IReadOnlyList<Line>> script, int pick = 0)
        {
            var said = new List<string>();
            for (var l = script(); s.line < l.Count; l = script())
            {
                Assert.That(l.Take(said.Count).Select(x => x.Text), Is.EqualTo(said));
                var line = l[s.line];
                Assert.That(line.Who.Length == 0 || Cast.Name(line.Who).Length > 0, Is.True, line.Who);
                Assert.That(line.Text.Contains('—') || line.Text.Contains('\'') || line.Text.Length == 0, Is.False, line.Text);
                said.Add(line.Text);
                if (line.Choices.Length > 0) Assert.That(s.Pick(line, pick % line.Choices.Length), Is.True);
                else s.line++;
            }
            Assert.That(said, Is.Not.Empty);
            return said;
        }

        private static bool Fought(PhaseOneState s)
        {
            var f = s.OpenFight();
            foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
            foreach (var a in f.S.fighters)
            foreach (var b in f.S.fighters.Where(b => b != a)) Assert.That(a.At.To(b.At), Is.GreaterThan(0.5f), a.name + " e " + b.name);
            f.NextTurn();
            for (var i = 0; i < 900 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            Assert.That(f.S.over, Is.True);
            var won = f.S.won;
            s.CloseFight();
            return won;
        }

        private static void Decide(PhaseOneState s, bool won)
        {
            var f = s.OpenFight();
            (f.S.over, f.S.won) = (true, won);
            s.CloseFight();
        }

        /// <summary>Dalla vigilia al trono, vincendo.</summary>
        private static void Conquer(PhaseOneState s, int door = 0, int throne = 0)
        {
            s.GoTo(Steps.VigiliaCitta);
            Read(s, () => CrownTales.Council(s), door);
            s.GoTo(Steps.Palazzo);
            Read(s, () => CrownTales.Palace(s));
            Decide(s, true);
            Assert.That(s.step, Is.EqualTo(Steps.Corona));
            Read(s, () => CrownTales.Throne(s), throne);
            Crowns.Take(s);
            s.GoTo(Steps.Mondo);
        }

        private static void Rival(PhaseOneState s, string who, string city)
        {
            (who == Ages.Hunger ? s.devourer.hers : who == Ages.Ash ? s.ashKing.hers : s.warden.hers).Add(city);
        }

        [Test]
        public void EveryBigCity_HasARuler_AndTheRightName()
        {
            var big = Map.Regions.Where(r => WorldTrip.IsCity(r) && r.Id != "altamura").ToList();
            Assert.That(Cities, Is.EquivalentTo(big.Select(r => r.Id)));
            foreach (var r in CrownTales.Rulers)
            {
                Assert.That((r.CityName, r.Race), Is.EqualTo((Map.Get(r.City).Name, Map.Get(r.City).Race)));
                Assert.That(Cast.Name(r.Voice), Is.EqualTo(r.Name));
                foreach (var text in new[] { r.Who, r.Since, r.Hello, r.Answer, r.Last, r.Yield, r.Weapon }) Assert.That(text.Length > 0 && !text.Contains('—') && !text.Contains('\''), Is.True, r.City + ": " + text);
            }
            Assert.That(CrownTales.Rulers.Select(r => r.Name).Distinct().Count(), Is.EqualTo(CrownTales.Rulers.Length));
        }

        [Test]
        public void EveryBodyInThePalace_HasADrawing()
        {
            var sprites = Path.Combine(TestContext.CurrentContext.TestDirectory);
            for (var d = new DirectoryInfo(sprites); d != null; d = d.Parent)
                if (Directory.Exists(sprites = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Sprites"))) break;
            Assume.That(Directory.Exists(sprites), Is.True);
            var drawn = new HashSet<string>(Directory.GetFileSystemEntries(sprites, "avv-*", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension));
            foreach (var city in Cities)
                foreach (var f in CrownFight.Foes(Ready(1, city, new[] { "fabbro", "ortolana", "mugnaio" }))) Assert.That(drawn.Contains(Residents.SpriteOf(f.kind) ?? f.kind), Is.True, city + ": " + f.kind);
        }

        [Test]
        public void GoodWork_LeavesAThread_AndThreeAreEnough()
        {
            var s = After().S;
            Assert.That(Crowns.WhyNot(s, Zuggul), Does.Contain("0 su 3"));
            foreach (var giver in Three) Finish(s, Zuggul, giver);
            Assert.That((Crowns.Fili(s, Zuggul), Crowns.Unsettled(s, Zuggul), Crowns.WhyNot(s, Zuggul)), Is.EqualTo((3, false, (string)null)));
            Finish(s, Zuggul, "mugnaio");
            Assert.That(Crowns.Fili(s, Zuggul), Is.EqualTo(3), "oltre tre non servono");
        }

        /// <summary>Un lavoro della bacheca fatto bene.</summary>
        private static void Finish(PhaseOneState s, string town, string giver)
        {
            for (var i = 0; i < 40; i++)
            {
                var q = Quests.Invent(s, Map);
                if (q == null) continue;
                (q.town, q.giver) = (town, giver);
                s.quests.Add(q);
                s.errand = q.id;
                var job = Errands.Of(s);
                s.GoTo(Steps.Lavoro);
                Read(s, () => job.Approach(s));
                s.GoTo(Steps.Bivio);
                Read(s, () => job.Decide(s));
                var before = Crowns.Fili(s, town);
                job.Finish(s);
                s.errand = "";
                if (Crowns.Fili(s, town) > before || before >= Crowns.Needed) return;
            }
            Assert.Fail("nessun lavoro finito bene");
        }

        [Test]
        public void TheRivalsThread_CountsAndHelps([ValueSource(typeof(Ages), nameof(Ages.All))] string who)
        {
            var s = After().S;
            Rival(s, who, Zuggul);
            s.crowns.Add(new CrownState { id = Zuggul, threads = { "fabbro" } });
            Assert.That((Crowns.Fili(s, Zuggul), Crowns.WhyNot(s, Zuggul)), Is.EqualTo((2, "Fili in mano tua: 2 su 3.")));
            Crowns.Find(s, Zuggul).threads.Add("oste");
            Assert.That(Crowns.Order(s, Zuggul), Is.True, Crowns.WhyNot(s, Zuggul));
            Assert.That(Crowns.Report(s, Zuggul), Has.Some.EqualTo(CrownTales.Gift(who)));
            int Life(List<Fighter> all) => all.Skip(1).Sum(f => f.hp) + 20 * all.Count(f => f.asleep == 0) + all[0].hp - all[0].yields;
            var helped = Life(CrownFight.Foes(s));
            s.devourer.hers.Clear();
            s.ashKing.hers.Clear();
            s.warden.hers.Clear();
            Assert.That(helped, Is.LessThan(Life(CrownFight.Foes(s))));
        }

        [Test]
        public void TheKingYouNamed_SitsOnTheThrone()
        {
            var s = After().S;
            Rival(s, Ages.Ash, Zuggul);
            var chief = Residents.Open(s, Map, Zuggul).town.Chief;
            s.crowns.Add(new CrownState { id = Zuggul, threads = { "fabbro", "oste" } });
            Assert.That(Crowns.Order(s, Zuggul), Is.True);
            Assert.That((Crowns.Find(s, Zuggul).named, Cast.True(Crowns.Find(s, Zuggul).ruler)), Is.EqualTo((true, chief.name)));
            Conquer(s);
            Assert.That(Crowns.Report(s, Zuggul).Last(), Does.StartWith(chief.name));
        }

        [Test]
        public void TheOrder_NeedsAltamura_AndAFreeCity_AndIsPaidOnce()
        {
            var s = After().S;
            s.crowns.Add(new CrownState { id = Zuggul, threads = Three.ToList() });
            s.siege.taken = false;
            Assert.That(Crowns.WhyNot(s, Zuggul), Is.EqualTo("Prima Altamura."));
            s.siege.taken = true;
            s.devourer.taken.Add(Zuggul);
            Assert.That(Crowns.WhyNot(s, Zuggul), Does.Contain("liberata"));
            s.devourer.taken.Clear();
            s.world.order = s.villages[0].id;
            Assert.That(Crowns.Order(s, Zuggul), Is.False);
            s.world.order = "";
            int power = s.power, price = Crowns.Price(s, Zuggul);
            Assert.That(Crowns.Order(s, Zuggul), Is.True);
            Assert.That((s.power, Crowns.Price(s, Zuggul)), Is.EqualTo((power - price, 0)));
            s.GoTo(Steps.Palazzo);
            Decide(s, false);
            Assert.That((s.step, s.world.order, Crowns.Fili(s, Zuggul), Crowns.Find(s, Zuggul).torn), Is.EqualTo((Steps.RitirataCitta, "", 2, "mercante")));
            Read(s, () => CrownTales.Retreat(s));
            Assert.That(Crowns.WhyNot(s, Zuggul), Does.Contain("2 su 3"));
            Finish(s, Zuggul, "ortolana");
            Assert.That(Crowns.Price(s, Zuggul), Is.Zero);
            Assert.That(Crowns.Order(s, Zuggul), Is.True, "riprovarci è gratis");
            Conquer(s);
            Assert.That(Crowns.Price(s, "barrak"), Is.EqualTo(price + 4));
        }

        [Test]
        public void TheSovereign_IsYourChoice([Values(0, 1)] int throne, [Values(0, 1)] int door)
        {
            var s = Ready();
            Residents.Open(s, Map, Zuggul);
            var before = s.power;
            s.GoTo(Steps.VigiliaCitta);
            Read(s, () => CrownTales.Council(s), door);
            s.GoTo(Steps.Palazzo);
            Read(s, () => CrownTales.Palace(s));
            Decide(s, true);
            before = s.power;
            Read(s, () => CrownTales.Throne(s), throne);
            Assert.That(Crowns.Take(s), Is.EqualTo(door == 0 ? Crowns.Reward : Crowns.Reward + Crowns.Watched));
            var c = Crowns.Find(s, Zuggul);
            Assert.That((c.taken, c.fresh, Crowns.PerDay(c), Residents.Find(s, Zuggul).suspicion, s.world.order), Is.EqualTo((true, throne == 1, throne == 1 ? 3 : 2, throne == 1 ? 3 : 0, "")));
            Assert.That(Scouts.Nests(s), Has.Member(Zuggul));
            Assert.That(CrownTales.Morning(c), Does.Contain(throne == 1 ? "l’oste" : "Gruk"));
            before = s.power;
            var day = s.day;
            var others = Nest.PerDay(s) + Siege.PerDay + s.villages.Count * Villages.PerDay;
            s.day += 2;
            s.GoTo(Steps.Mondo);
            Assert.That(s.power - before, Is.LessThanOrEqualTo(2 * (others + Crowns.PerDay(c))).And.GreaterThan(0));
            Assert.That(c.nestDay, Is.EqualTo(day + 2));
        }

        [Test]
        public void ARivalAtWork_LeavesTheCityYouTake_AndNeverComesBack([ValueSource(typeof(Ages), nameof(Ages.All))] string who)
        {
            var t = After();
            var s = t.S;
            Residents.Open(s, Map, Zuggul);
            if (who == Ages.Hunger) (s.devourer.city, s.devourer.since, s.devourer.next) = (Zuggul, s.day, 1);
            else if (who == Ages.Ash) (s.ashKing.city, s.ashKing.since, s.ashKing.next) = (Zuggul, s.day, 1);
            else (s.warden.city, s.warden.since, s.warden.next) = (Zuggul, s.day, 1);
            s.crowns.Add(new CrownState { id = Zuggul, threads = Three.ToList() });
            Assert.That(Crowns.Order(s, Zuggul), Is.True, "se ci sta ancora lavorando si può");
            Conquer(s);
            Assert.That((s.devourer.city, s.ashKing.city, s.warden.city), Is.Not.EqualTo((Zuggul, "", "")).And.Not.EqualTo(("", Zuggul, "")).And.Not.EqualTo(("", "", Zuggul)));
            for (var i = 0; i < 250; i++)
            {
                s.day += 4;
                t.Open();
                Assert.That(new[] { s.devourer.city, s.ashKing.city, s.warden.city }, Has.No.Member(Zuggul));
            }
            Assert.That(Ages.All.Any(w => Ages.Held(s, w) > 0), Is.True, "altrove vanno avanti");
        }

        [Test]
        public void TheyMarchThere_AndItGoesOnAlone([Values(1, 2, 3, 4)] int seed)
        {
            var t = After(seed, "gormash");
            var s = t.S;
            var near = Cities.Where(c => Map.Path("gormash", c).Count > 1).OrderBy(c => Map.PathLength(Map.Path("gormash", c))).First();
            s.crowns.Add(new CrownState { id = near, threads = Three.ToList() });
            Assert.That(Crowns.Order(s, near), Is.True);
            var auto = new Autopilot(t, Map);
            for (var i = 0; i < 4000 && s.world.order.Length > 0; i++) auto.Advance(Clock.Now(s) + 3, 100);
            Assert.That(s.world.order, Is.Empty);
            Assert.That(Crowns.Taken(s, near) || Crowns.Find(s, near).failed > 0, Is.True);
        }

        // ---------------------------------------------------------------- la vittoria

        /// <summary>Altamura e altre quattro.</summary>
        private static WorldTrip Queen(int seed = 1)
        {
            var t = After(seed);
            foreach (var id in Cities.Take(Ages.Cities - 1)) t.S.crowns.Add(new CrownState { id = id, taken = true, ruler = CrownTales.Of(id).Voice, nestDay = t.S.day });
            return t;
        }

        private static void Sleep(PhaseOneState s)
        {
            (s.afterRest, s.afterDream) = (Steps.Mondo, Steps.SognoRiposo);
            s.GoTo(Rest.FallAsleep(s));
        }

        [Test]
        public void FiveCities_AreAVictory_WhenYouWant([Values(1, 2)] int no)
        {
            var s = Queen().S;
            Assert.That((Crowns.Held(s), Ages.Triumph(s), Ages.News(s).Title), Is.EqualTo((5, true, "Cinque grandi città")));
            Sleep(s);
            Assert.That(s.step, Is.EqualTo(Steps.CentoAnni));
            Read(s, () => Ages.Dream(s), no);
            Ages.Wake(s, Map);
            s.GoTo(Steps.Mondo);
            Assert.That((s.age.won, Crowns.Held(s)), Is.EqualTo((0, 5)), "si aspetta");
            Sleep(s);
            Assert.That(s.step, Is.Not.EqualTo(Steps.CentoAnni));
            s.day += Ages.Wait;
            Sleep(s);
            Assert.That(s.step, Is.EqualTo(Steps.CentoAnni), "lo chiede di nuovo");
        }

        [Test]
        public void AfterTheVictory_SomebodyRemembers([Values(1, 2, 3)] int seed)
        {
            var s = Queen(seed).S;
            Residents.Open(s, Map, Cities.First());
            s.devourer.taken.Add("malakos");
            Sleep(s);
            Read(s, () => Ages.Dream(s), 0);
            Ages.Wake(s, Map);
            s.GoTo(Steps.Mondo);
            Assert.That((s.age.won, s.age.count, s.age.winner, s.level, s.world.at, Crowns.Held(s), Ages.Triumph(s)), Is.EqualTo((1, 0, Ages.Us, 3, WorldTrip.Home, 0, false)));
            Assert.That(s.power, Is.EqualTo(Ages.Kept));
            Assert.That(Ages.All.Sum(w => Ages.Held(s, w)), Is.Zero, "nessun rivale ha già una città");
            foreach (var id in Cities.Take(4)) Assert.That((Crowns.Fili(s, id), Crowns.Taken(s, id)), Is.EqualTo((1, false)));
            Assert.That(Siege.Told(s).Count(), Is.EqualTo(1));
            Assert.That(string.Concat(Ages.News(s).Lines), Does.Contain("hai vinto tu"));
            // E si può fare tutto da capo, con quel filo in mano.
            var c = Crowns.Look(s, Cities.First());
            c.threads.AddRange(new[] { "oste", "fabbro" });
            (s.siege.taken, s.power, s.world.at) = (true, 60, c.id);
            Assert.That(Crowns.Order(s, c.id), Is.True);
            Conquer(s, throne: 1);
            Assert.That(CrownTales.Since(c), Does.Contain("l’oste"));
        }

        [Test]
        public void IfARivalGetsThereToo_ItIsADefeat()
        {
            var s = Queen().S;
            s.day += Ages.Grace;
            s.ashKing.taken.AddRange(Cities.Skip(6).Take(5));
            Assert.That((Ages.Triumph(s), Ages.Winner(s)), Is.EqualTo((false, Ages.Ash)));
        }

        [Test]
        public void ThePalace_IsHard_ButTheThreadsCount()
        {
            const int Tries = 40;
            double Rate(string[] threads, string rival = null, int taken = 0, int door = 0, bool nello = true)
            {
                var wins = 0;
                for (var seed = 1; seed <= Tries; seed++)
                {
                    var s = After(seed, nello: nello).S;
                    foreach (var id in Cities.Where(c => c != Zuggul).Take(taken)) s.crowns.Add(new CrownState { id = id, taken = true, nestDay = s.day });
                    if (rival != null) Rival(s, rival, Zuggul);
                    s.crowns.Add(new CrownState { id = Zuggul, threads = threads.ToList() });
                    Assert.That(Crowns.Order(s, Zuggul), Is.True, Crowns.WhyNot(s, Zuggul));
                    s.Remember(door == 0 ? Crowns.ByKitchen : Crowns.ByDoor);
                    s.GoTo(Steps.Palazzo);
                    if (Fought(s)) wins++;
                }
                return wins / (double)Tries;
            }
            var plain = Rate(Three);
            var loud = Rate(Three, door: 1);
            var last = Rate(Three, taken: 3);
            var alone = Rate(Three, nello: false);
            var two = new[] { "oste", "fabbro" };
            var rivals = Ages.All.Select(w => Rate(two, w)).ToList();
            TestContext.WriteLine($"cucine {plain:P0}, portone {loud:P0}, quarta città {last:P0}, in due {alone:P0}, con i rivali {string.Join(" ", rivals.Select(r => r.ToString("P0")))}");
            Assert.That(plain, Is.InRange(0.55, 0.9));
            Assert.That(last, Is.InRange(0.4, 0.85));
            Assert.That(loud, Is.LessThan(plain + 0.03));
            Assert.That(rivals, Is.All.GreaterThan(plain - 0.05));
        }
    }
}
