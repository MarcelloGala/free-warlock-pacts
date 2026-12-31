using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una casella dell'inventario. Vuota se <see cref="item"/> è vuoto.</summary>
    [Serializable]
    public sealed class Stack
    {
        public string item = "";
        public int count;

        public bool Empty => string.IsNullOrEmpty(item) || count <= 0;
    }

    /// <summary>Quello che ha addosso e che possiede uno del gruppo.</summary>
    [Serializable]
    public sealed class Kit
    {
        public string who = "";
        /// <summary>Un posto per ogni <see cref="Slot"/>, vuoto se non c'è niente.</summary>
        public List<string> worn = new List<string>();
        /// <summary>Tutto quello che è suo, indossato o no. Fosco usa l'inventario.</summary>
        public List<string> own = new List<string>();
        /// <summary>Le monete sono di chi le ha: la patrona non le spende.</summary>
        public int coins;
        /// <summary>Le pozioni che si porta dietro. Quelle di Fosco stanno nell'inventario.</summary>
        public int potions;
        /// <summary>Il dono del livello 4 già diventato oggetto.</summary>
        public string gift = "";
        /// <summary>Quello che ha già usato oggi delle azioni della sua classe (vedi <see cref="Classes"/>).</summary>
        public List<Usage> spent = new List<Usage>();
        /// <summary>L'ultima volta che è andato a comprare.</summary>
        public Counter counter = new Counter();

        public string this[Slot s]
        {
            get => (int)s < worn.Count ? worn[(int)s] : "";
            set
            {
                while (worn.Count <= (int)s) worn.Add("");
                worn[(int)s] = value ?? "";
            }
        }

        public Item At(Slot s) => Items.Find(this[s]);
        public IEnumerable<Item> Worn => worn.Select(Items.Find).Where(i => i != null);
    }

    /// <summary>Di cosa è capace un corpo prima di vestirsi.</summary>
    public sealed class Body
    {
        public int Might, Aim, Dex, Life, Initiative;
        /// <summary>Senza armatura si difende con questo in più: la costituzione del barbaro.</summary>
        public int Bare;
        public Training[] Knows = Array.Empty<Training>();
        /// <summary>I pezzi del set della sua patrona li sa usare da subito.</summary>
        public string Set = "";
        public bool Pacted;
        /// <summary>La sua classe, per i pezzi che funzionano solo con quella.</summary>
        public string Class = "";

        /// <summary>Se il potere di questa cosa risponde anche a lui.</summary>
        public bool Awakens(Item i) => i.Class.Length == 0 || i.Class == Class;

        /// <summary>Se gli si può dare in mano. Le reliquie della patrona no: senza patto non rispondono.</summary>
        public bool Accepts(Item i) => CanUse(i) && (i.Slot != Slot.Reliquia || i.Class.Length > 0 && i.Class == Class);

        public bool CanUse(Item i) => (!i.Pact || Pacted) && (i.Needs == Training.Nessuna || Knows.Contains(i.Needs) || Set.Length > 0 && i.Set == Set);
    }

    /// <summary>Le regole di chi si veste di cosa: Difesa, colpo e danni secondo D&amp;D, e come scelgono i compagni.</summary>
    public static class Wardrobe
    {
        private const int Proficiency = 2;
        /// <summary>Un metro in più: le armi con il manico lungo.</summary>
        private const float Longer = 0.65f;
        public const int Slots = (int)Slot.Nessuno;

        public static Body BodyOf(PhaseOneState s, string who)
        {
            var body = Shape(s, who);
            if (body.Class.Length == 0) body.Class = Classes.Of(Partings.Holder(s, who));
            return body;
        }

        private static Body Shape(PhaseOneState s, string who)
        {
            if (Guild.Find(Partings.Holder(s, who)) is { } hired) return hired.Body;
            if (who == Cast.Ottavia)
                return new Body { Might = 3, Aim = 1, Dex = 1, Initiative = 1, Knows = new[] { Training.Semplici, Training.Guerra, Training.Leggere, Training.Medie, Training.Pesanti, Training.Scudi } };
            if (who == Cast.Nello)
                return new Body { Might = 2, Knows = new[] { Training.Semplici, Training.Leggere, Training.Medie, Training.Scudi } };
            if (Bands.BodyOf(who) is { } other) return other;
            var knows = new List<Training> { Training.Semplici, Training.Leggere };
            if (s.gift == Gifts.Shields) knows.Add(Training.Scudi);
            if (s.gift == Gifts.Weapons) knows.Add(Training.Guerra);
            var quick = s.gift == Gifts.Dexterity ? 1 : 0;
            return new Body { Might = 1, Aim = 2 + quick, Dex = 2 + quick, Initiative = 2 + quick, Knows = knows.ToArray(), Set = Items.WeaverSet, Pacted = true };
        }

        /// <summary>Mette sulla scheda quello che ha addosso.</summary>
        public static Fighter Dress(Fighter f, Kit kit, Body body)
        {
            var weapon = kit.At(Slot.Arma);
            var left = kit.At(Slot.Sinistra);
            var suit = kit.At(Slot.Corpo);
            f.armor = Defense(kit, body);
            f.initiative = body.Initiative + kit.Worn.Sum(i => i.Initiative);
            f.will += kit.Worn.Sum(i => i.Will);
            f.longer = weapon?.Long == true ? Longer : 0;
            f.gadgets = kit.Worn.Where(i => i.Does != null && body.CanUse(i)).Select(i => i.Id).ToList();
            if (kit.own.Count > 0) Supplies.Pack(f, kit.own);
            f.damageDice = weapon?.Dice ?? 1;
            f.damageDie = weapon == null ? 1 : weapon.DieTwoHands > 0 && left == null ? weapon.DieTwoHands : weapon.Die;
            var skilled = weapon == null || body.CanUse(weapon);
            f.toHit = ToHit(weapon, body);
            f.damageBonus = Strength(weapon, body) + (weapon?.Damage ?? 0) + (weapon?.Far == true ? 0 : kit.Worn.Sum(i => i.Blow));
            f.weapon = weapon?.The ?? "i pugni";
            f.archer = weapon?.Far == true;
            f.mastery = skilled && weapon != null && weapon.Mastery != Mastery.Nessuna ? weapon.Mastery.ToString() : "";
            f.clumsy = suit != null && !body.CanUse(suit);
            f.speed += kit.Worn.Sum(i => i.Stride);
            f.maxHp += kit.Worn.Sum(i => i.Life);
            f.hp += kit.Worn.Sum(i => i.Life);
            f.boltHit = kit.Worn.Sum(i => i.BoltHit);
            f.perks = kit.Worn.Where(body.Awakens).SelectMany(i => i.Perk.Split(' ')).Where(p => p.Length > 0).ToList();
            f.magic = kit.Worn.Where(i => body.CanUse(i) && body.Awakens(i)).Sum(Items.PowersOf);
            f.setPieces = body.Set.Length > 0 ? kit.Worn.Count(i => i.Set == body.Set) : 0;
            if (f.setPieces >= Items.WeaverBonus[0].Pieces) f.boltHit++;
            return f;
        }

        private static int Strength(Item weapon, Body body) => weapon == null ? body.Might : weapon.Far ? body.Aim : weapon.Agile ? Math.Max(body.Might, body.Aim) : body.Might;

        public static int ToHit(Item weapon, Body body) => Strength(weapon, body) + (weapon == null || body.CanUse(weapon) ? Proficiency : 0) + (weapon?.ToHit ?? 0);

        public static int Defense(Kit kit, Body body)
        {
            var suit = kit.At(Slot.Corpo);
            var d = suit == null ? 10 + body.Dex + body.Bare : suit.Base + Math.Min(body.Dex, suit.DexMax);
            // Uno scudo che non si sa portare è solo un vassoio.
            return d + kit.Worn.Where(i => i.Slot != Slot.Sinistra || body.CanUse(i)).Sum(i => i.Defense);
        }

        // ---------------------------------------------------------------- i compagni scelgono da soli

        /// <summary>Quanto vale per lui: danni medi e precisione, Difesa, vita. Quello che non sa usare non lo guarda nemmeno.</summary>
        private static double Worth(Item weapon, Item left, Body body)
        {
            double w = 0;
            if (weapon != null)
            {
                var die = weapon.DieTwoHands > 0 && left == null ? weapon.DieTwoHands : weapon.Die;
                w = weapon.Dice * (die + 1) / 2.0 + Strength(weapon, body) + weapon.Damage + ToHit(weapon, body) * 0.4 + (weapon.Mastery != Mastery.Nessuna ? 0.6 : 0) + (weapon.Long ? 0.3 : 0) + Extra(weapon, body);
            }
            return w + (left == null ? 0 : left.Defense * 1.1 + Extra(left, body));
        }

        private static double Extra(Item i, Body body) => i.Rarity == Rarity.Comune || !body.Awakens(i) ? 0 : 0.2 + Items.PowersOf(i) * 0.8;

        private static double Worth(Item i, Body body) =>
            (i.Slot == Slot.Corpo ? (i.Base + Math.Min(body.Dex, i.DexMax)) * 1.1 : 0) + i.Defense * 1.1 + i.Life * 0.3 + i.Stride * 0.5 + i.Blow * 0.8 + i.Will * 0.5 + i.Potions * 0.4 + Extra(i, body) + 0.01;

        /// <summary>Di quanto starebbe meglio con questo addosso, al posto di quello che ha. Zero o meno se non gli serve, o se non lo sa usare.</summary>
        public static double Gain(Kit kit, Item i, Body body)
        {
            if (i == null || !i.Wearable || !body.Accepts(i)) return 0;
            Item weapon = kit.At(Slot.Arma), left = kit.At(Slot.Sinistra);
            if (i.Slot == Slot.Arma) return Worth(i, i.TwoHanded ? null : left, body) - Worth(weapon, left, body);
            if (i.Slot == Slot.Sinistra) return weapon != null && weapon.TwoHanded ? 0 : Worth(weapon, i, body) - Worth(weapon, left, body);
            var old = kit.At(i.Slot);
            return Worth(i, body) - (old == null ? i.Slot == Slot.Corpo && body.Bare > 0 ? (10 + body.Dex + body.Bare) * 1.1 : 0 : Worth(old, body));
        }

        /// <summary>Si veste con il meglio di quello che possiede. Le reliquie della patrona non le tocca: senza patto non rispondono.</summary>
        public static void Choose(Kit kit, Body body)
        {
            var mine = kit.own.Select(Items.Find).Where(i => i != null && i.Wearable && body.Accepts(i) && (i.Slot != Slot.Corpo || body.Bare == 0 || i.Base + Math.Min(body.Dex, i.DexMax) + i.Defense > 10 + body.Dex + body.Bare)).ToList();
            var pairs = from w in mine.Where(i => i.Slot == Slot.Arma).DefaultIfEmpty()
                from l in mine.Where(i => i.Slot == Slot.Sinistra).Append(null)
                where l == null || w == null || !w.TwoHanded
                orderby Worth(w, l, body) descending
                select (w, l);
            var (weapon, left) = pairs.First();
            kit[Slot.Arma] = weapon?.Id;
            kit[Slot.Sinistra] = left?.Id;
            for (var s = Slot.Testa; s < Slot.Nessuno; s++)
                kit[s] = mine.Where(i => i.Slot == s).OrderByDescending(i => Worth(i, body)).FirstOrDefault()?.Id;
        }
    }
}
