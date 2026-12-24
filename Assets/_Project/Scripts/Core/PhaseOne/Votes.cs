using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Quando il voto finisce pari decidono loro, per carattere e legami: il giocatore qui non tocca niente, ha avuto la notte per provarci.
    /// Di suo la spunta Ottavia; cede se vuole bene a Fosco, se lui insiste come non fa mai, se Nello sta con lui, o se ha già scelto lei troppe volte.
    /// </summary>
    public static class Votes
    {
        /// <summary>Quanto serve a Fosco perché Ottavia ceda.</summary>
        private const int Stubborn = 2;

        /// <param name="how">Come l'hai convinto nel sogno (Dreams.Gentle, Fear, Lie), o vuoto se vota di testa sua.</param>
        /// <param name="yielded">Quante volte di fila Fosco ha perso un pareggio; negativo se li ha vinti.</param>
        public static bool FoscoWins(PhaseOneState s, string how = "", int yielded = 0) =>
            Math.Max(-3, Math.Min(3, s.bond)) + Insists(how) + NelloSide(s) + yielded >= Stubborn;

        private static int Insists(string how) => how == Dreams.Fear || how == Dreams.Lie ? 2 : how == Dreams.Gentle ? 1 : 0;

        /// <summary>Con chi sta Nello: 1 con Fosco, -1 con Ottavia, 0 se non c'è o non si sbilancia.</summary>
        private static int NelloSide(PhaseOneState s) => s.WithNello ? Math.Sign(s.nello) : 0;

        /// <summary>Come si risolve il pareggio, a parole. Dice il motivo vero.</summary>
        public static Line[] Settle(PhaseOneState s, string his, string hers, string how = "", int yielded = 0)
        {
            const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello;
            var nello = NelloSide(s);
            var l = new List<Line>();
            if (nello > 0) l.Add(new Line(N, "Io starei con Fosco. Se ha torto, almeno gli serve qualcuno che lo curi."));
            else if (nello < 0) l.Add(new Line(N, "Io starei con Ottavia. Scusa, Fosco. È che lei di solito torna."));
            else l.Add(new Line(O, "Uno a uno."));

            if (FoscoWins(s, how, yielded))
            {
                if (Insists(how) == 2) l.Add(new Line(O, "Non ti ho mai visto insistere così. Va bene. Ma lungo la strada mi spieghi."));
                else if (yielded > 0) l.Add(new Line(O, "L’ultima volta ho scelto io. Tocca a te, e che non diventi un’abitudine."));
                else if (s.bond > 0) l.Add(new Line(O, "Se me lo chiede un altro dico di no. Va bene, si fa a modo tuo."));
                else l.Add(new Line(O, "Due contro uno. So contare. Si fa a modo vostro."));
                l.Add(new Line(F, "Ho vinto? Non so cosa si fa, dopo."));
                l.Add(new Line("", $"Hanno deciso: {his}."));
            }
            else
            {
                if (s.bond < 0) l.Add(new Line(O, "Uno di noi due ha una spada, e non ha voglia di discutere."));
                else if (yielded < 0) l.Add(new Line(O, "L’altra volta hai scelto tu. Oggi scelgo io."));
                else l.Add(new Line(O, "Allora decido io, che cammino davanti."));
                l.Add(new Line(F, s.bond < 0 ? "Ritiro il voto. Lo ritiro proprio." : "È una regola?"));
                if (s.bond >= 0) l.Add(new Line(O, "Da adesso."));
                l.Add(new Line("", $"Hanno deciso: {hers}."));
            }
            return l.ToArray();
        }
    }
}
