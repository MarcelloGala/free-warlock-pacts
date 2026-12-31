using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Quanto vale un oggetto magico, e a che livello si può trovare. Ogni bonus ha un prezzo in punti, e un oggetto di livello N ne vale al massimo N:
    /// così quello che si trova al 2 non è mai più forte di quello che si trova al 5. Il livello non si scrive a mano, viene dai bonus.
    /// </summary>
    public static partial class Items
    {
        // Poteri nuovi, letti da Fight.Magic.
        public const string Stubborn = "ostinato", Opener = "primo-colpo", Finisher = "mietitore", Hunter = "in-trappola", Hermit = "solitario", Cornered = "spalle-al-muro", Thorny = "riccio", Leech = "sanguisuga",
            Mended = "buona-cura", Spark = "scintilla", Storm = "tempesta", Jinx = "malaugurio", Flame = "lama-accesa", Keen = "occhio-fino", Second = "seconda-occasione", Blurred = "sfocato", Spare = "carica-in-piu",
            Haste = "scatto", Escort = "scorta", Regrowth = "ricrescita", Runaway = "fuggiasco";

        // I poteri dei rari di classe, letti da Fight.ClassItems.
        public const string Brawl = "un-ira-in-piu", Verse = "dado-piu-grande", Fervor = "prima-cura", Veteran = "veterano", Traceless = "senza-impronte", Folded = "giuramento", Trail = "sentiero";

        public const string PlusTwo = "-2";

        /// <summary>In una classe a parte, perché ci sia già quando si costruisce <see cref="All"/>.</summary>
        private static class Budget
        {
            /// <summary>Quanti punti vale ogni potere. Numeri nostri.</summary>
            public static readonly Dictionary<string, float> Points = new Dictionary<string, float>
            {
                [Stubborn] = 1.5f, [Opener] = 1, [Finisher] = 2.2f, [Hunter] = 1.5f, [Hermit] = 1.5f, [Cornered] = 2.2f, [Thorny] = 2, [Leech] = 2.2f, [Mended] = 1.5f, [Spark] = 1.5f, [Storm] = 2.5f, [Jinx] = 2.5f, [Flame] = 3.5f,
                [Keen] = 1.5f, [Second] = 3.8f, [Blurred] = 4.5f, [Spare] = 4.5f, [Haste] = 1, [Escort] = 2.2f, [Regrowth] = 3.2f, [Runaway] = 1,
                [LiveTrap] = 1.5f, [Despair] = 1, [Thirst] = 1, [Echo] = 1, [TautThread] = 1.5f, [LooseThread] = 1.5f, [SpiderStep] = 1.5f, [SoftFall] = 0.5f, [Vigil] = 1.5f, [Plot] = 3,
                [Insight] = 1, [Elven] = 2.2f, [CleanAir] = 1, [Feather] = 1, [BeastPeace] = 1, [Loner] = 1, [Undead] = 1.5f, [Discount] = 1, [Button] = 1, [Ribbon] = 1,
                [Brawl] = 2.5f, [Verse] = 1.5f, [Fervor] = 2.2f, [Veteran] = 1.5f, [Traceless] = 1.5f, [Folded] = 2.5f, [Trail] = 1.5f
            };
            public static readonly Dictionary<Act, float> Deeds = new Dictionary<Act, float> { [Act.Dardi] = 2.2f, [Act.Ragnatela] = 1.8f, [Act.Ariete] = 2.5f, [Act.Campanaccio] = 1, [Act.Ruota] = 1.5f, [Act.CandelaBenedetta] = 1.8f };
        }

        /// <summary>I punti dei soli poteri: quelli che non si leggono nei numeri della scheda.</summary>
        public static float PowersOf(Item i) => i.Perk.Split(' ').Where(p => p.Length > 0).Sum(p => Budget.Points[p]) + (i.Wearable && i.Does is { } does ? Budget.Deeds[does] : 0);

        /// <summary>Quanto vale in tutto, in più di uno comune uguale.</summary>
        public static float Worth(Item i)
        {
            var usual = i.Slot == Slot.Sinistra && i.Needs == Training.Scudi ? 2 : i.Slot == Slot.Testa ? 1 : 0;
            return PowersOf(i) + (i.ToHit + i.Damage + i.BoltHit + i.Blow) * 1.25f + Math.Max(0, i.Defense - usual) * 2.1f + i.Will * 0.5f + i.Life * 0.35f + i.Stride * 0.8f + i.Initiative * 0.3f + i.Potions * 0.5f;
        }

        /// <summary>I leggendari non sbocciano a un livello: li dà una storia.</summary>
        private static int LevelFor(Item i) => i.Rarity == Rarity.Comune || !i.Wearable && i.Perk.Length == 0 ? 1 : i.Rarity == Rarity.Leggendario ? PhaseOneState.MaxLevel : Math.Max(2, (int)Math.Ceiling(Worth(i) - 0.001f));

        /// <summary>Dà a ognuno il suo livello, e la rarità che ne viene.</summary>
        private static Item[] Weigh(Item[] all)
        {
            foreach (var i in all)
            {
                i.Level = Math.Max(i.Level, LevelFor(i));
                if (i.Rarity == Rarity.Raro) i.Rarity = i.Level <= 2 ? Rarity.NonComune : i.Level <= 4 ? Rarity.Raro : Rarity.MoltoRaro;
            }
            return all;
        }

        private static Item Forged(Item from, int plus, string quote)
        {
            var i = from.Copy();
            (i.Id, i.Name, i.Rarity, i.Quote) = (from.Id + (plus == 1 ? PlusOne : PlusTwo), $"{from.Name} +{plus}", Rarity.Raro, quote);
            if (i.Slot == Slot.Arma) i.ToHit = i.Damage = plus;
            else i.Defense += plus;
            return i;
        }

        /// <summary>Un pezzo con un nome fatto da uno comune.</summary>
        private static Item Named(Item from, string id, string name, string quote, Action<Item> more)
        {
            var i = from.Copy();
            (i.Id, i.Name, i.Rarity, i.Quote) = (id, name, Rarity.Raro, quote);
            more(i);
            return i;
        }

        private static IEnumerable<Item> Enchanted(IReadOnlyList<Item> common)
        {
            Item Of(string id) => common.First(i => i.Id == id);
            Item Arm(string from, string id, string name, string quote, Action<Item> more) => Named(Of(from), id, name, quote, more);
            void Loyal(Item i) => i.Pact = true;
            return new[]
            {
                // Livello 2: una cosa sola, piccola.
                Arm("spada-corta", "spadino-ultimo", "Spadino dell’ultimo arrivato", "Sbaglia, poi si offende, poi ci prende. Siamo uguali.", i => Give(i, Stubborn, "Ci riprova", "Dopo un colpo mancato, +2 a colpire con il prossimo.")),
                Arm("ascia", "ascia-vicino", "Ascia del vicino", "Non l’ha più chiesta indietro. Non ho chiesto perché.", i => Give(i, Opener, "Buongiorno", "Il primo colpo a segno di ogni scontro fa 1d6 danni in più.")),
                Magic("bracciali-riccio", "Bracciali del riccio", "bracciali", Slot.Mani, "Non riesco più a grattarmi il naso.", i => Give(i, Thorny, "Aculei", "Chi lo colpisce da vicino subisce 1d4 danni.")),
                Magic("stivali-scatto", "Stivali dello scatto", "stivali", Slot.Piedi, "Partono prima loro. Io li raggiungo.", i => Give(i, Haste, "Via!", "6 metri di movimento in più nel primo turno di ogni scontro.")),
                Magic("elmo-solitario", "Elmo del solitario", "elmo", Slot.Testa, "Finalmente un elmo che mi capisce.", i =>
                {
                    i.Defense = 1;
                    Give(i, Hermit, "Sto bene così", "+1 alla Difesa quando non ha nessun amico vicino.");
                }),
                Magic("collana-nonna", "Collana della nonna", "amuleto-salute", Slot.Collo, "Non so di chi fosse la nonna. Funziona anche con me.", i => Give(i, Mended, "Mangia, che ti passa", "Ogni cura che riceve in uno scontro rende 3 punti vita in più.")),
                Magic("anello-scintilla", "Anello della scintilla", "anello-protezione", Slot.Anello, "Mi rizza i peli. Quali? Tutti.", i => Loyal(Give(i, Spark, "Scintilla", "La Deflagrazione fa 1 danno in più."))),
                Magic("mantello-prudente", "Mantello del prudente", "mantello", Slot.Schiena, "«Prudente» l’ho deciso io. Sull’etichetta c’era un’altra parola.", i => Give(i, Runaway, "Si è fatto tardi", "Sotto metà vita ha 4,5 metri di movimento in più.")),

                // Livello 3: un potere che cambia come si combatte.
                Arm("mazza", "mazza-dopo", "Mazza del colpo di grazia", "Aspetta che stiano male. Poi arriva. Come le tasse.", i => Give(i, Finisher, "Già che ci siamo", "1d6 danni in più a chi è sotto metà vita.")),
                Arm("arco-corto", "arco-guardone", "Arco del guardone", "Preferisce chi non può scappare. Io pure.", i =>
                {
                    i.Damage = 1;
                    Give(i, Hunter, "Fermo lì", "2 danni in più a chi è bloccato, rallentato o a terra.");
                }),
                Arm("cuoio-borchiato", "cuoio-chiodato", "Cuoio chiodato", "Gli abbracci sono finiti.", i =>
                {
                    i.Life = 2;
                    Give(i, Thorny, "Aculei", "Chi lo colpisce da vicino subisce 1d4 danni.");
                }),
                Magic("cappello-malaugurio", "Cappello del malaugurio", "cappuccio-velato", Slot.Testa, "Da quando lo porto, la gente inciampa. Lontano da me, per fortuna.", i => Loyal(Give(i, Jinx, "Malaugurio", "Chi viene colpito dalla Deflagrazione ha svantaggio al suo prossimo attacco."))),
                Arm(Shield, "scudo-scorta", "Scudo della guardia del corpo", "Copre anche me, se sto abbastanza dietro. Ci sto.", i => Give(i, Escort, "Stai dietro", "Gli amici vicini a chi lo porta hanno +1 alla Difesa.")),
                Magic("anello-sanguisuga", "Anello della sanguisuga", "anello-protezione", Slot.Anello, "È caldo solo quando qualcuno sta male. Non io.", i => Give(i, Leech, "Uno in meno", "Quando abbatte qualcuno con l’arma o con la Deflagrazione recupera 1d8 punti vita.")),
                Magic("stivali-muro", "Stivali delle spalle al muro", "stivali", Slot.Piedi, "Più va male, più stanno fermi. Io no.", i => Give(i, Cornered, "Spalle al muro", "Sotto metà vita ha +2 alla Difesa.")),

                // Livello 4: due cose che vanno d'accordo, o una che salva.
                Arm("bastone", "bastone-tempesta", "Bastone della tempesta in casa", "Fuori c’è il sole. Qui no.", i =>
                {
                    i.BoltHit = 1;
                    Loyal(Give(i, Storm, "Tempesta", "La Deflagrazione fa 2 danni in più."));
                }),
                Arm("stocco", "stocco-permesso", "Stocco del «permesso»", "Entra in punta di piedi. Entra comunque.", i =>
                {
                    i.ToHit = 1;
                    Give(i, Keen + " " + Opener, "Occhio fino", "Un colpo su sei entra in pieno, e tira i dadi due volte. Il primo di ogni scontro fa 1d6 danni in più.");
                }),
                Arm("martello", "martello-zitti", "Martello del «state fermi»", "Lo dico anch’io. Lui però lo ascoltano.", i =>
                {
                    i.ToHit = i.Damage = 1;
                    Give(i, Hunter, "Fermo lì", "2 danni in più a chi è bloccato, rallentato o a terra.");
                }),
                Magic("amuleto-seconda", "Amuleto della seconda occasione", "amuleto-salute", Slot.Collo, "Di solito non me ne danno nemmeno una.", i => Give(i, Second, "Non ancora", "Una volta a scontro, il colpo che lo abbatterebbe lo lascia con 1 punto vita.")),
                Arm("corazza", "corazza-troll", "Corazza del troll", "Dentro è umida. Si rimargina.", i => Give(i, Regrowth, "Ricresce", "Finché è sotto metà vita, recupera 2 punti vita all’inizio di ogni suo turno.")),
                Magic("mantello-commiato", "Mantello dei saluti in fretta", "mantello", Slot.Schiena, "Grazie, bella serata, ciao.", i =>
                {
                    i.Defense = i.Will = 1;
                    Give(i, Runaway, "Si è fatto tardi", "Sotto metà vita ha 4,5 metri di movimento in più.");
                }),
                Magic("guanti-fabbro", "Guanti del fabbro", "guanti", Slot.Mani, "Due taglie in più. Le ha riempite qualcosa.", i => (i.Blow, i.Life) = (2, 3)),

                // Livello 5: quelli che si raccontano.
                Arm(Longsword, "spada-accesa", "Spada accesa", "Finalmente vedo dove metto i piedi. Preferivo prima.", i =>
                {
                    i.ToHit = 1;
                    Give(i, Flame, "Accesa", "Ogni colpo a segno brucia: 1d6 danni in più.");
                }),
                Arm("arco-lungo", "arco-parola", "Arco dell’ultima parola", "Io di solito ho la prima. Ed è «scusate».", i =>
                {
                    i.ToHit = i.Damage = 1;
                    Give(i, Finisher, "Già che ci siamo", "1d6 danni in più a chi è sotto metà vita.");
                }),
                Magic("mantello-sfocato", "Mantello sfocato", "mantello-tela", Slot.Schiena, "Non sono dove sembro. Di solito sono più indietro.", i => Give(i, Blurred, "Più in là", "Chi lo attacca ha svantaggio, finché non lo ferisce. Torna sfocato al suo turno.")),
                Magic("corona-carica", "Corona di chi ne ha ancora una", "cappuccio-velato", Slot.Testa, "Stringe un po’. Credo sia l’idea.", i => Loyal(Give(i, Spare, "Ancora una", "Comincia ogni scontro con una carica in più."))),
                Arm("armatura-completa", "armatura-assente", "Armatura del cavaliere assente", "Dentro non c’era nessuno. Ho controllato due volte.", i =>
                {
                    i.Defense = 1;
                    Give(i, Cornered, "Spalle al muro", "Sotto metà vita ha +2 alla Difesa.");
                }),
                Magic("anello-due-cuori", "Anello dei due cuori", "anello-protezione", Slot.Anello, "Adesso ho paura il doppio.", i =>
                {
                    i.Life = 10;
                    Give(i, Mended, "Mangia, che ti passa", "Ogni cura che riceve in uno scontro rende 3 punti vita in più.");
                })
            };
        }
    }
}
