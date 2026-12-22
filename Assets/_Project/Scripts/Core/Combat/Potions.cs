using System;
using FreeWarlockPacts.Core.Simulation;

namespace FreeWarlockPacts.Core.Combat
{
    /// <summary>Le quattro pozioni di guarigione SRD 5.2, dalla comune alla molto rara.</summary>
    public enum PotionKind
    {
        Guarigione,
        Maggiore,
        Superiore,
        Suprema
    }

    /// <summary>
    /// Regole delle pozioni di guarigione (SRD 5.2): si bevono, o si danno a chi è a un passo, con un'azione bonus.
    /// Quale pozione e quante se ne portano dipende dal livello (Balance.potionLevels e potionCap).
    /// </summary>
    public static class PotionRules
    {
        public const int Kinds = 4;

        //                                          2d4+2       4d4+4       8d4+8       10d4+20
        private static readonly (int dice, int plus)[] Healing = { (2, 2), (4, 4), (8, 8), (10, 20) };

        public static int Dice(PotionKind k) => Healing[(int)k].dice;
        public static int Plus(PotionKind k) => Healing[(int)k].plus;
        /// <summary>PF medi recuperati.</summary>
        public static int Average(PotionKind k) => Dice(k) * 5 / 2 + Plus(k);
        public static string Formula(PotionKind k) => $"{Dice(k)}d4+{Plus(k)}";

        public static string Name(PotionKind k) => k switch
        {
            PotionKind.Maggiore => "Pozione di Guarigione Maggiore",
            PotionKind.Superiore => "Pozione di Guarigione Superiore",
            PotionKind.Suprema => "Pozione di Guarigione Suprema",
            _ => "Pozione di Guarigione"
        };

        /// <summary>La pozione adatta a un livello.</summary>
        public static PotionKind ForLevel(int level)
        {
            var kind = 0;
            for (var i = 1; i < Kinds; i++)
                if (level >= Balance.At(Balance.Current.potionLevels, i)) kind = i;
            return (PotionKind)kind;
        }

        /// <summary>Quante pozioni porta al massimo un eroe di quel livello.</summary>
        public static int Cap(int level) => Math.Max(0, Balance.At(Balance.Current.potionCap, (int)ForLevel(level)));
    }
}
