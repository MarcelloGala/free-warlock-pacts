using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Vendere e comprare: ognuno vende la roba che non gli serve, compra pozioni, e se può permetterselo una cosa migliore di quella che indossa. Fanno
    /// da soli, ognuno con le sue monete, e le regole sono le stesse per chiunque: il gruppo di Fosco, quello di un altro warlock e quelli che verranno.
    /// </summary>
    public static class Market
    {
        /// <summary>Quando sono aperte le botteghe.</summary>
        public const float Opens = 8, Closes = 20;
        /// <summary>Quanto costa una pozione. Ognuno ne compra finché ne ha <see cref="PotionsWanted"/>.</summary>
        public const int PotionPrice = 25;
        /// <summary>Quante cose da indossare ci sono sul banco in un giorno, per uno che guarda.</summary>
        private const int Wares = 6;

        /// <summary>Le cianfrusaglie che si vendono, e a quanto.</summary>
        private static readonly Dictionary<string, int> Junk = new Dictionary<string, int>
        {
            ["gemma"] = 25, ["pelle-lupo"] = 4, ["zanna"] = 2, ["seta-ragno"] = 5, ["corda"] = 1, ["torcia"] = 1, ["candela"] = 1, ["fibbia"] = 2, ["dado-osso"] = 2, ["campanella"] = 2
        };

        public static bool Open(PhaseOneState s) => s.Hour >= Opens && s.Hour < Closes;

        /// <summary>Quanto costa una cosa magica, livello per livello.</summary>
        private static readonly int[] Dear = { 60, 120, 220, 350, 520 };

        /// <summary>Quanto costa una cosa da indossare; chi la rivende ne prende la metà.</summary>
        public static int Price(Item i) => i.Rarity != Rarity.Comune ? Dear[Math.Min(i.Level, Dear.Length) - 1] : Supplies.Find(i.Id)?.Price ?? (Loot.IsFine(i.Id) ? 120 : Loot.IsBetter(i.Id) ? 30 : 12);

        /// <summary>Quanto paga davvero lui: con il sigillo della carovana, un quinto in meno.</summary>
        internal static int Cost(PhaseOneState s, string who, int price) => Friendly(s, who) ? price - price / 5 : price;
        private static bool Friendly(PhaseOneState s, string who) => s.KitOf(who).Worn.Any(i => i.Perk == Items.Discount);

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

        // ---------------------------------------------------------------- quello che uno ha

        /// <summary>L'unica differenza tra Fosco e gli altri: le sue cose stanno nell'inventario che apre il giocatore.</summary>
        private static bool Bagged(string who) => who == Cast.Fosco;

        /// <summary>Quello che ha e non indossa, una voce per ogni pezzo.</summary>
        public static List<string> Spare(PhaseOneState s, string who)
        {
            if (Bagged(who)) return s.Bag.Where(x => !x.Empty).SelectMany(x => Enumerable.Repeat(x.item, x.count)).ToList();
            var kit = s.KitOf(who);
            var spare = kit.own.ToList();
            foreach (var worn in kit.worn) spare.Remove(worn);
            return spare;
        }

        internal static void Lose(PhaseOneState s, string who, string item)
        {
            if (Bagged(who)) s.Take(item);
            else s.KitOf(who).own.Remove(item);
        }

        public static int Potions(PhaseOneState s, string who) => Bagged(who) ? s.Count(Items.Potion) : s.KitOf(who).potions;

        /// <summary>Quante pozioni vuole avere di scorta: una, più i posti che gli danno le cose che ha.</summary>
        public static int PotionsWanted(PhaseOneState s, string who) => 1 + s.KitOf(who).Worn.Sum(i => i.Potions) + (Bagged(who) ? s.Pockets : 0);

        /// <summary>Gli mette in tasca una pozione. Falso se non ci sta.</summary>
        internal static bool Pocket(PhaseOneState s, string who)
        {
            if (Bagged(who)) return s.Give(Items.Potion);
            s.KitOf(who).potions++;
            return true;
        }

        /// <summary>Gli dà una cosa: se è meglio di quella che ha se la mette.</summary>
        internal static bool Own(PhaseOneState s, string who, string item)
        {
            if (Bagged(who)) return s.Give(item);
            var kit = s.KitOf(who);
            kit.own.Add(item);
            Wardrobe.Choose(kit, Wardrobe.BodyOf(s, who));
            return true;
        }

        public static bool IsJunk(string item) => Junk.ContainsKey(item);

        // ---------------------------------------------------------------- vendere e comprare

        /// <summary>Uno vende quello che non gli serve; se serve a uno del suo gruppo, lo dà a lui.</summary>
        public static void Sell(PhaseOneState s, string who, List<string> told)
        {
            var kit = s.KitOf(who);
            var body = Wardrobe.BodyOf(s, who);
            var (coins, sold) = (0, new List<string>());
            foreach (var id in Spare(s, who))
            {
                var i = Items.Find(id);
                if (i == null) continue;
                if (Bagged(who) && s.keepsakes.Exists(k => k.item == id))
                {
                    var worth = Keepsakes.Sell(s, id, told);
                    if (worth == 0) continue;
                    Lose(s, who, id);
                    coins += worth;
                    sold.Add(id);
                    continue;
                }
                if (!Junk.TryGetValue(id, out var price))
                {
                    // Le cose rare non si vendono, e quelle che gli starebbero meglio di ciò che ha se le tiene.
                    if (!i.Wearable || i.Story || i.Rarity != Rarity.Comune || Wardrobe.Gain(kit, i, body) > 0) continue;
                    var mate = PartyOf(s, who).FirstOrDefault(m => m != who && Wardrobe.Gain(s.KitOf(m), i, Wardrobe.BodyOf(s, m)) > 0);
                    if (mate != null && Own(s, mate, id))
                    {
                        Lose(s, who, id);
                        told.Add($"{Cast.Name(who)} ha dato {i.Name.ToLowerInvariant()} a {Cast.Name(mate)}");
                        continue;
                    }
                    price = Price(i) / 2;
                }
                Lose(s, who, id);
                coins += price;
                if (!sold.Contains(id)) sold.Add(id);
            }
            if (coins == 0) return;
            if (Friendly(s, who)) coins += coins / 5;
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
            Stock(s, who, told);
            // Dadi a parte: la merce sul banco non cambia il resto della storia.
            var name = who.Aggregate(17L, (n, c) => n * 31 + c);
            var dice = new SavedDice { state = s.dice.state ^ 0x3C6EF372L ^ s.day ^ name * 7919 };
            var body = Wardrobe.BodyOf(s, who);
            var best = Loot.Stall(s, who, dice, Wares).Select(Items.Find)
                .Where(i => Cost(s, who, Price(i)) + PotionPrice <= kit.coins && Wardrobe.Gain(kit, i, body) > 0 && !Chosen(who, kit.At(i.Slot)))
                .OrderByDescending(i => Wardrobe.Gain(kit, i, body)).FirstOrDefault();
            if (best != null && PutOn(s, kit, best, body)) Paid();
            Supplies.Buy(s, who, dice, told);

            void Paid()
            {
                kit.coins -= Cost(s, who, Price(best));
                Loot.Sold(s, best);
                told.Add($"{Cast.Name(who)} ha comprato {best.Name.ToLowerInvariant()}, e l’ha già addosso");
                // In uno zaino nuovo ci sta una pozione in più.
                Stock(s, who, told);
            }
        }

        /// <summary>Una cosa magica addosso a Fosco ce l'ha messa il giocatore: da solo non la cambia.</summary>
        private static bool Chosen(string who, Item worn) => Bagged(who) && worn != null && worn.Rarity != Rarity.Comune;

        /// <summary>Compra le pozioni che gli mancano.</summary>
        private static void Stock(PhaseOneState s, string who, List<string> told)
        {
            var kit = s.KitOf(who);
            var potions = 0;
            var price = Cost(s, who, PotionPrice);
            while (kit.coins >= price && Potions(s, who) < PotionsWanted(s, who) && Pocket(s, who))
            {
                kit.coins -= price;
                potions++;
            }
            if (potions > 0) told.Add($"{Cast.Name(who)} ha comprato {(potions == 1 ? "una pozione" : potions + " pozioni")} di cura");
        }

        /// <summary>Si mette la cosa nuova; quella di prima resta sua, e la vende al prossimo giro. Falso se non sa dove metterla.</summary>
        private static bool PutOn(PhaseOneState s, Kit kit, Item i, Body body)
        {
            if (!Bagged(kit.who))
            {
                kit.own.Add(i.Id);
                Wardrobe.Choose(kit, body);
                if (kit.worn.Contains(i.Id)) return true;
                kit.own.Remove(i.Id);
                Wardrobe.Choose(kit, body);
                return false;
            }
            var slots = (i.TwoHanded ? new[] { i.Slot, Slot.Sinistra } : new[] { i.Slot }).Where(x => kit[x].Length > 0).ToList();
            if (s.Bag.Count(x => x.Empty) < slots.Count) return false;
            foreach (var slot in slots)
            {
                s.Give(kit[slot]);
                kit[slot] = "";
            }
            kit[i.Slot] = i.Id;
            return true;
        }

        private static IEnumerable<string> Party(PhaseOneState s) => s.WithNello ? new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello } : new[] { Cast.Fosco, Cast.Ottavia };

        /// <summary>Tutto il gruppo di uno, di qualunque gruppo sia.</summary>
        public static IEnumerable<string> PartyOf(PhaseOneState s, string who) => Bands.With(s, who) is { } p ? Bands.Company(p) : Party(s);

        private static string Coins(int n) => n == 1 ? "una moneta" : $"{n} monete";
    }
}
