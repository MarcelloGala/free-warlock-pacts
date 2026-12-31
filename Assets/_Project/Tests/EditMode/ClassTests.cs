using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using NUnit.Framework;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Le otto classi dei compagni: cosa sanno a ogni livello, cosa fanno le loro azioni e magie, e che le usino da soli.</summary>
    public class ClassTests
    {
        private static Fighter Put(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }

        private static PactedState Pact(int level) => new PactedState { who = Candidates.Isotta, level = level };

        private static Fighter Mate(string who, int level) => Bands.Fighter(Pact(level), who);

        /// <summary>Uno della classe chiesta, che sa solo queste magie.</summary>
        private static Fighter Of(string cls, int level, params Act[] knows)
        {
            var f = Classes.TrainAs(Bestiary.Ottavia(), cls, level, null);
            f.id = "prova";
            if (knows.Length == 0) return f;
            f.spells = knows.Select(a => a.ToString()).ToList();
            f.charges = 4;
            return f;
        }

        private static Fighter Dummy(string id, float x, float d, int hp = 60)
        {
            var f = Put(Bestiary.Bandit(id, id, hp), x, d);
            f.toHit = -20;
            return f;
        }

        /// <summary>Tocca a chi comincia, su una strada vuota.</summary>
        private static Fight Begin(int seed, Fighter first, params Fighter[] others)
        {
            var f = Fight.Start(Arena.Road, new SavedDice(seed), others.Prepend(first), first.id);
            f.NextTurn();
            Assert.AreEqual(first.id, f.Current.id);
            return f;
        }

        [Test]
        public void ChargesAndKnownSpells_FollowTheTable()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 3, 4 }, Enumerable.Range(1, 5).Select(l => Classes.Charges(Classes.Wizard, l)));
            CollectionAssert.AreEqual(new[] { 1, 1, 2, 2, 3 }, Enumerable.Range(1, 5).Select(l => Classes.Charges(Classes.Paladin, l)));
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, Enumerable.Range(1, 5).Select(l => Classes.Charges(Classes.Barbarian, l)));
            foreach (var c in Classes.All)
                for (var level = 1; level <= 5; level++)
                {
                    var f = Of(c.Id, level);
                    var known = f.spells.Select(s => Classes.SpellOf((Act)Enum.Parse(typeof(Act), s))).ToList();
                    Assert.AreEqual(Classes.Known(c.Id, level), known.Count(s => !s.Cantrip), $"{c.Name} {level}");
                    Assert.IsTrue(known.All(s => s.Level <= level), $"{c.Name} {level}");
                    Assert.AreEqual(level == 5 && c.Fighter ? 1 : 0, f.extraBlows, $"{c.Name} {level}");
                    Assert.IsNotEmpty(Classes.About(f), c.Name);
                }
        }

        [Test]
        public void EveryClass_HasSomeoneInTheGuildOrInTheParty()
        {
            var there = Guild.All.Select(m => m.Id).Append(Cast.Ottavia).Append(Cast.Nello).Select(Classes.Of).ToList();
            foreach (var c in Classes.All) Assert.Contains(c.Id, there);
            Assert.IsFalse(there.Contains(""), "qualcuno è rimasto senza classe");
        }

        [Test]
        public void EverySpell_DoesSomething_OnEveryone()
        {
            foreach (var s in Classes.All.SelectMany(c => c.Cantrips.Concat(c.Spells).Select(s => (c, s))))
            {
                // Queste non si lanciano da sole: scattano, o servono fuori dallo scontro.
                if (new[] { Act.Scudo, Act.Controincantesimo, Act.ColpoIntrappolante, Act.Bacche, Act.SenzaTracce, Act.SalvareMorenti, Act.Guida, Act.Rinascita }.Contains(s.s.Act)) continue;
                var acted = false;
                for (var seed = 1; seed <= 12; seed++)
                {
                    var a = Put(Of(s.c.Id, 5, s.s.Act), 0, 1.2f);
                    var friend = Put(Bestiary.Nello(), -1, 1.2f);
                    friend.hp = 4;
                    var f = Begin(seed, a, friend, Dummy("uno", 1.1f, 1.2f), Dummy("due", 1.8f, 1.9f), Dummy("tre", 7, 1));
                    var ground = new[] { Act.NubeNebbia, Act.CrescitaSpine, Act.Unto, Act.PallaFuoco, Act.Frantumare, Act.ManiBrucianti, Act.Luminescenza, Act.Sonno, Act.TramaIpnotica }.Contains(s.s.Act);
                    var kind = new[] { Act.CuraFerite, Act.ParolaGuaritrice, Act.ScudoFede, Act.Eroismo, Act.Santuario }.Contains(s.s.Act);
                    var events = f.Do(() =>
                    {
                        if (ground) f.CastClassAt(a, s.s.Act, new Spot(1.4f, 1.5f));
                        else f.CastClass(a, kind ? friend : f.Find("uno"), s.s.Act);
                    });
                    Assert.IsNotEmpty(events, s.s.Name);
                    Assert.IsTrue(events.All(e => e.Text == null || !e.Text.Contains("{")), s.s.Name);
                    Assert.AreEqual(s.s.Cantrip ? 4 : 3, a.charges, s.s.Name);
                    acted |= events.Any(e => e.Kind == FightEventKind.Danno || e.Kind == FightEventKind.Cura || e.Kind == FightEventKind.Stato || e.Kind == FightEventKind.Cammina) || f.S.zones.Count > 0;
                    // E lo scontro va avanti fino in fondo.
                    for (var i = 0; i < 400 && !f.S.over; i++)
                    {
                        f.NextTurn();
                        if (!f.S.over) f.AutoTurn();
                    }
                    Assert.IsTrue(f.S.over, s.s.Name);
                }
                Assert.IsTrue(acted, s.s.Name);
            }
        }

        [Test]
        public void Rage_HalvesWeaponBlows()
        {
            int Worst(bool raging)
            {
                var worst = 0;
                for (var seed = 1; seed <= 60; seed++)
                {
                    var a = Put(Of(Classes.Barbarian, 1), 0, 1);
                    a.armor = 1;
                    a.hp = a.maxHp = 200;
                    if (raging) a.once.Add(nameof(Act.Ira));
                    var b = Dummy("orco", 1, 1);
                    (b.toHit, b.damageBonus) = (20, 10);
                    var f = Begin(seed, b, a);
                    f.Use(Act.Lama, a.id);
                    worst = Math.Max(worst, 200 - a.hp);
                }
                return worst;
            }
            Assert.AreEqual(16, Worst(false));
            Assert.AreEqual(8, Worst(true));
        }

        [Test]
        public void Sneak_NeedsAFriendBeside()
        {
            int Most(bool friend)
            {
                var most = 0;
                for (var seed = 1; seed <= 80; seed++)
                {
                    var a = Put(Of(Classes.Rogue, 1), 0, 1);
                    a.toHit = 30;
                    var b = Dummy("orco", 1, 1);
                    var f = Begin(seed, a, b, Put(Bestiary.Nello(), friend ? 2 : -8, 1));
                    var hit = f.Use(Act.Lama, b.id).First(e => e.Kind == FightEventKind.Colpo);
                    if (hit.Text.Contains("in pieno")) continue;
                    most = Math.Max(most, 60 - b.hp);
                }
                return most;
            }
            Assert.AreEqual(11, Most(false), "1d8+3");
            Assert.Greater(Most(true), 11);
        }

        [Test]
        public void Shield_StopsTheBlowThatTriggeredIt()
        {
            var stopped = 0;
            for (var seed = 1; seed <= 200; seed++)
            {
                var a = Put(Of(Classes.Wizard, 1, Act.Scudo), 0, 1);
                var b = Dummy("orco", 1, 1);
                b.toHit = 5;
                var f = Begin(seed, b, a);
                var hp = a.hp;
                var events = f.Use(Act.Lama, a.id);
                if (!events.Any(e => e.Act == Act.Scudo && e.Kind == FightEventKind.Magia)) continue;
                stopped++;
                Assert.AreEqual(hp, a.hp);
                Assert.AreEqual(3, a.charges);
                Assert.IsFalse(a.reaction);
            }
            Assert.That(stopped, Is.InRange(25, 80), "un quarto dei tiri, più o meno");
        }

        [Test]
        public void Fireball_BurnsFriendsToo_ButTheyDoNotThrowItOnThem()
        {
            var a = Put(Of(Classes.Wizard, 5, Act.PallaFuoco), -6, 1);
            var friend = Put(Bestiary.Nello(), 1, 1);
            var f = Begin(3, a, friend, Dummy("uno", 1.8f, 1));
            var hp = friend.hp;
            f.Do(() => f.CastClassAt(a, Act.PallaFuoco, new Spot(1.4f, 1)));
            Assert.Less(friend.hp, hp);

            for (var seed = 1; seed <= 150; seed++)
            {
                var mage = Put(Mate("ermete", 5), -6, 1);
                var nello = Put(Bestiary.Nello(), 1, 1);
                nello.toHit = 5;
                var g = Begin(seed, mage, nello, Dummy("uno", 1.8f, 1), Dummy("due", 2.4f, 1.6f));
                g.AutoTurn();
                Assert.AreEqual(nello.maxHp, nello.hp, $"seme {seed}");
            }
        }

        [Test]
        public void Sanctuary_KeepsEnemiesAway_UntilTheyStrike()
        {
            var a = Put(Of(Classes.Cleric, 1, Act.Santuario), 0, 1);
            var b = Dummy("orco", 1, 1);
            var f = Begin(1, a, b);
            f.Do(() => f.CastClass(a, a, Act.Santuario));
            Assert.IsTrue(a.Overlooked);
            f.Use(Act.Lama, b.id);
            Assert.IsFalse(a.Overlooked);
        }

        [Test]
        public void SpentForTheDay_ComesBackOnlySleeping()
        {
            var p = Pact(3);
            var f = Bands.Fighter(p, "zanna");
            Assert.AreEqual(3, f.Left(Act.Ira));
            f.uses.Find(u => u.what == nameof(Act.Ira)).count = 1;
            Classes.Keep(Bands.KitOf(p, "zanna"), f);
            Assert.AreEqual(1, Bands.Fighter(p, "zanna").Left(Act.Ira));
        }

        [Test]
        public void Rest_GivesThemBackTheirStrength()
        {
            var s = PhaseOneState.New(5);
            s.level = 3;
            var o = s.Ottavia();
            Assert.AreEqual(Classes.Fighter, o.cls);
            Assert.AreEqual(Classes.Cleric, s.Nello().cls);
            o.uses[0].count = 0;
            Classes.Keep(s.KitOf(o.id), o);
            Assert.AreEqual(0, s.Ottavia().Left(Act.RecuperareEnergie));
            Rest.Short(s);
            Assert.AreEqual(0, s.Ottavia().Left(Act.RecuperareEnergie), "un riposo breve non basta");
            Rest.Mend(s);
            Assert.AreEqual(2, s.Ottavia().Left(Act.RecuperareEnergie));
        }

        [Test]
        public void OnTheirOwn_TheyUseWhatTheyKnow()
        {
            var expected = new Dictionary<string, Act[]>
            {
                ["zanna"] = new[] { Act.Ira }, ["silvano"] = new[] { Act.MarchioCacciatore, Act.SenzaTracce, Act.ColpoIntrappolante }, ["costanza"] = new[] { Act.Punizione, Act.ImposizioneMani },
                ["teofilo"] = new[] { Act.DardoTracciante, Act.FiammaSacra, Act.CuraFerite, Act.BloccaPersone }, ["ardesia"] = new[] { Act.ArmaSpirituale, Act.GuardianiSpirituali, Act.ParolaGuaritrice, Act.ScacciareNonMorti },
                ["ermete"] = new[] { Act.PallaFuoco, Act.RaggioRovente, Act.DardoFuoco }, ["fiorello"] = new[] { Act.Ispirazione, Act.ParoleTaglienti, Act.TramaIpnotica, Act.SussurriDissonanti, Act.BeffaCrudele }
            };
            foreach (var (who, acts) in expected.Select(e => (e.Key, e.Value)))
            {
                var used = new HashSet<Act>();
                for (var seed = 1; seed <= 60; seed++)
                {
                    var p = Pact(5);
                    var foes = seed % 2 == 0 ? new[] { Bestiary.Skeleton("a", "a", 45), Bestiary.Skeleton("b", "b", 45), Bestiary.Skeleton("c", "c", 45) } : new[] { Bestiary.Bandit("a", "a", 45), Bestiary.Guard("b", "b", 45), Bestiary.Archer("c", "c", 45) };
                    for (var i = 0; i < 3; i++)
                    {
                        Put(foes[i], 4 + i, 0.6f + i);
                        foes[i].toHit += 3;
                    }
                    var f = Fight.Start(Arena.Road, new SavedDice(seed), foes.Concat(new[] { Put(Bands.Warlock(p), -4, 1), Put(Bands.Fighter(p, who), -3, 2), Put(Bands.Fighter(p, "baldo"), -2, 1) }));
                    for (var i = 0; i < 400 && !f.S.over; i++)
                    {
                        var events = f.NextTurn();
                        if (!f.S.over) events.AddRange(f.AutoTurn());
                        foreach (var e in events.Where(e => e.Who == who && (e.Kind == FightEventKind.Magia || e.Kind == FightEventKind.Ragnatela))) used.Add(e.Act);
                    }
                }
                foreach (var act in acts) Assert.Contains(act, used.ToList(), who);
            }
        }

        [Test]
        public void AFight_CanBeSavedInTheMiddle()
        {
            // Quello che le classi aggiungono sta in campi semplici: niente proprietà, niente dizionari.
            foreach (var type in new[] { typeof(Fighter), typeof(Usage), typeof(Zone) })
                foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                {
                    var t = field.FieldType;
                    Assert.IsTrue(t.IsPrimitive || t == typeof(string) || t == typeof(List<string>) || t == typeof(List<Usage>), $"{type.Name}.{field.Name}");
                }
        }

        [Test]
        public void ARanger_ShortensTheRoad()
        {
            Assert.IsFalse(Classes.Guides(Classes.Ranger, 1));
            Assert.IsTrue(Classes.Guides(Classes.Ranger, 2));
            Assert.IsFalse(Classes.Guides(Classes.Wizard, 5));
        }
    }
}
