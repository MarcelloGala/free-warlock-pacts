using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Un guaio vero di qualcuno, che può finire su un foglio in bacheca: chi chiede aiuto, chi c'è dietro, e un terzo se c'entra.</summary>
    public sealed class Trouble
    {
        public const string Theft = "vita-furto", Missing = "vita-scomparso", Threat = "vita-minaccia", Blood = "vita-vendetta", Murder = "vita-delitto", Debt = "vita-debito", Well = "vita-pozzo", Bread = "vita-pane", Lines = "vita-battuta", Stone = "vita-statua";

        /// <summary>Viene dal Divoratore: ce n'è uno solo per volta, e finché dura qualcuno riappende il foglio.</summary>
        public static bool OfHim(string kind) => kind == Well || kind == Bread;

        public string Kind;
        public Person Giver, Other, Third;
        public Deed Deed;
        /// <summary>Monete, se è una faccenda di monete.</summary>
        public int Sum;
    }

    /// <summary>Il ponte con le missioni: quali guai si possono mettere in mano a un gruppo, e cosa resta in paese dopo ogni finale.</summary>
    public static partial class Rules
    {
        /// <summary>Le minacce che si sanno combattere davvero.</summary>
        public static bool Fightable(Threat th) => th.leader >= 0 || th.the.StartsWith("i lupi") || th.the.StartsWith("i briganti") || th.the.StartsWith("i morti");

        private static bool Asks(Town t, Person p) => t.Here(p) && p.Adult && !p.guest && !t.still.Holds(p.id);

        /// <summary>I guai aperti adesso, uno per ogni finale possibile della gente: se ne sono occupati da soli, non c'è più.</summary>
        public static List<Trouble> Troubles(Town t)
        {
            var all = new List<Trouble>();
            foreach (var p in t.people.Where(p => Asks(t, p)))
            foreach (var tr in p.traces)
            {
                Person about = t.Get(tr.about), other = t.Get(tr.other);
                var deed = t.deeds[tr.cause];
                switch (tr.mark)
                {
                    case Mark.Robbed when deed.kind == "furto" && t.Here(other) && !other.guest:
                        all.Add(new Trouble { Kind = Trouble.Theft, Giver = p, Other = other, Deed = deed, Sum = Math.Max(8, tr.amount) });
                        break;
                    case Mark.Mystery when about.dead && t.Here(other) && !other.guest:
                        all.Add(new Trouble { Kind = Trouble.Murder, Giver = p, Other = other, Third = about, Deed = deed });
                        break;
                    case Mark.Debt when t.Here(about) && !about.guest && tr.amount >= 12:
                        all.Add(new Trouble { Kind = Trouble.Debt, Giver = about, Other = p, Deed = deed, Sum = tr.amount });
                        break;
                    case Mark.Vengeance when t.Here(about) && !about.guest:
                    // Un torto grosso, e chi l'ha subito non se lo tiene.
                    case Mark.Wrong when tr.amount >= 3 && p.Feels(about) <= -5 && t.Here(about) && !about.guest:
                        // Chiede aiuto chi vuole bene a quello che rischia; se non c'è nessuno, lui.
                        var friend = t.people.Where(x => x != p && x != about && Asks(t, x) && x.Feels(about) >= 3).OrderByDescending(x => x.Feels(about)).ThenBy(x => x.id).FirstOrDefault() ?? about;
                        if (Asks(t, friend)) all.Add(new Trouble { Kind = Trouble.Blood, Giver = friend, Other = p, Third = about, Deed = deed });
                        break;
                }
            }
            foreach (var trip in t.trips.Where(x => !x.hunt && x.back > t.day + 1))
            {
                var who = trip.who.Select(t.Get).FirstOrDefault(p => !p.dead && !p.gone && !p.guest);
                if (who == null) continue;
                var home = t.people.Where(x => Asks(t, x) && (who.KinOf(x) != Kin.None || x.Feels(who) >= 4)).OrderByDescending(x => x.KinOf(who) != Kin.None).ThenByDescending(x => x.Feels(who)).ThenBy(x => x.id).FirstOrDefault();
                if (home != null) all.Add(new Trouble { Kind = Trouble.Missing, Giver = home, Other = who, Deed = t.deeds[trip.deed] });
            }
            if (t.threatened && Fightable(t.threat) && !t.trips.Any(x => x.hunt))
            {
                var hit = t.Latest().TakeWhile(d => d.day >= t.threat.since).FirstOrDefault(d => d.kind == "attacco" && d.cast.Count > 0 && Asks(t, t.Get(d.cast[0])));
                // Il capo ci pensa da solo, o dice che ci pensa. A chiedere aiuto è chi ha più paura.
                var asks = hit != null ? t.Get(hit.cast[0]) : t.people.Where(p => p != t.Chief && Asks(t, p)).OrderByDescending(p => p.Is(Trait.Pauroso)).ThenBy(p => p.Is(Trait.Coraggioso)).ThenBy(p => p.id).FirstOrDefault();
                if (asks != null) all.Add(new Trouble { Kind = Trouble.Threat, Giver = asks, Other = t.Get(t.threat.leader), Deed = t.deeds[t.threat.deed] });
            }
            // I pozzi non li usa più nessuno: chi ha più sete di sapere, o più paura, chiede a qualcuno di scendere a guardare.
            // Se qualcuno ci è già andato e ha detto che non c'era niente, per un po' ci credono.
            if (t.blight.Stage(t.day) is Blight.Wells or Blight.Hunger && t.blight.deed >= 0 && t.blight.told >= Blight.Wells && !t.deeds[t.blight.deed].hidden)
            {
                var asks = t.people.Where(p => p != t.Chief && Asks(t, p)).OrderByDescending(p => p.Is(Trait.Curioso)).ThenByDescending(p => p.Is(Trait.Pauroso)).ThenBy(p => p.id).FirstOrDefault();
                if (asks != null) all.Add(new Trouble { Kind = Trouble.Well, Giver = asks, Deed = t.deeds[t.blight.deed] });
            }
            // Ha sognato un altro finale, e sotto casa c'è chi vuole quello di prima.
            if (t.play.On && t.Get(t.play.hunted) is { } hunted && Asks(t, hunted)) all.Add(new Trouble { Kind = Trouble.Lines, Giver = hunted, Deed = t.deeds[t.play.threat] });
            // Qualcuno si è fermato, e chi gli vuole bene ha già provato con l'acqua fredda.
            if (t.still.On && !t.still.hers && t.still.stone.Count > 0 && t.still.deed >= 0)
            {
                var asks = t.still.stopped ? t.Get(t.still.witness) : null;
                var held = t.still.stone.Select(t.Get).Where(t.Here).ToList();
                var pair = held.SelectMany(h => (asks != null ? new List<Person> { asks } : t.people).Where(p => p != h && Asks(t, p)).Select(p => (h, p))).OrderByDescending(x => x.p.KinOf(x.h) != Kin.None).ThenByDescending(x => x.p.Feels(x.h)).ThenBy(x => x.h.id).ThenBy(x => x.p.id).FirstOrDefault();
                if (pair.p != null) all.Add(new Trouble { Kind = Trouble.Stone, Giver = pair.p, Other = pair.h, Deed = t.deeds[t.still.deed] });
            }
            // Si è arresa, ma qualcuno quel pane non l'ha mangiato.
            if (t.blight.lost && !t.blight.hers && t.Get(t.blight.awake) is { } awake && Asks(t, awake)) all.Add(new Trouble { Kind = Trouble.Bread, Giver = awake, Deed = t.deeds[t.blight.deed] });
            return all;
        }

        /// <summary>
        /// Il gruppo ha finito il lavoro: quello che è successo entra nella vita del paese, e da lì va avanti da solo.
        /// I primi due finali aggiustano, a modo loro; il terzo è quello della patrona, e lascia qualcosa che deve ancora crescere.
        /// </summary>
        /// <param name="party">Come li chiama la gente: "Fosco e gli altri".</param>
        internal static Deed Settle(Town t, Trouble x, int end, string party)
        {
            var f = new Fate(t.seed, t.day, x.Deed.id, 61);
            Person g = x.Giver, o = x.Other, z = x.Third;
            var root = x.Deed.id;
            Deed d;
            switch (x.Kind)
            {
                case Trouble.Theft:
                    g.traces.RemoveAll(r => r.mark == Mark.Robbed && r.other == o.id);
                    o.traces.RemoveAll(r => r.mark == Mark.Guilt && r.about == g.id);
                    if (end == 0)
                    {
                        d = t.Tell("scoperta", 5, root, $"{party} hanno riportato {g.Ad} la sua roba, e un nome: {o.name}.", g, o);
                        t.Pay(o, g, x.Sum);
                        t.Warm(g, o, -6);
                        Judge(t, g, o, d, f, Math.Min(50, x.Sum), "un furto");
                    }
                    else if (end == 1)
                    {
                        d = t.Tell("riparazione", 4, root, $"La roba di {g.name} è ricomparsa sulla porta. {party} dicono che si era persa. {o.name} saluta {g.name} per prim{o.O}, adesso.", g, o);
                        t.Pay(o, g, x.Sum);
                        t.Warm(o, g, 2);
                        t.Leave(o, Mark.Remorse, g, d, 40);
                    }
                    else
                    {
                        var wrong = Suspect(t, g, o, f);
                        d = t.Hide("sussurro", 5, root, $"{o.name} si è tenut{o.O} tutto, e ha scoperto che si dorme bene lo stesso." + (wrong != null ? $" {party} hanno detto {g.Ad} di chiedere {wrong.Ad}." : ""), o, g);
                        t.Leave(o, Mark.Greed, null, d, 60);
                        if (wrong == null) break;
                        d.cast.Add(wrong.id);
                        t.Warm(g, wrong, -7);
                        t.Leave(g, Mark.Wrong, wrong, d, 80, 3);
                        t.Leave(wrong, Mark.Wrong, g, d, 60, 2);
                    }
                    break;
                case Trouble.Missing:
                    var trip = t.trips.First(r => r.deed == root);
                    if (end == 0)
                    {
                        t.trips.Remove(trip);
                        foreach (var p in trip.who.Select(t.Get).Where(p => !p.dead && !p.gone)) p.awayUntil = t.day;
                        d = t.Tell("ritorno", 5, root, $"{party} hanno riportato a casa {o.name}. {g.name} ha detto che non era preoccupat{g.O}, e ha apparecchiato tre volte.", o, g);
                        t.Warm(o, g, 3);
                        t.Leave(o, Mark.Thanks, g, d);
                    }
                    else if (end == 1)
                    {
                        trip.power = Math.Max(1, trip.power - 12);
                        trip.back = Math.Min(trip.back, t.day + 4);
                        foreach (var p in trip.who.Select(t.Get)) p.awayUntil = Math.Min(p.awayUntil, trip.back + 1);
                        d = t.Tell("aiuto", 4, root, $"{party} hanno trovato {o.name} e gli hanno dato una mano. Manca poco, ha mandato a dire: finisce e torna.".Replace("gli hanno", o.E("gli hanno", "le hanno")), g);
                    }
                    else
                    {
                        d = t.Tell("partenza", 6, root, $"{party} hanno riportato {g.Ad} una lettera di {o.name}. Dice che non torna. La scrittura è la sua, le parole no.", g, o);
                        if (Suspect(t, g, o, f) is { } blamed)
                        {
                            d.text += $" {g.name} ha già deciso che la colpa è di {blamed.name}.";
                            d.cast.Add(blamed.id);
                            t.Warm(g, blamed, -7);
                            t.Leave(g, Mark.Wrong, blamed, d, 80, 4);
                        }
                        trip.who.Remove(o.id);
                        if (trip.who.Count == 0) t.trips.Remove(trip);
                        t.Go(o, d);
                        t.Leave(g, Mark.Longing, o, d, 120);
                        t.Leave(g, Mark.Vice, null, d, 60);
                    }
                    break;
                case Trouble.Threat:
                    var th = t.threat;
                    if (end == 0)
                    {
                        d = t.Tell("vittoria", 7, root, $"{Up(th.the)} non {th.V("darà", "daranno")} più fastidio a nessuno. Ci sono andati {party}, e in locanda c’è già chi dice di averli accompagnati.", g);
                        t.threatened = false;
                        if (o != null) Falls(t, o, d);
                        Mend(t);
                    }
                    else if (end == 1)
                    {
                        d = t.Tell("tregua", 5, root, $"{Up(th.the)} se ne {th.V("è andato", "sono andati", "è andata")}. {t.name} ha pagato, e adesso si litiga su chi ha pagato di più.", g);
                        t.threatened = false;
                        foreach (var p in t.Living.Where(p => p.Adult)) p.money -= Math.Min(p.money, 3);
                        if (t.Chief is { } c && Anyone(t, c, f, p => !p.guest && (p.Is(Trait.Orgoglioso) || p.Is(Trait.Avido))) is { } sour) t.Leave(sour, Mark.Wrong, c, d, 60, 2);
                    }
                    else
                    {
                        // Più forte, e più presto.
                        d = t.Hide("sussurro", 6, root, $"{Up(th.the)} {th.V("sa", "sanno")} da che parte dorme la guardia di {t.name}. Gliel’ha detto una voce.", g);
                        th.power += 4;
                        th.since = Math.Min(th.since, t.day - 18);
                        th.struck = Math.Min(th.struck, t.day - 8);
                    }
                    break;
                case Trouble.Well:
                    if (end == 0)
                    {
                        d = t.Tell(ShutDeed, 8, root, $"{party} hanno trovato il pozzo da cui si beveva {t.name}, e l’hanno chiuso. La mattina dopo l’acqua sapeva di acqua. {g.name} ne ha bevuta una brocca, e ha pianto per cortesia.", g);
                        Quench(t);
                        t.Leave(g, Mark.Glory, null, d, 50);
                    }
                    else if (end == 1)
                    {
                        d = t.Tell(ClearDeed, 5, root, $"{party} hanno trovato una sorgente buona, e {t.name} ha ripreso a bere. Il pozzo è ancora aperto. {g.name} ogni sera va a sentire se deglutisce.", g);
                        t.blight.since = Math.Min(t.day, t.blight.since + Relief);
                        t.blight.told = t.blight.Stage(t.day);
                        t.blight.deed = d.id;
                    }
                    else
                    {
                        d = t.Hide("sussurro", 6, root, $"Nel pozzo di {t.name} adesso c’è anche un filo. {party} hanno detto {g.Ad} che là sotto non c’era niente.", g);
                        t.blight.deed = d.id;
                    }
                    break;
                case Trouble.Lines:
                    var tale = t.play;
                    tale.hunted = -1;
                    if (end == 0)
                    {
                        d = t.Tell(SafeDeed, 7, root, $"{party} hanno tolto la maschera a chi aspettava sotto casa di {g.name}. Sotto c’erano tre persone qualunque, molto stanche. Per un po’ a {t.name} non brucia niente.", g);
                        tale.safe.Add(g.id);
                        if (tale.revolt < 0) tale.since = Math.Min(t.day, tale.since + Stall);
                        if (tale.revolt < 0) tale.told = Math.Min(tale.told, tale.Stage(t.day));
                        t.Leave(g, Mark.Glory, null, d, 40);
                    }
                    else if (end == 1)
                    {
                        d = t.Tell(HiddenDeed, 5, root, $"{party} hanno portato {g.name} fuori da {t.name}, sotto una coperta. Torna quando avranno smesso di cercarl{g.O}. Il finale nuovo intanto lo sanno i vicini.", g);
                        tale.safe.Add(g.id);
                        g.awayUntil = t.day + Away;
                    }
                    else
                    {
                        d = t.Hide("sussurro", 6, root, $"{g.name} è tornat{g.O} in piazza, a {t.name}, con una maschera. La battuta è quella vecchia. Il nome del re no.", g);
                        tale.changed.Remove(g.id);
                        if (tale.revolt < 0) tale.heir = g.id;
                        if (!tale.reciting.Contains(g.id)) tale.reciting.Add(g.id);
                    }
                    break;
                case Trouble.Stone:
                    var still = t.still;
                    if (end == 0)
                    {
                        d = t.Tell(LooseDeed, 7, root, $"{party} hanno preso a martellate la statua di {t.name}, in pieno giorno. {o.name} si è moss{o.O} al terzo colpo, e ha chiesto chi pagava.", g, o);
                        still.stone.Remove(o.id);
                        if (still.stopped) Crack(t, d.id);
                        else Plant(t, d, true);
                    }
                    else if (end == 1)
                    {
                        d = t.Tell(LooseDeed, 5, root, $"{party} hanno coperto gli occhi alla statua di {t.name}, giusto il tempo di portare via {o.name}. {g.name} non {o.Lo} lascia più sol{o.O}. La statua è sempre lì.", g, o);
                        still.stone.Remove(o.id);
                        still.safe.Add(o.id);
                        t.Warm(g, o, 4);
                    }
                    else
                    {
                        d = t.Hide("sussurro", 6, root, $"{o.name} si muove di nuovo, a {t.name}. Però si muove solo quando qualcosa tira.", o, g);
                        still.stone.Remove(o.id);
                        still.awake = o.id;
                        if (still.stopped)
                        {
                            still.hers = true;
                            if (still.witness >= 0 && still.witness != o.id) still.stone.Add(still.witness);
                            still.witness = o.id;
                        }
                    }
                    break;
                case Trouble.Bread:
                    if (end == 0)
                    {
                        d = t.Tell(FreedDeed, 9, root, $"{party} hanno fermato la carovana con i muli bianchi, e hanno chiuso il pozzo. La mattina dopo {t.name} si è svegliata tutta insieme, e aveva una fame terribile. Era la sua.", g);
                        Wake(t, d);
                        t.Leave(g, Mark.Glory, null, d, 50);
                    }
                    else if (end == 1)
                    {
                        d = t.Tell(GoodBreadDeed, 6, root, $"{party} hanno scambiato le ceste, e {t.name} ha mangiato pane normale. A metà pranzo qualcuno ha chiesto che giorno era. Il pozzo, là fuori, è ancora aperto.", g);
                        Quench(t);
                    }
                    else
                    {
                        d = t.Hide("sussurro", 6, root, $"Il pane di {t.name} adesso lo portano {party}. È poco, è grigio, e chi lo mangia sogna dei fili.", g);
                        (t.blight.hers, t.blight.awake, t.blight.deed) = (true, -1, d.id);
                    }
                    break;
                case Trouble.Blood:
                    o.traces.RemoveAll(r => (r.mark == Mark.Vengeance || r.mark == Mark.Wrong) && r.about == z.id);
                    if (end == 0)
                    {
                        d = t.Tell("denuncia", 5, root, $"{party} hanno preso {o.name} mentre aspettava {z.name} al buio, e l’hanno portat{o.O} dal capo. {z.name} non sapeva di essere in pericolo. Adesso lo sa.", o, z);
                        t.Warm(o, z, -4);
                        Judge(t, z, o, d, f, 40, "un agguato");
                    }
                    else if (end == 1)
                    {
                        d = t.Tell("pacieri", 5, root, $"{party} hanno fatto sedere {o.name} e {z.name} allo stesso tavolo. All’inizio le mani erano sotto. Alla fine sopra.", o, z);
                        t.Warm(o, z, 7);
                    }
                    else if (z.bound || f.Chance(0.35))
                    {
                        d = t.Tell("agguato", 7, root, $"{o.name} ha aspettato {z.name} al buio, e qualcuno reggeva la lanterna. {z.name} se l’è cavata per un soffio.", o, z);
                        Hurt(t, z, d, 15);
                        t.Warm(o, z, -8);
                        t.Leave(z, Mark.Vengeance, o, d, 100);
                    }
                    else
                    {
                        d = t.Hide("omicidio", 10, root, $"{z.name} non è tornat{z.O} a casa. {o.name} sì, molto tardi, e si è lavat{o.O} le mani due volte. Qualcuno gli aveva retto la lanterna.".Replace("gli aveva", o.E("gli aveva", "le aveva")), o, z);
                        t.Kill(z, d, o, true);
                        t.Leave(o, Mark.Remorse, z, d);
                    }
                    break;
                case Trouble.Murder:
                    g.traces.RemoveAll(r => r.mark == Mark.Mystery && r.about == z.id);
                    if (end == 0)
                    {
                        d = t.Tell("scoperta", 7, root, $"{party} hanno detto {g.Ad} chi ha ucciso {z.name}. Il nome è {o.name}. {g.name} ha chiesto di ripeterlo, piano.", g, o);
                        t.Warm(g, o, -9);
                        if (g.Is(Trait.Vendicativo) || g.Is(Trait.Iracondo)) t.Leave(g, Mark.Vengeance, o, d, 120);
                        else Judge(t, g, o, d, f, 100, $"la morte di {z.name}");
                    }
                    else if (end == 1)
                    {
                        d = t.Tell("confessione", 7, root, $"{o.name} è andat{o.O} da {g.name} e ha detto tutto di {z.name}, da sol{o.O}. {party} aspettavano fuori." + (o.bound ? "" : $" Poi ha preso la strada, e non si è voltat{o.O}."), o, g);
                        if (o.bound) t.Leave(o, Mark.Remorse, z, d);
                        else t.Go(o, d);
                        g.traces.RemoveAll(r => r.mark == Mark.Vengeance && r.about == o.id);
                    }
                    else
                    {
                        var wrong = Suspect(t, g, o, f);
                        d = t.Hide("sussurro", 7, root, $"{o.name} adesso deve un favore a una voce." + (wrong != null ? $" {party} hanno fatto {g.Ad} un nome: {wrong.name}. Non era quello giusto." : ""), o, g);
                        if (wrong == null) break;
                        d.cast.Add(wrong.id);
                        t.Warm(g, wrong, -9);
                        t.Leave(g, Mark.Vengeance, wrong, d, 120);
                    }
                    break;
                default:
                    o.traces.RemoveAll(r => r.mark == Mark.Debt && r.about == g.id);
                    if (end == 0)
                    {
                        d = t.Tell("pignoramento", 5, root, $"{party} hanno riportato {g.Ad} le sue monete. {o.name} si è tenut{o.O} le scarpe, e solo quelle.", g, o);
                        t.Pay(o, g, x.Sum);
                        t.Warm(o, g, -7);
                        t.Leave(o, Mark.Wrong, g, d, 100, 4);
                    }
                    else if (end == 1)
                    {
                        d = t.Tell("condono", 4, root, $"{o.name} pagherà {g.name} un poco alla volta, lavorando. L’hanno scritto {party}, e nessuno ha dovuto rompere niente.", g, o);
                        t.Pay(o, g, x.Sum / 3);
                        t.Warm(o, g, 4);
                        t.Leave(o, Mark.Thanks, g, d);
                    }
                    else
                    {
                        d = t.Hide("sussurro", 5, root, $"Il debito di {o.name} l’ha comprato qualcuno che non si è mai visto. {o.name} dorme meglio, e la notte gli vengono delle idee.".Replace("gli vengono", o.E("gli vengono", "le vengono")), o, g);
                        t.Leave(o, Mark.Greed, null, d, 60);
                        t.Leave(o, Mark.Envy, g, d, 60);
                    }
                    break;
            }
            return d;
        }

        // ---------------------------------------------------------------- come va a finire

        private static readonly HashSet<string> Bad = new HashSet<string>
        {
            "lite", "rissa", "furto", "colto", "dispetto", "maldicenza", "minaccia", "pignoramento", "agguato", "omicidio", "duello-morte", "faida", "scontro", "scontro-morte", "rivolta", "bando", "giuramento", "attacco",
            "battaglia-persa", "vizio", "tradimento", "accusa", "fuga", "divieto", "capo-caduto", "morte", "partenza", "caduto", "duello", "ricatto", "bestie", "pozzi", "fame", "arresa", "battute", "incendio", "incoronato", "zittito", "maschere", "statua", "gesti", "fermo", "tutti-fermi"
        };

        private static readonly HashSet<string> Good = new HashSet<string>
        {
            "pace", "perdono", "dono", "confessione", "pacieri", "scuse", "conforto", "aiuto", "riparazione", "saldo", "condono", "matrimonio", "rinuncia", "smette", "vittoria", "battaglia-vinta", "impresa", "riscatto", "ritorno",
            "faida-finita", "scoperta", "resa", "pozzo-chiuso", "acqua-buona", "pane-fermato", "pane-buono", "grano", "altro-finale", "storia-finita", "maschere-cacciate", "in-salvo", "statua-rotta", "sciolto"
        };

        /// <summary>Tutto quello che è nato da un fatto, in ordine di tempo, lui escluso.</summary>
        public static List<Deed> Grown(Town t, int deed)
        {
            var inside = new HashSet<int> { deed };
            return t.deeds.Skip(deed + 1).Where(d => inside.Contains(d.cause) && inside.Add(d.id)).ToList();
        }

        /// <summary>Quanto male e quanto bene c'è in questi fatti, pesati.</summary>
        public static (int bad, int good) Weigh(IEnumerable<Deed> deeds)
        {
            int bad = 0, good = 0;
            foreach (var d in deeds)
                if (Bad.Contains(d.kind)) bad += d.weight;
                else if (Good.Contains(d.kind)) good += d.weight;
            return (bad, good);
        }
    }
}
