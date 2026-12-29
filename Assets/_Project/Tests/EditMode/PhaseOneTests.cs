using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    public class PhaseOneTests
    {
        private static Fighter Put(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }

        private static Fight NewFight(int seed, params Fighter[] fighters)
        {
            var f = Fight.Start(Arena.Crypt, new SavedDice(seed), fighters, "fosco");
            f.NextTurn();
            return f;
        }

        private static Fight Play(Fight f)
        {
            for (var i = 0; i < 400 && !f.S.over; i++)
            {
                f.AutoTurn();
                f.NextTurn();
            }
            return f;
        }

        [Test]
        public void Path_GoesAroundThePit_AndNeverCrossesWalls()
        {
            var field = new MoveField(Arena.Crypt, new Spot(1.4f, -2.2f), new Spot[0], 12);
            var path = field.PathTo(new Spot(5.6f, -2.2f));
            Assert.That(path, Is.Not.Null);
            Assert.That(MoveField.Length(path), Is.GreaterThan(5f));
            for (var i = 1; i < path.Count; i++)
                for (var t = 0f; t <= 1f; t += 0.05f)
                    Assert.That(Arena.Crypt.InPit(path[i - 1].Toward(path[i], t)), Is.False);
            Assert.That(field.Reaches(new Spot(3.5f, -2f)), Is.False);
        }

        [Test]
        public void Dais_IsReachedOnlyByTheSteps()
        {
            var down = new Spot(-5, -1);
            var up = new Spot(-5, -2.4f);
            Assert.That(new MoveField(Arena.Crypt, down, new Spot[0], 2).Reaches(up), Is.False);
            Assert.That(new MoveField(Arena.Crypt, down, new Spot[0], 7).Reaches(up), Is.True);
            Assert.That(Arena.Crypt.Blocked(FirstFight.CocoonAt), Is.False);
            Assert.That(new MoveField(Arena.Crypt, FirstFight.CocoonAt, new Spot[0], 20).Reaches(FirstFight.FoscoAt), Is.True);
        }

        [Test]
        public void Move_SpendsSpeed_AndStopsAtTheLimit()
        {
            var f = NewFight(1, Put(Bestiary.Fosco(14, 14, 1), -3.2f, 1.2f), Put(Bestiary.Goblin(), 5.9f, 1));
            Assert.That(f.Move(new Spot(5f, 1.2f)), Is.Empty);
            Assert.That(f.Move(new Spot(-0.2f, 1.2f)).Single().Kind, Is.EqualTo(FightEventKind.Cammina));
            Assert.That(f.S.moveLeft, Is.EqualTo(3f).Within(0.3f));
        }

        [Test]
        public void Push_IntoThePit_KillsAndEndsTheFight()
        {
            for (var seed = 1; ; seed++)
            {
                var f = NewFight(seed, Put(Bestiary.Fosco(14, 14, 1), 3.4f, 0.3f), Put(Bestiary.Goblin(), 3.4f, -0.7f));
                Assert.That(f.OddsFor(f.Current, f.Find("goblin"), Act.Spinta).Why, Is.EqualTo("finisce di sotto"));
                var events = f.Use(Act.Spinta, "goblin");
                if (!events[0].Hit) continue;
                Assert.That(f.S.over && f.S.won, Is.True);
                Assert.That(events.Select(e => e.Kind), Is.EqualTo(new[] { FightEventKind.Spinta, FightEventKind.Precipita, FightEventKind.Fine }));
                return;
            }
        }

        [Test]
        public void Web_CatchesEnemies_ButNotThePacted()
        {
            var f = NewFight(1, Put(Bestiary.Fosco(14, 14, 1), 1.6f, 2.6f), Put(Bestiary.Goblin(), 8, 2.6f));
            f.Move(new Spot(3.4f, 2.6f));
            Assert.That(f.Current.stuck, Is.False);
            f.NextTurn();
            var events = f.Move(new Spot(4.6f, 3.2f)).Concat(f.Move(new Spot(4.3f, 2.6f))).ToList();
            Assert.That(events.Any(e => e.Kind == FightEventKind.Bloccato), Is.True);
            f.NextTurn();
            var next = f.NextTurn();
            Assert.That(next.Any(e => e.Kind == FightEventKind.Libero && e.Who == "goblin"), Is.True);
            Assert.That(f.Current.id, Is.EqualTo("fosco"), "chi si libera perde il turno");
            Assert.That(Arena.Crypt.InWeb(f.Find("goblin").At), Is.False);
        }

        [Test]
        public void LeavingAnEnemy_GivesHimOneFreeStrike()
        {
            var f = NewFight(3, Put(Bestiary.Fosco(14, 14, 1), -1, 1.2f), Put(Bestiary.Goblin(), 0, 1.2f));
            var events = f.Move(new Spot(-3.5f, 1.2f));
            Assert.That(events.Count(e => e.Kind == FightEventKind.Colpo && e.Who == "goblin"), Is.EqualTo(1));
            Assert.That(f.Find("goblin").reaction, Is.False);
        }

        [Test]
        public void Odds_FollowHeightCoverAndCrowding()
        {
            var goblin = Put(Bestiary.Goblin(), 0.2f, 1);
            var fosco = Put(Bestiary.Fosco(14, 14, 1), -3.4f, 1);
            var f = NewFight(1, fosco, goblin);
            Assert.That(f.OddsFor(fosco, goblin, Act.Deflagrazione).Percent, Is.EqualTo(65));
            fosco.MoveTo(new Spot(-5, -2));
            Assert.That(f.OddsFor(fosco, goblin, Act.Deflagrazione).Why, Does.Contain("dall'alto"));
            fosco.MoveTo(new Spot(0.2f, -2.4f));
            Assert.That(f.OddsFor(fosco, goblin, Act.Deflagrazione).Why, Does.Contain("al riparo"));
            fosco.MoveTo(new Spot(-0.8f, 1));
            Assert.That(f.OddsFor(fosco, goblin, Act.Deflagrazione).Percent, Is.EqualTo(42));
        }

        [Test]
        public void Lamp_FallsOnce_OnWhoeverIsUnder()
        {
            var f = NewFight(5, Put(Bestiary.Fosco(14, 14, 1), -4, 1.2f), Put(Bestiary.Goblin(), 0.4f, 1.7f));
            var events = f.DropLamp();
            Assert.That(events[0].Kind, Is.EqualTo(FightEventKind.Lampadario));
            Assert.That(f.Find("goblin").hp, Is.LessThan(12));
            Assert.That(f.S.lampUp, Is.False);
            Assert.That(f.DropLamp(), Is.Empty);
        }

        [Test]
        public void EachTurn_AllowsOneActionAndOneBonus()
        {
            var f = NewFight(2, Put(Bestiary.Fosco(5, 14, 2), -3, 1.2f), Put(Bestiary.Goblin(), 5, 1.2f));
            f.Find("goblin").hp = f.Find("goblin").maxHp = 200;
            Assert.That(f.Use(Act.Deflagrazione, "goblin"), Is.Not.Empty);
            Assert.That(f.Use(Act.Deflagrazione, "goblin"), Is.Empty);
            Assert.That(f.Use(Act.Pozione), Is.Not.Empty);
            Assert.That(f.Use(Act.Pozione), Is.Empty);
            Assert.That(f.Current.potions, Is.EqualTo(1));
        }

        [Test]
        public void AutoPlay_AlwaysEnds_AndTheFirstFightIsFair()
        {
            var wins = 0;
            const int n = 300;
            for (var seed = 1; seed <= n; seed++)
            {
                var s = PhaseOneState.New(seed);
                var f = s.OpenFight();
                f.NextTurn();
                Play(f);
                Assert.That(f.S.over, Is.True, "seed " + seed);
                if (f.S.won) wins++;
            }
            TestContext.WriteLine($"Vittorie in automatico: {wins * 100 / n}%");
            Assert.That(wins * 100 / n, Is.InRange(65, 97));
        }

        [Test]
        public void AutoPlay_WorksForAWholeParty()
        {
            for (var seed = 1; seed <= 60; seed++)
            {
                var f = NewFight(seed, Put(Bestiary.Fosco(14, 14, 1), -5.7f, -2.5f), Put(Bestiary.Ottavia(), -3, 1.6f),
                    Put(Bestiary.Goblin("g1"), 5.7f, 0.4f), Put(Bestiary.Goblin("g2", "Goblin storto"), 5.9f, 3.3f), Put(Bestiary.Wolf(), 7, 1.7f));
                Play(f);
                Assert.That(f.S.over, Is.True);
                foreach (var a in f.Living) Assert.That(Arena.Crypt.Blocked(a.At), Is.False, $"seed {seed}: {a.name} dentro un muro");
            }
        }

        [Test]
        public void Defeat_InTheCrypt_RemakesFosco_AndTheGoblinStaysHurt()
        {
            var s = PhaseOneState.New(1);
            s.devotion = 3;
            var f = s.OpenFight();
            Assert.That(f.S.lessons, Is.True);
            f.Find("fosco").hp = 0;
            f.Find("goblin").hp = 5;
            f.S.over = true;
            s.CloseFight();
            Assert.That((s.step, s.deaths, s.devotion, s.fighting), Is.EqualTo((Steps.Rinascita, 1, 3, false)));
            Assert.That(Dialogues.Remade(1), Is.Not.SameAs(Dialogues.Remade(2)));
            s.GoTo(Steps.Soglia);
            f = s.OpenFight(new Spot(-3, 1));
            Assert.That((f.Find("goblin").hp, f.Find("fosco").hp, f.S.lessons), Is.EqualTo((5, 14, false)));
        }

        /// <summary>Con le lezioni si comincia dalla Deflagrazione, e in tre giri si ha tutto.</summary>
        [Test]
        public void Lessons_UnlockActionsRoundByRound()
        {
            var s = PhaseOneState.New(1);
            var f = s.OpenFight();
            f.NextTurn();
            Assert.That(new[] { Act.Deflagrazione, Act.Lama, Act.Spinta, Act.Pozione }.Select(f.Unlocked), Is.EqualTo(new[] { true, false, false, false }));
            f.S.round = 2;
            Assert.That(f.Unlocked(Act.Spinta) && !f.Unlocked(Act.Pozione), Is.True);
            f.S.round = 3;
            Assert.That(f.Unlocked(Act.Pozione), Is.True);
        }

        [Test]
        public void RoadFight_IsFair_AndIsNeverRepeated()
        {
            var wins = 0;
            const int n = 300;
            for (var seed = 1; seed <= n; seed++)
            {
                var s = PhaseOneState.New(seed);
                s.GoTo(Steps.Strada);
                var f = s.OpenFight();
                f.NextTurn();
                Play(f);
                Assert.That(f.S.over, Is.True, "seed " + seed);
                foreach (var a in f.Living) Assert.That(Arena.Road.Blocked(a.At), Is.False, $"seed {seed}: {a.name} dentro un sasso");
                var won = f.S.won;
                s.CloseFight();
                Assert.That((s.step, s.power, s.deaths, s.bond), Is.EqualTo((Steps.Fuoco, won ? 1 : 0, won ? 0 : 1, won ? 1 : 0)));
                if (won) wins++;
            }
            TestContext.WriteLine($"Vittorie in automatico sulla strada: {wins * 100 / n}%");
            Assert.That(wins * 100 / n, Is.InRange(55, 85));
        }

        [Test]
        public void Choices_MoveTheScale_AndTheTalkContinues()
        {
            var s = PhaseOneState.New(1);
            s.GoTo(Steps.Risveglio);
            var l = Dialogues.Awakening(s);
            Assert.That(l[l.Count - 1].Choices.Length, Is.EqualTo(3));
            s.line = l.Count - 1;
            s.Pick(l[s.line], 0);
            Assert.That(s.devotion, Is.EqualTo(1));
            l = Dialogues.Awakening(s);
            Assert.That(l[s.line].Text, Does.Contain("appoggiato un attimo"));
            s.line = l.Count - 1;
            s.Pick(l[s.line], 2);
            Assert.That((s.devotion, s.notes.Count), Is.EqualTo((0, 2)));
            Assert.That(Dialogues.Awakening(s).Last().Text, Does.StartWith("Bravo, tesoro"));
        }

        private static PhaseOneState Dream(int power, int devotion, params int[] picks)
        {
            var s = PhaseOneState.New(1);
            s.power = power;
            s.devotion = devotion;
            s.GoTo(Steps.Sogno);
            foreach (var p in picks)
            {
                var l = Dreams.Night(s);
                s.line = l.Count - 1;
                s.Pick(l[s.line], p);
            }
            return s;
        }

        [Test]
        public void Dream_CostsPower_AndShowsInTheMorning()
        {
            var free = Dream(0, 0, 0, 0, 1);
            Assert.That((free.power, free.devotion, Dreams.VotesForest(free)), Is.EqualTo((0, 2, true)), "con dolcezza, e si fida");
            var cold = Dream(0, -3, 0, 0, 1);
            Assert.That(Dreams.VotesForest(cold), Is.False, "con dolcezza, ma non si fida");
            var lie = Dream(2, 0, 0, 0, 3);
            Assert.That((lie.power, Dreams.VotesForest(lie)), Is.EqualTo((0, true)));
            var scared = Dream(1, 0, 2);
            Assert.That((scared.power, scared.upset, scared.devotion), Is.EqualTo((0, true, -2)));
            scared.GoTo(Steps.Colazione);
            Assert.That(Dreams.Breakfast(scared)[0].Text, Does.Contain("gallo"));
            var broke = Dream(0, 0, 2);
            Assert.That((broke.picks.Count, broke.upset), Is.EqualTo((0, false)), "senza Potere non si può spaventare");
        }

        /// <summary>Copia come fa JsonUtility: solo campi pubblici di tipi semplici, liste e classi serializzabili; tutto il resto è un errore.</summary>
        internal static object Photo(object o)
        {
            if (o == null) return null;
            var t = o.GetType();
            if (t.IsPrimitive || o is string) return o;
            if (o is System.Collections.IList list)
            {
                var copies = (System.Collections.IList)System.Activator.CreateInstance(t);
                foreach (var i in list) copies.Add(Photo(i));
                return copies;
            }
            Assert.That(t.IsSerializable, Is.True, t.Name + " non si salva");
            var copy = System.Activator.CreateInstance(t);
            foreach (var f in t.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)) f.SetValue(copy, Photo(f.GetValue(o)));
            return copy;
        }

        /// <summary>La fotografia a metà scontro, ricaricata, continua identica: stessi dadi, stesso turno.</summary>
        [Test]
        public void Snapshot_InTheMiddleOfAFight_ContinuesTheSame()
        {
            var s = PhaseOneState.New(42);
            var f = s.OpenFight();
            f.NextTurn();
            f.AutoTurn();
            s.town = new TownState();
            new TownDay(s.town, new SavedDice(1)).Tick(1);
            var copy = (PhaseOneState)Photo(s);
            Assert.That(copy.town.people.Count, Is.EqualTo(s.town.people.Count));
            var g = copy.OpenFight();
            string Rest(Fight x)
            {
                var all = new List<string>();
                for (var i = 0; i < 100 && !x.S.over; i++)
                    foreach (var e in x.NextTurn().Concat(x.AutoTurn())) all.Add($"{e.Kind} {e.Who} {e.Amount} {e.Text}");
                return string.Join("\n", all);
            }
            Assert.That(Rest(g), Is.EqualTo(Rest(f)));
        }
    }
}
