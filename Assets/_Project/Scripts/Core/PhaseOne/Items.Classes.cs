using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un oggetto per ognuna delle otto classi dei compagni. Li può portare chiunque, ma il potere risponde solo alla classe giusta: Fosco li trova,
    /// ci fa una brutta figura e li passa a chi di dovere.
    /// </summary>
    public static partial class Items
    {
        private static Item[] ForClasses()
        {
            Item For(string cls, string id, string name, string icon, Slot slot, string quote, string perk, string title, string text)
            {
                var i = Give(Magic(id, name, icon, slot, quote), perk, title, text);
                i.Class = cls;
                return i;
            }
            var helm = For(Classes.Fighter, "elmo-veterano", "Elmo del veterano", "elmo", Slot.Testa, "Ha visto tutto. Io, da qui dentro, non vedo niente.", Veteran, "Già visto", "Recuperare energie toglie anche la paura.");
            helm.Defense = 1;
            return new[]
            {
                For(Classes.Barbarian, "bracciali-rissa", "Bracciali della rissa", "bracciali", Slot.Mani, "Me li sono provati e ho chiesto scusa a una sedia.", Brawl, "Un altro giro", "Un’Ira in più al giorno."),
                For(Classes.Bard, "liuto-corda", "Liuto con una corda in meno", "teatrino", Slot.Sinistra, "La corda che manca era quella giusta.", Verse, "A orecchio", "L’Ispirazione tira un dado più grande: 1d8, e 1d10 dal livello 5."),
                For(Classes.Cleric, "simbolo-consumato", "Simbolo consumato", "amuleto-salute", Slot.Collo, "Non si capisce più di chi era. Lui risponde lo stesso.", Fervor, "Prima di tutto", "La prima cura di ogni scontro rende il massimo."),
                helm,
                For(Classes.Rogue, "guanti-impronte", "Guanti senza impronte", "guanti", Slot.Mani, "Li ho persi due volte mentre li avevo addosso.", Traceless, "Mai stato qui", "Il primo Attacco furtivo di ogni scontro ha vantaggio."),
                For(Classes.Wizard, "cappello-maestro", "Cappello del maestro", "cappuccio-velato", Slot.Testa, "Dentro c’è scritto il nome di uno più bravo.", Spare, "Lezione privata", "Comincia ogni scontro con una carica in più."),
                For(Classes.Paladin, "giuramento-piegato", "Giuramento piegato in quattro", "lettera", Slot.Reliquia, "L’ho aperto. C’era scritto di non aprirlo.", Folded, "Parola data", "L’Imposizione delle mani cura 5 punti in più ogni volta."),
                For(Classes.Ranger, "stivali-sentiero", "Stivali del sentiero", "stivali", Slot.Piedi, "Sanno la strada. Non la dicono.", Trail, "Di qui si passa", "Ragnatele, spine e unto non lo fermano e non lo rallentano.")
            };
        }
    }
}
