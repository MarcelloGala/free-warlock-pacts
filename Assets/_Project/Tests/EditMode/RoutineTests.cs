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
        private static readonly string[] Towns = CityMap.Towns.Prepend(WorldTrip.Home).ToArray();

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
                        for (var i = 2; i < way.Count; i++) Assert.That(way[i - 1].To(way[i]) < 0.6f || map.Straight(way[i - 1], way[i]), $"{town}: da «{from}» a {p.Id} si passa attraverso qualcosa: {way[i - 1].X} {way[i - 1].D}, {way[i].X} {way[i].D}");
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
                        Assert.That((CityMap.Find(life.town, x.place).Uses & Habits.Find(x.habit).Uses) != 0, $"{x.habit} non si fa {CityMap.Find(life.town, x.place).Where}");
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
                    Assert.That(Market.Potions(s, who), Is.EqualTo(Market.PotionsWanted(s, who)));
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
        public void SeQualcosaServeAUnCompagno_GlieloDa_InveceDiVenderla()
        {
            var s = PhaseOneState.New(3);
            s.Give(Items.Longsword);
            var told = new List<string>();
            Market.Sell(s, Cast.Fosco, told);
            Assert.That(s.KitOf(Cast.Ottavia)[Slot.Arma], Is.EqualTo(Items.Longsword));
            Assert.That(s.Count(Items.Longsword), Is.EqualTo(0));
            Assert.That(told, Has.Count.EqualTo(1));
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

        [Test]
        public void PerStrada_NessunoStaDentroLeCose_NeAddossoAgliAltri([Range(0, 18)] int which)
        {
            var (town, seed) = (CityMap.Towns.ElementAt(which), which + 1);
            var (s, life) = At(town, Routine.Starts, seed);
            var now = Clock.Now(s);
            var walk = new CityWalk(life, Party, new[] { "p1", "p2", "p3", "guardia", "musica" }, now, seed);
            const float dt = 0.1f;
            var still = walk.Everyone.ToDictionary(p => p, p => 0);
            var seen = new HashSet<string>();
            for (var end = now + Routine.Gather - Routine.Starts; now < end; now += dt / Timing.TownHour)
            {
                walk.Tick(dt, now, _ => false);
                foreach (var p in walk.Everyone)
                {
                    still[p] = p.Walking || p.Hidden ? 0 : still[p] + 1;
                    Assert.That(p.At.X, Is.InRange(-21f, 21f), p.Id);
                    if (p.Place.Length > 0 && walk.Party.Contains(p)) seen.Add(p.Id + p.Place);
                }
                var here = walk.Everyone.Where(p => still[p] > 10).ToList();
                foreach (var p in here)
                {
                    Assert.That(Standing.Inside(CityMap.SceneOf(town), p.At), Is.False, $"{p.Id} dentro qualcosa al {p.Place}");
                    foreach (var o in here.Where(o => o != p)) Assert.That(Standing.Overlap(p.At, o.At), Is.False, $"{p.Id} e {o.Id} al {p.Place}");
                }
            }
            foreach (var who in Party)
                foreach (var stop in Routine.Path(life, who))
                    Assert.That(seen, Does.Contain(who + stop.place), "non c’è mai arrivato");
        }

        [Test]
        public void InOgniEdificioChiusoSiEntra_EDentroCiSiMuove()
        {
            foreach (var place in CityMap.PlacesOf("altamura").Where(p => !p.Open))
            {
                var scene = CityMap.RoomOf("altamura", place.Id);
                var room = TownRooms.Find(scene);
                Assert.That(room, Is.Not.Null, place.Id);
                Assert.That((CityMap.TownOf(scene), CityMap.KindOf(scene)), Is.EqualTo(("altamura", room.Id)));
                if (room.HostHeight == 0) Assert.That(Standing.Inside(scene, room.HostAt), Is.False, place.Id + ": chi serve è dentro qualcosa");
                foreach (var (at, _) in room.Visitors)
                {
                    Assert.That(Standing.Inside(scene, at), Is.False, $"{place.Id}: {at.X} {at.D} è dentro qualcosa");
                    var way = room.Map.Path(room.Find(TownRooms.Exit).Door, at);
                    Assert.That(way.Count > 0 && way.Last().To(at) < 0.6f, $"{place.Id}: a {at.X} {at.D} non si arriva");
                }
            }
        }

        [Test]
        public void Dentro_ChiSegueIlGiroEntraDallaPorta_EdEsceInTempo([Values(0, 5, 11, 17)] int which)
        {
            var (s, life) = At(CityMap.Towns.ElementAt(which), Routine.Starts, which + 1);
            const float dt = 0.1f;
            var rooms = 0;
            foreach (var who in Party)
            foreach (var stay in Routine.Stays(life, who).Where(x => x.From > 0 && x.Until < 1e6f && CityMap.RoomOf(life.town, x.Place) != null))
            {
                rooms++;
                var now = stay.From;
                var room = new CityRoom(life, stay.Place, Party, new[] { "p1", "p2" }, now, rooms);
                var door = room.Room.Find(TownRooms.Exit).Door;
                Assert.That(room.People.Find(p => p.Id == who).At.To(door), Is.LessThan(1.6f), "entra dalla porta");
                var still = new Dictionary<CityRoom.Person, int>();
                Spot last = door;
                var far = 0f;
                for (; now < stay.Until - 0.001f; now += dt / Timing.TownHour)
                {
                    room.Tick(dt, now, _ => false);
                    if (room.People.Find(p => p.Id == who) is { } me) (last, far) = (me.At, Math.Max(far, me.At.To(door)));
                    foreach (var p in room.People) still[p] = p.Walking ? 0 : still.TryGetValue(p, out var n) ? n + 1 : 1;
                    // L’oste sta dietro al bancone, sulla sua pedana.
                    var here = room.People.Where(p => still[p] > 3 && (p.Id != TownRooms.Keeper || room.Room.HostHeight == 0)).ToList();
                    foreach (var p in here)
                    {
                        Assert.That(Standing.Inside(stay.Place == "osteria" ? "locanda" : stay.Place, p.At), Is.False, $"{p.Id} dentro qualcosa: {stay.Place} {p.At.X} {p.At.D}");
                        foreach (var o in here.Where(o => o != p)) Assert.That(Standing.Overlap(p.At, o.At), Is.False, $"{p.Id} e {o.Id}: {stay.Place} {p.At.X} {p.At.D}");
                    }
                }
                Assert.That(far, Is.GreaterThan(1.5f), $"è rimasto sulla porta: {stay.Place}");
                Assert.That(last.To(door), Is.LessThan(1.6f), $"non è tornato alla porta: {stay.Place}, {stay.Until - stay.From:0.00} ore");
                room.Tick(dt, stay.Until + 0.01f, _ => false);
                Assert.That(room.People.Any(p => p.Id == who), Is.False);
            }
            Assert.That(rooms, Is.GreaterThan(5));
        }

        [Test]
        public void AGormash_IlPaeseSegueIlGiro([Values(1, 2, 3)] int seed)
        {
            var (s, life) = At(WorldTrip.Home, Routine.Starts, seed);
            var town = new TownDay(s.town, s.dice);
            town.Again();
            // Le scene scritte li fermano per strada: qui si guarda un giorno in cui non ce ne sono.
            for (var i = 0; i < s.town.scenes.Count; i++) s.town.scenes[i] = (int)SceneStatus.Seen;
            for (var i = 0; i < s.town.laterScenes.Count; i++) s.town.laterScenes[i] = (int)SceneStatus.Seen;
            var day = 24f * s.day;
            town.Rounds = who => Party.Contains(who) ? Routine.Heading(life, who, day + town.S.hour) : "";
            town.S.hour = Routine.Starts;
            var late = 0;
            var checks = 0;
            while (town.S.hour < Routine.Gather)
            {
                town.Tick(0.1f, true);
                foreach (var who in new[] { Cast.Fosco, Cast.Ottavia })
                {
                    // Un'ora dopo l'inizio della tappa ci deve essere, dentro o lì davanti.
                    var stop = Routine.Path(life, who).Find(x => x.from + 0.6f < day + town.S.hour && day + town.S.hour < x.until);
                    if (stop == null) continue;
                    var w = town.S.Find(who);
                    checks++;
                    if (w.inside ? w.room != stop.place : w.At.To(TownMap.Find(stop.place).Door) > 3) late++;
                }
            }
            Assert.That(checks, Is.GreaterThan(100));
            Assert.That(late, Is.LessThan(checks / 10));
        }
    }
}
