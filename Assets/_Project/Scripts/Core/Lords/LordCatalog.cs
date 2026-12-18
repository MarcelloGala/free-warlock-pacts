using System.Collections.Generic;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Lords
{
    /// <summary>I 4 Lord del documento "Lord rivali e obiettivo finale" (nomi provvisori).</summary>
    public static class LordCatalog
    {
        public const string Divoratore = "divoratore";
        public const string Tessitrice = "tessitrice";
        public const string ReDiCenere = "re_di_cenere";
        public const string Custode = "custode";

        public static List<Lord> CreateAll()
        {
            var divoratore = new Lord(Divoratore, "Il Divoratore", "Fame, avidità",
                "Svuotare 5 granai o tesori: il mondo deve consumarsi.", Tessitrice, "#c9732c",
                new LordPersonality(concedi: 3, prezzo: 2, sostituisci: 1, rilancia: 4, taci: 1));
            divoratore.Seals.AddRange(new[]
            {
                new SealQuest("div1", Divoratore, "Svuotare il granaio del Duca", "valcorna", true, Tag.Inganno, Tag.Fuoco, Tag.Ricchezza),
                new SealQuest("div2", Divoratore, "Affondare la flotta dei mercanti", "porto", true, Tag.Danno, Tag.Ricchezza),
                new SealQuest("div3", Divoratore, "Rubare il tesoro di Altamura", "altamura", true, Tag.Inganno, Tag.Maschera),
                new SealQuest("div4", Divoratore, "Divorare il raccolto dei Salici", "salici", false, Tag.Bestie, Tag.Morte),
                new SealQuest("div5", Divoratore, "Saccheggiare le tombe di Kesh", "rovine", false, Tag.Ricchezza, Tag.Morte),
            });

            var tessitrice = new Lord(Tessitrice, "La Tessitrice di Sogni", "Desiderio, illusione",
                "Mettere 5 sovrani sotto incantesimo: il mondo deve dormire.", Divoratore, "#8e6bd1",
                new LordPersonality(concedi: 2, prezzo: 4, sostituisci: 3, rilancia: 1, taci: 1));
            tessitrice.Seals.AddRange(new[]
            {
                new SealQuest("tes1", Tessitrice, "Far sognare il Re il volto del Lord", "altamura", true, Tag.Mente, Tag.Fascino),
                new SealQuest("tes2", Tessitrice, "Incantare il Duca", "valcorna", true, Tag.Fascino, Tag.Inganno),
                new SealQuest("tes3", Tessitrice, "Addormentare il governatore", "portosalso", true, Tag.Mente),
                new SealQuest("tes4", Tessitrice, "Velare il santuario del bosco", "bosco", false, Tag.Visione, Tag.Ombra),
                new SealQuest("tes5", Tessitrice, "Tessere un sogno sulle Cripte", "cripte", false, Tag.Mente, Tag.Morte),
            });

            var reDiCenere = new Lord(ReDiCenere, "Il Re di Cenere", "Furia, cambiamento",
                "Far cadere 5 governi: il mondo deve bruciare e rinascere.", Custode, "#d14b3a",
                new LordPersonality(concedi: 4, prezzo: 1, sostituisci: 1, rilancia: 3, taci: 1));
            reDiCenere.Seals.AddRange(new[]
            {
                new SealQuest("rdc1", ReDiCenere, "Far scoppiare la rivolta delle gilde", "portosalso", true, Tag.Fascino, Tag.Vendetta),
                new SealQuest("rdc2", ReDiCenere, "Incendiare il palazzo", "altamura", true, Tag.Fuoco, Tag.Danno),
                new SealQuest("rdc3", ReDiCenere, "Spezzare il consiglio di Valcorna", "valcorna", true, Tag.Vendetta, Tag.Paura),
                new SealQuest("rdc4", ReDiCenere, "Sollevare i contrabbandieri", "porto", true, Tag.Inganno, Tag.Danno),
                new SealQuest("rdc5", ReDiCenere, "Accendere il vulcano dei Picchi", "picchi", false, Tag.Fuoco),
            });

            var custode = new Lord(Custode, "Il Custode Immoto", "Paura, stasi",
                "Sigillare 5 luoghi sacri: il mondo deve fermarsi.", ReDiCenere, "#5aa0b0",
                new LordPersonality(concedi: 2, prezzo: 2, sostituisci: 2, rilancia: 1, taci: 4));
            custode.Seals.AddRange(new[]
            {
                new SealQuest("cus1", Custode, "Sigillare le Cripte", "cripte", false, Tag.Catena, Tag.Paura),
                new SealQuest("cus2", Custode, "Fermare le campane di Altamura", "altamura", true, Tag.Paura, Tag.Difesa),
                new SealQuest("cus3", Custode, "Congelare la Palude", "palude", false, Tag.Morte, Tag.Difesa),
                new SealQuest("cus4", Custode, "Murare il tempio dei Picchi", "picchi", false, Tag.Catena, Tag.Lord),
                new SealQuest("cus5", Custode, "Zittire il porto", "porto", true, Tag.Paura, Tag.Ombra),
            });

            return new List<Lord> { divoratore, tessitrice, reDiCenere, custode };
        }
    }
}
