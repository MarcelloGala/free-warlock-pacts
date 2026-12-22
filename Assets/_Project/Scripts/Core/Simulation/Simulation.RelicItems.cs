using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.Simulation
{
    public enum RelicItemKind
    {
        /// <summary>La indossa un warlock: più forte in battaglia e più tributo.</summary>
        DaIndossare,
        /// <summary>Va riportata al Lord, in un luogo dove ha influenza: dà un potere permanente.</summary>
        DaRiportare,
        /// <summary>Va custodita in una rovina del Lord: rende Potere finché la tieni.</summary>
        DaCustodire
    }

    public enum RelicItemState
    {
        /// <summary>Ancora nel luogo della sfida.</summary>
        DaPrendere,
        /// <summary>Nelle mani di un warlock (indossata o in viaggio).</summary>
        Portata,
        /// <summary>Consegnata al Lord: effetto permanente.</summary>
        Consegnata,
        /// <summary>Custodita in una rovina.</summary>
        Custodita,
        /// <summary>Svanita con chi la portava (un Cacciatore): la sfida riapre dopo relicReturnDays giorni.</summary>
        Scomparsa
    }

    /// <summary>Una reliquia come oggetto: si conquista con la sfida, poi si indossa, si riporta o si custodisce.</summary>
    public sealed class RelicItem
    {
        public string Id { get; }
        public string Name { get; set; }
        public string QuestId { get; set; }
        public RelicItemKind Kind { get; }
        public RelicItemState State { get; set; } = RelicItemState.DaPrendere;
        public string LordId { get; set; }
        public string HolderHeroId { get; set; }
        /// <summary>Rovina dove è custodita.</summary>
        public string RegionId { get; set; }

        /// <summary>Da indossare: bonus d'attacco, Potere al giorno e moltiplicatore del tributo.</summary>
        public int Attack { get; private set; }
        public int PowerPerDay { get; private set; }
        public float Tribute { get; private set; }
        /// <summary>Da riportare: il potere permanente che sblocca.</summary>
        public Relic Unlock { get; private set; }

        private RelicItem(string id, RelicItemKind kind)
        {
            Id = id;
            Kind = kind;
        }

        public static RelicItem Wear(string id, int attack, int power, float tribute) =>
            new RelicItem(id, RelicItemKind.DaIndossare) { Attack = attack, PowerPerDay = power, Tribute = tribute };

        public static RelicItem Deliver(string id, Relic unlock) => new RelicItem(id, RelicItemKind.DaRiportare) { Unlock = unlock };

        public static RelicItem Guard(string id, int powerPerDay) => new RelicItem(id, RelicItemKind.DaCustodire) { PowerPerDay = powerPerDay };

        public string KindLabel => Kind switch
        {
            RelicItemKind.DaIndossare => "da indossare",
            RelicItemKind.DaRiportare => "da riportare",
            _ => "da custodire"
        };

        public string EffectText => Kind switch
        {
            RelicItemKind.DaIndossare => $"Chi la indossa: +{Attack} attacco, +{PowerPerDay} Potere al giorno, tributo +{(int)(Tribute * 100)}%.",
            RelicItemKind.DaRiportare => "Riportata in un luogo tuo o dove hai almeno " + Simulation.DeliveryInfluence + " di Influenza: " + Simulation.RelicInfo.First(r => r.relic == Unlock).description,
            _ => $"Custodita in una tua rovina: +{PowerPerDay} Potere al giorno. Se un altro Lord prende la rovina, la prende anche lui."
        };
    }

    public sealed partial class Simulation
    {
        public const int DeliveryInfluence = 30;

        public IEnumerable<RelicItem> Items => State.RelicQuests.Select(q => q.Item);
        public RelicItem Item(string id) => Items.FirstOrDefault(i => i.Id == id);
        public IEnumerable<RelicItem> ItemsOf(string lordId) => Items.Where(i => i.LordId == lordId && i.State != RelicItemState.DaPrendere);

        /// <summary>Dove si può consegnare una reliquia: luoghi del Lord o con abbastanza Influenza.</summary>
        public bool CanDeliverAt(string lordId, Region r) => r != null && (r.OwnerLordId == lordId || r.InfluenceOf(lordId) >= DeliveryInfluence);

        /// <summary>Dove si può custodire: una rovina (luogo disabitato) del Lord.</summary>
        public static bool CanGuardAt(string lordId, Region r) => r != null && !r.Inhabited && r.OwnerLordId == lordId;

        /// <summary>Dà una reliquia a un warlock come se avesse vinto la sfida (test e debug).</summary>
        public void GrantItem(string itemId, string heroId)
        {
            var item = Item(itemId);
            var hero = State.Hero(heroId);
            if (item == null || hero?.Pact == null) return;
            var q = State.RelicQuest(item.QuestId);
            q.Completed = true;
            q.CompletedByLordId = hero.Pact.LordId;
            TakeItem(item, hero);
        }

        private void TakeItem(RelicItem item, Hero holder)
        {
            item.LordId = holder.Pact.LordId;
            item.HolderHeroId = holder.Id;
            item.RegionId = null;
            item.State = RelicItemState.Portata;
            RefreshItemBonuses();
            var lord = State.Lord(item.LordId);
            if (lord == null || lord.IsPlayer) return;

            // L'IA non perde tempo: consegna subito, o custodisce in una sua rovina se ne ha una.
            if (item.Kind == RelicItemKind.DaRiportare) CompleteDelivery(item, holder.RegionId);
            else if (item.Kind == RelicItemKind.DaCustodire)
            {
                var ruin = State.Map.Regions.FirstOrDefault(r => CanGuardAt(lord.Id, r));
                if (ruin != null) PlaceItem(item, ruin);
            }
        }

        /// <summary>Il warlock che porta la reliquia parte per consegnarla o custodirla in <paramref name="regionId"/>.</summary>
        public string SendItem(string itemId, string regionId)
        {
            var item = Item(itemId);
            var r = State.Region(regionId);
            var hero = State.Hero(item?.HolderHeroId);
            if (item == null || item.State != RelicItemState.Portata || hero == null) return "Nessuno la sta portando.";
            if (item.Kind == RelicItemKind.DaIndossare) return "Questa si indossa: resta addosso al warlock.";
            if (item.Kind == RelicItemKind.DaRiportare && !CanDeliverAt(item.LordId, r)) return $"Serve un luogo tuo o con almeno {DeliveryInfluence} di Influenza.";
            if (item.Kind == RelicItemKind.DaCustodire && !CanGuardAt(item.LordId, r)) return "Serve una rovina (luogo disabitato) che controlli.";
            if (!hero.CanFight) return $"{hero.FirstName} non è in condizione di viaggiare.";
            if (State.Party(hero.PartyId)?.State == PartyState.Battaglia) return "Sta combattendo: aspetta la fine dello scontro.";
            var verb = item.Kind == RelicItemKind.DaRiportare ? "consegnare" : "custodire";
            var p = Order(hero, r.Id, MissionType.Consegna, $"{verb} {item.Name} a {r.Name}", null);
            p.ItemId = item.Id;
            return null;
        }

        private void DeliveryArrived(Party p)
        {
            var item = Item(p.ItemId);
            var region = State.Region(p.TargetRegionId);
            if (item != null && item.State == RelicItemState.Portata && State.Members(p).Any(h => h.Id == item.HolderHeroId))
            {
                if (item.Kind == RelicItemKind.DaRiportare && CanDeliverAt(item.LordId, region)) CompleteDelivery(item, region.Id);
                else if (item.Kind == RelicItemKind.DaCustodire && CanGuardAt(item.LordId, region)) PlaceItem(item, region);
                else p.AddLog($"{region.Name} non è più un luogo sicuro: la reliquia resta nelle sue mani.");
            }
            Disband(p, "consegna");
        }

        private void CompleteDelivery(RelicItem item, string regionId)
        {
            item.State = RelicItemState.Consegnata;
            var hero = State.Hero(item.HolderHeroId);
            item.HolderHeroId = null;
            var max = RelicInfo.First(r => r.relic == item.Unlock).maxLevel;
            if (State.Lord(item.LordId)?.IsPlayer == true && State.Relics[item.Unlock] < max) State.Relics[item.Unlock]++;
            else State.Lord(item.LordId)?.Earn(Balance.Current.relicReward, "reliquie");
            GainRenown(State.Lord(item.LordId), Balance.Current.renownRelic, "reliquia");
            Emit("consegna", hero != null ? new[] { hero } : null, regionId, item.LordId, item.Name);
        }

        private void PlaceItem(RelicItem item, Region ruin)
        {
            var hero = State.Hero(item.HolderHeroId);
            item.State = RelicItemState.Custodita;
            item.HolderHeroId = null;
            item.RegionId = ruin.Id;
            Emit("custodia", hero != null ? new[] { hero } : null, ruin.Id, item.LordId, item.Name);
        }

        /// <summary>Chi porta una reliquia muore o perde il patto: la reliquia torna dove era.</summary>
        private void DropItems(Hero hero)
        {
            // Ucciso in un Incrocio: la reliquia se la prende il warlock che ha vinto lo scontro, non torna al suo posto.
            var party = State.Party(hero.PartyId);
            var foe = party?.OpponentPartyId != null ? State.Party(party.OpponentPartyId) : null;
            var taker = foe == null ? null : State.Standing(foe).FirstOrDefault(h => h.IsWarlock);
            foreach (var item in Items.Where(i => i.HolderHeroId == hero.Id && i.State == RelicItemState.Portata).ToList())
            {
                if (taker != null)
                {
                    if (party.ItemId == item.Id) party.ItemId = null;
                    TakeItem(item, taker);
                    var stolen = Emit("furto", new[] { taker }, hero.RegionId, taker.Pact.LordId, item.Name);
                    if (hero.Pact?.LordId == State.Player.Id) stolen.Tone = Events.EventTone.Dark;
                    continue;
                }
                item.State = RelicItemState.DaPrendere;
                item.HolderHeroId = null;
                item.LordId = null;
                var q = State.RelicQuest(item.QuestId);
                q.Completed = false;
                q.CompletedByLordId = null;
                Emit("reliquia_persa", new[] { hero }, q.RegionId, null, item.Name);
            }
            RefreshItemBonuses();
        }

        /// <summary>Chi la portava è svanito nell'ombra: della reliquia si perdono le tracce, poi la sfida riapre.</summary>
        private void LoseTrack(RelicItem item, Hero hero = null)
        {
            var q = State.RelicQuest(item.QuestId);
            item.State = RelicItemState.Scomparsa;
            item.HolderHeroId = null;
            item.LordId = null;
            q.CompletedByLordId = null;
            q.ReturnDay = State.Day + Balance.Current.relicReturnDays;
            Emit("reliquia_scomparsa", hero != null ? new[] { hero } : null, q.RegionId, null, item.Name);
        }

        /// <summary>Le reliquie scomparse da abbastanza giorni ricompaiono al loro posto, di nuovo da conquistare.</summary>
        private void ReturnLostItems()
        {
            foreach (var item in Items.Where(i => i.State == RelicItemState.Scomparsa).ToList())
            {
                var q = State.RelicQuest(item.QuestId);
                if (State.Day < q.ReturnDay) continue;
                item.State = RelicItemState.DaPrendere;
                q.Completed = false;
                Emit("reliquia_tornata", null, q.RegionId, null, item.Name);
            }
        }

        /// <summary>Chi conquista una rovina prende anche le reliquie custodite lì.</summary>
        private void StealItems(Region r, Lord newOwner)
        {
            foreach (var item in Items.Where(i => i.State == RelicItemState.Custodita && i.RegionId == r.Id && i.LordId != newOwner.Id))
            {
                var old = item.LordId;
                item.LordId = newOwner.Id;
                var e = Emit("reliquia_rubata", null, r.Id, newOwner.Id, item.Name);
                if (State.Lord(old) is Lord l) e.Extra["vecchio_padrone"] = l.Name;
            }
        }

        private void RefreshItemBonuses()
        {
            foreach (var h in State.Heroes) h.ItemAttack = h.Pact != null && Has(h.Pact.LordId, Boon.Pietra) ? 1 : 0;
            foreach (var item in Items.Where(i => i.Kind == RelicItemKind.DaIndossare && i.State == RelicItemState.Portata))
                if (State.Hero(item.HolderHeroId) is Hero h) h.ItemAttack += item.Attack;
        }

        /// <summary>Moltiplicatore del tributo per le reliquie indossate.</summary>
        public float ItemTribute(Hero h) => 1f + Items.Where(i => i.Kind == RelicItemKind.DaIndossare && i.State == RelicItemState.Portata && i.HolderHeroId == h.Id).Sum(i => i.Tribute);

        private void ItemsDay()
        {
            ReturnLostItems();
            // Chi porta una reliquia e cambia padrone (tentazione) la porta con sé; chi perde il patto la perde.
            foreach (var item in Items.Where(i => i.State == RelicItemState.Portata).ToList())
            {
                var holder = State.Hero(item.HolderHeroId);
                if (holder?.Pact == null) { if (holder != null) DropItems(holder); }
                else item.LordId = holder.Pact.LordId;
            }
            foreach (var item in Items)
            {
                var lord = State.Lord(item.LordId);
                if (lord == null) continue;
                if (item.Kind == RelicItemKind.DaIndossare && item.State == RelicItemState.Portata && State.Hero(item.HolderHeroId)?.Alive == true)
                    lord.Earn(item.PowerPerDay, "reliquie");
                else if (item.State == RelicItemState.Custodita && State.Region(item.RegionId)?.OwnerLordId == lord.Id)
                    lord.Earn(item.PowerPerDay, "reliquie");
            }
        }
    }
}
