using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le cose che si consumano: quanto costano, chi le vuole e quante ne tiene. Le pozioni di cura semplici restano al <see cref="Market"/>.</summary>
    public sealed class Supply
    {
        public string Item;
        public int Price;
        /// <summary>Quante ne tiene chi ha un patto, e quante gli altri; da che livello ci pensano.</summary>
        public int Pacted, Others, Level = 1;
    }

    /// <summary>
    /// La scorta: quella di Fosco sta nell'inventario, quella degli altri tra le loro cose. La comprano da soli con le loro monete, come le pozioni, e
    /// da soli decidono quando usarla (vedi <see cref="Fight"/>).
    /// </summary>
    public static class Supplies
    {
        // Prezzi e scorte sono nostri, da ritoccare giocando.
        public static readonly Supply[] All =
        {
            new Supply { Item = Items.Greater, Price = 60, Pacted = 1, Others = 1, Level = 3 },
            new Supply { Item = Items.Antidote, Price = 12, Pacted = 1, Others = 1, Level = 2 },
            new Supply { Item = Items.Fire, Price = 15, Pacted = 2, Others = 1 },
            new Supply { Item = Items.Oil, Price = 3, Pacted = 1 },
            new Supply { Item = Items.HolyWater, Price = 15, Pacted = 1, Others = 1, Level = 2 },
            new Supply { Item = Items.Caltrops, Price = 6, Pacted = 1 },
            new Supply { Item = Items.Snare, Price = 8, Pacted = 1 },
            new Supply { Item = Items.Satchel, Price = 15, Others = 1 },
            new Supply { Item = Items.WebScroll, Price = 40, Pacted = 1, Level = 2 },
            new Supply { Item = Items.SleepScroll, Price = 45, Pacted = 1, Level = 3 },
            new Supply { Item = Items.ShadowScroll, Price = 45, Pacted = 1, Level = 3 }
        };

        /// <summary>Quante cose diverse da consumare ci sono sul banco in un giorno, e quante ne compra uno al massimo.</summary>
        private const int OnSale = 4, AtOnce = 2;

        public static Supply Find(string item) => Array.Find(All, x => x.Item == item);

        /// <summary>Mette nella scheda quello che si porta dietro.</summary>
        internal static void Pack(Fighter f, IEnumerable<string> things) => f.supplies = things.Where(i => Find(i) != null).ToList();

        /// <summary>Dopo lo scontro, quello che ha usato non c'è più.</summary>
        internal static void Used(PhaseOneState s, string who, Fighter f)
        {
            foreach (var item in f.spent) Market.Lose(s, who, item);
            f.spent.Clear();
        }

        /// <summary>Quanti ne vuole avere.</summary>
        internal static int Wanted(PhaseOneState s, string who, Supply x)
        {
            var level = Bands.With(s, who)?.level ?? s.level;
            return level < x.Level ? 0 : Wardrobe.BodyOf(s, who).Pacted ? x.Pacted : x.Others;
        }

        /// <summary>Quelle in vendita oggi.</summary>
        internal static List<string> OnCounter(SavedDice dice) => All.OrderBy(_ => dice.NextDouble()).Take(OnSale).Select(x => x.Item).ToList();

        /// <summary>Compra quello che gli manca tra le cose sul banco oggi, tenendo da parte i soldi per una pozione. Rende cosa ha preso.</summary>
        internal static List<string> Buy(PhaseOneState s, string who, List<string> goods, List<string> told)
        {
            var kit = s.KitOf(who);
            var spare = Market.Spare(s, who);
            var bought = new List<string>();
            foreach (var x in goods.Select(Find).Where(x => x != null))
            {
                var price = Market.Cost(s, who, x.Price);
                if (bought.Count >= AtOnce || spare.Count(i => i == x.Item) >= Wanted(s, who, x) || kit.coins < price + Market.PotionPrice || !Market.Own(s, who, x.Item)) continue;
                kit.coins -= price;
                bought.Add(x.Item);
            }
            if (bought.Count > 0) told.Add($"{Cast.Name(who)} ha comprato {string.Join(" e ", bought.Select(i => Items.Find(i).Name.ToLowerInvariant()))}");
            return bought;
        }
    }
}
