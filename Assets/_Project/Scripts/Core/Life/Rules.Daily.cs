using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Quello che nasce da solo: bisogni, incontri, viaggi, minacce, feste, gente che arriva e che parte.</summary>
    public static partial class Rules
    {
        // ---------------------------------------------------------------- il paese, la mattina

        /// <summary>I giorni dell'anno in cui c'è una festa, e come si chiama.</summary>
        private static readonly (int day, string name)[] Feasts = { (45, "la Notte dei Tamburi"), (130, "la Corsa dei Maiali"), (220, "il Raccolto"), (330, "la Sera dei Fuochi") };

        public static void Morning(Town t)
        {
            var f = t.Dice(null, 11);
            Returns(t);
            Stiffen(t, t.Dice(null, 19));
            // In un paese fermo non succede niente, nemmeno le feste.
            if (t.still.stopped) return;
            if (t.great.on) Rages(t);
            if (t.Chief == null) Elect(t, f);
            if (Array.Find(Feasts, x => x.day == t.day % 365) is { name: { } } feast)
            {
                var d = t.Tell("festa", 2, -1, $"A {t.name} è {feast.name}. {t.Say(f, "Il vino è finito prima del sole.", "Quest’anno nessuno ha dato fuoco a niente, per ora.", "Il capo ha fatto un discorso. Era lo stesso dell’anno scorso, ma più lungo.")}");
                Feast(t, d, f);
            }
            if (!t.threatened && f.Chance(1 / 50.0)) Rises(t, f, null, -1);
            else if (t.threatened && t.day >= t.threat.since + 26 && !t.great.on && !t.trips.Any(x => x.hunt)) Battle(t, t.Dice(null, 13));
            else if (t.threatened && t.day >= t.threat.struck + 7 && f.Chance(0.12)) Strikes(t, t.Dice(null, 14));
            Starve(t, t.Dice(null, 17));
            Recite(t, t.Dice(null, 18));
            Repairs(t, t.Dice(null, 15));
            Bands(t, t.Dice(null, 16));
            // Le case vuote si riempiono; ogni tanto arriva qualcuno anche se posto non ce n'è.
            // I bambini occupano poco posto: se no in un paese pieno di figli non arriverebbe più nessuno che lavora.
            var missing = t.size - t.Living.Sum(p => p.Adult ? 3 : 1) / 3 - 2;
            if (t.day > t.settledOn + 6 && f.Chance(missing > 0 ? Math.Min(0.2, 0.02 * missing) : 1 / 150.0)) Arrives(t, f);
        }

        /// <summary>Chi è fuori: un bandito può tornare, e di solito non da solo.</summary>
        public static void Outside(Town t, Person p)
        {
            if (!(p.Has(Mark.Exile) is { } tr) || t.day < tr.since + 25) return;
            var f = t.Dice(p, 21);
            if (!f.Chance(0.012)) return;
            var foe = t.Get(tr.about);
            if (!t.threatened && W(p, 1, (Trait.Vendicativo, 3), (Trait.Iracondo, 2), (Trait.Mite, -1), (Trait.Leale, -0.5)) > f.NextDouble() * 3)
            {
                p.traces.Remove(tr);
                Rises(t, f, p, tr.cause);
                return;
            }
            p.traces.Clear();
            p.gone = false;
            var d = t.Tell("ritorno", 6, tr.cause, $"{p.name} è tornat{p.O} a {t.name}. È più magr{p.O} e porta un regalo per tutti. {(foe is { dead: false } ? foe.name + " non ha aperto il suo." : "Qualcuno l’ha aperto.")}", p);
            if (t.Get(tr.other) is { } victim && t.Here(victim)) t.Leave(victim, Mark.Wrong, p, d, 80, 3);
            t.Leave(p, Mark.Remorse, t.Get(tr.other), d);
        }

        private static void Elect(Town t, Fate f)
        {
            var able = t.Living.Where(p => p.Adult && t.Here(p)).OrderByDescending(p => p.level * 2 + t.Living.Sum(x => Math.Max(0, x.Feels(p))) * 0.15 + (p.desire == Desire.Comando ? 6 : 0)).Take(2).ToList();
            if (able.Count == 0) return;
            var (a, b) = (able[0], able.Count > 1 ? able[1] : null);
            var cause = t.Latest().FirstOrDefault(x => x.kind != "nuovo-capo" && x.weight >= 7)?.id ?? -1;
            var d = t.Tell("nuovo-capo", 8, cause, $"{t.name} ha un capo nuovo: {a.name}. " + (b != null ? $"{b.name} ha perso per pochi voti, e sa di chi." : "Non c’erano altri."), a, b);
            Crown(t, a, null);
            if (b != null) t.Leave(b, b.desire == Desire.Comando || b.Is(Trait.Orgoglioso) ? Mark.Ambition : Mark.Envy, a, d, 100);
            if (a.desire == Desire.Comando) Fulfil(t, a, d, f);
        }

        /// <summary>Più o meno dure della media di chi c'è attorno.</summary>
        private static readonly (string the, bool many, int hard, string text)[] Dangers =
        {
            ("i lupi della collina", true, -5, "Sulla collina sono arrivati i lupi. Ululano a turno, come se avessero un orario."),
            ("i briganti della strada vecchia", true, 1, "Sulla strada vecchia ci sono i briganti. Hanno messo anche un cartello con i prezzi."),
            ("il troll del ponte", false, 4, "Un troll si è sistemato sotto il ponte. Dice che c’era già, e che è il ponte a essere nuovo."),
            ("i morti del cimitero alto", true, 2, "Al cimitero alto qualcuno esce la notte, e non è il becchino."),
            ("il ragno dei pozzi", false, -1, "In fondo ai pozzi vecchi c’è un ragno grande come un vitello. Non è dei tuoi."),
            ("i coboldi della cava", true, -5, "Nella cava ci sono i coboldi. Rubano solo cose lucide, per ora."),
            ("gli gnoll del guado", true, 3, "Al guado si sono fermati gli gnoll. Ridono tutta la notte, e non è allegria."),
            ("la viverna", false, 5, "Una viverna ha fatto il nido sulla torre crollata. Le pecore hanno smesso di uscire da sole.")
        };

        /// <summary>
        /// Il livello degli avventurieri da queste parti: i sei più forti del paese che possono partire, e i gruppi di passaggio o passati da poco.
        /// Le minacce si misurano su questo, come farebbe un Dungeon Master.
        /// </summary>
        public static int Around(Town t)
        {
            var all = t.Living.Where(p => p.Adult && !p.Old && p.id != t.chief).OrderByDescending(p => p.level).Take(6).Select(p => p.level).ToList();
            foreach (var b in t.bands.Where(b => b.here || b.until - t.day > 60)) all.AddRange(b.who.Select(t.Get).Where(p => !p.dead).Select(p => p.level));
            return all.Count == 0 ? 1 : (int)Math.Round(all.Average());
        }

        /// <summary>Quanto deve fare, dado compreso, un gruppo di tre di quel livello.</summary>
        private static int Power(int level, int hard) => (int)Math.Round(1.83 * (2 * level + 5) + 3 + hard);

        private static void Rises(Town t, Fate f, Person leader, int cause)
        {
            var level = Around(t);
            var (the, many, hard, text) = f.Pick(Dangers);
            if (leader != null) (the, many, hard, text) = ($"la banda di {leader.name}", false, 2, $"{leader.name} è tornat{leader.O}, con otto facce mai viste. Si sono accampati dove si vedono bene le luci del paese.");
            var d = t.Tell("minaccia-nuova", 6, cause, text, leader);
            t.threat = new Threat { the = the, many = many, level = level, power = Power(level, hard), since = t.day, struck = t.day, deed = d.id, leader = leader?.id ?? -1 };
            t.threatened = true;
            Call(t, d, f, 0.3);
        }

        /// <summary>Qualcuno si fa avanti.</summary>
        private static void Call(Town t, Deed d, Fate f, double chance)
        {
            foreach (var p in t.Living.Where(p => t.Here(p) && p.Adult && !p.Old && p.hurtUntil <= t.day && (p.Is(Trait.Coraggioso) || p.desire == Desire.Gloria || p.job == "guardia")).ToList())
                if (f.Chance(chance)) t.Leave(p, Mark.Restless, null, d, 50);
        }

        private static readonly string[] Places = { "il mulino", "la stalla della locanda", "il tetto del santuario", "la palizzata", "il ponticello", "il forno" };

        /// <summary>Un attacco: rompe qualcosa, ferisce o deruba. Non ammazza nessuno: per quello c'è la battaglia.</summary>
        private static void Strikes(Town t, Fate f)
        {
            var th = t.threat;
            th.struck = t.day;
            // Chi guida la banda cerca chi l'ha cacciato.
            var hated = th.leader >= 0 ? t.people.Where(p => t.Free(p) && !p.guest && p.Feels(t.Get(th.leader)) <= -4).ToList() : new List<Person>();
            var all = t.Living.Where(t.Free).ToList();
            if (all.Count == 0) return;
            var v = f.One((hated.Count > 0 && f.Chance(0.7) ? hated : all).Select(p => (1.0, p)));
            var roll = f.D(20);
            Deed d;
            if (roll <= 9 && t.broken.Length == 0)
            {
                t.broken = f.Pick(Places);
                t.brokenUntil = t.day + f.Range(3, 7);
                d = t.Tell("attacco", 5, th.deed, t.Say(f, $"{Up(th.the)} {th.V("ha", "hanno")} attaccato di notte. {Up(t.broken)} è da rifare, e {v.name} ha passato la notte su un albero.", $"{Up(th.the)} {th.V("è arrivato", "sono arrivati", "è arrivata")} fino in piazza. {v.name} ha dato l’allarme, dopo. {Up(t.broken)} non c’è quasi più."), v);
                t.brokenBy = d.id;
            }
            else if (roll <= 14)
            {
                d = t.Tell("attacco", 6, th.deed, $"{Up(th.the)} {th.V("ha", "hanno")} ferito {v.name}. {v.name} dice che l’altro è messo peggio, e nessuno gli crede.".Replace("nessuno gli", v.E("nessuno gli", "nessuno le")), v);
                Hurt(t, v, d, 8);
            }
            else
            {
                var lost = Math.Min(v.money, 20);
                v.money -= lost;
                d = t.Tell("attacco", 5, th.deed, $"{Up(th.the)} {th.V("ha", "hanno")} portato via il carico di {v.name}. {v.name} è tornat{v.O} a casa a piedi, con una ruota in mano.", v);
                if (v.Adult && v.money < 8 && Anyone(t, v, f, p => p.money > 30) is { } lender) t.Leave(v, Mark.Debt, lender, d, 100, 18);
            }
            Call(t, d, f, 0.25);
            if (t.Chief is { } c && Anyone(t, c, f, p => !p.guest && (p.Is(Trait.Orgoglioso) || p.desire == Desire.Comando), v) is { } rebel && f.Chance(0.3)) t.Leave(rebel, Mark.Ambition, null, d, 90);
        }

        /// <summary>
        /// Nessuno se n'è occupato in tempo: la minaccia arriva in paese, e si combatte tutti insieme. Se si vince torna tutto a posto in fretta;
        /// se si perde muoiono una o due persone che in questa storia c'erano dentro.
        /// </summary>
        private static void Battle(Town t, Fate f)
        {
            var th = t.threat;
            var ready = t.people.Where(p => t.Free(p) && p.Adult && !p.Old && p.hurtUntil <= t.day).OrderByDescending(p => p.Fight + (p.guest || p.job == "guardia" || p.Is(Trait.Coraggioso) ? 8 : 0)).Take(5).ToList();
            if (ready.Count == 0) return;
            var band = t.bands.FirstOrDefault(b => b.here && b.who.Any(id => ready.Any(p => p.id == id)));
            var margin = ready.OrderByDescending(p => p.Fight).Select((p, i) => p.Fight / (i + 1.0)).Sum() + f.D(12) - th.power - 4;
            t.threatened = false;
            var boss = t.Get(th.leader);
            if (margin >= 0)
            {
                var d = t.Tell("battaglia-vinta", 8, th.deed, $"{Up(th.the)} {th.V("è entrato", "sono entrati", "è entrata")} in paese all’alba, e in piazza {th.V("ha", "hanno")} trovato {Names(ready)}. ".Replace(th.the.StartsWith("la ") ? "è entrato" : "\0", "è entrata") + (band != null ? "Quelli di passaggio non hanno voluto niente, solo la colazione." : "È durata meno della colazione."), ready.ToArray());
                foreach (var p in ready) if (t.Learn(p, 3)) d.text += $" {p.name} sale al livello {p.level}.";
                if (boss != null) Falls(t, boss, d);
                Mend(t);
                t.Leave(ready[0], Mark.Glory, null, d, 50);
                return;
            }
            // Chi muore è qualcuno di questa storia, se c'è; se no uno di quelli in piazza.
            var inside = new HashSet<int> { th.deed };
            var count = new Dictionary<int, int>();
            foreach (var x in t.deeds.Skip(th.deed))
                if (inside.Contains(x.cause) || x.id == th.deed)
                {
                    inside.Add(x.id);
                    foreach (var id in x.cast) count[id] = (count.TryGetValue(id, out var n) ? n : 0) + 1;
                }
            var dead = count.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Select(x => t.Get(x.Key)).Where(p => t.Here(p) && p.Adult && !p.guest && !p.bound).Take(margin < -8 ? 2 : 1).ToList();
            if (dead.Count == 0) dead.Add(ready.LastOrDefault(p => !p.bound) ?? t.Living.FirstOrDefault(p => t.Here(p) && p.Adult && !p.bound) ?? ready[ready.Count - 1]);
            t.broken = f.Pick(Places);
            t.brokenUntil = t.day + f.Range(5, 9);
            var e = t.Tell("battaglia-persa", 10, th.deed, $"{Up(th.the)} {th.V("ha", "hanno")} preso quello che {th.V("voleva", "volevano")} e se ne {th.V("è andato", "sono andati", "è andata")}. {Names(dead)} {(dead.Count == 1 ? $"è rimast{dead[0].O}" : "sono rimasti")} in piazza. {Up(t.broken)} si rifà in una settimana.".Replace(th.the.StartsWith("la ") ? "se ne è andato" : "\0", "se ne è andata"), dead.Concat(ready).ToArray());
            t.brokenBy = e.id;
            foreach (var p in dead) t.Kill(p, e);
            if (boss != null) { boss.traces.Clear(); }
        }

        /// <summary>Chi guidava la minaccia è caduto con lei.</summary>
        private static void Falls(Town t, Person boss, Deed d)
        {
            d.text += $" {boss.name} non è tornat{boss.O}.";
            d.cast.Add(boss.id);
            d.weight = 9;
            boss.gone = false;
            t.Kill(boss, d, t.Get(d.cast[0]));
        }

        /// <summary>Vinto: chi era ferito guarisce, e quello che era rotto si sistema subito.</summary>
        private static void Mend(Town t)
        {
            foreach (var p in t.people.Where(p => p.hurtUntil > t.day)) { p.hurtUntil = t.day; p.traces.RemoveAll(x => x.mark == Mark.Wound); }
            if (t.broken.Length > 0) t.brokenUntil = Math.Min(t.brokenUntil, t.day + 1);
        }

        private static void Repairs(Town t, Fate f)
        {
            if (t.broken.Length == 0 || t.day < t.brokenUntil) return;
            t.Tell("riparato", 1, t.brokenBy, $"{Up(t.broken)} è di nuovo a posto. " + t.Say(f, "Hanno lavorato tutti, anche chi dava solo consigli.", "È un po’ più storto di prima, ma è nostro, dicono.", "Ci hanno messo meno a rifarlo che a decidere chi cominciava."));
            t.broken = "";
        }

        // ---------------------------------------------------------------- i gruppi di passaggio

        private static readonly string[] BandNames = { "La Compagnia del Quarto Piatto", "I Sette Rimasti", "Le Lanterne Storte", "La Lama Gentile", "Gli Ospiti Paganti", "La Brigata del Lunedì", "I Figli di Nessuno in Particolare", "Le Volpi di Ferro", "La Scorta Mancata", "Gli Ultimi Arrivati" };

        /// <summary>Avventurieri che non sono di nessun patrono: dal primo giorno ce ne sono anche di molto forti.</summary>
        private static void Bands(Town t, Fate f)
        {
            foreach (var b in t.bands.ToList())
            {
                var all = b.who.Select(t.Get).Where(p => !p.dead).ToList();
                if (all.Count == 0) { t.bands.Remove(b); continue; }
                if (!b.here && t.day >= b.until) { Visit(t, b, all, f, true); return; }
                if (b.here && t.day >= b.until && all.All(p => p.awayUntil <= t.day)) { Leave(t, b, all, f); return; }
            }
            if (t.bands.Any(b => b.here) || !f.Chance(t.threatened ? 1 / 30.0 : 1 / 80.0) || t.bands.Count >= 5) return;
            var free = BandNames.Where(n => t.bands.All(b => b.name != n)).ToList();
            var band = new Band { name = f.Pick(free) };
            var level = f.Pick(new[] { 2, 2, 3, 3, 4, 5, 6, 8, 10 });
            for (var n = f.Range(3, 6); n > 0; n--)
            {
                var race = f.Pick(Races.All);
                var p = Settlers.Make(t, f, race, f.Chance(0.5), Races.Adult(race) + (int)((Races.Span(race) - Races.Adult(race)) * (0.05 + 0.35 * f.NextDouble())));
                (p.guest, p.level, p.past) = (true, Math.Max(1, level + f.Range(-1, 2)), "");
                Settlers.Settle(t, p, f);
                (p.job, p.money) = ("avventurier" + p.E("o", "a"), 20 * level);
                band.who.Add(p.id);
            }
            t.bands.Add(band);
            var party = band.who.Select(t.Get).ToList();
            foreach (var p in party) foreach (var q in party) if (p.id < q.id) t.Warm(p, q, f.Range(2, 7));
            Visit(t, band, party, f, false);
        }

        private static void Visit(Town t, Band b, List<Person> all, Fate f, bool again)
        {
            (b.here, b.until) = (true, t.day + f.Range(6, 16));
            foreach (var p in all) { p.gone = false; p.awayUntil = t.day; if (again && f.Chance(0.5)) p.level++; }
            var level = (int)Math.Round(all.Average(p => p.level));
            var d = t.Tell("gruppo", level >= 6 ? 6 : 4, again ? b.deed : -1, (again ? $"A {t.name} si rivedono {Low(b.name)}: {Names(all)}, livello {level}. ".Replace("si rivedono la", "si rivede la") : $"A {t.name} si è fermato un gruppo di avventurieri di livello {level}: {Low(b.name)}. Sono {Names(all)}. ")
                + (t.threatened ? $"L’oste ha detto subito {(t.threat.the.StartsWith("i ") ? "de" + t.threat.the : t.threat.the.StartsWith("il ") ? "del" + t.threat.the.Substring(2) : t.threat.the.StartsWith("gli ") ? "de" + t.threat.the : "del" + t.threat.the)}." : t.Say(f, "Hanno chiesto da bere, da dormire e se c’è qualcosa da uccidere.", "I bambini hanno toccato tutte le spade.", "In locanda sono finite le sedie.")), all.ToArray());
            b.deed = d.id;
            if (t.threatened) { t.Leave(all[0], Mark.Restless, null, d, 30); foreach (var p in all.Skip(1)) t.Leave(p, Mark.Restless, null, d, 30); }
        }

        /// <summary>Ripartono. Chi qui ha trovato qualcuno si ferma; chi qui si annoia parte con loro.</summary>
        private static void Leave(Town t, Band b, List<Person> all, Fate f)
        {
            var stays = all.FirstOrDefault(p => (p.Taken || p.Has(Mark.Love) != null || f.Chance(0.06)) && p.bonds.All(x => x.kin == Kin.None || !b.who.Contains(x.who)));
            if (stays != null)
            {
                stays.guest = false;
                b.who.Remove(stays.id);
                all.Remove(stays);
                stays.past = $"Girava il mondo con {Low(b.name)}. Si è fermat{stays.O} qui, e non è ancora ripartit{stays.O}.";
                Settlers.Settle(t, stays, f);
                stays.since = t.day;
                t.Tell("si-ferma", 5, b.deed, $"Il gruppo riparte, ma {stays.name} no. Dopo tanti viaggi, a {t.name} fa {stays.E("il", "la")} {stays.job}." + (Mate(t, stays) is { } m ? $" C’entra {m.name}." : " Dice che è per il pane."), stays);
            }
            var joins = f.One(t.Living.Where(p => t.Free(p) && !p.bound && p.Adult && !p.Old && !p.Taken && p.id != t.chief && p.Has(Mark.Expecting) == null && p.hurtUntil <= t.day && (p.desire == Desire.Partire || p.desire == Desire.Gloria || p.Has(Mark.Restless) != null)).Select(p => (p.Veteran ? 3.0 : 1, p)));
            if (joins != null && all.Count > 0 && f.Chance(0.35))
            {
                var d = t.Tell("riparte", 5, joins.lastDeed >= 0 ? joins.lastDeed : b.deed, joins.Veteran ? $"{joins.name} ha tirato fuori la vecchia armatura ed è partit{joins.O} con {Low(b.name)}. Le sta ancora, quasi.".Replace("Le sta", joins.E("Gli sta", "Le sta")) : $"{joins.name} è partit{joins.O} con {Low(b.name)}. Porta gli zaini di tutti, per ora.", joins);
                t.Go(joins, d);
                joins.guest = true;
                joins.job = "avventurier" + joins.E("o", "a");
                b.who.Add(joins.id);
                b.deed = d.id;
            }
            foreach (var p in all) { p.gone = true; p.traces.Clear(); }
            (b.here, b.until) = (false, t.day + f.Range(100, 240));
        }

        private static string Low(string s) => char.ToLower(s[0]) + s.Substring(1);
        private static string Up(string s) => char.ToUpper(s[0]) + s.Substring(1);

        private static void Arrives(Town t, Fate f)
        {
            t.settledOn = t.day;
            if (f.Chance(0.6) && ComesHome(t, f)) return;
            var race = f.Chance(0.6) ? t.race : f.Pick(Races.All);
            var p = Settlers.Make(t, f, race, f.Chance(0.5), Races.Adult(race) + (int)((Races.Span(race) - Races.Adult(race)) * 0.5 * f.NextDouble()));
            var d = t.Tell("arrivo", 3, -1, t.Say(f, $"È arrivat{p.O} {p.name}, {p.job}. Ha chiesto se c’è una casa vuota. Gliene hanno fatte vedere tre.", $"{p.name}, {p.job}, si è fermat{p.O} a {t.name} per una notte. Ha disfatto tutti i bagagli."), p);
            if (f.Chance(0.35)) t.Leave(p, Mark.Restless, null, d);
            else if (f.Chance(0.3) && Anyone(t, p, f, x => x.money > 40) is { } c) { d.text += $" Conosce già {c.name}, che ha cambiato strada."; d.cast.Add(c.id); t.Warm(p, c, -5); t.Leave(p, Mark.Wrong, c, d, 120, 4); }
        }

        /// <summary>Chi era partito da bambino torna da grande: porta il nome di qualcuno che qui si ricordano, nel bene e nel male.</summary>
        private static bool ComesHome(Town t, Fate f)
        {
            int Age(Person p) => p.age + (t.day - p.raised) / 365;
            var able = t.people.Where(p => p.raised > 0 && p.gone && !p.dead && Age(p) >= Races.Adult(p.race) && Age(p) < Races.Span(p.race) * 0.6).ToList();
            if (able.Count == 0) return Heir(t, f);
            var a = f.Pick(able.OrderBy(p => p.line).ThenBy(p => p.id).Take(3).ToList());
            var parent = t.Family(a).FirstOrDefault(x => a.KinOf(x) == Kin.Parent);
            (a.age, a.raised, a.gone, a.awayUntil, a.since) = (Age(a), 0, false, t.day, t.day);
            Settlers.GrowUp(t, a, f);
            var d = t.Tell("arrivo", 4, -1, $"{a.name} è tornat{a.O} a {t.name}. L’ultima volta era alt{a.O} così. " + (parent != null ? $"Quando ha detto che è {a.E("il figlio", "la figlia")} di {parent.name}, qualcuno ha smesso di mangiare." : "Ha trovato la casa più piccola di come la ricordava."), a);
            // I conti dei genitori non si chiudono da soli: chi odiava il padre se lo ritrova davanti.
            if (parent != null && f.One(t.Around(a).Where(x => x.Feels(parent) <= -4).Select(x => ((double)-x.Feels(parent), x))) is { } foe) { d.cast.Add(foe.id); t.Warm(a, foe, -5); t.Leave(a, Mark.Wrong, foe, d, 120, 3); }
            return true;
        }

        /// <summary>Arriva il figlio di qualcuno partito anni fa: nato altrove, ma il paese lo riconosce dalla faccia.</summary>
        private static bool Heir(Town t, Fate f)
        {
            // Dev'essere nato dopo la partenza, ed essere già grande.
            var gone = t.people.Where(p => p.gone && p.left > 0 && !p.guest && p.Adult && p.age < Races.Span(p.race) * 0.6 && (t.day - p.left) / 365 > Races.Adult(p.race)).ToList();
            if (gone.Count == 0) return false;
            var parent = f.Pick(gone.OrderBy(p => p.line).ThenBy(p => p.id).Take(5).ToList());
            var years = (t.day - parent.left) / 365;
            var a = Settlers.Make(t, f, parent.race, f.Chance(0.5), f.Range(Races.Adult(parent.race), Math.Min(years, Races.Adult(parent.race) + 25) + 1));
            a.line = parent.line;
            t.Tie(a, parent, Kin.Parent);
            var d = t.Tell("arrivo", 4, -1, $"È arrivat{a.O} {a.name}, {a.job}. È {a.E("il figlio", "la figlia")} di {parent.name}, partit{parent.O} da {t.name} {years} anni fa. Ha chiesto qual era la sua casa.", a);
            if (f.Chance(0.35)) t.Leave(a, Mark.Restless, null, d);
            return true;
        }

        /// <summary>Se ne va per sempre, o quasi.</summary>
        private static Deed Leaves(Town t, Person a, int cause, string text, Person other = null)
        {
            var d = t.Tell("partenza", 5, cause, text, a, other);
            t.Go(a, d);
            return d;
        }

        private static void Birthday(Town t, Person p)
        {
            if (p.guest) return;
            p.age++;
            var f = t.Dice(p, 5);
            if (p.age == Races.Adult(p.race) && p.cls.Length == 0)
            {
                Settlers.GrowUp(t, p, f);
                var d = t.Tell("cresciuto", 3, -1, $"{p.name} non è più {p.E("un ragazzino", "una ragazzina")}. Fa {p.E("il", "la")} {p.job}, e la notte si allena: vuole diventare {p.cls}.", p);
                if (f.Chance(0.5)) t.Leave(p, Mark.Restless, null, d);
            }
            else if (!p.bound && p.age > Races.Span(p.race) * 0.85 && f.Chance(0.12))
            {
                var d = t.Tell("morte", 8, -1, $"{p.name} è mort{p.O} nel sonno, a {p.age} anni. Aveva già piegato i vestiti per il giorno dopo.", p);
                t.Kill(p, d);
            }
        }

        // ---------------------------------------------------------------- i viaggi

        private static readonly string[] Goals = { "la torre senza porta", "la miniera allagata", "le rovine sotto la quercia", "il mercato di Zuggul, con le strade di notte", "la grotta che canta", "il castello del barone che non risponde", "la palude dei lumi" };

        private static List<(double, Act)> Restless(Town t, Person a, Trace tr, Fate f)
        {
            if (a.bound || a.hurtUntil > t.day || a.Has(Mark.Expecting) != null) return new List<(double, Act)>();
            return new List<(double, Act)>
            {
                (5, () => Depart(t, a, tr, f)),
                (a.desire == Desire.Partire ? 1.5 : 0.1, () => Leaves(t, a, tr.cause, $"{a.name} è partit{a.O} con un sacco piccolo. Ha detto che torna presto a tutti quelli che ha incontrato, tranne a chi {a.Lo} conosce bene."))
            };
        }

        private static void Depart(Town t, Person a, Trace tr, Fate f)
        {
            var band = a.guest ? t.bands.FirstOrDefault(x => x.here && x.who.Contains(a.id)) : null;
            var hunt = t.threatened && (band != null || a.Is(Trait.Coraggioso) || t.deeds[tr.cause].kind == "attacco" || t.deeds[tr.cause].kind == "giuramento" || f.Chance(0.6));
            var party = new List<Person> { a };
            foreach (var p in t.Around(a).Where(p => p.hurtUntil <= t.day && !p.guest && !p.bound && !p.Old && p.Has(Mark.Expecting) == null && p.id != t.chief).OrderByDescending(p => a.Feels(p) + f.D(6) + (p.Has(Mark.Restless) != null ? 8 : 0) + (p.Veteran ? 2 : 0) + (p.Is(Trait.Coraggioso) ? 3 : p.Is(Trait.Pauroso) ? -4 : 0)))
            {
                if (party.Count >= 4) break;
                if (p.Has(Mark.Restless) != null || a.Feels(p) >= 4 || p.Is(Trait.Coraggioso) && a.Feels(p) >= 0 && f.Chance(0.5)) party.Add(p);
            }
            if (band != null)
            {
                // Un gruppo di passaggio parte tutto insieme.
                party = band.who.Select(t.Get).Where(p => t.Here(p) && p.hurtUntil <= t.day).ToList();
                if (!hunt || !party.Contains(a)) return;
                party.Remove(a);
                party.Insert(0, a);
            }
            var goal = f.Pick(Goals);
            var others = party.Skip(1).Select(p => p.name).ToList();
            var with = others.Count == 0 ? $"da sol{a.O}" : "con " + (others.Count == 1 ? others[0] : string.Join(", ", others.Take(others.Count - 1)) + " e " + others[others.Count - 1]);
            var d = t.Tell("spedizione", 4, tr.cause, hunt ? $"{a.name} è partit{a.O} {with}. Vanno contro {t.threat.the}.".Replace("Vanno", others.Count == 0 ? "Va" : "Vanno") : $"{a.name} è partit{a.O} {with}. {(others.Count == 0 ? "Vuole" : "Vogliono")} vedere {goal}.", party.ToArray());
            var trip = new Trip { who = party.Select(p => p.id).ToList(), back = t.day + f.Range(hunt ? 3 : 6, hunt ? 8 : 20), deed = d.id, hunt = hunt, goal = goal, power = hunt ? t.threat.power : Power(Math.Max(1, (int)Math.Round(party.Average(p => p.level))), f.Range(-9, 4)) - (party.Count < 3 ? 5 : 0) };
            foreach (var p in party)
            {
                p.awayUntil = trip.back + 1;
                p.traces.RemoveAll(x => x.mark == Mark.Restless);
            }
            t.trips.Add(trip);
        }

        private static void Returns(Town t)
        {
            foreach (var trip in t.trips.Where(x => x.back <= t.day).ToList())
            {
                t.trips.Remove(trip);
                var all = trip.who.Select(t.Get).Where(p => !p.dead && !p.gone).ToList();
                foreach (var p in all) p.awayUntil = t.day;
                if (all.Count > 0) Back(t, trip, all, new Fate(t.seed, t.day, trip.deed, 31));
            }
        }

        private static void Back(Town t, Trip trip, List<Person> all, Fate f)
        {
            var hunt = trip.hunt && t.threatened;
            var foe = t.threat;
            var lead = all[0];
            var margin = all.OrderByDescending(p => p.Fight).Select((p, i) => p.Fight / (i + 1.0)).Sum() + f.D(12) - trip.power;
            var names = all.Count == 1 ? lead.name : string.Join(", ", all.Take(all.Count - 1).Select(p => p.name)) + " e " + all[all.Count - 1].name;
            string Are(string one, string more) => all.Count == 1 ? one : more;
            string Ends() => all.Count == 1 ? lead.O : all.All(p => p.female) ? "e" : "i";
            foreach (var p in all) foreach (var q in all) if (p.id < q.id) t.Warm(p, q, 2);
            if (margin >= 0)
            {
                foreach (var p in all) p.money += 10 + f.Range(0, 25);
                var d = t.Tell(hunt ? "vittoria" : "impresa", hunt ? 7 : 5, trip.deed, hunt
                    ? $"{names} {Are("è", "sono")} tornat{Ends()}. {Up(foe.the)} non {foe.V("darà", "daranno")} più fastidio a nessuno. " + t.Say(f, "In locanda la storia è già più lunga di com’è andata.", "Per una sera hanno bevuto gratis.").Replace("hanno bevuto", Are("ha bevuto", "hanno bevuto"))
                    : $"{names} {Are("è", "sono")} tornat{Ends()} da un viaggio: {trip.goal}. " + t.Say(f, $"{Are("Ha", "Hanno")} le tasche piene e raccont{Are("a", "ano")} solo metà della storia.", $"{Are("Porta", "Portano")} monete vecchie, e una faccia di qualcuno di cui non parl{Are("a", "ano")}.", $"{Are("Ha", "Hanno")} portato a casa una statua molto brutta. Adesso è in piazza, e nessuno osa dirlo.", $"{Are("Giura", "Giurano")} di aver visto un drago. Era lontano, dic{Are("e", "ono")}, e forse era una collina.", $"{Are("Ha", "Hanno")} trovato quello che cercava{Are("", "no")}, e {Are("è tornato", "sono tornati")} con qualcosa di diverso.".Replace("è tornato", "è tornat" + lead.O)), all.ToArray());
                if (hunt)
                {
                    t.threatened = false;
                    if (t.Get(foe.leader) is { } boss) Falls(t, boss, d);
                    Mend(t);
                    foreach (var p in all.Where(p => t.deeds[trip.deed].cause >= 0 && p.Has(Mark.Grief) != null)) p.traces.RemoveAll(x => x.mark == Mark.Grief);
                }
                foreach (var p in all) if (t.Learn(p, hunt ? 4 : 3)) d.text += $" {p.name} sale al livello {p.level}.";
                t.Leave(lead, Mark.Glory, null, d, 50);
                if (all.Count > 1 && !hunt && f.Chance(0.4)) Split(t, all, d, f);
                else if (all.Count > 1 && f.Chance(0.35)) Sparks(t, all, d, f);
                if (hunt && lead.desire == Desire.Gloria) Fulfil(t, lead, d, f);
                return;
            }
            // Va male: qualcuno resta ferito, o non torna.
            var worst = all.OrderBy(p => p.Fight + f.D(10)).First();
            var dies = f.NextDouble() < Math.Min(0.6, 0.05 - margin * 0.022);
            var where = hunt ? foe.the : trip.goal;
            if (dies)
            {
                var alone = all.Count == 1;
                var d = t.Tell("caduto", 10, trip.deed, alone
                    ? $"{worst.name} non è tornat{worst.O}. Contro {where} era andat{worst.O} da sol{worst.O}. Un pastore ha riportato la sua borsa.".Replace("Contro " + trip.goal + " era", "Cercava " + trip.goal + ", ed era")
                    : $"{string.Join(" e ", all.Where(p => p != worst).Select(p => p.name))} {(all.Count == 2 ? "è" : "sono")} tornat{(all.Count == 2 ? all.First(p => p != worst).O : "i")} senza {worst.name}. " + t.Say(f, "Nessuno ha chiesto subito.", $"{Up(where)}, hanno detto. Poi hanno detto altro, tutti insieme.").Replace("hanno detto, tutti insieme", "hanno detto"), all.ToArray());
                var blamed = !alone && f.Chance(0.55) ? all.First(p => p != worst) : null;
                t.Kill(worst, d, blamed);
                foreach (var p in all.Where(p => p != worst)) if (f.Chance(0.5) || p == blamed) t.Leave(p, Mark.Remorse, worst, d);
                if (hunt) Call(t, d, f, 0.3);
                return;
            }
            var e = t.Tell("sconfitta", 5, trip.deed, $"{names} {Are("è", "sono")} tornat{Ends()} pest{Ends()} e in silenzio. {Up(where)}{(hunt ? foe.V(" è ancora lì", " sono ancora lì") : ": meglio un’altra volta")}.", all.ToArray());
            Hurt(t, worst, e, 20);
            if (all.Count > 1)
            {
                var fled = all.First(p => p != worst);
                if (f.Chance(fled.Is(Trait.Pauroso) || fled.Is(Trait.Bugiardo) ? 0.9 : 0.3))
                {
                    e.text += $" {worst.name} dice che {fled.name} è scappat{fled.O} per prim{fled.O}.";
                    t.Warm(worst, fled, -7);
                    t.Leave(worst, Mark.Wrong, fled, e, 90, 4);
                }
                else { t.Warm(worst, fled, 3); t.Leave(worst, Mark.Thanks, fled, e); }
            }
        }

        private static void Split(Town t, List<Person> all, Deed d, Fate f)
        {
            var cheat = all.FirstOrDefault(p => p.Is(Trait.Avido) || p.Is(Trait.Bugiardo));
            if (cheat == null) return;
            var other = all.First(p => p != cheat);
            d.text += $" Quando hanno diviso, {cheat.name} ha diviso per sé.";
            cheat.money += 15;
            t.Warm(cheat, other, -5);
            t.Leave(other, Mark.Wrong, cheat, d, 90, 3);
        }

        private static void Sparks(Town t, List<Person> all, Deed d, Fate f)
        {
            foreach (var a in all)
                foreach (var b in all)
                    if (a != b && !a.Taken && Settlers.Suits(a, b)) { t.Warm(a, b, 3); t.Leave(a, Mark.Love, b, d, 90); return; }
        }

        // ---------------------------------------------------------------- ferite

        private static List<(double, Act)> Wound(Town t, Person a, Trace tr, Fate f)
        {
            var l = new List<(double, Act)>
            {
                (1.6, () => { t.Tell("guarito", 1, tr.cause, t.Say(f, $"{a.name} cammina di nuovo senza bastone. Il bastone l’ha tenuto, per indicare.", $"{a.name} sta bene. La cicatrice la fa vedere solo a chi la chiede, e a chi non la chiede."), a); a.hurtUntil = t.day; }),
                (a.bound ? 0 : 0.1 + (a.Old ? 0.2 : 0), () => { var d = t.Tell("morte", 9, tr.cause, $"La ferita di {a.name} sembrava niente. Poi è venuta la febbre, e in tre giorni è mort{a.O}.", a); t.Kill(a, d, Blame(t, tr, a)); }),
                (0.5, () => { var d = t.Tell("cicatrice", 3, tr.cause, $"{a.name} è guarit{a.O}, ma la mano non si chiude più bene. Dice che era l’altra, quella buona.", a); t.Leave(a, Mark.Vice, null, d); })
            };
            var healer = t.people.FirstOrDefault(p => p != a && t.Free(p) && (p.job == "erborista" || p.job.StartsWith("sacerdot"))) ?? t.people.FirstOrDefault(p => p != a && t.Free(p) && p.cls == "chierico");
            if (healer != null)
                l.Add((3, () =>
                {
                    var d = t.Tell("cura", 2, tr.cause, t.Say(f, $"{healer.name} ha ricucito {a.name}. Ha usato il filo buono, e lo ha fatto notare.", $"{healer.name} ha curato {a.name} con qualcosa che non ha voluto descrivere.", $"{healer.name} ha rimesso in piedi {a.name}. Ha detto “poteva andare peggio”, e ha spiegato come.", $"{healer.name} ha messo le mani su {a.name} e ha pregato. Per sicurezza ha usato anche l’ago."), healer, a);
                    a.hurtUntil = t.day;
                    t.Warm(a, healer, 3);
                    if (a.money >= 10) t.Pay(a, healer, 10);
                    else t.Leave(a, Mark.Debt, healer, d, 90, 10);
                    t.Leave(a, Mark.Thanks, healer, d, 50);
                }));
            return l;
        }

        /// <summary>Chi l'ha ferito, se è stato qualcuno.</summary>
        private static Person Blame(Town t, Trace tr, Person hurt)
        {
            var d = t.deeds[tr.cause];
            return d.kind == "rissa" || d.kind == "duello" || d.kind == "agguato" ? d.cast.Select(t.Get).FirstOrDefault(p => p != hurt && !p.dead) : null;
        }

        // ---------------------------------------------------------------- le persone, da sole

        /// <summary>I fatti che non vengono da niente: pochi, perché le storie lunghe nascono dagli strascichi.</summary>
        private static void Spontaneous(Town t, Person a)
        {
            var f = t.Dice(a, 7);
            var poor = a.money < 8;
            // Quanto è facile, ogni giorno, e cosa succede.
            var all = new List<(double, Act)>
            {
                (poor ? W(a, 0.0015, (Trait.Avido, 0.003), (Trait.Bugiardo, 0.003), (Trait.Leale, -0.0015), (Trait.Devoto, -0.001)) : W(a, 0.0001, (Trait.Avido, 0.0012)) + (a.cls == "ladro" ? 0.0008 : 0), () =>
                {
                    if (Rich(t, a, f) is { } b) Steal(t, a, b, -1, f, "");
                }),
                (poor ? 0.005 : a.desire == Desire.Ricchezza ? 0.0012 : 0, () =>
                {
                    if (!(Rich(t, a, f) is { } b)) return;
                    var sum = 15 + f.Range(0, 20);
                    var d = t.Tell("prestito", 3, -1, $"{b.name} ha prestato {sum} monete {a.Ad}. " + (poor ? $"{a.name} ha ringraziato guardando per terra." : $"{a.name} ha un’idea per farle diventare il doppio."), a, b);
                    t.Pay(b, a, sum);
                    t.Leave(a, Mark.Debt, b, d, 120, sum + 4);
                }),
                (!a.Taken ? a.desire == Desire.Amore ? 0.007 : 0.0022 : a.Is(Trait.Leale) ? 0 : 0.0004, () =>
                {
                    if (f.One(t.Around(a).Where(p => a.Feels(p) >= 1 && Settlers.Suits(a, p)).Select(p => (a.Feels(p) * (p.Taken ? 0.15 : 1), p))) is { } b) Smitten(t, a, b, -1, f);
                }),
                (W(a, 0.0015, (Trait.Iracondo, 0.004)), () =>
                {
                    if (!(f.One(t.Around(a).Where(p => a.Feels(p) <= 0).Select(p => (1.0 - a.Feels(p), p))) is { } b)) return;
                    var d = t.Tell("lite", 3, -1, $"{a.name} e {b.name} hanno litigato per " + t.Say(f, "un confine di due spanne", "una capra che non è di nessuno dei due", "come si chiamava la nonna di un altro", "un secchio prestato tre anni fa", "chi doveva salutare per primo", "l’ombra di un albero", "una ricetta", "un complimento venuto male") + ".", a, b);
                    t.Warm(a, b, -4);
                    t.Leave(b, Mark.Wrong, a, d, 60, 2);
                }),
                (W(a, 0.0008, (Trait.Avido, 0.001), (Trait.Allegro, 0.001)), () =>
                {
                    if (!(Anyone(t, a, f, p => p.money > 10) is { } b)) return;
                    var (win, lose) = f.Chance(0.5) ? (a, b) : (b, a);
                    var sum = 10 + f.Range(0, 25);
                    var d = t.Tell("gioco", 3, -1, t.Say(f, $"{a.name} e {b.name} hanno giocato ai dadi fino al mattino. {win.name} ha vinto {sum} monete. {lose.name} ha perso anche il cappello.", $"{a.name} e {b.name} hanno scommesso {sum} monete su una corsa di lumache. La lumaca di {win.name} ha vinto, dopo cena.", $"{win.name} ha vinto {sum} monete a {lose.name}. {lose.name} ha chiesto di rivedere i dadi, e poi le mani."), a, b);
                    var paid = Math.Min(sum, lose.money);
                    t.Pay(lose, win, paid);
                    if (paid < sum) t.Leave(lose, Mark.Debt, win, d, 100, sum - paid);
                    else if (lose.Is(Trait.Iracondo) || lose.Is(Trait.Orgoglioso)) t.Leave(lose, Mark.Wrong, win, d, 60, 2);
                }),
                (W(a, 0.0008, (Trait.Generoso, 0.004), (Trait.Devoto, 0.001), (Trait.Avido, -0.0008)), () =>
                {
                    if (!(Anyone(t, a, f, p => p.money < 10 || p.hurtUntil > t.day || p.Has(Mark.Grief) != null) is { } b)) return;
                    var d = t.Tell("aiuto", 3, -1, t.Say(f, $"{a.name} ha lasciato un cesto davanti alla porta di {b.name}. Ha bussato ed è scappat{a.O}, ma non è veloce.", $"{a.name} ha cucinato troppo, e ha portato il resto {b.Ad}. Cucina troppo tutti i giorni, da quando {b.name} sta male."), a, b);
                    t.Pay(a, b, 6);
                    t.Warm(a, b, 3);
                    t.Leave(b, Mark.Thanks, a, d);
                }),
                (Settlers.Pay(a) >= 3 ? W(a, 0.0009, (Trait.Orgoglioso, 0.0008)) : 0, () =>
                {
                    var d = t.Tell("capolavoro", 4, -1, t.Say(f, $"{a.name}, {a.job}, ha finito il lavoro più bello della sua vita. Lo ha guardato tutta la notte, in caso cambiasse.", $"{a.name}, {a.job}, ha fatto una cosa che non sapeva di saper fare. Sono venuti a vederla da due valli."), a);
                    a.money += 30;
                    t.Leave(a, Mark.Glory, null, d, 60);
                }),
                (a.desire == Desire.Gloria || a.desire == Desire.Partire ? 0.004 : a.desire == Desire.Sapere ? 0.0015 : W(a, a.Veteran ? 0.0012 : 0.0002, (Trait.Coraggioso, 0.001), (Trait.Curioso, 0.001)), () =>
                {
                    var d = t.Tell("voglia", 2, -1, t.Say(f, a.Veteran ? $"{a.name} ha riaperto la cassa in fondo al letto. Dentro c’è ancora tutto: la lama, la corda, le cattive abitudini." : $"{a.name} dorme con gli stivali, in caso qualcuno passi a chiamar{a.E("lo", "la")}.", $"{a.name} ha comprato una mappa. Metà è cancellata, ed è la metà che gli interessa.", $"{a.name} ha tirato fuori lo zaino, per vedere se ci sta ancora tutto.", $"{a.name} ha chiesto a un viandante quanto manca al mare. Il viandante non lo sapeva, ma ha mentito bene.").Replace("gli interessa", a.E("gli interessa", "le interessa")), a);
                    t.Leave(a, Mark.Restless, null, d);
                }),
                (a.desire == Desire.Comando && a.id != t.chief ? 0.004 : 0, () =>
                {
                    var d = t.Tell("ambizione", 3, -1, t.Say(f, $"{a.name} ha cominciato a chiedere alla gente come sta. Prende appunti.", $"{a.name} ha riparato la panca della piazza. Ci ha inciso il suo nome, piccolo, in alto, tre volte."), a);
                    t.Leave(a, Mark.Ambition, null, d, 100);
                }),
                (a.Old ? 0.0012 : 0.0005, () =>
                {
                    var d = t.Tell("malattia", 4, -1, $"{a.name} si è ammalat{a.O}. Dice che è l’aria, ma l’aria la respirano tutti.", a);
                    Hurt(t, a, d, 20);
                }),
                (Mate(t, a) != null ? (a.desire == Desire.Famiglia ? 0.016 : 0.008) * Cradles : 0, () =>
                {
                    if (Mate(t, a) is { } b && a.KinOf(b) == Kin.Spouse && t.Free(b) && a.female != b.female && (a.female ? a : b) is { Old: false } m && m.Has(Mark.Expecting) == null)
                    {
                        var d = t.Tell("attesa", 4, -1, $"{a.name} e {b.name} aspettano un figlio. {m.name} ha già scelto il nome. {(m == a ? b : a).name} pure, ma un altro.", a, b);
                        t.Leave(m, Mark.Expecting, m == a ? b : a, d, 400, f.Range(180, 240));
                    }
                }),
                (a.desire == Desire.Ricchezza && a.money >= 180 ? 0.05 : a.desire == Desire.Amore && Mate(t, a) is { } w && a.KinOf(w) == Kin.Spouse ? 0.05 : a.desire == Desire.Sapere && a.level >= 5 ? 0.02 : 0, () => Fulfil(t, a, null, f))
            };
            var roll = f.NextDouble();
            foreach (var (rate, act) in all)
                if ((roll -= Math.Max(0, rate) * SeedRate) < 0)
                {
                    if (t.Now(f, 0.8)) act();
                    return;
                }
        }

        /// <summary>Quanto è facile che una coppia aspetti un figlio: così ne nascono circa tre all’anno ogni trenta abitanti.</summary>
        public static double Cradles = 0.4;
        /// <summary>Alza o abbassa tutto quello che nasce da solo.</summary>
        public static double SeedRate = 1;

        /// <summary>Ha avuto quello che voleva. Dura poco: subito dopo vuole altro.</summary>
        private static void Fulfil(Town t, Person a, Deed why, Fate f)
        {
            var had = a.desire;
            var next = (Desire)f.Range(0, 8);
            if (next == had) next = Desire.Pace;
            var got = had switch
            {
                Desire.Ricchezza => $"{a.name} ha contato le sue monete ed erano abbastanza. Le ha ricontate, e non lo erano più.",
                Desire.Amore => $"{a.name} si è svegliat{a.O} felice. Si è insospettit{a.O}.",
                Desire.Gloria => $"Un bambino ha chiesto {a.Ad} di raccontare la storia. {a.name} aspettava quella domanda da vent’anni.",
                Desire.Comando => $"{a.name} ha il posto che voleva. Ha scoperto che è scomodo, e che non lo lascerà mai.",
                Desire.Famiglia => $"{a.name} guarda chi dorme in casa sua, e parla piano. Prima urlava sempre.",
                Desire.Sapere => $"{a.name} ha capito quello che cercava nei libri. Non l’ha detto a nessuno, ma ha smesso di dormire con la luce spenta.",
                _ => $"{a.name} ha avuto quello che voleva."
            };
            a.desire = next;
            var busy = a.busyOn;
            var d = t.Tell("desiderio", 3, why?.id ?? (a.lastDeed >= 0 ? a.lastDeed : -1), got + " " + Wants(a), a);
            if (next == Desire.Partire || next == Desire.Gloria) t.Leave(a, Mark.Restless, null, d, 90);
            if (next == Desire.Comando && a.id != t.chief) t.Leave(a, Mark.Ambition, null, d, 120);
        }

        public static string Wants(Person a) => a.desire switch
        {
            Desire.Ricchezza => "Adesso vuole diventare ricc" + a.E("o.", "a."), Desire.Amore => "Adesso vuole qualcuno.", Desire.Gloria => "Adesso vuole che si ricordino di " + a.Lui + ".", Desire.Comando => "Adesso vuole comandare.",
            Desire.Famiglia => "Adesso vuole una casa piena.", Desire.Sapere => "Adesso vuole capire tutto il resto.", Desire.Partire => "Adesso vuole andarsene.", _ => "Adesso vuole solo stare in pace."
        };
    }
}
