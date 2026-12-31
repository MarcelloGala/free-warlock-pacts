using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che uno trova sul banco oggi, e com'è andata. Si salva con le sue cose.</summary>
    [Serializable]
    public sealed class Counter
    {
        public List<string> wares = new List<string>();
        /// <summary>Le cose da consumare in vendita, e quelle che ha preso (vedi <see cref="Supplies"/>).</summary>
        public List<string> goods = new List<string>(), taken = new List<string>();
        /// <summary>A che punto è: appena arrivato, ha già preso le pozioni, ha finito.</summary>
        public int step;
        public int potions;
        /// <summary>Quello che ha comprato; vuoto se niente.</summary>
        public string bought = "";
        /// <summary>Com'era vestito prima di comprarlo.</summary>
        public List<string> before = new List<string>();

        public const int Fresh = 0, Stocked = 1, Done = 2;
    }

    /// <summary>Cosa ne pensa chi compra di una cosa sul banco.</summary>
    public enum Verdict { Bought, Wants, TooDear, HandsFull, Owned, Worse, CannotUse }

    /// <summary>Una cosa sul banco, come la vede chi compra.</summary>
    public sealed class Offer
    {
        public Item Item;
        public int Price, Missing;
        public double Gain;
        public Verdict Verdict;
    }

    public static partial class Market
    {
        /// <summary>A che punto della sosta uno si decide e paga, da 0 a 1. Il resto del tempo si guarda intorno.</summary>
        public const float Decides = 0.6f;
        /// <summary>Quante cose prende in mano prima di decidersi.</summary>
        private const int Looks = 3;

        /// <summary>Mette la merce sul banco per uno. Dadi a parte: non cambia il resto della storia.</summary>
        public static void Lay(PhaseOneState s, string who)
        {
            var name = who.Aggregate(17L, (n, c) => n * 31 + c);
            var dice = new SavedDice { state = s.dice.state ^ 0x3C6EF372L ^ s.day ^ name * 7919 };
            s.KitOf(who).counter = new Counter { wares = Loot.Stall(s, who, dice, Wares), goods = Supplies.OnCounter(dice) };
        }

        /// <summary>
        /// Uno sta comprando: arrivato, prende le pozioni che gli mancano; a <see cref="Decides"/> della sosta, se gli resta una bella somma, una cosa
        /// migliore di quella che indossa. I soldi per una pozione li tiene sempre da parte. Si può chiamare quante volte si vuole.
        /// </summary>
        /// <param name="part">Quanta sosta è passata, da 0 a 1.</param>
        public static void Shop(PhaseOneState s, string who, float part, List<string> told)
        {
            var kit = s.KitOf(who);
            if (kit.counter.wares.Count == 0) Lay(s, who);
            var c = kit.counter;
            if (c.step == Counter.Fresh)
            {
                c.step = Counter.Stocked;
                c.potions += Stock(s, who, told);
            }
            if (c.step != Counter.Stocked || part < Decides) return;
            c.step = Counter.Done;
            var best = Choice(s, who);
            var before = kit.worn.ToList();
            if (best != null && PutOn(s, kit, best.Item, Wardrobe.BodyOf(s, who)))
            {
                kit.coins -= best.Price;
                Loot.Sold(s, best.Item);
                (c.bought, c.before) = (best.Item.Id, before);
                told.Add($"{Cast.Name(who)} ha comprato {best.Item.Name.ToLowerInvariant()}, e l’ha già addosso");
                // In uno zaino nuovo ci sta una pozione in più.
                c.potions += Stock(s, who, told);
            }
            c.taken = Supplies.Buy(s, who, c.goods, told);
        }

        /// <summary>Quello che si prenderebbe adesso; null se niente fa per lui.</summary>
        public static Offer Choice(PhaseOneState s, string who) => Offers(s, who).Where(o => o.Verdict == Verdict.Wants).OrderByDescending(o => o.Gain).FirstOrDefault();

        /// <summary>Il banco come lo vede chi compra, con il motivo per cui ogni cosa va o non va. Vuoto se oggi non c'è ancora stato.</summary>
        public static List<Offer> Offers(PhaseOneState s, string who)
        {
            var kit = s.KitOf(who);
            var body = Wardrobe.BodyOf(s, who);
            var sold = false;
            return kit.counter.wares.Select(Items.Find).Where(i => i != null && (i.Rarity == Rarity.Comune || i.Id == kit.counter.bought || !s.found.Contains(i.Id))).Select(i =>
            {
                var o = new Offer { Item = i, Price = Cost(s, who, Price(i)), Gain = Wardrobe.Gain(kit, i, body) };
                o.Missing = Math.Max(0, o.Price + PotionPrice - kit.coins);
                var mine = !sold && i.Id == kit.counter.bought;
                sold |= mine;
                o.Verdict = mine ? Verdict.Bought
                    : !body.CanUse(i) ? Verdict.CannotUse
                    : kit[i.Slot] == i.Id ? Verdict.Owned
                    : i.Slot == Slot.Sinistra && kit.At(Slot.Arma)?.TwoHanded == true ? Verdict.HandsFull
                    : o.Gain <= 0 || Chosen(who, kit.At(i.Slot)) ? Verdict.Worse
                    : o.Missing > 0 ? Verdict.TooDear : Verdict.Wants;
                return o;
            }).ToList();
        }

        /// <summary>Quale cosa sul banco ha davanti in questo momento, per posto; -1 se il banco è vuoto. L'ultima che guarda è quella che prende.</summary>
        public static int Eyes(IReadOnlyList<Offer> offers, float part)
        {
            var all = Enumerable.Range(0, offers.Count).ToList();
            var bought = all.FindIndex(i => offers[i].Verdict == Verdict.Bought);
            if (bought >= 0 || all.Count == 0) return bought;
            var want = all.Where(i => offers[i].Verdict == Verdict.Wants).OrderByDescending(i => offers[i].Gain).ToList();
            // Prima quelle a cui tiene di meno; quelle che non sa usare solo se non c'è altro.
            var others = all.Where(i => want.Count == 0 || i != want[0]).OrderBy(i => offers[i].Verdict).ThenBy(i => i).Take(want.Count > 0 ? Looks - 1 : Looks).Reverse().ToList();
            if (want.Count > 0) others.Add(want[0]);
            return others[Math.Max(0, Math.Min(others.Count - 1, (int)(part / Decides * others.Count)))];
        }
    }
}
