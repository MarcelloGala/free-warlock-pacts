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

        private static Chatter New(PhaseOneState s = null) => new Chatter(s ?? PhaseOneState.New(1), new SeededRandom(3));

        private static ChatSpot Spot(string where, params string[] present) => new ChatSpot { Where = where, Present = present, Place = "In un posto" };

        [Test]
        public void OgniChiacchieraScritta_HaVociVere_ESiLegge()
        {
            Assert.That(ChatterLines.All.Select(c => c.Id), Is.Unique);
            foreach (var c in ChatterLines.All)
            {
                Assert.That(c.Lines.Length, Is.InRange(1, 4), c.Id);
                foreach (var l in c.Lines)
                {
                    Assert.That(ChatterLines.IsAnyone(l.Who) || ChatterLines.Voices.ContainsKey(l.Who), $"{c.Id}: chi è {l.Who}?");
                    Assert.That(l.Text.Length, Is.InRange(2, Chatter.MaxLength), l.Text);
                    Assert.That(l.Text, Does.Not.Contain("'"), l.Text);
                }
            }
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
                var lines = chatter.Next(Spot(where, Pair));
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
            var many = ChatterLines.All.Count(c => c.Where == ChatSpot.Road && c.Fits(s) && c.For(Pair) != null);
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
            var good = New().Read("Fosco: Ho perso una scarpa.\nOttavia: Ne hai due ai piedi.", spot);
            Assert.That(good.Select(l => l.Who), Is.EqualTo(Pair));
            Assert.That(good[1].Text, Is.EqualTo("Ne hai due ai piedi."));
            Assert.That(New().Read("**Ottavia**: \"Un'altra salita.\"", spot)[0].Text, Is.EqualTo("Un’altra salita."));
            foreach (var bad in new[]
            {
                null, "", "Non so che dire.", "Dagna: Ciao.", "Fosco: (ride) Ciao.", "Fosco: 你好", "Fosco: La Tessitrice mi chiama.", "Fosco: Ciao, Nello.", "Fosco: " + new string('a', Chatter.MaxLength + 1),
                "Fosco: Eh.\nOttavia: Eh.", "Fosco: Ha un nome. Ottavia: È una zattera.", "Fosco: Ho solo sentito voci."
            }) Assert.That(New().Read(bad, spot), Is.Null, bad);
        }

        [Test]
        public void IlNarratore_NonSiRipete()
        {
            var chatter = New();
            var spot = Spot(ChatSpot.Road, Pair);
            Assert.That(chatter.Read("Fosco: Mi prude il naso.", spot), Is.Not.Null);
            Assert.That(chatter.Read("Fosco: Mi prude il naso.", spot), Is.Null);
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
    }
}
