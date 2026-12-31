using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class SpellTests
    {
        private static Fighter Put(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }

        private static Fighter Mage(float x, float d, params Act[] acts)
        {
            var f = Put(Bestiary.Fosco(20, 20, 0), x, d);
            f.spells.AddRange(acts.Select(a => a.ToString()));
            f.charges = 2;
            return f;
        }

        private static Fighter Goblin(float x, float d, string id = "goblin") => Put(Bestiary.Goblin(id, id, 200), x, d);

        private static Fight NewFight(int seed, params Fighter[] fighters)
        {
            var f = Fight.Start(Arena.Crypt, new SavedDice(seed), fighters, "fosco");
            f.NextTurn();
            return f;
        }

        /// <summary>Ripete con dadi diversi finché la magia va come serve.</summary>
        private static (Fight fight, List<FightEvent> events) Until(Func<int, Fight> start, Act act, bool hit)
        {
            for (var seed = 1; seed < 200; seed++)
            {
                var f = start(seed);
                var events = f.Use(act, "goblin");
                Assert.That(events, Is.Not.Empty);
                if (events[0].Hit == hit) return (f, events);
            }
            throw new Exception("mai successo");
        }

        private static PhaseOneState Learned(int seed, Act cantrip, Act spell)
        {
            var s = PhaseOneState.New(seed);
            s.level = 2;
            Spells.Learn(s, cantrip, spell);
            return s;
        }

        [Test]
        public void Learning_ReplacesTheOldOnes_AndChargesComeBackEachFight()
        {
            var s = Learned(1, Act.Seta, Act.FiloVivo);
            Spells.Learn(s, Act.Voce, Act.Marchio);
            Assert.That(s.spells, Is.EqualTo(new[] { "Ragnatela", "Voce", "Marchio" }));
            var f = s.Fosco();
            Assert.That((f.charges, f.maxHp, f.Knows(Act.Voce), f.Knows(Act.Seta)), Is.EqualTo((2, 20, true, false)));
            Assert.That(PhaseOneState.New(1).Fosco().charges, Is.EqualTo(0));
            Assert.Throws<ArgumentException>(() => Spells.Learn(s, Act.Marchio, Act.Voce));
            foreach (var p in Spells.All) Assert.That(Spells.Find(p.Act.ToString()), Is.SameAs(p));
        }

        [Test]
        public void UnknownSpells_AndEmptyCharges_DoNothing()
        {
            var f = NewFight(1, Mage(-3, 1.2f, Act.Ragnatela), Goblin(3, 1.2f));
            Assert.That(f.Use(Act.FiloVivo, "goblin"), Is.Empty);
            f.Current.charges = 0;
            Assert.That(f.WhyNot(Act.Ragnatela), Is.EqualTo("cariche finite"));
            Assert.That(f.UseAt(Act.Ragnatela, new Spot(3, 1.2f)), Is.Empty);
        }

        [Test]
        public void Weaving_HoldsWhoIsInside_AndOthersWalkAround()
        {
            var f = NewFight(1, Mage(-3, 1.2f, Act.Ragnatela), Goblin(2, 1.2f), Goblin(3, 1.4f, "altro"), Goblin(8, 4, "lontano"));
            Assert.That(f.UseAt(Act.Ragnatela, new Spot(-20, 0)), Is.Empty);
            f.UseAt(Act.Ragnatela, new Spot(2.5f, 1.2f));
            Assert.That(f.S.fighters.Where(x => x.stuck).Select(x => x.id), Is.EquivalentTo(new[] { "goblin", "altro" }));
            Assert.That((f.Current.charges, f.S.action, f.S.bonus), Is.EqualTo((1, false, true)));
            for (var i = 0; i < 12; i++)
            {
                f.NextTurn();
                if (!f.Current.mine) f.AutoTurn();
                Assert.That(f.S.webs.Count, Is.EqualTo(1));
            }
            Assert.That(f.S.fighters.Any(x => !x.mine && x.At.To(new Spot(2.5f, 1.2f)) < Fight.WebRadius), Is.False, "nessuno rientra da solo nella tela che ha visto");
        }

        [Test]
        public void Weaving_HoldsEachEnemy_OnlyOncePerFight()
        {
            var f = NewFight(1, Mage(-3, 1.2f, Act.Ragnatela, Act.FiloCheTira), Goblin(2, 1.2f), Goblin(5, 1.2f, "altro"));
            f.UseAt(Act.Ragnatela, new Spot(2, 1.2f));
            Fighter first = f.Find("goblin"), other = f.Find("altro");
            Assert.That((first.stuck, first.snared, other.stuck, other.snared), Is.EqualTo((true, true, false, false)));
            first.stuck = false;
            f.S.action = true;
            other.MoveTo(new Spot(3, 1.2f));
            var events = f.UseAt(Act.Ragnatela, new Spot(2.5f, 1.2f));
            Assert.That((first.stuck, other.stuck), Is.EqualTo((false, true)));
            Assert.That(events.Any(e => e.Text == "Non ci ricasca"), Is.True);

            // Vale anche se ce lo trascinano dentro, e in automatico non si spreca una carica su di lui.
            var (g, _) = Until(seed =>
            {
                var g = NewFight(seed, Mage(-3, 1.2f, Act.FiloCheTira), Goblin(2, 1.2f));
                g.S.webs.Add(new WebPatch { x = 0, d = 1.2f });
                g.Find("goblin").snared = true;
                return g;
            }, Act.FiloCheTira, true);
            Assert.That((g.InWeb(g.Find("goblin").At), g.Find("goblin").stuck), Is.EqualTo((true, false)));
            for (var seed = 1; seed <= 20; seed++)
            {
                var h = NewFight(seed, Mage(-3, 1.2f, Act.Ragnatela), Goblin(2, 1.2f), Goblin(3, 1.4f, "altro"));
                foreach (var x in h.S.fighters.Where(x => !x.mine)) x.snared = true;
                Assert.That(h.AutoTurn().Any(e => e.Kind == FightEventKind.Ragnatela), Is.False);
            }
        }

        [Test]
        public void Pulling_DragsCloser_AndIntoThePit()
        {
            var (f, _) = Until(seed => NewFight(seed, Mage(-3, 1.2f, Act.FiloCheTira), Goblin(2, 1.2f)), Act.FiloCheTira, true);
            Assert.That(f.Find("goblin").x, Is.EqualTo(0).Within(0.15f));
            var (g, events) = Until(seed => NewFight(seed, Mage(3.4f, 1.2f, Act.FiloCheTira), Goblin(3.4f, -4)), Act.FiloCheTira, true);
            Assert.That(events.Any(e => e.Kind == FightEventKind.Precipita), Is.True);
            Assert.That(g.S.won, Is.True);
        }

        [Test]
        public void Buzz_MakesTheNextSpellHarderToResist_Once()
        {
            var (f, _) = Until(seed => NewFight(seed, Mage(-3, 1.2f, Act.Ronzio, Act.Voce), Goblin(2, 1.2f)), Act.Ronzio, true);
            var goblin = f.Find("goblin");
            Assert.That(f.OddsFor(f.Current, goblin, Act.Voce).Percent, Is.EqualTo(84));
            f.Use(Act.Voce, "goblin");
            Assert.That(f.OddsFor(f.Current, goblin, Act.Voce).Percent, Is.EqualTo(60));
        }

        [Test]
        public void SilkAndKnots_MakeEnemiesMiss()
        {
            var f = NewFight(1, Mage(-3, 1.2f, Act.Seta), Goblin(-2, 1.2f));
            Fighter fosco = f.Current, goblin = f.Find("goblin");
            var before = f.OddsFor(goblin, fosco, Act.Lama).Chance;
            f.Use(Act.Seta);
            Assert.That(f.OddsFor(goblin, fosco, Act.Lama).Chance, Is.EqualTo(before - 0.125).Within(0.001));
            goblin.knots = 3;
            Assert.That(f.OddsFor(goblin, fosco, Act.Lama).Chance, Is.EqualTo(before - 0.25).Within(0.001));
            for (var i = 0; i < 2; i++) f.NextTurn();
            Assert.That((fosco.silk, goblin.knots), Is.EqualTo((false, 2)));
        }

        [Test]
        public void TheMark_MovesOn_WhenThePreyDies()
        {
            var f = NewFight(1, Mage(-3, 1.2f, Act.Marchio, Act.MorsoAffamato), Goblin(-2, 1.2f), Goblin(1, 1.2f, "vicino"), Goblin(8, 1.2f, "lontano"));
            f.Use(Act.Marchio, "goblin");
            f.Find("goblin").hp = 1;
            for (var i = 0; i < 60 && f.Find("goblin").Alive; i++)
            {
                f.S.action = true;
                f.Use(Act.MorsoAffamato, "goblin");
            }
            Assert.That(f.S.fighters.Where(x => x.marked).Select(x => x.id), Is.EqualTo(new[] { "vicino" }));
        }

        [Test]
        public void TheThornCocoon_SoaksAndStings()
        {
            for (var seed = 1; ; seed++)
            {
                var f = NewFight(seed, Mage(-3, 1.2f, Act.Bozzolo), Goblin(-2, 1.2f));
                f.Use(Act.Bozzolo);
                f.NextTurn();
                var events = f.Use(Act.Lama, "fosco");
                if (!events[0].Hit) continue;
                Assert.That(f.Find("goblin").hp, Is.EqualTo(195));
                Assert.That(f.Find("fosco").hp, Is.GreaterThanOrEqualTo(17));
                return;
            }
        }

        [Test]
        public void EightLegs_LetHimWalkAway()
        {
            var f = NewFight(2, Mage(-1, 1.2f, Act.OttoZampe), Goblin(0, 1.2f), Goblin(-1, 2.3f, "altro"));
            f.Use(Act.OttoZampe, "goblin");
            Assert.That(f.S.fighters.Where(x => !x.mine).All(x => x.hp < 200 && !x.reaction), Is.True);
            Assert.That(f.Move(new Spot(-3.5f, 0.6f)).Any(e => e.Kind == FightEventKind.Colpo), Is.False);
        }

        [Test]
        public void TheLivingThread_TugsFromTheNextTurn_AndSnapsWhenFar()
        {
            var (f, _) = Until(seed => NewFight(seed, Mage(-3, 1.2f, Act.FiloVivo), Goblin(1, 1.2f)), Act.FiloVivo, true);
            Assert.That(f.WhyNot(Act.Strappo), Is.EqualTo("dal prossimo turno"));
            f.NextTurn();
            f.NextTurn();
            var hp = f.Find("goblin").hp;
            f.Use(Act.Strappo, "goblin");
            Assert.That(f.Find("goblin").hp, Is.InRange(hp - 8, hp - 1));
            Assert.That(f.Current.tied, Is.EqualTo("goblin"));
            Assert.That(f.Move(new Spot(-6, 1.2f)).Any(e => e.Text == "Filo spezzato"), Is.True);
            Assert.That(f.Current.tied, Is.Empty);
        }

        [Test]
        public void EveryChoice_IsWorthHaving_InTheDreamFight()
        {
            const int n = 80;
            var used = new HashSet<Act>();
            int Rate(Func<int, PhaseOneState> make, bool nello = true)
            {
                var wins = 0;
                for (var seed = 1; seed <= n; seed++)
                {
                    var s = make(seed);
                    if (nello) Beast.Join(s);
                    s.GoTo(Steps.Prova);
                    var f = s.OpenFight();
                    foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
                    f.NextTurn();
                    for (var i = 0; i < 400 && !f.S.over; i++)
                    {
                        foreach (var e in f.AutoTurn())
                            if (e.Kind == FightEventKind.Magia) used.Add(e.Act);
                            else if (e.Kind == FightEventKind.Ragnatela) used.Add(Act.Ragnatela);
                        f.NextTurn();
                    }
                    Assert.That(f.S.over, Is.True);
                    foreach (var a in f.Living) Assert.That(f.Arena.Blocked(a.At), Is.False, $"seed {seed}: {a.name} dentro un ostacolo");
                    if (f.S.won) wins++;
                    var (power, deaths) = (s.power, s.deaths);
                    s.CloseFight();
                    Assert.That((s.step, s.Has(Lesson.Won), s.power, s.deaths), Is.EqualTo((Steps.DopoProva, f.S.won, power, deaths)));
                }
                return wins * 100 / n;
            }
            var bare = Rate(seed =>
            {
                var s = PhaseOneState.New(seed);
                s.level = 2;
                return s;
            });
            TestContext.WriteLine($"Senza poteri: {bare}%");
            var every = new List<int>();
            foreach (var spell in Spells.Common)
            {
                var rates = Spells.Cantrips.Select(c => (c, rate: Rate(seed => Learned(seed, c.Act, spell.Act)))).ToList();
                TestContext.WriteLine($"{spell.Name}: " + string.Join(", ", rates.Select(r => $"{r.c.Name} {r.rate}%")));
                every.AddRange(rates.Select(r => r.rate));
                // Con ottanta partite a testa qualche punto in meno è solo sfortuna, come per i rami: conta che in media i poteri aiutino.
                foreach (var (c, rate) in rates) Assert.That(rate, Is.InRange(bare - 8, 92), $"{c.Name} e {spell.Name}");
            }
            Assert.That(every.Average(), Is.GreaterThan(bare + 3));
            // Lo strappo vuole un turno di tempo dopo il filo vivo: si vede più spesso in due contro tre.
            Rate(seed => Learned(seed, Spells.Cantrips[seed % 5].Act, Act.FiloVivo), false);
            Assert.That(used, Is.SupersetOf(Spells.Cantrips.Concat(Spells.Common).Append(Spells.Web).Select(p => p.Act).Append(Act.Strappo)), "in automatico li usa tutti");
        }

        [Test]
        public void OldFinishedGames_GoOnFromTheSecondNight()
        {
            var s = PhaseOneState.New(1);
            s.GoTo(Steps.DagnaEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.Notte));
        }

        [Test]
        public void TheSecondNight_ReadsToTheEnd()
        {
            foreach (var fact in new[] { "dagna-tornata", "dagna-libera", "dagna-bugia" })
            foreach (var lost in new[] { false, true })
                for (var pick = 0; pick < 3; pick++)
                {
                    var s = PhaseOneState.New(1);
                    s.power = 2;
                    s.Remember(fact);
                    if (lost) s.Remember(Dagna.Lost);
                    s.GoTo(Steps.Notte);
                    var night = Lesson.Night(s);
                    Assert.That(s.Pick(night.Last(), pick), Is.True);
                    Assert.That(Lesson.Night(s).Count, Is.GreaterThan(night.Count + 3));
                    s.GoTo(Steps.DopoProva);
                    Assert.That(s.Pick(Lesson.After(s).Last(), pick), Is.True);
                    Assert.That(Lesson.After(s).Last().Choices, Is.Empty);
                }
        }
    }
}
