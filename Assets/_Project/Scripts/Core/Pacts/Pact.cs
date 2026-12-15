using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Followers;

namespace FreeWarlockPacts.Core.Pacts
{
    public enum PactSchool
    {
        Fiamma,
        Sangue,
        Ombra,
        Sogno,
        Abisso
    }

    /// <summary>
    /// Un patto concesso dall'entità a un seguace.
    /// Dono = cosa riceve il seguace. Prezzo = cosa gli costa.
    /// Tributo = potere (Fede) che l'entità incassa a ogni vittoria del seguace.
    /// Clausola = condizione narrativa; per ora solo testo, le regole arriveranno dopo.
    /// </summary>
    public sealed class Pact
    {
        public string Id { get; }
        public string Name { get; }
        public PactSchool School { get; }
        public IReadOnlyList<StatModifier> Gift { get; }
        public IReadOnlyList<StatModifier> Price { get; }
        public int Tribute { get; }
        public string Clause { get; }

        public Pact(
            string id,
            string name,
            PactSchool school,
            IEnumerable<StatModifier> gift,
            IEnumerable<StatModifier> price,
            int tribute,
            string clause = "")
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Il patto deve avere un id.", nameof(id));
            if (tribute < 0) throw new ArgumentOutOfRangeException(nameof(tribute), "Il tributo non può essere negativo.");

            Id = id;
            Name = name ?? id;
            School = school;
            Gift = (gift ?? Enumerable.Empty<StatModifier>()).ToList();
            Price = (price ?? Enumerable.Empty<StatModifier>()).ToList();
            Tribute = tribute;
            Clause = clause ?? string.Empty;
        }

        /// <summary>Tutti i modificatori del patto: dono e prezzo insieme.</summary>
        public IEnumerable<StatModifier> AllModifiers => Gift.Concat(Price);

        public override string ToString() => $"{Name} [{School}] (tributo {Tribute})";
    }
}
