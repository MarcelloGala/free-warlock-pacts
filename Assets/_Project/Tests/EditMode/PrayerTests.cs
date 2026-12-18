using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class PrayerTests
    {
        [Test]
        public void LevelsMatchTheSrdTable()
        {
            CollectionAssert.AreEqual(new[] { PrayerType.Sussurro }, PrayerRules.PrayersForLevel(2));
            CollectionAssert.AreEqual(new[] { PrayerType.Voto }, PrayerRules.PrayersForLevel(3));
            CollectionAssert.IsEmpty(PrayerRules.PrayersForLevel(4));
            CollectionAssert.AreEquivalent(new[] { PrayerType.Rivelazione, PrayerType.Sussurro }, PrayerRules.PrayersForLevel(15));
            CollectionAssert.AreEqual(new[] { PrayerType.Ascensione }, PrayerRules.PrayersForLevel(20));
        }

        [Test]
        public void VotoAtLevelThreeAsksForAPactBoon()
        {
            var hero = new HeroFactory(new SeededRandom(1)).Create("salici");
            hero.Pact = new PactBond("tessitrice", 1);
            var (card, alts) = PrayerRules.ChooseRequest(hero, PrayerRules.KindFor(PrayerType.Voto, 3), 3, new SeededRandom(2));
            Assert.AreEqual(CardKind.DonoDelPatto, card.Kind);
            Assert.AreEqual(2, alts.Count);
        }

        [Test]
        public void PrerequisitesAreRespected()
        {
            var hero = new HeroFactory(new SeededRandom(1)).Create("salici");
            hero.Pact = new PactBond("tessitrice", 1);
            var eligible = PrayerRules.Eligible(hero, CardKind.Invocazione, 12);
            Assert.IsFalse(eligible.Any(c => c.Id == "lama_assetata"), "serve il Patto della Lama");
            hero.Pact.Cards.Add(new OwnedCard(CardPool.Get("patto_lama")));
            Assert.IsTrue(PrayerRules.Eligible(hero, CardKind.Invocazione, 12).Any(c => c.Id == "lama_assetata"));
        }

        [Test]
        public void TraitsAndMemoriesSteerTheRequest()
        {
            // Vanitoso + Vendicativo umiliato da un nobile: deve volere Fascino/Vendetta, non Conoscenza.
            var random = new SeededRandom(3);
            var hero = new Hero("h1", "Odile Brasca", HeroClass.All[0], "ride ai funerali", new[] { Trait.Vanitoso, Trait.Vendicativo }, "altamura");
            hero.Pact = new PactBond("tessitrice", 1);
            hero.Remember(new Memory(1, "umiliata dal barone", Tag.Fascino, Tag.Vendetta));
            var (card, _) = PrayerRules.ChooseRequest(hero, CardKind.Invocazione, 5, random);
            Assert.IsTrue(card.Tags.Contains(Tag.Fascino) || card.Tags.Contains(Tag.Vendetta) || card.Tags.Contains(Tag.Maschera), card.Name);
        }

        [Test]
        public void AnswerCostsFollowTheDocument()
        {
            var card = CardPool.Get("esplosione_agonizzante"); // Raro: 10
            var p = new Prayer("p", PrayerType.Sussurro, "h", "l", 1, 2, card, new Card[0], new PactPrice[0], 100);
            Assert.AreEqual(10, PrayerRules.Cost(p, PrayerAnswer.Concedi));
            Assert.AreEqual(5, PrayerRules.Cost(p, PrayerAnswer.ConcediColPrezzo));
            Assert.AreEqual(15, PrayerRules.Cost(p, PrayerAnswer.Sostituisci));
            Assert.AreEqual(30, PrayerRules.Cost(p, PrayerAnswer.Rilancia));
            Assert.AreEqual(0, PrayerRules.Cost(p, PrayerAnswer.Taci));
        }

        [Test]
        public void FanaticLovesSilence()
        {
            var p = new Prayer("p", PrayerType.Sussurro, "h", "l", 1, 2, CardPool.Get("vista_del_diavolo"), new Card[0], new PactPrice[0], 100);
            var fanatic = new Hero("h", "X", HeroClass.All[0], "q", new[] { Trait.Fanatico, Trait.Avido }, "salici") { Pact = new PactBond("l", 1), Attitude = PowerAttitude.Calcolatore };
            var other = new Hero("h2", "Y", HeroClass.All[0], "q", new[] { Trait.Curioso, Trait.Avido }, "salici") { Pact = new PactBond("l", 1), Attitude = PowerAttitude.Calcolatore };
            Assert.AreEqual((1, 2), PrayerRules.BondDelta(p, PrayerAnswer.Taci, fanatic));
            Assert.AreEqual((-1, 2), PrayerRules.BondDelta(p, PrayerAnswer.Taci, other));
        }

        [Test]
        public void AltarKeepsAtMostFiveAndBurnsCandles()
        {
            var altar = new Altar();
            Prayer Make(string id, long candle) => new Prayer(id, PrayerType.Sussurro, "h" + id, "l", 1, 2, null, null, null, candle);
            for (var i = 0; i < 5; i++) Assert.IsEmpty(altar.Add(Make("p" + i, 100 + i)));
            var dropped = altar.Add(Make("p5", 500));
            Assert.AreEqual(1, dropped.Count);
            Assert.AreEqual("p0", dropped[0].Id);
            var expired = altar.Burn(101);
            Assert.AreEqual(1, expired.Count);
            Assert.AreEqual(4, altar.Open.Count);
        }
    }
}
