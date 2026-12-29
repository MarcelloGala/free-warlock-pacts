using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>I sussurri della patrona nel sogno di uno qualunque: una spinta sola, poi fa tutto la gente.</summary>
    public static class Whispers
    {
        public const string Leave = "parti", Suspect = "sospetta", Take = "prendi", Want = "desidera", Rule = "comanda", Recall = "ricorda";
        public static readonly IReadOnlyList<string> All = new[] { Leave, Suspect, Take, Want, Rule, Recall };

        /// <summary>Di chi parla il sussurro: per il sospetto l'amico più caro, per il desiderio chi farebbe più danni. Null se non serve o non c'è.</summary>
        public static Person Target(Town t, Person a, string whisper) => whisper switch
        {
            Suspect => t.people.Where(p => p != a && p.Adult && t.Here(p)).OrderByDescending(p => a.Feels(p)).ThenBy(p => p.id).FirstOrDefault(),
            Want => t.people.Where(p => t.Here(p) && Settlers.Suits(a, p)).OrderByDescending(p => p.Taken).ThenByDescending(p => a.Feels(p)).ThenBy(p => p.id).FirstOrDefault(),
            Recall => Ember(a) is { } e ? t.Get(e.about) : null,
            _ => null
        };

        /// <summary>La brace più calda di uno: quella che, a soffiarci, riprende. Null se non ne ha.</summary>
        public static Trace Ember(Person a) => a.embers.Where(e => e.about >= 0).OrderByDescending(e => e.mark == Mark.Vengeance).ThenByDescending(e => e.amount).ThenByDescending(e => e.until).FirstOrDefault();

        /// <summary>Sussurra. Null se non si può: è un bambino, non c'è, è già il capo, non c'è nessuno di cui parlare.</summary>
        public static Deed Send(Town t, Person a, string whisper)
        {
            var b = Target(t, a, whisper);
            if (!t.Here(a) || !a.Adult || (whisper == Suspect || whisper == Want || whisper == Recall) && !t.Here(b) || whisper == Rule && t.chief == a.id) return null;
            var ember = whisper == Recall ? Ember(a) : null;
            var d = t.Hide("sussurro", 5, ember?.cause ?? -1, whisper switch
            {
                Leave => $"Nel sonno {a.name} sente una voce: “Qui sei già tutto quello che sarai. Parti”.".Replace("tutto quello", a.E("tutto quello", "tutta quella")),
                Suspect => $"Nel sonno {a.name} sente una voce: “{b.name} ride di te, quando esci dalla stanza”. Non è vero.",
                Take => $"Nel sonno {a.name} sente una voce: “Agli altri non serve. A te sì. Prendilo”.",
                Want => $"Nel sonno {a.name} vede {b.name}, e una voce dice: “Guardal{b.O} bene. Domani guardal{b.O} ancora”.",
                Recall => $"Nel sonno {a.name} rivede {b.name}, e quel giorno. Una voce dice: “Avevi già dimenticato? Io no”.",
                _ => $"Nel sonno {a.name} è sedut{a.O} al posto del capo, e una voce dice: “Vedi? Ti sta giusto”."
            }, a, b);
            switch (whisper)
            {
                case Leave: t.Leave(a, Mark.Restless, null, d, 90); break;
                case Suspect: t.Warm(a, b, -9); t.Leave(a, Mark.Wrong, b, d, 90, 4); break;
                case Take: t.Leave(a, Mark.Greed, null, d, 90); break;
                case Want: t.Leave(a, Mark.Love, b, d, 90); break;
                case Recall:
                    // Riprende da dove si era spento, e un po’ più forte.
                    a.embers.Remove(ember);
                    if (ember.mark == Mark.Wrong || ember.mark == Mark.Vengeance || ember.mark == Mark.Envy) t.Warm(a, b, -7);
                    t.Leave(a, ember.mark, b, d, 90, ember.amount + 2, t.Get(ember.other));
                    break;
                default: a.desire = Desire.Comando; t.Leave(a, Mark.Ambition, null, d, 120); break;
            }
            return d;
        }
    }
}
