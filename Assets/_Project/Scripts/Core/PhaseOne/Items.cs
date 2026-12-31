using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Dove si indossa. L'ordine è quello salvato in <see cref="Kit.worn"/>: i nuovi in fondo.</summary>
    public enum Slot { Arma, Sinistra, Testa, Corpo, Schiena, Mani, Piedi, Collo, Anello, Reliquia, Nessuno }

    /// <summary>Come in Baldur's Gate: verde, blu, viola, oro. Dice anche a che livello si trova (vedi Items.Magic).</summary>
    public enum Rarity { Comune, NonComune, Raro, MoltoRaro, Leggendario }

    /// <summary>Le competenze di D&amp;D che servono per usare bene un oggetto.</summary>
    public enum Training { Nessuna, Semplici, Guerra, Leggere, Medie, Pesanti, Scudi }

    /// <summary>Le maestrie delle armi (SRD 5.2).</summary>
    public enum Mastery { Nessuna, Fendente, Sfiorare, Rapida, Spingere, Fiaccare, Rallentare, Atterrare, Incalzare }

    /// <summary>Un oggetto del gioco. L'icona è UI/Pixel/icone/<see cref="Icon"/>.</summary>
    public sealed class Item
    {
        public string Id, Name, Icon;
        /// <summary>Con l'articolo, per il racconto degli scontri: "la lama".</summary>
        public string The;
        /// <summary>Quello che ne pensa Fosco.</summary>
        public string Quote = "";
        public Slot Slot = Slot.Nessuno;
        public Rarity Rarity;
        public Training Needs;
        /// <summary>Da che livello si può trovare o comprare. Per le cose magiche viene da quanto valgono i loro bonus.</summary>
        public int Level = 1;

        // Armi.
        public int Dice = 1, Die;
        /// <summary>Il dado impugnandola con due mani, se l'altra è libera. 0 = non cambia.</summary>
        public int DieTwoHands;
        public bool TwoHanded, Far, Agile;
        public int ToHit, Damage;
        public Mastery Mastery;

        // Il resto.
        /// <summary>Armatura: la Difesa di base, e quanta destrezza ci si può aggiungere.</summary>
        public int Base, DexMax = 9;
        public int Defense, Life, Potions;
        /// <summary>In più per colpire con la Deflagrazione.</summary>
        public int BoltHit;
        /// <summary>Quanto si cammina in più, in passi da un metro e mezzo.</summary>
        public float Stride;
        public string Perk = "", PerkName = "", PerkText = "";
        public string Set = "";
        /// <summary>Per gli oggetti che non si indossano: a cosa servono.</summary>
        public string Use = "";

        /// <summary>Quello che permette di fare in uno scontro: una volta se si indossa, finché dura la scorta se si consuma (vedi <see cref="Fight"/>).</summary>
        public Act? Does;
        /// <summary>Arriva mezzo metro più in là di un braccio.</summary>
        public bool Long;
        /// <summary>Danni in più, ma solo da vicino; quanto resiste meglio alle magie; quanto si muove prima degli altri.</summary>
        public int Blow, Will, Initiative;
        /// <summary>Senza un patto non risponde.</summary>
        public bool Pact;
        /// <summary>La classe per cui funziona il suo potere (vedi <see cref="Classes"/>). Lo può portare chiunque, ma agli altri non fa niente.</summary>
        public string Class = "";
        /// <summary>Viene dal finale di una missione: non cade per caso e non si compra.</summary>
        public bool Earned;

        /// <summary>Serve a una storia: non si butta.</summary>
        public bool Story;

        internal Item Copy() => (Item)MemberwiseClone();

        public bool Wearable => Slot != Slot.Nessuno;
        public bool Stacks => !Wearable;
        /// <summary>Si consuma usandolo, ed è già in <see cref="Supplies"/>.</summary>
        public bool Spent => !Wearable && Supplies.Find(Id) != null;
        public string DamageText(bool twoHands) => $"{Dice}d{(twoHands && DieTwoHands > 0 ? DieTwoHands : Die)}";
    }

    /// <summary>Tutti gli oggetti che si possono trovare fino al livello 5. Armi e armature: regole SRD 5.2; i pezzi con un nome sono nostri.</summary>
    public static partial class Items
    {
        public const string RustyBlade = "lama-arrugginita", BentSword = "spada-storta", OldMace = "mazza-sbeccata", Longsword = "spada-lunga";
        public const string Padded = "tunica-imbottita", ChainMail = "maglia", ChainShirt = "giaco", Shield = "scudo", Boots = "stivali", Potion = "pozione";
        public const string WeaverSet = "tessitrice";
        /// <summary>I poteri degli oggetti, letti da <see cref="Fight"/>.</summary>
        public const string LiveTrap = "trappola-viva", Despair = "disperazione", Thirst = "sete", Echo = "eco", TautThread = "filo-teso", LooseThread = "filo-molle", SpiderStep = "passo-di-ragno", SoftFall = "caduta-lieve", Vigil = "veglia", Plot = "trama";

        private static Item Weapon(string id, string name, string the, int dice, int die, Mastery mastery, Training needs, Action<Item> more = null)
        {
            var i = new Item { Id = id, Name = name, Icon = id, The = the, Slot = Slot.Arma, Dice = dice, Die = die, Mastery = mastery, Needs = needs };
            more?.Invoke(i);
            return i;
        }

        private static Item Armor(string id, string name, int armor, int dex, Training needs, string quote) =>
            new Item { Id = id, Name = name, Icon = id, Slot = Slot.Corpo, Base = armor, DexMax = dex, Needs = needs, Quote = quote };

        private static Item Tale(string id, string name, string use) => new Item { Id = id, Name = name, Icon = id, Use = use, Story = true };
        private static Item Thing(string id, string name, string use) => new Item { Id = id, Name = name, Icon = id, Use = use };

        private static void Two(Item i) => i.TwoHanded = true;
        private static void Bow(Item i) => i.Far = i.TwoHanded = true;
        private static void Pole(Item i) => i.TwoHanded = i.Long = true;
        private static void Agile(Item i) => i.Agile = true;

        private const Training S = Training.Semplici, W = Training.Guerra;

        private static readonly Item[] Basics =
        {
            // Con cosa partono: niente maestria, sono roba vecchia.
            Weapon(RustyBlade, "Lama arrugginita", "la lama", 1, 6, Mastery.Nessuna, S, i => i.Quote = "Era qui prima di me. Credo."),
            Weapon(BentSword, "Spada storta", "la spada", 1, 8, Mastery.Nessuna, W, i => i.Quote = "Ottavia dice che è un difetto della guerra, non della spada."),
            Weapon(OldMace, "Mazza sbeccata", "la mazza", 1, 6, Mastery.Nessuna, S, i => { i.Icon = "mazza"; i.Quote = "Nello le ha dato un nome. Non lo dice."; }),

            Weapon("pugnale", "Pugnale", "il pugnale", 1, 4, Mastery.Rapida, S, i => { i.Agile = true; i.Quote = "Corto. Quindi devo stare vicino. No."; }),
            Weapon("randello", "Randello", "il randello", 1, 4, Mastery.Rallentare, S),
            Weapon("randello-pesante", "Randello pesante", "il randello", 1, 8, Mastery.Spingere, S, Two),
            Weapon("accetta", "Accetta", "l’accetta", 1, 6, Mastery.Incalzare, S),
            Weapon("martello-leggero", "Martello leggero", "il martello", 1, 4, Mastery.Rapida, S),
            Weapon("mazza", "Mazza ferrata", "la mazza", 1, 6, Mastery.Fiaccare, S),
            Weapon("bastone", "Bastone ferrato", "il bastone", 1, 6, Mastery.Atterrare, S, i => { i.DieTwoHands = 8; i.Quote = "Almeno se inciampo ho una scusa."; }),
            Weapon("falcetto", "Falcetto", "il falcetto", 1, 4, Mastery.Rapida, S),
            Weapon("lancia", "Lancia", "la lancia", 1, 6, Mastery.Fiaccare, S, i => i.DieTwoHands = 8),
            Weapon("giavellotto", "Giavellotto", "il giavellotto", 1, 6, Mastery.Rallentare, S),
            Weapon("fionda", "Fionda", "la fionda", 1, 4, Mastery.Rallentare, S, i => i.Far = true),
            Weapon("arco-corto", "Arco corto", "l’arco", 1, 6, Mastery.Incalzare, S, Bow),
            Weapon("balestra-leggera", "Balestra leggera", "la balestra", 1, 8, Mastery.Rallentare, S, i => { Bow(i); i.Quote = "Da lontano. Finalmente qualcuno mi capisce."; }),

            Weapon("spada-corta", "Spada corta", "la spada corta", 1, 6, Mastery.Incalzare, W, Agile),
            Weapon("scimitarra", "Scimitarra", "la scimitarra", 1, 6, Mastery.Rapida, W, Agile),
            Weapon("stocco", "Stocco", "lo stocco", 1, 8, Mastery.Incalzare, W, Agile),
            Weapon(Longsword, "Spada lunga", "la spada lunga", 1, 8, Mastery.Fiaccare, W, i => i.DieTwoHands = 10),
            Weapon("ascia", "Ascia da battaglia", "l’ascia", 1, 8, Mastery.Atterrare, W, i => i.DieTwoHands = 10),
            Weapon("martello", "Martello da guerra", "il martello", 1, 8, Mastery.Spingere, W, i => i.DieTwoHands = 10),
            Weapon("piccone", "Piccone da guerra", "il piccone", 1, 8, Mastery.Fiaccare, W, i => i.DieTwoHands = 10),
            Weapon("mazzafrusto", "Mazzafrusto", "il mazzafrusto", 1, 8, Mastery.Fiaccare, W),
            Weapon("stella", "Stella del mattino", "la stella del mattino", 1, 8, Mastery.Fiaccare, W),
            Weapon("tridente", "Tridente", "il tridente", 1, 8, Mastery.Atterrare, W, i => i.DieTwoHands = 10),
            Weapon("spadone", "Spadone", "lo spadone", 2, 6, Mastery.Sfiorare, W, Two),
            Weapon("ascia-bipenne", "Ascia bipenne", "l’ascia bipenne", 1, 12, Mastery.Fendente, W, Two),
            Weapon("alabarda", "Alabarda", "l’alabarda", 1, 10, Mastery.Fendente, W, Pole),
            Weapon("arco-lungo", "Arco lungo", "l’arco lungo", 1, 8, Mastery.Rallentare, W, Bow),

            Weapon("pugnale-seta", "Pugnale di seta", "il pugnale di seta", 1, 4, Mastery.Rapida, S, i =>
            {
                i.Rarity = Rarity.Raro;
                i.Agile = true;
                i.ToHit = 1;
                Give(i, LiveTrap, "Trappola viva", "1d6 danni in più a chi è bloccato in una ragnatela.");
                i.Quote = "È tiepido. Perché è tiepido?";
            }),
            Weapon("ascia-boia", "Ascia del boia", "l’ascia del boia", 1, 12, Mastery.Fendente, W, i =>
            {
                i.Rarity = Rarity.Raro;
                i.TwoHanded = true;
                i.Damage = 1;
                Give(i, Despair, "Disperazione", "2 danni in più quando chi la porta è sotto metà vita.");
                i.Quote = "E questa dovrei alzarla io?";
            }),
            Weapon("falcione-sogno", "Falcione del sogno", "il falcione", 1, 8, Mastery.Fiaccare, W, i =>
            {
                i.Rarity = Rarity.Leggendario;
                i.Set = WeaverSet;
                i.DieTwoHands = 10;
                i.ToHit = i.Damage = 1;
                Give(i, Thirst + " " + Echo, "Sete ed Eco del patto", "Se abbatte qualcuno recupera 3 metri di movimento. Dopo un colpo a segno, la prossima Deflagrazione fa 2 danni in più.");
                i.Quote = "Mi ha chiamato per nome.";
            }),

            new Item { Id = Shield, Name = "Scudo", Icon = Shield, Slot = Slot.Sinistra, Needs = Training.Scudi, Defense = 2, Quote = "Posso nascondermi tutto qui dietro?" },
            Give(new Item { Id = "globo", Name = "Globo avvolto", Icon = "globo", Slot = Slot.Sinistra, Rarity = Rarity.Raro, Set = WeaverSet, BoltHit = 1, Quote = "Dentro si muove qualcosa." },
                TautThread, "Filo teso", "Quando lo controlli tu, la Deflagrazione fa 2 danni in più."),

            new Item { Id = "elmo", Name = "Elmo di ferro", Icon = "elmo", Slot = Slot.Testa, Defense = 1, Quote = "Sento solo il mio respiro. Bene." },
            Give(new Item { Id = "cappuccio-velato", Name = "Cappuccio velato", Icon = "cappuccio-velato", Slot = Slot.Testa, Rarity = Rarity.Raro, Set = WeaverSet, Quote = "Così non mi riconosce nessuno." },
                LooseThread, "Filo molle", "Quando fa da solo, +2 alla Difesa."),

            Armor(Padded, "Tunica imbottita", 11, 9, Training.Leggere, "Sa ancora di casa."),
            Armor("cuoio-borchiato", "Cuoio borchiato", 12, 9, Training.Leggere, "Cigola, ma tiene."),
            Armor(ChainShirt, "Giaco di maglia", 13, 2, Training.Medie, "Fredda. Buca per la testa: una. Bene."),
            Armor("corazza", "Corazza di piastre", 14, 2, Training.Medie, "Sono una pentola."),
            Armor(ChainMail, "Cotta di maglia", 16, 0, Training.Pesanti, "Pesa quanto mia zia."),
            Give(new Item { Id = "tunica-seta", Name = "Tunica di seta", Icon = "tunica-seta", Slot = Slot.Corpo, Rarity = Rarity.Raro, Set = WeaverSet, Base = 11, Needs = Training.Leggere, BoltHit = 1, Quote = "L’ha tessuta… lei? Con cosa?" },
                SpiderStep, "Passo di ragno", "Le ragnatele non bloccano chi la porta, e finché ci sta dentro lo colpiscono a fatica."),

            new Item { Id = "zaino", Name = "Zaino da viaggio", Icon = "zaino", Slot = Slot.Schiena, Potions = 1, Quote = "Pesa, ma dentro c’è la merenda." },
            new Item { Id = "mantello", Name = "Mantello da viaggio", Icon = "mantello", Slot = Slot.Schiena, Quote = "Tiene lontana la pioggia. Solo la pioggia." },
            Give(new Item { Id = "mantello-tela", Name = "Mantello della tela", Icon = "mantello-tela", Slot = Slot.Schiena, Rarity = Rarity.Raro, Set = WeaverSet, Stride = 1, Quote = "Svolazza anche senza vento." },
                SoftFall, "Caduta lieve", "Una volta a scontro, se finisce in una fossa risale."),
            new Item { Id = "bracciali", Name = "Bracciali di cuoio", Icon = "bracciali", Slot = Slot.Mani, Quote = "Almeno i polsi sono salvi." },
            new Item { Id = "guanti", Name = "Guanti scuri", Icon = "guanti", Slot = Slot.Mani, Quote = "Così non si vede che tremo." },
            new Item { Id = Boots, Name = "Stivali robusti", Icon = Boots, Slot = Slot.Piedi, Quote = "Finalmente non è pietra fredda." },
            new Item { Id = "amuleto-salute", Name = "Amuleto della salute", Icon = "amuleto-salute", Slot = Slot.Collo, Rarity = Rarity.Raro, Life = 6, Quote = "Mi batte più forte il cuore. Va bene?" },
            new Item { Id = "anello-protezione", Name = "Anello di protezione", Icon = "anello-protezione", Slot = Slot.Anello, Rarity = Rarity.Raro, Defense = 1, Quote = "Non viene più via." },
            Give(new Item { Id = "occhio-insonne", Name = "Occhio insonne", Icon = "occhio-insonne", Slot = Slot.Reliquia, Rarity = Rarity.Raro, Quote = "Mi fissa. Mi fissa sempre." },
                Vigil, "Veglia", "Ricevi 1 Potere in più a ogni scontro vinto da chi lo porta."),
            Give(new Item { Id = "fuso", Name = "Fuso della Tessitrice", Icon = "fuso", Slot = Slot.Reliquia, Rarity = Rarity.Leggendario, Set = WeaverSet, Quote = "Lei lo rivuole indietro, vero?" },
                Plot, "Trama", "Ricevi 2 Potere in più a ogni scontro vinto da chi lo porta."),

            Thing(Potion, "Pozione di cura", "Cura 2d4+2. Nello scontro si beve con l’azione bonus. Una volta bevuta è finita."),
            Thing("gemma", "Ametista", "Brilla. Qualcuno la pagherà."),
            Thing("pelle-lupo", "Pelle di lupo", "Un conciatore la pagherà."),
            Thing("zanna", "Zanna", "Un trofeo. Qualcuno ci fa collane."),
            Thing("seta-ragno", "Seta di ragno", "Resistente e un po’ appiccicosa."),
            Thing("razione", "Razioni", "Pane, formaggio e un’altra cosa."),
            Thing("corda", "Corda", "Nove metri. Forse otto."),
            Thing("torcia", "Torcia", "Fa luce. Spenta, fa bastone."),
            Thing("candela", "Candela", "Già usata a metà."),
            Thing("chiave", "Chiave arrugginita", "Apre qualcosa, da qualche parte."),
            Thing("lettera", "Lettera sigillata", "Non è indirizzata a voi."),
            Thing("fibbia", "Fibbia d’ottone", "Teneva su i pantaloni di qualcuno."),
            Thing("dado-osso", "Dadi d’osso", "Uno dei due ha sei volte il sei."),
            Thing("campanella", "Campanella", "Suona stonata."),
            Tale("fiaschetta", "Fiaschetta d’argento", "Di Bolas, il gufo. Ci sta una pozione di scorta in più."),
            Tale("stuzzicadenti", "Stuzzicadenti", "È tornato indietro."),
            Tale("spazzolino", "Spazzolino", "È tornato indietro. Le setole sono state contate."),
            Tale("moneta-falsa", "Moneta che non vale niente", "È tornata indietro."),
            Tale("lampada", "Lampada", "Fa luce, quando ne ha voglia."),
            Tale("pietra-segno", "Pietra con un segno", "Non serve a niente."),
            Tale("pietra-tiepida", "Pietra tiepida", "La reliquia della cripta. Batte."),
            Tale("borsa-conservante", "Borsa Conservante", "Dentro ci sta tutto: l’inventario non finisce più.")
        };

        private static Item Give(Item i, string perk, string name, string text)
        {
            i.Perk = perk;
            i.PerkName = name;
            i.PerkText = text;
            return i;
        }

        /// <summary>Tutto quello che c'è. Le cose che si consumano, quelle magiche e quelle delle missioni stanno in Items.More.</summary>
        public static readonly Item[] All = Weigh(Basics.Concat(More()).ToArray());

        private static readonly Dictionary<string, Item> ById = All.ToDictionary(i => i.Id);

        public static Item Find(string id) => id != null && ById.TryGetValue(id, out var i) ? i : null;

        public static string Name(Rarity r) => r == Rarity.NonComune ? "non comune" : r == Rarity.MoltoRaro ? "molto raro" : r.ToString().ToLowerInvariant();

        public static string Name(Mastery m) => m.ToString();

        public static string Text(Mastery m) => m switch
        {
            Mastery.Fendente => "Il colpo prende anche un secondo nemico vicino, senza il bonus ai danni.",
            Mastery.Sfiorare => "Se manca, fa comunque danni pari al bonus.",
            Mastery.Rapida => "Dopo un colpo a segno può colpire ancora con l’azione bonus.",
            Mastery.Spingere => "Chi viene colpito arretra di 3 metri.",
            Mastery.Fiaccare => "Chi viene colpito ha svantaggio al suo prossimo attacco.",
            Mastery.Rallentare => "Chi viene colpito perde 3 metri di movimento nel suo turno.",
            Mastery.Atterrare => "Chi viene colpito può resistere, altrimenti cade a terra.",
            Mastery.Incalzare => "Dopo un colpo ha vantaggio sul prossimo contro lo stesso nemico.",
            _ => ""
        };

        public static string Name(Training t) => t switch
        {
            Training.Semplici => "armi semplici", Training.Guerra => "armi da guerra", Training.Leggere => "armature leggere",
            Training.Medie => "armature medie", Training.Pesanti => "armature pesanti", Training.Scudi => "scudi", _ => ""
        };

        public static readonly string[] SlotNames = { "Arma", "Mano sinistra", "Testa", "Corpo", "Schiena", "Mani", "Piedi", "Collo", "Anello", "Reliquia" };

        /// <summary>I bonus del set della Tessitrice, a quanti pezzi scattano.</summary>
        public static readonly (int Pieces, string Text)[] WeaverBonus =
        {
            (2, "+1 a colpire con la Deflagrazione."),
            (4, "Chi esce da una ragnatela resta rallentato per un turno."),
            (6, "Una volta a scontro, Fosco riprende una carica quando un nemico resta nella tela.")
        };
    }
}
