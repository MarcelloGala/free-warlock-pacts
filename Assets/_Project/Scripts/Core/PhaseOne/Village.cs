using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un paesino vicino a Gormash: chi ci deve qualcosa, e se è già della patrona. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class VillageState
    {
        public string id = "", name = "";
        /// <summary>Quale storia ha (<see cref="VillageTales"/>): il campanaro, il capo di turno o il protettore.</summary>
        public int tale;
        /// <summary>Ci sono già entrati, e hanno visto chi comanda.</summary>
        public bool seen;
        /// <summary>I fili in mano alla patrona: chi hanno aiutato (<see cref="Folk.Id"/>). E l'ultimo che si è strappato.</summary>
        public List<string> threads = new List<string>();
        public string torn = "";
        /// <summary>Un ragno ha già portato via un segreto da qui (<see cref="Scouts"/>): si può fare una volta sola.</summary>
        public bool spied;
        /// <summary>L'ordine è già pagato: se l'assalto va male, riprovarci non costa altro.</summary>
        public bool paid;
        /// <summary>Fosco ha ubbidito controvoglia.</summary>
        public bool forced;
        /// <summary>Gli assalti andati male.</summary>
        public int failed;
        public bool taken;
        /// <summary>Era della patrona e il nido è bruciato; da che giorno il posto è libero (0 = no), e quale Lord rivale ci si è messo (<see cref="Squatters"/>).</summary>
        public bool burned;
        public int vacant;
        public string rival = "";
        /// <summary>L'ultimo giorno in cui il nido ha reso.</summary>
        public int nestDay;
    }

    /// <summary>
    /// I paesini tra Gormash e il resto del mondo. Dopo la conquista di Gormash il gruppo comincia ad andarci: si fermano, prendono i lavori della
    /// bacheca, e chi aiutano resta legato a un filo. Con abbastanza fili la patrona può dare l'ordine di prenderlo: un ordine si esegue sempre, costa
    /// Potere, e a chi non vuole lascia un segno. C'è uno scontro solo, reso più facile dai fili; poi il paesino ha il suo nido.
    /// I numeri da ritoccare sono tutti qui e in <see cref="VillageFight"/>.
    /// </summary>
    public static class Villages
    {
        /// <summary>Quanti paesini, e quanti fili servono per l'ordine.</summary>
        public const int Count = 3, Needed = 3;
        /// <summary>Quanti lavori prendono al massimo in una sosta, finché i fili non bastano.</summary>
        public const int Jobs = 4;
        /// <summary>Quanto Potere torna quando è preso, quanto in più se l'ha visto tutto il paese, e quanto se lasci che si ricordino di te.</summary>
        public const int Reward = 3, Watched = 2, Remembered = 2;
        /// <summary>Quanto rende al giorno il nido di un paesino.</summary>
        public const int PerDay = 1;
        /// <summary>L'ordine costa di più a ogni paesino già preso: chi resta ha sentito delle voci.</summary>
        private const int Dearer = 3;

        /// <summary>I paesini esistono da quando Gormash è presa.</summary>
        public static void Appear(PhaseOneState s, WorldMap map)
        {
            if (!City.Open(s) || s.villages.Count > 0) return;
            var tale = 0;
            foreach (var r in Nearest(map)) s.villages.Add(new VillageState { id = r.Id, name = r.Name, tale = tale++ % VillageTales.Count });
        }

        /// <summary>I villaggi più vicini a Gormash via terra.</summary>
        private static List<Region> Nearest(WorldMap map) => map.Regions.Where(r => r.SiteType == "villaggio" && r.Id != WorldTrip.Home).Select(r => (r, way: map.Path(WorldTrip.Home, r.Id)))
            .Where(x => x.way.Count > 1 && !City.BySea(map, x.way)).OrderBy(x => map.PathLength(x.way)).ThenBy(x => x.r.Id, StringComparer.Ordinal).Take(Count).Select(x => x.r).ToList();

        /// <summary>Il paesino con questo nome sulla mappa, o null.</summary>
        public static VillageState Find(PhaseOneState s, string id) => s.villages.Find(v => v.id == id);

        /// <summary>Quello in cui si trovano adesso, o null.</summary>
        public static VillageState Here(PhaseOneState s) => s.InWorld ? Find(s, s.world.at) : null;

        /// <summary>Lì c'è ancora qualcuno da conoscere.</summary>
        public static bool Unsettled(VillageState v) => v != null && !v.taken && v.threads.Count < Needed;

        // ---------------------------------------------------------------- i fili

        /// <summary>Un lavoro è finito: se chi l'ha chiesto non ha niente da ridire, da oggi gli deve qualcosa.</summary>
        internal static void Bind(PhaseOneState s, string town, string giver, int regard)
        {
            var v = Find(s, town);
            if (!Unsettled(v) || regard < 0 || v.threads.Contains(giver) || !Folk.Of(town).Any(f => f.Id == giver)) return;
            v.threads.Add(giver);
            s.notes.Add($"A {v.name} {Folk.Find(giver).The} vi deve un favore. È un filo, e lo tieni tu");
        }

        /// <summary>Un ragno ha ascoltato dietro a una porta: chi parlava nel sonno è un filo in più. Rende chi è, o null se non serve più.</summary>
        internal static string Spy(PhaseOneState s, VillageState v)
        {
            var free = Folk.Of(v.id).Where(f => !v.threads.Contains(f.Id)).ToList();
            if (!Unsettled(v) || free.Count == 0) return null;
            var who = free[s.dice.Range(0, free.Count)].Id;
            v.threads.Add(who);
            v.spied = true;
            return who;
        }

        /// <summary>In che modo aiuta chi è legato a un filo, nel giorno dell'assalto.</summary>
        public enum Help
        {
            /// <summary>Una guardia comincia addormentata.</summary>
            Sleepy,
            /// <summary>Le armi sono limate.</summary>
            Blunt,
            /// <summary>Hanno meno vita e colpiscono peggio.</summary>
            Weak,
            /// <summary>Una guardia è da un'altra parte.</summary>
            Fewer
        }

        public static Help HelpOf(string giver) => giver switch
        {
            "oste" => Help.Sleepy, "erborista" => Help.Sleepy, "fabbro" => Help.Blunt, "ortolana" => Help.Weak, "mugnaio" => Help.Weak, _ => Help.Fewer
        };

        internal static int Helping(VillageState v, Help help) => v.threads.Count(t => HelpOf(t) == help);

        /// <summary>Cosa cambia ogni filo, a parole.</summary>
        public static string Effect(string giver) => giver switch
        {
            "oste" => "L’oste offre da bere alle guardie, senza un motivo. Una si addormenta prima di chiederlo.",
            "erborista" => "L’erborista ha cambiato il tè delle guardie. A una fa subito effetto.",
            "fabbro" => "Il fabbro ha limato le armi delle guardie: al primo colpo buono si spezzano.",
            "ortolana" => "L’ortolana ha cucinato per le guardie. È la prima volta, e sarà l’ultima: hanno mal di pancia.",
            "mugnaio" => "Il mugnaio ha finito la farina. Le guardie hanno fame, e si vede.",
            Cast.Shepherd => "Il pastore ha perso di nuovo l’ariete, e una guardia è andata a cercarlo.",
            Cast.Trader => "La carovaniera ha assunto una guardia per proteggere un carro vuoto.",
            _ => "Il mercante ha pagato una guardia perché resti a sorvegliare una cassa. Dentro non c’è niente."
        };

        // ---------------------------------------------------------------- l'ordine

        /// <summary>Quanto costa ordinarlo: come il primo ordine (<see cref="Relic.PriceNow"/>), e un po' di più per ogni paesino già preso.</summary>
        public static int Price(PhaseOneState s, VillageState v) => v.paid ? 0 : Relic.PriceNow(s) + Dearer * s.villages.Count(o => o.taken);

        /// <summary>L'ordine è partito, e non è ancora finita.</summary>
        public static VillageState Ordered(PhaseOneState s) => s.world.order.Length > 0 ? Find(s, s.world.order) : null;

        /// <summary>Perché adesso non si può ordinare di prenderlo; null se si può.</summary>
        public static string WhyNot(PhaseOneState s, VillageState v)
        {
            if (v.taken) return "È già tuo.";
            if (s.world.order == v.id) return "L’ordine è dato.";
            if (s.world.order == Scouts.Altamura) return "Prima finiscono con Altamura.";
            if (Crowns.Is(s.world.order)) return $"Prima finiscono con {Crowns.Name(s.world.order)}.";
            if (Ordered(s) is { } other) return $"Prima finiscono con {other.name}.";
            if (v.threads.Count < Needed) return $"Fili in mano tua: {v.threads.Count} su {Needed}.";
            var price = Price(s, v);
            return s.power < price ? City.Short(price - s.power) : null;
        }

        /// <summary>Il giocatore dà l'ordine. Falso se non si può.</summary>
        public static bool Order(PhaseOneState s, string id)
        {
            var v = Find(s, id);
            if (v == null || WhyNot(s, v) != null) return false;
            if (!v.paid)
            {
                v.forced = Relic.Unwillingly(s);
                s.power -= Price(s, v);
                v.paid = true;
                if (v.forced) Relic.Mark(s);
            }
            s.world.order = id;
            s.notes.Add($"Hai dato l’ordine di prendere {v.name}" + (v.forced ? ". Fosco ha ubbidito controvoglia, e gli è rimasto un segno" : ""));
            return true;
        }

        // ---------------------------------------------------------------- l'assalto

        /// <summary>Quando entrano: di notte qualcuno di guardia dorme, di giorno guardano tutti.</summary>
        public const string ByNight = "paesino-notte", ByDay = "paesino-giorno";
        /// <summary>Hai lasciato che si ricordassero di te.</summary>
        public const string Feared = "paesino-ricorda";
        private static readonly string[] Passing = { ByNight, ByDay, Feared };

        public static float StartHour(PhaseOneState s) => s.Has(ByDay) ? 11 : 22;

        /// <summary>Lo scontro è finito. Se è andata male l'ordine cade, un filo si strappa, e bisogna farsi un altro amico.</summary>
        internal static void Close(PhaseOneState s, bool won)
        {
            var v = Ordered(s);
            if (won || v == null) return;
            v.failed++;
            v.torn = v.threads.Count > 0 ? v.threads[v.threads.Count - 1] : "";
            v.threads.Remove(v.torn);
            if (!s.spared) s.day += 2;
            Plea.Fell(s, VillageTales.Fell);
            s.world.order = "";
            s.world.jobs = 0;
            s.facts.RemoveAll(Passing.Contains);
            s.notes.Add($"L’assalto a {v.name} è fallito" + (v.torn.Length > 0 ? ", e si è strappato un filo" : ""));
        }

        /// <summary>Quanto Potere torna adesso che è preso.</summary>
        public static int Gain(PhaseOneState s) => Reward + (s.Has(ByDay) ? Watched : 0) + (s.Has(Feared) ? Remembered : 0) + (Ordered(s) is { rival: { Length: > 0 } } ? Squatters.Loot : 0);

        /// <summary>La culla è nel pozzo: il paesino è della patrona. Rende quanto Potere è tornato.</summary>
        public static int Take(PhaseOneState s)
        {
            var v = Ordered(s);
            if (v == null) return 0;
            var gain = Gain(s);
            if (v.rival.Length > 0) s.notes.Add($"{Cast.Name(Squatters.Envoy(v))} ha lasciato {v.name} di notte, e non ha pagato la locanda");
            Squatters.Clear(v);
            s.power += gain;
            v.taken = true;
            v.nestDay = s.day;
            s.world.order = "";
            s.facts.RemoveAll(Passing.Contains);
            s.notes.Add($"{v.name} è tuo, e a {v.name} non lo sa nessuno");
            return gain;
        }

        /// <summary>I nidi dei paesini rendono come quello di Gormash, un po' ogni giorno.</summary>
        internal static void Collect(PhaseOneState s)
        {
            foreach (var v in s.villages.Where(v => v.taken && v.nestDay < s.day))
            {
                // Chi è in rivolta non dà niente.
                if (!Upkeep.Rising(s, v.id)) s.power += (s.day - v.nestDay) * PerDay;
                v.nestDay = s.day;
            }
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>Come va con questo paesino, per la sua scheda sulla mappa e per il diario.</summary>
        public static List<string> Report(PhaseOneState s, VillageState v)
        {
            var l = new List<string>();
            if (v.taken)
            {
                l.Add(Upkeep.Rising(s, v.id) ? Upkeep.Status(s) : $"È tuo. Il nido nel pozzo rende {PerDay} di Potere al giorno.");
                l.Add(VillageTales.Since(v));
                return l;
            }
            l.Add(v.seen ? VillageTales.Who(v) : "Un paesino vicino a Gormash. Non ci sono ancora stati.");
            if (v.rival.Length > 0) l.Add(Squatters.Sign(s, v));
            else if (v.burned) l.Add("Era tuo. Del nido resta un odore di bruciato, e gli abitanti dicono che è il pane.");
            l.Add($"Fili in mano tua: {v.threads.Count} su {Needed}.");
            l.AddRange(v.threads.Select(Effect));
            if (s.world.order == v.id) l.Add("L’ordine è dato: lo prenderanno.");
            else if (v.paid) l.Add("L’ordine lo hai già pagato: ridarlo non costa niente.");
            return l;
        }
    }

    /// <summary>Lo scontro nella piazzetta di un paesino: chi comanda, le sue guardie, e cosa cambiano i fili.</summary>
    public static class VillageFight
    {
        private static readonly Spot[] PartyAt = { new Spot(-4.4f, 1.6f), new Spot(-2.8f, 0.6f), new Spot(-4, 3.2f) };
        public static readonly Spot BossAt = new Spot(5.4f, 0.4f);
        private static readonly Spot[] GuardsAt = { new Spot(3.4f, 1.8f), new Spot(3.2f, -1.2f), new Spot(7.4f, 2.6f), new Spot(5, 3.4f) };
        /// <summary>Quanto dorme chi ha bevuto con l'oste, o chi è di guardia di notte, in turni.</summary>
        private const int Nap = 3;

        /// <summary>Quanta vita hanno tutti, rispetto alle schede qui sotto: è il numero da ritoccare se è troppo facile o troppo difficile.</summary>
        private const float Tough = 1;

        public static List<Fighter> Party(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), PartyAt[0]), PhaseOneState.Put(s.Ottavia(), PartyAt[1]) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), PartyAt[2]));
            return all;
        }

        private static Fighter Boss(int tale)
        {
            // Il campanaro è grosso e lento, il capo di turno svelto e poco convinto, il protettore è l'unico che lo fa di mestiere.
            var f = tale switch
            {
                0 => Bestiary.Guard(VillageTales.Boss(0), Cast.Name(VillageTales.Boss(0)), 72),
                1 => Bestiary.Guard(VillageTales.Boss(1), Cast.Name(VillageTales.Boss(1)), 58),
                _ => Bestiary.Guard(VillageTales.Boss(2), Cast.Name(VillageTales.Boss(2)), 90)
            };
            f.kind = f.id;
            f.weapon = tale == 0 ? "il martello" : tale == 1 ? "la lancia" : "il coltellaccio";
            f.damageDie = tale == 0 ? 10 : 8;
            f.toHit = tale == 2 ? 7 : 6;
            f.weight = 2;
            f.will = 1;
            f.yields = 6;
            return f;
        }

        private static List<Fighter> Guards(int tale) => tale switch
        {
            0 => new List<Fighter> { Bestiary.Guard("guardia1", "Guardia insonne", 38), Bestiary.Guard("guardia2", "Guardia che sbadiglia", 38, "guardia-2"), Crossbow("guardia3", "Balestriera con le occhiaie", 32) },
            1 => new List<Fighter>
            {
                Bestiary.Guard("guardia1", "Capo di ieri", 38), Bestiary.Guard("guardia2", "Capo di domani", 38, "guardia-2"), Crossbow("guardia3", "Capo di giovedì", 32), Bestiary.Thug("guardia4", "Capo supplente", 36, "sgherro")
            },
            _ => new List<Fighter> { Bestiary.Thug("guardia1", "Esattore di mele", 50, "sgherro"), Bestiary.Thug("guardia2", "Quello della sbarra", 50, "sgherro-2"), Bestiary.Archer("guardia3", "Quello sul tetto", 40), Bestiary.Bandit("guardia4", "Cugina del protettore", 46, "bandita") }
        };

        private static Fighter Crossbow(string id, string name, int hp)
        {
            var f = Bestiary.Archer(id, name, hp);
            f.kind = "guardia-balestriera";
            return f;
        }

        public static List<Fighter> Foes(PhaseOneState s)
        {
            var v = Villages.Ordered(s);
            var guards = Guards(v.tale);
            // Chi è stato mandato via: ma uno resta sempre.
            for (var gone = Villages.Helping(v, Villages.Help.Fewer); gone > 0 && guards.Count > 1; gone--) guards.RemoveAt(guards.Count - 1);
            for (var i = 0; i < guards.Count; i++) PhaseOneState.Put(guards[i], GuardsAt[i]);
            foreach (var g in guards.Take(Villages.Helping(v, Villages.Help.Sleepy) + (s.Has(Villages.ByNight) ? 1 : 0))) g.asleep = Nap;
            var all = guards.Prepend(PhaseOneState.Put(Boss(v.tale), BossAt)).ToList();
            if (v.rival.Length > 0) all.Add(Squatters.Foe(v));
            var weak = Villages.Helping(v, Villages.Help.Weak);
            foreach (var f in all)
            {
                f.hp = f.maxHp = (int)Math.Round(f.maxHp * Tough * Math.Pow(0.87, weak));
                f.toHit -= weak;
                // Chi comanda la sua arma non la presta a nessuno, nemmeno al fabbro.
                f.brittle = !f.archer && f != all[0] && Villages.Helping(v, Villages.Help.Blunt) > 0;
            }
            return all;
        }
    }
}
