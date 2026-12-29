using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Nessun personaggio dentro una cassa, un muro o un altro personaggio: in nessun luogo, qualunque scena ci si metta.</summary>
    public class StandingTests
    {
        /// <summary>Quello che si muove, sta appeso, o c'è solo ogni tanto e ha già il suo spazio.</summary>
        private static readonly string[] Loose = { "lampadario", "catena", "pale", "tela", "culla", "reliquia", "stendardo0", "stendardo1", "bozzolo", "portone", "breccia" };

        private static readonly (string id, string file, Area room, Func<Spot, float> height, string[] without)[] Places = All().ToArray();

        private static IEnumerable<(string, string, Area, Func<Spot, float>, string[])> All()
        {
            var works = City.Works.SelectMany(w => new[] { w.Id, w.Id + "-cantiere" }).ToArray();
            yield return ("gormash", "gormash", new Area(-17, 19, -12.4f, 10), TownMap.Height, works.Append("barricate").ToArray());
            foreach (var town in CityMap.Towns)
                yield return (CityMap.SceneOf(town), CityMap.SceneOf(town), CityMap.Ground, _ => 0, new string[0]);
            yield return ("piazza", "gormash", new Area(-10, 10, -2, 8), Arena.Square.Height, works.Append("ingresso").ToArray());
            yield return ("salone", "capo", new Area(-6.8f, 6.8f, -4.4f, 4.4f), Arena.Hall.Height, new string[0]);
            yield return ("cripta", "cripta", new Area(-9.6f, 9.6f, -5.2f, 5.2f), Arena.Crypt.Height, new string[0]);
            foreach (var id in new[] { "strada", "bosco", "pascoli", "santuario", "porta", "paesino", "mura" })
                yield return (id, id, new Area(-27, 10, -5.2f, 5.2f), Arena.Of(id).Height, new string[0]);
            yield return ("trono", "trono", new Area(-8, 8, -4.8f, 4.6f), Arena.Throne.Height, new string[0]);
            foreach (var r in TownRooms.All.Concat(TownRooms.InCities))
                yield return (r.Id, r.Id, new Area(-6.8f, 6.8f, -4.4f, 4.4f), _ => 0, new string[0]);
        }

        private static string Root()
        {
            for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Luoghi"))) return Path.Combine(d.FullName, "Assets", "_Project");
            Assert.Ignore("Luoghi non trovati");
            return null;
        }

        /// <summary>Se un luogo cambia, le mappe si riscrivono lanciando questa prova con FWP_SCRIVI=1.</summary>
        [Test]
        public void LeMappeSonoQuelleDeiLuoghi()
        {
            var root = Root();
            var lines = new string[Places.Length];
            System.Threading.Tasks.Parallel.For(0, lines.Length, i =>
            {
                var (id, file, room, height, without) = Places[i];
                var scan = new SolidScan(PlaceModel.Load(File.ReadAllBytes(Path.Combine(root, "Resources", "Luoghi", file + ".bytes"))), height);
                var (width, depth) = Standing.Map.Size(room);
                var full = new byte[(width * depth + 7) / 8];
                for (var k = 0; k < width * depth; k++)
                {
                    var p = new Spot(room.X0 + (k % width + 0.5f) * Standing.Cell, room.D0 + (k / width + 0.5f) * Standing.Cell);
                    if (scan.Inside(p, part => !Loose.Contains(part) && !without.Contains(part))) full[k >> 3] |= (byte)(1 << (k & 7));
                }
                string N(float v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture) + "f";
                lines[i] = $"            [\"{id}\"] = new Map(new Area({N(room.X0)}, {N(room.X1)}, {N(room.D0)}, {N(room.D1)}), \"{Convert.ToBase64String(full)}\")";
            });
            var text = new StringBuilder("using System.Collections.Generic;\n\nnamespace FreeWarlockPacts.Core.PhaseOne\n{\n    /// <summary>Scritto da StandingTests: non si tocca a mano.</summary>\n")
                .Append("    public static partial class Standing\n    {\n        private static readonly Dictionary<string, Map> Maps = new Dictionary<string, Map>\n        {\n")
                .Append(string.Join(",\n", lines)).Append("\n        };\n    }\n}\n").ToString();
            var path = Path.Combine(root, "Scripts", "Core", "PhaseOne", "Standing.Maps.cs");
            if (Environment.GetEnvironmentVariable("FWP_SCRIVI") == "1") File.WriteAllText(path, text);
            Assert.That(File.ReadAllText(path).Replace("\r", "") == text, "un luogo è cambiato: rilancia questa prova con FWP_SCRIVI=1");
        }

        /// <summary>Gli scontri usano queste regole per muoversi: se qui è libero, nel luogo è libero davvero.</summary>
        [Test]
        public void DoveSiCombatte_NonSiEntraNelleCose()
        {
            foreach (var place in Places.Select(p => p.id).Where(p => Arena.Of(p) != null))
            {
                var a = Arena.Of(place);
                Assert.That(a.Place, Is.EqualTo(place));
                for (var x = a.Room.X0; x < a.Room.X1; x += 0.1f)
                for (var d = a.Room.D0; d < a.Room.D1; d += 0.1f)
                    if (!a.Blocked(new Spot(x, d))) Assert.That(Standing.Inside(place, new Spot(x, d)), Is.False);
            }
        }

        /// <summary>La regola vale ovunque si voglia mettere qualcuno: finisce in un posto libero, vicino, e non addosso agli altri.</summary>
        [Test]
        public void ChiunqueSiMetta_FinisceInUnPostoLibero()
        {
            var dice = new Random(7);
            foreach (var (id, _, room, _, _) in Places)
            {
                var arena = Arena.Of(id);
                var map = id == "gormash" ? TownMap.Town : CityMap.IsCity(id) ? CityMap.MapOf(CityMap.TownOf(id)) : TownRooms.Find(id)?.Map;
                var lost = 0;
                for (var i = 0; i < 40; i++)
                {
                    var placed = new List<Spot>();
                    var at = new Spot(room.X0 + 2 + (float)dice.NextDouble() * (room.X1 - room.X0 - 4), room.D0 + 1.5f + (float)dice.NextDouble() * (room.D1 - room.D0 - 3));
                    for (var k = 0; k < 5; k++)
                    {
                        var want = new Spot(at.X + k * 0.4f, at.D);
                        var spot = arena != null ? arena.Stand(want, placed) : map.Stand(want, placed);
                        if (Standing.Inside(id, spot) || placed.Any(o => Standing.Overlap(o, spot))) lost++;
                        placed.Add(spot);
                    }
                }
                // Resta fuori solo chi si vorrebbe nel mezzo di una casa.
                Assert.That(lost, Is.LessThan(id == "gormash" || CityMap.IsCity(id) ? 40 : 8), id);
            }
        }

        /// <summary>La casa dell'ortolana ha due casse accanto alla porta: lì finiva Ottavia, di ritorno da un lavoro.</summary>
        [Test]
        public void DiRitornoDaiLavori_NessunoStaNelleCasse()
        {
            foreach (var place in TownMap.Places)
            foreach (var giver in new[] { "ortolana", "mugnaio", "un forestiero" })
            {
                var s = PhaseOneState.New(3);
                var day = new TownDay(s.town, s.dice);
                var (at, found) = day.BackAt(place.Id, giver);
                var all = day.S.people.Where(p => p.room == "").Select(p => p.At).Append(found).ToList();
                if (giver == "un forestiero") all.Add(at);
                for (var i = 0; i < all.Count; i++)
                {
                    Assert.That(Standing.Inside("gormash", all[i]), Is.False, $"{place.Id}: {all[i].X} {all[i].D}");
                    for (var k = 0; k < i; k++) Assert.That(Standing.Overlap(all[i], all[k]), Is.False, $"{place.Id}: uno sopra l'altro in {all[i].X} {all[i].D}");
                }
            }
        }

        /// <summary>In una giornata qualunque chi è fermo in paese non è dentro niente.</summary>
        [Test]
        public void UnaGiornataInPaese_NessunoSiFermaDentroLeCose()
        {
            for (var seed = 1; seed < 6; seed++)
            {
                var s = PhaseOneState.New(seed);
                var day = new TownDay(s.town, s.dice);
                for (var t = 0; t < 4000; t++)
                {
                    day.Tick(0.1f);
                    foreach (var p in day.S.people.Where(p => !p.Walking && p.room == ""))
                        Assert.That(Standing.Inside("gormash", p.At), Is.False, $"{p.id} in {p.x} {p.d} alle {day.S.hour}");
                }
            }
        }

        [Test]
        public void ChiCammina_GiraAttornoAlleCose()
        {
            // La colonna spezzata al centro della cripta sta proprio in mezzo.
            var path = Arena.Crypt.Route(new Spot(-2, -0.9f), new Spot(2, 0.2f));
            Assert.That(path.Count, Is.GreaterThan(2));
            for (var i = 1; i < path.Count; i++)
            for (var t = 0f; t <= 1; t += 0.05f)
                Assert.That(Standing.Inside("cripta", path[i - 1].Toward(path[i], t)), Is.False);
        }
    }
}
