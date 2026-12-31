using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>
    /// Gli eventi enormi: un torto che nessuno ha fermato diventa una faida tra due famiglie, un capo odiato da troppi si trova una rivolta sotto casa.
    /// Ce n'è al massimo uno alla volta, va avanti a scontri, e quando finisce il paese resta calmo per un po'.
    /// </summary>
    public static partial class Rules
    {
        /// <summary>Da quanti fatti va avanti questa storia.</summary>
        private static int Steps(Town t, int deed)
        {
            var n = 1;
            for (var d = t.deeds[deed]; d.cause >= 0; d = t.deeds[d.cause]) n++;
            return n;
        }

        private static List<Person> Side(Town t, Person a, Person foe) => new[] { a }.Concat(t.Family(a).Concat(t.people.Where(p => a.Feels(p) >= 6)).Where(p => t.Here(p) && p.Adult && p != foe && p != a && p.KinOf(foe) == Kin.None && p.Feels(foe) < 5 && p.id != t.chief).Distinct().OrderByDescending(p => a.Feels(p)).Take(4)).ToList();

        /// <summary>Chi starebbe con uno e chi con l'altro. Null se uno dei due è solo.</summary>
        private static (List<Person> a, List<Person> b)? Sides(Town t, Person a, Person b)
        {
            var (x, y) = (Side(t, a, b), Side(t, b, a));
            y.RemoveAll(x.Contains);
            return x.Count >= 2 && y.Count >= 2 && y[0] == b ? (x, y) : ((List<Person>, List<Person>)?)null;
        }

        private static List<Person> Haters(Town t, Person c) => t.Living.Where(p => p.Adult && t.Here(p) && p != c && p.Feels(c) <= -3).ToList();

        private static string Names(IEnumerable<Person> all)
        {
            var n = all.Select(p => p.name).ToList();
            return n.Count == 1 ? n[0] : string.Join(", ", n.Take(n.Count - 1)) + " e " + n[n.Count - 1];
        }

        private static void Begin(Town t, string kind, List<Person> ours, List<Person> theirs, Deed d)
        {
            var g = t.great;
            (g.on, g.kind, g.deed, g.since, g.next, g.rounds) = (true, kind, d.id, t.day, t.day + 5, 0);
            g.ours = ours.Select(p => p.id).ToList();
            g.theirs = theirs.Select(p => p.id).ToList();
            foreach (var a in ours) foreach (var b in theirs) t.Warm(a, b, -4);
        }

        private static void StartFeud(Town t, Person a, Person b, (List<Person> a, List<Person> b)? sides, int cause, Fate f)
        {
            var (x, y) = sides.Value;
            var d = t.Tell("faida", 9, cause, $"Adesso è una faida. Da una parte {Names(x)}, dall’altra {Names(y)}. " + t.Say(f, "In locanda i tavoli si sono divisi da soli.", "Quasi nessuno ricorda com’è cominciata. Tutti sanno con chi stanno."), x.Concat(y).ToArray());
            Begin(t, "faida", x, y, d);
        }

        private static void StartRevolt(Town t, Person a, Person c, int cause, Fate f)
        {
            var rebels = new[] { a }.Concat(Haters(t, c).Where(p => p != a)).Take(7).ToList();
            var loyal = new[] { c }.Concat(t.Living.Where(p => p.Adult && t.Here(p) && p != c && !rebels.Contains(p) && (p.job == "guardia" || p.Feels(c) >= 5)).Take(6)).ToList();
            var d = t.Tell("rivolta", 10, cause, $"{a.name} ha detto basta in piazza, e stavolta non era {a.E("solo", "sola")}. Con {a.Lui} ci sono {Names(rebels.Skip(1))}. Hanno chiuso la strada con i tavoli della locanda. {c.name} li ha contati dalla finestra.", rebels.Concat(loyal).ToArray());
            Begin(t, "rivolta", rebels, loyal, d);
        }

        /// <summary>L'evento enorme va avanti: ogni pochi giorni uno scontro, finché una parte cede o tutti si stancano.</summary>
        private static void Rages(Town t)
        {
            var g = t.great;
            if (t.day < g.next) return;
            var f = new Fate(t.seed, t.day, g.deed, 41);
            var ours = g.ours.Select(t.Get).Where(t.Here).ToList();
            var theirs = g.theirs.Select(t.Get).Where(t.Here).ToList();
            var revolt = g.kind == "rivolta";
            var chief = t.Get(g.theirs[0]);
            if (ours.Count == 0 || theirs.Count == 0 || revolt && !t.Here(chief) || !revolt && g.rounds >= 2 && f.Chance(0.4) || g.rounds >= 5) { End(t, f, ours, theirs, revolt); return; }
            g.rounds++;
            g.next = t.day + f.Range(4, 9);
            if (revolt && g.rounds >= 2) { Storm(t, f, ours, theirs, chief); return; }
            var (a, b) = (f.Pick(ours), f.Pick(theirs));
            var win = f.D(12) + a.Fight >= f.D(12) + b.Fight;
            var (w, l) = win ? (a, b) : (b, a);
            if (!l.bound && f.Chance(0.12))
            {
                var d = t.Tell("scontro-morte", 10, g.deed, revolt
                    ? $"Alla barricata sono volate pietre, poi lame. {l.name} è cadut{l.O} e non si è rialzat{l.O}. {w.name} guardava le proprie mani."
                    : t.Say(f, $"Si sono trovati al ponte, tutti insieme e tutti armati. {l.name} è mort{l.O}, per mano di {w.name}.", $"{l.name} è uscit{l.O} a chiudere il pollaio. {w.name} aspettava dietro al pollaio."), a, b);
                t.Kill(l, d, w);
                return;
            }
            var e = t.Tell("scontro", 6, g.deed, revolt
                ? $"{a.name} e {b.name} si sono affrontati alla barricata. {l.name} l’hanno portat{l.O} via su una porta, usata come barella."
                : t.Say(f, $"{a.name} e {b.name} si sono incrociati al mercato, e il mercato è finito prima. {l.name} zoppica.", $"Qualcuno ha dato fuoco al fienile di {l.name}. {w.name} ha portato l’acqua, ma piano.", $"Le due famiglie sono andate al pozzo alla stessa ora. {l.name} è tornat{l.O} a casa senza acqua e con un braccio rotto."), a, b);
            Hurt(t, l, e, 15);
        }

        /// <summary>Quanto vale chi si ribella recitando: sa già dove mettersi. Così la corona arriva circa due volte su tre.</summary>
        private const double Cue = 1.1;

        private static void Storm(Town t, Fate f, List<Person> ours, List<Person> theirs, Person chief)
        {
            var g = t.great;
            var lead = ours[0];
            if (ours.Sum(p => p.Fight) * (t.play.revolt == g.deed ? Cue : 0.8) + f.D(20) > theirs.Sum(p => p.Fight) + f.D(20))
            {
                var dies = f.Chance(0.35);
                var d = t.Tell("capo-caduto", 10, g.deed, dies ? $"Sono entrati in casa del capo all’alba. {chief.name} si è difes{chief.O} sul trono, ed è mort{chief.O} lì. Adesso comanda {lead.name}, e nessuno ha ancora pulito." : $"Sono entrati in casa del capo all’alba. {chief.name} è uscit{chief.O} dal retro, in camicia, e nessuno l’ha più vist{chief.O}. Adesso comanda {lead.name}.", new[] { lead, chief }.Concat(ours).ToArray());
                if (dies) t.Kill(chief, d, lead);
                else { t.Go(chief, d); t.Leave(chief, Mark.Exile, lead, d, 999, 0, lead); }
                Crown(t, lead, chief);
                if (lead.desire == Desire.Comando) Fulfil(t, lead, d, f);
                Close(t, d);
                return;
            }
            var e = t.Tell("rivolta-spenta", 9, g.deed, $"Le guardie hanno smontato la barricata tavolo per tavolo. {lead.name} è stat{lead.O} accompagnat{lead.O} alla porta di {t.name}. {chief.name} ha detto che perdona tutti gli altri, e ha chiesto i nomi.", new[] { chief, lead }.Concat(ours).ToArray());
            t.Go(lead, e);
            t.Leave(lead, Mark.Exile, chief, e, 999, 0, chief);
            foreach (var p in ours.Skip(1).Where(p => f.Chance(0.4))) t.Leave(p, Mark.Wrong, chief, e, 100, 3);
            Close(t, e);
        }

        private static void End(Town t, Fate f, List<Person> ours, List<Person> theirs, bool revolt)
        {
            var all = ours.Concat(theirs).ToArray();
            var last = t.Latest().First(d => d.id == t.great.deed || d.cause == t.great.deed).id;
            var d = t.Tell(revolt ? "rivolta-finita" : "faida-finita", 7, last, revolt
                ? "La rivolta è finita perché non c’era più contro chi farla. I tavoli sono tornati in locanda, con qualche gamba in meno."
                : ours.Count == 0 || theirs.Count == 0 ? "La faida è finita: da una parte non è rimasto nessuno. L’altra non ha festeggiato."
                : t.Say(f, $"{ours[0].name} e {theirs[0].name} si sono parlati, da una parte e dall’altra del pozzo. La faida è finita. I conti no, ma sono stanchi di farli.", "La faida è finita per stanchezza. Le due famiglie si salutano di nuovo, senza dirsi il nome."), all);
            foreach (var a in ours) foreach (var b in theirs)
            {
                t.Warm(a, b, 3);
                foreach (var (x, y) in new[] { (a, b), (b, a) })
                    foreach (var tr in x.traces.Where(z => z.about == y.id && (z.mark == Mark.Wrong || z.mark == Mark.Vengeance)).ToList()) t.Cool(x, tr);
            }
            Close(t, d);
        }

        private static void Close(Town t, Deed d)
        {
            t.great.on = false;
            t.great.ended = t.day;
            t.calmUntil = t.day + Town.Calm * 2;
        }
    }
}
