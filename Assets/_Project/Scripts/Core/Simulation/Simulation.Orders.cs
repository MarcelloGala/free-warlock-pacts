using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    /// <summary>Esito di un ordine dato a un warlock.</summary>
    public sealed class OrderOutcome
    {
        public Party Party { get; set; }
        public bool Refused { get; set; }
        /// <summary>Il gruppo si è convinto e lo segue.</summary>
        public bool Followed { get; set; }
        public Judgment Judgment { get; set; }
        public string Line { get; set; }
    }

    /// <summary>
    /// Gli ordini ai warlock. Se rifiuta dipende da tre cose: chi è (la personalità), cosa gli chiedi
    /// e cosa sta facendo adesso, più Stress, Diffidenza, Devozione e Dominio. Se accetta prova a portarsi
    /// dietro il gruppo: un Devoto obbedisce quasi sempre ma fa paura ai compagni; un Tormentato si fa pregare,
    /// ma quando convince i suoi partono tutti, e molto più decisi.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Quanto la richiesta pesa sul rifiuto, per personalità (affamato, devoto, calcolatore, tormentato).</summary>
        private static double[] MissionRefusal(MissionType mission)
        {
            var b = Balance.Current;
            return mission switch
            {
                MissionType.Sigillo => b.refuseSeal,
                MissionType.Reliquia => b.refuseRelic,
                MissionType.Assedio => b.refuseSiege,
                MissionType.Intercetta => b.refuseIntercept,
                MissionType.Indagine => b.refuseInvestigate,
                _ => null
            };
        }

        /// <summary>Probabilità che rifiuti questo ordine adesso. difficulty: Pericolo della missione, se ne ha uno (-1 = nessuno).</summary>
        public double OrderRefusalChance(Hero hero, MissionType mission, int difficulty = -1)
        {
            var b = Balance.Current;
            if (hero?.Pact == null) return 0;
            if (hero.Stress >= b.stressBreakdown) return 1.0; // crollo: non ce la fa
            var bond = hero.Pact;
            var p = Attitudes.BaseRefusal(hero.Attitude) + Balance.At(MissionRefusal(mission), (int)hero.Attitude)
                    + hero.Stress * b.refusalPerStress + bond.Distrust * b.refusalPerDistrust
                    - bond.Devotion * b.refusalPerDevotion - bond.Dominion * b.refusalPerDominion;
            // Cosa sta facendo: lasciare i compagni a metà avventura, o un'altra tua missione, pesa.
            var party = State.Party(hero.PartyId);
            if (party != null && party.Mission == MissionType.Avventura) p += b.refuseOnAdventure;
            else if (party != null && party.Mission != MissionType.Avventura && party.Mission != mission) p += b.refuseOnYourMission;
            if (difficulty >= 0 && hero.Level < RecommendedLevel(difficulty)) p += b.refuseUnderLevel; // è troppo per lui, e lo sa
            if (Has(bond.LordId, Boon.Occhio)) p -= 0.1;
            return Math.Max(0.02, Math.Min(0.95, p));
        }

        /// <summary>I compagni che verrebbero con lui, se si convincono (chi combatte, niente Cacciatori).</summary>
        public List<Hero> Companions(Hero hero)
        {
            var party = State.Party(hero?.PartyId);
            if (party == null) return new List<Hero>();
            return State.Members(party).Where(h => h != hero && h.CanFight && !h.IsHunter).ToList();
        }

        /// <summary>Probabilità che il gruppo si convinca e lo segua: dipende dalla personalità e dal Carisma.</summary>
        public double FollowChance(Hero hero)
        {
            if (hero == null || Companions(hero).Count == 0) return 0;
            var b = Balance.Current;
            var p = Balance.At(b.followChance, (int)hero.Attitude) + b.followPerCharisma * hero.Mod(Combat.Ability.Car) + BondFollowBonus(hero);
            return Math.Max(0.05, Math.Min(0.95, p));
        }

        /// <summary>
        /// Dai un ordine a un warlock (tuo o di un Lord rivale: le regole sono le stesse). Può rifiutare;
        /// se accetta, i compagni possono seguirlo, convinti (bonus in battaglia), o lasciarlo andare da solo.
        /// </summary>
        public OrderOutcome Ask(Hero hero, MissionType mission, string regionId, string text, string sealId = null, int difficulty = -1)
        {
            var lord = State.Lord(hero.Pact.LordId);
            if (R.Chance(OrderRefusalChance(hero, mission, difficulty)))
                return RefuseOrder(hero, lord, text, null);
            var companions = Companions(hero);
            var hadCompanions = companions.Count > 0;
            var follow = hadCompanions && R.Chance(FollowChance(hero));
            BondAfterOrder(hero, companions, follow);
            var p = Order(hero, regionId, mission, text, sealId, withParty: follow);
            if (hadCompanions && !follow) p.AddLog(R.Pick(AloneLines[hero.Attitude]));
            return new OrderOutcome { Party = p, Followed = follow, Line = R.Pick(AcceptLines[hero.Attitude]) };
        }

        /// <summary>Il warlock rifiuta un ordine: sale il Dominio e arriva il giudizio (marchio o perdono).</summary>
        private OrderOutcome RefuseOrder(Hero hero, Lord lord, string what, string questId)
        {
            var line = R.Pick(RefuseLines[hero.Attitude]);
            hero.Pact.AddDominion(2);
            hero.Pact.AddDistrust(hero.Attitude == PowerAttitude.Tormentato ? 2 : 1);
            if (hero.Attitude != PowerAttitude.Affamato) hero.Pact.AddDevotion(-1);
            var e = Emit("rifiuto", new[] { hero }, hero.RegionId, lord.Id, what);
            e.Extra["battuta"] = line;
            var judgment = new Judgment { Id = State.NewId("j"), HeroId = hero.Id, LordId = lord.Id, QuestId = questId, What = what, Line = line };
            var free = CorruptionMark.All.Where(m => hero.Pact.Marks.All(o => o.Id != m.Id)).ToList();
            R.Shuffle(free);
            judgment.Options.AddRange(free.Take(2));
            if (lord.IsPlayer) State.Judgments.Add(judgment);
            else Judge(judgment, judgment.Options.Count > 0 ? 0 : -1); // l'IA punisce sempre
            return new OrderOutcome { Refused = true, Line = line, Judgment = judgment };
        }

        /// <summary>Il gruppo convinto: bonus a colpire e alla CA per tutta la missione (il Tormentato trascina di più).</summary>
        private void Convince(Party p, Hero leader)
        {
            var bonus = Balance.At(Balance.Current.convincedBonus, (int)leader.Attitude);
            foreach (var h in State.Members(p)) h.Resolve = bonus;
            p.AddLog(FollowLines.TryGetValue(leader.Attitude, out var lines) ? R.Pick(lines) : "Il gruppo lo segue.");
        }

        private static readonly Dictionary<PowerAttitude, string[]> FollowLines = new Dictionary<PowerAttitude, string[]>
        {
            [PowerAttitude.Affamato] = new[] { "«Ci sarà da prendere per tutti.» Bastano queste parole.", "Promette metà bottino. Mentono tutti, ma partono." },
            [PowerAttitude.Devoto] = new[] { "Parla del suo Lord con gli occhi lucidi. Lo seguono, a distanza di sicurezza." },
            [PowerAttitude.Calcolatore] = new[] { "Tira fuori un contratto. Lo firmano tutti, senza leggerlo.", "Fa due conti ad alta voce. Il gruppo si convince." },
            [PowerAttitude.Tormentato] = new[] { "Racconta perché lo fa. Nessuno dice niente, ma prendono le armi.", "«Non vi chiedo di farlo per lui. Fatelo per me.» Partono tutti." },
        };

        private static readonly Dictionary<PowerAttitude, string[]> AloneLines = new Dictionary<PowerAttitude, string[]>
        {
            [PowerAttitude.Affamato] = new[] { "Nessuno lo segue. «Meglio, più bottino per me.»" },
            [PowerAttitude.Devoto] = new[] { "I compagni si guardano e restano. Lui parte da solo, sereno, il che è peggio." },
            [PowerAttitude.Calcolatore] = new[] { "L'offerta non convince nessuno. Parte da solo, segnandosi i nomi." },
            [PowerAttitude.Tormentato] = new[] { "Non trova le parole. Parte da solo." },
        };
    }
}
