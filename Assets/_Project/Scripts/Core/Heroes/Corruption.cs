using System.Collections.Generic;
using FreeWarlockPacts.Core.Prayers;

namespace FreeWarlockPacts.Core.Heroes
{
    /// <summary>
    /// Come un avventuriero vive il potere del patto. Gli avventurieri sono caotici: c'è chi lo vuole tutto,
    /// chi lo usa per i suoi scopi e chi lo subisce. Decide quanto spesso rifiuta un ordine e come prende le punizioni.
    /// </summary>
    public enum PowerAttitude
    {
        /// <summary>Vuole più potere, e la corruzione gli piace: rifiuta di rado, le punizioni lo esaltano.</summary>
        Affamato,
        /// <summary>Crede nel suo Lord: obbedisce, ma le punizioni lo feriscono.</summary>
        Devoto,
        /// <summary>Ti usa per i suoi scopi: obbedisce quando gli conviene.</summary>
        Calcolatore,
        /// <summary>Ha stretto il patto per un motivo nobile e se ne pente: rifiuta spesso, e più lo punisci più è tuo e più ti odia.</summary>
        Tormentato
    }

    public static class Attitudes
    {
        public static string Label(PowerAttitude a) => a switch
        {
            PowerAttitude.Affamato => "Affamato di potere",
            PowerAttitude.Devoto => "Devoto",
            PowerAttitude.Calcolatore => "Calcolatore",
            PowerAttitude.Tormentato => "Tormentato",
            _ => a.ToString()
        };

        public static string Hint(PowerAttitude a) => a switch
        {
            PowerAttitude.Affamato => "Vuole sempre di più. Obbedisce quasi sempre e la corruzione gli piace.",
            PowerAttitude.Devoto => "Ti crede un dio. Obbedisce, ma una punizione lo ferisce davvero.",
            PowerAttitude.Calcolatore => "Ti usa per il suo scopo. Obbedisce quando gli conviene.",
            PowerAttitude.Tormentato => "Ha accettato per una buona causa e se ne pente. Rifiuta spesso: ogni punizione lo lega di più a te, e lo fa odiarti di più.",
            _ => ""
        };

        /// <summary>Probabilità di base di rifiutare una sfida imposta.</summary>
        public static double BaseRefusal(PowerAttitude a) => a switch
        {
            PowerAttitude.Affamato => 0.05,
            PowerAttitude.Devoto => 0.10,
            PowerAttitude.Calcolatore => 0.30,
            _ => 0.45
        };

        /// <summary>Lo scopo personale: per cosa usa (o subisce) il potere.</summary>
        public static readonly string[] Ambitions =
        {
            "vendicare il fratello ucciso dai briganti", "ricomprare il feudo perduto della famiglia", "non morire mai",
            "proteggere il villaggio dove è nato", "ritrovare la madre scomparsa", "scrivere il suo nome nelle cronache",
            "pagare un debito con una gilda di ladri", "dimostrare al suo vecchio maestro di valere qualcosa"
        };
    }

    /// <summary>Un marchio di corruzione: la punizione del Lord per un rifiuto. Aiuta in battaglia, pesa sulla persona.</summary>
    public sealed class CorruptionMark
    {
        public string Id { get; }
        public string Name { get; }
        /// <summary>Cosa si vede: "gli spuntano due corna" ecc.</summary>
        public string Description { get; }
        public CombatEffect Effect { get; }

        public CorruptionMark(string id, string name, string description, CombatEffect effect)
        {
            Id = id;
            Name = name;
            Description = description;
            Effect = effect;
        }

        public string EffectText()
        {
            var parts = new List<string>();
            if (Effect.Attack != 0) parts.Add($"colpire {Effect.Attack:+0;-0}");
            if (Effect.Damage != 0) parts.Add($"danni {Effect.Damage:+0;-0}");
            if (Effect.Armor != 0) parts.Add($"CA {Effect.Armor:+0;-0}");
            if (Effect.MaxHp != 0) parts.Add($"PF {Effect.MaxHp:+0;-0}");
            if (Effect.AreaDamage != 0) parts.Add($"area {Effect.AreaDamage}");
            return string.Join(", ", parts);
        }

        public static readonly IReadOnlyList<CorruptionMark> All = new[]
        {
            new CorruptionMark("corna", "Corna", "Due corna ritorte gli bucano la fronte. In città la gente si fa il segno della croce.", new CombatEffect(damage: 2)),
            new CorruptionMark("occhio", "Occhio corrotto", "Un occhio diventa nero come inchiostro. Vede nel buio, e vede cose che non vorrebbe.", new CombatEffect(attack: 2)),
            new CorruptionMark("brace", "Pelle di brace", "La pelle si squama e resta calda come brace. Nessuno lo abbraccia più.", new CombatEffect(armor: 2)),
            new CorruptionMark("artigli", "Artigli", "Le unghie si allungano in artigli. Non riesce più a tenere una penna.", new CombatEffect(attack: 1, damage: 1)),
            new CorruptionMark("sangue", "Sangue nero", "Quando sanguina, il sangue è nero e fuma. Le ferite si chiudono troppo in fretta.", new CombatEffect(maxHp: 8)),
            new CorruptionMark("ombra", "Ombra viva", "La sua ombra si muove da sola, e a volte sussurra.", new CombatEffect(areaDamage: 3)),
        };
    }
}
