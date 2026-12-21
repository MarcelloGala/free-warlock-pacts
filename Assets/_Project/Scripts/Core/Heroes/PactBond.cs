using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Heroes
{
    /// <summary>Il legame tra un warlock e il suo Lord.</summary>
    public sealed class PactBond
    {
        public const int BarMax = 20;

        public string LordId { get; set; }
        public int Devotion { get; private set; }
        public int Distrust { get; private set; }
        /// <summary>Brama: sale con Rilancia. Più è alta, più chiede e meno si accontenta.</summary>
        public int Craving { get; private set; }
        public int SignedOnDay { get; }
        public int LastGiftDay { get; set; }
        /// <summary>Patto sfilacciato: la Presa del Lord è scesa sotto il numero di patti.</summary>
        public bool Frayed { get; set; }

        public List<OwnedCard> Cards { get; } = new List<OwnedCard>();
        public List<PactPrice> Prices { get; } = new List<PactPrice>();

        public PactBond(string lordId, int day, int devotion = 3, int distrust = 0, bool starter = true)
        {
            LordId = lordId;
            SignedOnDay = day;
            LastGiftDay = day;
            Devotion = Dice.Clamp(devotion, 0, BarMax);
            Distrust = Dice.Clamp(distrust, 0, BarMax);
            // Chi sceglie il pacchetto di livello 1 parte vuoto; gli altri (cacciatori, apostati) hanno la Deflagrazione.
            if (starter) Cards.Add(new OwnedCard(CardPool.DeflagrazioneOcculta));
        }

        public void AddDevotion(int delta) => Devotion = Dice.Clamp(Devotion + delta, 0, BarMax);
        public void AddDistrust(int delta) => Distrust = Dice.Clamp(Distrust + delta, 0, BarMax);
        public void AddCraving(int delta) => Craving = Dice.Clamp(Craving + delta, 0, BarMax);

        public bool Has(string cardId) => Cards.Any(c => c.Card.Id == cardId);

        /// <summary>Marchi di corruzione: punizioni per i rifiuti.</summary>
        public List<CorruptionMark> Marks { get; } = new List<CorruptionMark>();
        /// <summary>Dominio 0-10: quanto il Lord lo tiene in pugno. Cresce coi rifiuti puniti; sfide imposte più economiche e meno rifiuti.</summary>
        public int Dominion { get; private set; }
        public void AddDominion(int delta) => Dominion = Dice.Clamp(Dominion + delta, 0, 10);

        public CombatEffect TotalEffect()
        {
            var total = default(CombatEffect);
            foreach (var m in Marks) total += m.Effect;
            foreach (var c in Cards) total += c.Effect;
            foreach (var p in Prices) total += p.Malus;
            return total;
        }

        // Soglie del documento "La Preghiera".
        public float TributeMultiplier => Devotion >= Simulation.Balance.Current.devotionTributeThreshold ? Simulation.Balance.Current.devotionTributeBonus : 1f;
        public bool ObeysWithoutDistrust => Devotion >= 10;
        public bool MayPrayForCompanion => Devotion >= 15;
        public bool HidesEvents => Distrust >= 5;
        public bool AttractsTemptations => Distrust >= 10;
        public bool ApostasyRisk => Distrust >= 15;
    }
}
