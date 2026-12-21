using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Generatore di scontri: budget SRD 5.2, pool pesata, guardiani delle reliquie.</summary>
    public class EncounterTests
    {
        [Test]
        public void TheSrdBestiaryIsComplete()
        {
            Assert.AreEqual(325, MonsterTemplate.SrdAll.Count);
            Assert.Greater(MonsterTemplate.SrdAll.Count(m => m.Hostile), 200);
            Assert.IsTrue(MonsterTemplate.SrdAll.All(m => m.Attacks.Count > 0 && m.Xp > 0 && m.Hp > 0));
            var wolf = MonsterTemplate.ById("wolf");
            Assert.AreEqual("Lupo", wolf.Name);
            Assert.AreEqual(50, wolf.Xp);
            Assert.IsTrue(wolf.Has(MonsterTrait.Branco));
            Assert.IsTrue(MonsterTemplate.ById("adult-red-dragon").Has(MonsterTrait.Soffio));
        }

        [Test]
        public void BudgetFollowsTheSrdTable()
        {
            Assert.AreEqual(500, Encounters.BudgetFor(5, EncounterDifficulty.Facile));
            Assert.AreEqual(750, Encounters.BudgetFor(5, EncounterDifficulty.Media));
            Assert.AreEqual(1100, Encounters.BudgetFor(5, EncounterDifficulty.Difficile));
            Assert.AreEqual(4 * 400, Encounters.BudgetFor(new[] { 3, 3, 3, 3 }, EncounterDifficulty.Difficile));
        }

        [Test]
        public void EncountersStayInBudgetAndInPlace()
        {
            var r = new SeededRandom(7);
            for (var i = 0; i < 300; i++)
            {
                var levels = Enumerable.Repeat(1 + i % 12, 1 + i % 4).ToArray();
                var d = (EncounterDifficulty)(i % 3); // il letale (1%) resta letale
                var enc = Encounters.Build(r, levels, d, RegionKind.Bosco);
                Assert.That(enc.Monsters.Count, Is.InRange(1, Encounters.MaxFoes));
                Assert.IsTrue(enc.Monsters.All(m => m.Hostile));
                if (enc.Monsters.Count > 1 || enc.Monsters[0].Xp <= enc.Budget) Assert.LessOrEqual(enc.Xp, enc.Budget);
                Assert.IsTrue(enc.Monsters.All(m => m.LivesIn(RegionKind.Bosco)), "nel bosco solo mostri del bosco");
            }
        }

        [Test]
        public void DeadlyFightsAreRare()
        {
            var r = new SeededRandom(3);
            var weights = new[] { 0.40, 0.40, 0.19, 0.01 };
            var rolls = Enumerable.Range(0, 4000).Select(_ => Encounters.PickDifficulty(r, weights)).ToList();
            var deadly = rolls.Count(d => d == EncounterDifficulty.Letale) / 4000.0;
            var easy = rolls.Count(d => d == EncounterDifficulty.Facile) / 4000.0;
            Assert.That(deadly, Is.InRange(0.003, 0.02));
            Assert.That(easy, Is.InRange(0.36, 0.44));
            var threatened = Enumerable.Range(0, 4000).Select(_ => Encounters.PickDifficulty(r, weights, 100)).Count(d => d == EncounterDifficulty.Letale) / 4000.0;
            Assert.Greater(threatened, deadly, "i luoghi minacciosi sono più pericolosi");
            Assert.LessOrEqual(threatened, 0.05, "il letale resta sotto il tetto anche lì");
        }

        [Test]
        public void RelicGuardiansGrowWithTheRelic()
        {
            var s = FreeWarlockPacts.Core.Simulation.Session.Create(new FreeWarlockPacts.Core.Simulation.SessionSetup { seed = 1, world = "" });
            var quests = s.Sim.State.RelicQuests.OrderBy(q => q.GuardiansXp).ToList();
            Assert.IsTrue(quests.All(q => q.Guardians.Count > 0 && q.Guardians.All(id => MonsterTemplate.ById(id) != null)));
            for (var i = 1; i < quests.Count; i++) Assert.GreaterOrEqual(quests[i].Difficulty, quests[i - 1].Difficulty);
            Assert.AreEqual(3, quests.First(q => q.Id == "rq1").Difficulty);
        }
    
        [Test]
        public void SmallLowLevelPartiesMeetBeatableFoes()
        {
            var r = new SeededRandom(11);
            for (var i = 0; i < 300; i++)
            {
                var d = (EncounterDifficulty)(i % 3); // il letale (1%) resta letale
                var e = Encounters.Build(r, new[] { 1, 1 }, d, null);
                Assert.LessOrEqual(e.Monsters.Max(m => m.Cr), 0.5, "due eroi di livello 1 non incontrano un capo da GS 1 o più");
                Assert.LessOrEqual(e.Monsters.Count, 3, "al livello 1 mai più nemici dei membri +1");
            }
            Assert.AreEqual(EncounterDifficulty.Facile, Encounters.Soften(EncounterDifficulty.Media, 0.6));
            Assert.AreEqual(EncounterDifficulty.Media, Encounters.Soften(EncounterDifficulty.Media, 0.9));
        }
}
}
