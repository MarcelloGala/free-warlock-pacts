using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Heroes
{
    public enum CombatRole
    {
        Fighter,
        Healer,
        Inspirer,
        Caster,
        Skirmisher
    }

    /// <summary>Classe d'avventuriero (non warlock: il patto si aggiunge sopra, come un multiclasse).</summary>
    public sealed class HeroClass
    {
        public string Name { get; }
        public int BaseHp { get; }
        public int ArmorBonus { get; }
        public int DamageDie { get; }
        public CombatRole Role { get; }
        public string ColorHex { get; }
        /// <summary>Tiro minimo per il critico (20 di norma, 18 per chi colpisce di precisione).</summary>
        public int CritOn { get; }

        public HeroClass(string name, int baseHp, int armorBonus, int damageDie, CombatRole role, string colorHex, int critOn = 20)
        {
            Name = name;
            BaseHp = baseHp;
            ArmorBonus = armorBonus;
            DamageDie = damageDie;
            Role = role;
            ColorHex = colorHex;
            CritOn = critOn;
        }

        public static readonly IReadOnlyList<HeroClass> All = new[]
        {
            new HeroClass("Guerriero", 16, 4, 10, CombatRole.Fighter, "#9aa7b8"),
            new HeroClass("Paladina", 15, 4, 8, CombatRole.Fighter, "#e9c46a"),
            new HeroClass("Barbara", 18, 2, 12, CombatRole.Fighter, "#c0623b"),
            new HeroClass("Ranger", 12, 2, 8, CombatRole.Skirmisher, "#5f9a4a"),
            new HeroClass("Ladra", 10, 2, 6, CombatRole.Skirmisher, "#6b5a8e", critOn: 18),
            new HeroClass("Chierico", 12, 3, 6, CombatRole.Healer, "#e8e0d0"),
            new HeroClass("Maga", 8, 0, 6, CombatRole.Caster, "#4a7fd1"),
            new HeroClass("Bardo", 10, 1, 6, CombatRole.Inspirer, "#d1508f"),
        };
    }
}
