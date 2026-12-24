using System;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che la Tessitrice regala a Fosco al livello 4: una caratteristica migliore, o la competenza in qualcosa di nuovo.</summary>
    public sealed class Gift
    {
        public string Id, Name, Kind, Text;
        /// <summary>Cambia la scheda di Fosco prima di uno scontro. La vita in più sta in <see cref="PhaseOneState.MaxHp"/>.</summary>
        public Action<Fighter> Apply = _ => { };
    }

    public static class Gifts
    {
        public const string Charisma = "carisma", Dexterity = "destrezza", Constitution = "costituzione", Shields = "scudi", Weapons = "armi-da-guerra";

        public static readonly Gift[] All =
        {
            new Gift { Id = Charisma, Name = "Carisma", Kind = "Caratteristica", Text = "+1 a colpire con le magie, che si resistono peggio. La Deflagrazione fa 1 danno in più.", Apply = f => f.art++ },
            new Gift
            {
                Id = Dexterity, Name = "Destrezza", Kind = "Caratteristica", Text = "+1 all’armatura, a colpire con la lama e all’iniziativa.", Apply = f =>
                {
                    f.armor++;
                    f.toHit++;
                    f.initiative++;
                }
            },
            new Gift { Id = Constitution, Name = "Costituzione", Kind = "Caratteristica", Text = "1 punto vita in più per ogni livello, anche quelli passati." },
            new Gift { Id = Shields, Name = "Scudi", Kind = "Competenza", Text = "Impara a portare uno scudo: +2 all’armatura.", Apply = f => f.armor += 2 },
            new Gift
            {
                Id = Weapons, Name = "Armi da guerra", Kind = "Competenza", Text = "Lascia la lama corta per una spada lunga: 1d10 invece di 1d6.", Apply = f =>
                {
                    f.damageDie = 10;
                    f.weapon = "la spada lunga";
                }
            }
        };

        public static Gift Find(string id) => Array.Find(All, g => g.Id == id);
    }
}
