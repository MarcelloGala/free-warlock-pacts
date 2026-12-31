using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// La supplica di Fosco: caduto lui, la patrona ha qualche secondo per pagare. Se paga si rialzano tutti e tornano al sicuro, feriti ma interi, con un segno
    /// e un debito in più; se non paga, o non può, Fosco si rifà nel bozzolo come sempre. Per gli altri warlock la stessa cosa è in <see cref="Bands"/>,
    /// e lì chi non riceve risposta muore davvero.
    /// </summary>
    public static class Plea
    {
        /// <summary>Quanti secondi veri resta aperta.</summary>
        public const float Patience = Bands.PleaPatience;

        /// <summary>
        /// Gli scontri in cui vale. Non i sogni; non la cripta, perché il bozzolo è lì accanto; e non la prima strada, dove Ottavia deve ancora scoprire cos'è.
        /// </summary>
        private static readonly HashSet<string> Fights = new HashSet<string>
        {
            Steps.ScontroBosco, Steps.ScontroPascoli, Steps.ScontroLavoro, Steps.ScontroScorta, Steps.ScontroIngresso, Steps.ScontroPiazza, Steps.ScontroSalone, Steps.ScontroPaesino, Steps.ScontroTrono, Steps.Agguato, Steps.ScontroCacciatori
        };

        /// <summary>Quanto costa: come per tutti, pochissimo fino al livello 5, poi sale piano.</summary>
        public static int Cost(PhaseOneState s) => Bands.PleaCost(s.level);

        /// <summary>Fosco è appena caduto, e lo scontro è perso ma non ancora chiuso.</summary>
        public static bool Open(PhaseOneState s) => s.guest.Length == 0 && s.fighting && s.fight.over && !s.fight.won && !s.spared && Fights.Contains(s.step);

        /// <summary>Perché non si può pagare; null se si può.</summary>
        public static string WhyNot(PhaseOneState s) => !Open(s) ? "Non ne ha bisogno." : s.power < Cost(s) ? City.Short(Cost(s) - s.power) : null;

        /// <summary>La patrona paga. Rende cosa è successo, o null se non si può.</summary>
        public static string Pay(PhaseOneState s)
        {
            if (WhyNot(s) != null) return null;
            s.power -= Cost(s);
            s.devotion = Math.Max(-10, s.devotion - Bands.Debt);
            s.spared = true;
            var mark = Bands.NextMark(s.marks);
            if (mark != null) s.marks.Add(mark.Id);
            s.notes.Add($"Hai pagato la supplica di Fosco{(mark == null ? "" : ". Gli è rimasto un segno: " + char.ToLower(mark.Name[0]) + mark.Name.Substring(1))}");
            return $"Hai salvato Fosco. {(mark != null ? mark.Told : "Di segni ormai non c’è più posto")}.";
        }

        // ---------------------------------------------------------------- dopo

        private static string Fact(string lost) => lost + "-salvo";

        /// <summary>Hanno perso, e resta scritto se la patrona li ha tirati fuori: chi ne parla dopo racconta due cose diverse.</summary>
        internal static void Fell(PhaseOneState s, string lost)
        {
            s.Remember(lost);
            s.facts.Remove(Fact(lost));
            if (s.spared) s.Remember(Fact(lost));
        }

        /// <summary>Quella volta, invece di rifarsi nel bozzolo, è stato salvato.</summary>
        public static bool Spared(PhaseOneState s, string lost) => s.Has(Fact(lost));

        /// <summary>Quello che gli altri vedono quando li si tira fuori: vale per tutti i posti, e parla dell'ultimo segno.</summary>
        internal static Line[] Told(PhaseOneState s, string where)
        {
            var mark = s.marks.Count > 0 ? s.marks[s.marks.Count - 1] : "";
            return new[]
            {
                new Line("", $"Nessuno ricorda bene come ne sono usciti. Ricordano dei fili, un gran freddo, e poi {where}. Sono vivi tutti."),
                new Line(Cast.Ottavia, mark switch
                {
                    "occhio" => "Fosco. Ti manca un occhio. E quello che manca mi sta guardando.",
                    "corna" => "Fosco, hai le corna. Stamattina non le avevi. Me ne sarei accorta alla porta.",
                    "zampe" => "Conta le dita. No, contale tu, io ci ho già provato due volte.",
                    "ombra" => "La tua ombra ha troppe gambe. Mettiti all’ombra, così almeno non si vede.",
                    _ => "Un’altra volta. Io non chiedo più niente, conto solo quanti siamo."
                }),
                new Line(Cast.Fosco, mark switch
                {
                    "occhio" => "Vede benissimo. È questo che non mi piace.",
                    "corna" => "Qualcuno ha pagato per me. Credo che questa sia la ricevuta.",
                    "zampe" => "Quattordici. Per contare è scomodo, per tutto il resto fanno prima.",
                    "ombra" => "Si è messa in mezzo lei. Io ero già caduto.",
                    _ => "Ha pagato qualcuno. Non so cosa gli devo, ma so che cresce."
                })
            };
        }
    }
}
