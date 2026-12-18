using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Prayers
{
    /// <summary>Regole del documento "La Preghiera": quando si prega, cosa si chiede, quanto costa rispondere.</summary>
    public static class PrayerRules
    {
        public static readonly int[] SussurroLevels = { 2, 5, 7, 9, 12, 15, 18 };
        public static readonly int[] VotoLevels = { 3, 6, 10, 14 };
        public static readonly int[] RivelazioneLevels = { 11, 13, 15, 17 };
        public const int AscensionLevel = 20;
        public const int MaxOpenPrayers = 5;

        /// <summary>Preghiere generate dal raggiungimento di un livello (può essere più d'una, es. liv 15).</summary>
        public static List<PrayerType> PrayersForLevel(int level)
        {
            var list = new List<PrayerType>();
            if (VotoLevels.Contains(level)) list.Add(PrayerType.Voto);
            if (RivelazioneLevels.Contains(level)) list.Add(PrayerType.Rivelazione);
            if (SussurroLevels.Contains(level)) list.Add(PrayerType.Sussurro);
            if (level == AscensionLevel) list.Add(PrayerType.Ascensione);
            return list;
        }

        public static CardKind KindFor(PrayerType type, int level) => type switch
        {
            PrayerType.Supplica => CardKind.Aiuto,
            PrayerType.Rivelazione => CardKind.ArcanoMistico,
            PrayerType.Voto => level == 3 ? CardKind.DonoDelPatto : CardKind.MarchioDelLord,
            _ => CardKind.Invocazione
        };

        /// <summary>Carte che il warlock può ricevere ora (prerequisiti rispettati, non già possedute).</summary>
        public static List<Card> Eligible(Hero hero, CardKind kind, int level)
        {
            var bond = hero.Pact;
            var source = kind == CardKind.Invocazione
                ? CardPool.OfKind(CardKind.Invocazione).Concat(CardPool.OfKind(CardKind.DonoDelPatto))
                : CardPool.OfKind(kind);
            var hasPactBoon = bond != null && bond.Cards.Any(c => c.Card.Kind == CardKind.DonoDelPatto);
            var cards = source
                .Where(c => c.MinLevel <= level)
                .Where(c => c.Requires == null || (bond != null && bond.Has(c.Requires)))
                .Where(c => kind == CardKind.Aiuto || c.Repeatable || bond == null || !bond.Has(c.Id))
                .Where(c => c.Kind != CardKind.DonoDelPatto || !hasPactBoon)
                .Where(c => kind != CardKind.Incantesimo || (c.SpellLevel >= 1 && c.SpellLevel <= WarlockCatalog.SlotLevel(level)))
                .ToList();

            // Per voti e rivelazioni preferisci le carte "di quel livello".
            if (kind == CardKind.ArcanoMistico || kind == CardKind.MarchioDelLord)
            {
                var exact = cards.Where(c => c.MinLevel == level).ToList();
                if (exact.Count > 0) return exact;
            }
            return cards;
        }

        /// <summary>Punteggio di una carta per un warlock: tag in comune con tratti e ricordi recenti.</summary>
        public static double Score(Hero hero, Card card, IRandom random)
        {
            double score = 0;
            var tags = TagsOf(card);
            foreach (var trait in hero.Traits)
            {
                var liked = TraitInfo.LikedTags(trait);
                score += tags.Count(liked.Contains) * 2;
            }
            foreach (var tag in hero.RecentTags)
                if (tags.Contains(tag)) score += 1;
            // Gli incantesimi di livello più alto attirano di più.
            if (card.SpellLevel > 0) score += card.SpellLevel * 0.7;

            var craving = hero.Pact?.Craving ?? 0;
            score += (int)card.Rarity * craving / 8.0;
            return score + random.NextDouble() * 1.5;
        }

        /// <summary>Sceglie cosa chiede il warlock e le due alternative per Sostituisci.</summary>
        public static (Card requested, List<Card> alternatives) ChooseRequest(Hero hero, CardKind kind, int level, IRandom random)
        {
            var eligible = Eligible(hero, kind, level);
            if (eligible.Count == 0) return (null, new List<Card>());
            var ranked = eligible.OrderByDescending(c => Score(hero, c, random)).ToList();
            var requested = ranked[0];
            var rest = ranked.Skip(1).ToList();
            random.Shuffle(rest);
            return (requested, rest.Take(2).ToList());
        }

        /// <summary>I tag di una carta; per un pacchetto, quelli di tutto ciò che contiene.</summary>
        public static List<Tag> TagsOf(Card card)
        {
            if (card.Bundle == null) return card.Tags.ToList();
            return card.Bundle.Select(CardPool.Get).Where(c => c != null).SelectMany(c => c.Tags).Distinct().ToList();
        }

        public static List<PactPrice> ChoosePrices(IRandom random)
        {
            var all = PactPrice.All.ToList();
            random.Shuffle(all);
            return all.Take(2).ToList();
        }

        /// <summary>Costo in Potere di una risposta.</summary>
        public static int Cost(Prayer prayer, PrayerAnswer answer, int choice = 0)
        {
            switch (prayer.Type)
            {
                case PrayerType.Supplica:
                    return answer == PrayerAnswer.Concedi ? Simulation.Balance.Current.pleaCost : answer == PrayerAnswer.ConcediColPrezzo ? Math.Max(1, Simulation.Balance.Current.pleaCost / 2) : 0;
                case PrayerType.Tentazione:
                    return answer == PrayerAnswer.Concedi ? Simulation.Balance.Current.temptationCost : 0;
                case PrayerType.Ascensione:
                case PrayerType.Crescita:
                    return 0;
                case PrayerType.Intercessione:
                    return answer == PrayerAnswer.Concedi ? Simulation.Balance.Current.intercessionCost : 0;
            }

            var p = prayer.Choice(choice)?.BasePrice ?? 6;
            return answer switch
            {
                PrayerAnswer.Concedi => p,
                PrayerAnswer.ConcediColPrezzo => Math.Max(1, p / 2),
                PrayerAnswer.Sostituisci => (int)Math.Ceiling(p * 1.5),
                PrayerAnswer.Rilancia => p * Simulation.Balance.Current.raiseMultiplier,
                _ => 0
            };
        }

        /// <summary>Variazioni di Devozione e Diffidenza (tabella del documento).</summary>
        public static (int devotion, int distrust) BondDelta(Prayer prayer, PrayerAnswer answer, Hero hero)
        {
            // Le salite di livello sono gratis: scegliere per lui lo lega un po', lasciarlo fare lo insospettisce appena.
            if (prayer.Type == PrayerType.Crescita) return answer == PrayerAnswer.Concedi ? (1, 0) : (0, 1);
            var (dev, dis) = BaseBondDelta(prayer, answer, hero);
            if (prayer.Type == PrayerType.Tentazione) return (dev, dis);
            // L'indole cambia come prende le risposte.
            switch (hero.Attitude)
            {
                case PowerAttitude.Affamato:
                    if (answer == PrayerAnswer.Rilancia) dev += 1;
                    if (answer == PrayerAnswer.ConcediColPrezzo) dis -= 1; // i prezzi non gli pesano
                    if (answer == PrayerAnswer.Taci) dis += 1;
                    break;
                case PowerAttitude.Devoto:
                    if (answer == PrayerAnswer.Taci) dis -= 1; // "avrà le sue ragioni"
                    break;
                case PowerAttitude.Calcolatore:
                    if (answer == PrayerAnswer.Concedi) dev -= 1; // se lo aspettava
                    if (answer == PrayerAnswer.Sostituisci) dis += 1;
                    break;
                case PowerAttitude.Tormentato:
                    if (answer == PrayerAnswer.Rilancia) { dev -= 3; dis += 1; } // più potere = più catene
                    if (answer == PrayerAnswer.ConcediColPrezzo) dis += 1;
                    break;
            }
            return (dev, dis);
        }

        private static (int devotion, int distrust) BaseBondDelta(Prayer prayer, PrayerAnswer answer, Hero hero)
        {
            var fanatic = hero.Traits.Contains(Trait.Fanatico);
            var craving = hero.Pact?.Craving ?? 0;

            if (prayer.Type == PrayerType.Tentazione)
                return answer switch
                {
                    PrayerAnswer.Concedi => (1, -4),
                    PrayerAnswer.ConcediColPrezzo => (-1, -2),
                    _ => (-1, 2)
                };

            switch (answer)
            {
                case PrayerAnswer.Concedi:
                    // A Brama alta una risposta normale sembra un rifiuto.
                    return craving >= 8 ? (0, 1) : (2, -1);
                case PrayerAnswer.ConcediColPrezzo: return (1, 1);
                case PrayerAnswer.Sostituisci: return (0, 2);
                case PrayerAnswer.Rilancia: return (4, 0);
                default: return (fanatic ? 1 : -1, 2);
            }
        }
    }
}
