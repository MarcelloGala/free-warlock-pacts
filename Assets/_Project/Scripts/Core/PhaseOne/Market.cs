using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Vendere e comprare: ognuno vende la roba che non gli serve, compra pozioni, e se può permetterselo una cosa migliore di quella che indossa. Fanno
    /// da soli, ognuno con le sue monete. La roba rara di Fosco non la tocca nessuno: la decide il giocatore.
    /// </summary>
    public static class Market
    {
        /// <summary>Quando sono aperte le botteghe.</summary>
        public const float Opens = 8, Closes = 20;
        /// <summary>Quanto costa una pozione. Fosco ne compra finché ne ha <see cref="PhaseOneState.PotionsWanted"/>.</summary>
        public const int PotionPrice = 25;
        /// <summary>Quante cose da indossare ci sono sul banco in un giorno, per uno che guarda.</summary>
        private const int Wares = 6;
        /// <summary>Quante pozioni si tiene in tasca un compagno.</summary>
        public const int FriendPotions = 1;

        /// <summary>Le cianfrusaglie che si vendono, e a quanto.</summary>
        private static readonly Dictionary<string, int> Junk = new Dictionary<string, int>
        {
            ["gemma"] = 25, ["pelle-lupo"] = 4, ["zanna"] = 2, ["seta-ragno"] = 5, ["corda"] = 1, ["torcia"] = 1, ["candela"] = 1, ["fibbia"] = 2, ["dado-osso"] = 2, ["campanella"] = 2
        };

        public static bool Open(PhaseOneState s) => s.Hour >= Opens && s.Hour < Closes;

        /// <summary>Quanto costa una cosa da indossare; chi la rivende ne prende la metà.</summary>
        public static int Price(Item i) => i.Rarity != Rarity.Comune ? 60 : Loot.IsBetter(i.Id) ? 30 : 12;

        /// <summary>Fanno tutti insieme il giro delle botteghe, se oggi non l'hanno ancora fatto: così nei paesini e durante il racconto, mentre in città ci va ognuno per conto suo (vedi <see cref="Routine"/>). Rende com'è andata, una riga per fatto; vuoto se non hanno concluso niente.</summary>
        public static List<string> Visit(PhaseOneState s)
        {
            var told = new List<string>();
            if (s.tradedOn == s.day || !Open(s)) return told;
            s.tradedOn = s.day;
            foreach (var who in Party(s)) Sell(s, who, told);
            foreach (var who in Party(s)) Buy(s, who, told);
            s.notes.AddRange(told);
            return told;
        }

        /// <summary>Uno vende quello che non gli serve.</summary>
        public static void Sell(PhaseOneState s, string who, List<string> told)
        {
            var kit = s.KitOf(who);
            var (coins, sold) = (0, new List<string>());
            void Sold(string id, int price)
            {
                coins += price;
                if (!sold.Contains(id)) sold.Add(id);
            }
            if (who == Cast.Fosco)
            {
                foreach (var j in Junk)
                    while (s.Take(j.Key)) Sold(j.Key, j.Value);
                // Le cose da indossare le vende solo se sono comuni e peggiori di quelle che ha addosso.
                var body = Wardrobe.BodyOf(s, who);
                foreach (var i in s.Bag.Where(x => !x.Empty).Select(x => Items.Find(x.item)).Where(i => i != null && i.Wearable && !i.Story && i.Rarity == Rarity.Comune && body.CanUse(i) && kit[i.Slot].Length > 0 && Wardrobe.Gain(kit, i, body) <= 0).ToList())
                    if (s.Take(i.Id)) Sold(i.Id, Price(i) / 2);
            }
            else
            {
                // Quello che possiede e non indossa non gli serve più.
                var spare = kit.own.ToList();
                foreach (var worn in kit.worn) spare.Remove(worn);
                foreach (var i in spare.Select(Items.Find).Where(i => i != null && !i.Story && i.Rarity == Rarity.Comune))
                {
                    kit.own.Remove(i.Id);
                    Sold(i.Id, Price(i) / 2);
                }
            }
            if (coins == 0) return;
            kit.coins += coins;
            var names = sold.Take(3).Select(id => Items.Find(id).Name.ToLowerInvariant());
            told.Add($"{Cast.Name(who)} ha venduto {string.Join(", ", names)}{(sold.Count > 3 ? " e altro" : "")}: {Coins(coins)}");
        }

        /// <summary>
        /// Uno compra: prima le pozioni, poi, se gli resta una bella somma, una cosa migliore di quella che indossa. I soldi per una pozione li tiene
        /// sempre da parte.
        /// </summary>
        public static void Buy(PhaseOneState s, string who, List<string> told)
        {
            var kit = s.KitOf(who);
            var fosco = who == Cast.Fosco;
            var potions = 0;
            while (kit.coins >= PotionPrice && (fosco ? s.Count(Items.Potion) < s.PotionsWanted && s.Give(Items.Potion) : kit.potions < FriendPotions))
            {
                if (!fosco) kit.potions++;
                kit.coins -= PotionPrice;
                potions++;
            }
            if (potions > 0) told.Add($"{Cast.Name(who)} ha comprato {(potions == 1 ? "una pozione" : potions + " pozioni")} di cura");
            // Dadi a parte: la merce sul banco non cambia il resto della storia.
            var name = who.Aggregate(17L, (n, c) => n * 31 + c);
            var dice = new SavedDice { state = s.dice.state ^ 0x3C6EF372L ^ s.day ^ name * 7919 };
            var body = Wardrobe.BodyOf(s, who);
            var best = Enumerable.Range(0, Wares).Select(_ => Items.Find(Loot.Ware(dice)))
                .Where(i => Price(i) + PotionPrice <= kit.coins && Wardrobe.Gain(kit, i, body) > 0 && !(fosco && Precious(kit, i)))
                .OrderByDescending(i => Wardrobe.Gain(kit, i, body)).FirstOrDefault();
            if (best == null) return;
            if (fosco) Put(s, kit, best);
            else
            {
                kit.own.Add(best.Id);
                Wardrobe.Choose(kit, body);
                if (!kit.worn.Contains(best.Id))
                {
                    kit.own.Remove(best.Id);
                    Wardrobe.Choose(kit, body);
                    return;
                }
            }
            kit.coins -= Price(best);
            told.Add($"{Cast.Name(who)} ha comprato {best.Name.ToLowerInvariant()}, e l’ha già addosso");
        }

        /// <summary>Per far posto a questo Fosco dovrebbe togliersi qualcosa di raro: quello lo decide il giocatore.</summary>
        private static bool Precious(Kit kit, Item i) => new[] { kit.At(i.Slot), i.TwoHanded ? kit.At(Slot.Sinistra) : null }.Any(old => old != null && (old.Rarity != Rarity.Comune || old.Story));

        /// <summary>Fosco si mette la cosa nuova. Quella di prima va nell'inventario, o al mercante se non c'è posto.</summary>
        private static void Put(PhaseOneState s, Kit kit, Item i)
        {
            foreach (var slot in i.TwoHanded ? new[] { i.Slot, Slot.Sinistra } : new[] { i.Slot })
            {
                var old = kit.At(slot);
                kit[slot] = "";
                if (old != null && !s.Give(old.Id)) kit.coins += Price(old) / 2;
            }
            kit[i.Slot] = i.Id;
        }

        private static IEnumerable<string> Party(PhaseOneState s) => Friends(s).Prepend(Cast.Fosco);
        private static IEnumerable<string> Friends(PhaseOneState s) => s.WithNello ? new[] { Cast.Ottavia, Cast.Nello } : new[] { Cast.Ottavia };
        private static string Coins(int n) => n == 1 ? "una moneta" : $"{n} monete";
    }
}
