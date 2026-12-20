using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Simulation
{
    public enum Blessing
    {
        Cura,
        Furia,
        Scudo,
        Calma
    }

    /// <summary>Le azioni del giocatore: tutto ciò che il Lord può fare oltre a rispondere alle preghiere.</summary>
    public sealed partial class Simulation
    {
        /// <summary>Prezzo di un patto: cresce col livello di chi lo riceve e con quanti warlock il Lord ha già.</summary>
        public int OfferCost(Hero hero, Lord lord = null)
        {
            var b = Balance.Current;
            var owned = State.WarlocksOf((lord ?? State.Player).Id).Count();
            var cost = b.offerBase + (hero?.Level ?? 1) * b.offerPerLevel + owned * b.offerPerOwned;
            // Un compagno legato a un tuo warlock costa meno: il patto nasce dal party.
            if (hero != null && IsCompanionCandidate(lord ?? State.Player, hero)) cost = (int)Math.Round(cost * (1 - b.companionPactDiscount));
            return cost;
        }

        public static int BlessingCost(Blessing b) => b switch
        {
            Blessing.Cura => 4,
            Blessing.Furia => 5,
            Blessing.Scudo => 5,
            _ => 3
        };

        public static readonly (Relic relic, string name, string description, int maxLevel)[] RelicInfo =
        {
            (Relic.Altare, "Altare delle offerte", "+2 Potere al giorno per livello.", 3),
            (Relic.Occhio, "Occhio insonne", "Le Suppliche aspettano più a lungo.", 2),
            (Relic.Sussurro, "Sussurro rassicurante", "Lasciar morire un warlock spaventa gli altri la metà.", 1),
        };

        public int RelicCost(Relic relic) => relic switch
        {
            Relic.Altare => 15 * (State.Relics[relic] + 1),
            Relic.Occhio => 20 * (State.Relics[relic] + 1),
            _ => 25
        };

        public int FreeGrip(Lord lord) => lord.Grip - State.WarlocksOf(lord.Id).Count();

        /// <summary>Offri un patto a un avventuriero libero. Serve Presa libera.</summary>
        public string OfferPact(string heroId)
        {
            var hero = State.Hero(heroId);
            var lord = State.Player;
            if (hero == null || !hero.Alive) return "Non c'è più.";
            if (hero.IsWarlock) return "Ha già un patto.";
            if (hero.RenouncedLordId == lord.Id) return "Ti ha rinnegato: non accetterà.";
            if (FreeGrip(lord) <= 0) return "La tua Presa è piena.";
            if (!lord.Spend(OfferCost(hero), "patti")) return $"Servono {OfferCost(hero)} Potere.";
            // Bind apre la prima scelta: 3 pacchetti di livello 1.
            Bind(hero, lord);
            return null;
        }

        /// <summary>Revoca un patto: +3 Potere, ma il warlock non dimentica.</summary>
        public string Revoke(string heroId)
        {
            var hero = State.Hero(heroId);
            if (hero?.Pact == null || hero.Pact.LordId != State.Player.Id) return "Non è un tuo warlock.";
            State.Player.Earn(Balance.Current.revokeRefund, "rimborso_patti");
            var distrust = State.Relics[Relic.Sussurro] > 0 ? 1 : 2;
            foreach (var other in State.WarlocksOf(State.Player.Id).Where(h => h != hero)) other.Pact.AddDistrust(distrust);
            State.Altar.RemoveAllFor(hero.Id);
            DropItems(hero);
            hero.LevelLocked = false;
            hero.Pact = null;
            hero.RenouncedLordId = State.Player.Id;
            Emit("revoca", new[] { hero }, hero.RegionId, State.Player.Id);
            return null;
        }

        public string Bless(string heroId, Blessing blessing)
        {
            var hero = State.Hero(heroId);
            if (hero?.Pact == null || hero.Pact.LordId != State.Player.Id) return "Le benedizioni funzionano solo sui tuoi warlock.";
            if (hero.Dying) return "È a terra: rispondi alla sua Supplica.";
            if (!State.Player.Spend(BlessingCost(blessing), "benedizioni_vecchie")) return $"Servono {BlessingCost(blessing)} Potere.";
            string text;
            switch (blessing)
            {
                case Blessing.Cura: hero.HealFull(); text = "le ferite si chiudono"; break;
                case Blessing.Furia: hero.FuryTicks = 30; text = "una furia sovrumana lo invade"; break;
                case Blessing.Scudo: hero.ShieldTicks = 30; text = "un'ombra lo avvolge come uno scudo"; break;
                default: hero.Pact.AddDistrust(-5); text = "i suoi dubbi si placano"; break;
            }
            hero.Pact.LastGiftDay = State.Day;
            Emit("benedizione", new[] { hero }, hero.RegionId, State.Player.Id, text);
            return null;
        }

        public string BuyRelic(Relic relic)
        {
            var max = RelicInfo.First(r => r.relic == relic).maxLevel;
            if (State.Relics[relic] >= max) return "Al massimo.";
            if (!State.Player.Spend(RelicCost(relic), "negozio_reliquie")) return $"Servono {RelicCost(relic)} Potere.";
            State.Relics[relic]++;
            return null;
        }

        /// <summary>
        /// Patto locale: 2-3 abitanti di una città tra cui scegliere. Restano nel mondo anche se non scegli nessuno.
        /// </summary>
        public List<Hero> LocalCandidates(string regionId)
        {
            var already = State.Alive.Where(h => !h.IsWarlock && h.RegionId == regionId && h.PartyId == null).Take(3).ToList();
            while (already.Count < 2) already.Add(SpawnHero(regionId));
            return already;
        }

        /// <summary>L'esito dell'ultimo ordine dato dal giocatore (per l'interfaccia e il simulatore).</summary>
        public OrderOutcome LastOrder { get; private set; }

        /// <summary>Quanto costa mandare un warlock a un Sigillo: sale con il grado di Rinomanza, non con i Sigilli già compiuti.</summary>
        public static int SealCost(Lord lord, SealQuest seal = null) => seal?.Paid == true ? 0 : Balance.At(Balance.Current.sealCostByTier, lord?.RenownTier ?? 0);

        private static bool PaySeal(Lord lord, SealQuest seal)
        {
            if (seal.Paid) return true;
            if (!lord.Spend(SealCost(lord), "sigilli")) return false;
            seal.Paid = true;
            return true;
        }

        /// <summary>Ordina a un tuo warlock di lasciare tutto e andare a compiere un Sigillo.</summary>
        public string OrderToSeal(string heroId, string sealId)
        {
            var hero = State.Hero(heroId);
            var seal = State.Player.Seals.FirstOrDefault(s => s.Id == sealId);
            if (hero?.Pact == null || hero.Pact.LordId != State.Player.Id) return "Non è un tuo warlock.";
            if (seal == null || seal.Completed) return "Sigillo non disponibile.";
            if (!hero.CanFight) return "Non è in condizione di viaggiare.";
            if (State.Party(hero.PartyId)?.State == PartyState.Battaglia) return "Sta combattendo: aspetta la fine dello scontro.";
            if (State.Player.Power < SealCost(State.Player, seal)) return $"Servono {SealCost(State.Player, seal)} Potere.";
            // Il prezzo si paga solo se accetta.
            var o = Ask(hero, MissionType.Sigillo, seal.RegionId, $"compiere il Sigillo: {seal.Name}", seal.Id);
            if (!o.Refused) PaySeal(State.Player, seal);
            LastOrder = o;
            return null;
        }

        /// <summary>Ordina a un tuo warlock di intercettare una compagnia rivale.</summary>
        public string OrderIntercept(string heroId, string targetPartyId)
        {
            var hero = State.Hero(heroId);
            var target = State.Party(targetPartyId);
            if (hero?.Pact == null || hero.Pact.LordId != State.Player.Id) return "Non è un tuo warlock.";
            if (target == null) return "Quella compagnia non c'è più.";
            if (State.Party(hero.PartyId)?.State == PartyState.Battaglia) return "Sta combattendo: aspetta la fine dello scontro.";
            var where = State.Members(target).FirstOrDefault()?.RegionId ?? target.TargetRegionId;
            var o = Ask(hero, MissionType.Intercetta, where, $"intercettare {TemplateList(State.Members(target))}");
            LastOrder = o;
            if (o.Refused) return null;
            o.Party.TargetPartyId = target.Id;
            return null;
        }

        /// <summary>
        /// Un ordine eseguito: lascia il party e viaggia da solo, o con tutto il gruppo se si è convinto (withParty).
        /// Costa Diffidenza (non a chi ha Devozione 10+).
        /// </summary>
        public Party Order(Hero hero, string regionId, MissionType mission, string text, string sealId, bool withParty = false)
        {
            var old = State.Party(hero.PartyId);
            if (withParty && old != null && Companions(hero).Count > 0)
            {
                var members = new List<Hero> { hero };
                members.AddRange(Companions(hero));
                Disband(old, "nuova missione");
                if (!hero.Pact.ObeysWithoutDistrust) hero.Pact.AddDistrust(mission == MissionType.Sigillo ? 2 : 3);
                var together = CreateParty(members, regionId, mission, text, hero.Pact.LordId);
                together.SealId = sealId;
                Convince(together, hero);
                if (State.Lord(hero.Pact.LordId)?.IsPlayer == true) Emit("ordine", members, regionId, hero.Pact.LordId, text);
                return together;
            }
            if (old != null)
            {
                old.MemberIds.Remove(hero.Id);
                hero.PartyId = null;
                old.AddLog($"{hero.Name} se ne va senza spiegazioni.");
                if (!State.Members(old).Any()) Disband(old, "sciolta");
            }
            if (!hero.Pact.ObeysWithoutDistrust) hero.Pact.AddDistrust(mission == MissionType.Sigillo ? 2 : 3);
            var p = CreateParty(new[] { hero }, regionId, mission, text, hero.Pact.LordId);
            p.SealId = sealId;
            if (State.Lord(hero.Pact.LordId)?.IsPlayer == true) Emit("ordine", new[] { hero }, regionId, hero.Pact.LordId, text);
            return p;
        }
    }
}
