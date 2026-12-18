using System.Collections.Generic;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Prayers
{
    public enum PrayerType
    {
        /// <summary>Livelli con nuova invocazione (2, 5, 7, 9, 12, 15, 18).</summary>
        Sussurro,
        /// <summary>In punto di morte: aiuto immediato, candela cortissima.</summary>
        Supplica,
        /// <summary>Liv 3 (dono del patto), 6, 10, 14 (marchi del Lord). Blocca il livello.</summary>
        Voto,
        /// <summary>Liv 11, 13, 15, 17: arcani mistici. Blocca il livello.</summary>
        Rivelazione,
        /// <summary>Un Lord rivale lo avvicina: devi convincerlo a restare.</summary>
        Tentazione,
        /// <summary>Liv 20: chiede di diventare qualcosa di più. Chiude la sua storia.</summary>
        Ascensione,
        /// <summary>Devozione 15+: prega per un compagno senza patto (possibile nuovo warlock).</summary>
        Intercessione,
        /// <summary>Salita di livello: una scelta D&D (trucchetto, incantesimo, invocazione...) tra 3 carte. Gratis.</summary>
        Crescita
    }

    public enum PrayerAnswer
    {
        Concedi,
        ConcediColPrezzo,
        Sostituisci,
        Rilancia,
        Taci
    }

    /// <summary>Una preghiera di un warlock al suo Lord. Il contenuto lo decide la simulazione, l'LLM scrive solo la prosa.</summary>
    public sealed class Prayer
    {
        public string Id { get; }
        public PrayerType Type { get; }
        public string HeroId { get; }
        public string LordId { get; }
        public int CreatedDay { get; }
        public int ForLevel { get; }

        /// <summary>La carta richiesta. Null per Tentazione, Ascensione e Intercessione.</summary>
        public Card Requested { get; }
        /// <summary>Le due proposte del mini draft di "Sostituisci".</summary>
        public IReadOnlyList<Card> Alternatives { get; }
        /// <summary>I due Prezzi tra cui il Lord sceglie con "Concedi col Prezzo".</summary>
        public IReadOnlyList<PactPrice> PriceOptions { get; }

        public long CandleTotal { get; }
        public long CandleLeft { get; set; }

        /// <summary>Tentazione: il Lord rivale che lo corteggia.</summary>
        public string TempterLordId { get; set; }
        /// <summary>Intercessione: il compagno per cui prega.</summary>
        public string CompanionId { get; set; }
        /// <summary>Supplica: il party in battaglia.</summary>
        public string PartyId { get; set; }
        /// <summary>Cosa è successo, per il narratore ("quasi ucciso da un orco").</summary>
        public string Reason { get; set; }

        /// <summary>Crescita: che tipo di scelta è (trucchetto, incantesimo, pacchetto...).</summary>
        public CardKind ChoiceKind { get; set; }
        /// <summary>Crescita: quante scelte restano dopo questa, per questo livello.</summary>
        public int ChoicesLeft { get; set; }

        /// <summary>Prosa scritta dal narratore. Null finché non arriva.</summary>
        public string Text { get; set; }

        public Prayer(string id, PrayerType type, string heroId, string lordId, int day, int forLevel, Card requested,
            IReadOnlyList<Card> alternatives, IReadOnlyList<PactPrice> priceOptions, long candleTicks)
        {
            Id = id;
            Type = type;
            HeroId = heroId;
            LordId = lordId;
            CreatedDay = day;
            ForLevel = forLevel;
            Requested = requested;
            Alternatives = alternatives ?? new Card[0];
            PriceOptions = priceOptions ?? new PactPrice[0];
            CandleTotal = candleTicks;
            CandleLeft = candleTicks;
        }

        public float CandleFraction => CandleTotal <= 0 ? 0 : (float)CandleLeft / CandleTotal;
        public bool Blocking => Type == PrayerType.Voto || Type == PrayerType.Rivelazione || Type == PrayerType.Ascensione || Type == PrayerType.Crescita;
        public bool Urgent => Type == PrayerType.Supplica;

        public IReadOnlyList<PrayerAnswer> AllowedAnswers => Type switch
        {
            // Solo opzioni positive (o il silenzio): il lato oscuro arriva dai rifiuti delle missioni, non dalle preghiere.
            PrayerType.Supplica => new[] { PrayerAnswer.Concedi, PrayerAnswer.Taci },
            PrayerType.Tentazione => new[] { PrayerAnswer.Concedi, PrayerAnswer.Taci },
            PrayerType.Ascensione => new[] { PrayerAnswer.Concedi, PrayerAnswer.Rilancia, PrayerAnswer.Taci },
            PrayerType.Intercessione => new[] { PrayerAnswer.Concedi, PrayerAnswer.Taci },
            PrayerType.Crescita => new[] { PrayerAnswer.Concedi, PrayerAnswer.Taci },
            _ => new[] { PrayerAnswer.Concedi, PrayerAnswer.Rilancia, PrayerAnswer.Taci }
        };

        /// <summary>Le carte tra cui il Lord sceglie (stile roguelike): quella chiesta e le alternative.</summary>
        public IReadOnlyList<Card> Choices
        {
            get
            {
                var list = new List<Card>();
                if (Requested != null) list.Add(Requested);
                list.AddRange(Alternatives);
                return list;
            }
        }

        public Card Choice(int index)
        {
            var c = Choices;
            return c.Count == 0 ? null : c[System.Math.Max(0, System.Math.Min(c.Count - 1, index))];
        }

        public static long CandleFor(PrayerType type) => type switch
        {
            PrayerType.Supplica => Calendar.Days(2),
            PrayerType.Tentazione => Calendar.Days(4),
            PrayerType.Intercessione => Calendar.Days(6),
            _ => Calendar.Days(10)
        };

        /// <summary>Etichetta della risposta, che cambia per Tentazione e Ascensione.</summary>
        public string AnswerLabel(PrayerAnswer answer) => (Type, answer) switch
        {
            (PrayerType.Tentazione, PrayerAnswer.Concedi) => "Offri Potere",
            (PrayerType.Tentazione, PrayerAnswer.ConcediColPrezzo) => "Minaccia",
            (PrayerType.Ascensione, PrayerAnswer.Concedi) => "Servitore eterno",
            (PrayerType.Ascensione, PrayerAnswer.Rilancia) => "Liberalo dal patto",
            (PrayerType.Supplica, PrayerAnswer.Concedi) => "Concedi",
            (PrayerType.Intercessione, PrayerAnswer.Concedi) => "Concedi",
            (PrayerType.Crescita, PrayerAnswer.Concedi) => "Scegli questa carta",
            (PrayerType.Crescita, PrayerAnswer.Taci) => "Lascia scegliere a lui",
            (_, PrayerAnswer.Concedi) => "Concedi la carta scelta",
            (_, PrayerAnswer.ConcediColPrezzo) => "Concedi col Prezzo",
            (_, PrayerAnswer.Sostituisci) => "Sostituisci",
            (_, PrayerAnswer.Rilancia) => "Rilancia la carta scelta",
            _ => "Taci"
        };
    }
}
