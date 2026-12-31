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
        /// <summary>Le cose magiche che si trovano per caso, una sola di ciascuna. I pezzi leggendari no, e i premi delle missioni nemmeno.</summary>
        private static readonly Item[] Magic = Items.All.Where(i => i.Wearable && i.Rarity != Rarity.Comune && i.Rarity != Rarity.Leggendario && !i.Earned).ToArray();
        private static readonly HashSet<string> Forged = new HashSet<string>(Magic.Where(i => i.Id.EndsWith(Items.PlusOne, StringComparison.Ordinal) || i.Id.EndsWith(Items.PlusTwo, StringComparison.Ordinal)).Select(i => i.Id));
        /// <summary>Quanto spesso chi comanda ha addosso qualcosa di magico, e quanto spesso ce l'ha uno qualunque.</summary>
        private const double BossMagic = 0.4, AnyMagic = 0.05;
        /// <summary>Quante voci valgono tutte le armi +1 e simili, in mezzo a quelle con un nome.</summary>
        private const int ForgedShare = 4;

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
            var level = ours || party.Count == 0 ? s.level : Bands.With(s, party[0])?.level ?? s.level;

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
                if (Boss(f)) found.Add(dice.NextDouble() < BossMagic ? Special(s, dice, found, level, party) : Pick(dice, Better));
                else if (dice.NextDouble() < 0.5) found.Add(f.beast ? Pick(dice, Trophies) : One(s, dice, found, level, party));
            }
            if (found.Count == 0 && foes.Any(f => !f.beast)) found.Add(One(s, dice, found, level, party));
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
        private static string Ware(SavedDice dice, int level) => dice.NextDouble() is var r && r < 0.6 ? Pick(dice, Common) : r < 0.95 || level < 3 ? Pick(dice, Better) : Pick(dice, Fine);

        /// <summary>Quanto spesso in bottega, in un giorno, c'è anche una cosa magica.</summary>
        private const double MagicOnSale = 0.25;

        /// <summary>
        /// La merce sul banco per uno: cose adatte al suo livello, e ogni tanto l'ultima è magica. Finché nessuno la compra non è di nessuno, e può
        /// tornare un altro giorno.
        /// </summary>
        internal static List<string> Stall(PhaseOneState s, string who, SavedDice dice, int wares)
        {
            var level = Bands.With(s, who)?.level ?? s.level;
            var all = Enumerable.Range(0, wares).Select(_ => Ware(dice, level)).ToList();
            if (dice.NextDouble() < MagicOnSale && all.Count > 0 && Enchanted(s, dice, new List<string>(), level, Market.PartyOf(s, who)) is { } one) all[all.Count - 1] = one;
            return all;
        }

        /// <summary>L'hanno comprata: di quelle cose magiche ce n'era una sola.</summary>
        internal static void Sold(PhaseOneState s, Item i)
        {
            if (i.Rarity != Rarity.Comune && !s.found.Contains(i.Id)) s.found.Add(i.Id);
        }
        internal static bool IsBetter(string item) => Better.Contains(item);
        internal static bool IsFine(string item) => Fine.Contains(item);

        private static string One(PhaseOneState s, SavedDice dice, List<string> found, int level, IEnumerable<string> party)
        {
            var r = dice.NextDouble();
            return r < AnyMagic ? Special(s, dice, found, level, party) : r < 0.16 ? Pick(dice, Better) : r < 0.5 ? Pick(dice, Common) : r < 0.6 ? Pick(dice, Handy) : Pick(dice, Pockets);
        }

        /// <summary>
        /// Una cosa magica che non ha ancora nessuno, adatta a chi la trova: di solito proprio del suo livello, a volte di quello prima, mai di uno
        /// dopo. I pezzi di una classe si trovano solo se nel gruppo c'è chi li sa usare. Se non ce n'è, una buona cosa comune.
        /// </summary>
        private static string Special(PhaseOneState s, SavedDice dice, List<string> found, int level, IEnumerable<string> party)
        {
            var one = Enchanted(s, dice, found, level, party);
            if (one == null) return Pick(dice, Better);
            s.found.Add(one);
            return one;
        }

        private static string Enchanted(PhaseOneState s, SavedDice dice, List<string> found, int level, IEnumerable<string> party)
        {
            var trades = party.Select(who => Classes.Of(Partings.Holder(s, who))).ToList();
            var roll = dice.NextDouble();
            for (var l = Math.Max(Math.Min(2, level), level - (roll < 0.65 ? 0 : roll < 0.9 ? 1 : 2)); l > 1; l--)
            {
                var free = Magic.Where(i => i.Level == l && (i.Class.Length == 0 || trades.Contains(i.Class)) && Free(s, i.Id, found)).Select(i => i.Id).ToList();
                var named = free.Where(i => !Forged.Contains(i)).ToArray();
                var forged = free.Where(Forged.Contains).ToArray();
                var share = forged.Length == 0 ? 0 : ForgedShare;
                if (named.Length + share == 0) continue;
                return Pick(dice, dice.Range(0, named.Length + share) < named.Length ? named : forged);
            }
            return null;
        }

        private static bool Free(PhaseOneState s, string i, List<string> found) =>
            !found.Contains(i) && !s.found.Contains(i) && s.Count(i) == 0 && !s.kits.Concat(s.pacted.SelectMany(p => p.band.kits)).Any(k => k.worn.Contains(i) || k.own.Contains(i));

        private static string Pick(SavedDice dice, string[] from) => from[dice.Range(0, from.Length)];
    }
}
