#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il banco mentre qualcuno compra: chi è, cosa ha davanti e perché lo prende o lo lascia. Le regole stanno in <see cref="Market"/>.</summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>La sosta che si sta guardando, e quella di cui si è chiuso il banco.</summary>
        private string _buying, _shut;
        /// <summary>Quello che ha toccato chi gioca, per posto sul banco; -1 = segue lo sguardo di chi compra.</summary>
        private int _ware = -1;
        private int _counterStep;
        /// <summary>Cosa c'è a schermo, per non rifarlo a ogni frame.</summary>
        private string _counterShown;

        private void ListenShop()
        {
            _view.WareTapped += i =>
            {
                _ware = _ware == i ? -1 : i;
                _counterShown = null;
            };
            _view.ShopToggled += () =>
            {
                _shut = _shut == _buying ? null : _buying;
                _counterShown = null;
            };
        }

        /// <summary>Chi è davanti a un banco adesso: quello che si segue, o uno del gruppo nella stanza che si guarda.</summary>
        private Stop Buying(TownLife life, float now)
        {
            if (life == null) return null;
            Stop Of(string who) => Routine.Now(life, who, now) is { } x && x.habit == Habits.Buy && x.from <= now ? x : null;
            if (_followed != null) return Of(_followed);
            return _room?.People.Where(p => p.Mine).Select(p => Of(p.Id)).FirstOrDefault(x => x != null && x.place == _room.Place);
        }

        /// <summary>Apre il banco se c'è qualcuno che compra. Vero se è aperto.</summary>
        private bool ShowShop(TownLife life, float now)
        {
            var x = Buying(life, now);
            var s = BagGame;
            var key = x == null ? null : x.who + ":" + x.from;
            if (key != _buying) (_buying, _ware) = (key, -1);
            var kit = x == null ? null : s.KitOf(x.who);
            // Quando si decide, si guarda di nuovo quello che fa.
            if (kit != null && kit.counter.step != _counterStep) (_counterStep, _ware) = (kit.counter.step, -1);
            var open = kit != null && key != _shut && kit.counter.wares.Count > 0;
            var offers = open ? Market.Offers(s, x.who) : null;
            var eye = open ? Market.Eyes(offers, Routine.Part(x, now)) : -1;
            var shown = open ? $"{key}/{eye}/{_ware}/{kit.coins}/{kit.counter.step}/{kit.counter.potions}" : "chiuso/" + key;
            if (shown == _counterShown) return open;
            _counterShown = shown;
            _rig.Covered = open ? 0.4f : 0;
            _view.Shop(open ? Counter(s, x.who, offers, eye) : null, x != null && kit.counter.wares.Count > 0);
            return open;
        }

        /// <summary>Non si guarda più nessuno, o si è aperto altro.</summary>
        private void HideShop()
        {
            if (_counterShown == null) return;
            _counterShown = null;
            _rig.Covered = 0;
            _view.Shop(null);
        }

        private static string Sum(int n) => n == 1 ? "una moneta" : n + " monete";

        private PhaseOneView.ShopPage Counter(PhaseOneState s, string who, List<Offer> offers, int eye)
        {
            var kit = s.KitOf(who);
            var c = kit.counter;
            var done = c.step == Core.PhaseOne.Counter.Done;
            var page = new PhaseOneView.ShopPage
            {
                Who = who, Coins = Sum(kit.coins), Aside = $"{Market.PotionPrice} le tiene per una pozione",
                Mood = !done ? "Sceglie e paga da sé" : c.bought.Length > 0 ? "Ha finito di comprare" : "Oggi non ha trovato niente che valga la spesa"
            };
            var potion = Market.Cost(s, who, Market.PotionPrice);
            var missing = Market.PotionsWanted(s, who) - Market.Potions(s, who);
            page.Also = c.taken.Count > 0 ? "Ha preso anche " + string.Join(" e ", c.taken.Select(g => Items.Find(g).Name.ToLowerInvariant())) : !done && c.goods.Count > 0 ? "Alla fine guarda le cose da consumare" : null;
            page.Supplies.Add((Items.Potion, $"Pozione di cura, {potion} monete",
                c.potions == 1 ? "Ne ha comprata una" : c.potions > 1 ? $"Ne ha comprate {c.potions}" : missing <= 0 ? "Ne ha già di scorta" : kit.coins < potion ? $"Mancano {Sum(potion - kit.coins)}" : "Ne vuole una",
                c.potions > 0 ? 1 : missing > 0 && kit.coins < potion ? -1 : 0));
            for (var i = 0; i < offers.Count; i++)
            {
                var o = offers[i];
                var mine = o.Verdict == Verdict.Bought;
                var eyed = i == eye && !done;
                page.Wares.Add(new PhaseOneView.Ware
                {
                    Cell = new PhaseOneView.Cell
                    {
                        Icon = o.Item.Icon, Frame = FrameOf(o.Item), On = eyed || i == _ware, Dim = o.Verdict == Verdict.CannotUse, Mark = Mark(o.Item), Rarity = (int)o.Item.Rarity,
                        Tag = mine ? "Comprato" : null, Tone = mine ? PhaseOneView.Good : null
                    },
                    Name = o.Item.Name, Price = mine ? null : Sum(o.Price), Dear = o.Missing > 0 && !mine, Eyed = eyed,
                    Why = eyed && o.Verdict == Verdict.Wants ? "Ci sta pensando" : Why(o), Sign = mine ? 1 : o.Verdict == Verdict.TooDear || o.Verdict == Verdict.CannotUse ? -1 : 0
                });
            }
            var at = _ware >= 0 && _ware < offers.Count ? _ware : eye;
            if (at >= 0) page.Pair = PairOf(s, kit, offers[at]);
            return page;
        }

        private static string Why(Offer o) => o.Verdict switch
        {
            Verdict.Bought => "È già addosso",
            Verdict.Wants => "Può permetterselo",
            Verdict.TooDear => "Mancano " + Sum(o.Missing),
            Verdict.HandsFull => "Non ha una mano libera",
            Verdict.Owned => "Ne ha già uno uguale",
            Verdict.Worse => "Quello che ha è meglio",
            _ => "Non sa usarlo"
        };

        /// <summary>Sul banco c'è meno posto: della maestria e dei poteri solo il nome.</summary>
        private static PhaseOneView.Half Short(string head, Item i)
        {
            var half = HalfOf(head, i, false);
            if (i == null) return half;
            if (i.Slot == Slot.Arma && i.Mastery != Mastery.Nessuna) half.Kind += ", " + Items.Name(i.Mastery).ToLowerInvariant();
            if (i.PerkText.Length > 0) half.Kind += " · " + i.PerkName;
            return half;
        }

        private static PhaseOneView.Pair PairOf(PhaseOneState s, Kit kit, Offer o)
        {
            var i = o.Item;
            var mine = o.Verdict == Verdict.Bought;
            var now = mine ? new Kit { who = kit.who, worn = kit.counter.before } : kit;
            var old = now.At(i.Slot);
            return new PhaseOneView.Pair
            {
                Now = Short(mine ? "Prima aveva" : HeadOf(i), old), Then = Short(mine ? HeadOf(i) : "Al suo posto", i),
                Rows = ItemText.Rows(now, mine ? kit : ItemText.With(kit, i), Wardrobe.BodyOf(s, kit.who), i.Slot),
                Foot = mine ? old == null ? $"Dopo la spesa restano {Sum(kit.coins)}." : old.Rarity == Rarity.Comune ? $"«{old.Name}» torna in vendita al prossimo giro, per {Sum(Market.Price(old) / 2)}." : $"«{old.Name}» resta tra le sue cose."
                    : o.Verdict == Verdict.TooDear ? $"Mancano {Sum(o.Missing)}, contando le {Market.PotionPrice} per la pozione."
                    : o.Verdict == Verdict.Wants ? $"Se compra, restano {Sum(kit.coins - o.Price)}."
                    : o.Verdict == Verdict.CannotUse ? $"Non sa usare {Items.Name(i.Needs)}."
                    : o.Verdict == Verdict.HandsFull ? "L’arma che ha vuole due mani." : Why(o) + "."
            };
        }
    }
}
#endif
