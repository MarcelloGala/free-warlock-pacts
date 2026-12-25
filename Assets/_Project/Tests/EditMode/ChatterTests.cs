using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I fumetti: chi parla c'è davvero, non si ripete, e quello che scrive il narratore si controlla prima di mostrarlo.</summary>
    public class ChatterTests
    {
        private static readonly string[] Pair = { Cast.Fosco, Cast.Ottavia };

        private const string Eight = "Fosco: Ottavia, ho perso una scarpa.\nOttavia: Ne hai due ai piedi, Fosco.\nFosco: Allora era di un altro.\nOttavia: Di chi?\nFosco: Non lo so. Ma la scarpa era sola.\n" +
            "Ottavia: Le scarpe sole si buttano.\nFosco: L’ho salutata.\nOttavia: Cammina.";

        private static Chatter New(PhaseOneState s = null) => new Chatter(s ?? PhaseOneState.New(1), new SeededRandom(3));

        private static ChatSpot Spot(string where, params string[] present) => new ChatSpot { Where = where, Present = present, Place = "In un posto" };

        [Test]
        public void OgniChiacchieraScritta_HaVociVere_ESiLegge()
        {
            Assert.That(ChatterLines.All.Select(c => c.Id), Is.Unique);
            foreach (var c in ChatterLines.All)
            {
                Assert.That(c.Lines.Length, c.Together ? Is.InRange(Chatter.MinLines, Chatter.MaxLines) : Is.EqualTo(1), c.Lines[0].Text);
                Assert.That(c.Topic.Length > 0, Is.EqualTo(c.Together), c.Lines[0].Text);
                foreach (var l in c.Lines)
                {
                    Assert.That(ChatterLines.IsAnyone(l.Who) || ChatterLines.Voices.ContainsKey(l.Who), $"{c.Id}: chi è {l.Who}?");
                    Assert.That(l.Text.Length, Is.InRange(2, Chatter.MaxLength), l.Text);
                    Assert.That(l.Text, Does.Not.Contain("'"), l.Text);
                }
            }
        }

        [Test]
        public void ChiParlaInCompagnia_SiChiamaPerNome()
        {
            foreach (var c in ChatterLines.All.Where(c => c.Together))
            {
                // Tutti quelli che possono dirla: con i passanti cambia il nome.
                var named = c.Lines.Select(l => l.Who).Distinct().Where(w => !ChatterLines.IsAnyone(w)).ToList();
                var cast = named.Concat(ChatterLines.Passersby.Except(named)).ToList();
                var lines = c.For(cast);
                Assert.That(lines, Is.Not.Null, c.Topic);
                Assert.That(lines.All(l => !l.Text.Contains("{") && l.Text.Length <= Chatter.MaxLength), c.Topic);
                var names = lines.Select(l => ChatterLines.Voices[l.Who].name.ToLowerInvariant()).Distinct().ToList();
                Assert.That(lines.Count(l => names.Any(l.Text.ToLowerInvariant().Contains)), Is.GreaterThanOrEqualTo(2), c.Topic);
            }
        }

        [Test]
        public void ChiRiattaccaDiscorso_LoDice_EChiArrivaAdessoNo()
        {
            var chatter = New();
            var first = chatter.Next(Spot(ChatSpot.Road, Pair));
            Assert.That(chatter.Start(first).Lines[0].Text, Is.EqualTo(first.Lines[0].Text));
            var second = chatter.Next(Spot(ChatSpot.Road, Pair));
            Assert.That(second.Topic, Is.Not.EqualTo(first.Topic));
            var said = chatter.Start(second).Lines;
            Assert.That(said[0].Text, Does.EndWith(second.Lines[0].Text).And.Not.EqualTo(second.Lines[0].Text));
            Assert.That(said.Skip(1), Is.EqualTo(second.Lines.Skip(1)));
            var strangers = chatter.Next(Spot(ChatSpot.Town, "capo", "guardia"));
            Assert.That(chatter.Start(strangers).Lines[0].Text, Is.EqualTo(strangers.Lines[0].Text));
            chatter.Forget();
            var later = chatter.Next(Spot(ChatSpot.Town, "capo", "guardia"));
            Assert.That(chatter.Start(later).Lines[0].Text, Is.EqualTo(later.Lines[0].Text));
        }

        [Test]
        public void ChiChiacchieraInPaese_StaFermo_FinchéNonLoVuoleUnaScena()
        {
            var s = PhaseOneState.New(4);
            var day = new TownDay(s.town, s.dice);
            Assert.That(day.CanStay("ottavia"), Is.False, "tra poco ha la spada da ritirare");
            for (var i = 0; i < 30 && !s.town.Find("p1").Walking; i++) day.Tick(1);
            var p = s.town.Find("p1");
            var at = p.At;
            day.Hold(new[] { "p1", "p2" });
            day.Tick(5);
            Assert.That(p.At.To(at), Is.Zero);
            day.Release(new[] { "p1", "p2" });
            day.Tick(1);
            Assert.That(p.At.To(at), Is.GreaterThan(0));
            day.Hold(new[] { "ottavia" });
            for (var i = 0; i < 40 && day.Held("ottavia"); i++) day.Tick(1);
            Assert.That(day.Held("ottavia"), Is.False);
        }

        [TestCase(ChatSpot.Road)]
        [TestCase(ChatSpot.Fire)]
        [TestCase(ChatSpot.Table)]
        [TestCase(ChatSpot.Pause)]
        public void InDueHannoSempreQualcosaDaDire(string where)
        {
            var s = PhaseOneState.New(1);
            var chatter = New(s);
            var last = "";
            for (var i = 0; i < 120; i++)
            {
                var lines = chatter.Next(Spot(where, Pair))?.Lines;
                Assert.That(lines, Is.Not.Null.And.Not.Empty);
                Assert.That(lines.All(l => Pair.Contains(l.Who)));
                Assert.That(lines[0].Text, Is.Not.EqualTo(last));
                last = lines[0].Text;
            }
        }

        [Test]
        public void NonSiRipetono_FinchéCeNeSonoAltre()
        {
            var s = PhaseOneState.New(1);
            var many = ChatterLines.All.Count(c => c.Where == ChatSpot.Road && c.Fits(s) && c.Together && c.For(Pair) != null);
            var chatter = New(s);
            for (var i = 0; i < many; i++) chatter.Next(Spot(ChatSpot.Road, Pair));
            Assert.That(s.said, Is.Unique);
            Assert.That(s.said.Count, Is.EqualTo(many));
        }

        [Test]
        public void NelSogno_NellaCripta_EAllIncontro_ParlaChiCè()
        {
            Assert.That(New().Next(Spot(ChatSpot.Dream, Cast.Fosco)), Is.Not.Null);
            Assert.That(New().Next(Spot("cripta", Cast.Fosco)), Is.Not.Null);
            Assert.That(New().Next(Spot("incontro", Pair)), Is.Not.Null);
            Assert.That(New().Next(Spot(ChatSpot.Road)), Is.Null);
        }

        [Test]
        public void DalNarratore_PassanoSoloBattuteBuone()
        {
            var spot = Spot(ChatSpot.Road, Pair);
            var good = New().Read(Eight, spot, "una scarpa persa");
            Assert.That(good.Topic, Is.EqualTo("Una scarpa persa"));
            Assert.That(good.Lines.Count, Is.EqualTo(8));
            Assert.That(good.Lines[1].Text, Is.EqualTo("Ne hai due ai piedi, Fosco."));
            var alone = Spot(ChatSpot.Road, Cast.Ottavia);
            Assert.That(New().Read("**Ottavia**: \"Un'altra salita.\"", alone).Lines[0].Text, Is.EqualTo("Un’altra salita."));
            Assert.That(New().Read(string.Join("\n", Eight.Split('\n').Take(6)), spot), Is.Null, "troppo corta");
            Assert.That(New().Read(Eight.Replace("Fosco.", "tu.").Replace("Ottavia,", "Ehi,"), spot), Is.Null, "nessuno si chiama per nome");
            foreach (var bad in new[]
            {
                null, "", "Non so che dire.", "Dagna: Ciao.", "Fosco: (ride) Ciao.", "Fosco: 你好", "Fosco: La Tessitrice mi chiama.", "Fosco: Ciao, Nello.", "Fosco: " + new string('a', Chatter.MaxLength + 1),
                "Fosco: Eh.\nOttavia: Eh.", "Fosco: Ha un nome. Ottavia: È una zattera.", "Fosco: Ho solo sentito voci."
            }) Assert.That(New().Read(string.IsNullOrEmpty(bad) ? bad : bad + "\n" + Eight, spot), Is.Null, bad);
        }

        [Test]
        public void IlNarratore_NonSiRipete()
        {
            var chatter = New();
            var spot = Spot(ChatSpot.Road, Pair);
            Assert.That(chatter.Read(Eight, spot), Is.Not.Null);
            Assert.That(chatter.Read(Eight, spot), Is.Null);
        }

        [Test]
        public void IlPacchettoPerIlNarratore_DiceChiCè_ETaceNeiMomentiDelicati()
        {
            var packet = New().Packet(Spot(ChatSpot.Road, Pair));
            Assert.That(((string[])packet["chi_parla"]).Length, Is.EqualTo(2));
            Assert.That(packet.ContainsKey("esempi"));
            Assert.That(New().Packet(Chatter.Before(PhaseOneState.New(1), "cripta", false, new[] { Cast.Fosco })), Is.Null);
        }

        [Test]
        public void InPaese_SiParlaTraVicini_ENessunoSeNonSiVedeNessuno()
        {
            var s = PhaseOneState.New(4);
            new TownDay(s.town, s.dice).Morning();
            var chatter = New(s);
            var pairs = 0;
            for (var i = 0; i < 60; i++)
            {
                var spot = chatter.InTown(s.town, w => true);
                var people = spot.Present.Select(p => s.town.people.First(w => chatter.Voice(w.id) == p)).ToList();
                if (people.Count == 2)
                {
                    pairs++;
                    Assert.That(people[0].room, Is.EqualTo(people[1].room));
                    Assert.That(people[0].At.To(people[1].At), Is.LessThan(Chatter.Earshot));
                }
                Assert.That(chatter.Next(spot), Is.Not.Null, string.Join(", ", spot.Present));
            }
            Assert.That(pairs, Is.GreaterThan(0));
            Assert.That(chatter.InTown(s.town, w => false), Is.Null);
        }

        [Test]
        public void SeIlNarratoreSiIncanta_NonSiMostra()
        {
            var spot = Spot(ChatSpot.Road, Pair);
            Assert.That(New().Read(Eight, spot), Is.Not.Null);
            Assert.That(New().Read(Eight + "\nFosco: Ho perso una scarpa, Ottavia.", spot).Lines, Has.Count.EqualTo(8), "si tiene il buono e si taglia da dove ricomincia");
            var stuck = "Fosco: Ottavia, le scarpe fanno male.\nOttavia: Non sono state usate, Fosco.\nFosco: Anche se non sono state usate.\nOttavia: Sono nuove, le scarpe.\nFosco: Sento il legno, Ottavia.\n" +
                        "Ottavia: Il legno è duro, Fosco.\nFosco: Anche il legno è duro.\nOttavia: Andiamo avanti, Fosco.";
            Assert.That(New().Read(stuck, spot), Is.Null);
        }
    }
}
