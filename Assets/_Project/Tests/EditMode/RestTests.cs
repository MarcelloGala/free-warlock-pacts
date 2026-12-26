using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Ferite, riposi brevi e lunghi, soste in città, cammino di notte e mercato.</summary>
    public class RestTests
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

        private static WorldTrip World(int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            s.level = 3;
            s.power = 5;
            s.branch = Spells.Branches[0].Id;
            s.threads.Add(Beast.PoacherThread);
            s.GoTo(Steps.Mondo);
            return new WorldTrip(s, Map);
        }

        private static void Wound(PhaseOneState s, string who, float left)
        {
            s.wounds.RemoveAll(w => w.who == who);
            s.wounds.Add(new Wound { who = who, lost = (int)(Rest.MaxHp(s, who) * (1 - left)) });
        }

        private static void Read(PhaseOneState s, Func<IReadOnlyList<Line>> script)
        {
            for (var l = script(); s.line < l.Count; l = script())
                if (l[s.line].Choices.Length > 0) Assert.That(s.Pick(l[s.line], 0), Is.True);
                else s.line++;
        }

        [Test]
        public void Wounds_StayAfterAFight_AndGoIntoTheNextOne()
        {
            var s = World().S;
            s.GoTo(Steps.Agguato);
            var f = s.OpenFight();
            foreach (var x in f.S.fighters) x.hp = x.mine ? x.id == Cast.Nello ? 0 : x.maxHp - 5 : 0;
            (f.S.over, f.S.won) = (true, true);
            s.CloseFight();
            Assert.That((Rest.Hp(s, Cast.Ottavia), Rest.Hp(s, Cast.Nello)), Is.EqualTo((Rest.MaxHp(s, Cast.Ottavia) - 5, 1)), "chi cade si rialza con un filo di vita");
            Assert.That((Rest.Needed(s), Rest.CanFight(s)), Is.EqualTo((true, false)));
            s.GoTo(Steps.Agguato);
            Assert.That(s.OpenFight().S.fighters.First(x => x.id == Cast.Ottavia).hp, Is.EqualTo(Rest.MaxHp(s, Cast.Ottavia) - 5));
        }

        [Test]
        public void InDreams_TheyFightHealthy_AndNothingStays()
        {
            var s = World().S;
            Wound(s, Cast.Fosco, 0.5f);
            s.GoTo(Steps.Prova);
            var f = s.OpenFight();
            Assert.That(f.S.fighters.Where(x => x.mine).All(x => x.hp == x.maxHp));
        }

        [Test]
        public void TwoShortRests_ThenALongOne_WhereTheyDream()
        {
            var s = World().S;
            var day = s.day;
            var hour = s.Hour;
            for (var i = 0; i < Rest.Shorts; i++)
            {
                Wound(s, Cast.Ottavia, 0.1f);
                Assert.That(Rest.Stop(s, Steps.Mondo), Is.EqualTo(Steps.Riposo));
                Rest.Short(s);
                Assert.That(Rest.Hp(s, Cast.Ottavia), Is.EqualTo(Rest.MaxHp(s, Cast.Ottavia)), "anche quello breve rende tutta la vita");
            }
            Wound(s, Cast.Ottavia, 0.1f);
            Assert.That(s.Hour, Is.EqualTo(hour + Rest.Shorts * Rest.Hours).Within(0.01f));
            Assert.That(Rest.Stop(s, Steps.Mondo), Is.EqualTo(Steps.RiposoLungo));
            s.GoTo(Rest.FallAsleep(s));
            Assert.That(Timing.Waits(s.step), Is.True, "nel sogno il tempo aspetta");
            Rest.WakeUp(s);
            Assert.That((s.wounds.Count, s.naps, s.day, s.Hour), Is.EqualTo((0, 0, day + 1, TownDay.MorningHour)));
            Assert.That(Rest.Stop(s, Steps.Mondo), Is.EqualTo(Steps.Mondo), "da sani non si fermano");
        }

        [Test]
        public void DuringTheStory_ShortRestsWork_BeforeTheWorldOpens()
        {
            var s = PhaseOneState.New(1);
            s.GoTo(Steps.Sera);
            Wound(s, Cast.Ottavia, 0.6f);
            Assert.That(s.InWorld, Is.False);
            s.GoTo(Rest.Stop(s, Steps.Bacheca, Steps.SognoFogli));
            Assert.That(s.step, Is.EqualTo(Steps.Riposo));
            Assert.That(Rest.Again(s), Is.EqualTo(Steps.Bacheca));
            Assert.That((s.naps, s.wounds.Count), Is.EqualTo((1, 0)));
        }

        [Test]
        public void ShortRests_AreSharedAmongFights()
        {
            var s = World().S;
            for (var i = 0; i < Rest.Shorts; i++)
            {
                Wound(s, Cast.Fosco, 0.9f);
                Assert.That(Rest.Stop(s, Steps.Mondo), Is.EqualTo(Steps.Riposo));
                Rest.Short(s);
                Assert.That(Rest.Needed(s), Is.False);
            }
            Wound(s, Cast.Fosco, 0.9f);
            Assert.That(Rest.Stop(s, Steps.Mondo), Is.EqualTo(Steps.RiposoLungo));
        }

        [Test]
        public void AfterEveryRest_TheRightThingFollows([Values] bool levelReady)
        {
            var s = PhaseOneState.New(1);
            if (levelReady) s.Learn(600);
            Wound(s, Cast.Fosco, 0.5f);
            s.naps = Rest.Shorts;
            s.GoTo(Rest.Stop(s, Steps.Mattina));
            s.GoTo(Rest.FallAsleep(s));
            Assert.That(s.step, Is.EqualTo(levelReady ? Steps.Notte : Steps.SognoRiposo));
            if (levelReady)
            {
                Spells.Learn(s, Spells.Cantrips[0].Act, Spells.Common[0].Act);
                s.GoTo(Steps.DopoProva);
                s.AfterLevel();
                Assert.That((s.step, s.wounds.Count), Is.EqualTo((Steps.Mattina, 0)));
            }
            else
            {
                Read(s, () => Rest.Dream(s));
                Assert.That(s.afterRest, Is.EqualTo(Steps.Mattina));
            }
        }

        [Test]
        public void InACity_TheySleepTheFirstNight_EvenIfTheyAreFine_AndNeverNap([Values] bool hurt)
        {
            var t = World();
            var s = t.S;
            t.W.since = Clock.Now(s);
            t.W.jobs = 9;
            s.Hour = 14;
            if (hurt) Wound(s, Cast.Ottavia, 0.6f);
            string next = null;
            while (next == null) next = t.Stay(0.1f);
            Assert.That((next, s.naps), Is.EqualTo((Steps.RiposoLungo, 0)));
            Assert.That(s.Hour, Is.InRange(20.9f, 21.2f), "aspettano la sera");
            s.GoTo(next);
            Rest.WakeUp(s);
            s.GoTo(Steps.Mondo);
            next = null;
            while (next == null) next = t.Stay(0.1f);
            Assert.That(next, Is.EqualTo(Steps.VotoMondo), "una notte sola");
            // Tornati da un lavoro dormono di nuovo, prima di ripartire.
            Assert.That(Quests.EndOfDay(s), Is.EqualTo(Steps.Mondo));
            next = null;
            while (next == null) next = t.Stay(0.1f);
            Assert.That(next, Is.EqualTo(Steps.RiposoLungo));
        }

        [Test]
        public void Hurt_TheyAreNotAmbushed()
        {
            var t = World();
            t.W.since = -99;
            t.Toured();
            t.W.jobs = 9;
            Assert.That(t.Stay(0), Is.EqualTo(Steps.VotoMondo));
            t.W.stay = false;
            t.Depart();
            Assert.That(t.W.ambushAt, Is.GreaterThan(0), "il primo agguato c'è sempre");
            t.W.ambushAt = t.W.walked + 0.5f;
            Wound(t.S, Cast.Nello, 0.3f);
            Assert.That(t.Walk(1), Is.Not.EqualTo(Steps.Agguato));
            t.W.ambushAt = t.W.walked + 0.5f;
            Wound(t.S, Cast.Nello, 0.6f);
            string next = null;
            while (next == null) next = t.Walk(0.1f);
            Assert.That(next, Is.EqualTo(Steps.Agguato));
        }

        /// <summary>Sono fermi proprio in un punto di riposo lungo la strada.</summary>
        private static bool AtHalt(WorldTrip t)
        {
            var path = t.Path();
            var (x, y, stop) = t.Position();
            if (stop >= path.Count - 1) return false;
            Region a = Map.Get(path[stop]), b = Map.Get(path[stop + 1]);
            return Map.Halts(a.Id, b.Id).Any(h => Math.Abs(a.X + (b.X - a.X) * h.At - x) + Math.Abs(a.Y + (b.Y - a.Y) * h.At - y) < 0.1f);
        }

        [Test]
        public void Halts_AreTheSameBothWays_AndNeverFar()
        {
            foreach (var (a, b) in Map.Roads)
            {
                var there = Map.Halts(a, b);
                if (Map.IsSeaRoad(a, b))
                {
                    Assert.That(there, Is.Empty);
                    continue;
                }
                var back = Map.Halts(b, a).Reverse().ToList();
                Assert.That(back.Select(h => h.Id), Is.EqualTo(there.Select(h => h.Id)));
                for (var i = 0; i < there.Count; i++) Assert.That(there[i].At + back[i].At, Is.EqualTo(1).Within(0.001f));
                var stops = there.Select(h => h.At).Prepend(0).Append(1).ToList();
                var length = WorldMap.Distance(Map.Get(a), Map.Get(b));
                for (var i = 1; i < stops.Count; i++) Assert.That((stops[i] - stops[i - 1]) * length / WorldTrip.UnitsPerHour, Is.InRange(0, 6.4f), $"{a} > {b}");
            }
        }

        [Test]
        public void Wounded_TheyStopAtTheNextHalt_ForTwoHours_AndGoOn()
        {
            var t = World(3);
            var s = t.S;
            t.Enough();
            var road = Map.Roads.First(r => Map.Halts(r.a, r.b).Count > 1);
            (t.W.at, t.W.target, t.W.goal, t.W.last, t.W.route, t.W.ambushAt, t.W.rollAt, t.W.fork) = (road.a, road.b, road.b, road.a, new List<string> { road.a, road.b }, -1, 9999, "");
            s.GoTo(Steps.Cammino);
            s.wounds.Add(new Wound { who = Cast.Ottavia, lost = 3 });
            for (var i = 0; i < Rest.Shorts; i++)
            {
                string next = null;
                while (next == null || next == Steps.Gufo) next = t.Walk(1 / 60f);
                Assert.That(next, Is.EqualTo(Steps.Riposo));
                s.GoTo(next);
                Assert.That(AtHalt(t), Is.True);
                var (at, now) = (t.W.walked, Clock.Now(s));
                s.GoTo(t.Rested(0.5f));
                Assert.That((s.step, Rest.Needed(s), t.W.walked), Is.EqualTo((Steps.Cammino, false, at)));
                Assert.That(Clock.Now(s) - now, Is.EqualTo(Rest.Hours - 0.5f).Within(0.01f));
                Assert.That(Rest.Hours, Is.EqualTo(2));
                s.wounds.Add(new Wound { who = Cast.Ottavia, lost = 3 });
            }
            // Il terzo è lungo: per quello serve un luogo vero, non una panca.
            for (var i = 0; i < 100000 && t.W.last == road.a; i++) Assert.That(t.Walk(0.1f), Is.Null.Or.Not.EqualTo(Steps.Riposo));
        }

        /// <summary>Un mese di vita per conto loro, giocato dai dadi: nessuna scelta del giocatore.</summary>
        [Test]
        public void AMonthAlone_FollowsTheRules()
        {
            int shorts = 0, halts = 0, longs = 0, nights = 0, dreams = 0, fights = 0, stops = 0, jobs = 0, purchases = 0, votes = 0, stayed = 0;
            float nightWalk = 0, days = 0;
            for (var seed = 1; seed <= 12; seed++)
            {
                var t = World(seed);
                var s = t.S;
                t.W.threat = 5;
                var began = Clock.Now(s);
                // Da quando sono in una città; un lavoro non conta come partenza.
                (string at, float since) = (t.W.at, Clock.Now(s));
                var guard = 0;
                var asleep = false;
                while (Clock.Now(s) - began < 30 * 24)
                {
                    Assert.That(guard++, Is.LessThan(100000), $"fermi a {s.step}, giorno {s.day}");
                    string next;
                    var before = Clock.Now(s);
                    if (Timing.Waits(s.step))
                    {
                        Assert.That(asleep, Is.True, "si sogna solo nei riposi lunghi");
                        dreams++;
                    }
                    else asleep = s.step == Steps.RiposoLungo;
                    switch (s.step)
                    {
                        case Steps.Mondo:
                            next = t.Stay(0.1f) ?? Steps.Mondo;
                            break;
                        case Steps.Bacheca:
                            Assert.That(s.Hour, Is.InRange(6.9f, 20.5f));
                            Quests.Look(s, Map);
                            Read(s, () => Errands.Board(s));
                            s.sheetsDreamt = false;
                            if (s.errand == Errands.Leave) t.Enough();
                            else
                            {
                                // Il lavoro, in breve: qualche ora, a volte uno scontro.
                                jobs++;
                                Clock.Pass(s, 9);
                                var errand = Errands.Of(s);
                                s.GoTo(Steps.Bivio);
                                Read(s, () => errand.Decide(s));
                                if (!errand.Peaceful(s))
                                {
                                    s.GoTo(Steps.AttesaLavoro);
                                    Fight(s);
                                    fights++;
                                }
                                errand.Finish(s);
                                Quests.EndOfDay(s);
                                t.Enough();
                            }
                            next = Steps.Mondo;
                            break;
                        case Steps.SognoFogli:
                            Errands.Clear(s);
                            Quests.Refresh(s, Map);
                            Read(s, () => Errands.Night(s));
                            Rest.WakeUp(s);
                            s.sheetsDreamt = true;
                            next = Steps.Bacheca;
                            break;
                        case Steps.SognoMondo:
                            Read(s, t.Night);
                            next = t.EndNight();
                            break;
                        case Steps.SognoRiposo:
                            Read(s, () => Rest.Dream(s));
                            Rest.WakeUp(s);
                            next = s.afterRest;
                            break;
                        case Steps.Riposo:
                            Assert.That(AtHalt(t) || t.Stop != null && t.Stop.CanRestHere, Is.True, "si riposa solo dove c’è un posto per farlo");
                            Assert.That(Rest.Needed(s), Is.True);
                            Assert.That(WorldTrip.IsCity(t.Stop) || t.Stop?.Id == WorldTrip.Home, Is.False, "in città niente riposi brevi");
                            if (t.Stop == null) halts++;
                            Read(s, () => Rest.Talk(s));
                            shorts++;
                            next = t.Rested();
                            break;
                        case Steps.RiposoLungo:
                            Assert.That(t.Stop.CanRestHere, Is.True);
                            if (WorldTrip.IsCity(t.Stop) || t.Stop.Id == WorldTrip.Home) nights++;
                            else Assert.That(s.naps, Is.EqualTo(Rest.Shorts));
                            longs++;
                            next = Rest.FallAsleep(s);
                            // I sogni di livello hanno le loro prove.
                            if (next == Steps.QuartaNotte || next == Steps.SognoQuinto || next == Steps.Notte || next == Steps.TerzaNotte)
                            {
                                s.GoTo(next);
                                s.AfterLevel();
                                next = s.step;
                                }
                            break;
                        case Steps.VotoMondo:
                            Read(s, t.Morning);
                            if (!t.Deciding && WorldTrip.IsCity(t.Here)) 
                            {
                                Assert.That(Clock.Now(s) - since, Is.GreaterThan(9), $"{t.W.at}: almeno una sera e una notte in città");
                                votes++;
                                if (t.W.stay) stayed++;
                            }
                            next = t.Depart();
                            break;
                        case Steps.Cammino:
                            next = t.Walk(0.2f) ?? Steps.Cammino;
                            if (s.Hour < 5 || s.Hour > 22) nightWalk += Clock.Now(s) - before;
                            break;
                        case Steps.Agguato:
                            Assert.That(Rest.CanFight(s), Is.True);
                            Fight(s);
                            fights++;
                            next = s.step;
                            break;
                        case Steps.Gufo:
                            next = Steps.Cammino;
                            break;
                        default:
                            Assert.Fail("Tappa inattesa: " + s.step);
                            return;
                    }
                    Assert.That(Clock.Now(s), Is.GreaterThanOrEqualTo(before - 0.001f), "il tempo va solo avanti");
                    if (next != s.step) s.GoTo(next);
                    if (t.W.at != at)
                    {
                        (at, since) = (t.W.at, Clock.Now(s));
                        if (WorldTrip.IsCity(t.Here)) stops++;
                    }
                }
                days += Clock.Now(s) - began;
                purchases += s.notes.Count(n => n.Contains("comprato"));
            }
            days /= 24;
            TestContext.WriteLine($"in {days:0} giorni: {stops} città, {jobs} lavori, {fights} scontri, {shorts} riposi brevi, {longs} lunghi, di cui {nights} in città, con {dreams} sogni (uno ogni {days / longs:0.0} giorni), {nightWalk:0} ore di cammino di notte, {purchases} acquisti, {stayed} voti su {votes} per restare in città");
            Assert.That(nightWalk, Is.GreaterThan(24));
            Assert.That(longs, Is.GreaterThan(12));
            Assert.That(stops, Is.GreaterThan(24));
        }

        private static void Fight(PhaseOneState s)
        {
            var f = s.OpenFight();
            for (f.NextTurn(); !f.S.over; f.NextTurn()) f.AutoTurn();
            s.CloseFight();
        }

        // ---------------------------------------------------------------- il mercato

        [Test]
        public void AtTheMarket_TheySellJunk_AndBuyWhatTheyNeed_OnceADay()
        {
            var s = World().S;
            foreach (var i in new[] { "gemma", "zanna", "zanna", "pugnale", "razione", "lettera" }) s.Give(i);
            s.KitOf(Cast.Ottavia).coins = 100;
            s.Hour = 3;
            Assert.That(Market.Visit(s), Is.Empty, "di notte è chiuso");
            s.Hour = 10;
            var told = Market.Visit(s);
            TestContext.WriteLine(string.Join("\n", told));
            Assert.That((s.Count("gemma"), s.Count("zanna"), s.Count("pugnale"), s.Count("razione"), s.Count("lettera")), Is.EqualTo((0, 0, 1, 1, 1)), "il pugnale è meglio di quello che ha in mano: non lo vende");
            Assert.That(s.Count(Items.Potion), Is.EqualTo(Market.PotionsWanted(s, Cast.Fosco)));
            Assert.That(s.kits.All(k => k.coins >= 0));
            Assert.That(Market.Visit(s), Is.Empty);
        }
    }
}
