using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il sogno di chi recita la storia del Re di Cenere (<see cref="Play"/>). Non si ricorda come finisce, e lo chiede: se si fida, il finale che
    /// sente diventa il suo. Oppure la storia resta quella, e la patrona sceglie solo il nome del re.
    /// </summary>
    public static partial class Sleepers
    {
        /// <summary>Quanto si deve fidare per cambiare battuta: due domande gentili, o la promessa giusta.</summary>
        public const int Believes = 2;
        private const string Crowning = "Il re si chiama";

        /// <summary>Finali già pronti; si può anche scriverne uno.</summary>
        private static readonly string[] Ends =
        {
            "Il re si toglie la maschera, e sotto è stanco. Va a dormire.", "Il re posa la corona, chiede scusa e torna a casa.", "Il re apre la porta, e fuori non c’è nessuno. La storia finisce."
        };

        private static readonly Regex OfStory = Words(@"\b(re|storia|finale|corona|trono|sipario|recita|copione|spettacolo|battuta)\b");
        private static readonly Regex Closes = Words(@"finisc|finit|\bfine\b|\bmuore\b|se ne va|\bva (via|a)\b|toglie|\bposa\b|abdic|torna|nessuno|\brid(e|ono)\b|addorment|\bdorm|\bperd|\bcade\b|chiud|spegn|\bapplaud|scappa|scusa|perdona|vuot|piange|rinuncia|smette|si arrende|si alza");
        private static readonly Regex Called = Words(@"\bre\b.*(si chiama|\bè\b|\bsarà\b|diventa|\bsei\b|\bsarai\b)|(\bè\b|\bsarà\b|diventa|\bsei\b|\bsarai\b).*\bre\b|\bcorona (a|ad|di|per)\b|incorona");

        /// <summary>Recita, e stanotte la storia non l'ha ancora toccata nessuno.</summary>
        private static bool Tells(Mind m) => Rules.Recites(m.T, m.P);

        /// <summary>Come comincia il sogno di chi recita.</summary>
        private static string Opening(Mind m, SleepTalk k) =>
            k.finale.Length > 0 ? "Ancora tu. Ho provato il finale che dicevi, a bassa voce. Però la battuta vecchia mi viene prima."
            : m.T.play.crowned ? "«E il re si siede, e la città si inchina.» È già successo. Eppure ogni notte lo ripeto, e non so mai quando posso alzarmi. Tu lo sai, come finisce?"
            : "«E il re si alza, e dietro di lui la città arde.» Poi non mi ricordo. È sempre qui che mi fermo. Tu lo sai, come finisce?";

        /// <summary>Quello che la frase dice della storia: "fine", il numero di chi sarà re, o niente.</summary>
        private static string Ending(Mind m, Reading r)
        {
            if (!Tells(m) || r.Question || r.Against != null || r.Threat || !OfStory.IsMatch(r.Text)) return "";
            var who = r.Names.Find(b => b.Kind == Bubble.Person);
            if (Called.IsMatch(r.Text) && (who != null || Regex.IsMatch(r.Text, @"\b(sei|sarai)\b"))) return "p" + (who?.Who.id ?? m.P.id);
            return Closes.IsMatch(r.Text) ? "fine" : "";
        }

        /// <summary>I pezzi della storia da trascinare nella frase.</summary>
        private static IEnumerable<string> Pieces(Mind m)
        {
            if (Rules.Wakeable(m.T, m.P)) return new[] { Upright };
            if (!Tells(m)) return new string[0];
            return m.T.play.revolt < 0 ? Ends.Append(Crowning) : Ends;
        }

        /// <summary>Dopo ogni frase: se c'è un finale in ballo, lo prova. Rende la risposta, o null se la storia non c'entra.</summary>
        private static string Retell(PhaseOneState s, SleepTalk k, Mind m, string ending)
        {
            var tale = m.T.play;
            if (ending.Length == 0 && (k.finale.Length == 0 || k.trust < Believes || !Tells(m))) return null;
            var fresh = ending.Length > 0;
            if (fresh) k.finale = ending;
            if (tale.night == NightOf(s)) return fresh ? "Stanotte la storia l’ha già cambiata qualcun altro. La sento girare, di là dal muro. Domani la dico anch’io, se torni." : null;
            var king = k.finale == "fine" ? null : m.T.Get(int.Parse(k.finale.Substring(1)));
            if (king != null && (tale.revolt >= 0 || !m.T.Here(king)))
            {
                k.finale = "";
                return tale.revolt >= 0 ? "No, il re ha già un nome. L’hanno gridato in piazza." : $"{king.name} non è in paese. Un re che non c’è non lo applaude nessuno.";
            }
            if (k.trust < Believes) return king != null ? $"{king.name}? Nella mia parte c’è scritto solo «il re». Non ti conosco abbastanza da cambiare un nome." : "È un bel finale. Ma la mia battuta è un’altra, e la so benissimo. Non ti conosco abbastanza da dimenticarla.";
            k.over = true;
            k.finale = "";
            var t = Residents.Find(s, k.town);
            if (king != null)
            {
                Rules.Name(m.T, king, NightOf(s));
                s.notes.Add($"A {m.T.name} la storia continua, ma il re adesso ha un nome: {king.name}. L’hai scelto tu");
                return king == m.P ? "Io? Il re sono io? Allora ecco perché avevo la corona in tasca. Pensavo fosse cenere." : $"{king.name}. «E {king.name} si alza, e la città arde.» Sì. Adesso suona giusto. Domani lo dico agli altri.";
            }
            Rules.Rewrite(m.T, m.P, NightOf(s));
            Truces.Break(s, Rivals.Ash, k.town);
            var left = Rules.Endings - tale.changed.Count;
            s.notes.Add($"{m.P.name}, a {m.T.name}, ha sognato un altro finale. " + (left > 0 ? $"Perché giri da solo ne {(left == 1 ? "serve ancora uno" : "servono ancora " + left)}" : "Adesso gira da solo"));
            return "Finisce così? Così piccolo? Mi piace. Non devo bruciare niente. Domani lo racconto, piano, a qualcuno che non recita bene.";
        }
    }
}
