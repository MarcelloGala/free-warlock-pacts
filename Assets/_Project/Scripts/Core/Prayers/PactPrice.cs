using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Prayers
{
    /// <summary>Il malus che il Lord impone con "Concedi col Prezzo". Il Lord sceglie tra due.</summary>
    public sealed class PactPrice
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public CombatEffect Malus { get; }
        /// <summary>Se vero, il warlock dimentica il ricordo più vecchio (materiale per il narratore).</summary>
        public bool LosesMemory { get; }
        /// <summary>Diffidenza aggiunta ogni 10 giorni finché il prezzo è in vigore.</summary>
        public int DistrustDrift { get; }

        public PactPrice(string id, string name, string description, CombatEffect malus, bool losesMemory = false, int distrustDrift = 0)
        {
            Id = id;
            Name = name;
            Description = description;
            Malus = malus;
            LosesMemory = losesMemory;
            DistrustDrift = distrustDrift;
        }

        public static readonly IReadOnlyList<PactPrice> All = new[]
        {
            new PactPrice("ricordo", "Perde un ricordo", "Dimentica qualcosa di caro.", default, losesMemory: true),
            new PactPrice("sangue", "Sete di sangue", "Deve uccidere ogni giorno o si indebolisce.", new CombatEffect(maxHp: -4)),
            new PactPrice("marchio", "Marchio visibile", "Il patto gli brucia sulla pelle: tutti lo temono.", new CombatEffect(armor: -1)),
            new PactPrice("voce", "Una voce nella testa", "Il Lord gli parla sempre. Dorme male.", default, distrustDrift: 1),
            new PactPrice("ombra", "Ombra ribelle", "La sua ombra fa di testa sua.", new CombatEffect(attack: -1)),
            new PactPrice("gelo", "Mani di gelo", "Non sente più il calore di nessuno.", new CombatEffect(damage: -1)),
        };
    }
}
