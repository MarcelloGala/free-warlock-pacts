using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Combat;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>
    /// Scorte: come le truppe di Bannerlord, il Potere diventa mostri che seguono un warlock,
    /// combattono al suo fianco in ogni scontro e costano Potere ogni giorno. Chi cade in battaglia non torna.
    /// </summary>
    public sealed partial class Simulation
    {
        private const string EscortPrefix = "sc:";

        public IEnumerable<Summoned> EscortsOf(string heroId) =>
            State.Summons.Where(m => m.Task == SummonTask.Scorta && m.HeroId == heroId);

        public int EscortCap(Lord lord) => Balance.At(Balance.Current.tierEscorts, lord.RenownTier);

        public static int EscortUpkeepOf(Summoned m) => Balance.At(Balance.Current.escortUpkeep, m.Kind);

        public int EscortUpkeep(Lord lord) =>
            State.Summons.Where(m => m.Task == SummonTask.Scorta && m.LordId == lord.Id).Sum(EscortUpkeepOf);

        /// <summary>Rendita media al giorno del Lord finora (per le scelte delle IA).</summary>
        public int AverageIncome(Lord lord) => lord.Income.Values.Sum() / Math.Max(1, State.Day);

        /// <summary>Assolda una scorta per un proprio warlock.</summary>
        public string HireEscort(string lordId, string heroId, int kindIndex)
        {
            var lord = State.Lord(lordId);
            var hero = State.Hero(heroId);
            var kind = SummonKind.Get(kindIndex);
            if (lord == null || kind == null) return "Mostro sconosciuto.";
            if (hero == null || !hero.Alive || !hero.IsWarlock || hero.Pact.LordId != lord.Id) return "Non è un tuo warlock.";
            if (hero.PartyId != null && State.Party(hero.PartyId)?.State == PartyState.Battaglia) return "È nel mezzo di uno scontro.";
            var cap = EscortCap(lord);
            if (EscortsOf(hero.Id).Count() >= cap) return $"Al tuo grado ogni warlock guida al massimo {cap} scorte.";
            var cost = SummonCost(lord.Id, kind);
            if (!lord.Spend(cost, "scorte")) return $"Servono {cost} Potere.";
            var m = NewSummon(lord, kind, SummonTask.Scorta, hero.RegionId, 0);
            m.HeroId = hero.Id;
            if (lord.IsPlayer) Emit("scorta", new[] { hero }, hero.RegionId, lord.Id, kind.Name.ToLowerInvariant());
            return null;
        }

        /// <summary>Congeda una scorta: torna nel suo mondo e non costa più niente.</summary>
        public string DismissEscort(string lordId, string summonId)
        {
            var m = State.Summons.FirstOrDefault(x => x.Id == summonId && x.Task == SummonTask.Scorta);
            if (m == null || m.LordId != lordId) return "Scorta non trovata.";
            var hero = State.Hero(m.HeroId);
            if (hero?.PartyId != null && State.Party(hero.PartyId)?.State == PartyState.Battaglia) return "È nel mezzo di uno scontro.";
            State.Summons.Remove(m);
            return null;
        }

        /// <summary>Chi combatte per una compagnia: gli eroi in piedi e le scorte dei suoi warlock.</summary>
        private List<Combatant> SideOf(Party p, BattleSide side)
        {
            var list = State.Standing(p).Select(h => Combatant.ForHero(h, side)).ToList();
            foreach (var h in State.Members(p).Where(h => h.CanFight && h.IsWarlock))
                foreach (var m in EscortsOf(h.Id))
                {
                    var info = m.Info;
                    var t = MonsterTemplate.All[info.Template];
                    var danger = Math.Max(1, (int)Math.Round(info.Template * 1.3));
                    for (var i = 0; i < info.Count; i++)
                        list.Add(Combatant.ForMonster($"{EscortPrefix}{m.Id}:{i}", info.Count > 1 ? $"{t.Name} {(char)('A' + i)} di {h.Name}" : $"{t.Name} di {h.Name}", t, danger, side));
                }
            return list;
        }

        /// <summary>A fine scontro: una scorta che ha perso tutti i suoi mostri è perduta.</summary>
        private void SettleEscorts(Battle b)
        {
            var groups = b.All.Where(c => !c.IsHero && c.Id.StartsWith(EscortPrefix))
                .GroupBy(c => c.Id.Substring(EscortPrefix.Length, c.Id.LastIndexOf(':') - EscortPrefix.Length));
            foreach (var g in groups)
            {
                if (g.Any(c => c.Standing)) continue;
                var m = State.Summons.FirstOrDefault(x => x.Id == g.Key);
                if (m == null) continue;
                State.Summons.Remove(m);
                var hero = State.Hero(m.HeroId);
                if (hero?.PartyId != null) State.Party(hero.PartyId)?.AddLog($"La scorta di {hero.Name} ({m.Info.Name.ToLowerInvariant()}) è caduta.");
            }
        }

        /// <summary>Le scorte del warlock che guida l'assedio danno forza all'assalto.</summary>
        private int EscortForce(Siege s)
        {
            var heroes = new HashSet<string>();
            if (s.HeroId != null) heroes.Add(s.HeroId);
            var party = State.Party(s.PartyId);
            if (party != null) foreach (var h in State.Members(party)) heroes.Add(h.Id);
            return State.Summons.Where(m => m.Task == SummonTask.Scorta && heroes.Contains(m.HeroId)).Sum(m => m.Strength);
        }

        /// <summary>Ogni giorno: le scorte seguono il loro warlock e vanno pagate; senza Potere la più cara se ne va.</summary>
        private void EscortsDay()
        {
            State.Summons.RemoveAll(m => m.Task == SummonTask.Scorta
                                         && (!(State.Hero(m.HeroId) is Hero h) || !h.Alive || !h.IsWarlock || h.Pact.LordId != m.LordId));
            foreach (var lord in State.Lords.ToList())
            {
                var mine = State.Summons.Where(m => m.Task == SummonTask.Scorta && m.LordId == lord.Id).ToList();
                if (mine.Count == 0) continue;
                foreach (var m in mine) m.RegionId = State.Hero(m.HeroId).RegionId;
                var upkeep = mine.Sum(EscortUpkeepOf);
                if (lord.Power >= upkeep)
                {
                    lord.Spend(upkeep, "mantenimento_scorte");
                    continue;
                }
                lord.Spend(lord.Power, "mantenimento_scorte");
                var gone = mine.Where(m => !InBattle(m)).OrderByDescending(EscortUpkeepOf).ThenBy(m => m.Id).FirstOrDefault();
                if (gone == null) continue;
                State.Summons.Remove(gone);
                if (lord.IsPlayer) Emit("scorta_persa", new[] { State.Hero(gone.HeroId) }, gone.RegionId, lord.Id, gone.Info.Name.ToLowerInvariant());
            }
        }

        private bool InBattle(Summoned m)
        {
            var hero = State.Hero(m.HeroId);
            return hero?.PartyId != null && State.Party(hero.PartyId)?.State == PartyState.Battaglia;
        }

        /// <summary>
        /// IA: il Potere che avanza oltre la riserva diventa scorte per i warlock più forti,
        /// finché il mantenimento resta sotto una quota della rendita media.
        /// </summary>
        private void AiEscort(Lord lord, int reserve)
        {
            var cap = EscortCap(lord);
            var hero = State.WarlocksOf(lord.Id).Where(h => h.CanFight && !h.IsHunter && EscortsOf(h.Id).Count() < cap && !InBattleHero(h))
                .OrderByDescending(h => h.Level).ThenBy(h => h.Id).FirstOrDefault();
            if (hero == null) return;
            var budget = lord.Power - reserve;
            var room = (int)(AverageIncome(lord) * Balance.Current.escortIncomeShare) - EscortUpkeep(lord);
            var kind = SummonKind.All.Where(k => SummonCost(lord.Id, k) <= budget && Balance.At(Balance.Current.escortUpkeep, k.Index) <= room)
                .OrderByDescending(k => k.Strength).FirstOrDefault();
            if (kind != null) HireEscort(lord.Id, hero.Id, kind.Index);
        }

        private bool InBattleHero(Hero h) => h.PartyId != null && State.Party(h.PartyId)?.State == PartyState.Battaglia;
    }
}
