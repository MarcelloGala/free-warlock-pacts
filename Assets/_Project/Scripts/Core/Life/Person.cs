using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Come è fatto uno. Ognuno ne ha due, e decidono quasi tutto quello che fa.</summary>
    public enum Trait { Avido, Generoso, Iracondo, Mite, Devoto, Cinico, Curioso, Orgoglioso, Leale, Bugiardo, Coraggioso, Pauroso, Vendicativo, Allegro }

    /// <summary>Cosa vuole dalla vita. Quando lo ottiene ne nasce un altro.</summary>
    public enum Desire { Ricchezza, Amore, Gloria, Comando, Famiglia, Sapere, Partire, Pace }

    public enum Kin { None, Parent, Child, Sibling, Spouse, Betrothed }

    /// <summary>Cosa resta addosso a uno dopo un fatto: è da qui che nascono i fatti dopo.</summary>
    public enum Mark
    {
        Grief, Debt, Wrong, Guilt, Secret, Love, Spurned, Thanks, Envy, Wound, Vengeance, Robbed, Mystery, Betrothed, Expecting, Affair, Glory, Ambition, Restless, Greed, Remorse, Pupil, Vice, Longing, Exile
    }

    /// <summary>Uno strascico: chi se lo porta dietro, verso chi, e quale fatto l'ha lasciato.</summary>
    [Serializable]
    public sealed class Trace
    {
        public Mark mark;
        /// <summary>Verso chi, e un terzo se c'entra (chi l'ha ucciso, a chi hanno rubato). -1 = nessuno.</summary>
        public int about = -1, other = -1;
        public int amount;
        /// <summary>Il fatto che l'ha lasciato.</summary>
        public int cause;
        public int since, until;
    }

    [Serializable]
    public sealed class Bond
    {
        public int who;
        /// <summary>Da -10 (nemici) a +10.</summary>
        public int value;
        /// <summary>Cos'è l'altro per lui: Parent vuol dire che l'altro è suo padre o sua madre.</summary>
        public Kin kin;
    }

    /// <summary>Un abitante. Ha razza, classe e livello come un personaggio di D&amp;D, anche se fa il fornaio.</summary>
    [Serializable]
    public sealed class Person
    {
        public int id;
        public string name, race, job = "";
        public bool female;
        /// <summary>Gli anni che ha compiuto, e il giorno dell'anno in cui li compie.</summary>
        public int age, birthday;
        /// <summary>Cosa ha fatto prima, in una frase: spiega classe, livello e mestiere.</summary>
        public string past = "";
        /// <summary>È solo di passaggio, con un gruppo di avventurieri.</summary>
        public bool guest;
        public string cls = "";
        public int level = 1, xp, money;
        public List<Trait> traits = new List<Trait>();
        public Desire desire;
        /// <summary>Gli piacciono: gli uomini, le donne.</summary>
        public bool likesMen, likesWomen;
        public List<Bond> bonds = new List<Bond>();
        public List<Trace> traces = new List<Trace>();
        /// <summary>Quello che si sta spegnendo: vecchi torti, amori, lutti lasciati perdere. La patrona ci può soffiare sopra.</summary>
        public List<Trace> embers = new List<Trace>();
        public bool dead, gone;
        /// <summary>È andato a crescere altrove, da bambino, quel giorno (0 = no): da grande può tornare.</summary>
        public int raised;
        /// <summary>Il giorno in cui se n’è andato da grande (0 = mai): anni dopo può arrivare un suo figlio.</summary>
        public int left;
        /// <summary>Da che giorno la sua famiglia sta in paese: chi discende dai primi ha 0. Sono i primi a tornare.</summary>
        public int line;
        /// <summary>Il racconto ha bisogno di lui: finché è così non muore, non parte e non cambia mestiere.</summary>
        public bool bound;
        /// <summary>Da che giorno abita qui; fino a quando è in viaggio; l'ultimo giorno in cui gli è successo qualcosa, e quale fatto.</summary>
        public int since, awayUntil, busyOn = -9, lastDeed = -1;
        /// <summary>Ferito fino a quel giorno.</summary>
        public int hurtUntil;

        public bool Is(Trait t) => traits.Contains(t);
        public Trace Has(Mark m) => traces.FirstOrDefault(t => t.mark == m);
        public Trace Has(Mark m, int about) => traces.FirstOrDefault(t => t.mark == m && t.about == about);
        public Bond With(int id) => bonds.FirstOrDefault(b => b.who == id);
        public int Feels(Person p) => With(p.id)?.value ?? 0;
        public Kin KinOf(Person p) => With(p.id)?.kin ?? Kin.None;
        public bool Adult => age >= Races.Adult(race);
        /// <summary>Ha già girato il mondo: può sempre ripartire.</summary>
        public bool Veteran => level >= 3;
        public bool Old => age >= Races.Span(race) * 0.75;
        public bool Taken => bonds.Any(b => b.kin == Kin.Spouse || b.kin == Kin.Betrothed);

        // Le parole che cambiano con il genere.
        public string O => female ? "a" : "o";
        public string Lo => female ? "la" : "lo";
        public string Gli => female ? "le" : "gli";
        public string Lui => female ? "lei" : "lui";
        /// <summary>A chi: "ad Ada", "a Brogh".</summary>
        public string Ad => (name[0] == 'A' ? "ad " : "a ") + name;
        public string E(string male, string fem) => female ? fem : male;

        /// <summary>Com'è uno per l'altro, a parole: "suo padre", "sua moglie". Null se non sono parenti.</summary>
        public string Calls(Person p) => KinOf(p) switch
        {
            Kin.Parent => p.E("suo padre", "sua madre"),
            Kin.Child => p.E("suo figlio", "sua figlia"),
            Kin.Sibling => p.E("suo fratello", "sua sorella"),
            Kin.Spouse => p.E("suo marito", "sua moglie"),
            Kin.Betrothed => p.E("il suo fidanzato", "la sua fidanzata"),
            _ => null
        };

        // ---------------------------------------------------------------- i dadi

        public enum Stat { Forza, Destrezza, Mente, Cuore }

        private static readonly Dictionary<string, Stat> Prime = new Dictionary<string, Stat>
        {
            ["guerriero"] = Stat.Forza, ["barbaro"] = Stat.Forza, ["paladino"] = Stat.Forza, ["ranger"] = Stat.Destrezza, ["ladro"] = Stat.Destrezza,
            ["mago"] = Stat.Mente, ["chierico"] = Stat.Mente, ["bardo"] = Stat.Cuore
        };

        /// <summary>Quanto aggiunge al d20: di più in quello che sa fare la sua classe, e salendo di livello.</summary>
        public int Mod(Stat s) => cls.Length > 0 && Prime[cls] == s ? 4 + level / 2 : (id * 7 + (int)s * 5) % 3 - 1 + level / 4;
        /// <summary>Quanto conta in uno scontro.</summary>
        public int Fight => 2 * level + Math.Max(Mod(Stat.Forza), Math.Max(Mod(Stat.Destrezza), Mod(Stat.Mente) - 1)) - (Old ? 2 : 0);
    }

    /// <summary>Quando si è grandi e quanto si vive, per razza (elfi, nani e gnomi crescono quasi in fretta come gli altri: se no i figli di oggi non diventano mai nessuno): serve anche per sapere chi c'è ancora dopo cento anni.</summary>
    public static class Races
    {
        private static readonly Dictionary<string, (int adult, int span)> Table = new Dictionary<string, (int, int)>
        {
            ["umani"] = (18, 80), ["nani"] = (25, 350), ["elfi"] = (30, 750), ["halfling"] = (20, 150), ["gnomi"] = (25, 400), ["dragonidi"] = (15, 80), ["tiefling"] = (18, 90), ["orchi"] = (13, 55)
        };

        public static readonly IReadOnlyList<string> All = Table.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        public static int Adult(string race) => Table.TryGetValue(race, out var r) ? r.adult : 18;
        public static int Span(string race) => Table.TryGetValue(race, out var r) ? r.span : 80;
    }
}
