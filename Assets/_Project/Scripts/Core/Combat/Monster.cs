using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Combat
{
    public enum MonsterShape
    {
        Goblinoid,
        Beast,
        Humanoid
    }

    /// <summary>Mostri generici da SRD, statistiche semplificate. Ordinati per pericolo crescente.</summary>
    public sealed class MonsterTemplate
    {
        public string Name { get; }
        public int Hp { get; }
        public int ArmorClass { get; }
        public int Attack { get; }
        public int DamageDie { get; }
        public string ColorHex { get; }
        public MonsterShape Shape { get; }

        public MonsterTemplate(string name, int hp, int ac, int attack, int die, string color, MonsterShape shape)
        {
            Name = name;
            Hp = hp;
            ArmorClass = ac;
            Attack = attack;
            DamageDie = die;
            ColorHex = color;
            Shape = shape;
        }

        public static readonly IReadOnlyList<MonsterTemplate> All = new[]
        {
            new MonsterTemplate("Goblin", 7, 12, 3, 6, "#6f9a3a", MonsterShape.Goblinoid),
            new MonsterTemplate("Lupo", 9, 12, 4, 6, "#7a7a80", MonsterShape.Beast),
            new MonsterTemplate("Bandito", 11, 13, 4, 8, "#8a5a3a", MonsterShape.Humanoid),
            new MonsterTemplate("Ghoul", 14, 13, 5, 8, "#8fa08a", MonsterShape.Humanoid),
            new MonsterTemplate("Troll", 26, 14, 6, 10, "#4f7a5a", MonsterShape.Goblinoid),
            new MonsterTemplate("Cavaliere decaduto", 22, 17, 7, 10, "#4a4a5a", MonsterShape.Humanoid),
            new MonsterTemplate("Viverna", 34, 15, 8, 12, "#7a3a3a", MonsterShape.Beast),
            new MonsterTemplate("Negromante", 24, 14, 8, 12, "#3a2a4a", MonsterShape.Humanoid),
            new MonsterTemplate("Lich", 45, 17, 10, 12, "#b0c0d0", MonsterShape.Humanoid),
            new MonsterTemplate("Drago antico", 80, 19, 12, 14, "#a02a2a", MonsterShape.Beast),
        };

        public static int TierFor(int danger) => System.Math.Min(All.Count - 1, (int)(danger / 1.3f));
    }
}
