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
            var cards = CardPool.OfKind(kind)
                .Where(c => c.MinLevel <= level)
                .Where(c => c.Requires == null || (bond != null && bond.Has(c.Requires)))
                .Where(c => kind == CardKind.Aiuto || bond == null || !bond.Has(c.Id))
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
            foreach (var trait in hero.Traits)
            {
                var liked = TraitInfo.LikedTags(trait);
                score += card.Tags.Count(liked.Contains) * 2;
            }
            foreach (var tag in hero.RecentTags)
                if (card.Tags.Contains(tag)) score += 1;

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
                    return answer == PrayerAnswer.Concedi ? 5 : answer == PrayerAnswer.ConcediColPrezzo ? 2 : 0;
                case PrayerType.Tentazione:
                    return answer == PrayerAnswer.Concedi ? 8 : 0;
                case PrayerType.Ascensione:
                    return 0;
                case PrayerType.Intercessione:
                    return answer == PrayerAnswer.Concedi ? 10 : 0;
            }

            var p = prayer.Choice(choice)?.BasePrice ?? 6;
            return answer switch
            {
                PrayerAnswer.Concedi => p,
                PrayerAnswer.ConcediColPrezzo => Math.Max(1, p / 2),
                PrayerAnswer.Sostituisci => (int)Math.Ceiling(p * 1.5),
                PrayerAnswer.Rilancia => p * 3,
                _ => 0
            };
        }

        /// <summary>Variazioni di Devozione e Diffidenza (tabella del documento).</summary>
        public static (int devotion, int distrust) BondDelta(Prayer prayer, PrayerAnswer answer, Hero hero)
        {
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
