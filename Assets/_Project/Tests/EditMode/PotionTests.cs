using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Pozioni di guarigione SRD 5.2: tipo e quantità crescono col livello.</summary>
    public class PotionTests
    {
        private Balance _saved;

        [SetUp]
        public void Save()
        {
            _saved = Balance.Current;
            Balance.Current = new Balance { potionLevels = new[] { 1, 5, 11, 17 }, potionCap = new[] { 1, 2, 3, 4 }, potionDrinkBelow = 0.4 };
        }

        [TearDown] public void Restore() => Balance.Current = _saved;

        private static Hero Make(string id, int cls, int level)
        {
            var h = new Hero(id, "Eroe " + id, HeroClass.All[cls], "q", new[] { Trait.Avido, Trait.Curioso }, "salici");
            TestUtil.LevelTo(h, level);
            h.HealFull();
            return h;
        }

        /// <summary>Uno scontro in cui l'eroe ha già tirato l'iniziativa: si va avanti fino al suo turno.</summary>
        private static BattleAction TurnOf(Battle b, Hero h)
        {
            for (var i = 0; i < 20; i++)
            {
                var a = b.Step();
                if (a?.ActorId == h.Id) return a;
            }
            return null;
        }

        /// <summary>Un bersaglio che incassa senza fare quasi danni.</summary>
        private static Combatant Dummy() => Combatant.ForMonster("m", "Fantoccio", MonsterTemplate.All.First(), 1);

        [Test]
        public void KindAndNumberFollowTheLevel()
        {
            Assert.AreEqual(PotionKind.Guarigione, PotionRules.ForLevel(4));
            Assert.AreEqual(PotionKind.Maggiore, PotionRules.ForLevel(5));
            Assert.AreEqual(PotionKind.Superiore, PotionRules.ForLevel(11));
            Assert.AreEqual(PotionKind.Suprema, PotionRules.ForLevel(20));
            Assert.AreEqual(1, PotionRules.Cap(1));
            Assert.AreEqual(4, PotionRules.Cap(17));
            Assert.AreEqual("8d4+8", PotionRules.Formula(PotionKind.Superiore));
            Assert.AreEqual(45, PotionRules.Average(PotionKind.Suprema));
        }

        [Test]
        public void RestockFillsThenReplacesOldPotions()
        {
            var h = Make("a", 0, 1);
            h.RestockPotions(5);
            Assert.AreEqual(1, h.PotionCount, "non si supera il massimo del livello");
            TestUtil.LevelTo(h, 5);
            h.RestockPotions(1);
            Assert.AreEqual(1, h.Potions(PotionKind.Guarigione));
            Assert.AreEqual(1, h.Potions(PotionKind.Maggiore));
            h.RestockPotions(1);
            Assert.AreEqual(2, h.Potions(PotionKind.Maggiore), "la vecchia pozione viene cambiata");
            Assert.AreEqual(2, h.PotionCount);
        }

        [Test]
        public void CommonersCarryNone()
        {
            var h = new Hero("w", "Popolano", HeroClass.Warlock, "q", new[] { Trait.Avido, Trait.Curioso }, "salici");
            h.RestockPotions(3);
            Assert.AreEqual(0, h.PotionCount);
        }

        [Test]
        public void WoundedHeroDrinksAsBonusActionAndStillActs()
        {
            var hero = Make("a", 6, 5); // Maga
            hero.RestockPotions(2);
            hero.Hp = 2;
            var b = new Battle(new SeededRandom(4), new[] { Combatant.ForHero(hero, BattleSide.Party) }, new[] { Dummy() }, 1);
            var a = TurnOf(b, hero);
            if (a == null) Assert.Inconclusive("caduta prima del suo turno");
            StringAssert.Contains("beve una Pozione di Guarigione Maggiore", a.Text);
            Assert.AreEqual(1, hero.PotionCount);
            Assert.IsTrue(a.Hits.Any(x => x.Kind == HitKind.Heal && x.TargetId == "a"));
            Assert.IsTrue(a.Text.Contains("lancia") || a.Text.Contains("contro CA"), "l'azione resta libera");
        }

        [Test]
        public void HealthyHeroKeepsThePotion()
        {
            var hero = Make("a", 0, 5);
            hero.RestockPotions(2);
            var b = new Battle(new SeededRandom(4), new[] { Combatant.ForHero(hero, BattleSide.Party) }, new[] { Dummy() }, 1);
            TurnOf(b, hero);
            Assert.AreEqual(2, hero.PotionCount);
        }

        [Test]
        public void FallenCompanionGetsAPotion()
        {
            var fighter = Make("a", 0, 5);
            fighter.RestockPotions(2);
            var fallen = Make("b", 6, 5);
            fallen.Hp = 0;
            var side = new[] { fighter, fallen }.Select(h => Combatant.ForHero(h, BattleSide.Party)).ToList();
            var b = new Battle(new SeededRandom(4), side, new[] { Dummy() }, 1);
            var a = TurnOf(b, fighter);
            StringAssert.Contains("fa bere una Pozione di Guarigione Maggiore a Eroe b", a.Text);
            Assert.Greater(fallen.Hp, 0);
            Assert.AreEqual(1, fighter.PotionCount);
        }

        [Test]
        public void AdventurersStartWithPotionsAndUseThemInTheWorld()
        {
            var sim = TestUtil.NewSim();
            Assert.IsTrue(sim.State.Alive.Where(h => !h.IsCommoner).All(h => h.PotionCount == PotionRules.Cap(h.Level)));
            var drunk = false;
            for (var i = 0; i < 60 * FreeWarlockPacts.Core.World.Calendar.TicksPerDay && !drunk; i++)
            {
                sim.Tick();
                drunk = sim.State.Parties.Any(p => p.Log.Any(l => l.Contains("Pozione di Guarigione") && (l.Contains(" beve ") || l.Contains(" fa bere "))));
                Assert.IsTrue(sim.State.Alive.All(h => h.PotionCount <= PotionRules.Cap(h.Level)));
            }
            Assert.IsTrue(drunk, "in 60 giorni qualcuno beve una pozione");
        }

        [Test]
        public void PleaClosesWhenACompanionRevivesTheWarlock()
        {
            var sim = TestUtil.NewSim();
            var warlock = TestUtil.PlayerWarlock(sim);
            var friend = sim.State.Alive.First(h => !h.IsWarlock && !h.IsCommoner);
            friend.RegionId = warlock.RegionId;
            TestUtil.LevelTo(friend, 5);
            friend.HealFull();
            friend.RestockPotions(2);
            var party = sim.CreateParty(new[] { warlock, friend }, sim.State.Map.Places.First(r => r.Id != warlock.RegionId).Id, MissionType.Avventura, "prova");
            var side = new[] { warlock, friend }.Select(h => Combatant.ForHero(h, BattleSide.Party)).ToList();
            var battle = new Battle(new SeededRandom(1), side, new[] { Dummy() }, 1);
            party.Battle = battle;
            party.State = PartyState.Battaglia;
            warlock.Hp = 0;
            warlock.Dying = true;
            var plea = sim.CreatePrayer(warlock, PrayerType.Supplica, warlock.Level, "prova");
            Assert.IsNotNull(sim.State.Altar.Find(plea.Id));
            sim.Focus(party.Id);
            for (var i = 0; i < 10 && warlock.Dying; i++) sim.StepFocusedBattle();
            Assert.IsFalse(warlock.Dying, "il compagno gli dà la pozione");
            Assert.IsNull(sim.State.Altar.Find(plea.Id), "la Supplica non serve più");
        }
    }
}
