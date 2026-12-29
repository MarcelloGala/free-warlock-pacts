using System;
using System.Linq;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Quello che uno fa da sveglio perché gliel'ha chiesto una voce nel sonno (vedi PhaseOne/Sleepers): un fatto come gli altri, che poi cresce da solo.</summary>
    public static partial class Rules
    {
        /// <summary>Lo fa davvero. Il fatto che ne nasce è quello da cui partono le conseguenze.</summary>
        /// <param name="act">Cosa fa, come in Sleepers.Acts.</param>
        /// <param name="b">Verso chi, o null se è un luogo o una cosa.</param>
        /// <param name="the">Il luogo o la cosa, con l'articolo: "il mulino"; vuoto se è una persona sola.</param>
        /// <param name="well">Va come doveva andare.</param>
        internal static Deed Obey(Town t, Person a, string act, Person b, string the, bool well)
        {
            var f = new Fate(t.seed, t.day, a.id, 67);
            var The = the.Length > 0 ? Up(the) : "";
            Deed d;
            switch (act)
            {
                case "uccidi":
                    if (well && !b.bound)
                    {
                        d = t.Hide("omicidio", 10, -1, $"{a.name} è tornat{a.O} a casa e si è lavat{a.O} le mani due volte. {b.name}, quella mattina, non ha aperto la porta.", a, b);
                        t.Kill(b, d, a, true);
                        t.Leave(a, Mark.Remorse, b, d);
                        return d;
                    }
                    d = t.Tell("agguato", 7, -1, $"{a.name} era al buio, davanti al letto di {b.name}, e gli tremava la mano. {b.name} si è svegliat{b.O} e ha urlato.".Replace("gli tremava", a.E("gli tremava", "le tremava")), a, b);
                    t.Warm(a, b, -8);
                    t.Leave(b, Mark.Vengeance, a, d, 100);
                    return d;
                case "affronta":
                    if (!well)
                    {
                        d = t.Tell("lite", 4, -1, $"{a.name} ha affrontato {b.name} davanti a tutti, e a metà frase ha dimenticato perché.", a, b);
                        t.Warm(a, b, -3);
                        t.Leave(a, Mark.Wrong, b, d, 70, 2);
                        return d;
                    }
                    d = t.Tell("lite", 5, -1, $"{a.name} ha detto a {b.name} tutto quello che pensava da anni. Ce n’era per un’ora.".Replace($"a {b.name}", b.Ad), a, b);
                    t.Warm(a, b, -6);
                    t.Leave(b, Mark.Wrong, a, d, 90, 4);
                    t.Leave(a, Mark.Wrong, b, d, 60, 3);
                    return d;
                case "caccia":
                    if (well && !b.bound && t.chief != b.id)
                    {
                        d = t.Tell("partenza", 6, -1, $"{b.name} ha fatto i bagagli prima di pranzo. {a.name} l’ha guardat{b.O} andare via dalla finestra, e ha chiuso le tende.", b, a);
                        t.Go(b, d);
                        foreach (var x in t.people.Where(x => t.Here(x) && x != a && x.Adult && x.Feels(b) >= 5).OrderByDescending(x => x.Feels(b)).ThenBy(x => x.id).Take(2)) t.Leave(x, Mark.Wrong, a, d, 90, 4);
                        return d;
                    }
                    d = t.Tell("lite", 5, -1, $"{a.name} ha detto a {b.name} di andarsene. {b.name} non si è moss{b.O}, e metà paese gli ha dato ragione.".Replace($"a {b.name}", b.Ad).Replace("gli ha dato", b.E("gli ha dato", "le ha dato")), a, b);
                    t.Warm(a, b, -7);
                    t.Leave(b, Mark.Wrong, a, d, 90, 4);
                    return d;
                case "ruba" when b != null:
                    if (well)
                    {
                        var take = Math.Min(b.money, 20 + f.Range(0, 20));
                        d = t.Hide("furto", 5, -1, $"{a.name} è entrat{a.O} in casa di {b.name} e ha preso {(the.Length > 0 ? the : "quello che c’era nel cassetto")}. Sapeva già quale asse scricchiola.", a, b);
                        t.Pay(b, a, take);
                        t.Leave(b, Mark.Robbed, null, d, 80, Math.Max(12, take), a);
                        t.Leave(a, Mark.Guilt, b, d, 90, take);
                        return d;
                    }
                    d = t.Tell("colto", 5, -1, $"{a.name} aveva già le mani nel cassetto di {b.name}, quando una voce ha detto: “Buonasera”.", a, b);
                    t.Warm(a, b, -6);
                    Judge(t, b, a, d, f, 25, "un furto");
                    return d;
                case "segui" when b != null:
                    if (well)
                    {
                        d = t.Hide("pedinamento", 4, -1, $"{a.name} ha seguito {b.name} per tutta la sera, e ha visto una cosa che non doveva vedere. {b.name} non lo sa ancora.", a, b);
                        t.Warm(a, b, -4);
                        t.Leave(a, Mark.Wrong, b, d, 80, 4);
                        return d;
                    }
                    d = t.Tell("lite", 3, -1, $"{b.name} si è voltat{b.O}, e dietro c’era {a.name}. {a.name} ha detto che passava di lì. Era la quinta volta.", a, b);
                    t.Leave(b, Mark.Wrong, a, d, 60, 2);
                    return d;
                case "parla":
                    if (well)
                    {
                        d = t.Tell("conforto", 4, -1, $"{a.name} è andat{a.O} da {b.name} e hanno parlato fino a tardi. {b.name} è tornat{b.O} a dormire con un’idea che non era sua.", a, b);
                        t.Warm(a, b, 6);
                        foreach (var (x, y) in new[] { (a, b), (b, a) }) x.traces.RemoveAll(r => (r.mark == Mark.Wrong || r.mark == Mark.Vengeance) && r.about == y.id);
                        t.Leave(b, Mark.Thanks, a, d);
                        return d;
                    }
                    d = t.Tell("lite", 3, -1, $"{a.name} ha parlato con {b.name}, ma le parole sono uscite storte. {b.name} ha capito il contrario.", a, b);
                    t.Warm(a, b, -4);
                    t.Leave(b, Mark.Wrong, a, d, 60, 2);
                    return d;
                case "regala":
                    if (well)
                    {
                        d = t.Tell("dono", 4, -1, $"{a.name} ha lasciato {(the.Length > 0 ? the : "un regalo")} davanti alla porta di {b.name}. C’è stato un silenzio lungo, poi un sorriso.", a, b);
                        t.Warm(a, b, 6);
                        t.Leave(b, Mark.Thanks, a, d);
                        return d;
                    }
                    d = t.Tell("equivoco", 3, -1, $"Il regalo di {a.name} per {b.name} è finito alla porta sbagliata. Chi l’ha aperto ha frainteso, e {b.name} ha saputo tutto da altri.", a, b);
                    t.Warm(a, b, -3);
                    return d;
                case "vai" when b != null:
                    if (well)
                    {
                        d = t.Tell("conforto", 3, -1, $"{a.name} ha bussato alla porta di {b.name} senza sapere bene perché. {b.name} aveva bisogno di qualcuno, e non lo sapeva nemmeno {b.Lui}.", a, b);
                        t.Warm(a, b, 5);
                        t.Leave(b, Mark.Thanks, a, d);
                        return d;
                    }
                    d = t.Tell("visita", 2, -1, $"{a.name} ha bussato alla porta di {b.name} a un’ora in cui non si bussa.", a, b);
                    t.Warm(a, b, -2);
                    return d;
                case "vai":
                    if (well)
                    {
                        // Lì c'è qualcun altro che non dormiva.
                        var other = Anyone(t, a, f, p => p.KinOf(a) == Kin.None);
                        d = t.Tell("conforto", 3, -1, other == null ? $"{a.name} è andat{a.O} a vedere {the} di notte, e ha trovato quello che non cercava: silenzio." : $"{a.name} è andat{a.O} a vedere {the} di notte. C’era già {other.name}. Sono rimasti lì a parlare fino all’alba.".Replace("rimasti", a.female && other.female ? "rimaste" : "rimasti"), a, other);
                        if (other == null) return d;
                        t.Warm(a, other, 6);
                        t.Leave(a, Mark.Thanks, other, d);
                        return d;
                    }
                    return t.Tell("visita", 2, -1, $"{a.name} è andat{a.O} a vedere {the} di notte, ha aspettato un’ora al freddo ed è tornat{a.O} con il raffreddore.", a);
            }
            // Un luogo o una cosa. A rimetterci è qualcuno che non c'entra.
            var hurt = Anyone(t, a, f, p => a.KinOf(p) == Kin.None);
            if (!well)
            {
                d = t.Tell("colto", 5, -1, act switch
                {
                    "brucia" => $"{a.name} era lì con la torcia in mano, davanti a due vicini. La fiamma si è spenta subito, le voci no.",
                    "ruba" => $"{a.name} aveva già le mani su {the}, quando una voce ha detto: “Buonasera”.".Replace("su " + the, On(the)),
                    "nascondi" => $"{a.name} ha nascosto {the} così bene che non se lo ricorda più. Adesso scava nell’orto degli altri, di notte.",
                    "segui" => $"{a.name} ha passato la notte a sorvegliare {the}. Dalla finestra di fronte, qualcuno sorvegliava {a.name}.",
                    _ => $"{a.name} ha aperto {the}, ma la serratura ha fatto rumore. Si è accesa una finestra, poi un’altra."
                }, a);
                if (hurt != null && act == "brucia") t.Leave(hurt, Mark.Wrong, a, d, 80, 4);
                return d;
            }
            d = t.Hide(act == "brucia" ? "dispetto" : act == "ruba" ? "furto" : "sussurro", act == "brucia" ? 6 : 4, -1, act switch
            {
                "brucia" => $"Il fumo si è visto da tutta {t.name}. {The}: ne resta un angolo. {a.name} è stat{a.O} tra i primi a portare l’acqua.",
                "ruba" => $"{The} ha cambiato tasca. Nessuno se n’è accorto fino a sera, e {a.name} ha aiutato a cercare.".Replace("ha cambiato", the.StartsWith("le ") || the.StartsWith("i ") || the.StartsWith("gli ") ? "hanno cambiato" : "ha cambiato"),
                "nascondi" => $"{a.name} ha nascosto {the} dove non guarderà nessuno. In paese hanno già cominciato a cercare, dalla persona sbagliata.",
                "segui" => $"{a.name} ha sorvegliato {the} per una notte intera, e adesso sa chi ci passa quando non dovrebbe.",
                _ => $"{a.name} ha aperto {the} ed è tornat{a.O} a dormire. Qualcosa è entrato, senza rumore."
            }, a);
            if (act == "brucia" && t.broken.Length == 0) (t.broken, t.brokenUntil, t.brokenBy) = (the, t.day + 5, d.id);
            if (hurt == null) return d;
            d.cast.Add(hurt.id);
            if (act == "segui" || act == "nascondi")
            {
                // Una voce che gira finisce sempre addosso a qualcuno.
                var wrong = Suspect(t, hurt, a, f);
                if (wrong == null || wrong == hurt) return d;
                d.text += $" {hurt.name} dice che c’entra {wrong.name}.";
                d.cast.Add(wrong.id);
                t.Warm(hurt, wrong, -6);
                t.Leave(hurt, Mark.Wrong, wrong, d, 80, 4);
                return d;
            }
            d.text += act == "apri" ? $" {hurt.name} ha trovato il cassetto vuoto." : $" {hurt.name} ci ha rimesso più di tutti.";
            var lost = Math.Min(hurt.money, 25);
            hurt.money -= lost;
            t.Leave(hurt, Mark.Robbed, null, d, 80, Math.Max(12, lost), a);
            t.Leave(a, Mark.Guilt, hurt, d, 90, lost);
            return d;
        }

        private static string On(string the) => the.StartsWith("il ") ? "sul " + the.Substring(3) : the.StartsWith("la ") ? "sulla " + the.Substring(3) : the.StartsWith("le ") ? "sulle " + the.Substring(3)
            : the.StartsWith("i ") ? "sui " + the.Substring(2) : the.StartsWith("gli ") ? "sugli " + the.Substring(4) : the.StartsWith("l’") ? "sull’" + the.Substring(2) : "su " + the;

        /// <summary>La voce paga il suo debito: quello che uno voleva comincia ad arrivare. A modo suo.</summary>
        /// <param name="loved">Chi doveva accorgersi di lui, se voleva amore.</param>
        internal static Deed Grant(Town t, Person a, Desire what, Person loved, Deed why)
        {
            Deed Gift(string text, params Person[] with) => t.Hide("sussurro", 2, why.id, text, with.Prepend(a).ToArray());
            Deed d;
            switch (what)
            {
                case Desire.Ricchezza:
                    a.money += 40;
                    return Gift($"{a.name} ha trovato quaranta monete dentro uno stivale. Lo stivale non era suo, le monete adesso sì.");
                case Desire.Amore when loved != null && t.Here(loved):
                    d = Gift($"{loved.name} ha sognato {a.name}, e la mattina {a.Lo} ha salutat{a.O} per nome.", loved);
                    t.Warm(a, loved, 6);
                    t.Leave(loved, Mark.Love, a, d, 90);
                    return d;
                case Desire.Gloria:
                    d = Gift($"In locanda qualcuno canta una canzone su {a.name}. Nessuno ricorda chi l’ha scritta.");
                    t.Leave(a, Mark.Glory, null, d, 60);
                    return d;
                case Desire.Comando:
                    d = Gift($"{a.name} ha ricominciato a guardare la sedia del capo. Adesso è la sedia che guarda {a.Lui}.");
                    t.Leave(a, Mark.Ambition, null, d, 120);
                    return d;
                case Desire.Famiglia:
                    foreach (var x in t.Family(a).Where(t.Here).ToList()) t.Warm(a, x, 4);
                    return Gift($"A casa di {a.name} si è riso a tavola. {a.name} ha guardato sotto il tavolo, per sicurezza.");
                case Desire.Sapere:
                    a.xp += 60;
                    return Gift($"{a.name} si è svegliat{a.O} sapendo una parola che non esiste più. La ripete piano, e le candele si piegano.");
                case Desire.Partire:
                    d = Gift($"Sotto il cuscino di {a.name} c’era una mappa. La strada disegnata comincia dalla sua porta.");
                    t.Leave(a, Mark.Restless, null, d, 90);
                    return d;
                case Desire.Pace:
                    a.traces.RemoveAll(r => r.mark == Mark.Wrong || r.mark == Mark.Vengeance || r.mark == Mark.Remorse || r.mark == Mark.Grief);
                    return Gift($"{a.name} ha dormito dieci ore. Ha dimenticato qualcosa, e sta meglio senza sapere cosa.");
                default:
                    return Gift($"{a.name} aspetta ancora che qualcuno bussi. Ha cominciato a tenere due tazze sul tavolo.");
            }
        }
    }
}
