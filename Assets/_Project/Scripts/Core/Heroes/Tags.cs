using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Heroes
{
    /// <summary>Tag condivisi da carte, tratti ed eventi: servono a decidere cosa chiede un warlock.</summary>
    public enum Tag
    {
        Ricchezza, Inganno, Danno, Paura, Vendetta, Fuga, Difesa, Ombra, Conoscenza, Visione,
        Lord, Fascino, Maschera, Bestie, Morte, Fuoco, Lama, Catena, Tomo, Deflagrazione, Mente, Cura
    }

    public enum Trait
    {
        Avido,
        Vendicativo,
        Codardo,
        Curioso,
        Fanatico,
        Vanitoso
    }

    public static class TraitInfo
    {
        public static IReadOnlyList<Tag> LikedTags(Trait trait) => trait switch
        {
            Trait.Avido => new[] { Tag.Ricchezza, Tag.Inganno },
            Trait.Vendicativo => new[] { Tag.Danno, Tag.Paura, Tag.Vendetta },
            Trait.Codardo => new[] { Tag.Fuga, Tag.Difesa, Tag.Ombra },
            Trait.Curioso => new[] { Tag.Conoscenza, Tag.Visione },
            Trait.Fanatico => new[] { Tag.Lord },
            Trait.Vanitoso => new[] { Tag.Fascino, Tag.Maschera },
            _ => new Tag[0]
        };

        /// <summary>Tono della preghiera, passato all'LLM.</summary>
        public static string PrayerTone(Trait trait) => trait switch
        {
            Trait.Avido => "contratta e offre qualcosa in cambio",
            Trait.Vendicativo => "nomina il nemico con rabbia",
            Trait.Codardo => "supplica e si lamenta",
            Trait.Curioso => "fa domande al Lord",
            Trait.Fanatico => "adora, chiede quasi vergognandosi",
            Trait.Vanitoso => "chiede di essere ammirato",
            _ => "sommesso"
        };
    }

    /// <summary>Un ricordo recente del personaggio, con i tag che lascia.</summary>
    public sealed class Memory
    {
        public int Day { get; }
        public string Text { get; }
        public IReadOnlyList<Tag> Tags { get; }

        public Memory(int day, string text, params Tag[] tags)
        {
            Day = day;
            Text = text;
            Tags = tags;
        }
    }
}
