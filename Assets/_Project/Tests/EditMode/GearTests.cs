using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Oggetti, inventario, chi si veste come, maestrie e ricompense.</summary>
    public class GearTests
    {
        private static PhaseOneState Party(int seed = 1, int level = 1)
        {
            var s = PhaseOneState.New(seed);
            s.level = level;
            return s;
        }

        /// <summary>Senza nemmeno la prima pozione, per contare le caselle da zero.</summary>
        private static PhaseOneState EmptyBag(int seed = 1, int level = 1)
        {
            var s = Party(seed, level);
            s.bag.Clear();
            return s;
        }

        private static int At(PhaseOneState s, string item) => s.Bag.FindIndex(c => c.item == item);

        private static Fight Duel(PhaseOneState s, Fighter a, Fighter b)
        {
            a.MoveTo(new Spot(4, 0.6f));
            b.MoveTo(new Spot(5, 0.6f));
            a.initiative = 99;
            var f = Fight.Start(Arena.Road, s.dice, new[] { a, b }, a.id);
            f.NextTurn();
            return f;
        }

        /// <summary>L'aspetto non cambia quanto vale un nemico.</summary>
        [Test]
        public void ExperienceDoesNotDependOnTheDrawing()
        {
            foreach (var kind in new[] { "goblin", "goblin-elmo", "goblin-storto" }) Assert.That(Loot.XpOf(Bestiary.Goblin("g", "Goblin", 7, kind)), Is.EqualTo(50), kind);
            foreach (var kind in new[] { "lupo", "lupa" }) Assert.That(Loot.XpOf(Bestiary.Wolf("l", "Lupo", 11, kind)), Is.EqualTo(50), kind);
            foreach (var kind in new[] { "balestriere", "balestriera" }) Assert.That(Loot.XpOf(Bestiary.Archer("a", "Balestriere", 20, kind)), Is.EqualTo(50), kind);
            foreach (var kind in new[] { "bandito", "bandita" }) Assert.That(Loot.XpOf(Bestiary.Bandit("b", "Bandito", 26, kind)), Is.EqualTo(25), kind);
            foreach (var kind in new[] { "bandito", "compare", "compare-zitto", "compratore", "compratore-zitto", "sgherro", "sgherro-2", "guardaspalle" })
                Assert.That(Loot.XpOf(Bestiary.Thug("t", "Sgherro", 30, kind)), Is.EqualTo(100), kind);
        }

        [Test]
        public void EveryItemHasAnIconAndANameOfItsOwn()
        {
            var icons = "";
            for (var d = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null && !System.IO.Directory.Exists(icons); d = d.Parent)
                icons = System.IO.Path.Combine(d.FullName, "Assets", "_Project", "Resources", "UI", "Pixel", "icone");
            if (!System.IO.Directory.Exists(icons)) Assert.Ignore("Le icone non sono qui.");
            Assert.That(Items.All.Select(i => i.Id).Distinct().Count(), Is.EqualTo(Items.All.Length));
            foreach (var i in Items.All)
            {
                Assert.That(System.IO.File.Exists(System.IO.Path.Combine(icons, i.Icon + ".png")), Is.True, i.Icon);
                if (i.Slot == Slot.Arma) Assert.That((i.Die > 0, string.IsNullOrEmpty(i.The)), Is.EqualTo((true, false)), i.Id);
                if (!i.Wearable) Assert.That(i.Use, Is.Not.Empty, i.Id);
            }
        }

        [Test]
        public void StartingGearGivesTheOldNumbers()
        {
            var s = Party();
            Fighter f = s.Fosco(), o = s.Ottavia(), n = s.Nello();
            Assert.That((f.armor, f.toHit, f.DamageText, f.initiative, f.weapon), Is.EqualTo((13, 3, "1d6+1", 2, "la lama")));
            Assert.That((o.armor, o.toHit, o.DamageText, o.initiative), Is.EqualTo((17, 5, "1d8+3", 1)), "un punto in più è lo stile Difesa della guerriera");
            Assert.That((n.armor, n.toHit, n.DamageText, n.initiative), Is.EqualTo((15, 4, "1d6+2", 0)));
            Assert.That(f.mastery + o.mastery + n.mastery, Is.Empty);
        }

        [Test]
        public void TheBagStacksThingsAndFillsUp()
        {
            var s = EmptyBag();
            for (var i = 0; i < 21; i++) Assert.That(s.Give("corda"), Is.True);
            Assert.That((s.Count("corda"), s.bag.Count(c => !c.Empty)), Is.EqualTo((21, 2)));
            while (s.Give("pugnale")) { }
            Assert.That(s.Bag.Count, Is.EqualTo(PhaseOneState.BagSize));
            Assert.That(s.Give("pugnale"), Is.False);
            s.bolas.things.Add(Bolas.Holding);
            Assert.That(s.Give("pugnale"), Is.True);
            Assert.That(s.Take("campanella"), Is.False);
            Assert.That(s.Take("corda"), Is.True);
            Assert.That(s.Count("corda"), Is.EqualTo(20));
        }

        [Test]
        public void MovingCellsJoinsOrSwaps()
        {
            var s = EmptyBag();
            s.Give("corda");
            s.Give("pugnale");
            s.Swap(0, 5);
            Assert.That((s.bag[0].Empty, s.bag[5].item), Is.EqualTo((true, "corda")));
            s.Give("corda");
            s.bag[0] = new Stack { item = "corda", count = 2 };
            s.Swap(0, 5);
            Assert.That((s.bag[0].Empty, s.bag[5].count), Is.EqualTo((true, 4)));
            s.Swap(5, 1);
            Assert.That((s.bag[5].item, s.bag[1].item), Is.EqualTo(("pugnale", "corda")));
        }

        [Test]
        public void WearingSwapsWithTheCell()
        {
            var s = EmptyBag();
            s.Give("cuoio-borchiato");
            Assert.That(s.Wear(0), Is.True);
            Assert.That((s.bag[0].item, s.Fosco().armor), Is.EqualTo((Items.Padded, 14)));
            Assert.That(s.TakeOff(Slot.Corpo), Is.True);
            Assert.That(s.Fosco().armor, Is.EqualTo(12));
        }

        [Test]
        public void TwoHandedWeaponsAndShieldsDoNotMix()
        {
            var s = Party();
            s.gift = Gifts.Shields;
            Assert.That((s.Fosco().armor, s.KitOf(Cast.Fosco)[Slot.Sinistra]), Is.EqualTo((15, Items.Shield)));
            s.Give("arco-corto");
            Assert.That(s.Wear(At(s, "arco-corto")), Is.True);
            var kit = s.KitOf(Cast.Fosco);
            Assert.That((kit[Slot.Sinistra], s.Count(Items.Shield), s.Fosco().archer), Is.EqualTo(("", 1, true)));
            Assert.That(s.WhyNotWear(At(s, Items.Shield)), Is.Not.Null);
        }

        [Test]
        public void WithoutTrainingItIsWorseButNotForbidden()
        {
            var s = EmptyBag();
            s.Give(Items.Longsword);
            s.Wear(0);
            var f = s.Fosco();
            Assert.That((f.toHit, f.mastery), Is.EqualTo((1, "")));
            s.gift = Gifts.Weapons;
            f = s.Fosco();
            Assert.That((f.toHit, f.mastery, f.damageDie), Is.EqualTo((3, "Fiaccare", 10)));

            s = EmptyBag(3, 2);
            s.Give(Items.ChainMail);
            s.Wear(0);
            s.spells.Add("Ragnatela");
            var fight = Duel(s, s.Fosco(), Bestiary.Bandit("b", "Bandito", 60));
            Assert.That(fight.WhyNot(Act.Deflagrazione), Is.Not.Null);
            Assert.That(fight.WhyNot(Act.Ragnatela), Is.Not.Null);
            Assert.That(fight.WhyNot(Act.Lama), Is.Null);
            while (!fight.S.over) { fight.AutoTurn(); fight.NextTurn(); }
        }

        [Test]
        public void CompanionsPickTheirBestAndRefuseWhatTheyCannotUse()
        {
            var s = Party();
            foreach (var i in new[] { "ascia-boia", "falcetto", "spadone", "occhio-insonne", "corda" }) s.Give(i);
            Assert.That(s.WhyNotHand(At(s, "ascia-boia"), Cast.Nello), Does.Contain("armi da guerra"));
            Assert.That(s.WhyNotHand(At(s, "occhio-insonne"), Cast.Ottavia), Is.Not.Null);
            Assert.That(s.WhyNotHand(At(s, "corda"), Cast.Ottavia), Is.Not.Null);
            Assert.That(s.Hand(At(s, "ascia-boia"), Cast.Ottavia), Is.True);
            Assert.That(s.Hand(At(s, "falcetto"), Cast.Ottavia), Is.False, "la sua arma è meglio");
            Assert.That((s.Ottavia().DamageText, s.Count("ascia-boia")), Is.EqualTo(("1d12+4", 0)));
            Assert.That(s.KitOf(Cast.Ottavia).own, Does.Contain("falcetto"));
        }

        [Test]
        public void MasteriesDoWhatTheySay()
        {
            var s = Party(5);
            Fighter Armed(string weapon, int hp = 500)
            {
                var kit = new Kit { who = Cast.Ottavia };
                kit[Slot.Arma] = weapon;
                var o = Wardrobe.Dress(Bestiary.Ottavia(), kit, Wardrobe.BodyOf(s, Cast.Ottavia));
                o.hp = o.maxHp = hp;
                o.toHit = 40;
                return o;
            }
            Fighter Dummy() => Bestiary.Bandit("b", "Bandito", 500);
            Fighter Hit(string weapon, out Fight f)
            {
                var b = Dummy();
                f = Duel(s, Armed(weapon), b);
                for (var i = 0; i < 20 && b.hp == 500; i++) { f.S.action = true; f.Use(Act.Lama, "b"); }
                return b;
            }
            Assert.That(Hit("mazza", out _).sapped, Is.True);
            Assert.That(Hit("randello", out _).slowed, Is.True);
            Assert.That(Hit("accetta", out _).vexedBy, Is.EqualTo(Cast.Ottavia));
            Assert.That(Hit("randello-pesante", out _).x, Is.GreaterThan(5.5f));
            Hit("pugnale", out var quick);
            Assert.That(quick.WhyNot(Act.Rapida), Is.Null);
            quick.Use(Act.Rapida, "b");
            Assert.That(quick.WhyNot(Act.Rapida), Is.Not.Null);

            // Sfiorare: anche mancando fa male.
            var target = Dummy();
            var weak = Armed("spadone");
            weak.toHit = -50;
            Duel(s, weak, target).Use(Act.Lama, "b");
            Assert.That(target.hp, Is.LessThan(500));

            // Atterrare: prima o poi cade, e si rialza al suo turno.
            var floored = Dummy();
            var fight = Duel(s, Armed("ascia"), floored);
            for (var i = 0; i < 60 && !floored.prone; i++) { fight.S.action = true; fight.Use(Act.Lama, "b"); }
            Assert.That(floored.prone, Is.True);
            fight.NextTurn();
            Assert.That((floored.prone, fight.S.moveLeft), Is.EqualTo((false, floored.speed / 2)));
        }

        [Test]
        public void WeaverPiecesHelpTheBolt()
        {
            var s = Party();
            foreach (var i in new[] { "globo", "tunica-seta", "cappuccio-velato" }) { s.Give(i); s.Wear(At(s, i)); }
            var f = s.Fosco();
            Assert.That((f.boltHit, f.setPieces, f.armor), Is.EqualTo((3, 3, 13)));
            var fight = Duel(s, f, Bestiary.Bandit("b", "Bandito", 500));
            var held = fight.OddsFor(fight.Find("b"), f, Act.Lama).Chance;
            fight.AutoTurn();
            Assert.That(fight.OddsFor(fight.Find("b"), f, Act.Lama).Chance, Is.LessThan(held), "il filo è molle: +2 Difesa");
        }

        [Test]
        public void WonFightsPayAndDreamsDoNot()
        {
            var s = Party(9);
            s.step = Steps.Strada;
            s.OpenFight();
            s.fight.won = true;
            var spoils = s.CloseFight();
            Assert.That(spoils.Items, Is.Not.Empty);
            Assert.That(spoils.Items.All(i => s.Count(i) > 0 || s.kits.Any(k => k.own.Contains(i))));
            Assert.That(spoils.Xp, Is.EqualTo(75));
            Assert.That(s.Experience, Is.EqualTo(75));
            Assert.That(s.KitOf(Cast.Fosco).coins, Is.InRange(1, 7));
            Assert.That(s.KitOf(Cast.Ottavia).coins, Is.InRange(1, 7));

            s.step = Steps.Prova;
            s.OpenFight();
            s.fight.won = true;
            Assert.That(s.CloseFight(), Is.Null);
            s.step = Steps.Strada;
            s.OpenFight();
            Assert.That(s.CloseFight(), Is.Null, "perso");
        }

        [Test]
        public void PotionsAreUsedUp_AndStackInOneCell()
        {
            var s = Party();
            s.Give(Items.Potion);
            s.Give(Items.Potion);
            s.step = Steps.Strada;
            s.OpenFight();
            var f = s.fight.fighters.Find(x => x.id == Cast.Fosco);
            Assert.That(f.potions, Is.EqualTo(3));
            Assert.That(s.Bag.Count(c => c.item == Items.Potion), Is.EqualTo(1));
            f.potions = 0;
            s.CloseFight();
            Assert.That(s.Count(Items.Potion), Is.EqualTo(0));
            Assert.That(s.Fosco().potions, Is.EqualTo(0), "non tornano da sole");
            Assert.That(s.WhyNotDrink(Cast.Fosco), Is.Not.Null);
        }

        [Test]
        public void APotion_CanBeDrunkOutsideAFight_ByWhoeverIsHurt()
        {
            var s = Party();
            Assert.That(s.WhyNotDrink(Cast.Ottavia), Is.Not.Null, "sta bene");
            s.wounds.Add(new Wound { who = Cast.Ottavia, lost = 5 });
            var healed = s.Drink(Cast.Ottavia);
            Assert.That(healed, Is.InRange(4, 5));
            Assert.That(Rest.Hp(s, Cast.Ottavia), Is.EqualTo(Rest.MaxHp(s, Cast.Ottavia) - 5 + healed));
            Assert.That(s.Count(Items.Potion), Is.EqualTo(0));
            Assert.That(s.Drink(Cast.Ottavia), Is.EqualTo(0));
        }

        [Test]
        public void OldGames_FindTheirPotionsInTheBag_OnlyOnce()
        {
            var s = new PhaseOneState { potions = 2 };
            s.CatchUp();
            s.CatchUp();
            Assert.That(s.Count(Items.Potion), Is.EqualTo(2));
        }

        [Test]
        public void LootIsVariedButLegendsNeverFall()
        {
            var seen = new HashSet<string>();
            for (var seed = 1; seed < 400; seed++)
            {
                var s = Party(seed, 3);
                var fight = new FightState();
                fight.fighters.Add(s.Fosco());
                var boss = Bestiary.Poacher(20);
                foreach (var f in new[] { Bestiary.Goblin(), Bestiary.Wolf(), boss }) { f.hp = 0; fight.fighters.Add(f); }
                foreach (var i in Loot.Collect(s, fight).Items) seen.Add(i);
            }
            Assert.That(seen.Count, Is.GreaterThan(45));
            Assert.That(seen.All(i => Items.Find(i).Rarity != Rarity.Leggendario));
        }

        [Test]
        public void PowersKeepTheOrderThePlayerGave()
        {
            var s = Party();
            var all = new[] { "A", "B", "C" };
            s.SwapPowers(all, "A", "C");
            Assert.That(s.InOrder(all), Is.EqualTo(new[] { "C", "B", "A" }));
            Assert.That(s.InOrder(new[] { "A", "B", "C", "D" }).Last(), Is.EqualTo("D"));
        }

        [Test]
        public void LeCoseDiBolasStannoNellInventarioENonSiButtano()
        {
            var s = PhaseOneState.New(1);
            // Come una partita salvata prima che ci fosse l'inventario.
            s.bolas.met = 1;
            s.bolas.things.Add(Bolas.Flask);
            s.bolas.things.Add(Bolas.Lamp);
            s.PackStory();
            s.PackStory();
            Assert.AreEqual(1, s.Count("lampada"));
            s.Drop(s.Bag.FindIndex(c => c.item == "lampada"));
            Assert.AreEqual(1, s.Count("lampada"));
            s.bolas.trinket = 1;
            Bolas.Close(s);
            Assert.AreEqual(0, s.Count("lampada"));
            Assert.AreEqual(1, s.Count("spazzolino"));
            Assert.AreEqual(1, s.Count("fiaschetta"));
        }

        [Test]
        public void LaPietraDelCapoStaNellInventarioFinoAllaConsegna()
        {
            var s = PhaseOneState.New(1);
            s.PackStory();
            Assert.AreEqual(0, s.Count("pietra-tiepida"));
            Relic.Settle(s);
            s.PackStory();
            Assert.AreEqual(1, s.Count("pietra-tiepida"));
            s.Remember(Relic.Finished);
            s.PackStory();
            Assert.AreEqual(0, s.Count("pietra-tiepida"));
        }

        [Test]
        public void LoScontroSognatoNonLasciaNiente()
        {
            var s = PhaseOneState.New(1);
            s.level = 5;
            s.GoTo(Steps.ProvaUltima);
            s.OpenFight();
            var (xp, bag) = (s.Experience, s.Bag.Count(c => !c.Empty));
            foreach (var f in s.fight.fighters.Where(f => !f.mine)) f.hp = 0;
            s.fight.over = s.fight.won = true;
            Assert.IsNull(s.CloseFight());
            Assert.AreEqual(xp, s.Experience);
            Assert.AreEqual(bag, s.Bag.Count(c => !c.Empty));
        }
    }
}
