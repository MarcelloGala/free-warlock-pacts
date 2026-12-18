using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Combat
{
    public enum Ability
    {
        For,
        Des,
        Cos,
        Int,
        Sag,
        Car
    }

    /// <summary>Che tipo di incantatore è una classe (SRD): pieno, a metà o nessuno.</summary>
    public enum CasterKind
    {
        Nessuno,
        Mezzo,
        Pieno,
        /// <summary>Magia del patto: pochi slot, tutti al livello più alto.</summary>
        Patto
    }

    /// <summary>
    /// La dotazione D&D di una classe (SRD 5.1): punteggi di caratteristica, armatura, arma, tiri salvezza competenti,
    /// caratteristica da incantatore. I numeri sono quelli della serie standard (15, 14, 13, 12, 10, 8) già assegnata.
    /// </summary>
    public sealed class ClassKit
    {
        public string ClassName { get; }
        public int[] Scores { get; }
        public Ability Primary { get; }
        public Ability[] Saves { get; }
        public int BaseArmor { get; }
        /// <summary>Quanto della Destrezza entra nella CA (armatura media: 2).</summary>
        public int MaxDexToArmor { get; }
        public string Weapon { get; }
        public int WeaponDie { get; }
        public bool WeaponRanged { get; }
        /// <summary>Arma accurata: usa la Destrezza se è migliore.</summary>
        public bool Finesse { get; }
        public CasterKind Caster { get; }
        public Ability SpellAbility { get; }
        public int Speed { get; } = 6;

        public ClassKit(string name, int[] scores, Ability primary, Ability[] saves, int baseArmor, int maxDex, string weapon, int die,
            bool ranged = false, bool finesse = false, CasterKind caster = CasterKind.Nessuno, Ability spell = Ability.Int)
        {
            ClassName = name;
            Scores = scores;
            Primary = primary;
            Saves = saves;
            BaseArmor = baseArmor;
            MaxDexToArmor = maxDex;
            Weapon = weapon;
            WeaponDie = die;
            WeaponRanged = ranged;
            Finesse = finesse;
            Caster = caster;
            SpellAbility = spell;
        }

        //                                                 FOR DES COS INT SAG CAR
        public static readonly IReadOnlyList<ClassKit> All = new[]
        {
            new ClassKit("Guerriero", new[] { 15, 13, 14, 8, 12, 10 }, Ability.For, new[] { Ability.For, Ability.Cos }, 16, 0, "spada lunga", 8),
            new ClassKit("Paladina", new[] { 15, 10, 13, 8, 12, 14 }, Ability.For, new[] { Ability.Sag, Ability.Car }, 18, 0, "spada lunga", 8,
                caster: CasterKind.Mezzo, spell: Ability.Car),
            new ClassKit("Barbara", new[] { 15, 13, 14, 8, 12, 10 }, Ability.For, new[] { Ability.For, Ability.Cos }, 10, 99, "ascia bipenne", 12),
            new ClassKit("Ranger", new[] { 12, 15, 13, 10, 14, 8 }, Ability.Des, new[] { Ability.For, Ability.Des }, 12, 99, "arco lungo", 8,
                ranged: true, caster: CasterKind.Mezzo, spell: Ability.Sag),
            new ClassKit("Ladra", new[] { 8, 15, 14, 12, 13, 10 }, Ability.Des, new[] { Ability.Des, Ability.Int }, 11, 99, "spada corta", 6, finesse: true),
            new ClassKit("Chierico", new[] { 13, 10, 14, 8, 15, 12 }, Ability.Sag, new[] { Ability.Sag, Ability.Car }, 16, 2, "mazza", 6,
                caster: CasterKind.Pieno, spell: Ability.Sag),
            new ClassKit("Maga", new[] { 8, 14, 13, 15, 12, 10 }, Ability.Int, new[] { Ability.Int, Ability.Sag }, 10, 99, "bastone", 6,
                caster: CasterKind.Pieno, spell: Ability.Int),
            new ClassKit("Bardo", new[] { 8, 14, 13, 10, 12, 15 }, Ability.Car, new[] { Ability.Des, Ability.Car }, 11, 99, "stocco", 8,
                finesse: true, caster: CasterKind.Pieno, spell: Ability.Car),
            new ClassKit("Warlock", new[] { 8, 14, 14, 10, 12, 15 }, Ability.Car, new[] { Ability.Sag, Ability.Car }, 11, 99, "pugnale", 4,
                finesse: true, caster: CasterKind.Patto, spell: Ability.Car),
        };

        public static ClassKit For(HeroClass c) => All.FirstOrDefault(k => k.ClassName == c.Name) ?? All[0];
    }

    /// <summary>Regole D&D 5e (SRD) usate dalla battaglia.</summary>
    public static class DndRules
    {
        public static int Mod(int score) => (int)Math.Floor((score - 10) / 2.0);

        /// <summary>Punteggio di caratteristica a un certo livello: +2 alla primaria a 4, 8, 12, 16, 19 (massimo 20).</summary>
        public static int Score(ClassKit kit, Ability a, int level)
        {
            var s = kit.Scores[(int)a];
            if (a == kit.Primary) s = Math.Min(20, s + 2 * new[] { 4, 8, 12, 16, 19 }.Count(l => level >= l));
            return s;
        }

        public static int Proficiency(int level) => 2 + (level - 1) / 4;

        /// <summary>Dadi dei trucchetti: 1 al livello 1, 2 al 5, 3 all'11, 4 al 17.</summary>
        public static int CantripDice(int level) => level >= 17 ? 4 : level >= 11 ? 3 : level >= 5 ? 2 : 1;

        /// <summary>Slot incantesimo per scontro (semplificati) e livello massimo dello slot.</summary>
        public static (int slots, int maxLevel) Slots(CasterKind kind, int level)
        {
            switch (kind)
            {
                case CasterKind.Pieno:
                    return (Math.Min(8, 1 + level), Math.Min(9, (level + 1) / 2));
                case CasterKind.Mezzo:
                    return level < 2 ? (0, 0) : (Math.Min(6, level / 2 + 1), Math.Min(5, (level + 1) / 4 + (level >= 2 ? 1 : 0)));
                case CasterKind.Patto:
                    return (level >= 17 ? 4 : level >= 11 ? 3 : level >= 2 ? 2 : 1, Math.Min(5, (level + 1) / 2));
                default:
                    return (0, 0);
            }
        }

        public static string AbilityName(Ability a) => a switch
        {
            Ability.For => "Forza",
            Ability.Des => "Destrezza",
            Ability.Cos => "Costituzione",
            Ability.Int => "Intelligenza",
            Ability.Sag => "Saggezza",
            _ => "Carisma"
        };
    }
}
