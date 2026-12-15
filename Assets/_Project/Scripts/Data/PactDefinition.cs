using System.Linq;
using FreeWarlockPacts.Core.Pacts;
using UnityEngine;

namespace FreeWarlockPacts.Data
{
    /// <summary>Asset di un patto, da creare con Create > Free Warlock Pacts > Patto.</summary>
    [CreateAssetMenu(menuName = "Free Warlock Pacts/Patto", fileName = "NuovoPatto")]
    public sealed class PactDefinition : ScriptableObject
    {
        public string pactName = "Nuovo patto";
        public PactSchool school;

        [Tooltip("Cosa riceve il seguace.")]
        public StatModifierData[] gift = new StatModifierData[0];

        [Tooltip("Cosa gli costa.")]
        public StatModifierData[] price = new StatModifierData[0];

        [Tooltip("Fede incassata dall'entità a ogni vittoria del seguace.")]
        [Min(0)] public int tribute = 1;

        [TextArea] public string clause;

        /// <summary>L'id è il nome dell'asset, così resta stabile anche se cambi il nome visualizzato.</summary>
        public Pact ToCore() => new Pact(
            name,
            pactName,
            school,
            gift.Select(g => g.ToCore()),
            price.Select(p => p.ToCore()),
            tribute,
            clause);
    }
}
