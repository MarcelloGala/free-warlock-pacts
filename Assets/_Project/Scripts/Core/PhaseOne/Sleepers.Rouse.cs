using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Il sogno di chi abita in un paese che si sta fermando (<see cref="Still"/>): si può chiedere a uno solo di restare in piedi, con un filo.</summary>
    public static partial class Sleepers
    {
        private const string Upright = "Tu resta in piedi, quando gli altri si fermano.", Up = "in-piedi";
        private const string Settled = "Sto bene, qui. Sto fermo. Se qualcuno facesse rumore, molto rumore, forse mi girerei. Ma sono tutti così bravi.";
        private static readonly Regex Upwards = Words(@"\b(resta|rimani|stai|sta)\b.*\b(svegli[oa]|in piedi)\b|\bnon (ti )?ferm(arti|are|i)\b|\bcontinua a (muoverti|camminare)\b");

        private static bool Rousing(Mind m, Reading r) => Rules.Wakeable(m.T, m.P) && !r.Question && Upwards.IsMatch(r.Text);

        /// <summary>Se glielo si è chiesto, e si fida, resterà in piedi. Null se non c'entra.</summary>
        private static string Rouse(PhaseOneState s, SleepTalk k, Mind m, bool asked)
        {
            if (!Rules.Wakeable(m.T, m.P) || !asked && (k.finale != Up || k.trust < Believes)) return null;
            if (k.trust < Believes)
            {
                k.finale = Up;
                return "E perché proprio io? Si sta così bene, fermi. Non ti conosco abbastanza da stare in piedi per te.";
            }
            (k.finale, k.over) = ("", true);
            Rules.KeepAwake(m.T, m.P);
            s.notes.Add($"{m.P.name}, a {m.T.name}, ha un filo tuo dietro la nuca. Quando si fermeranno tutti, camminerà ancora");
            return "Lo sento. È sottile. Quando gli altri si fermano, tu tiri. Va bene. È quasi una compagnia.";
        }
    }
}
