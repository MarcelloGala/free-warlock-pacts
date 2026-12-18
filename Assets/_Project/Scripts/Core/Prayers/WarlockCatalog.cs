using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Prayers
{
    /// <summary>
    /// Il warlock delle regole SRD 5.2 (CC-BY 4.0, Wizards of the Coast), con nomi italiani nostri:
    /// trucchetti, incantesimi del patto, talenti, doni epici, doni del patrono e i pacchetti di livello 1.
    /// Il patrono è sempre il tuo Lord: i suoi doni (liv 3, 6, 10, 14) arrivano da soli.
    /// </summary>
    public static class WarlockCatalog
    {
        private static CombatEffect E(int atk = 0, int dmg = 0, int ac = 0, int hp = 0, int area = 0) =>
            new CombatEffect(atk, dmg, ac, hp, area);

        private static Card Spell(string id, string name, int level, string text, SpellData data, Rarity rarity, params Tag[] tags) =>
            new Card(id, name, level == 0 ? CardKind.Trucchetto : CardKind.Incantesimo, rarity, text, default, 1, null, tags) { Spell = data };

        private static SpellData S(int level, SpellUse use, int dice = 0, int die = 0, Ability save = Ability.Des, int up = 0) =>
            new SpellData(level, use, dice, die, save, up);

        public static readonly IReadOnlyList<Card> Spells = new List<Card>
        {
            // --- Trucchetti ---
            Spell("tocco_gelido", "Tocco Gelido", 0, "Una mano spettrale: 1d10 necrotici, il bersaglio non può curarsi.", S(0, SpellUse.Attacco, 1, 10), Rarity.Comune, Tag.Morte, Tag.Danno),
            Spell("spruzzo_velenoso", "Spruzzo Velenoso", 0, "Una nube di veleno: 1d12 danni.", S(0, SpellUse.Attacco, 1, 12), Rarity.Comune, Tag.Danno),
            Spell("colpo_accurato", "Colpo Accurato", 0, "Attacca con l'arma usando il Carisma, con danni radiosi in più.", S(0, SpellUse.Arma, 0, 6), Rarity.Comune, Tag.Lama, Tag.Danno),
            new Card("protezione_lame", "Protezione dalle Lame", CardKind.Trucchetto, Rarity.Comune, "Chi lo attacca fatica a colpirlo.", E(ac: 1), 1, null, Tag.Difesa) { Spell = S(0, SpellUse.Nessuno) },
            Spell("illusione_minore", "Illusione Minore", 0, "Un suono o un'immagine finti.", S(0, SpellUse.Nessuno), Rarity.Comune, Tag.Inganno),
            Spell("mano_magica", "Mano Magica", 0, "Una mano spettrale che sposta e ruba piccoli oggetti.", S(0, SpellUse.Nessuno), Rarity.Comune, Tag.Ricchezza),
            Spell("prestidigitazione", "Prestidigitazione", 0, "Piccoli trucchi magici che fanno colpo.", S(0, SpellUse.Nessuno), Rarity.Comune, Tag.Fascino),

            // --- 1° livello ---
            Spell("maledizione", "Maledizione", 1, "Azione bonus: un nemico maledetto subisce 1d6 in più da ogni tuo colpo.", S(1, SpellUse.Maledizione), Rarity.Comune, Tag.Vendetta, Tag.Paura),
            Spell("armatura_agathys", "Armatura di Agathys", 1, "Un velo di gelo: CA migliore per tutto lo scontro.", S(1, SpellUse.Difesa), Rarity.Comune, Tag.Difesa),
            Spell("braccia_hadar", "Braccia di Hadar", 1, "Tentacoli d'ombra intorno a sé: 2d6 a chi è vicino (Forza dimezza).", S(1, SpellUse.Area, 2, 6, Ability.For, 1), Rarity.Comune, Tag.Ombra, Tag.Danno),
            Spell("rimprovero_infernale", "Rimprovero Infernale", 1, "Fiamme infernali su chi lo ferisce: 2d10 (Destrezza dimezza).", S(1, SpellUse.Salvezza, 2, 10, Ability.Des, 1), Rarity.Comune, Tag.Fuoco, Tag.Vendetta),
            Spell("charme_persone", "Charme su Persone", 1, "Una persona lo crede un amico.", S(1, SpellUse.Nessuno), Rarity.Comune, Tag.Fascino, Tag.Mente),
            Spell("comprensione_linguaggi", "Comprensione dei Linguaggi", 1, "Capisce ogni lingua parlata o scritta.", S(1, SpellUse.Nessuno), Rarity.Comune, Tag.Conoscenza),
            Spell("ritirata_rapida", "Ritirata Rapida", 1, "Corre il doppio, per fuggire o inseguire.", S(1, SpellUse.Nessuno), Rarity.Comune, Tag.Fuga),
            Spell("protezione_bene_male", "Protezione dal Bene e dal Male", 1, "Immondi, non morti e spiriti faticano a colpirlo.", S(1, SpellUse.Difesa), Rarity.Comune, Tag.Difesa, Tag.Lord),
            Spell("servitore_inosservato", "Servitore Inosservato", 1, "Una forza invisibile che obbedisce.", S(1, SpellUse.Nessuno), Rarity.Comune, Tag.Lord),

            // --- 2° livello ---
            Spell("nube_pugnali", "Nube di Pugnali", 2, "Lame vorticanti: 4d4 a chi è nel punto (Destrezza dimezza).", S(2, SpellUse.Area, 4, 4, Ability.Des, 2), Rarity.Raro, Tag.Lama, Tag.Danno),
            Spell("blocca_persone", "Blocca Persone", 2, "Un nemico resta paralizzato (Saggezza per resistere).", S(2, SpellUse.Controllo, 0, 0, Ability.Sag), Rarity.Raro, Tag.Mente, Tag.Paura),
            Spell("oscurita", "Oscurità", 2, "Buio magico: i nemici non lo vedono.", S(2, SpellUse.Difesa), Rarity.Raro, Tag.Ombra),
            Spell("invisibilita", "Invisibilità", 2, "Sparisce alla vista finché non attacca.", S(2, SpellUse.Nessuno), Rarity.Raro, Tag.Ombra, Tag.Fuga),
            Spell("immagine_speculare", "Immagine Speculare", 2, "Tre doppi illusori confondono chi lo attacca.", S(2, SpellUse.Difesa), Rarity.Raro, Tag.Inganno, Tag.Difesa),
            Spell("passo_velato", "Passo Velato", 2, "Si teletrasporta poco lontano in una nebbia argentea.", S(2, SpellUse.Nessuno), Rarity.Raro, Tag.Fuga),
            Spell("raggio_indebolimento", "Raggio di Indebolimento", 2, "Un raggio nero rende fiacchi i colpi del nemico (Costituzione).", S(2, SpellUse.Controllo, 0, 0, Ability.Cos), Rarity.Raro, Tag.Morte, Tag.Paura),
            Spell("suggestione", "Suggestione", 2, "Una frase ragionevole che il bersaglio deve seguire.", S(2, SpellUse.Nessuno), Rarity.Raro, Tag.Mente, Tag.Fascino),

            // --- 3° livello ---
            Spell("fame_hadar", "Fame di Hadar", 3, "Un vuoto gelido e affamato: 2d6 freddo e 2d6 acido a chi è dentro.", S(3, SpellUse.Area, 4, 6, Ability.Des), Rarity.Raro, Tag.Ombra, Tag.Paura, Tag.Danno),
            Spell("tocco_vampirico", "Tocco Vampirico", 3, "Ruba la vita: 3d6 necrotici e si cura di metà.", S(3, SpellUse.Attacco, 3, 6, Ability.Des, 1), Rarity.Raro, Tag.Morte, Tag.Cura),
            Spell("paura", "Paura", 3, "Un terrore che fa fuggire e tremare (Saggezza).", S(3, SpellUse.Controllo, 0, 0, Ability.Sag), Rarity.Raro, Tag.Paura),
            Spell("trama_ipnotica", "Trama Ipnotica", 3, "Colori che incantano: il bersaglio resta immobile (Saggezza).", S(3, SpellUse.Controllo, 0, 0, Ability.Sag), Rarity.Raro, Tag.Mente, Tag.Fascino),
            Spell("volare", "Volare", 3, "Vola per dieci minuti.", S(3, SpellUse.Nessuno), Rarity.Raro, Tag.Fuga),
            Spell("controincantesimo", "Controincantesimo", 3, "Spezza un incantesimo nemico mentre viene lanciato.", S(3, SpellUse.Difesa), Rarity.Raro, Tag.Conoscenza, Tag.Difesa),
            Spell("dissolvi_magie", "Dissolvi Magie", 3, "Cancella la magia da una creatura o un oggetto.", S(3, SpellUse.Nessuno), Rarity.Raro, Tag.Conoscenza),
            Spell("rimuovi_maledizione", "Rimuovi Maledizione", 3, "Spezza le maledizioni.", S(3, SpellUse.Nessuno), Rarity.Raro, Tag.Cura),

            // --- 4° livello ---
            Spell("esilio", "Esilio", 4, "Manda un nemico in un altro piano (Carisma).", S(4, SpellUse.Controllo, 0, 0, Ability.Car), Rarity.Epico, Tag.Lord, Tag.Paura),
            Spell("avvizzire", "Avvizzire", 4, "Secca la vita: 8d8 necrotici (Costituzione dimezza).", S(4, SpellUse.Salvezza, 8, 8, Ability.Cos, 1), Rarity.Epico, Tag.Morte, Tag.Danno),
            Spell("porta_dimensionale", "Porta Dimensionale", 4, "Si teletrasporta lontano, con un compagno.", S(4, SpellUse.Nessuno), Rarity.Epico, Tag.Fuga),
            Spell("terreno_illusorio", "Terreno Illusorio", 4, "Un paesaggio intero diventa un altro.", S(4, SpellUse.Nessuno), Rarity.Epico, Tag.Inganno, Tag.Maschera),

            // --- 5° livello ---
            Spell("blocca_mostri", "Blocca Mostri", 5, "Qualsiasi creatura resta paralizzata (Saggezza).", S(5, SpellUse.Controllo, 0, 0, Ability.Sag), Rarity.Epico, Tag.Mente, Tag.Catena),
            Spell("contattare_piani", "Contattare Altri Piani", 5, "Fa cinque domande a un'entità lontana.", S(5, SpellUse.Nessuno), Rarity.Epico, Tag.Conoscenza, Tag.Lord),
            Spell("sogno", "Sogno", 5, "Entra nei sogni di qualcuno.", S(5, SpellUse.Nessuno), Rarity.Epico, Tag.Mente),
            Spell("scrutare", "Scrutare", 5, "Spia una creatura ovunque sia.", S(5, SpellUse.Nessuno), Rarity.Epico, Tag.Visione, Tag.Conoscenza),
        };

        private static Card Asi(string id, string name, params (Ability, int)[] boosts) =>
            new Card(id, name, CardKind.Talento, Rarity.Raro, "Aumento dei punteggi di caratteristica (massimo 20).", default, 4, null, Tag.Difesa)
            { Boosts = boosts, Repeatable = true };

        public static readonly IReadOnlyList<Card> Feats = new List<Card>
        {
            Asi("asi_car", "Carisma +2", (Ability.Car, 2)),
            Asi("asi_cos", "Costituzione +2", (Ability.Cos, 2)),
            Asi("asi_des", "Destrezza +2", (Ability.Des, 2)),
            Asi("asi_car_cos", "Carisma +1, Costituzione +1", (Ability.Car, 1), (Ability.Cos, 1)),
            Asi("asi_car_des", "Carisma +1, Destrezza +1", (Ability.Car, 1), (Ability.Des, 1)),
            new Card("lottatore", "Lottatore", CardKind.Talento, Rarity.Raro, "Afferra e trattiene i nemici. Forza +1.", E(atk: 1), 4, null, Tag.Lama)
                { Boosts = new[] { (Ability.For, 1) } },
        };

        public static readonly IReadOnlyList<Card> EpicBoons = new List<Card>
        {
            new Card("dono_prodezza", "Dono della Prodezza", CardKind.DonoEpico, Rarity.Leggendario, "Una volta per turno un colpo mancato diventa un colpo.", E(atk: 3), 19, null, Tag.Danno),
            new Card("dono_viaggio", "Dono del Viaggio Dimensionale", CardKind.DonoEpico, Rarity.Leggendario, "Dopo ogni attacco può teletrasportarsi.", E(ac: 2), 19, null, Tag.Fuga),
            new Card("dono_fato", "Dono del Fato", CardKind.DonoEpico, Rarity.Leggendario, "Piega i tiri di dado degli altri.", E(atk: 1, ac: 2), 19, null, Tag.Lord, Tag.Paura),
            new Card("dono_richiamo", "Dono del Richiamo", CardKind.DonoEpico, Rarity.Leggendario, "Lancia un incantesimo senza spendere lo slot.", E(dmg: 3, area: 4), 19, null, Tag.Conoscenza),
            new Card("dono_spirito_notturno", "Dono dello Spirito Notturno", CardKind.DonoEpico, Rarity.Leggendario, "Si fonde con le ombre e resiste a quasi tutto.", E(ac: 3, hp: 10), 19, null, Tag.Ombra, Tag.Difesa),
            new Card("dono_vera_vista", "Dono della Vera Vista", CardKind.DonoEpico, Rarity.Leggendario, "Vede la verità di ogni cosa.", E(atk: 2), 19, null, Tag.Visione),
        };

        /// <summary>Doni del patrono (il tuo Lord): arrivano da soli ai livelli 3, 6, 10, 14.</summary>
        public static readonly IReadOnlyDictionary<int, string> PatronGifts = new Dictionary<int, string>
        {
            [3] = "benedizione_oscuro",
            [6] = "fortuna_oscuro",
            [10] = "resilienza_immonda",
            [14] = "scagliare_inferno",
        };

        public static readonly Card BenedizioneOscuro = new Card("benedizione_oscuro", "Benedizione dell'Oscuro", CardKind.MarchioDelLord, Rarity.Epico,
            "Ogni nemico che abbatte gli dà vita in più.", E(hp: 6), 3, null, Tag.Lord, Tag.Morte);

        private static Card Pack(string id, string name, string text, params string[] bundle) =>
            new Card(id, name, CardKind.Pacchetto, Rarity.Comune, text, default, 1, null) { Bundle = bundle };

        /// <summary>I pacchetti di livello 1: 2 trucchetti, 2 incantesimi di 1° livello, 1 invocazione.</summary>
        public static readonly IReadOnlyList<Card> Packages = new List<Card>
        {
            Pack("pk_lama", "Lama del Patto", "Combatte in mischia con un'arma evocata.",
                "colpo_accurato", "tocco_gelido", "maledizione", "armatura_agathys", "patto_lama"),
            Pack("pk_catena", "Catena del Famiglio", "Un famiglio lo accompagna e lo protegge.",
                "deflagrazione_occulta", "mano_magica", "maledizione", "protezione_bene_male", "patto_catena"),
            Pack("pk_tomo", "Tomo delle Ombre", "Un libro proibito pieno di segreti.",
                "deflagrazione_occulta", "illusione_minore", "charme_persone", "comprensione_linguaggi", "patto_tomo"),
            Pack("pk_hadar", "Fame dell'Abisso", "Tentacoli e gelo dal vuoto tra le stelle.",
                "deflagrazione_occulta", "tocco_gelido", "braccia_hadar", "maledizione", "armatura_d_ombre"),
            Pack("pk_inferno", "Fiamma Infernale", "Ripaga ogni ferita col fuoco.",
                "deflagrazione_occulta", "spruzzo_velenoso", "rimprovero_infernale", "braccia_hadar", "mente_occulta"),
            Pack("pk_seduttore", "Il Seduttore", "Parla, convince e scappa al momento giusto.",
                "deflagrazione_occulta", "prestidigitazione", "charme_persone", "ritirata_rapida", "armatura_d_ombre"),
            Pack("pk_guardiano", "Il Guardiano Gelido", "Sta in piedi quando gli altri cadono.",
                "deflagrazione_occulta", "protezione_lame", "armatura_agathys", "protezione_bene_male", "armatura_d_ombre"),
        };

        // ------------------------------------------------------------------ tabelle di livello (SRD 5.2)

        private static readonly int[] Prepared = { 2, 3, 4, 5, 6, 7, 8, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14, 15, 15 };
        private static readonly int[] Invocations = { 1, 3, 3, 3, 5, 5, 6, 6, 7, 7, 7, 8, 8, 8, 9, 9, 9, 10, 10, 10 };
        public static readonly int[] TalentLevels = { 4, 8, 12, 16 };
        public static readonly int[] ArcanumLevels = { 11, 13, 15, 17 };
        public const int EpicBoonLevel = 19;

        public static int CantripsKnown(int level) => level >= 10 ? 4 : level >= 4 ? 3 : 2;
        public static int PreparedSpells(int level) => Prepared[Clamp(level) - 1];
        public static int InvocationsKnown(int level) => Invocations[Clamp(level) - 1];
        /// <summary>Livello degli slot del patto (massimo 5).</summary>
        public static int SlotLevel(int level) => System.Math.Min(5, (Clamp(level) + 1) / 2);

        private static int Clamp(int level) => System.Math.Max(1, System.Math.Min(20, level));

        /// <summary>
        /// Le scelte da fare salendo a questo livello, una carta alla volta: trucchetti, incantesimi, invocazioni,
        /// talenti, arcani mistici, dono epico. Il livello 1 è il pacchetto.
        /// </summary>
        public static List<CardKind> LevelChoices(int level)
        {
            var list = new List<CardKind>();
            if (level <= 1)
            {
                list.Add(CardKind.Pacchetto);
                return list;
            }
            for (var i = CantripsKnown(level - 1); i < CantripsKnown(level); i++) list.Add(CardKind.Trucchetto);
            for (var i = PreparedSpells(level - 1); i < PreparedSpells(level); i++) list.Add(CardKind.Incantesimo);
            for (var i = InvocationsKnown(level - 1); i < InvocationsKnown(level); i++) list.Add(CardKind.Invocazione);
            if (TalentLevels.Contains(level)) list.Add(CardKind.Talento);
            if (ArcanumLevels.Contains(level)) list.Add(CardKind.ArcanoMistico);
            if (level == EpicBoonLevel) list.Add(CardKind.DonoEpico);
            return list;
        }

        public static string KindName(CardKind kind) => kind switch
        {
            CardKind.Trucchetto => "Trucchetto",
            CardKind.Incantesimo => "Incantesimo",
            CardKind.Invocazione => "Invocazione",
            CardKind.DonoDelPatto => "Invocazione",
            CardKind.Talento => "Talento",
            CardKind.ArcanoMistico => "Arcano mistico",
            CardKind.DonoEpico => "Dono epico",
            CardKind.Pacchetto => "Pacchetto del warlock",
            CardKind.MarchioDelLord => "Dono del patrono",
            _ => kind.ToString()
        };
    }
}
