using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Chi combatte. Solo campi semplici e pubblici: così lo scontro si salva com'è, anche a metà turno.
    /// </summary>
    [Serializable]
    public sealed class Fighter
    {
        public string id;
        public string kind;
        public string name;
        /// <summary>Sta dalla parte del giocatore.</summary>
        public bool mine;
        /// <summary>Ha un patto: si può giocare a mano.</summary>
        public bool pacted;
        public int hp, maxHp, armor, initiative;
        public int toHit, damageDie, damageBonus;
        /// <summary>Con che cosa colpisce, già con l'articolo ("con la lama").</summary>
        public string weapon;
        /// <summary>Quanto è difficile spostarlo.</summary>
        public int weight;
        public float speed;
        public float x, d;
        /// <summary>Stato "Bloccato": perde il prossimo turno per liberarsi.</summary>
        public bool stuck;
        public bool reaction;
        public int potions;

        /// <summary>Quanto è bravo a resistere alle magie.</summary>
        public int will;
        /// <summary>I poteri che conosce oltre alla Deflagrazione, per nome (<see cref="Act"/>), e quante magie può ancora lanciare.</summary>
        public List<string> spells = new List<string>();
        public int charges;
        /// <summary>Subisce 1d6 in più da ogni colpo di chi ha un patto.</summary>
        public bool marked;
        /// <summary>Resiste peggio alla prossima magia.</summary>
        public bool dazed;
        /// <summary>Per quanti dei suoi turni tira con -1d4.</summary>
        public int knots;
        /// <summary>Fino al suo prossimo turno chi lo attacca tira con -1d4.</summary>
        public bool silk;
        /// <summary>Punti vita del bozzolo di spine: si consumano prima dei suoi.</summary>
        public int shell;
        /// <summary>A chi è legato il suo Filo vivo (vuoto = nessuno), e se l'ha legato in questo turno.</summary>
        public string tied = "";
        public bool tiedNow;

        /// <summary>Colpi in più, dopo il primo, nella stessa azione.</summary>
        public int extraBlows;
        /// <summary>A questi punti vita si arrende invece di morire, e lo scontro è vinto. 0 = combatte fino in fondo.</summary>
        public int yields;
        /// <summary>Quante preghiere può ancora dire per curare gli amici.</summary>
        public int prayers;

        public bool Knows(Act act) => spells.Contains(act.ToString());

        public bool Alive => hp > 0;
        public Spot At => new Spot(x, d);

        public void MoveTo(Spot p)
        {
            x = p.X;
            d = p.D;
        }
    }

    /// <summary>Le schede dei primi personaggi (numeri della prova approvata, da ritoccare giocando).</summary>
    public static class Bestiary
    {
        public static Fighter Fosco(int hp, int maxHp, int potions) => new Fighter
        {
            id = "fosco", kind = "fosco", name = "Fosco", mine = true, pacted = true, hp = hp, maxHp = maxHp, armor = 13, speed = 6,
            toHit = 3, damageDie = 6, damageBonus = 1, weapon = "la lama", initiative = 2, potions = potions
        };

        public static Fighter Ottavia() => new Fighter
        {
            id = "ottavia", kind = "ottavia", name = "Ottavia", mine = true, hp = 16, maxHp = 16, armor = 16, speed = 6,
            toHit = 5, damageDie = 8, damageBonus = 3, weapon = "la spada", initiative = 1, weight = 1
        };

        public static Fighter Nello() => new Fighter
        {
            id = Cast.Nello, kind = Cast.Nello, name = "Nello", mine = true, hp = 18, maxHp = 18, armor = 15, speed = 6,
            toHit = 4, damageDie = 6, damageBonus = 2, weapon = "la mazza", initiative = 0, prayers = 3
        };

        public static Fighter Bear(int hp) => new Fighter
        {
            id = "orsa", kind = "orsa", name = "Orsa", hp = hp, maxHp = hp, armor = 12, speed = 8,
            toHit = 7, damageDie = 10, damageBonus = 4, weapon = "gli artigli", initiative = 2, weight = 4, will = 2, extraBlows = 1
        };

        public static Fighter Poacher(int hp) => new Fighter
        {
            id = Cast.Poacher, kind = Cast.Poacher, name = "Bracconiere", hp = hp, maxHp = hp, armor = 14, speed = 6,
            toHit = 6, damageDie = 8, damageBonus = 3, weapon = "il coltellaccio", initiative = 2, will = 1, extraBlows = 1
        };

        public static Fighter Thug(string id, string name, int hp) => new Fighter
        {
            id = id, kind = "bandito", name = name, hp = hp, maxHp = hp, armor = 12, speed = 6,
            toHit = 5, damageDie = 8, damageBonus = 3, weapon = "la mazza", initiative = 1, weight = 1
        };

        public static Fighter Goblin(string id = "goblin", string name = "Goblin", int hp = 12) => new Fighter
        {
            id = id, kind = "goblin", name = name, hp = hp, maxHp = hp, armor = 13, speed = 6,
            toHit = 5, damageDie = 6, damageBonus = 2, weapon = "la scimitarra", initiative = 2
        };

        public static Fighter Bandit(string id, string name, int hp) => new Fighter
        {
            id = id, kind = "bandito", name = name, hp = hp, maxHp = hp, armor = 12, speed = 6,
            toHit = 4, damageDie = 6, damageBonus = 2, weapon = "la mazza", initiative = 1, weight = 1
        };

        public static Fighter Wolf(string id = "lupo", string name = "Lupo", int hp = 15) => new Fighter
        {
            id = id, kind = "lupo", name = name, hp = hp, maxHp = hp, armor = 13, speed = 8,
            toHit = 5, damageDie = 8, damageBonus = 2, weapon = "i denti", initiative = 2, weight = 1, will = 1
        };
    }

    /// <summary>Dadi che si salvano: basta un numero per riprendere la sequenza da dove era.</summary>
    [Serializable]
    public sealed class SavedDice : IRandom
    {
        public long state = 1;

        public SavedDice() { }
        public SavedDice(int seed) => state = seed == 0 ? 1 : seed;

        private uint Next()
        {
            // SplitMix64, in versione a 64 bit con segno perché JsonUtility salva i long.
            unchecked
            {
                state += (long)0x9E3779B97F4A7C15UL;
                var z = (ulong)state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return (uint)((z ^ (z >> 31)) >> 32);
            }
        }

        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(Next() % (uint)(maxExclusive - minInclusive));

        public double NextDouble() => Next() / 4294967296.0;
        public int Die(int faces) => 1 + Range(0, faces);
    }
}
