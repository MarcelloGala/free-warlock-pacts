using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>I conti della patrona, e la rivolta che ne nasce se non li paga. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class UpkeepState
    {
        /// <summary>L'ultimo giorno pagato, e quello che resta da pagare, in decimi di Potere.</summary>
        public int day, owed;
        /// <summary>Il giorno in cui è mancato il Potere (0 = è tutto pagato), e quanti soldati se ne sono andati da allora.</summary>
        public int since, left;
        /// <summary>Il paesino in rivolta (vuoto = nessuno), da che giorno, e quando si può riprovare a calmarlo.</summary>
        public string town = "";
        public int began, again;
        /// <summary>Il dado di chi ci sta parlando adesso: si tira prima, così la scena non cambia mentre la si legge.</summary>
        public int roll;
    }

    /// <summary>
    /// Il mantenimento. Ogni posto rende un po' più di quello che costa, e quello che rende è già al netto: a costare ogni giorno è l'esercito, e un esercito
    /// pieno va quasi in pari. È un rischio basso apposta: ci si arriva solo restando a zero con troppe bocche. Se per giorni non si paga, i soldati se ne vanno uno
    /// alla volta; se non basta, un paesino si ribella. I warlock possono calmarlo. Dopo un mese i ribelli chiamano gli eroi, e insieme attaccano il nido.
    /// I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Upkeep
    {
        /// <summary>Quanto costano al giorno un soldato e l'ariete, in decimi di Potere.</summary>
        public const int Soldier = 3, Ram = 10;
        /// <summary>Ogni quanti giorni senza paga se ne va un soldato, dopo quanti si ribella un paesino, e dopo quanti i ribelli attaccano il nido.</summary>
        public const int Desert = 3, Patience = 10, Storm = 30;
        /// <summary>Quanto costa ridare quello che si è preso, e dopo quanti giorni si può riprovare a parlare.</summary>
        public const int Gift = 2, Retry = 5;
        /// <summary>Quanto è difficile convincerli, e spaventarli (che poi in paese se ne parla).</summary>
        public const int Persuade = 14, Scare = 12, Talked = 2;
        /// <summary>Quanti ribelli e quanti eroi attaccano, e la vita dei ribelli.</summary>
        private const int Rebels = 3, Helped = 2, RebelHp = 22;

        /// <summary>Quanto costa l'esercito in un giorno, in decimi.</summary>
        public static int PerDay(PhaseOneState s) => s.army.Where(t => t.phase != Army.Egg).Sum(t => t.ram ? Ram : Soldier);
        /// <summary>Quanto rendono i nidi in un giorno, già al netto di quello che costano.</summary>
        public static int Yield(PhaseOneState s) => (s.Has(Conquest.Planted) ? Nest.PerDay(s) : 0) + s.villages.Count(v => v.taken && !Rising(s, v.id)) * Villages.PerDay + (s.siege.taken ? Siege.PerDay : 0) + Crowns.Yield(s);

        /// <summary>In questo paesino c'è una rivolta.</summary>
        public static bool Rising(PhaseOneState s, string id) => id.Length > 0 && s.upkeep.town == id;

        /// <summary>Paga i giorni passati, dopo che i nidi hanno reso.</summary>
        internal static void Pay(PhaseOneState s)
        {
            var u = s.upkeep;
            // Le partite di prima cominciano a pagare da oggi.
            if (u.day == 0) u.day = s.day;
            if (s.day <= u.day) return;
            u.owed += (s.day - u.day) * PerDay(s);
            u.day = s.day;
            var pays = Math.Min(s.power, u.owed / 10);
            s.power -= pays;
            u.owed -= pays * 10;
            if (u.owed < 10) (u.since, u.left) = (0, 0);
            else if (u.since == 0) u.since = s.day;
        }

        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            var u = s.upkeep;
            // Prima si incassa e si paga: nessuno se ne va per un debito che si poteva saldare.
            Nest.Collect(s);
            if (u.since > 0 && s.day - u.since >= Desert)
            {
                // Se ne va chi non è impegnato, uno alla volta.
                while (u.left < (s.day - u.since) / Desert)
                {
                    u.left++;
                    Leave(s, map, told);
                }
                if (s.day - u.since >= Patience && u.town.Length == 0) Rise(s, told);
            }
            if (u.town.Length == 0) return;
            if (!(Villages.Find(s, u.town) is { taken: true })) Calm(s);
            else if (s.day - u.began >= Storm && s.step != Steps.Rivolta) Attack(s, told);
        }

        private static void Leave(PhaseOneState s, WorldMap map, List<string> told)
        {
            if (!(s.army.Where(t => !t.ram && t.phase == Army.Ready).OrderBy(t => t.nest, StringComparer.Ordinal).FirstOrDefault() is { } one)) return;
            s.army.Remove(one);
            told.Add($"A {map.Get(one.nest).Name} un soldato se n’è andato. Non lo pagavi da giorni. Ha lasciato il cappello, piegato");
        }

        private static void Rise(PhaseOneState s, List<string> told)
        {
            var mine = s.villages.Where(v => v.taken).ToList();
            if (mine.Count == 0) return;
            var v1 = mine[s.dice.Range(0, mine.Count)];
            (s.upkeep.town, s.upkeep.began, s.upkeep.again) = (v1.id, s.day, 0);
            told.Add($"{v1.name} si è ribellato. Hanno chiuso il pozzo con delle assi, e ci si sono seduti sopra");
        }

        // ---------------------------------------------------------------- calmarla

        /// <summary>Perché adesso non si può mandare Fosco a calmarli; null se si può.</summary>
        public static string WhyNot(PhaseOneState s) =>
            s.upkeep.town.Length == 0 ? "È tutto tranquillo." : s.world.order == s.upkeep.town ? "Fosco ci sta andando." : s.world.order.Length > 0 || s.siege.phase.Length > 0 ? "C’è già un altro ordine." : s.day < s.upkeep.again ? $"Per ora non aprono. Tra {City.Span((s.upkeep.again - s.day) * 24)} forse sì." : null;

        /// <summary>Fosco va a calmare la rivolta. Falso se non si può.</summary>
        public static bool Order(PhaseOneState s)
        {
            if (WhyNot(s) != null) return false;
            s.world.order = s.upkeep.town;
            s.notes.Add($"Hai mandato Fosco a calmare {Villages.Find(s, s.upkeep.town).name}");
            return true;
        }

        /// <summary>Fosco è nel paesino in rivolta, e possono parlargli. Se è vero la scena comincia adesso (<see cref="Steps.Rivolta"/>).</summary>
        internal static bool Arrived(PhaseOneState s)
        {
            if (!Rising(s, s.world.at) || s.world.target.Length > 0 || s.day < s.upkeep.again) return false;
            s.upkeep.roll = s.dice.Die(20);
            return true;
        }

        /// <summary>Le scelte della scena, in ordine: dargli qualcosa, parlare, spaventarli.</summary>
        public const int Pays = 0, Talks = 1, Scares = 2;

        internal static (bool ok, string who) Try(PhaseOneState s, int pick)
        {
            if (pick == Pays) return (true, Cast.Fosco);
            var (who, bonus) = Checks.Best(s, pick == Scares ? Skill.Intimidire : Skill.Persuasione);
            return (s.upkeep.roll + bonus >= (pick == Scares ? Scare : Persuade), who);
        }

        /// <summary>La scena è finita.</summary>
        internal static void Settle(PhaseOneState s)
        {
            var u = s.upkeep;
            var v = Villages.Find(s, u.town);
            if (s.world.order == u.town) s.world.order = "";
            if (v == null) return;
            var pick = s.picks.Count > 0 ? s.picks[0] : Talks;
            if (pick == Scares && Residents.Find(s, v.id) is { } t) t.suspicion = Math.Min(Residents.Full, t.suspicion + Talked);
            if (Try(s, pick).ok)
            {
                s.notes.Add($"{v.name} si è calmato. Il pozzo è di nuovo aperto");
                Calm(s);
                return;
            }
            u.again = s.day + Retry;
            s.notes.Add($"{v.name} non si è calmato. Fosco è uscito dal paese più in fretta di come era entrato");
        }

        private static void Calm(PhaseOneState s)
        {
            var u = s.upkeep;
            (u.town, u.began, u.again) = ("", 0, 0);
            // Il debito vecchio non si paga più: si ricomincia da capo.
            (u.owed, u.since, u.left) = (0, 0, 0);
        }

        // ---------------------------------------------------------------- l'attacco al nido

        /// <summary>Un mese senza risposta: i ribelli e gli eroi vanno al pozzo. Il nido lo difendono i soldati che ci sono.</summary>
        private static void Attack(PhaseOneState s, List<string> told)
        {
            var v = Villages.Find(s, s.upkeep.town);
            var guards = s.army.Where(t => !t.ram && t.phase == Army.Ready).Take(SiegeFight.Front).ToList();
            var (won, fallen) = guards.Count == 0 ? (false, 0) : Clash(s, guards.Count);
            foreach (var t in guards.Take(fallen)) s.army.Remove(t);
            if (won)
            {
                told.Add($"A {v.name} i ribelli e due eroi sono scesi nel pozzo. Sono risaliti in meno, e il paese ha deciso che si stava bene anche prima");
                s.notes.Add($"I tuoi soldati hanno difeso il nido di {v.name}");
                Calm(s);
                return;
            }
            v.taken = v.paid = false;
            v.threads.Clear();
            Squatters.Open(s, v);
            foreach (var t in s.army.Where(t => t.nest == v.id && t.phase != Army.Column).ToList()) s.army.Remove(t);
            s.brood.scouts.RemoveAll(x => x.nest == v.id && x.route.Count == 0);
            foreach (var x in s.brood.scouts.Where(x => x.nest == v.id)) x.nest = WorldTrip.Home;
            told.Add($"A {v.name} i ribelli e due eroi hanno bruciato il nido. Il pozzo ha smesso di cantare, e i tuoi fili lì sono spezzati");
            s.notes.Add($"Hai perso {v.name}. Per riprenderlo bisogna ricominciare dai fili");
            Calm(s);
        }

        /// <summary>Lo scontro al pozzo, fino in fondo. Rende se il nido è salvo, e quanti soldati sono caduti.</summary>
        private static (bool won, int fallen) Clash(PhaseOneState s, int guards)
        {
            var arena = Arena.Village;
            var all = Enumerable.Range(1, guards).Select(SiegeFight.Trooper).ToList();
            for (var i = 0; i < all.Count; i++) all[i].MoveTo(new Spot(-5 + i % 4 * 1.3f, 3 - i / 4 * 1.6f));
            var foes = Enumerable.Range(0, Rebels).Select(i => Bestiary.Thug("ribelle" + (i + 1), "Ribelle", RebelHp, "p" + (i + 1))).Concat(Hunt.Volunteers(s, Helped)).ToList();
            for (var i = 0; i < foes.Count; i++) foes[i].MoveTo(new Spot(3 + i % 3 * 1.6f, 2.6f - i / 3 * 2));
            all.AddRange(foes);
            for (var i = 0; i < all.Count; i++) all[i].MoveTo(arena.Stand(all[i].At, all.Take(i).Select(f => f.At)));
            var fight = Fight.Start(arena, s.dice, all);
            fight.NextTurn();
            for (var i = 0; i < 600 && !fight.S.over; i++)
            {
                fight.AutoTurn();
                if (!fight.S.over) fight.NextTurn();
            }
            var won = fight.S.over ? fight.S.won : fight.Living.Count(f => f.mine) >= fight.Living.Count(f => !f.mine);
            return (won, fight.S.fighters.Count(f => f.mine && !f.Alive));
        }

        // ---------------------------------------------------------------- a parole

        private static string Tenths(int n) => n % 10 == 0 ? (n / 10).ToString() : $"{n / 10},{n % 10}";

        /// <summary>I conti di un giorno, per le notizie; null se non c'è un esercito da pagare.</summary>
        public static string Report(PhaseOneState s) => PerDay(s) == 0 && s.upkeep.since == 0 ? null
            : $"I nidi rendono {Yield(s)} di Potere al giorno, l’esercito ne costa {Tenths(PerDay(s))}." + (s.upkeep.since > 0 ? " Non lo stai pagando." : "");

        /// <summary>Com'è la rivolta, per la scheda del paesino.</summary>
        public static string Status(PhaseOneState s) => $"È in rivolta da {City.Span(Math.Max(1, s.day - s.upkeep.began) * 24)}. Il nido non rende niente.";

        /// <summary>Fosco davanti al pozzo chiuso.</summary>
        public static List<Line> Scene(PhaseOneState s)
        {
            const string F = Cast.Fosco, O = Cast.Ottavia, Tale = "";
            var v = Villages.Find(s, s.upkeep.town);
            if (v == null) return new List<Line> { new Line(Tale, "Il pozzo è aperto. Qualcuno si è calmato prima che arrivassero.") };
            var boss = VillageTales.Boss(v.tale);
            Line[] End(int pick, string says)
            {
                var (ok, who) = Try(s, pick);
                return new[] { new Line(who, says), new Line(boss, ok ? pick == Scares ? "Apriamo. Apriamo subito. Che piazza era? No, non dircelo." : "Va bene. Ma la prossima volta venite prima, e con del pane." : "No. E adesso fuori, che il pozzo è nostro e la pazienza pure.") };
            }
            return Dialogues.Chain(s, new[]
            {
                new Line(Tale, $"A {v.name} il pozzo è chiuso con delle assi. Sopra ci sono sedute sei persone, e una sta lavorando a maglia."), new Line(boss, "Da settimane sogniamo di pagare qualcuno. Ci svegliamo più poveri. Adesso basta."),
                new Line(O, "Hanno dei forconi. Puliti. È quando sono puliti che fanno sul serio."),
                new Line(F, "Sono arrabbiati con te, e guardano me. Cosa gli dico?",
                    new Choice { Text = "«Ridagli qualcosa, tesoro. Tanto torna.»", Kind = "Restituisci", Cost = Gift, Then = new[] { new Line(Tale, "Quella notte dormono tutti, e la mattina hanno in tasca una moneta in più."), new Line(boss, "Non so cosa sia cambiato. Però scendiamo, che le assi sono scomode.") } },
                    new Choice { Text = "«Parla tu. Sei quasi convincente.»", Kind = "Convinci", Then = End(Talks, "Il pozzo serve anche a voi. Ve lo dice uno che ha bevuto di peggio.") },
                    new Choice { Text = "«Raccontagli la piazza vuota che gli farò sognare.»", Kind = "Spaventa", Devotion = -1, Then = End(Scares, "Stanotte sognerete questa piazza. Senza di voi. È un sogno lungo.") },
                    new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = End(Talks, "Il pozzo serve anche a voi. Ve lo dice uno che ha bevuto di peggio.") })
            });
        }
    }
}
