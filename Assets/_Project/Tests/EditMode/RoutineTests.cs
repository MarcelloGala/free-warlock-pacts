using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>La giornata in città: ognuno le sue abitudini, negli edifici adatti, nelle ore che restano prima di sera.</summary>
    public class RoutineTests
    {
        private static readonly string[] Party = { Cast.Fosco, Cast.Ottavia, Cast.Nello };
        private static readonly string[] Towns = { WorldTrip.Home, "altamura" };

        private static (PhaseOneState s, TownLife life) At(string town, float hour, int seed = 1)
        {
            var s = PhaseOneState.New(seed);
            (s.day, s.Hour) = (30, hour);
            Routine.Arrive(s.life, town);
            Routine.Plan(s, s.life, Party, Clock.Now(s));
            return (s, s.life);
        }

        [Test]
        public void Cinquanta_EOgnunaHaUnEdificioInOgniCitta()
        {
            Assert.That(Habits.All.Count, Is.EqualTo(50));
            Assert.That(Habits.All.Select(h => h.Id).Distinct().Count(), Is.EqualTo(50));
            Assert.That(Habits.Musts.Select(h => h.Id), Is.EquivalentTo(new[] { Habits.Sell, Habits.Buy, Habits.Seek }));
            foreach (var h in Habits.All)
            {
                Assert.That((h.Name + h.Now + h.Done).Contains("'"), Is.False, h.Id);
                foreach (var town in Towns)
                    Assert.That(CityMap.PlacesOf(town).Any(p => (p.Uses & h.Uses) != 0), $"{h.Id} non si può fare a {town}");
            }
        }

        [Test]
        public void OgniEdificioServeAQualcosa_ESiRaggiungeAPiedi()
        {
            foreach (var town in Towns)
            {
                var places = CityMap.PlacesOf(town);
                var map = CityMap.MapOf(town);
                foreach (var p in places)
                {
                    Assert.That(Habits.All.Any(h => (h.Uses & p.Uses) != 0), p.Id);
                    Assert.That(Standing.Inside(CityMap.SceneOf(town), p.Door), Is.False, p.Id + ": la porta è dentro qualcosa");
                    foreach (var from in places.Where(o => o != p).Select(o => o.Id).Append(""))
                    {
                        var way = CityMap.Way(town, from, p.Id);
                        Assert.That(way.Last().To(p.Door), Is.LessThan(0.8f), $"{town}: da «{from}» a {p.Id} non si passa");
                        for (var i = 2; i < way.Count; i++) Assert.That(map.Straight(way[i - 1], way[i]), $"{town}: da «{from}» a {p.Id} si passa attraverso qualcosa");
                    }
                }
            }
        }

        [Test]
        public void DieciATesta_EDiverse()
        {
            var s = PhaseOneState.New(4);
            var all = Party.Select(who => Habits.Of(s, who, 1)).ToList();
            foreach (var h in all)
            {
                Assert.That(h.mine.Distinct().Count() + Habits.Musts.Count, Is.EqualTo(Habits.Each));
                Assert.That(h.mine.All(id => !Habits.Find(id).Must));
            }
            Assert.That(all.Select(h => string.Join(",", h.mine.OrderBy(x => x))).Distinct().Count(), Is.EqualTo(Party.Length));
            Assert.That(Habits.Of(s, Cast.Fosco, 9), Is.SameAs(all[0]), "restano sue per sempre");
        }

        [Test]
        public void IlGiroStaNelleOreCheRestano([Values(2f, 9.2f, 13f, 16f, 18.8f)] float hour, [Values(0, 1)] int town)
        {
            var most = 0;
            for (var seed = 1; seed < 40; seed++)
            {
                var (s, life) = At(Towns[town], hour, seed);
                foreach (var who in Party)
                {
                    var path = Routine.Path(life, who);
                    most = Math.Max(most, path.Count);
                    var (at, place) = (Math.Max(Clock.Now(s), 30 * 24 + Routine.Starts), "");
                    foreach (var x in path)
                    {
                        Assert.That(x.from, Is.GreaterThanOrEqualTo(at + (place.Length > 0 ? CityMap.Walk(life.town, place, x.place) : 0) - 0.01f), "il tempo di arrivarci");
                        Assert.That(x.until, Is.GreaterThan(x.from));
                        Assert.That((CityMap.Find(x.place).Uses & Habits.Find(x.habit).Uses) != 0, $"{x.habit} non si fa {CityMap.Find(x.place).Where}");
                        (at, place) = (x.until, x.place);
                    }
                    Assert.That(at, Is.LessThanOrEqualTo(30 * 24 + Routine.Gather + 0.02f), "la sera si ritrovano");
                    if (hour > 14) continue;
                    foreach (var h in Habits.Musts) Assert.That(path.Any(x => x.habit == h.Id), $"{who} doveva {h.Id}");
                    Assert.That(path.FindIndex(x => x.habit == Habits.Sell), Is.LessThan(path.FindIndex(x => x.habit == Habits.Buy)), "prima vende, poi compra");
                }
            }
            if (hour > 18) Assert.That(most, Is.LessThan(2));
            else Assert.That(most, Is.GreaterThanOrEqualTo(hour > 14 ? 2 : hour > 10 ? 4 : 6), "più ore, più cose");
        }

        [Test]
        public void QuelloCheNonHannoFatto_LoFannoIlGiornoDopo()
        {
            var (s, life) = At("altamura", 19);
            Routine.Advance(s, life, 31 * 24);
            Assert.That(Routine.Toured(life, Party), Is.False);
            Routine.Plan(s, life, Party, 31 * 24 + 9.2f);
            Assert.That(life.plan.All(x => x.from >= 31 * 24));
            Routine.Advance(s, life, 32 * 24);
            Assert.That(Routine.Toured(life, Party));
        }

        [Test]
        public void ChiHaMonete_CompraPozioni_EUnaCosaMigliore()
        {
            foreach (var who in Party)
            {
                var better = 0;
                for (var seed = 1; seed < 30; seed++)
                {
                    var s = PhaseOneState.New(seed);
                    s.Remember(Beast.Joined);
                    var kit = s.KitOf(who);
                    kit.coins = 400;
                    var body = Wardrobe.BodyOf(s, who);
                    var before = kit.worn.ToList();
                    var told = new List<string>();
                    Market.Buy(s, who, told);
                    Assert.That(who == Cast.Fosco ? s.Count(Items.Potion) : kit.potions, Is.EqualTo(who == Cast.Fosco ? s.PotionsWanted : Market.FriendPotions));
                    Assert.That(kit.coins, Is.GreaterThanOrEqualTo(Market.PotionPrice));
                    if (kit.worn.SequenceEqual(before)) continue;
                    better++;
                    var old = new Kit { who = who, worn = before };
                    var now = kit.worn.Where((id, i) => id != before[i] && id.Length > 0).Select(Items.Find).First();
                    Assert.That(Wardrobe.Gain(old, now, body), Is.GreaterThan(0), $"{now.Name} è peggio di prima");
                }
                Assert.That(better, Is.GreaterThan(5), who);
            }
        }

        [Test]
        public void ConPocheMonete_NienteOggetti()
        {
            var s = PhaseOneState.New(3);
            var kit = s.KitOf(Cast.Ottavia);
            kit.coins = Market.PotionPrice + 5;
            var worn = kit.worn.ToList();
            Market.Buy(s, Cast.Ottavia, new List<string>());
            Assert.That((kit.potions, kit.coins), Is.EqualTo((1, 5)));
            Assert.That(kit.worn, Is.EqualTo(worn));
        }

        [Test]
        public void FoscoVende_MaNonLeCoseRare()
        {
            var s = PhaseOneState.New(3);
            s.Give("gemma");
            var rare = Items.All.First(i => i.Wearable && i.Rarity != Rarity.Comune && !i.Story);
            s.Give(rare.Id);
            Market.Sell(s, Cast.Fosco, new List<string>());
            Assert.That((s.Count("gemma"), s.Count(rare.Id)), Is.EqualTo((0, 1)));
            Assert.That(s.KitOf(Cast.Fosco).coins, Is.GreaterThanOrEqualTo(25));
        }
    }
}
