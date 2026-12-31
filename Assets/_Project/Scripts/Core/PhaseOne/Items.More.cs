using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il resto dell'elenco: le armi e le armature che mancavano (SRD 5.2), quello che si consuma, la prima serie di oggetti magici e i pezzi che si
    /// guadagnano finendo le missioni con un filo. Finché le immagini sono ferme usano le icone che ci sono già.
    /// </summary>
    public static partial class Items
    {
        // Quello che si consuma.
        public const string Greater = "pozione-maggiore", Antidote = "antitossina", Fire = "fuoco-alchimista", Oil = "olio", HolyWater = "acqua-santa", Caltrops = "triboli", Snare = "tagliola", Satchel = "borsa-guaritore",
            WebScroll = "pergamena-ragnatela", SleepScroll = "pergamena-ninna-nanna", ShadowScroll = "pergamena-tela-ombra";

        /// <summary>Altri poteri degli oggetti.</summary>
        public const string Insight = "indizio", Elven = "passo-elfico", CleanAir = "aria-pulita", Feather = "piuma", BeastPeace = "pace-bestie", Loner = "isolato", Undead = "contro-i-morti",
            Discount = "sconto", Button = "bottone-cucito", Ribbon = "fiocco-dagna";

        public const string PlusOne = "-1", MagicShield = "scudo-1", Lockpicks = "grimaldelli-dagna";

        // I pezzi delle missioni con un filo: tre per missione, secondo il finale.
        public const string MillLantern = "lanterna-mulino", BearCloak = "mantello-orsa", GiftClaw = "artiglio-dono", Cowbell = "campanaccio", KidnapperKnife = "pugnale-rapitore", Apron = "grembiule",
            CarterWhip = "frusta-carrettiere", CaravanSeal = "sigillo-carovana", BrokenWheel = "ruota-spezzata", Candelabrum = "candelabro", BlessedCandle = "candela-benedetta", BlackCandle = "candela-nera";

        private static Item With(Item i, Action<Item> more)
        {
            more(i);
            return i;
        }

        private static Item Magic(string id, string name, string icon, Slot slot, string quote, Action<Item> more = null)
        {
            var i = new Item { Id = id, Name = name, Icon = icon, Slot = slot, Rarity = Rarity.Raro, Quote = quote };
            more?.Invoke(i);
            return i;
        }

        private static Item Prize(string id, string name, string icon, Slot slot, string quote, Action<Item> more = null)
        {
            var i = Magic(id, name, icon, slot, quote, more);
            i.Earned = true;
            return i;
        }

        private static Item Supply(string id, string name, string icon, string use, Act? does, string quote) => new Item { Id = id, Name = name, Icon = icon, Use = use, Does = does, Quote = quote };

        private static List<Item> More()
        {
            Item Icon(Item i, string icon, string quote = "")
            {
                (i.Icon, i.Quote) = (icon, quote);
                return i;
            }
            var arms = new List<Item>
            {
                Icon(Weapon("dardo", "Dardo", "il dardo", 1, 4, Mastery.Incalzare, S, i => i.Agile = i.Far = true), "giavellotto", "È piccolo, e poi va via. Mi somiglia."),
                Icon(Weapon("cerbottana", "Cerbottana", "la cerbottana", 1, 1, Mastery.Incalzare, W, i => i.Far = true), "fionda", "Devo solo non respirare al contrario."),
                Icon(Weapon("frusta", "Frusta", "la frusta", 1, 4, Mastery.Rallentare, W, i => i.Agile = i.Long = true), "corda", "Mi sono colpito l’orecchio. Il mio."),
                Icon(Weapon("falcione-asta", "Falcione in asta", "il falcione", 1, 10, Mastery.Sfiorare, W, Pole), "alabarda", "Un coltello che non vuole vicini."),
                Icon(Weapon("picca", "Picca", "la picca", 1, 10, Mastery.Spingere, W, Pole), "lancia", "Con questa saluto la gente da dove mi piace."),
                Icon(Weapon("lancia-cavaliere", "Lancia da cavaliere", "la lancia da cavaliere", 1, 10, Mastery.Atterrare, W, Pole), "lancia", "Manca il cavallo. Non lo dico a nessuno."),
                Icon(Weapon("maglio", "Maglio", "il maglio", 2, 6, Mastery.Atterrare, W, Two), "martello", "L’ho spostato di un dito. Ho finito."),
                Icon(Weapon("balestra-mano", "Balestra a mano", "la balestra a mano", 1, 6, Mastery.Incalzare, W, i => i.Far = true), "balestra-leggera", "Piccola e cattiva. Come mia zia."),
                Icon(Weapon("balestra-pesante", "Balestra pesante", "la balestra pesante", 1, 10, Mastery.Spingere, W, Bow), "balestra-leggera", "Per caricarla ci vuole un piede. O un amico."),
                Icon(Weapon("pistola", "Pistola", "la pistola", 1, 10, Mastery.Incalzare, W, i => i.Far = true), "fionda", "Fa rumore prima di fare male. Io faccio il contrario."),
                Icon(Weapon("moschetto", "Moschetto", "il moschetto", 1, 12, Mastery.Rallentare, W, Bow), "balestra-leggera", "Non ci guardo più dentro. Me l’hanno spiegato.")
            };
            var all = new List<Item>(arms);
            all.AddRange(Basics.Concat(arms).Where(i => i.Slot == Slot.Arma && i.Rarity == Rarity.Comune && i.Mastery != Mastery.Nessuna).SelectMany(i => new[] { Forged(i, 1, "È uguale all’altra. Però questa lo sa."), Forged(i, 2, "Mi corregge la presa. Senza parlare, ma si capisce.") }));
            all.AddRange(new[]
            {
                Armor("cuoio", "Armatura di cuoio", 11, 9, Training.Leggere, "Era una mucca. Adesso siamo in due ad avere paura."),
                Icon(Armor("pelle", "Armatura di pelle", 12, 2, Training.Medie, ""), "cuoio", "Puzza di qualcosa che ha perso."),
                Icon(Armor("scaglie", "Corazza a scaglie", 14, 2, Training.Medie, ""), "corazza", "Faccio il rumore di un cassetto di posate."),
                Icon(Armor("mezza-armatura", "Mezza armatura", 15, 2, Training.Medie, ""), "corazza", "E l’altra metà chi ce l’ha?"),
                Icon(Armor("anelli", "Corazza ad anelli", 14, 0, Training.Pesanti, ""), "maglia", "Tanti anelli e nessuno mi ha chiesto in sposo."),
                Icon(Armor("strisce", "Corazza a strisce", 17, 0, Training.Pesanti, ""), "corazza", "Mi piego solo da una parte. Quella sbagliata."),
                Icon(Armor("armatura-completa", "Armatura completa", 18, 0, Training.Pesanti, ""), "corazza", "Se cado resto lì. Bussate."),

                Supply(Greater, "Pozione di cura maggiore", "pozione-grande", "Cura 4d4+4. Nello scontro si beve con l’azione bonus.", Act.PozioneMaggiore, "Sa di ciliegia e di soldi."),
                Supply(Antidote, "Antitossina", "antidoto", "Toglie il veleno. Nello scontro si beve con l’azione bonus.", Act.Antitossina, "Il sapore è peggio. Lo fanno apposta."),
                Supply(Fire, "Fuoco dell’alchimista", "lampada", "Si lancia da lontano: se il nemico non lo evita, 1d4 subito e 1d4 a ogni suo turno finché non lo spegne.", Act.Fuoco, "Non agitare. Io mi agito già da solo."),
                Supply(Oil, "Olio", "fiaschetta", "Si lancia con l’azione bonus: il prossimo fuoco su quel nemico fa 5 danni in più.", Act.Olio, "Non è per l’insalata. Ho chiesto."),
                Supply(HolyWater, "Acqua santa", "pozione", "Si lancia da lontano su chi è già morto: 2d8 danni, la metà se resiste.", Act.AcquaSanta, "A me fa solo un po’ di prurito."),
                Supply(Caltrops, "Triboli", "stella", "Si spargono a terra: i nemici che ci passano e non li evitano subiscono 1 danno e restano bloccati per un turno.", Act.Triboli, "Finalmente qualcuno che soffre più di me a camminare."),
                Supply(Snare, "Tagliola", "zanna", "La mettono da soli prima di uno scontro duro: 1d4 al primo nemico che ci passa, e resta bloccato.", null, "Si carica col piede. Quello degli altri."),
                Supply(Satchel, "Borsa del guaritore", "preghiera", "Chi rialza un compagno la usa da sola: si rimette in piedi con metà della vita invece di un quarto.", null, "Bende, ago, filo. Il filo l’ho guardato male."),
                Supply(WebScroll, "Pergamena: Ragnatela", "pergamena", "Lancia Ragnatela una volta senza spendere cariche. La sa leggere solo chi ha un patto.", Act.Ragnatela, "C’è scritto «tira». Non dice cosa."),
                Supply(SleepScroll, "Pergamena: Ninna nanna", "pergamena", "Lancia Ninna nanna una volta senza spendere cariche. La sa leggere solo chi ha un patto.", Act.NinnaNanna, "Mi si chiudono gli occhi alla seconda ri..."),
                Supply(ShadowScroll, "Pergamena: Tela d’ombra", "pergamena", "Lancia Tela d’ombra una volta senza spendere cariche. La sa leggere solo chi ha un patto.", Act.TelaOmbra, "È tutta nera. L’ho letta lo stesso."),

                Magic(MagicShield, "Scudo +1", "scudo-ferro", Slot.Sinistra, "Si mette davanti da solo. Lo capisco poco.", i => (i.Needs, i.Defense) = (Training.Scudi, 3)),
                Magic("scudo-2", "Scudo +2", "scudo-ferro", Slot.Sinistra, "Para anche i discorsi.", i => (i.Needs, i.Defense) = (Training.Scudi, 4)),
                Magic("bacchetta-dardi", "Bacchetta dei dardi", "deflagrazione", Slot.Sinistra, "Punta dove vuole lei, e fa bene.", i => Give(i, "", "Dardi", "Una volta a scontro, tre dardi che non mancano mai: 1d4+1 ognuno.").Does = Act.Dardi),
                Magic("bacchetta-ragnatele", "Bacchetta delle ragnatele", "ragnatela", Slot.Sinistra, "Lei dice che è un’imitazione.", i =>
                {
                    Give(i, "", "Ragnatela", "Una volta a scontro lancia Ragnatela senza spendere cariche. Risponde solo a chi ha un patto.").Does = Act.Ragnatela;
                    i.Pact = true;
                }),
                Magic("elmo-comprensione", "Elmo della comprensione", "elmo", Slot.Testa, "Adesso capisco tutti. Era meglio prima.", i => Give(i, Insight, "Un indizio in più", "Nelle missioni il gruppo capisce sempre com’è andata davvero.")),
                Magic("mantello-elfico", "Mantello elfico", "mantello", Slot.Schiena, "L’ho posato un attimo e non l’ho più trovato. Ce l’avevo addosso.", i => Give(i, Elven, "Passo elfico", "Comincia ogni scontro senza che i nemici si accorgano di lui, finché non colpisce.")),
                Magic("mantello-protezione", "Mantello della protezione", "mantello", Slot.Schiena, "Mi abbraccia. Un po’ troppo.", i => i.Defense = i.Will = 1),
                Magic("guanti-orco", "Guanti del potere orchesco", "guanti", Slot.Mani, "Ho stretto la mano a uno. Mi dispiace.", i => i.Blow = 2),
                Magic("stivali-molleggiati", "Stivali molleggiati", "stivali", Slot.Piedi, "Scendere le scale è diventato un problema.", i => i.Stride = 2),
                Magic("collana-adattamento", "Collana dell’adattamento", "amuleto-salute", Slot.Collo, "Respiro bene anche vicino a Ottavia dopo gli allenamenti.", i => Give(i, CleanAir, "Aria pulita", "Il veleno non gli fa niente.")),
                Magic("anello-caduta", "Anello della caduta morbida", "anello-protezione", Slot.Anello, "Cado come sempre. È l’arrivo che è cambiato.", i => Give(i, Feather, "Come una piuma", "Se finisce in una fossa torna su, tutte le volte.")),
                Magic("anello-ariete", "Anello dell’ariete", "anello-protezione", Slot.Anello, "Ho indicato una porta. Adesso è un’entrata.", i => Give(i, "", "Ariete", "Una volta a scontro, 2d10 da lontano, e il nemico arretra di 3 metri.").Does = Act.Ariete),

                Prize(MillLantern, "Lanterna del mulino", "lampada", Slot.Sinistra, "Fa luce anche dove non guardo. Purtroppo.", i => i.Initiative = 5),
                Prize(Lockpicks, "Grimaldelli di Dagna", "chiave", Slot.Nessuno, "Me li ha dati e ha detto «impara». Non ha detto cosa.", i =>
                {
                    i.Use = "Aprono una porta per missione, e dietro c’è quasi sempre la verità: finché Fosco li ha, il gruppo capisce com’è andata davvero.";
                    i.Perk = Insight;
                }),
                Prize(Ribbon, "Fiocco di Dagna", "seta-ragno", Slot.Nessuno, "Suo padre crede che sia sepolto con lei.", i =>
                {
                    i.Use = "Finché Fosco lo ha, nel primo sogno che fai a qualcuno in un paese nuovo la paura parte più bassa.";
                    i.Perk = Ribbon;
                }),
                Prize(BearCloak, "Mantello dell’orsa", "pelle-lupo", Slot.Schiena, "Nello non mi guarda quando lo metto.", i => i.Defense = 1),
                Prize(GiftClaw, "Artiglio in dono", "zanna", Slot.Collo, "Me l’ha lasciato lei. Credo sia un complimento.", i => Give(i, BeastPeace, "Una di famiglia", "Le bestie non attaccano mai per prime.")),
                Prize(Cowbell, "Campanaccio", "campanella", Slot.Collo, "Adesso so sempre dove sono.", i => Give(i, "", "Din don", "Una volta a scontro, con l’azione bonus, spaventa una bestia.").Does = Act.Campanaccio),
                With(Weapon(KidnapperKnife, "Pugnale del rapitore", "il pugnale", 1, 4, Mastery.Rapida, S, i => i.Agile = true), i =>
                {
                    (i.Icon, i.Rarity, i.Earned, i.Quote) = ("pugnale", Rarity.Raro, true, "Aspetta che uno resti solo. Non mi piace come ragiona.");
                    Give(i, Loner, "Da soli", "+1 a colpire chi non ha nessun amico vicino.");
                }),
                Prize(Apron, "Grembiule del garzone", "cuoio", Slot.Corpo, "Ha una tasca per ogni errore.", i => (i.Needs, i.Base, i.Potions) = (Training.Leggere, 11, 1)),
                Prize(Button, "Bottone cucito", "fibbia", Slot.Nessuno, "Era sulla giacca di uno che non si ricorda più di me.", i =>
                {
                    i.Use = "Finché Fosco lo ha, nei paesi il Sospetto cala più in fretta.";
                    i.Perk = Button;
                }),
                With(Weapon(CarterWhip, "Frusta del carrettiere", "la frusta", 1, 6, Mastery.Rallentare, S, i => i.Agile = i.Long = true), i =>
                {
                    (i.Icon, i.Rarity, i.Earned, i.Quote) = ("corda", Rarity.Raro, true, "I cavalli la rispettavano. Io la temo.");
                    Give(i, Hunter, "Oh, fermi", "2 danni in più a chi è bloccato, rallentato o a terra.");
                }),
                Prize(CaravanSeal, "Sigillo della carovana", "fibbia", Slot.Anello, "Lo mostro e i prezzi si vergognano.", i => Give(i, Discount, "Prezzi da amici", "Chi lo porta al mercato spende un quinto in meno, e vende a un quinto in più.")),
                Prize(BrokenWheel, "Ruota spezzata", "scudo", Slot.Sinistra, "Non gira più. Però ferma.", i => Give(i, "", "Di qui non si passa", "Una volta a scontro, da lontano, blocca un nemico per un turno se non la evita.").Does = Act.Ruota),
                With(Weapon(Candelabrum, "Candelabro", "il candelabro", 1, 6, Mastery.Fiaccare, S), i =>
                {
                    (i.Icon, i.Rarity, i.Earned, i.Quote) = ("mazza", Rarity.Raro, true, "Tre candele e uno spigolo.");
                    Give(i, Undead, "Lascia in pace i morti", "1d6 danni in più a chi è già morto.");
                }),
                Prize(BlessedCandle, "Candela benedetta", "candela", Slot.Sinistra, "Brucia e non si consuma. Come Nello.", i => Give(i, "", "Una luce accesa", "Una volta a scontro, con l’azione bonus, cura 1d8+3 al compagno messo peggio.").Does = Act.CandelaBenedetta),
                Prize(BlackCandle, "Candela nera", "candela", Slot.Reliquia, "Fa buio. Non chiedetemi come.", i => Give(i, Vigil, "Fumo", "Ricevi 1 Potere in più a ogni scontro vinto da chi la porta."))
            });
            // Quelle che costano troppo per cominciare.
            foreach (var i in all.Where(i => i.Id == "pistola" || i.Id == "moschetto" || i.Id == "mezza-armatura" || i.Id == "strisce" || i.Id == "armatura-completa")) i.Level = 3;
            var common = Basics.Concat(all).Where(i => i.Rarity == Rarity.Comune).ToList();
            all.AddRange(common.Where(i => i.Slot == Slot.Corpo).SelectMany(i => new[] { Forged(i, 1, "Non è cambiato niente. Tranne che adesso funziona."), Forged(i, 2, "Una freccia ha chiesto scusa.") }).ToList());
            all.AddRange(Enchanted(common));
            all.AddRange(ForClasses());
            all.AddRange(Keepsakes.Things());
            return all;
        }
    }
}
