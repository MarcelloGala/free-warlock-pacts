using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che resta dopo uno scontro vinto, da mostrare al giocatore.</summary>
    public sealed class Spoils
    {
        /// <summary>Presi, e lasciati a terra perché l'inventario è pieno.</summary>
        public readonly List<string> Items = new List<string>(), Left = new List<string>();
        /// <summary>Quante monete a testa, Fosco per primo.</summary>
        public readonly List<(string Who, int Coins)> Coins = new List<(string, int)>();
        /// <summary>L'esperienza che valeva lo scontro per ognuno, e quanta ne è entrata davvero prima del prossimo livello.</summary>
        public int Xp, Gained;
        public int Power;
    }

    /// <summary>Le ricompense casuali: monete da chi ha tasche, trofei dalle bestie, qualche arma, e raramente qualcosa di più.</summary>
    public static class Loot
    {
        private static readonly string[] Members = { Cast.Fosco, Cast.Ottavia, Cast.Nello };

        private static readonly string[] Pockets = { Items.Potion, "razione", "corda", "torcia", "candela", "chiave", "lettera", "fibbia", "dado-osso", "campanella", "gemma" };
        private static readonly string[] Handy = Supplies.All.Select(x => x.Item).ToArray();
        private static readonly string[] Trophies = { "pelle-lupo", "zanna" };
        private static readonly string[] Common =
        {
            "pugnale", "randello", "accetta", "martello-leggero", "mazza", "bastone", "falcetto", "lancia", "giavellotto", "fionda", "arco-corto", "spada-corta", "scimitarra", "dardo", "cerbottana", "frusta", "cuoio", "pelle",
            Items.Shield, "elmo", "cuoio-borchiato", "zaino", "mantello", "bracciali", "guanti", Items.Boots
        };
        private static readonly string[] Better =
        {
            "balestra-leggera", "stocco", Items.Longsword, "ascia", "martello", "piccone", "mazzafrusto", "stella", "tridente", "spadone", "ascia-bipenne", "alabarda", "arco-lungo", "randello-pesante", "falcione-asta", "picca", "lancia-cavaliere", "maglio",
            "balestra-mano", "balestra-pesante", Items.ChainShirt, "scaglie", "corazza", "anelli", Items.ChainMail
        };
        /// <summary>La roba che un paese ha una volta ogni tanto, e costa di conseguenza.</summary>
        private static readonly string[] Fine = { "pistola", "moschetto", "mezza-armatura", "strisce", "armatura-completa" };
        /// <summary>Se ne trova uno solo di ciascuno. I pezzi leggendari non cadono per caso.</summary>
        private static readonly string[] Rare = Items.All.Where(i => i.Rarity == Rarity.Raro && !i.Earned && !i.Id.EndsWith(Items.PlusOne, StringComparison.Ordinal)).Select(i => i.Id).Append(Items.PlusOne).ToArray();
        private static readonly string[] Sharp = Items.All.Where(i => i.Slot == Slot.Arma && i.Id.EndsWith(Items.PlusOne, StringComparison.Ordinal)).Select(i => i.Id).ToArray();

        /// <summary>Punti esperienza di ogni avversario (SRD 5.2, per grado di sfida). Chi non c'è vale secondo la sua vita.</summary>
        private static readonly Dictionary<string, int> Worth = new Dictionary<string, int>
        {
            ["goblin"] = 50, ["goblin-elmo"] = 50, ["goblin-storto"] = 50, ["lupo"] = 50, ["lupa"] = 50, ["arciere"] = 50, ["balestriere"] = 50, ["balestriera"] = 50,
            ["bandita"] = 25, ["compare"] = 100, ["compare-zitto"] = 100, ["compratore"] = 100, ["compratore-zitto"] = 100, ["sgherro"] = 100, ["sgherro-2"] = 100, ["guardaspalle"] = 100,
            [Cast.Poacher] = 200, ["orsa"] = 200, [Cast.Collector] = 200, ["scheletro"] = 50, [Cast.Gorrok] = 450, [Cast.Ringer] = 450, [Cast.TurnChief] = 450, [Cast.Protector] = 450, ["capo"] = 450, ["guardia"] = 100, ["guardia-2"] = 100, ["guardia-balestriera"] = 100
        };

        public static int XpOf(Fighter f) => Worth.TryGetValue(f.kind, out var v) ? v : f.kind == "bandito" ? f.damageDie >= 8 ? 100 : 25 : Math.Max(10, f.maxHp * 3 / 5 * 5);

        private static bool Boss(Fighter f) => !f.beast && (f.extraBlows > 0 && f.weight > 1 || f.yields > 0);

        /// <summary>
        /// Calcola e consegna le ricompense dello scontro appena vinto, a chi l'ha combattuto. Monete e cianfrusaglie si dividono; il resto Fosco lo mette
        /// nell'inventario, mentre negli altri gruppi va a chi sta meglio con quello addosso.
        /// </summary>
        public static Spoils Collect(PhaseOneState s, FightState fight)
        {
            // Dadi a parte, ricavati da quelli della partita: il bottino non cambia il resto della storia.
            var dice = new SavedDice { state = s.dice.state ^ 0x5DEECE66DL };
            var spoils = new Spoils();
            var foes = fight.fighters.Where(f => !f.mine).ToList();
            var party = fight.fighters.Where(f => f.mine && (Members.Contains(f.id) || Bands.With(s, f.id) != null)).Select(f => f.id).ToList();
            var ours = party.Any(Members.Contains);

            var purse = foes.Where(f => !f.beast).Sum(f => Boss(f) ? dice.Die(6) + dice.Die(6) + dice.Die(6) + 5 : 1 + dice.Die(6));
            for (var i = 0; i < party.Count; i++)
            {
                var share = purse / party.Count + (i < purse % party.Count ? 1 : 0);
                if (share == 0) continue;
                s.KitOf(party[i]).coins += share;
                spoils.Coins.Add((party[i], share));
            }

            spoils.Xp = foes.Sum(XpOf) / Math.Max(1, party.Count);
            if (ours) spoils.Gained = s.Learn(spoils.Xp);

            var found = new List<string>();
            foreach (var f in foes)
            {
                // Una bestia che se n'è andata viva si tiene la pelliccia.
                if (f.beast && f.Alive) continue;
                if (Boss(f)) found.Add(dice.NextDouble() < 0.3 ? Special(s, dice, found) : Pick(dice, Better));
                else if (dice.NextDouble() < 0.5) found.Add(f.beast ? Pick(dice, Trophies) : One(s, dice, found));
            }
            if (found.Count == 0 && foes.Any(f => !f.beast)) found.Add(One(s, dice, found));
            else if (found.Count == 0 && foes.Any(f => !f.Alive)) found.Add(Pick(dice, Trophies));
            var turn = 0;
            foreach (var item in found)
            {
                var kept = Market.IsJunk(item) ? Market.Own(s, party[turn++ % party.Count], item)
                    : ours ? s.Give(item)
                    : item == Items.Potion ? Market.Pocket(s, party.OrderBy(who => Market.Potions(s, who)).First())
                    : Market.Own(s, Fittest(s, party, Items.Find(item)), item);
                (kept ? spoils.Items : spoils.Left).Add(item);
            }
            return spoils;
        }

        /// <summary>A chi serve di più; se non serve a nessuno, a chi guida.</summary>
        private static string Fittest(PhaseOneState s, List<string> party, Item i) => party.OrderByDescending(who => Wardrobe.Gain(s.KitOf(who), i, Wardrobe.BodyOf(s, who))).First();

        /// <summary>Una cosa da indossare, come se ne trovano al mercato.</summary>
        internal static string Ware(SavedDice dice) => dice.NextDouble() is var r && r < 0.6 ? Pick(dice, Common) : r < 0.95 ? Pick(dice, Better) : Pick(dice, Fine);
        internal static bool IsBetter(string item) => Better.Contains(item);
        internal static bool IsFine(string item) => Fine.Contains(item);

        private static string One(PhaseOneState s, SavedDice dice, List<string> found)
        {
            var r = dice.NextDouble();
            return s.level >= 3 && r < 0.04 ? Special(s, dice, found) : r < 0.16 ? Pick(dice, Better) : r < 0.5 ? Pick(dice, Common) : r < 0.6 ? Pick(dice, Handy) : Pick(dice, Pockets);
        }

        private static string Special(PhaseOneState s, SavedDice dice, List<string> found)
        {
            bool Free(string i) => !found.Contains(i) && !s.found.Contains(i) && s.Count(i) == 0 && !s.kits.Concat(s.pacted.SelectMany(p => p.band.kits)).Any(k => k.worn.Contains(i) || k.own.Contains(i));
            var free = Rare.Where(Free).ToArray();
            var one = Pick(dice, free.Length > 0 ? free : Better);
            // Le armi +1 contano tutte insieme come una cosa sola, se no non si troverebbe altro.
            if (one == Items.PlusOne)
            {
                var sharp = Sharp.Where(Free).ToArray();
                one = Pick(dice, sharp.Length > 0 ? sharp : Better);
            }
            if (Items.Find(one).Rarity == Rarity.Raro) s.found.Add(one);
            return one;
        }

        private static string Pick(SavedDice dice, string[] from) => from[dice.Range(0, from.Length)];
    }
}
