using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Quanto è pericolosa una strada per il gruppo com'è adesso. Si confrontano loro (vita, colpi, armatura, magie, compagni) con chi li aspetterebbe
    /// davvero in un agguato da quelle parti: lo stesso posto diventa più facile quando crescono.
    /// </summary>
    public static class Danger
    {
        public enum Grade
        {
            Easy,
            Medium,
            Hard,
            Impossible
        }

        /// <summary>Quanto devono essere più forti dei nemici perché sia facile, medio o difficile. Tarato giocando gli agguati (vedi WorldTripTests).</summary>
        private const float Easy = 1.48f, Medium = 1, Hard = 0.65f;
        /// <summary>In tre c'è sempre qualcuno che rialza chi cade: vale più di una spada.</summary>
        private const float Helped = 1.3f;

        /// <summary>
        /// Quello che i compagni sanno fare con la loro classe, meno la vita in più che hanno i nemici quando li affrontano (<see cref="Classes.Match"/>).
        /// In due conta di più, perché il compagno è metà del gruppo; al livello 5 ci guadagnano i nemici.
        /// </summary>
        private static readonly float[] Schooled = { 1.25f, 1.25f, 1.25f, 1.25f, 0.9f }, SchooledInThree = { 1, 1, 1, 1.12f, 0.9f };

        /// <param name="threat">Il pericolo del luogo sulla mappa, da 0 a 100.</param>
        public static Grade Of(PhaseOneState s, int threat) => Graded(Ratio(s, threat, true));

        /// <summary>Lo stesso, contro nemici precisi.</summary>
        public static Grade Of(PhaseOneState s, IReadOnlyList<Fighter> foes, IReadOnlyList<Fighter> beside = null) => Graded(Ratio(s, foes, true, beside));

        internal static Grade Graded(float r) => r >= Easy ? Grade.Easy : r >= Medium ? Grade.Medium : r >= Hard ? Grade.Hard : Grade.Impossible;

        /// <param name="wounded">Conta le ferite che hanno adesso.</param>
        /// <param name="beside">Chi combatterebbe accanto a loro (vedi <see cref="Joint"/>).</param>
        public static float Ratio(PhaseOneState s, IReadOnlyList<Fighter> foes, bool wounded = false, IReadOnlyList<Fighter> beside = null)
        {
            var party = Ambush.Party(s);
            if (wounded) Rest.Carry(s, party);
            if (beside != null) party = party.Concat(beside).ToList();
            return Might(party, foes) / Might(foes, party) * (party.Count > 2 ? Helped : 1) * (party.Any(f => f.cls.Length > 0) ? (party.Count > 2 ? SchooledInThree : Schooled)[Math.Min(5, Math.Max(1, s.level)) - 1] : 1);
        }

        /// <summary>La forza del gruppo divisa per quella dei nemici, in media sugli incontri possibili.</summary>
        public static float Ratio(PhaseOneState s, int threat, bool wounded = false) => Enumerable.Range(0, Ambush.Kinds).Average(k => Ratio(s, Ambush.Foes(k, threat), wounded));

        /// <summary>Vita per danni a turno: conta quanto resistono e quanto fanno male a quelli che hanno davanti.</summary>
        private static float Might(IReadOnlyList<Fighter> side, IReadOnlyList<Fighter> against)
        {
            var armor = (float)against.Average(f => f.armor);
            var blows = side.Sum(f => Math.Max(0.05f, Math.Min(0.95f, (21 + f.toHit - armor) / 20)) * (Math.Max(1, f.damageDice) * (f.damageDie + 1) / 2f + f.damageBonus) * (Math.Max(1, f.blasts) + f.extraBlows) + f.charges * SpellDamage);
            // I poteri degli oggetti non stanno nei numeri: ogni punto vale un po' di forza in più.
            return side.Sum(f => f.hp + f.prayers * PrayerHealing) * blows * (1 + Magic * side.Sum(f => f.magic) / side.Count);
        }

        /// <summary>Quanto vale, a turno, una carica di magia; e quanta vita rende una preghiera di Nello.</summary>
        private const float SpellDamage = 1, PrayerHealing = 4;
        /// <summary>Quanto conta un punto di potere a testa (vedi Items.Magic).</summary>
        private const float Magic = 0.05f;

        public static string Name(Grade g) => g == Grade.Easy ? "facile" : g == Grade.Medium ? "medio" : g == Grade.Hard ? "difficile" : "impossibile";
        public static string Color(Grade g) => g == Grade.Easy ? "#7ddc8a" : g == Grade.Medium ? "#ffd86b" : g == Grade.Hard ? "#ff9a4d" : "#ff5a5a";

        /// <summary>Il grado con il suo colore, per le scritte.</summary>
        public static string Text(Grade g) => $"<color={Color(g)}>{Name(g)}</color>";
    }
}
