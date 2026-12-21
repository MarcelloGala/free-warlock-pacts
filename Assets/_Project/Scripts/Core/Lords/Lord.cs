using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Prayers;
using Balance = FreeWarlockPacts.Core.Simulation.Balance;

namespace FreeWarlockPacts.Core.Lords
{
    public enum ThreatLevel
    {
        Normale,
        /// <summary>+25%: i rivali tentano i suoi warlock.</summary>
        Osservato,
        /// <summary>+50%: la nemesi manda Cacciatori.</summary>
        Ostacolato,
        /// <summary>+100%: due Lord si alleano contro di lui.</summary>
        Braccato
    }

    /// <summary>Come un Lord IA risponde alle preghiere: pesi per ogni risposta.</summary>
    public sealed class LordPersonality
    {
        public IReadOnlyDictionary<PrayerAnswer, int> Weights { get; }

        public LordPersonality(int concedi, int prezzo, int sostituisci, int rilancia, int taci)
        {
            Weights = new Dictionary<PrayerAnswer, int>
            {
                [PrayerAnswer.Concedi] = concedi,
                [PrayerAnswer.ConcediColPrezzo] = prezzo,
                [PrayerAnswer.Sostituisci] = sostituisci,
                [PrayerAnswer.Rilancia] = rilancia,
                [PrayerAnswer.Taci] = taci
            };
        }
    }

    /// <summary>Un Sigillo del Disegno: una quest in un luogo preciso.</summary>
    public sealed class SealQuest
    {
        public string Id { get; }
        public string LordId { get; }
        public string Name { get; }
        public string RegionId { get; }
        public IReadOnlyList<Tag> RequiredTags { get; }
        /// <summary>Se vero basta un warlock nato in quella città (il "patto locale").</summary>
        public bool LocalCounts { get; }
        public bool Completed { get; set; }
        /// <summary>Giorni di presenza accumulati da un warlock idoneo. Servono <see cref="DaysToComplete"/>.</summary>
        public int Progress { get; set; }
        /// <summary>Il prezzo per aprire il Sigillo è già stato pagato in quest'Era (si paga una volta sola).</summary>
        public bool Paid { get; set; }
        public static int DaysToComplete => FreeWarlockPacts.Core.Simulation.Balance.Current.sealDays;

        public SealQuest(string id, string lordId, string name, string regionId, bool localCounts, params Tag[] requiredTags)
        {
            Id = id;
            LordId = lordId;
            Name = name;
            RegionId = regionId;
            LocalCounts = localCounts;
            RequiredTags = requiredTags;
        }

        public bool Qualifies(Hero hero)
        {
            if (hero?.Pact == null || hero.Pact.LordId != LordId || !hero.CanFight) return false;
            if (LocalCounts && hero.HomeRegionId == RegionId) return true;
            if (RequiredTags.Count == 0) return true;
            return hero.Pact.Cards.Any(c => c.Card.HasAnyTag(RequiredTags));
        }
    }

    public sealed class Lord
    {
        public string Id { get; }
        public string Name { get; }
        public string Impulse { get; }
        public string DesignText { get; }
        public string NemesisId { get; }
        public string ColorHex { get; }
        public LordPersonality Personality { get; }
        public bool IsPlayer { get; set; }

        public int Power { get; set; }
        /// <summary>Potere guadagnato nell'Era in corso: fa salire la Presa.</summary>
        public int PowerEarnedThisEra { get; private set; }
        public int Scars { get; set; }
        public int ClashWinsAlive { get; set; }
        /// <summary>Rancore verso il giocatore (0-100): più è alto, più spesso il rivale trama contro di te.</summary>
        public int Grudge { get; set; }
        /// <summary>Bonus permanenti (Ascensioni concesse).</summary>
        public int BonusGrip { get; set; }
        /// <summary>Rinomanza: cresce con Sigilli, conquiste, scontri vinti, reliquie. Non si azzera con l'Era.</summary>
        public int Renown { get; set; }

        /// <summary>Grado di Rinomanza (0 = sconosciuto): decide quanti warlock e quante zone puoi tenere.</summary>
        public int RenownTier
        {
            get
            {
                var t = Balance.Current.renownTiers;
                var tier = 0;
                for (var i = 1; i < t.Length; i++) if (Renown >= t[i]) tier = i;
                return tier;
            }
        }

        /// <summary>Rinomanza che manca al grado successivo (-1 se sei al massimo).</summary>
        public int RenownToNext
        {
            get
            {
                var t = Balance.Current.renownTiers;
                return RenownTier + 1 < t.Length ? t[RenownTier + 1] - Renown : -1;
            }
        }

        /// <summary>Quante zone puoi possedere al tuo grado.</summary>
        public int ZoneCap => Balance.At(Balance.Current.tierZones, RenownTier);
        /// <summary>Giorni di fila in cui il mantenimento delle zone non è stato pagato tutto.</summary>
        public int UnpaidDays { get; set; }
        public bool Ascendant { get; set; }
        public bool InOblivion { get; set; }
        public int OblivionUntilDay { get; set; }
        public int Essence { get; set; }

        public List<SealQuest> Seals { get; } = new List<SealQuest>();
        /// <summary>Benedizioni del Lord: passivi permanenti scelti tra 3 carte.</summary>
        public HashSet<string> Boons { get; } = new HashSet<string>();
        /// <summary>Lord con cui c'è un Patto tra Lord temporaneo, e fino a che giorno.</summary>
        public Dictionary<string, int> Alliances { get; } = new Dictionary<string, int>();

        public Lord(string id, string name, string impulse, string designText, string nemesisId, string colorHex, LordPersonality personality)
        {
            Id = id;
            Name = name;
            Impulse = impulse;
            DesignText = designText;
            NemesisId = nemesisId;
            ColorHex = colorHex;
            Personality = personality;
        }

        /// <summary>Registro del Potere guadagnato, per voce (serve al bilanciamento, non entra nei salvataggi).</summary>
        public Dictionary<string, int> Income { get; } = new Dictionary<string, int>();
        /// <summary>Registro del Potere speso, per voce.</summary>
        public Dictionary<string, int> Spending { get; } = new Dictionary<string, int>();

        private static void Book(Dictionary<string, int> book, string source, int amount) =>
            book[source] = (book.TryGetValue(source, out var v) ? v : 0) + amount;

        public void Earn(int amount, string source = "altro")
        {
            if (amount <= 0) return;
            Power += amount;
            PowerEarnedThisEra += amount;
            Book(Income, source, amount);
        }

        public bool Spend(int amount, string source = "altro")
        {
            if (amount < 0 || Power < amount) return false;
            Power -= amount;
            if (amount > 0) Book(Spending, source, amount);
            return true;
        }

        public void ResetEra()
        {
            PowerEarnedThisEra = 0;
            ClashWinsAlive = 0;
            foreach (var s in Seals) { s.Completed = false; s.Progress = 0; s.Paid = false; }
        }

        /// <summary>Tetto storico al peso delle Cicatrici sulla Presa (ora lo decide Balance.scarGripPenalty).</summary>
        public const int MaxScarPenalty = 3;


        /// <summary>La Presa: quanti warlock può avere insieme (dal grado di Rinomanza).</summary>
        public int Grip
        {
            get
            {
                // La Presa viene dal grado di Rinomanza (GripBase 2 nel Sandbox dà un warlock in più).
                var grip = Balance.At(Balance.Current.tierWarlocks, RenownTier) + GripBase - 1 + BonusGrip - Math.Min(Scars, Balance.Current.scarGripPenalty);
                grip = Math.Max(1, grip);
                return GripCap > 0 ? Math.Min(GripCap, grip) : grip;
            }
        }

        /// <summary>Presa di partenza: 2 nel Sandbox, più bassa nel Racconto.</summary>
        public int GripBase { get; set; } = 2;

        /// <summary>Tetto alla Presa (0 = nessuno).</summary>
        public int GripCap { get; set; }

        public int SealsCompleted => Seals.Count(s => s.Completed);
        public bool DesignComplete => Seals.Count > 0 && Seals.All(s => s.Completed);

        public override string ToString() => Name;
    }
}
