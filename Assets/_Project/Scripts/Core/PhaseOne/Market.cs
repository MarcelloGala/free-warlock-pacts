using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il mercato di un luogo abitato: una volta al giorno il gruppo vende la roba che non serve e compra quello che gli manca. Fanno da soli, ognuno
    /// con le sue monete. Quello che Fosco può indossare non lo vende nessuno: lo decide il giocatore.
    /// </summary>
    public static class Market
    {
        /// <summary>Quando sono aperte le botteghe.</summary>
        public const float Opens = 8, Closes = 20;
        /// <summary>Quanto costa una pozione. Fosco ne compra finché ne ha <see cref="PhaseOneState.PotionsWanted"/>.</summary>
        public const int PotionPrice = 25;
        /// <summary>Quanti oggetti per un compagno ci sono sul banco in un giorno.</summary>
        private const int Wares = 6;

        /// <summary>Le cianfrusaglie che si vendono, e a quanto.</summary>
        private static readonly Dictionary<string, int> Junk = new Dictionary<string, int>
        {
            ["gemma"] = 25, ["pelle-lupo"] = 4, ["zanna"] = 2, ["seta-ragno"] = 5, ["corda"] = 1, ["torcia"] = 1, ["candela"] = 1, ["fibbia"] = 2, ["dado-osso"] = 2, ["campanella"] = 2
        };

        public static bool Open(PhaseOneState s) => s.Hour >= Opens && s.Hour < Closes;

        /// <summary>Quanto costa una cosa da indossare; chi la rivende ne prende la metà.</summary>
        public static int Price(Item i) => i.Rarity != Rarity.Comune ? 60 : Loot.IsBetter(i.Id) ? 30 : 12;

        /// <summary>Fanno il giro delle botteghe, se oggi non l'hanno ancora fatto. Rende com'è andata, una riga per fatto; vuoto se non hanno concluso niente.</summary>
        public static List<string> Visit(PhaseOneState s)
        {
            var told = new List<string>();
            if (s.tradedOn == s.day || !Open(s)) return told;
            s.tradedOn = s.day;
            Sell(s, told);
            Buy(s, told);
            s.notes.AddRange(told);
            return told;
        }

        private static void Sell(PhaseOneState s, List<string> told)
        {
            var (coins, sold) = (0, new List<string>());
            foreach (var j in Junk)
                while (s.Take(j.Key))
                {
                    coins += j.Value;
                    if (!sold.Contains(j.Key)) sold.Add(j.Key);
                }
            if (coins > 0)
            {
                s.KitOf(Cast.Fosco).coins += coins;
                var names = sold.Take(3).Select(id => Items.Find(id).Name.ToLowerInvariant()).ToList();
                told.Add($"Fosco ha venduto {string.Join(", ", names)}{(sold.Count > 3 ? " e altro" : "")}: {Coins(coins)}");
            }
            foreach (var who in Friends(s))
            {
                var kit = s.KitOf(who);
                // Quello che possiede e non indossa non gli serve più.
                var spare = kit.own.ToList();
                foreach (var worn in kit.worn) spare.Remove(worn);
                var got = 0;
                foreach (var id in spare)
                {
                    var i = Items.Find(id);
                    if (i == null || i.Story || i.Rarity != Rarity.Comune) continue;
                    kit.own.Remove(id);
                    got += Price(i) / 2;
                }
                if (got == 0) continue;
                kit.coins += got;
                told.Add($"{Cast.Name(who)} ha venduto la roba che non usava più: {Coins(got)}");
            }
        }

        private static void Buy(PhaseOneState s, List<string> told)
        {
            var kit = s.KitOf(Cast.Fosco);
            var potions = 0;
            while (kit.coins >= PotionPrice && s.Count(Items.Potion) < s.PotionsWanted && s.Give(Items.Potion))
            {
                kit.coins -= PotionPrice;
                potions++;
            }
            if (potions > 0) told.Add(potions == 1 ? "Fosco ha comprato una pozione di cura" : $"Fosco ha comprato {potions} pozioni di cura");
            // Dadi a parte: la merce sul banco non cambia il resto della storia.
            var dice = new SavedDice { state = s.dice.state ^ 0x3C6EF372L ^ s.day };
            foreach (var who in Friends(s))
            {
                kit = s.KitOf(who);
                var body = Wardrobe.BodyOf(s, who);
                for (var n = 0; n < Wares; n++)
                {
                    var i = Items.Find(Loot.Ware(dice));
                    if (Price(i) > kit.coins || kit.own.Contains(i.Id) || !body.CanUse(i)) continue;
                    kit.own.Add(i.Id);
                    Wardrobe.Choose(kit, body);
                    if (kit.worn.Contains(i.Id))
                    {
                        kit.coins -= Price(i);
                        told.Add($"{Cast.Name(who)} ha comprato {i.Name.ToLowerInvariant()}");
                        break;
                    }
                    kit.own.Remove(i.Id);
                    Wardrobe.Choose(kit, body);
                }
            }
        }

        private static IEnumerable<string> Friends(PhaseOneState s) => s.WithNello ? new[] { Cast.Ottavia, Cast.Nello } : new[] { Cast.Ottavia };
        private static string Coins(int n) => n == 1 ? "una moneta" : $"{n} monete";
    }
}
