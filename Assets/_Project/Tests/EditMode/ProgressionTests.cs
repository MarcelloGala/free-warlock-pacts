using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Salite di livello del warlock (SRD 5.2): pacchetto iniziale e scelte a 3 carte, gratis, una alla volta.</summary>
    public class ProgressionTests
    {
        private static Session Story(int seed = 3)
        {
            var s = Session.Create(new SessionSetup { seed = seed });
            s.ChooseCandidate(0);
            return s;
        }

        [Test]
        public void LevelChoicesFollowTheWarlockTable()
        {
            CollectionAssert.AreEqual(new[] { CardKind.Pacchetto }, WarlockCatalog.LevelChoices(1));
            CollectionAssert.AreEqual(new[] { CardKind.Incantesimo, CardKind.Invocazione, CardKind.Invocazione }, WarlockCatalog.LevelChoices(2));
            CollectionAssert.AreEqual(new[] { CardKind.Trucchetto, CardKind.Incantesimo, CardKind.Talento }, WarlockCatalog.LevelChoices(4));
            CollectionAssert.AreEqual(new[] { CardKind.Incantesimo, CardKind.ArcanoMistico }, WarlockCatalog.LevelChoices(11));
            CollectionAssert.AreEqual(new[] { CardKind.Incantesimo, CardKind.DonoEpico }, WarlockCatalog.LevelChoices(19));
            foreach (var pack in WarlockCatalog.Packages)
            {
                var cards = pack.Bundle.Select(CardPool.Get).ToList();
                Assert.IsTrue(cards.All(c => c != null), pack.Id);
                Assert.AreEqual(2, cards.Count(c => c.Kind == CardKind.Trucchetto), pack.Id);
                Assert.AreEqual(2, cards.Count(c => c.Kind == CardKind.Incantesimo && c.SpellLevel == 1), pack.Id);
                Assert.AreEqual(1, cards.Count(c => c.Kind == CardKind.Invocazione || c.Kind == CardKind.DonoDelPatto), pack.Id);
            }
        }

        [Test]
        public void TheStoryStartsWithThreeFreePackages()
        {
            var s = Story();
            var p = s.FirstPrayer;
            Assert.IsNotNull(p);
            Assert.AreEqual(PrayerType.Crescita, p.Type);
            Assert.AreEqual(CardKind.Pacchetto, p.ChoiceKind);
            Assert.AreEqual(3, p.Choices.Count);
            Assert.AreEqual(0, PrayerRules.Cost(p, PrayerAnswer.Concedi, 2));

            var hero = s.Sim.State.Hero(p.HeroId);
            var pack = p.Choice(1);
            Assert.IsNull(s.Do(Command.Answer(p.Id, PrayerAnswer.Concedi, 1, 0)));
            foreach (var id in pack.Bundle) Assert.IsTrue(hero.Pact.Has(id), id);
            Assert.AreEqual(5, hero.Pact.Cards.Count);
            Assert.IsFalse(hero.LevelLocked);

            // Anche il rivale ha già il suo pacchetto.
            var rival = s.Sim.State.WarlocksOf(s.Sim.Rival.Id).First();
            Assert.AreEqual(5, rival.Pact.Cards.Count);
        }

        [Test]
        public void LevelUpsAreFreeOneChoiceAtATime()
        {
            var s = Story();
            TestUtil.ChooseAllLevelCards(s);
            var sim = s.Sim;
            var hero = sim.PlayerWarlock;
            sim.State.Player.Power = 0;

            sim.GiveXp(hero, Hero.XpForNextLevel(1));
            Assert.AreEqual(2, hero.Level);
            var open = sim.State.Altar.Open.Where(x => x.HeroId == hero.Id && x.Type == PrayerType.Crescita).ToList();
            Assert.AreEqual(1, open.Count, "una scelta alla volta");
            Assert.AreEqual(CardKind.Incantesimo, open[0].ChoiceKind);
            Assert.AreEqual(3, open[0].Choices.Count);
            Assert.IsTrue(hero.LevelLocked);

            var spell = open[0].Choice(2);
            Assert.IsNull(s.Do(Command.Answer(open[0].Id, PrayerAnswer.Concedi, 2, 0)), "gratis anche con 0 Potere");
            Assert.IsTrue(hero.Pact.Has(spell.Id));

            var next = sim.State.Altar.Open.Single(x => x.HeroId == hero.Id && x.Type == PrayerType.Crescita);
            Assert.AreEqual(CardKind.Invocazione, next.ChoiceKind);
            Assert.IsFalse(next.Choices.Any(c => hero.Pact.Has(c.Id) && !c.Repeatable));
            var wanted = next.Requested;
            Assert.IsNull(s.Do(Command.Answer(next.Id, PrayerAnswer.Taci, 0, 0)));
            Assert.IsTrue(hero.Pact.Has(wanted.Id), "se taci sceglie lui quella che voleva");

            var last = sim.State.Altar.Open.Single(x => x.HeroId == hero.Id && x.Type == PrayerType.Crescita);
            Assert.AreEqual(0, last.ChoicesLeft);
            Assert.IsNull(s.Do(Command.Answer(last.Id, PrayerAnswer.Concedi, 0, 0)));
            Assert.IsFalse(hero.LevelLocked);
            Assert.AreEqual(0, sim.State.Player.Power, "le salite di livello non costano Potere");
        }

        [Test]
        public void ThePatronGiftArrivesByItselfAtLevel3()
        {
            var s = Story();
            var sim = s.Sim;
            var hero = sim.PlayerWarlock;
            for (var lvl = 1; lvl < 3; lvl++)
            {
                TestUtil.ChooseAllLevelCards(s);
                sim.GiveXp(hero, Hero.XpForNextLevel(hero.Level));
            }
            TestUtil.ChooseAllLevelCards(s);
            Assert.AreEqual(3, hero.Level);
            Assert.IsTrue(hero.Pact.Has("benedizione_oscuro"));
        }

        [Test]
        public void ChosenSpellsAreCastInBattle()
        {
            var log = new System.Text.StringBuilder();
            for (var seed = 1; seed <= 12; seed++)
            {
                var w = new Hero("w", "Popolano", HeroClass.Warlock, "q", new[] { Trait.Avido, Trait.Curioso }, "salici");
                w.Pact = new PactBond("tessitrice", 1, starter: false);
                foreach (var id in new[] { "deflagrazione_occulta", "nube_pugnali", "fame_hadar", "armatura_agathys", "blocca_persone" })
                    w.Pact.Cards.Add(new OwnedCard(CardPool.Get(id)));
                TestUtil.LevelTo(w, 6);
                w.HealFull();
                var f = new Hero("f", "Guardia", HeroClass.All[0], "q", new[] { Trait.Avido, Trait.Curioso }, "salici");
                TestUtil.LevelTo(f, 6);
                f.HealFull();
                var r = new SeededRandom(seed);
                var party = new[] { Combatant.ForHero(w, BattleSide.Party), Combatant.ForHero(f, BattleSide.Party) }.ToList();
                var b = new Battle(r, party, Battle.GenerateMonsters(r, 8), 8);
                for (var i = 0; i < 200 && b.Outcome == BattleOutcome.Ongoing && !b.WaitingOnPleas; i++)
                    log.AppendLine(b.Step()?.Text);
            }
            var text = log.ToString();
            Assert.IsTrue(text.Contains("Fame di Hadar") || text.Contains("Nube di Pugnali") || text.Contains("Blocca Persone"), "usa gli incantesimi scelti");
            Assert.IsFalse(text.Contains("Maledizione"), "la Maledizione solo se l'ha scelta");
        }
    }
}
