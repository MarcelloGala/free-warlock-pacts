using System;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>I poteri dei rari di classe (vedi Items.Classes): ognuno ritocca una cosa che la classe sa già fare.</summary>
    public sealed partial class Fight
    {
        private const int Promised = 5;

        /// <summary>Il ladro che non ha ancora colpito di nascosto, con i guanti giusti.</summary>
        private static bool Traceless(Fighter a) => a.cls == Classes.Rogue && a.Has(Items.Traceless) && !a.Did(Act.Furtivo);

        /// <summary>Vero una volta a scontro, per il chierico con il simbolo consumato.</summary>
        private static bool FirstCure(Fighter a)
        {
            if (!a.Has(Items.Fervor) || a.once.Contains(Items.Fervor)) return false;
            a.once.Add(Items.Fervor);
            return true;
        }

        private int Cure(Fighter a, int count, int faces, bool full) => (full ? count * faces : Dices(count, faces)) + a.knack;

        /// <summary>Il guerriero che ha paura, ma ha già visto di peggio.</summary>
        private static bool Shaken(Fighter a) => a.scared > 0 && a.Has(Items.Veteran);

        private void Steady(Fighter a)
        {
            if (!Shaken(a)) return;
            a.scared = 0;
            Mark(a, "Già visto");
        }

        /// <summary>Quanta vita rende l'Imposizione, e quanta ne toglie dalla riserva.</summary>
        private static int Laid(Fighter a, int pool, int missing, out int spent)
        {
            var gift = a.Has(Items.Folded) ? Promised : 0;
            spent = Math.Min(pool, Math.Max(1, missing - gift));
            return Math.Min(missing, spent + gift);
        }
    }
}
