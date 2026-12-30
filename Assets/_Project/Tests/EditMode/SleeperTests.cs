using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>I sogni degli abitanti (in prova): capire le frasi, la paura, la missione costruita insieme e quello che ne nasce.</summary>
    public class SleeperTests
    {
        private static WorldMap _map;

        private static WorldMap Map
        {
            get
            {
                if (_map != null) return _map;
                for (var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); d != null; d = d.Parent)
                {
                    var p = Path.Combine(d.FullName, "Assets", "_Project", "Resources", "Map", "world.json");
                    if (File.Exists(p)) return _map = WorldMap.FromJson(File.ReadAllText(p), 1600f / 480f);
                }
                Assert.Ignore("world.json non trovato");
                return null;
            }
        }

        private const string Home = WorldTrip.Home;

        /// <summary>Una notte dopo la conquista, con la gente a letto.</summary>
        private static PhaseOneState Night(int seed, string town = Home)
        {
            var s = PhaseOneState.New(seed);
            s.power = 9;
            s.day = 40;
            s.Hour = 23;
            s.world.at = Home;
            s.Remember(Conquest.Finished);
            Residents.Open(s, Map, town);
            return s;
        }

        private static string City => Map.Regions.First(r => r.Inhabited && WorldTrip.IsCity(r) && r.Id != Home).Id;

        private static readonly Regex Broken = new Regex(@"[{}]|  |\.\.|,\s*,|\ba il\b|\ba la\b|\ba le\b|\bcon con\b|\bda il\b|\bdi il\b|\ba A[a-z]|[a-z]\.[A-Z]");

        private static void Clean(string text) => Assert.That(text.Length > 0 && !Broken.IsMatch(text), Is.True, "frase storta: " + text);

        private static void Tomorrow(PhaseOneState s, int days = 1)
        {
            s.day += days;
            s.GoTo(Steps.Mondo);
            Residents.Open(s, Map, Home);
        }

        [Test]
        public void ItOpens_AtNight_AfterGormash()
        {
            var s = Night(1);
            Assert.That(Sleepers.Ready(s, Home), Is.True);
            Assert.That(Sleepers.Ready(s, City), Is.False, "dove non è mai passato nessuno non si entra");
            s.Hour = 12;
            Assert.That(Sleepers.Ready(s, Home), Is.False);
            s.Hour = 2;
            Assert.That(Sleepers.Ready(s, Home), Is.True);
            s.facts.Clear();
            Assert.That(Sleepers.Ready(s, Home), Is.False);
        }

        [Test]
        public void WhenTheWellIsDrunk_TheyDreamOfIt_AndNameNobody()
        {
            var s = Night(4);
            var t = Residents.Find(s, Home).town;
            string Ask(int who, string text)
            {
                s.sleepers.Clear();
                var k = Sleepers.Enter(s, Home, who);
                Assert.That(Sleepers.Names(s, k).Any(b => b.Text == "il pozzo"), Is.True, "al pozzo ci pensano tutti");
                Assert.That(Sleepers.Speak(s, k, text), Is.True);
                Clean(k.answer);
                Assert.That(k.fear, Is.Zero, text);
                Assert.That(k.answer, Does.Not.Contain("Divoratore"));
                return k.answer;
            }
            var said = new HashSet<string>();
            foreach (var days in new[] { 1, 9, 19, 29 })
            {
                t.blight.since = t.day - days;
                foreach (var p in Sleepers.Asleep(s, Home))
                {
                    said.Add(Ask(p.Id, "il pozzo"));
                    Ask(p.Id, "Di che cosa hai paura?");
                    foreach (var b in Sleepers.Names(s, s.sleepers[0]).Where(b => b.Kind == Bubble.Place || b.Kind == Bubble.Thing).ToList()) Ask(p.Id, b.Text);
                }
            }
            Assert.That(said.Count, Is.EqualTo(4), "una battuta per ogni passo");
            t.blight.lost = true;
            Assert.That(Ask(Sleepers.Asleep(s, Home)[0].Id, "il pozzo"), Does.Contain("pane"));
        }

        [Test]
        public void ANight_IsTheSame_AfterMidnight()
        {
            var s = Night(3);
            var who = Sleepers.Asleep(s, Home).First().Id;
            var k = Sleepers.Enter(s, Home, who);
            var night = k.night;
            Clock.Pass(s, 4);
            Assert.That(Sleepers.NightOf(s), Is.EqualTo(night));
            Assert.That(Sleepers.Enter(s, Home, who), Is.SameAs(k));
            Assert.That(k.nights, Is.EqualTo(1));
        }

        [Test]
        public void Children_AreLeftAlone()
        {
            for (var seed = 1; seed <= 20; seed++)
            {
                var s = Night(seed);
                var town = Residents.Find(s, Home).town;
                var asleep = Sleepers.Asleep(s, Home);
                Assert.That(asleep.Count, Is.GreaterThan(8));
                Assert.That(asleep.All(x => town.Get(x.Id).age >= 18), Is.True);
                foreach (var p in town.people.Where(p => p.age < 18)) Assert.That(Sleepers.Enter(s, Home, p.id), Is.Null);
                foreach (var x in asleep)
                    foreach (var b in Sleepers.Names(s, Sleepers.Enter(s, Home, x.Id)).Where(b => b.Kind == Bubble.Person))
                        Assert.That(town.people.Any(p => p.name == b.Text && p.age >= 18), Is.True, b.Text);
            }
        }

        /// <summary>Trascinando soltanto: ogni azione verso ogni cosa che si può, in qualunque ordine, si capisce ed è scritta in italiano.</summary>
        [Test]
        public void DraggingOnly_IsAlwaysUnderstood([Values(0, 1)] int where)
        {
            var town = where == 0 ? Home : City;
            var tried = 0;
            for (var seed = 1; seed <= (where == 0 ? 6 : 1); seed++)
            {
                var s = Night(seed, town);
                foreach (var x in Sleepers.Asleep(s, town))
                {
                    var k = Sleepers.Enter(s, town, x.Id);
                    var names = Sleepers.Names(s, k);
                    Assert.That(names.Count, Is.InRange(5, 12));
                    Assert.That(names.Select(b => b.Text).Distinct().Count(), Is.EqualTo(names.Count));
                    foreach (var a in Sleepers.Acts)
                    foreach (var b in names.Where(a.Fits))
                    {
                        tried++;
                        (k.act, k.toward, k.where, k.how, k.when) = ("", "", "", "", "");
                        var act = Sleepers.Words(s, k, "").First(w => w.Kind == Bubble.Act && w.Text == a.Verb);
                        var texts = new List<string> { Sleepers.Drop(s, k, Sleepers.Drop(s, k, "", act), b), Sleepers.Drop(s, k, Sleepers.Drop(s, k, "", b), act) };
                        Assert.That(texts[0], Is.EqualTo(texts[1]), "l’ordine non deve contare");
                        var text = texts[0];
                        foreach (var kind in tried % 2 == 0 ? new[] { Bubble.When, Bubble.How } : new[] { Bubble.How, Bubble.When })
                        {
                            var more = Sleepers.Words(s, k, text).Where(w => w.Kind == kind).ToList();
                            Assert.That(more, Is.Not.Empty, text);
                            text = Sleepers.Drop(s, k, text, more[tried % more.Count]);
                        }
                        Clean(text);
                        Assert.That(Sleepers.CostOf(s, k, text), Is.EqualTo(0), text);
                        Assert.That(Sleepers.Speak(s, k, text), Is.True);
                        Clean(k.answer);
                        var threads = Sleepers.Threads(s, k);
                        Assert.That((k.fear, k.act, threads[1].value), Is.EqualTo((0, a.Id, b.Text)), text);
                        Assert.That(threads[2].value.Length > 0 && threads[3].value.Length > 0, Is.True, text);
                    }
                    // Un nome da solo, una promessa, una domanda.
                    foreach (var b in names.Concat(Sleepers.Words(s, k, "").Where(w => w.Kind != Bubble.Act)))
                    {
                        (k.act, k.toward, k.where) = ("", "", "");
                        Sleepers.Speak(s, k, Sleepers.Drop(s, k, "", b));
                        Clean(k.answer);
                        Assert.That(k.fear, Is.EqualTo(0), b.Text);
                    }
                }
            }
            TestContext.WriteLine(tried + " frasi composte trascinando");
        }

        [Test]
        public void ReadyOffers_AreNotEveryNight_AndWork()
        {
            int nights = 0, offers = 0;
            for (var seed = 1; seed <= 25; seed++)
            {
                var s = Night(seed);
                foreach (var x in Sleepers.Asleep(s, Home))
                {
                    nights++;
                    var lines = Sleepers.Offers(s, Sleepers.Enter(s, Home, x.Id));
                    Assert.That(lines.Count, Is.EqualTo(x.Wishes ? 2 : 0));
                    if (!x.Wishes) continue;
                    offers++;
                    for (var i = 0; i < 2; i++)
                    {
                        var s2 = Night(seed);
                        var k = Sleepers.Enter(s2, Home, x.Id);
                        Clean(lines[i]);
                        Assert.That(Sleepers.Speak(s2, k, lines[i]), Is.True);
                        Clean(k.answer);
                        Assert.That((k.price, k.ready, k.fear), Is.EqualTo((true, true, 0)), lines[i] + " -> " + k.answer);
                        Assert.That(Sleepers.WhyNot(s2, k), Is.Null);
                        if (offers <= 12) TestContext.WriteLine($"{x.Name}: {lines[i]}\n   {k.answer}");
                    }
                }
            }
            Assert.That(offers / (float)nights, Is.InRange(0.15f, 0.35f));
        }

        [Test]
        public void TheFifthTime_TheyWakeUp()
        {
            var s = Night(5);
            var id = Sleepers.Asleep(s, Home).First().Id;
            var k = Sleepers.Enter(s, Home, id);
            var names = Sleepers.Names(s, k).Count;
            for (var i = 1; i <= Sleepers.Awake; i++)
            {
                Assert.That(k.over, Is.False);
                Assert.That(Sleepers.Speak(s, k, "Il gatto è verde e la minestra pure"), Is.True);
                Assert.That(k.fear, Is.EqualTo(i));
                if (i == 4) Assert.That(Sleepers.Names(s, k).Count, Is.LessThan(names), "con la paura i nomi svaniscono");
            }
            Assert.That(k.over, Is.True);
            Assert.That(Sleepers.Speak(s, k, "Ciao"), Is.False);
            Assert.That(Sleepers.Enter(s, Home, id), Is.Null);
            Assert.That(Residents.Find(s, Home).suspicion, Is.EqualTo(1));
            Tomorrow(s);
            k = Sleepers.Enter(s, Home, id);
            Assert.That((k.fear, k.nights), Is.EqualTo((0, 2)), "la notte dopo ci riprova, e si ricorda");
        }

        /// <summary>Una missione costruita in due notti, un pezzo per volta, scrivendo liberamente.</summary>
        [Test]
        public void TheyRemember_AndGoOnTheNightAfter()
        {
            for (var seed = 1; seed <= 15; seed++)
            {
                var s = Night(seed);
                foreach (var x in Sleepers.Asleep(s, Home).Take(6))
                {
                    var k = Sleepers.Enter(s, Home, x.Id);
                    var b = Sleepers.Names(s, k).First(n => n.Kind == Bubble.Person);
                    Sleepers.Speak(s, k, "Vorrei che tu parlassi. Parla con " + b.Text.ToUpperInvariant() + "!");
                    Assert.That(k.act, Is.EqualTo("parla"));
                    Sleepers.Leave(k);
                }
                Tomorrow(s);
                foreach (var x in Sleepers.Asleep(s, Home).Where(x => Sleepers.Find(s, Home, x.Id) != null))
                {
                    var k = Sleepers.Enter(s, Home, x.Id);
                    Clean(k.answer);
                    Assert.That(k.answer, Does.Contain("parlare"));
                    Sleepers.Speak(s, k, "Che cosa desideri?");
                    Sleepers.Speak(s, k, "Di che cosa hai paura?");
                    Sleepers.Speak(s, k, "domani notte, con le buone");
                    if (k.toward.Length == 0) continue;
                    Assert.That((k.ready, k.when, k.how), Is.EqualTo((true, "domani notte", "con le buone")), k.answer);
                }
            }
        }

        [Test]
        public void ALie_CostsPower_TheTruthDoesNot()
        {
            int lies = 0, truths = 0;
            for (var seed = 1; seed <= 20; seed++)
            {
                var s = Night(seed);
                foreach (var x in Sleepers.Asleep(s, Home))
                {
                    var k = Sleepers.Enter(s, Home, x.Id);
                    foreach (var b in Sleepers.Names(s, k).Where(b => b.Kind == Bubble.Person))
                    {
                        var text = b.Text + " ride di te.";
                        var cost = Sleepers.CostOf(s, k, text);
                        if (cost > 0) lies++; else truths++;
                        s.power = 1;
                        var trust = k.trust;
                        Assert.That(Sleepers.Speak(s, k, text), Is.True);
                        Clean(k.answer);
                        Assert.That((s.power, k.trust > trust), Is.EqualTo((1 - cost, true)));
                        Assert.That(Sleepers.CostOf(s, k, text), Is.EqualTo(0), "la stessa bugia non si paga due volte");
                    }
                    s.power = 0;
                    Assert.That(Sleepers.Speak(s, k, "Ti distruggerò!"), Is.False);
                }
            }
            Assert.That(Math.Min(lies, truths), Is.GreaterThan(20));
        }

        /// <summary>Ogni azione, verso ogni tipo di cosa, lascia un fatto in paese; poi cresce, e qualcosa torna.</summary>
        [Test]
        public void WhatTheyDo_GrowsInTown()
        {
            var seen = new Dictionary<(string, char, int), int>();
            int won = 0, lost = 0, calm = 0, power = 0;
            for (var seed = 1; seed <= 260; seed++)
            {
                var s = Night(seed);
                var asleep = Sleepers.Asleep(s, Home);
                var k = Sleepers.Enter(s, Home, asleep[seed % asleep.Count].Id);
                var a = Sleepers.Acts[seed % Sleepers.Acts.Count];
                var b = Sleepers.Names(s, k).Where(a.Fits).OrderBy(n => (n.Heart + 2) * 3 + n.Kind % 3).First();
                (k.act, k.toward, k.how, k.when, k.trust, k.price) = (a.Id, b.Id, "di nascosto", "stanotte", 20, seed % 2 == 0);
                Sleepers.Speak(s, k, "stanotte, di nascosto");
                Assert.That(k.ready, Is.True, a.Id + " " + b.Text);
                Assert.That(Sleepers.Send(s, k), Is.True);
                Assert.That(Sleepers.Asleep(s, Home).First(x => x.Id == k.who).Can, Is.False);
                var plot = s.plots.Single();
                Clean(plot.title);
                var before = Residents.Find(s, Home).town.deeds.Count;
                var had = s.power;
                for (var d = 0; d < 45 && !plot.over; d++) Tomorrow(s);
                Assert.That(plot.over && plot.begun, Is.True);
                foreach (var note in s.notes) Clean(note);
                foreach (var line in Sleepers.Report(s, Home)) Clean(line);
                foreach (var deed in Residents.Find(s, Home).town.deeds.Skip(before).Where(d => d.text.Length > 0)) Clean(deed.text);
                Assert.That(s.power, Is.GreaterThanOrEqualTo(had - 1), "perdere costa poco");
                power += s.power - had;
                if (plot.result > 0) won++; else if (plot.result < 0) lost++; else calm++;
                var key = (a.Id, b.Kind, Math.Sign(plot.result));
                seen[key] = seen.TryGetValue(key, out var n1) ? n1 + 1 : 1;
                if (seed <= 33) TestContext.WriteLine(string.Join("\n   ", s.notes));
            }
            TestContext.WriteLine($"presi {won}, storti {lost}, spenti {calm}; Potere medio {power / 260f:0.0}");
            foreach (var g in seen.GroupBy(x => x.Key.Item1)) TestContext.WriteLine($"{g.Key}: {string.Join(" ", g.OrderBy(x => x.Key).Select(x => $"{x.Key.Item2}{x.Key.Item3}={x.Value}"))}");
            Assert.That(won, Is.GreaterThan(lost));
            Assert.That(seen.Keys.Select(x => x.Item1).Distinct().Count(), Is.EqualTo(Sleepers.Acts.Count));
        }

        [Test]
        public void OnlyOneANight_AndNotTooMany()
        {
            var s = Night(8);
            var sent = 0;
            for (var night = 0; night < 5; night++)
            {
                foreach (var x in Sleepers.Asleep(s, Home).Where(x => x.Can).Take(2).ToList())
                {
                    var k = Sleepers.Enter(s, Home, x.Id);
                    var b = Sleepers.Names(s, k).First(n => n.Kind == Bubble.Person);
                    k.trust = 20;
                    Sleepers.Speak(s, k, $"parla con {b.Text} tra qualche giorno con le buone");
                    if (Sleepers.Send(s, k)) sent++;
                    else Clean(Sleepers.WhyNot(s, k));
                }
                Assert.That(s.plots.Count(p => p.day == Sleepers.NightOf(s)), Is.LessThanOrEqualTo(1));
                Assert.That(s.plots.Count(p => !p.over), Is.LessThanOrEqualTo(Sleepers.Hands));
                Tomorrow(s);
            }
            Assert.That(sent, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void ThePlans_OfTheDreams_DoNotCloseFoscosNight()
        {
            var s = Night(2);
            s.plots.Add(new Plot { town = Home, dreamt = true, day = s.day, due = s.day + 9, begun = true });
            var copy = Night(2);
            Assert.That(Errands.Night(s).Count, Is.EqualTo(Errands.Night(copy).Count));
        }
    }
}
