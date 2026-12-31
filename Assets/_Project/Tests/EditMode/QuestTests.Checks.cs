using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le prove di caratteristica nelle missioni generate.</summary>
    public partial class QuestTests
    {
        /// <summary>Un lavoro preso dalla bacheca, con dentro la verità che si vuole.</summary>
        private static Quest Job(PhaseOneState s, string truth, string place = null)
        {
            var story = Story.All.First(t => t.Truth == truth);
            var q = new Quest { id = "foglio-" + (s.quests.Count + 1), story = truth, town = WorldTrip.Home, giver = Folk.Of("altrove").First(story.Suits).Id, place = place ?? story.Places[0], blame = story.Blames[0], born = 1 };
            s.quests.Add(q);
            s.errand = q.id;
            return q;
        }

        private static void Hire(PhaseOneState s, string seat, string who)
        {
            Partings.Seat(s, seat).who = who;
        }

        [Test]
        public void ABonus_IsAbilityPlusProficiency()
        {
            Assert.That(Checks.Bonus(Cast.Nello, 3, Skill.Intuizione), Is.EqualTo(5));
            Assert.That(Checks.Bonus(Cast.Nello, 4, Skill.Intuizione), Is.EqualTo(6), "al livello 4 sale la saggezza");
            Assert.That(Checks.Bonus(Cast.Nello, 5, Skill.Intuizione), Is.EqualTo(7), "al livello 5 la competenza");
            Assert.That(Checks.Bonus(Cast.Fosco, 1, Skill.Atletica), Is.Zero);
            Assert.That(Checks.Bonus("ombretta", 1, Skill.Furtivita), Is.EqualTo(7), "mani esperte");
            foreach (var m in Guild.All) Assert.That(Checks.Of(m.Id).Knows, Is.Not.Empty, m.Id);
            foreach (var who in new[] { Candidates.Isotta, Candidates.Grumo, Candidates.Pepita, Candidates.Corvino }) Assert.That(Checks.Of(who).Knows, Is.Not.Empty, who);
        }

        [Test]
        public void WhatTheyRead_IsWhatHappens([Values(Skill.Furtivita, Skill.Intuizione, Skill.Arcano)] Skill skill)
        {
            var s = At(Steps.Lavoro);
            var q = Job(s, "furto-fame");
            Hire(s, Cast.Ottavia, "ombretta");
            s.errand = q.id;
            foreach (var edge in new[] { false, true })
            {
                const int times = 4000;
                var won = Enumerable.Range(0, times).Count(_ =>
                {
                    q.checks.Clear();
                    return Roll(s, skill, edge);
                });
                Assert.That(100f * won / times, Is.EqualTo(Checks.Chance(s, q, skill, edge)).Within(3));
            }

            bool Roll(PhaseOneState state, Skill what, bool twice)
            {
                // Lo stesso conto del gioco, con i pezzi che si vedono da fuori.
                var (who, bonus) = Checks.Best(state, what);
                var die = System.Math.Max(state.dice.Die(20), twice ? state.dice.Die(20) : 0);
                var guide = who == Cast.Nello ? 0 : state.dice.Die(4);
                return die + bonus + guide >= Checks.Target(state, q);
            }
        }

        [Test]
        public void AFailedJob_PaysNothing_AndTheTroubleStays()
        {
            var seen = 0;
            for (var seed = 1; seed <= 60; seed++)
            {
                var s = At(Steps.Lavoro, seed);
                var q = Job(s, "furto-fame");
                var (coins, xp, power) = (s.KitOf(Cast.Ottavia).coins, s.Experience, s.power);
                Read(s, () => Errands.Of(s).Approach(s), seed % 3);
                s.GoTo(Steps.Bivio);
                Read(s, () => Errands.Of(s).Decide(s), 2);
                var job = (Story)Errands.Of(s);
                var turn = q.checks.Single(c => c.what == Checks.Turning);
                Assert.That(job.Failed(s), Is.EqualTo(turn.Margin <= -Checks.Wide), "di poco non è ancora persa");
                if (!turn.Passed && !job.Failed(s)) Assert.That(job.Peaceful(s), Is.False, "quasi vuol dire combattere");
                if (!job.Failed(s)) continue;
                seen++;
                Assert.That((job.Peaceful(s), job.Stays(s), job.Returns(s)), Is.EqualTo((true, false, false)));
                s.GoTo(Steps.DopoLavoro);
                Read(s, () => Errands.Of(s).After(s));
                s.GoTo(Steps.RitornoLavoro);
                Read(s, () => Errands.Of(s).Home(s));
                Errands.Of(s).Finish(s);
                Assert.That((q.done, q.failed, s.KitOf(Cast.Ottavia).coins - coins, s.power - power), Is.EqualTo((true, true, 0, 0)));
                Assert.That(s.Experience - xp, Is.EqualTo(Story.Worth(3) / 2));
                Assert.That(Quests.RegardOf(s, q.giver), Is.EqualTo(-1));
                Assert.That(Journal.Quests(s).Single(e => e.Title == job.Title).Lines[0], Does.StartWith("È andata male"));
            }
            Assert.That(seen, Is.GreaterThan(0));
        }

        [Test]
        public void LosingTheFight_AfterABotchedPlan_LosesTheJob()
        {
            for (var seed = 1; seed <= 200; seed++)
            {
                var s = At(Steps.Lavoro, seed);
                var q = Job(s, "furto-fame");
                Read(s, () => Errands.Of(s).Approach(s), 0);
                s.GoTo(Steps.Bivio);
                Read(s, () => Errands.Of(s).Decide(s), 2);
                var job = (Story)Errands.Of(s);
                var turn = q.checks.Single(c => c.what == Checks.Turning);
                if (job.Failed(s)) continue;
                s.Remember(job.Lost);
                Assert.That(job.Failed(s), Is.EqualTo(!turn.Passed));
                if (!turn.Passed) return;
            }
            Assert.Fail("mai fallita di poco");
        }

        [Test]
        public void WhatThePatronForces_NeverFails()
        {
            for (var seed = 1; seed <= 30; seed++)
            {
                var s = At(Steps.Lavoro, seed);
                var q = Job(s, "furto-fame");
                Read(s, () => Errands.Of(s).Approach(s), 1);
                s.GoTo(Steps.Bivio);
                Read(s, () => Errands.Of(s).Decide(s), 3);
                Assert.That(q.checks.Any(c => c.what == Checks.Turning), Is.False);
                Assert.That(((Story)Errands.Of(s)).Failed(s), Is.False);
            }
        }

        [Test]
        public void AThief_LooksTwice_AndAWizardOnlyAmongRuins()
        {
            bool Looks(string who, string place)
            {
                for (var seed = 1; seed <= 20; seed++)
                {
                    var s = At(Steps.Lavoro, seed);
                    Hire(s, who == "ombretta" ? Cast.Ottavia : Cast.Nello, who);
                    var q = Job(s, "furto-fame", place);
                    Read(s, () => Errands.Of(s).Approach(s), 0);
                    if (q.checks.Any(c => c.what == Checks.Extra && c.who == who)) return true;
                }
                return false;
            }
            Assert.That((Looks("ombretta", "bosco"), Looks("ermete", "bosco"), Looks("ermete", "santuario"), Looks("baldo", "santuario")), Is.EqualTo((true, false, true, false)));
        }

        [Test]
        public void ABard_HelpsEveryone_AndGuidanceNeverHelpsTheCleric()
        {
            var s = At(Steps.Lavoro);
            var alone = Checks.Best(s, Skill.Atletica).bonus;
            Hire(s, Cast.Nello, "fiorello");
            Assert.That(Checks.Best(s, Skill.Atletica).bonus, Is.EqualTo(alone + 1));
            for (var seed = 1; seed <= 20; seed++)
            {
                s = At(Steps.Lavoro, seed);
                var q = Job(s, "furto-fame");
                for (var way = 0; way < 2; way++) Read(s, () => Errands.Of(s).Approach(s), way);
                foreach (var c in q.checks) Assert.That(c.guide > 0, Is.EqualTo(c.who != Cast.Nello), c.who);
            }
        }

        /// <summary>Un discorso in cui il giocatore non dice niente.</summary>
        private static void Silent(PhaseOneState s, System.Func<List<Line>> script)
        {
            for (var l = script(); s.line < l.Count; l = script())
                if (l[s.line].Choices.Length > 0) s.Pick(l[s.line], Timing.Silence(l[s.line], s.dice), alone: true);
                else s.line++;
        }

        [Test]
        public void MostJobsEndWell_ButNotAll([Values(1, 3, 5)] int level)
        {
            // Nessuno dice niente: fanno tutto loro, com'è di solito.
            int jobs = 0, failed = 0, peace = 0, knew = 0, shorter = 0;
            for (var seed = 1; seed <= 50; seed++)
            for (var sheet = 0; sheet < Quests.Sheets; sheet++)
            {
                var s = At(Steps.SognoFogli, seed * 31, level, level > 1);
                Quests.Refresh(s, Map);
                var q = Quests.Here(s).ElementAt(sheet);
                s.errand = q.id;
                s.GoTo(Steps.Lavoro);
                Silent(s, () => Errands.Of(s).Approach(s));
                s.GoTo(Steps.Bivio);
                Silent(s, () => Errands.Of(s).Decide(s));
                var job = (Story)Errands.Of(s);
                if (!job.Failed(s) && job.Peaceful(s)) peace++;
                if (!job.Peaceful(s))
                {
                    s.GoTo(Steps.AttesaLavoro);
                    Fight(s, job.Arena);
                    s.GoTo(Steps.DopoLavoro);
                }
                jobs++;
                if (job.Failed(s)) failed++;
                if (q.shortcut) shorter++;
                if (s.facts.Any(f => f.EndsWith("-capito"))) knew++;
            }
            TestContext.WriteLine($"livello {level}: fallite {100f * failed / jobs:0}%, senza combattere {100f * peace / jobs:0}%, verità {100f * knew / jobs:0}%, scorciatoie {100f * shorter / jobs:0}%");
            Assert.That(failed / (float)jobs, Is.InRange(0.03f, 0.3f));
            Assert.That(peace / (float)jobs, Is.InRange(0.08f, 0.5f));
        }
    }
}
