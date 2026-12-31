using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Gli oggetti magici: bonus giusti per il livello a cui si trovano, e poteri che fanno quello che dicono.</summary>
    public class MagicItemTests
    {
        private static readonly Item[] Magic = Items.All.Where(i => i.Wearable && i.Rarity != Rarity.Comune).ToArray();

        private static Fighter Put(Fighter f, float x)
        {
            f.MoveTo(new Spot(x, 0.6f));
            return f;
        }

        private static Fighter Hero(params string[] perks)
        {
            var f = Put(Bestiary.Fosco(20, 40, 0), 4);
            f.perks.AddRange(perks);
            f.toHit = 30;
            return f;
        }

        private static Fighter Goblin(float x, int hp = 200) => Put(Bestiary.Goblin("goblin", "goblin", hp), x);

        private static Fight Begin(int seed, params Fighter[] fighters)
        {
            var f = Fight.Start(Arena.Road, new SavedDice(seed), fighters, "fosco");
            f.NextTurn();
            return f;
        }

        /// <summary>Danni medi di un colpo, con e senza un potere.</summary>
        private static double Damage(Act act, Action<Fighter> foe, params string[] perks)
        {
            var sum = 0;
            for (var seed = 1; seed <= 400; seed++)
            {
                var g = Goblin(act == Act.Lama ? 5 : 8);
                foe?.Invoke(g);
                var before = g.hp;
                Begin(seed, Hero(perks), g).Use(act, "goblin");
                sum += before - g.hp;
            }
            return sum / 400.0;
        }

        [Test]
        public void ABonus_NeverCostsMoreThanTheLevelItComesAt()
        {
            foreach (var level in Magic.GroupBy(i => i.Level).OrderBy(g => g.Key))
                TestContext.WriteLine($"{level.Key}: {string.Join(", ", level.Where(i => !i.Id.EndsWith("-1") && !i.Id.EndsWith("-2")).Select(i => $"{i.Name} ({Items.Worth(i):0.0})"))}");
            foreach (var i in Magic.Where(i => i.Rarity != Rarity.Leggendario))
            {
                Assert.That(i.Level, Is.InRange(2, PhaseOneState.MaxLevel), i.Name);
                Assert.That(Items.Worth(i), Is.GreaterThan(0).And.LessThanOrEqualTo(i.Level + 0.01), i.Name);
                Assert.That(i.Rarity, Is.EqualTo(i.Level == 2 ? Rarity.NonComune : i.Level < 5 ? Rarity.Raro : Rarity.MoltoRaro), i.Name);
            }
            // A ogni livello c'è qualcosa di nuovo, per chi combatte e per chi ha un patto.
            for (var l = 2; l <= PhaseOneState.MaxLevel; l++)
            {
                Assert.That(Magic.Count(i => i.Level == l && !i.Earned), Is.GreaterThanOrEqualTo(6), "livello " + l);
                Assert.That(Magic.Any(i => i.Level == l && !i.Earned && (i.Pact || i.BoltHit > 0)), Is.True, "livello " + l);
            }
        }

        [Test]
        public void TheChoiceOfMissions_GivesPrizesOfTheRightSize()
        {
            foreach (var i in Items.All.Where(i => i.Earned)) Assert.That(i.Level, Is.LessThanOrEqualTo(3), i.Name + " si può avere già al livello 2 o 3");
        }

        [Test]
        public void NobodyFinds_WhatIsTooStrongForThem()
        {
            for (var level = 1; level <= PhaseOneState.MaxLevel; level++)
            {
                var got = new List<Item>();
                for (var seed = 1; seed <= 300; seed++)
                {
                    var s = PhaseOneState.New(seed);
                    s.level = level;
                    var foe = Bestiary.Thug("capo", "Sgherro", 30, "sgherro");
                    (foe.hp, foe.yields) = (0, 5);
                    Loot.Collect(s, new FightState { fighters = new List<Fighter> { Bestiary.Fosco(20, 20, 0), foe } });
                    got.AddRange(s.found.Select(Items.Find));
                }
                TestContext.WriteLine($"livello {level}: {got.Count} su 300, {string.Join(", ", got.GroupBy(i => i.Level).OrderBy(g => g.Key).Select(g => $"{g.Count()} del {g.Key}"))}");
                Assert.That(got.All(i => i.Level <= level), Is.True);
                if (level == 1) Assert.That(got, Is.Empty);
                else Assert.That(got.Count(i => i.Level == level), Is.GreaterThan(got.Count / 2));
            }
        }

        [Test]
        public void Shops_SellMagic_OfTheRightLevel_AndOnlyOnce()
        {
            var bought = 0;
            for (var level = 1; level <= PhaseOneState.MaxLevel; level++)
                for (var seed = 1; seed <= 8; seed++)
                {
                    var s = PhaseOneState.New(seed);
                    s.level = level;
                    for (var day = 0; day < 40; day++)
                    {
                        s.day++;
                        s.Hour = 12;
                        s.KitOf(Cast.Fosco).coins = s.KitOf(Cast.Ottavia).coins = 700;
                        Market.Visit(s);
                    }
                    var got = s.found.Select(Items.Find).ToList();
                    Assert.That(got.All(i => i.Level <= level), Is.True);
                    Assert.That(s.found.Distinct().Count(), Is.EqualTo(s.found.Count));
                    var worn = new[] { Cast.Fosco, Cast.Ottavia }.SelectMany(w => s.KitOf(w).Worn).Where(i => i.Level > level).Select(i => i.Name);
                    Assert.That(worn, Is.Empty);
                    bought += got.Count;
                }
            TestContext.WriteLine($"{bought / 40f:0.0} cose magiche comprate in 40 giorni con le tasche piene");
            Assert.That(bought, Is.GreaterThan(20));
        }

        [Test]
        public void DamagePowers_DoWhatTheySay()
        {
            var blade = Damage(Act.Lama, null);
            Assert.That(Damage(Act.Lama, null, Items.Flame) - blade, Is.EqualTo(3.5).Within(0.8));
            Assert.That(Damage(Act.Lama, null, Items.Opener) - blade, Is.EqualTo(3.5).Within(0.8));
            Assert.That(Damage(Act.Lama, null, Items.Keen) - blade, Is.InRange(0.2, 1.6));
            Assert.That(Damage(Act.Lama, null, Items.Finisher), Is.EqualTo(blade).Within(0.001));
            void Hurt(Fighter g) => g.hp = 90;
            Assert.That(Damage(Act.Lama, Hurt, Items.Finisher) - Damage(Act.Lama, Hurt), Is.EqualTo(3.5).Within(0.8));
            void Slow(Fighter g) => g.slowed = true;
            Assert.That(Damage(Act.Lama, Slow, Items.Hunter) - Damage(Act.Lama, Slow), Is.EqualTo(2).Within(0.2));
            var bolt = Damage(Act.Deflagrazione, null);
            Assert.That(Damage(Act.Deflagrazione, null, Items.Spark), Is.GreaterThan(bolt + 0.4));
            Assert.That(Damage(Act.Deflagrazione, null, Items.Storm), Is.GreaterThan(bolt + 0.9));
        }

        [Test]
        public void DefensePowers_MakeItHarderToHit()
        {
            float Chance(Action<Fighter> how, Fighter beside = null)
            {
                var g = Goblin(5);
                how(g);
                var a = Hero();
                a.toHit = 4;
                var f = Begin(1, beside == null ? new[] { a, g } : new[] { a, g, beside });
                return (float)f.OddsFor(a, g, Act.Lama).Chance;
            }
            var plain = Chance(_ => { });
            Assert.That(Chance(g => g.perks.Add(Items.Hermit)), Is.EqualTo(plain - 0.05f).Within(0.001f));
            Assert.That(Chance(g => g.perks.Add(Items.Cornered)), Is.EqualTo(plain).Within(0.001f));
            Assert.That(Chance(g => g.perks.Add(Items.Blurred)), Is.EqualTo(plain * plain).Within(0.001f));
            var low = Chance(g => g.hp = 50);
            Assert.That(Chance(g => { g.hp = 50; g.perks.Add(Items.Cornered); }), Is.EqualTo(low - 0.1f).Within(0.001f));
            var guard = Put(Bestiary.Goblin("scorta", "scorta", 20), 5.6f);
            guard.perks.Add(Items.Escort);
            Assert.That(Chance(_ => { }, guard), Is.EqualTo(plain - 0.05f).Within(0.001f));
        }

        [Test]
        public void TheSecondChance_WorksOnce()
        {
            var saved = 0;
            for (var seed = 1; seed <= 60; seed++)
            {
                var g = Goblin(5, 2);
                g.perks.Add(Items.Second);
                var f = Begin(seed, Hero(), g);
                f.Use(Act.Lama, "goblin");
                if (g.hp == 2) continue;
                Assert.That((g.hp, g.endured), Is.EqualTo((1, true)));
                saved++;
                f.S.action = true;
                g.asleep = 0;
                for (var i = 0; i < 20 && g.Alive; i++)
                {
                    f.S.action = true;
                    f.Use(Act.Lama, "goblin");
                }
                Assert.That(g.Alive, Is.False);
            }
            Assert.That(saved, Is.GreaterThan(30));
        }

        [Test]
        public void AMissMakesTheNextOneEasier_AndThornsHurt()
        {
            var a = Hero(Items.Stubborn);
            a.toHit = 4;
            var g = Goblin(5);
            var f = Begin(1, a, g);
            var before = f.OddsFor(a, g, Act.Lama).Chance;
            a.missed = true;
            Assert.That(f.OddsFor(a, g, Act.Lama).Chance, Is.EqualTo(before + 0.1).Within(0.001));

            var hurt = 0;
            for (var seed = 1; seed <= 30; seed++)
            {
                var hero = Hero();
                var spiny = Goblin(5);
                spiny.perks.Add(Items.Thorny);
                Begin(seed, hero, spiny).Use(Act.Lama, "goblin");
                Assert.That(20 - hero.hp, Is.InRange(0, 4));
                if (hero.hp < 20) hurt++;
            }
            Assert.That(hurt, Is.GreaterThan(20));
        }

        [Test]
        public void WhatHelpsYourself_Helps()
        {
            Assert.That(Begin(1, Hero(Items.Haste), Goblin(9)).S.moveLeft - Begin(1, Hero(), Goblin(9)).S.moveLeft, Is.EqualTo(4).Within(0.01));
            var a = Hero(Items.Spare, Items.Regrowth);
            a.hp = 9;
            Begin(1, a, Goblin(9));
            var b = Hero();
            Assert.That((a.charges, a.hp), Is.EqualTo((b.charges + 1, 11)));

            var eats = Hero(Items.Leech);
            eats.hp = 10;
            for (var seed = 1; seed < 40 && eats.hp == 10; seed++)
            {
                eats = Hero(Items.Leech);
                eats.hp = 10;
                Begin(seed, eats, Goblin(5, 1), Put(Bestiary.Goblin("altro", "altro", 9), 9)).Use(Act.Lama, "goblin");
            }
            Assert.That(eats.hp, Is.InRange(11, 18));
        }

        /// <summary>Una cosa magica del proprio livello fa vincere di più, ma non da sola.</summary>
        [Test]
        public void OnePieceOfYourLevel_HelpsWithoutWinningByItself()
        {
            // Lo stesso pezzo, ma comune: si misura il bonus, non la spada su cui è messo.
            Item Usual(Item i) => Items.All.FirstOrDefault(c => c.Rarity == Rarity.Comune && c.Mastery != Mastery.Nessuna == (i.Mastery != Mastery.Nessuna) && c.Slot == i.Slot && c.Needs == i.Needs && (i.Slot == Slot.Arma ? c.Die == i.Die && c.Dice == i.Dice && c.Mastery == i.Mastery : i.Slot == Slot.Corpo ? c.Base == i.Base && c.DexMax == i.DexMax : i.Slot == Slot.Testa || i.Needs == Training.Scudi));
            double Wins(int level, string item, bool magic)
            {
                var won = 0;
                for (var seed = 1; seed <= 200; seed++)
                {
                    var plain = new Kit();
                    plain[Slot.Arma] = Items.Longsword;
                    plain[Slot.Corpo] = Items.ChainShirt;
                    if (Usual(Items.Find(item)) is { } usual) plain[usual.Slot] = usual.Id;
                    var kit = new Kit { worn = new List<string>(plain.worn) };
                    if (magic) kit[Items.Find(item).Slot] = item;
                    var body = new Body { Might = 3, Aim = 1, Dex = 1, Knows = (Training[])Enum.GetValues(typeof(Training)), Pacted = true };
                    var life = 12 + 7 * (level - 1);
                    Fighter Make(string id, Kit k) => Wardrobe.Dress(Bestiary.Thug(id, id, life, "sgherro"), k, body);
                    var a = Put(Make("eroe", kit), 4);
                    a.mine = true;
                    var b = Put(Make("altro", plain), 8);
                    var f = Fight.Start(Arena.Road, new SavedDice(seed), new[] { a, b });
                    var turns = 0;
                    for (f.NextTurn(); !f.S.over && turns++ < 300; f.NextTurn()) f.AutoTurn();
                    if (f.S.won) won++;
                }
                return won / 200.0;
            }
            for (var level = 2; level <= PhaseOneState.MaxLevel; level++)
            {
                var all = Magic.Where(i => i.Level == level && !i.Pact && !i.Earned && !i.Far && i.Slot != Slot.Reliquia && i.Set == "" && i.Class == "" && !(i.Id.EndsWith("-1") || i.Id.EndsWith("-2")))
                    .Select(i => (i.Name, More: Wins(level, i.Id, true) - Wins(level, i.Id, false))).OrderBy(x => x.More).ToList();
                TestContext.WriteLine($"livello {level}: {string.Join(", ", all.Select(x => $"{x.Name} {x.More * 100:+0;-0;0}"))}");
                Assert.That(all.Max(x => x.More), Is.LessThan(0.4), "livello " + level);
                Assert.That(all.Min(x => x.More), Is.GreaterThan(-0.08), "livello " + level);
            }
        }
    }
}
