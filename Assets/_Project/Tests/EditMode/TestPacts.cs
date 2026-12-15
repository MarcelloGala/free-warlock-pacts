using FreeWarlockPacts.Core.Followers;
using FreeWarlockPacts.Core.Pacts;

namespace FreeWarlockPacts.Tests
{
    /// <summary>Patti d'esempio usati nei test.</summary>
    internal static class TestPacts
    {
        public static Pact FiammaInterna() => new Pact(
            "fiamma_interna", "Fiamma Interna", PactSchool.Fiamma,
            gift: new[] { new StatModifier(StatType.Attack, flat: 4), new StatModifier(StatType.Attack, percent: 0.5) },
            price: new[] { new StatModifier(StatType.Defense, flat: -2) },
            tribute: 3,
            clause: "Non può rifiutare un duello.");

        public static Pact SangueDiFerro() => new Pact(
            "sangue_di_ferro", "Sangue di Ferro", PactSchool.Sangue,
            gift: new[] { new StatModifier(StatType.MaxHp, percent: 0.5) },
            price: new[] { new StatModifier(StatType.Speed, flat: -2) },
            tribute: 2);

        public static Pact PassoDOmbra() => new Pact(
            "passo_d_ombra", "Passo d'Ombra", PactSchool.Ombra,
            gift: new[] { new StatModifier(StatType.Speed, flat: 5) },
            price: new[] { new StatModifier(StatType.MaxHp, flat: -5) },
            tribute: 1);

        public static Pact SognoLucido() => new Pact(
            "sogno_lucido", "Sogno Lucido", PactSchool.Sogno,
            gift: new[] { new StatModifier(StatType.Defense, flat: 3) },
            price: new StatModifier[0],
            tribute: 1);
    }
}
