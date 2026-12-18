using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Prayers
{
    public enum CardKind
    {
        Invocazione,
        DonoDelPatto,
        ArcanoMistico,
        MarchioDelLord,
        Aiuto,
        Ascensione,
        /// <summary>Trucchetto (incantesimo di livello 0).</summary>
        Trucchetto,
        /// <summary>Incantesimo del patto, livelli 1-5.</summary>
        Incantesimo,
        /// <summary>Aumento di caratteristica o talento (liv 4, 8, 12, 16).</summary>
        Talento,
        /// <summary>Dono epico (liv 19).</summary>
        DonoEpico,
        /// <summary>Pacchetto iniziale del warlock: 2 trucchetti, 2 incantesimi, 1 invocazione.</summary>
        Pacchetto
    }

    /// <summary>Come un incantesimo si usa in battaglia.</summary>
    public enum SpellUse
    {
        /// <summary>Utile fuori dal combattimento (indagini, viaggi, parlare).</summary>
        Nessuno,
        /// <summary>Tiro per colpire con un incantesimo.</summary>
        Attacco,
        /// <summary>Un bersaglio, tiro salvezza per dimezzare.</summary>
        Salvezza,
        /// <summary>Più bersagli vicini, tiro salvezza per dimezzare.</summary>
        Area,
        /// <summary>Maledizione: azione bonus, +1d6 ai colpi sul bersaglio.</summary>
        Maledizione,
        /// <summary>Protegge chi lo lancia.</summary>
        Difesa,
        /// <summary>Tiro salvezza o il bersaglio resta bloccato.</summary>
        Controllo,
        /// <summary>Attacco con l'arma potenziato dal patto.</summary>
        Arma
    }

    /// <summary>Dati di battaglia di un incantesimo SRD (semplificati).</summary>
    public sealed class SpellData
    {
        public int Level { get; }
        public SpellUse Use { get; }
        public int Dice { get; }
        public int Die { get; }
        public Combat.Ability Save { get; }
        /// <summary>Dadi in più per ogni livello di slot sopra quello base.</summary>
        public int UpDice { get; }

        public SpellData(int level, SpellUse use, int dice = 0, int die = 0, Combat.Ability save = Combat.Ability.Des, int upDice = 0)
        {
            Level = level;
            Use = use;
            Dice = dice;
            Die = die;
            Save = save;
            UpDice = upDice;
        }
    }

    public enum Rarity
    {
        Comune,
        Raro,
        Epico,
        Leggendario
    }

    /// <summary>Effetto meccanico di una carta in battaglia. Tutto additivo.</summary>
    public readonly struct CombatEffect
    {
        public readonly int Attack;
        public readonly int Damage;
        public readonly int Armor;
        public readonly int MaxHp;
        /// <summary>Danno a tutti i nemici una volta per scontro (arcani, esplosioni).</summary>
        public readonly int AreaDamage;

        public CombatEffect(int attack = 0, int damage = 0, int armor = 0, int maxHp = 0, int areaDamage = 0)
        {
            Attack = attack;
            Damage = damage;
            Armor = armor;
            MaxHp = maxHp;
            AreaDamage = areaDamage;
        }

        public CombatEffect Doubled() => new CombatEffect(Attack * 2, Damage * 2, Armor * 2, MaxHp * 2, AreaDamage * 2);

        public static CombatEffect operator +(CombatEffect a, CombatEffect b) =>
            new CombatEffect(a.Attack + b.Attack, a.Damage + b.Damage, a.Armor + b.Armor, a.MaxHp + b.MaxHp, a.AreaDamage + b.AreaDamage);
    }

    /// <summary>
    /// Un potere che il Lord può concedere. Contenuto solo da SRD 5.1/5.2 (CC-BY 4.0), rinominato in italiano.
    /// </summary>
    public sealed class Card
    {
        public string Id { get; }
        public string Name { get; }
        public CardKind Kind { get; }
        public Rarity Rarity { get; }
        public IReadOnlyList<Tag> Tags { get; }
        public string Description { get; }
        public int MinLevel { get; }
        /// <summary>Id di una carta che il warlock deve già avere (es. il Dono della Lama).</summary>
        public string Requires { get; }
        public CombatEffect Effect { get; }

        /// <summary>Se è un trucchetto o un incantesimo: livello e uso in battaglia.</summary>
        public SpellData Spell { get; set; }
        /// <summary>Pacchetto: gli id delle carte che contiene.</summary>
        public IReadOnlyList<string> Bundle { get; set; }
        /// <summary>Talento: aumenti di caratteristica.</summary>
        public IReadOnlyList<(Combat.Ability ability, int amount)> Boosts { get; set; }
        /// <summary>Si può prendere più volte (gli aumenti di caratteristica).</summary>
        public bool Repeatable { get; set; }

        public int SpellLevel => Spell?.Level ?? -1;

        public Card(string id, string name, CardKind kind, Rarity rarity, string description, CombatEffect effect,
            int minLevel = 1, string requires = null, params Tag[] tags)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Rarity = rarity;
            Description = description;
            Effect = effect;
            MinLevel = minLevel;
            Requires = requires;
            Tags = tags;
        }

        /// <summary>Prezzo base in Potere: sale con la rarità.</summary>
        public int BasePrice => Rarity switch
        {
            Rarity.Comune => 6,
            Rarity.Raro => 10,
            Rarity.Epico => 16,
            _ => 26
        };

        public bool HasAnyTag(IEnumerable<Tag> tags) => tags.Any(t => Tags.Contains(t));

        public override string ToString() => $"{Name} ({Rarity})";
    }

    /// <summary>Una carta posseduta da un warlock. "Potenziata" = ottenuta con Rilancia.</summary>
    public sealed class OwnedCard
    {
        public Card Card { get; }
        public bool Empowered { get; }

        public OwnedCard(Card card, bool empowered = false)
        {
            Card = card;
            Empowered = empowered;
        }

        public CombatEffect Effect => Empowered ? Card.Effect.Doubled() : Card.Effect;
        public string DisplayName => Empowered ? Card.Name + " +" : Card.Name;
    }
}
