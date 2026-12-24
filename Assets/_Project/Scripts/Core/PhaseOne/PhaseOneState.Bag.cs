using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>L'inventario di Fosco, quello che ha addosso ognuno, le monete e l'esperienza.</summary>
    public sealed partial class PhaseOneState
    {
        public const int BagSize = 24, MaxStack = 20;
        private const int RowSize = 6;

        /// <summary>Le caselle dell'inventario di Fosco, vuote comprese.</summary>
        public List<Stack> bag = new List<Stack>();
        public List<Kit> kits = new List<Kit>();
        /// <summary>L'esperienza raccolta combattendo. Usa <see cref="Experience"/>: conta anche i livelli presi con le missioni.</summary>
        public int xp;
        /// <summary>L'ordine dei poteri nella barra dello scontro, per nome. Quelli che mancano vanno in fondo.</summary>
        public List<string> bar = new List<string>();

        /// <summary>Quanta esperienza serve per ogni livello (SRD 5.2).</summary>
        private static readonly int[] Steps5 = { 0, 300, 900, 2700, 6500, 14000 };

        // ---------------------------------------------------------------- caselle

        /// <summary>Le caselle, tante quante ce ne stanno adesso.</summary>
        public List<Stack> Bag
        {
            get
            {
                while (bag.Count < BagSize) bag.Add(new Stack());
                if (Bolas.EndlessInventory(this))
                {
                    // Sempre una riga libera in fondo.
                    var last = bag.FindLastIndex(s => !s.Empty);
                    while (bag.Count % RowSize != 0 || bag.Count <= last + RowSize) bag.Add(new Stack());
                }
                return bag;
            }
        }

        public int Count(string item) => bag.Where(s => s.item == item).Sum(s => s.count);

        /// <summary>Mette un oggetto nell'inventario di Fosco. Falso se non c'è posto.</summary>
        public bool Give(string item)
        {
            var it = Items.Find(item);
            if (it == null) return false;
            var at = it.Stacks ? Bag.Find(s => s.item == item && s.count > 0 && s.count < MaxStack) : null;
            at = at ?? Bag.Find(s => s.Empty);
            if (at == null) return false;
            at.count = at.Empty ? 1 : at.count + 1;
            at.item = item;
            return true;
        }

        /// <summary>Toglie un oggetto dall'inventario. Falso se non c'è.</summary>
        public bool Take(string item)
        {
            var at = bag.FindLast(s => s.item == item && s.count > 0);
            if (at == null) return false;
            if (--at.count <= 0) at.item = "";
            return true;
        }

        /// <summary>Sposta una casella in un'altra: si uniscono se sono la stessa cosa, altrimenti si scambiano.</summary>
        public void Swap(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= Bag.Count || to >= Bag.Count) return;
            Stack a = bag[from], b = bag[to];
            if (!a.Empty && a.item == b.item && Items.Find(a.item)?.Stacks == true)
            {
                var moved = Math.Min(a.count, MaxStack - b.count);
                b.count += moved;
                a.count -= moved;
                if (a.count <= 0) a.item = "";
                return;
            }
            (bag[from], bag[to]) = (b, a);
        }

        /// <summary>Butta via tutta la casella.</summary>
        public void Drop(int at)
        {
            if (at >= 0 && at < Bag.Count && Items.Find(bag[at].item)?.Story != true) bag[at] = new Stack();
        }

        /// <summary>
        /// Mette nell'inventario gli oggetti delle storie che Fosco ha in questo momento, e toglie quelli che ha dato via. Chi li ha lo decide la storia,
        /// non le caselle: così vale anche per le partite salvate prima, e se l'inventario era pieno la cosa compare appena c'è posto.
        /// </summary>
        public void PackStory()
        {
            var mine = Bolas.Carried(this).Concat(Relic.Carried(this)).ToList();
            foreach (var i in Items.All.Where(i => i.Story))
                if (!mine.Contains(i.Id)) Take(i.Id);
                else if (Count(i.Id) == 0) Give(i.Id);
        }

        // ---------------------------------------------------------------- vestirsi

        /// <summary>Quello che ha addosso qualcuno del gruppo. Le partite di prima dell'equipaggiamento partono dalla roba di sempre.</summary>
        public Kit KitOf(string who)
        {
            var kit = kits.Find(k => k.who == who);
            if (kit == null)
            {
                kits.Add(kit = new Kit { who = who });
                for (var s = Slot.Arma; s < Slot.Nessuno; s++) kit[s] = "";
                if (who == Cast.Fosco)
                {
                    kit[Slot.Arma] = Items.RustyBlade;
                    kit[Slot.Corpo] = Items.Padded;
                }
                else
                {
                    kit.own.AddRange(who == Cast.Ottavia ? new[] { Items.BentSword, Items.ChainMail, Items.Boots } : new[] { Items.OldMace, Items.ChainShirt, Items.Shield, Items.Boots });
                    Wardrobe.Choose(kit, Wardrobe.BodyOf(this, who));
                }
            }
            if (who == Cast.Fosco && kit.gift != gift) TakeGift(kit);
            return kit;
        }

        /// <summary>Con la competenza nuova arriva anche l'oggetto, già in mano se si può.</summary>
        private void TakeGift(Kit kit)
        {
            kit.gift = gift;
            var item = gift == Gifts.Shields ? Items.Shield : gift == Gifts.Weapons ? Items.Longsword : null;
            if (item == null) return;
            var slot = Items.Find(item).Slot;
            var old = kit[slot];
            var bound = slot == Slot.Sinistra && kit.At(Slot.Arma)?.TwoHanded == true;
            if (bound || old.Length > 0 && !Give(old)) Give(item);
            else kit[slot] = item;
        }

        /// <summary>Perché Fosco non può indossare quello che c'è in una casella, o null se può. Non sapere usare una cosa non lo impedisce.</summary>
        public string WhyNotWear(int at)
        {
            var i = at >= 0 && at < Bag.Count ? Items.Find(bag[at].item) : null;
            if (i == null || !i.Wearable) return "Non si indossa.";
            if (fighting) return "Non durante uno scontro.";
            var kit = KitOf(Cast.Fosco);
            if (i.Slot == Slot.Sinistra && kit.At(Slot.Arma)?.TwoHanded == true) return "Gli serve una mano libera: l’arma che ha ne vuole due.";
            if (i.Slot == Slot.Arma && i.TwoHanded && kit[Slot.Sinistra].Length > 0 && kit[Slot.Arma].Length > 0 && !Bag.Any(s => s.Empty)) return "Non c’è posto per quello che ha in mano.";
            return null;
        }

        /// <summary>Indossa quello che c'è in una casella; quello che aveva prende il suo posto.</summary>
        public bool Wear(int at)
        {
            if (WhyNotWear(at) != null) return false;
            var i = Items.Find(bag[at].item);
            var kit = KitOf(Cast.Fosco);
            var old = kit[i.Slot];
            bag[at] = old.Length > 0 ? new Stack { item = old, count = 1 } : new Stack();
            kit[i.Slot] = i.Id;
            if (i.Slot != Slot.Arma || !i.TwoHanded || kit[Slot.Sinistra].Length == 0) return true;
            Give(kit[Slot.Sinistra]);
            kit[Slot.Sinistra] = "";
            return true;
        }

        /// <summary>Si toglie qualcosa e lo mette nell'inventario (nella casella indicata, se è libera).</summary>
        public bool TakeOff(Slot slot, int to = -1)
        {
            var kit = KitOf(Cast.Fosco);
            var old = kit[slot];
            if (old.Length == 0 || fighting) return false;
            if (to >= 0 && to < Bag.Count && bag[to].Empty) bag[to] = new Stack { item = old, count = 1 };
            else if (!Give(old)) return false;
            kit[slot] = "";
            return true;
        }

        /// <summary>Perché non si può passare a un compagno quello che c'è in una casella, o null se si può.</summary>
        public string WhyNotHand(int at, string who)
        {
            var i = at >= 0 && at < Bag.Count ? Items.Find(bag[at].item) : null;
            if (i == null || !i.Wearable) return "Non saprebbe che farsene.";
            if (fighting) return "Non durante uno scontro.";
            if (i.Slot == Slot.Reliquia) return "Senza patto non risponde.";
            return Wardrobe.BodyOf(this, who).CanUse(i) ? null : $"{Cast.Name(who)} non sa usare {Items.Name(i.Needs)}.";
        }

        /// <summary>Passa un oggetto a un compagno, che decide da sé se usarlo. Da lì in poi è suo. Vero se se lo mette.</summary>
        public bool Hand(int at, string who)
        {
            if (WhyNotHand(at, who) != null) return false;
            var kit = KitOf(who);
            var item = bag[at].item;
            bag[at] = new Stack();
            kit.own.Add(item);
            Wardrobe.Choose(kit, Wardrobe.BodyOf(this, who));
            return kit.worn.Contains(item);
        }

        /// <summary>Le pozioni che porta in uno scontro: quelle di sempre, più quelle trovate.</summary>
        public int PotionsForFight => potions + KitOf(Cast.Fosco).Worn.Sum(i => i.Potions) + Count(Items.Potion);

        // ---------------------------------------------------------------- esperienza

        /// <summary>L'esperienza che si vede: un livello preso con una missione vale almeno la sua soglia.</summary>
        public int Experience => Math.Max(xp, Threshold(level));
        public int NextLevelAt => Threshold(level + 1);
        public float LevelProgress => Math.Min(1f, (Experience - Threshold(level)) / (float)Math.Max(1, NextLevelAt - Threshold(level)));

        private static int Threshold(int level) => Steps5[Math.Max(0, Math.Min(Steps5.Length - 1, level - 1))];

        /// <summary>
        /// Nella Fase 1 i livelli arrivano nel sogno, dopo le missioni: combattere riempie la barra ma si ferma un passo prima,
        /// così il racconto tiene il suo ritmo.
        /// </summary>
        public int Learn(int amount)
        {
            var before = Experience;
            xp = Math.Min(before + amount, Math.Max(before, NextLevelAt - 1));
            return xp - before;
        }

        // ---------------------------------------------------------------- barra dei poteri

        /// <summary>I nomi dati, nell'ordine scelto dal giocatore.</summary>
        public List<string> InOrder(IEnumerable<string> acts) =>
            acts.Select((a, i) => (a, i, at: bar.IndexOf(a))).OrderBy(x => x.at < 0 ? 1 : 0).ThenBy(x => x.at < 0 ? x.i : x.at).Select(x => x.a).ToList();

        /// <summary>Scambia di posto due poteri nella barra.</summary>
        public void SwapPowers(IEnumerable<string> acts, string one, string two)
        {
            var all = InOrder(acts);
            int a = all.IndexOf(one), b = all.IndexOf(two);
            if (a < 0 || b < 0) return;
            (all[a], all[b]) = (all[b], all[a]);
            bar = all;
        }
    }
}
