using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class BranchTests
    {
        private static Fighter Put(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }

        private static Fighter Mage(string branch, params Act[] acts)
        {
            var f = Put(Bestiary.Fosco(26, 26, 0), -3, 1.2f);
            f.spells.AddRange(acts.Select(a => a.ToString()));
            f.charges = 9;
            f.branch = branch;
            return f;
        }

        private static Fighter Man(float x, float d, string id = "uomo", int hp = 200) => Put(Bestiary.Bandit(id, id, hp), x, d);

        private static Fight NewFight(int seed, params Fighter[] fighters)
        {
            var f = Fight.Start(Arena.Crypt, new SavedDice(seed), fighters, "fosco");
            f.NextTurn();
            return f;
        }

        /// <summary>Ripete con dadi diversi finché la magia prende.</summary>
        private static (Fight fight, List<FightEvent> events) Until(Func<int, Fight> start, Func<Fight, List<FightEvent>> cast)
        {
            for (var seed = 1; seed < 300; seed++)
            {
                var f = start(seed);
                var events = cast(f);
                Assert.That(events, Is.Not.Empty);
                if (events[0].Hit) return (f, events);
            }
            throw new Exception("mai successo");
        }

        private static (Fight fight, List<FightEvent> events) Until(string branch, Act act, params Fighter[] foes) =>
            Until(seed => NewFight(seed, foes.Select(Copy).Prepend(Mage(branch, act)).ToArray()), f => f.Use(act, foes[0].id));

        private static Fighter Copy(Fighter f)
        {
            var c = f.beast ? Bestiary.Wolf(f.id, f.name, f.maxHp) : f.mine ? Bestiary.Ottavia() : Bestiary.Bandit(f.id, f.name, f.maxHp);
            c.hp = f.hp;
            c.poison = f.poison;
            c.MoveTo(f.At);
            return c;
        }

        /// <summary>Passa al prossimo turno di <paramref name="id"/>, senza far agire nessuno.</summary>
        private static List<FightEvent> To(Fight f, string id)
        {
            var all = new List<FightEvent>();
            do all.AddRange(f.NextTurn());
            while (!f.S.over && f.Current.id != id);
            return all;
        }

        private static PhaseOneState AtLevel3(int seed, string branch, params Act[] acts)
        {
            var s = PhaseOneState.New(seed);
            s.level = 2;
            Spells.Learn(s, Spells.Cantrips[seed % Spells.Cantrips.Length].Act, Spells.Common[seed / 5 % Spells.Common.Length].Act);
            s.level = 3;
            s.threads.Add(Beast.PoacherThread);
            if (branch != null) Spells.Specialize(s, branch, acts);
            return s;
        }

        // ---------------------------------------------------------------- imparare

        [Test]
        public void ABranch_KeepsWhatHeKnows_AndLetsYouSwapOne()
        {
            var s = AtLevel3(1, null);
            var cantrip = s.spells[1];
            Spells.Specialize(s, Spells.Widow, Act.Nidiata, Act.PassoSogno);
            Assert.That(s.spells, Is.EqualTo(new[] { "Ragnatela", cantrip, "MorsoVedova", "Nidiata", "PassoSogno" }));
            var f = s.Fosco();
            Assert.That((f.charges, f.maxHp, f.branch), Is.EqualTo((3, 26, "vedova")));
            Assert.Throws<ArgumentException>(() => Spells.Specialize(s, Spells.Widow, Act.Doppi, Act.Marchio), "è di un altro ramo");
            Assert.Throws<ArgumentException>(() => Spells.Specialize(s, Spells.Widow, Act.Marchio, Act.Marchio));
            Assert.Throws<ArgumentException>(() => Spells.Specialize(s, "niente", Act.Marchio, Act.TreNodi));
            foreach (var p in Spells.All) Assert.That(Spells.Find(p.Act.ToString()), Is.SameAs(p));
            Assert.That(Spells.All.Select(p => p.Act), Is.Unique);
        }

        [Test]
        public void Habits_HoldInTheFight_AndTheFriendlyFaceStartsAsNever()
        {
            var s = AtLevel3(1, Spells.Nightmare, Act.FacciaAmica, Act.Marchio);
            Assert.That(Spells.HabitOf(s, Act.FacciaAmica), Is.EqualTo(Habit.Never));
            Spells.SetHabit(s, Act.FacciaAmica, Habit.StrongOnly);
            Spells.Specialize(s, Spells.Nightmare, Act.FacciaAmica, Act.Marchio);
            Assert.That(Spells.HabitOf(s, Act.FacciaAmica), Is.EqualTo(Habit.StrongOnly), "la scelta del giocatore resta");
            s.GoTo(Steps.ProvaRamo);
            var f = s.OpenFight();
            foreach (var id in s.spells) Spells.SetHabit(s, Spells.Find(id).Act, Habit.Never);
            for (f.NextTurn(); !f.S.over; f.NextTurn())
                foreach (var e in f.AutoTurn().Where(e => e.Who == Cast.Fosco && (e.Kind == FightEventKind.Magia || e.Kind == FightEventKind.Ragnatela))) Assert.That(Spells.Find(e.Act).Cantrip, Is.True, e.Act.ToString());
        }

        [Test]
        public void OldFinishedGames_GoOnFromTheThirdNight()
        {
            var s = PhaseOneState.New(1);
            s.GoTo(Steps.BeastEnd);
            s.CatchUp();
            Assert.That(s.step, Is.EqualTo(Steps.TerzaNotte));
        }

        [Test]
        public void TheThirdNight_ReadsToTheEnd()
        {
            foreach (var won in new[] { false, true })
                for (var pick = 0; pick < 3; pick++)
                {
                    var s = AtLevel3(1, null);
                    s.power = 2;
                    if (won) s.Remember(Lesson.Won);
                    s.GoTo(Steps.TerzaNotte);
                    var night = Lesson.ThirdNight(s);
                    Assert.That(s.Pick(night.Last(), pick), Is.True);
                    Assert.That(Lesson.ThirdNight(s).Count, Is.GreaterThan(night.Count + 3));
                    Assert.That(Lesson.BeforeDouble(s).All(l => l.Who.Length == 0 || Cast.Name(l.Who).Length > 0), Is.True);
                    s.GoTo(Steps.DopoRamo);
                    Assert.That(s.Pick(Lesson.AfterDouble(s).Last(), pick), Is.True);
                    Assert.That(Lesson.AfterDouble(s).Last().Choices, Is.Empty);
                }
        }

        // ---------------------------------------------------------------- per tutti

        [Test]
        public void TheDreamStep_LandsOnlyWhereThereIsRoom_AndNobodyHitsHim()
        {
            var f = NewFight(1, Mage("", Act.PassoSogno), Man(-2, 1.2f));
            Assert.That(f.UseAt(Act.PassoSogno, new Spot(-2.1f, 1.2f)), Is.Empty, "addosso a qualcuno");
            Assert.That(f.UseAt(Act.PassoSogno, new Spot(3.4f, -2)), Is.Empty, "nella fossa");
            Assert.That(f.UseAt(Act.PassoSogno, new Spot(8, 3)), Is.Empty, "troppo lontano");
            var events = f.UseAt(Act.PassoSogno, new Spot(-6, 3));
            Assert.That(events.Select(e => e.Kind), Is.EqualTo(new[] { FightEventKind.Balza }));
            Assert.That((f.Current.x, f.S.bonus, f.S.action), Is.EqualTo((-6f, false, true)));
        }

        [Test]
        public void HangingHigh_AimsBetter_AndIsHarderToHit_ForThreeTurns()
        {
            var f = NewFight(1, Mage("", Act.ZampeRagno), Man(-2, 1.2f));
            Fighter fosco = f.Current, man = f.Find("uomo");
            var hit = f.OddsFor(man, fosco, Act.Lama).Chance;
            f.Use(Act.ZampeRagno);
            Assert.That(f.OddsFor(man, fosco, Act.Lama).Chance, Is.EqualTo(hit * hit).Within(0.001));
            Assert.That(f.OddsFor(fosco, man, Act.Deflagrazione).Why, Does.Contain("dall'alto"));
            Assert.That(f.Move(new Spot(-5, 1.2f)).Any(e => e.Kind == FightEventKind.Colpo), Is.False);
            for (var i = 0; i < 3; i++) To(f, "fosco");
            Assert.That(fosco.climbing, Is.EqualTo(0));
        }

        [Test]
        public void InTheDark_WhoIsOutsideCannotStrike()
        {
            var f = NewFight(3, Mage("", Act.TelaOmbra), Man(-1.9f, 1.2f));
            f.UseAt(Act.TelaOmbra, new Spot(-4.2f, 1.2f));
            Assert.That(f.InShadow(f.Find("fosco").At), Is.True);
            var man = f.Find("uomo");
            Assert.That(f.InShadow(man.At), Is.False);
            f.NextTurn();
            var strikes = f.AutoTurn().Where(e => e.Kind == FightEventKind.Colpo).ToList();
            Assert.That(strikes.Count == 0 || f.InShadow(man.At), Is.True, "per colpire deve entrare");
            Assert.That(f.OddsFor(man, f.Find("fosco"), Act.Lama).Why, Does.Contain("al buio"));
            for (var i = 0; i < 3; i++) To(f, "fosco");
            Assert.That(f.S.zones, Is.Empty);
        }

        // ---------------------------------------------------------------- Burattinaio

        [Test]
        public void TheTug_ThrowsIntoThePit_AndAgainstOthers()
        {
            int down = 0, clung = 0;
            for (var seed = 1; seed <= 200; seed++)
            {
                var g = NewFight(seed, Mage(Spells.Puppeteer, Act.Strattone), Man(3.4f, 1.2f), Man(8, 4, "altro"));
                if (!g.Tug("uomo", new Spot(3.4f, -2))[0].Hit) continue;
                var man = g.Find("uomo");
                if (!man.Alive) down++;
                else
                {
                    clung++;
                    Assert.That((Arena.Crypt.Blocked(man.At), man.d < 0), Is.EqualTo((false, true)), "sul bordo, ma in piedi");
                }
            }
            Assert.That(down, Is.InRange(40, 90));
            Assert.That(clung, Is.InRange(20, 80));

            var (f, _) = Until(seed => NewFight(seed, Mage(Spells.Puppeteer, Act.Strattone), Man(0, 2.6f), Man(-3, 2.2f, "altro")), g => g.Tug("uomo", new Spot(-3, 2.2f)));
            Assert.That(f.Find("uomo").hp, Is.InRange(194, 199));
            Assert.That(f.Find("altro").hp, Is.InRange(194, 199));

            (f, _) = Until(seed => NewFight(seed, Mage("", Act.Strattone), Man(0, 2.6f), Man(-3, 2.2f, "altro")), g => g.Tug("uomo", new Spot(-3, 2.2f)));
            Assert.That(f.Find("uomo").hp + f.Find("altro").hp, Is.EqualTo(400), "senza il ramo non si fanno male");
            Assert.That(f.Find("uomo").At.To(new Spot(0, 2.6f)), Is.LessThanOrEqualTo(Fight.TugLength + 0.01f));
        }

        [Test]
        public void HitHim_TurnsOneAgainstHisFriend()
        {
            var (f, _) = Until(Spells.Puppeteer, Act.ColpisciLui, Man(4, 1.2f), Man(5, 1.2f, "altro"));
            To(f, "uomo");
            var blow = f.AutoTurn().First(e => e.Kind == FightEventKind.Colpo);
            Assert.That(blow.Target, Is.EqualTo("altro"));
            Assert.That(f.Find("uomo").turned, Is.EqualTo(1));
        }

        [Test]
        public void SwappingPlaces_CatchesEnemiesInTheWeb_AndFreesFriends()
        {
            var (f, _) = Until(seed =>
            {
                var g = NewFight(seed, Mage(Spells.Puppeteer, Act.CambioPosto), Man(1, 1.2f));
                g.S.webs.Add(new WebPatch { x = -3, d = 1.2f });
                return g;
            }, g => g.Use(Act.CambioPosto, "uomo"));
            Assert.That((f.Find("uomo").stuck, f.Find("uomo").x, f.Current.x), Is.EqualTo((true, -3f, 1f)));

            var ottavia = Put(Bestiary.Ottavia(), 1, 1.2f);
            ottavia.stuck = true;
            f = NewFight(1, Mage(Spells.Puppeteer, Act.CambioPosto), ottavia, Man(8, 1));
            f.Use(Act.CambioPosto, "ottavia");
            Assert.That((f.Find("ottavia").stuck, f.Find("ottavia").x), Is.EqualTo((false, -3f)));
        }

        [Test]
        public void TheDoubleKnot_SharesHalfOfTheHurt()
        {
            var f = NewFight(1, Mage(Spells.Puppeteer, Act.NodoDoppio), Man(1, 1.2f), Man(2, 1.2f, "altro"), Man(8, 3, "lontano"));
            f.Use(Act.NodoDoppio, "uomo");
            Assert.That(f.StatesOf(f.Find("altro")), Does.Contain("nodo doppio"));
            for (var i = 0; i < 50 && f.Find("uomo").hp == 200; i++)
            {
                f.S.action = true;
                f.Use(Act.Deflagrazione, "uomo");
            }
            Assert.That(200 - f.Find("altro").hp, Is.EqualTo((200 - f.Find("uomo").hp) / 2));
            Assert.That(f.Find("lontano").hp, Is.EqualTo(200));
        }

        [Test]
        public void HoldingAPose_IsOnlyForPeople_AndTheBlowsAreCritical()
        {
            var wolf = Put(Bestiary.Wolf("lupo", "Lupo", 200), 1, 3);
            var (f, _) = Until(Spells.Puppeteer, Act.InPosa, Man(-2, 1.2f), wolf);
            Assert.That(f.OddsFor(f.Current, f.Find("uomo"), Act.Lama).Why, Does.Contain("in posa"));
            var events = To(f, "fosco");
            Assert.That(events.Any(e => e.Kind == FightEventKind.Libero && e.Who == "uomo"), Is.True);
            Assert.That(f.Find("uomo").posed, Is.False);
            Assert.That(f.TargetsOf(Act.InPosa).Select(b => b.id), Is.EqualTo(new[] { "uomo" }));
        }

        // ---------------------------------------------------------------- Vedova

        [Test]
        public void TheWidowsBite_Poisons_AndTheLastDropSpreads()
        {
            var (f, _) = Until(seed => NewFight(seed, Mage(Spells.Widow, Act.MorsoVedova, Act.UltimaGoccia), Man(-2, 1.2f), Man(-1, 1.2f, "altro")), g => g.Use(Act.MorsoVedova, "uomo"));
            var man = f.Find("uomo");
            Assert.That(man.poison, Is.EqualTo(3));
            var hp = man.hp;
            f.Use(Act.UltimaGoccia, "uomo");
            Assert.That(hp - man.hp, Is.InRange(3, 18));
            Assert.That((man.poison, f.Find("altro").poison), Is.EqualTo((0, 3)));
            hp = f.Find("altro").hp;
            for (var i = 0; i < 4; i++) To(f, "fosco");
            Assert.That(hp - f.Find("altro").hp, Is.InRange(3, 18));
            Assert.That(f.Find("altro").poison, Is.EqualTo(0));
        }

        [Test]
        public void TheWidow_HurtsTheHelplessMore_OncePerTurn()
        {
            int Total(string branch)
            {
                var total = 0;
                for (var seed = 1; seed <= 300; seed++)
                {
                    var man = Man(1, 1.2f);
                    man.poison = 3;
                    var f = NewFight(seed, Mage(branch, Act.MorsoVedova), man);
                    var bolt = f.Use(Act.Deflagrazione, "uomo");
                    if (bolt[0].Hit) total += 200 - man.hp;
                    var hp = man.hp;
                    f.S.action = true;
                    f.Use(Act.Deflagrazione, "uomo");
                    if (bolt[0].Hit) Assert.That(hp - man.hp, Is.LessThanOrEqualTo(10));
                }
                return total;
            }
            Assert.That(Total(Spells.Widow), Is.GreaterThan(Total("") * 1.4));
        }

        [Test]
        public void BitterBlood_AnswersHardBlows_AndSpendsACharge()
        {
            for (var seed = 1; ; seed++)
            {
                var man = Man(-2, 1.2f);
                man.damageBonus = 6;
                var f = NewFight(seed, Mage(Spells.Widow, Act.VelenoRitorno), man);
                Assert.That(f.WhyNot(Act.VelenoRitorno), Is.EqualTo("scatta da solo"));
                f.NextTurn();
                if (!f.Use(Act.Lama, "fosco")[0].Hit) continue;
                Assert.That(man.hp, Is.InRange(180, 199));
                Assert.That((f.Find("fosco").charges, f.Find("fosco").reaction), Is.EqualTo((8, false)));
                return;
            }
        }

        [Test]
        public void SilkBlades_CutWhoStartsThere_AndOthersWalkAround()
        {
            var f = NewFight(1, Mage(Spells.Widow, Act.LameSeta), Man(2, 1.2f), Man(8, 4, "altro"));
            f.UseAt(Act.LameSeta, new Spot(2, 1.2f));
            To(f, "uomo");
            Assert.That(200 - f.Find("uomo").hp, Is.InRange(4, 16));
            f.AutoTurn();
            Assert.That(f.Find("uomo").At.To(new Spot(2, 1.2f)), Is.GreaterThan(Fight.BladesRadius), "ne esce appena può");
        }

        [Test]
        public void TheBrood_JoinsRightAfterFosco_AndPoisons()
        {
            for (var seed = 1; ; seed++)
            {
                var f = NewFight(seed, Mage(Spells.Widow, Act.Nidiata), Man(-1.4f, 1.2f));
                f.Use(Act.Nidiata);
                Assert.That(f.Current.id, Is.EqualTo("fosco"));
                Assert.That(f.S.fighters.Count, Is.EqualTo(3));
                f.S.action = true;
                Assert.That(f.WhyNot(Act.Nidiata), Is.EqualTo("c'è già"));
                f.NextTurn();
                Assert.That((f.Current.id, f.Current.mine, f.Arena.Blocked(f.Current.At)), Is.EqualTo(("nidiata", true, false)));
                if (!f.AutoTurn().Any(e => e.Kind == FightEventKind.Colpo && e.Hit)) continue;
                Assert.That(f.Find("uomo").poison, Is.EqualTo(3));
                return;
            }
        }

        [Test]
        public void HeavyBlood_CannotBeResistedByThePoisoned()
        {
            var man = Man(1, 1.2f);
            man.poison = 3;
            var f = NewFight(1, Mage(Spells.Widow, Act.SanguePesante), man);
            Assert.That(f.OddsFor(f.Current, man, Act.SanguePesante).Percent, Is.EqualTo(100));
            f.Use(Act.SanguePesante, "uomo");
            Assert.That(man.weak, Is.EqualTo(3));
        }

        // ---------------------------------------------------------------- Incubo

        [Test]
        public void TheLullaby_LastsThreeTurns_AndWakingIsWorse()
        {
            var (f, _) = Until(Spells.Nightmare, Act.NinnaNanna, Man(-2, 1.2f));
            var man = f.Find("uomo");
            for (var left = 3; left > 0; left--)
            {
                Assert.That(man.asleep, Is.EqualTo(left));
                To(f, "fosco");
            }
            Assert.That((man.asleep, man.scared), Is.EqualTo((0, 1)));

            (f, _) = Until(Spells.Nightmare, Act.NinnaNanna, Man(-2, 1.2f));
            man = f.Find("uomo");
            for (var i = 0; i < 40 && man.hp == 200; i++)
            {
                f.S.action = true;
                f.Use(Act.Deflagrazione, "uomo");
            }
            Assert.That((man.asleep, man.scared), Is.EqualTo((0, 1)));
        }

        [Test]
        public void TheFrightened_DoNotComeCloser()
        {
            var (f, _) = Until(Spells.Nightmare, Act.GuardaDietro, Man(2, 1.2f));
            var man = f.Find("uomo");
            var before = man.At.To(f.Current.At);
            To(f, "uomo");
            f.AutoTurn();
            Assert.That(man.At.To(f.Find("fosco").At), Is.GreaterThanOrEqualTo(before - 0.05f));
        }

        [Test]
        public void TheCopies_TakeBlowsInstead()
        {
            var broken = 0;
            for (var seed = 1; seed <= 60; seed++)
            {
                var f = NewFight(seed, Mage(Spells.Nightmare, Act.Doppi), Man(-2, 1.2f));
                f.Use(Act.Doppi);
                f.NextTurn();
                f.Use(Act.Lama, "fosco");
                var fosco = f.Find("fosco");
                if (fosco.copies == 2) broken++;
                Assert.That(fosco.copies == 2 && fosco.hp < 26, Is.False);
            }
            Assert.That(broken, Is.GreaterThan(15));
        }

        [Test]
        public void TheCreepingThing_KeepsHimBusy_AndHurts()
        {
            var (f, _) = Until(Spells.Nightmare, Act.CosaStriscia, Man(-2, 1.2f));
            var events = To(f, "fosco");
            Assert.That(200 - f.Find("uomo").hp, Is.InRange(2, 12));
            Assert.That(events.Any(e => e.Kind == FightEventKind.Colpo), Is.False);
            for (var i = 0; i < 3; i++) To(f, "fosco");
            Assert.That(f.Find("uomo").haunted, Is.EqualTo(0));
        }

        [Test]
        public void AFriendlyFace_EndsTheFight_UnlessSomeoneHurtsHim()
        {
            var (f, _) = Until(Spells.Nightmare, Act.FacciaAmica, Man(-2, 1.2f));
            Assert.That((f.S.over, f.S.won), Is.EqualTo((true, true)));

            (f, _) = Until(Spells.Nightmare, Act.FacciaAmica, Man(-2, 1.2f), Man(8, 3, "altro"));
            Assert.That((f.S.over, f.Find("uomo").charmed), Is.EqualTo((false, true)));
            for (var i = 0; i < 40 && f.Find("uomo").hp == 200; i++)
            {
                f.S.action = true;
                f.Use(Act.Deflagrazione, "uomo");
            }
            Assert.That(f.Find("uomo").charmed, Is.False);
        }

        [Test]
        public void Forgotten_NobodyLooksForHim_UntilHeStrikes()
        {
            var f = NewFight(1, Mage(Spells.Nightmare, Act.NessunoRicorda), Man(-2, 1.2f));
            f.Use(Act.NessunoRicorda);
            f.NextTurn();
            Assert.That(f.AutoTurn().Any(e => e.Kind == FightEventKind.Colpo), Is.False);
            f.NextTurn();
            Assert.That(f.OddsFor(f.Current, f.Find("uomo"), Act.Deflagrazione).Why, Does.Contain("non se l'aspetta"));
            f.Use(Act.Deflagrazione, "uomo");
            Assert.That(f.Find("fosco").hidden, Is.False);
        }

        // ---------------------------------------------------------------- equilibrio

        /// <summary>Quante volte su cento vince da solo; gli scontri sono indipendenti, quindi si giocano in parallelo.</summary>
        private static int Rate(string step, int n, ISet<Act> used, Func<int, PhaseOneState> make)
        {
            var all = Enumerable.Range(1, n).AsParallel().Select(seed =>
            {
                var s = make(seed);
                s.GoTo(step);
                var f = s.OpenFight();
                foreach (var a in f.S.fighters) Assert.That(f.Arena.Blocked(a.At), Is.False, a.name);
                var acts = new List<Act>();
                void Note(List<FightEvent> events)
                {
                    foreach (var e in events)
                        if (e.Kind == FightEventKind.Magia || e.Kind == FightEventKind.Ragnatela) acts.Add(e.Act);
                        else if (e.Kind == FightEventKind.Balza && e.Text != null) acts.Add(Act.PassoSogno);
                }
                Note(f.NextTurn());
                for (var i = 0; i < 400 && !f.S.over; i++)
                {
                    Note(f.AutoTurn());
                    Note(f.NextTurn());
                }
                Assert.That(f.S.over, Is.True);
                foreach (var a in f.Living) Assert.That(f.Arena.Blocked(a.At), Is.False, $"seed {seed}: {a.name} dentro un ostacolo");
                var won = f.S.won;
                s.CloseFight();
                if (step == Steps.ProvaRamo) Assert.That((s.step, s.Has(Lesson.Won), s.deaths), Is.EqualTo((Steps.DopoRamo, won, 0)));
                return (won, acts);
            }).ToList();
            if (used != null) used.UnionWith(all.SelectMany(a => a.acts));
            return all.Count(a => a.won) * 100 / n;
        }

        [Test]
        public void EveryBranchAndSpell_IsWorthHaving()
        {
            const int n = 200;
            var bare = Rate(Steps.ProvaRamo, n, null, seed => AtLevel3(seed, null));
            TestContext.WriteLine($"Con i soli poteri del livello 2: {bare}%");
            // Qualche punto in meno è fortuna, e l’automatico non sfrutta bene tutte le magie: non deve essere un disastro.
            var odd = new List<string>();
            foreach (var b in Spells.Branches)
            {
                // Con cento partite a testa qualche punto in meno è solo sfortuna.
                var rates = Spells.Choices(b).Select(spell => (spell.Name, rate: Rate(Steps.ProvaRamo, n, null, seed =>
                {
                    // Con ognuna delle altre, a turno.
                    var others = Spells.Choices(b).Where(o => o != spell).ToList();
                    var s = AtLevel3(seed, b.Id, spell.Act, others[seed % others.Count].Act);
                    s.never.Clear();
                    return s;
                }))).ToList();
                TestContext.WriteLine($"{b.Name} (in media {rates.Average(r => r.rate):0}%): " + string.Join(", ", rates.Select(r => $"{r.Name} {r.rate}%")));
                odd.AddRange(rates.Where(r => r.rate < bare - 8 || r.rate > 95).Select(r => $"{b.Name}, {r.Name}: {r.rate}%"));
            }
            Assert.That(odd, Is.Empty);
        }

        [Test]
        public void TheDoubleTrial_IsFair_EvenWithoutNello()
        {
            foreach (var b in Spells.Branches)
            {
                var rate = Rate(Steps.ProvaRamo, 200, null, seed =>
                {
                    var s = AtLevel3(seed, b.Id, Spells.Common[seed % 5].Act, b.Others[seed % 4].Act);
                    s.threads.Clear();
                    return s;
                });
                TestContext.WriteLine($"In due, {b.Name}: {rate}%");
                Assert.That(rate, Is.InRange(40, 95), b.Name);
            }
        }

        [Test]
        public void LeftAlone_HeCanUseEverySpell()
        {
            foreach (var b in Spells.Branches)
            foreach (var spell in Spells.Choices(b).Prepend(b.First))
            {
                var used = new HashSet<Act>();
                foreach (var step in new[] { Steps.ProvaRamo, Steps.Cammino })
                    Rate(step, 60, used, seed =>
                    {
                        var other = Spells.Choices(b).First(o => o != spell);
                        var s = spell == b.First ? AtLevel3(seed, b.Id, Act.Marchio, Act.Bozzolo) : AtLevel3(seed, b.Id, spell.Act, other.Act);
                        s.world.ambushes = seed;
                        // Le altre gliele vietiamo: deve cavarsela con questa. Ultima goccia da sola non fa niente.
                        s.never = s.spells.Where(i => i != spell.Act.ToString() && !Spells.Find(i).Cantrip && !(spell.Act == Act.UltimaGoccia && i == Act.MorsoVedova.ToString())).ToList();
                        return s;
                    });
                Assert.That(used, Does.Contain(spell.Act), $"{b.Name}, {spell.Name}");
            }
        }

        [Test]
        public void LeftAlone_HeCanUseTheStrongestSpells()
        {
            foreach (var b in Spells.Branches)
            foreach (var spell in b.Strongest.Concat(Spells.Fifth))
            {
                var used = new HashSet<Act>();
                foreach (var step in new[] { Steps.ProvaUltima, Steps.Scorta })
                    Rate(step, 100, used, seed =>
                    {
                        var s = AtLevel3(seed, b.Id, Act.Marchio, Act.Bozzolo);
                        s.level = 5;
                        Spells.Crown(s, Spells.LastChoices(b).Where(o => o != spell).Take(Spells.ChosenLast - 1).Prepend(spell).Select(o => o.Act).ToArray());
                        s.never = s.spells.Where(i => i != spell.Act.ToString() && !Spells.Find(i).Cantrip).ToList();
                        return s;
                    });
                Assert.That(used, Does.Contain(spell.Act), $"{b.Name}, {spell.Name}");
            }
        }

        [Test]
        public void Ambushes_StayFair_WithTheBranches()
        {
            foreach (var b in Spells.Branches)
                for (var kind = 0; kind < 3; kind++)
                {
                    var ambush = kind;
                    var rate = Rate(Steps.Cammino, 150, null, seed =>
                    {
                        var choices = Spells.Choices(b).ToList();
                        var s = AtLevel3(seed, b.Id, choices[seed % choices.Count].Act, choices[(seed + 1 + seed / choices.Count % (choices.Count - 1)) % choices.Count].Act);
                        s.world.ambushes = ambush;
                        s.world.threat = 34;
                        return s;
                    });
                    TestContext.WriteLine($"{b.Name}, agguato {kind}: {rate}%");
                    Assert.That(rate, Is.InRange(60, 97), $"{b.Name}, agguato {kind}");
                }
        }
    }
}
