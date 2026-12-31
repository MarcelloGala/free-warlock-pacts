using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>L'assedio di Altamura, e il regno che ne nasce. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class SiegeState
    {
        /// <summary>Dov'è l'esercito: uno dei nomi in <see cref="Siege"/>; vuoto = non è partito.</summary>
        public string phase = "";
        /// <summary>Da quando fa quello che fa, e fino a quando, in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public float since, until;
        /// <summary>L'ordine è già pagato: riprovarci non costa altro.</summary>
        public bool paid;
        /// <summary>Fosco ha ubbidito controvoglia.</summary>
        public bool forced;
        public int failed;
        /// <summary>Quanti soldati sono caduti nell'ultimo assalto alle mura.</summary>
        public int fallen;
        public bool taken;
        /// <summary>Il giorno in cui è stata presa, e l'ultimo in cui il suo nido ha reso.</summary>
        public int day, nestDay;
        /// <summary>Come si chiama il regno; vuoto finché il giocatore non lo decide.</summary>
        public string kingdom = "";
    }

    /// <summary>
    /// La conquista di Altamura. Servono i paesini, la fanteria, l'ariete (<see cref="Army"/>), almeno due warlock e un segreto sul re. L'ordine fa
    /// partire l'esercito, che è lentissimo; i gruppi dei warlock partono dopo, in tempo per esserci. L'ariete sfonda la porta, i soldati fanno paura, e
    /// Fosco li ferma davanti a tutti: nessuno sa che sono della stessa padrona. Poi resta il re, che dice la verità e non viene creduto.
    /// I numeri da ritoccare sono tutti qui e in <see cref="SiegeFight"/>.
    /// </summary>
    public static class Siege
    {
        /// <summary>L'esercito si raduna a Gormash, marcia, aspetta fuori dalle mura, o torna a casa.</summary>
        public const string Muster = "raduno", March = "marcia", Outside = "fuori", Back = "ritorno";
        private const string Town = Scouts.Altamura;

        /// <summary>Cosa serve per l'ordine: soldati pronti, paesini, segreti sul re, e warlock oltre a Fosco.</summary>
        public const int Soldiers = 4, Taken = 3, Secrets = 1, Others = 1;
        /// <summary>Quanto costa l'ordine rispetto a quello per un paesino: qui ubbidiscono in tanti.</summary>
        private const int Dearer = 2;
        /// <summary>L'esercito va tanto più piano di un gruppo: porta un ariete, e di giorno si nasconde.</summary>
        public const float Slower = 3;
        /// <summary>Con quante ore di anticipo sull'esercito devono arrivare i gruppi.</summary>
        private const float Early = 30;
        /// <summary>Quanto Potere torna quando la città è presa, e quanto rende il nido al giorno.</summary>
        public const int Reward = 10, PerDay = 3;

        /// <summary>I paesini sono presi, e di Altamura si comincia a parlare.</summary>
        public static bool Known(PhaseOneState s) => City.Open(s) && (s.siege.taken || Army.Open(s) || Told(s).Any());
        /// <summary>L'ordine è dato, e la città non è ancora presa.</summary>
        public static bool Ordered(PhaseOneState s) => s.siege.phase.Length > 0 && s.siege.phase != Back && !s.siege.taken;

        // ---------------------------------------------------------------- quello che si sa del re

        /// <summary>Un segreto della corte: come si dice, e cosa cambia nella sala del trono.</summary>
        public sealed class Secret
        {
            public string Fact, Text;
            public Help Help;
        }

        /// <summary>In che modo un segreto aiuta, nella sala del trono.</summary>
        public enum Help
        {
            /// <summary>Una guardia è da un'altra parte.</summary>
            Fewer,
            /// <summary>Le guardie colpiscono peggio, e reggono meno.</summary>
            Weak,
            /// <summary>Il re regge meno.</summary>
            Tired
        }

        /// <summary>I primi tre li sentono i ragni (<see cref="Scouts.KingFact"/>), gli altri li racconta chi ad Altamura deve un favore al gruppo.</summary>
        public static readonly Secret[] All =
        {
            new Secret { Fact = Scouts.KingFact(0), Help = Help.Weak, Text = "Il re fa servire undici piatti che non mangia nessuno. Li mangiano le guardie, di nascosto. Stasera li ha cucinati un amico." },
            new Secret { Fact = Scouts.KingFact(1), Help = Help.Fewer, Text = "Con la tassa sulle porte mezza città ha murato la sua. Una guardia è rimasta dentro casa, e non sa da dove uscire." },
            new Secret { Fact = Scouts.KingFact(2), Help = Help.Tired, Text = "Il re aveva un figlio. Fosco è alto uguale, dicono. Al re trema la mano." },
            new Secret { Fact = "voce-corte-0", Help = Help.Fewer, Text = "La guardia del re non prende la paga da tre mesi. Una ha deciso di aspettarla a casa." },
            new Secret { Fact = "voce-corte-1", Help = Help.Weak, Text = "Le spade buone le hanno vendute al teatro. Quelle rimaste sono di scena." },
            new Secret { Fact = "voce-corte-2", Help = Help.Tired, Text = "Il re non dorme: la notte gira per il palazzo e chiama un nome. Gli altri fanno finta che sia il suo cane." }
        };

        public static IEnumerable<Secret> Told(PhaseOneState s) => All.Where(x => s.Has(x.Fact));
        internal static int Helping(PhaseOneState s, Help help) => Told(s).Count(x => x.Help == help);

        /// <summary>Un lavoro fatto bene ad Altamura: chi l'ha chiesto racconta qualcosa della corte.</summary>
        internal static void Learn(PhaseOneState s, string town, int regard)
        {
            if (town != Town || regard < 0 || s.siege.taken) return;
            var next = All.Skip(3).FirstOrDefault(x => !s.Has(x.Fact));
            if (next == null) return;
            s.Remember(next.Fact);
            s.notes.Add("Ad Altamura qualcuno, per ringraziarli, ha parlato troppo. " + next.Text.TrimEnd('.'));
        }

        // ---------------------------------------------------------------- l'ordine

        public static int Price(PhaseOneState s) => s.siege.paid ? 0 : Relic.PriceNow(s) * Dearer;

        /// <summary>Quello che serve, una riga per cosa, e se c'è già.</summary>
        public static List<(string text, bool done)> Needs(PhaseOneState s)
        {
            int taken = s.villages.Count(v => v.taken), fit = Army.Fit(s), told = Told(s).Count(), others = Bands.Living(s).Count();
            return new List<(string, bool)>
            {
                ($"paesini presi, {taken} su {Taken}", taken >= Taken), ($"soldati pronti, {fit} su {Soldiers}", fit >= Soldiers), ("un ariete", Army.Ram(s)?.phase == Army.Ready),
                ("un altro warlock oltre a Fosco", others >= Others), ("almeno una voce sul re", told >= Secrets)
            };
        }

        /// <summary>Perché adesso non si può dare l'ordine; null se si può.</summary>
        public static string WhyNot(PhaseOneState s)
        {
            if (s.siege.taken) return "È già tua.";
            if (s.siege.phase == Back) return "L’esercito sta ancora tornando a casa.";
            if (s.siege.phase.Length > 0) return "L’ordine è dato.";
            var missing = Needs(s).Where(n => !n.done).Select(n => n.text).ToList();
            if (missing.Count > 0) return $"Manca: {string.Join("; ", missing)}.";
            var price = Price(s);
            return s.power < price ? City.Short(price - s.power) : null;
        }

        private static float Hours(WorldMap map, string from, string to) => from == to ? 0 : map.PathLength(map.Path(from, to)) / WorldTrip.UnitsPerHour;

        /// <summary>L'ordine è partito: i soldati si radunano a Gormash, e da lì marciano insieme. Falso se non si può.</summary>
        public static bool Order(PhaseOneState s, WorldMap map)
        {
            if (WhyNot(s) != null) return false;
            var g = s.siege;
            if (!g.paid)
            {
                g.forced = Relic.Unwillingly(s);
                s.power -= Price(s);
                g.paid = true;
                if (g.forced) Relic.Mark(s);
                // Anche l'altro warlock ubbidisce: se non vuole, a ricordarselo è lui.
                foreach (var p in Bands.Living(s).Where(p => p.devotion <= -2))
                {
                    p.devotion = Math.Max(-10, p.devotion - 1);
                    s.notes.Add($"{Cast.Name(p.who)} verrà ad Altamura controvoglia");
                }
            }
            var column = s.army.Where(t => t.phase == Army.Ready).ToList();
            foreach (var t in column) t.phase = Army.Column;
            (g.phase, g.since, g.fallen) = (Muster, Clock.Now(s), 0);
            g.until = g.since + column.Max(t => Hours(map, t.nest, WorldTrip.Home)) * Slower;
            s.notes.Add("Hai dato l’ordine di prendere Altamura" + (g.forced ? ". Fosco ha ubbidito controvoglia, e gli è rimasto un segno" : ""));
            return true;
        }

        // ---------------------------------------------------------------- la marcia

        /// <summary>Quante ore mancano perché l'esercito sia sotto le mura.</summary>
        public static float Left(PhaseOneState s, WorldMap map)
        {
            var g = s.siege;
            var left = Math.Max(0, g.until - Clock.Now(s));
            return g.phase == Muster ? left + Hours(map, WorldTrip.Home, Town) * Slower : g.phase == March ? left : 0;
        }

        /// <summary>Chi parte adesso da qui arriva in tempo, e non troppo presto: è ora di chiamarlo.</summary>
        internal static bool Calls(PhaseOneState s, WorldMap map, string from, float early = Early) => Ordered(s) && Left(s, map) <= Hours(map, from, Town) + early;

        /// <summary>Un altro warlock deve partire, o restare, per l'assedio. Decide solo la mattina, e magari è in viaggio: si muove con qualche giorno in più.</summary>
        internal static bool Wants(PhaseOneState s, PactedState p, WorldMap map) => Calls(s, map, p.city, Early + 72);

        /// <summary>Sono tutti sotto le mura, o dentro: si può cominciare. Chi intanto è morto non lo si aspetta.</summary>
        public static bool Gathered(PhaseOneState s) => s.siege.phase == Outside && Bands.Living(s).All(p => p.band.phase == Bands.Siege);

        /// <summary>L'esercito all'ora di adesso; e quando è ora, l'ordine per il gruppo di Fosco.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            var g = s.siege;
            var now = Clock.Now(s);
            if (g.phase == Muster && now >= g.until)
            {
                (g.phase, g.since) = (March, g.until);
                g.until = g.since + Hours(map, WorldTrip.Home, Town) * Slower;
                told.Add($"L’esercito è partito da Gormash per Altamura. Il paese ha salutato una carovana molto lunga, che nessuno aveva visto arrivare. Ci vorranno {City.Span(g.until - now)}");
            }
            if (g.phase == March && now >= g.until)
            {
                (g.phase, g.since) = (Outside, g.until);
                told.Add("L’esercito è nei boschi sotto Altamura. Dalle mura vedono degli alberi in più, e lo segnano sul registro");
            }
            if (g.phase == Back && now >= g.until)
            {
                g.phase = "";
                foreach (var t in s.army.Where(t => t.phase == Army.Column)) t.phase = Army.Ready;
                told.Add("L’esercito è tornato nei suoi nidi. Mancano dei posti a tavola, e nessuno li conta ad alta voce");
            }
            // Un ordine alla volta: se stanno prendendo un paesino, prima finiscono.
            var w = s.world;
            // Chi è in cammino può voltarsi solo al prossimo luogo: si conta dal più lontano dei due.
            if (s.InWorld && w.order.Length == 0 && (Calls(s, map, w.at) || w.target.Length > 0 && Calls(s, map, w.target)))
            {
                s.world.order = Town;
                if (s.world.at != Town) told.Add("È ora: anche il gruppo di Fosco va ad Altamura");
            }
        }

        /// <summary>In che punto della mappa è l'esercito, e l'ultimo luogo superato di <see cref="Route"/>.</summary>
        public static (float x, float y, int stop) Position(PhaseOneState s, WorldMap map)
        {
            var g = s.siege;
            var way = Route(s, map);
            var gone = Math.Max(0, Clock.Now(s) - g.since) / Slower * WorldTrip.UnitsPerHour;
            return WorldTrip.Along(map, way, g.phase == Muster ? 0 : g.phase == Outside ? map.PathLength(way) : Math.Min(gone, map.PathLength(way)));
        }

        /// <summary>La strada dell'esercito, come la fa.</summary>
        public static List<string> Route(PhaseOneState s, WorldMap map)
        {
            if (_way.map != map) _way = (map, map.Path(WorldTrip.Home, Town));
            return s.siege.phase == Back ? Enumerable.Reverse(_way.path).ToList() : _way.path;
        }

        private static (WorldMap map, List<string> path) _way;

        /// <summary>È fermo: si raduna, o aspetta.</summary>
        public static bool Still(PhaseOneState s) => s.siege.phase == Muster || s.siege.phase == Outside;

        /// <summary>Cosa fa l'esercito, in una frase.</summary>
        public static string Doing(PhaseOneState s, WorldMap map)
        {
            var count = s.army.Count(t => t.phase == Army.Column && !t.ram);
            var who = $"{(count == 1 ? "Un soldato" : count + " soldati")}{(s.army.Any(t => t.ram && t.phase == Army.Column) ? " e l’ariete" : "")}";
            return s.siege.phase switch
            {
                Muster => $"{who} si radunano a Gormash. Partono tra {City.Span(s.siege.until - Clock.Now(s))}.",
                March => $"{who} vanno ad Altamura, piano. Arrivano tra {City.Span(Left(s, map))}.",
                Outside => $"{who} aspettano nel bosco sotto le mura.",
                Back => $"{who} tornano a casa. Arrivano tra {City.Span(s.siege.until - Clock.Now(s))}.",
                _ => "È tutto nei nidi."
            };
        }

        // ---------------------------------------------------------------- com'è andata

        /// <summary>Le scelte: quando Fosco esce allo scoperto, cosa fa dei soldati davanti a tutti, e cosa lascia dire al re.</summary>
        public const string Soon = "altamura-subito", Late = "altamura-tardi", Struck = "altamura-colpiti", Spared = "altamura-mandati-via", KingSilenced = "altamura-re-zitto", KingHeard = "altamura-re-ascoltato";
        internal static IEnumerable<string> Passed => Passing.Append(Counted).Append(KingSilenced).Append(KingHeard).Append(SiegeTales.Fell);
        private static readonly string[] Passing = { Soon, Late, Struck, Spared };

        public const float StartHour = 6;

        /// <summary>L'alba dell'assedio: hanno dormito tutti, quindi sono tutti interi.</summary>
        public static void Dawn(PhaseOneState s)
        {
            Clock.Until(s, StartHour);
            Rest.Mend(s);
            foreach (var p in Bands.Living(s).Where(p => p.band.phase == Bands.Siege)) Bands.Mend(p);
        }

        /// <summary>Quanti soldati si lascia abbattere Fosco per essere creduto, e quanto Potere in più ne viene.</summary>
        public const int Sacrifice = 2, Believed = 5;

        /// <summary>Le mura sono cadute, o no: chi è morto lì resta morto.</summary>
        internal static void CloseGate(PhaseOneState s, FightState fight, bool won)
        {
            var soldiers = s.army.Where(t => t.phase == Army.Column && !t.ram).ToList();
            var dead = fight.fighters.Count(f => f.mine && !f.Alive && f.kind == SiegeFight.Soldier);
            foreach (var t in soldiers.Take(dead)) s.army.Remove(t);
            if (fight.fighters.Any(f => f.kind == SiegeFight.Ram && !f.Alive)) s.army.RemoveAll(t => t.ram);
            s.siege.fallen = dead;
            if (!won) Fail(s, "L’esercito si è fermato davanti alle mura di Altamura");
        }

        /// <summary>Fosco ha scelto cosa fare dei soldati nella piazza: quelli che lascia cadere non tornano.</summary>
        internal static void Settle(PhaseOneState s)
        {
            if (!s.Has(Struck) || s.Has(Counted)) return;
            s.Remember(Counted);
            var gone = s.army.Where(t => t.phase == Army.Column && !t.ram).Take(Sacrifice).ToList();
            foreach (var t in gone) s.army.Remove(t);
            s.siege.fallen += gone.Count;
        }

        private const string Counted = "altamura-contati";

        /// <summary>Lo scontro nella sala del trono è finito: gli altri warlock ne portano i segni.</summary>
        internal static void CloseThrone(PhaseOneState s, FightState fight, bool won)
        {
            foreach (var p in Bands.Living(s)) Bands.Back(p, fight);
            if (won) return;
            // Fosco si rifà lontano da lì, e deve tornare; se la patrona l'ha tirato fuori, sono già insieme.
            if (!s.spared) s.day += 2;
            Fail(s, "Il re di Altamura ha vinto, e non ha capito contro chi");
        }

        /// <summary>È andata male: l'esercito torna a casa, l'ordine cade ma resta pagato, e quello che si sa resta.</summary>
        private static void Fail(PhaseOneState s, string note)
        {
            var g = s.siege;
            g.failed++;
            s.world.order = "";
            s.world.jobs = 0;
            s.facts.RemoveAll(f => Passing.Contains(f) || f == Counted);
            var column = s.army.Any(t => t.phase == Army.Column);
            (g.phase, g.since) = (column ? Back : "", Clock.Now(s));
            g.until = g.since + Return;
            s.notes.Add(note);
        }

        /// <summary>Quante ore ci mette l'esercito a tornare nei nidi dopo una sconfitta.</summary>
        private const float Return = 120;

        /// <summary>Quanto Potere torna adesso che è presa.</summary>
        public static int Gain(PhaseOneState s) => Reward + (s.Has(Struck) ? Believed : 0);

        /// <summary>Altamura è della patrona, e i soldati rimasti diventano il suo esercito, alla luce del sole. Rende quanto Potere è tornato.</summary>
        public static int Take(PhaseOneState s)
        {
            var g = s.siege;
            if (g.taken) return 0;
            var gain = Gain(s);
            s.power += gain;
            (g.taken, g.phase, g.day, g.nestDay) = (true, "", s.day, s.day);
            s.world.order = "";
            foreach (var t in s.army.Where(t => t.phase == Army.Column)) (t.phase, t.nest) = (Army.Ready, Town);
            s.facts.RemoveAll(f => Passing.Contains(f) || f == Counted);
            s.notes.Add("Altamura ha un erede. Il re è in prigione, e dice a tutti la verità");
            return gain;
        }

        /// <summary>Il nido di Altamura rende come gli altri, ogni giorno.</summary>
        internal static void Collect(PhaseOneState s)
        {
            var g = s.siege;
            if (!g.taken || g.nestDay >= s.day) return;
            s.power += (s.day - g.nestDay) * PerDay;
            g.nestDay = s.day;
        }

        // ---------------------------------------------------------------- il regno

        /// <summary>Quanto può essere lungo il nome, e qualche idea per chi non ne ha.</summary>
        public const int NameLength = 24;
        public static readonly string[] Ideas = { "Regno del Filo", "Regno di Seta", "Nuova Altamura" };

        /// <summary>Il giocatore dà un nome al regno, o lo cambia. Falso se non è un nome.</summary>
        public static bool Name(PhaseOneState s, string name)
        {
            name = string.Join(" ", (name ?? "").Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)).Replace("<", "").Replace(">", "").Trim();
            if (!s.siege.taken || name.Length == 0) return false;
            s.siege.kingdom = name.Length > NameLength ? name.Substring(0, NameLength).Trim() : name;
            s.notes.Add($"Il regno si chiama {s.siege.kingdom}");
            return true;
        }

        /// <summary>Come si chiama il regno, anche finché un nome non ce l'ha.</summary>
        public static string Kingdom(PhaseOneState s) => s.siege.kingdom.Length > 0 ? s.siege.kingdom : "Un regno senza nome";

        /// <summary>I luoghi del regno: Altamura, Gormash, i paesini e le altre grandi città.</summary>
        public static int Places(PhaseOneState s) => 2 + s.villages.Count(v => v.taken) + s.crowns.Count(c => c.taken);

        // ---------------------------------------------------------------- a parole

        /// <summary>Come va con Altamura, per la sua scheda sulla mappa e per il diario.</summary>
        public static List<string> Report(PhaseOneState s, WorldMap map = null)
        {
            var l = new List<string>();
            var g = s.siege;
            if (g.taken)
            {
                int small = s.villages.Count(v => v.taken), big = Crowns.Held(s) - 1;
                l.Add($"{Kingdom(s)}: Altamura, Gormash{(big > 0 ? "," : " e")} {(small == 1 ? "un paesino" : small + " paesini")}{(big == 0 ? "" : big == 1 ? " e un’altra grande città" : $" e altre {big} grandi città")}.");
                l.Add($"Grandi città: {Crowns.Held(s)} su {Ages.Cities}. A {Ages.Cities} hai vinto.");
                l.Add($"L’erede è Fosco. Governa un reggente, che non si ricorda chi l’ha scelto. Il nido sotto al trono rende {PerDay} di Potere al giorno.");
                l.Add($"Il re è in prigione. {(s.Has(KingSilenced) ? "Fosco non ci va mai: gli hai detto che è un vecchio confuso." : "Fosco gli porta la cena, e ascolta. Tu ascolti lui.")}");
                l.Add($"Esercito del regno, qui: {Army.Report(s, Town)}");
                return l;
            }
            l.Add("Una capitale di umani, con le mura alte e un re che non dorme.");
            l.AddRange(Told(s).Select(x => x.Text));
            if (g.phase.Length > 0 && map != null) l.Add("L’esercito: " + Doing(s, map));
            else if (g.phase.Length == 0) l.Add("Per prenderla: " + string.Join("; ", Needs(s).Select(n => (n.done ? "✓ " : "") + n.text)) + ".");
            if (g.paid && g.phase.Length == 0) l.Add("L’ordine lo hai già pagato: ridarlo non costa niente.");
            return l;
        }
    }

    /// <summary>I due scontri di Altamura: l'esercito alle mura, che si guarda e basta, e la sala del trono, con tutti i warlock.</summary>
    public static class SiegeFight
    {
        public const string Soldier = "soldato", Ram = "ariete", Captain = "capitana", Guard = "guardia-altamura", Archer = "arciera-altamura";

        /// <summary>Quanti soldati si battono alle mura: gli altri stanno dietro, e tengono il posto.</summary>
        public const int Front = 8;
        /// <summary>La vita di ognuno.</summary>
        private const int SoldierHp = 26, RamHp = 135, WallHp = 36, HallHp = 48, KingHp = 122;

        public static readonly Spot RamAt = new Spot(-0.2f, 1.2f), KingAt = new Spot(0, -2.2f);
        private static readonly Spot[] SoldiersAt = { new Spot(-2, 2), new Spot(1.8f, 2.1f), new Spot(-3.6f, 1.2f), new Spot(3.4f, 1.4f), new Spot(-1, 3.4f), new Spot(1, 3.5f), new Spot(-2.8f, 3.6f), new Spot(2.8f, 3.6f) };
        private static readonly Spot[] WallAt = { new Spot(0, -2.2f), new Spot(-1.8f, -2), new Spot(1.8f, -2), new Spot(6.4f, -3), new Spot(-6.4f, -3) };
        private static readonly Spot[] PartyAt = { new Spot(-0.8f, 2.4f), new Spot(-2.2f, 1.6f), new Spot(-2, 3.2f) };
        private static readonly Spot[] BandAt = { new Spot(1.2f, 2.6f), new Spot(2.6f, 1.6f), new Spot(2.8f, 3.2f) };
        private static readonly Spot[] HallAt = { new Spot(-1.8f, -0.6f), new Spot(1.8f, -0.6f), new Spot(-3.6f, -1.6f), new Spot(3.6f, -1.6f), new Spot(0.2f, 0.2f) };

        public static Arena ArenaOf(string step) => step == Steps.Mura || step == Steps.ScontroMura ? Arena.Walls : Arena.Throne;

        // ---------------------------------------------------------------- le mura

        public static List<Fighter> Column(PhaseOneState s)
        {
            var count = Math.Min(Front, s.army.Count(t => t.phase == Army.Column && !t.ram));
            var all = new List<Fighter>();
            if (s.army.Any(t => t.ram && t.phase == Army.Column))
                all.Add(PhaseOneState.Put(new Fighter
                {
                    id = Ram, kind = Ram, name = "Ariete", mine = true, hp = RamHp, maxHp = RamHp, armor = 14, speed = 5, toHit = 7, damageDie = 12, damageBonus = 6, weapon = "la fronte", initiative = -2, weight = 6, will = 2, beast = true
                }, RamAt));
            for (var i = 0; i < count; i++)
                all.Add(PhaseOneState.Put(Trooper(i + 1), SoldiersAt[i]));
            return all;
        }

        /// <summary>Un soldato della covata, dal numero che porta.</summary>
        internal static Fighter Trooper(int number) => new Fighter
        {
            id = Soldier + number, kind = Soldier, name = "Soldato", mine = true, hp = SoldierHp, maxHp = SoldierHp, armor = 13, speed = 6, toHit = 5, damageDie = 6, damageBonus = 2, weapon = "la lancia", initiative = 1, weight = 1, beast = true
        };

        private static Fighter Human(string id, string name, int hp, string kind)
        {
            var f = Bestiary.Guard(id, name, hp, kind);
            f.weapon = "la spada";
            return f;
        }

        private static Fighter Bow(string id, string name, int hp)
        {
            var f = Bestiary.Archer(id, name, hp);
            f.kind = Archer;
            return f;
        }

        public static List<Fighter> OnTheWalls(PhaseOneState s)
        {
            var all = new List<Fighter>
            {
                Human("mura1", "Capitana delle mura", WallHp + 14, Captain), Human("mura2", "Guardia che voleva il turno di giorno", WallHp, Guard), Human("mura3", "Guardia al primo giorno", WallHp - 6, Guard),
                Bow("mura4", "Arciera sul terrapieno", WallHp - 12), Bow("mura5", "Arciera che conta gli alberi", WallHp - 12)
            };
            for (var i = 0; i < all.Count; i++) PhaseOneState.Put(all[i], WallAt[i]);
            return all;
        }

        // ---------------------------------------------------------------- la sala del trono

        /// <summary>Il gruppo di Fosco e quelli degli altri warlock, fianco a fianco.</summary>
        public static List<Fighter> Party(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), PartyAt[0]), PhaseOneState.Put(s.Ottavia(), PartyAt[1]) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), PartyAt[2]));
            var i = 0;
            foreach (var p in Bands.Living(s).Where(p => p.band.phase == Bands.Siege))
            foreach (var f in Bands.Party(p))
            {
                if (i >= BandAt.Length) break;
                f.guest = true;
                all.Add(PhaseOneState.Put(f, BandAt[i++]));
            }
            return all;
        }

        public static Fighter King(PhaseOneState s)
        {
            var hp = (int)Math.Round(KingHp * Math.Pow(0.87, Siege.Helping(s, Siege.Help.Tired)));
            return PhaseOneState.Put(new Fighter
            {
                id = Cast.King, kind = Cast.King, name = "Re", hp = hp, maxHp = hp, armor = 16, speed = 6, toHit = 8 - Siege.Helping(s, Siege.Help.Tired), damageDie = 10, damageBonus = 4, weapon = "la spada di suo nonno", initiative = 2, weight = 3, will = 3,
                extraBlows = 1, yields = 12
            }, KingAt);
        }

        public static List<Fighter> InTheHall(PhaseOneState s)
        {
            var guards = new List<Fighter>
            {
                Human("trono1", "Guardia del re", HallHp, Guard), Human("trono2", "Scudiera", HallHp, Captain), Bow("trono3", "Arciera della galleria", HallHp - 12), Human("trono4", "Guardia che assaggia i piatti", HallHp, Guard),
                Human("trono5", "Guardia di riserva", HallHp - 10, Guard)
            };
            // Chi manca: chi non è venuto, e chi ha visto troppo tardi che la porta era già caduta. Due restano sempre.
            for (var gone = Siege.Helping(s, Siege.Help.Fewer) + (s.Has(Siege.Late) ? 1 : 0); gone > 0 && guards.Count > 2; gone--) guards.RemoveAt(guards.Count - 1);
            var weak = Siege.Helping(s, Siege.Help.Weak);
            for (var i = 0; i < guards.Count; i++)
            {
                var g = PhaseOneState.Put(guards[i], HallAt[i]);
                g.hp = g.maxHp = (int)Math.Round(g.maxHp * Math.Pow(0.87, weak));
                g.toHit -= weak;
            }
            return guards.Prepend(King(s)).ToList();
        }
    }
}
