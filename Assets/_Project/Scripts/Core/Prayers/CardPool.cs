using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;

namespace FreeWarlockPacts.Core.Prayers
{
    /// <summary>
    /// Tutte le carte del gioco. Invocazioni, doni del patto e arcani vengono dal warlock SRD 5.1
    /// (CC-BY 4.0, Wizards of the Coast), con nomi italiani nostri. I Marchi del Lord sono reinventati.
    /// </summary>
    public static class CardPool
    {
        private static CombatEffect E(int atk = 0, int dmg = 0, int ac = 0, int hp = 0, int area = 0) =>
            new CombatEffect(atk, dmg, ac, hp, area);

        public static readonly Card DeflagrazioneOcculta = new Card("deflagrazione_occulta", "Deflagrazione Occulta",
            CardKind.Trucchetto, Rarity.Comune, "Il trucchetto del patto: un raggio di energia crepitante, 1d10 (un raggio in più al 5°, 11° e 17° livello).",
            default, 1, null, Tag.Deflagrazione, Tag.Danno) { Spell = new SpellData(0, SpellUse.Attacco, 1, 10) };

        public static readonly IReadOnlyList<Card> All = new List<Card>
        {
            // --- Invocazioni (Sussurro) ---
            new Card("esplosione_agonizzante", "Esplosione Agonizzante", CardKind.Invocazione, Rarity.Raro,
                "La Deflagrazione aggiunge il Carisma ai danni di ogni raggio.", E(), 2, "deflagrazione_occulta", Tag.Deflagrazione, Tag.Danno, Tag.Vendetta),
            new Card("esplosione_respingente", "Esplosione Respingente", CardKind.Invocazione, Rarity.Raro,
                "La Deflagrazione scaglia indietro i nemici.", E(dmg: 1, ac: 1), 2, "deflagrazione_occulta", Tag.Deflagrazione, Tag.Difesa),
            new Card("lancia_occulta", "Lancia Occulta", CardKind.Invocazione, Rarity.Comune,
                "La Deflagrazione colpisce molto lontano.", E(atk: 1), 2, "deflagrazione_occulta", Tag.Deflagrazione),
            new Card("armatura_d_ombre", "Armatura d'Ombre", CardKind.Invocazione, Rarity.Comune,
                "Armatura magica a volontà.", E(ac: 2), 1, null, Tag.Difesa, Tag.Ombra),
            new Card("mente_occulta", "Mente Occulta", CardKind.Invocazione, Rarity.Comune,
                "Non perde la concentrazione: i suoi incantesimi durano.", E(hp: 3), 1, null, Tag.Conoscenza, Tag.Difesa),
            new Card("vigore_immondo", "Vigore Immondo", CardKind.Invocazione, Rarity.Comune,
                "Vita falsa a volontà.", E(hp: 6), 2, null, Tag.Difesa, Tag.Lord),
            new Card("vista_del_diavolo", "Vista del Diavolo", CardKind.Invocazione, Rarity.Comune,
                "Vede al buio, anche magico.", E(atk: 1), 2, null, Tag.Visione, Tag.Ombra),
            new Card("vista_occulta", "Vista Occulta", CardKind.Invocazione, Rarity.Comune,
                "Individua il magico a volontà.", E(), 2, null, Tag.Visione, Tag.Conoscenza),
            new Card("influenza_seducente", "Influenza Seducente", CardKind.Invocazione, Rarity.Comune,
                "Competenza in Inganno e Persuasione.", E(), 2, null, Tag.Fascino, Tag.Inganno),
            new Card("maschera_mille_volti", "Maschera dai Mille Volti", CardKind.Invocazione, Rarity.Comune,
                "Camuffa sé stesso a volontà.", E(), 2, null, Tag.Maschera, Tag.Inganno),
            new Card("voce_della_bestia", "Voce della Bestia", CardKind.Invocazione, Rarity.Comune,
                "Parla con gli animali a volontà.", E(), 2, null, Tag.Bestie),
            new Card("visioni_nebbiose", "Visioni Nebbiose", CardKind.Invocazione, Rarity.Comune,
                "Immagine silenziosa a volontà.", E(ac: 1), 2, null, Tag.Inganno, Tag.Mente),
            new Card("occhi_custode_rune", "Occhi del Custode delle Rune", CardKind.Invocazione, Rarity.Comune,
                "Legge ogni scrittura.", E(), 2, null, Tag.Conoscenza),
            new Card("ladro_cinque_fati", "Ladro dei Cinque Fati", CardKind.Invocazione, Rarity.Comune,
                "Infligge una maledizione una volta per riposo.", E(atk: 1), 2, null, Tag.Paura, Tag.Mente),
            new Card("segno_cattivo_presagio", "Segno di Cattivo Presagio", CardKind.Invocazione, Rarity.Raro,
                "Lancia scagliare maledizione una volta per riposo.", E(atk: 1, dmg: 1), 5, null, Tag.Paura, Tag.Vendetta),
            new Card("mente_nel_fango", "Mente nel Fango", CardKind.Invocazione, Rarity.Raro,
                "Lancia lentezza una volta per riposo.", E(ac: 1, atk: 1), 5, null, Tag.Mente, Tag.Difesa),
            new Card("lama_assetata", "Lama Assetata", CardKind.Invocazione, Rarity.Raro,
                "Attacca due volte con l'arma del patto.", E(dmg: 4), 5, "patto_lama", Tag.Lama, Tag.Danno),
            new Card("parola_terribile", "Parola Terribile", CardKind.Invocazione, Rarity.Raro,
                "Lancia confusione una volta per riposo.", E(area: 3), 7, null, Tag.Paura, Tag.Mente),
            new Card("sussurri_ammalianti", "Sussurri Ammalianti", CardKind.Invocazione, Rarity.Raro,
                "Lancia compulsione una volta per riposo.", E(atk: 1), 7, null, Tag.Fascino, Tag.Mente),
            new Card("scultore_di_carne", "Scultore di Carne", CardKind.Invocazione, Rarity.Raro,
                "Lancia metamorfosi una volta per riposo.", E(ac: 1, hp: 4), 7, null, Tag.Maschera, Tag.Bestie),
            new Card("servitori_del_caos", "Servitori del Caos", CardKind.Invocazione, Rarity.Raro,
                "Evoca un elementale una volta per riposo.", E(area: 4), 9, null, Tag.Lord, Tag.Danno),
            new Card("passo_ascendente", "Passo Ascendente", CardKind.Invocazione, Rarity.Raro,
                "Levita a volontà.", E(ac: 2), 9, null, Tag.Fuga),
            new Card("sussurri_della_tomba", "Sussurri della Tomba", CardKind.Invocazione, Rarity.Raro,
                "Parla con i morti a volontà.", E(), 9, null, Tag.Morte, Tag.Conoscenza),
            new Card("bevitore_di_vita", "Bevitore di Vita", CardKind.Invocazione, Rarity.Epico,
                "L'arma del patto infligge danni necrotici extra.", E(dmg: 5), 12, "patto_lama", Tag.Lama, Tag.Morte, Tag.Danno),
            new Card("vista_della_strega", "Vista della Strega", CardKind.Invocazione, Rarity.Epico,
                "Vede la vera forma di mutaforma e illusioni.", E(atk: 2), 15, null, Tag.Visione),
            new Card("maestro_mille_forme", "Maestro delle Mille Forme", CardKind.Invocazione, Rarity.Epico,
                "Altera sé stesso a volontà.", E(ac: 2, atk: 1), 15, null, Tag.Maschera, Tag.Fuga),
            new Card("visioni_reami_lontani", "Visioni di Reami Lontani", CardKind.Invocazione, Rarity.Epico,
                "Occhio arcano a volontà.", E(atk: 2), 15, null, Tag.Visione, Tag.Conoscenza),
            new Card("catene_di_carceri", "Catene di Carceri", CardKind.Invocazione, Rarity.Epico,
                "Blocca mostri a volontà su celestiali, immondi ed elementali.", E(atk: 2, ac: 1), 15, "patto_catena", Tag.Catena, Tag.Paura),
            new Card("voce_signore_catena", "Voce del Signore della Catena", CardKind.Invocazione, Rarity.Raro,
                "Parla e vede attraverso il famiglio.", E(atk: 1), 2, "patto_catena", Tag.Catena, Tag.Visione),
            new Card("libro_segreti_antichi", "Libro dei Segreti Antichi", CardKind.Invocazione, Rarity.Raro,
                "Scrive rituali nel Libro delle Ombre.", E(), 2, "patto_tomo", Tag.Tomo, Tag.Conoscenza),

            // --- Doni del patto (Voto liv 3) ---
            new Card("patto_catena", "Patto della Catena", CardKind.DonoDelPatto, Rarity.Epico,
                "Un famiglio speciale lo serve.", E(atk: 1, ac: 1), 1, null, Tag.Catena, Tag.Bestie),
            new Card("patto_lama", "Patto della Lama", CardKind.DonoDelPatto, Rarity.Epico,
                "Evoca un'arma del patto.", E(atk: 1, dmg: 2), 1, null, Tag.Lama, Tag.Danno),
            new Card("patto_tomo", "Patto del Tomo", CardKind.DonoDelPatto, Rarity.Epico,
                "Il Libro delle Ombre: tre trucchetti in più.", E(dmg: 1, area: 2), 1, null, Tag.Tomo, Tag.Conoscenza),

            // --- Marchi del Lord (Voto liv 6, 10, 14). I primi sono le feature SRD dell'Immondo. ---
            new Card("fortuna_oscuro", "Fortuna dell'Oscuro", CardKind.MarchioDelLord, Rarity.Epico,
                "Aggiunge 1d10 a un tiro, una volta per riposo.", E(atk: 2, ac: 1), 6, null, Tag.Lord, Tag.Difesa),
            new Card("marchio_vendetta", "Marchio della Vendetta", CardKind.MarchioDelLord, Rarity.Epico,
                "Ogni nemico che lo ferisce resta marchiato e subisce più danni.", E(dmg: 3), 6, null, Tag.Lord, Tag.Vendetta),
            new Card("marchio_velo", "Marchio del Velo", CardKind.MarchioDelLord, Rarity.Epico,
                "I nemici faticano a vederlo.", E(ac: 3), 6, null, Tag.Lord, Tag.Ombra, Tag.Fuga),
            new Card("resilienza_immonda", "Resilienza Immonda", CardKind.MarchioDelLord, Rarity.Epico,
                "Resistenza a un tipo di danno scelto ogni riposo.", E(ac: 2, hp: 8), 10, null, Tag.Lord, Tag.Difesa),
            new Card("marchio_fame", "Marchio della Fame", CardKind.MarchioDelLord, Rarity.Epico,
                "Si nutre dei nemici abbattuti.", E(dmg: 2, hp: 6), 10, null, Tag.Lord, Tag.Ricchezza),
            new Card("marchio_corona", "Marchio della Corona", CardKind.MarchioDelLord, Rarity.Epico,
                "Chi lo guarda lo crede un re.", E(atk: 2), 10, null, Tag.Lord, Tag.Fascino),
            new Card("scagliare_inferno", "Scagliare all'Inferno", CardKind.MarchioDelLord, Rarity.Leggendario,
                "Getta un nemico nei piani inferiori per un istante.", E(dmg: 4, area: 5), 14, null, Tag.Lord, Tag.Danno, Tag.Fuoco),
            new Card("marchio_eclisse", "Marchio dell'Eclisse", CardKind.MarchioDelLord, Rarity.Leggendario,
                "Spegne ogni luce intorno a sé.", E(ac: 4, atk: 2), 14, null, Tag.Lord, Tag.Ombra, Tag.Paura),

            // --- Arcani mistici (Rivelazione) ---
            new Card("cerchio_di_morte", "Cerchio di Morte", CardKind.ArcanoMistico, Rarity.Epico,
                "Arcano di 6°: una sfera di energia negativa.", E(area: 8), 11, null, Tag.Morte, Tag.Danno),
            new Card("malocchio", "Malocchio", CardKind.ArcanoMistico, Rarity.Epico,
                "Arcano di 6°: lo sguardo fa dormire o fuggire.", E(area: 5, ac: 1), 11, null, Tag.Paura, Tag.Mente),
            new Card("suggestione_massa", "Suggestione di Massa", CardKind.ArcanoMistico, Rarity.Epico,
                "Arcano di 6°: dodici persone seguono il suo consiglio.", E(atk: 1, area: 4), 11, null, Tag.Mente, Tag.Fascino),
            new Card("dito_della_morte", "Dito della Morte", CardKind.ArcanoMistico, Rarity.Epico,
                "Arcano di 7°: chi muore torna come zombi al suo servizio.", E(dmg: 6), 13, null, Tag.Morte, Tag.Vendetta),
            new Card("spostamento_planare", "Spostamento Planare", CardKind.ArcanoMistico, Rarity.Epico,
                "Arcano di 7°: fugge in un altro piano.", E(ac: 3), 13, null, Tag.Fuga, Tag.Conoscenza),
            new Card("gabbia_di_forza", "Gabbia di Forza", CardKind.ArcanoMistico, Rarity.Epico,
                "Arcano di 7°: una prigione invisibile e infrangibile.", E(ac: 2, area: 4), 13, null, Tag.Catena, Tag.Difesa),
            new Card("debilitare_mente", "Debilitare la Mente", CardKind.ArcanoMistico, Rarity.Leggendario,
                "Arcano di 8°: spezza la mente di un nemico.", E(dmg: 8), 15, null, Tag.Mente, Tag.Vendetta),
            new Card("dominare_mostri", "Dominare Mostri", CardKind.ArcanoMistico, Rarity.Leggendario,
                "Arcano di 8°: piega una creatura al suo volere.", E(atk: 3, area: 6), 15, null, Tag.Mente, Tag.Fascino),
            new Card("parola_stordire", "Parola del Potere Stordire", CardKind.ArcanoMistico, Rarity.Leggendario,
                "Arcano di 8°: una parola che stordisce.", E(atk: 3, dmg: 3), 15, null, Tag.Paura, Tag.Mente),
            new Card("parola_uccidere", "Parola del Potere Uccidere", CardKind.ArcanoMistico, Rarity.Leggendario,
                "Arcano di 9°: una parola che uccide.", E(dmg: 10), 17, null, Tag.Morte, Tag.Danno),
            new Card("previsione", "Previsione", CardKind.ArcanoMistico, Rarity.Leggendario,
                "Arcano di 9°: vede il futuro immediato.", E(atk: 4, ac: 4), 17, null, Tag.Visione, Tag.Conoscenza),
            new Card("prigionia", "Prigionia", CardKind.ArcanoMistico, Rarity.Leggendario,
                "Arcano di 9°: imprigiona una creatura per sempre.", E(area: 10), 17, null, Tag.Catena, Tag.Vendetta),

            // --- Aiuti (Supplica): una tantum ---
            new Card("aiuto_rialzati", "Rialzati", CardKind.Aiuto, Rarity.Comune,
                "Si rialza con metà della vita e una furia nuova.", E(), 1, null, Tag.Cura, Tag.Lord),
            new Card("aiuto_fuga", "Fuga nell'Ombra", CardKind.Aiuto, Rarity.Comune,
                "Svanisce dal campo di battaglia e si salva.", E(), 1, null, Tag.Fuga, Tag.Ombra),
            new Card("aiuto_fiamma", "Fiamma Improvvisa", CardKind.Aiuto, Rarity.Comune,
                "Si rialza in un'esplosione di fuoco che ferisce tutti i nemici.", E(), 1, null, Tag.Fuoco, Tag.Vendetta, Tag.Danno),
        };

        /// <summary>Tutto il warlock SRD 5.2: trucchetti, incantesimi, talenti, doni epici, pacchetti.</summary>
        public static readonly IReadOnlyList<Card> Warlock = WarlockCatalog.Spells.Concat(WarlockCatalog.Feats).Concat(WarlockCatalog.EpicBoons)
            .Concat(WarlockCatalog.Packages).Concat(new[] { WarlockCatalog.BenedizioneOscuro, DeflagrazioneOcculta }).ToList();

        private static readonly Dictionary<string, Card> ById = All.Concat(Warlock).ToDictionary(c => c.Id);

        public static Card Get(string id) => ById.TryGetValue(id, out var c) ? c : null;

        public static IEnumerable<Card> OfKind(CardKind kind) => All.Concat(Warlock).Where(c => c.Kind == kind);
    }
}
