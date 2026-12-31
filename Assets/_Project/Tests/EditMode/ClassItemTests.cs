using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I rari di classe: uno per una, funzionano solo per la classe giusta e fanno quello che dicono.</summary>
    public class ClassItemTests
    {
        private static readonly Item[] Ours = Items.All.Where(i => i.Class.Length > 0).ToArray();
        private static Item Of(string cls) => Ours.Single(i => i.Class == cls);
        private static readonly Training[] Everything = (Training[])Enum.GetValues(typeof(Training));

        /// <summary>Uno di una classe, con o senza il suo pezzo addosso.</summary>
        private static Fighter Who(string cls, int level, bool wears, params Act[] knows)
        {
            var kit = new Kit();
            kit[Slot.Arma] = cls == Classes.Rogue ? "spada-corta" : "mazza";
            if (wears) kit[Of(cls).Slot] = Of(cls).Id;
            var body = new Body { Might = 3, Aim = 3, Dex = 1, Knows = Everything, Class = cls };
            var f = Classes.TrainAs(Wardrobe.Dress(Bestiary.Ottavia(), kit, body), cls, level, kit);
            f.id = "prova";
            if (knows.Length > 0) (f.spells, f.charges) = (knows.Select(a => a.ToString()).ToList(), 4);
            f.MoveTo(new Spot(4, 0.6f));
            return f;
        }

        private static Fighter Foe(float x, int hp = 200)
        {
            var f = Bestiary.Bandit("nemico", "nemico", hp);
            f.MoveTo(new Spot(x, 0.6f));
            f.toHit = -20;
            return f;
        }

        private static Fighter Friend(float x, int hp, int max)
        {
            var f = Bestiary.Ottavia();
            f.id = "amico";
            (f.hp, f.maxHp) = (hp, max);
            f.MoveTo(new Spot(x, 0.6f));
            return f;
        }

        private static Fight Begin(int seed, Fighter first, params Fighter[] others)
        {
            var f = Fight.Start(Arena.Road, new SavedDice(seed), others.Prepend(first), first.id);
            f.NextTurn();
            Assert.That(f.Current.id, Is.EqualTo(first.id));
            return f;
        }

        [Test]
        public void EveryClass_HasOne_AndOnlyItFeelsThePower()
        {
            Assert.That(Ours.Select(i => i.Class), Is.EquivalentTo(Classes.All.Select(c => c.Id)));
            foreach (var i in Ours)
            {
                TestContext.WriteLine($"{i.Name}: livello {i.Level}, {Items.Worth(i):0.0} punti. {string.Join(" / ", ItemText.Lines(i))}");
                Assert.That(ItemText.Lines(i).Any(l => l.Contains("solo " + Classes.Find(i.Class).Name.ToLowerInvariant())), Is.True, i.Name);
                var kit = new Kit();
                kit[i.Slot] = i.Id;
                Fighter Dress(string cls) => Wardrobe.Dress(Bestiary.Ottavia(), kit, new Body { Knows = Everything, Class = cls });
                Assert.That((Dress(i.Class).Has(i.Perk), Dress(i.Class).magic > 0), Is.EqualTo((true, true)), i.Name);
                Assert.That((Dress("").Has(i.Perk), Dress("").magic), Is.EqualTo((false, 0f)), i.Name);
            }
        }

        [Test]
        public void ACompanion_PutsOnOnlyTheirOwn()
        {
            var s = PhaseOneState.New(1);
            foreach (var i in Ours)
            {
                var kit = new Kit { own = new List<string> { i.Id, "bracciali", Items.Boots, "elmo" } };
                var body = new Body { Knows = Everything, Class = i.Class };
                Wardrobe.Choose(kit, body);
                Assert.That(kit.worn.Contains(i.Id), Is.True, i.Name);
            }
            Assert.That((Wardrobe.BodyOf(s, Cast.Ottavia).Class, Wardrobe.BodyOf(s, Cast.Nello).Class, Wardrobe.BodyOf(s, Cast.Fosco).Class), Is.EqualTo((Classes.Fighter, Classes.Cleric, "")));

            // Il giuramento è una reliquia, ma risponde a un paladino; a Ottavia no.
            s.Give(Of(Classes.Paladin).Id);
            Assert.That(s.WhyNotHand(s.Bag.ToList().FindIndex(x => x.item == Of(Classes.Paladin).Id), Cast.Ottavia), Does.Contain("paladino"));
            s.Give(Of(Classes.Fighter).Id);
            Assert.That(s.Hand(s.Bag.ToList().FindIndex(x => x.item == Of(Classes.Fighter).Id), Cast.Ottavia), Is.True);
            Assert.That(s.Ottavia().Has(Items.Veteran), Is.True);
        }

        [Test]
        public void TheyAreFound_OnlyWithSomeoneWhoCanUseThem()
        {
            var got = new List<string>();
            for (var seed = 1; seed <= 300; seed++)
            {
                var s = PhaseOneState.New(seed);
                s.level = 3;
                var foes = Enumerable.Range(0, 3).Select(n =>
                {
                    var foe = Bestiary.Thug("capo" + n, "Sgherro", 30, "sgherro");
                    (foe.hp, foe.yields) = (0, 5);
                    return foe;
                });
                var ottavia = Bestiary.Ottavia();
                Loot.Collect(s, new FightState { fighters = foes.Append(Bestiary.Fosco(20, 20, 0)).Append(ottavia).ToList() });
                got.AddRange(s.found.Select(Items.Find).Where(i => i.Class.Length > 0).Select(i => i.Class));
            }
            TestContext.WriteLine($"{got.Count} volte l’elmo del veterano");
            Assert.That(got.Distinct(), Is.EqualTo(new[] { Classes.Fighter }), "solo Ottavia, e Nello a casa");
        }

        [Test]
        public void MoreRages_MoreCharges_BiggerInspiration()
        {
            Assert.That(Who(Classes.Barbarian, 3, true).Left(Act.Ira), Is.EqualTo(Who(Classes.Barbarian, 3, false).Left(Act.Ira) + 1));
            // Quello che ha usato resta usato, anche del di più.
            var angry = Who(Classes.Barbarian, 3, true);
            angry.uses.Single(u => u.what == nameof(Act.Ira)).count = 0;
            var kit = new Kit();
            Classes.Keep(kit, angry);
            Assert.That(kit.spent.Single().count, Is.EqualTo(4));

            int Charges(bool wears)
            {
                var a = Who(Classes.Wizard, 3, wears);
                Begin(1, a, Foe(9));
                return a.charges;
            }
            Assert.That(Charges(true), Is.EqualTo(Charges(false) + 1));

            int Dice(int level, bool wears)
            {
                var friend = Friend(4.8f, 30, 30);
                var f = Begin(1, Who(Classes.Bard, level, wears), friend, Foe(9));
                f.AutoTurn();
                return friend.inspired;
            }
            Assert.That((Dice(2, false), Dice(2, true), Dice(5, false), Dice(5, true)), Is.EqualTo((6, 8, 8, 10)));
        }

        [Test]
        public void TheFirstCure_IsTheBest_AndOnlyTheFirst()
        {
            var later = new List<int>();
            for (var seed = 1; seed <= 30; seed++)
            {
                var friend = Friend(4.8f, 1, 200);
                var a = Who(Classes.Cleric, 2, true, Act.CuraFerite);
                var f = Begin(seed, a, friend, Foe(9));
                f.Do(() => f.CastClass(a, friend, Act.CuraFerite));
                Assert.That(friend.hp, Is.EqualTo(1 + 16 + a.knack));
                f.Do(() => f.CastClass(a, friend, Act.CuraFerite));
                later.Add(friend.hp - 17 - a.knack - a.knack);
            }
            Assert.That(later.Average(), Is.EqualTo(9).Within(2));
        }

        [Test]
        public void TheVeteran_GetsOverIt()
        {
            int Scared(bool wears)
            {
                var a = Who(Classes.Fighter, 2, wears);
                a.scared = 3;
                Begin(1, a, Foe(5)).AutoTurn();
                return a.scared;
            }
            Assert.That(Scared(true), Is.EqualTo(0));
            Assert.That(Scared(false), Is.GreaterThan(0));
        }

        [Test]
        public void TheFirstSneakAttack_HasAdvantage()
        {
            float Chance(bool wears, bool done)
            {
                var a = Who(Classes.Rogue, 2, wears);
                a.toHit = 2;
                var foe = Foe(5);
                var f = Begin(1, a, foe);
                if (done) a.once.Add(nameof(Act.Furtivo));
                return (float)f.OddsFor(a, foe, Act.Lama).Chance;
            }
            var plain = Chance(false, false);
            Assert.That(Chance(true, false), Is.EqualTo(1 - (1 - plain) * (1 - plain)).Within(0.001f));
            Assert.That(Chance(true, true), Is.EqualTo(plain).Within(0.001f));
        }

        [Test]
        public void TheOath_GivesFiveMore()
        {
            (int Life, int Pool) Laid(bool wears)
            {
                var a = Who(Classes.Paladin, 2, wears);
                a.charges = 0;
                var friend = Friend(4.8f, 1, 60);
                Begin(1, a, friend, Foe(9)).AutoTurn();
                return (friend.hp, a.Left(Act.ImposizioneMani));
            }
            Assert.That(Laid(false), Is.EqualTo((11, 0)));
            Assert.That(Laid(true), Is.EqualTo((16, 0)));
        }

        [Test]
        public void TheRanger_WalksOverEverything()
        {
            float Reached(bool wears, Act act)
            {
                var a = Who(Classes.Ranger, 2, wears);
                a.will = -30;
                var f = Begin(3, a, Foe(9));
                f.S.zones.Add(new Zone { act = act.ToString(), mine = false, turns = 9, hard = 30, x = 5.8f, d = 0.6f });
                f.Move(new Spot(7.6f, 0.6f));
                return a.At.X + (a.hp < a.maxHp ? 100 : 0) + (a.prone ? 1000 : 0);
            }
            Assert.That(Reached(true, Act.Unto), Is.EqualTo(7.6f).Within(0.3f));
            Assert.That(Reached(false, Act.Unto), Is.GreaterThan(1000));
            Assert.That(Reached(true, Act.CrescitaSpine), Is.EqualTo(7.6f).Within(0.3f));
            Assert.That(Reached(false, Act.CrescitaSpine), Is.InRange(100, 1000));
        }

        /// <summary>Quanto aiuta il pezzo giusto, in uno scontro alla pari con un amico accanto.</summary>
        [Test]
        public void TheRightPiece_HelpsWithoutWinningByItself()
        {
            double Wins(Item i, bool wears)
            {
                var won = 0;
                for (var seed = 1; seed <= 200; seed++)
                {
                    var a = Who(i.Class, i.Level, wears);
                    a.hp = a.maxHp = 12 + 7 * i.Level;
                    Fighter Thug(string id, float x)
                    {
                        var f = Bestiary.Thug(id, id, 15 + 8 * i.Level, "sgherro");
                        f.MoveTo(new Spot(x, 0.6f));
                        return f;
                    }
                    var friend = Thug("amico", 3);
                    friend.mine = true;
                    var (one, two) = (Thug("uno", 8), Thug("due", 9));
                    one.hp = one.maxHp = two.hp = two.maxHp = (int)(one.maxHp * 1.9f);
                    var fight = Fight.Start(Arena.Road, new SavedDice(seed), new[] { a, friend, one, two });
                    var turns = 0;
                    for (fight.NextTurn(); !fight.S.over && turns++ < 300; fight.NextTurn()) fight.AutoTurn();
                    if (fight.S.won) won++;
                }
                return won / 200.0;
            }
            foreach (var i in Ours)
            {
                var (plain, more) = (Wins(i, false), Wins(i, true));
                TestContext.WriteLine($"{i.Name} (livello {i.Level}): da {plain * 100:0} a {more * 100:0}");
                Assert.That(more - plain, Is.InRange(-0.08, 0.3), i.Name);
            }
        }
    }
}
