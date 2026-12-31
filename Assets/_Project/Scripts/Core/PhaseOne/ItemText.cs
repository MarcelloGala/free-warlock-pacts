using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Come si raccontano gli oggetti nella schermata dell'inventario.</summary>
    public static class ItemText
    {
        private static string Plus(int n) => n >= 0 ? "+" + n : n.ToString();
        private static string Capital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string Lower(string s) => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);

        /// <summary>La riga sotto il nome: che cos'è, quanto è raro, cosa serve per usarlo.</summary>
        public static string Kind(Item i)
        {
            var what = !i.Wearable ? i.Spent ? "Si consuma" : "Oggetto"
                : i.Slot == Slot.Arma ? "Arma " + (i.Needs == Training.Guerra ? "da guerra" : "semplice") + (i.TwoHanded ? ", a due mani" : "")
                : i.Slot == Slot.Corpo ? "Armatura " + (i.Needs == Training.Leggere ? "leggera" : i.Needs == Training.Medie ? "media" : "pesante")
                : i.Slot == Slot.Sinistra && i.Needs == Training.Scudi ? "Scudo" : Items.SlotNames[(int)i.Slot];
            return what + (i.Rarity == Rarity.Comune ? "" : " · " + Items.Name(i.Rarity)) + (i.Level > 1 ? " · livello " + i.Level : "") + (i.Set == Items.WeaverSet ? " · set della Tessitrice" : "");
        }

        /// <summary>Di chi è il potere, se non è di tutti.</summary>
        private static string Only(Item i) => i.Class.Length == 0 ? "" : $" (solo {Classes.Find(i.Class).Name.ToLowerInvariant()})";

        /// <summary>Quello che fa, una cosa per riga.</summary>
        public static List<string> Lines(Item i)
        {
            var l = new List<string>();
            if (i.Slot == Slot.Arma)
            {
                l.Add($"{i.DamageText(false)} danni" + (i.DieTwoHands > 0 ? $", {i.DamageText(true)} con due mani" : "") + (i.Far ? ", da lontano" : "") + (i.Agile ? ", conta la destrezza" : "") + (i.Long ? ", arriva a 3 metri" : ""));
                if (i.ToHit != 0 || i.Damage != 0) l.Add(string.Join(", ", new[] { i.ToHit != 0 ? Plus(i.ToHit) + " a colpire" : null, i.Damage != 0 ? Plus(i.Damage) + " ai danni" : null }.Where(x => x != null)));
                if (i.Mastery != Mastery.Nessuna) l.Add($"{Items.Name(i.Mastery)}: {Items.Text(i.Mastery)}");
            }
            if (i.Slot == Slot.Corpo) l.Add($"Difesa {i.Base}" + (i.DexMax >= 9 ? " più la destrezza" : i.DexMax > 0 ? $" più la destrezza, al massimo {i.DexMax}" : ", la destrezza non conta"));
            if (i.Defense != 0) l.Add(Plus(i.Defense) + " alla Difesa");
            if (i.Will != 0) l.Add(Plus(i.Will) + " per resistere alle magie");
            if (i.Blow != 0) l.Add(Plus(i.Blow) + " ai danni da vicino");
            if (i.Initiative != 0) l.Add(Plus(i.Initiative) + " all’iniziativa: difficile coglierlo di sorpresa");
            if (i.Life != 0) l.Add(Plus(i.Life) + " punti vita");
            if (i.Potions != 0) l.Add(Plus(i.Potions) + " pozione di scorta");
            if (i.Stride > 0) l.Add($"+{(i.Stride * 1.5f).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',')} metri di movimento");
            if (i.BoltHit != 0) l.Add(Plus(i.BoltHit) + " a colpire con la Deflagrazione");
            if (i.PerkText.Length > 0) l.Add($"{i.PerkName}{Only(i)}: {i.PerkText}");
            if (i.Use.Length > 0) l.Add(i.Use);
            if (l.Count == 0) l.Add("Per ora cambia solo l’aspetto.");
            return l;
        }

        /// <summary>Cosa succede se non lo sa usare, o null se lo sa usare.</summary>
        public static string Warning(PhaseOneState s, Item i)
        {
            if (!i.Wearable || Wardrobe.BodyOf(s, Cast.Fosco).CanUse(i)) return null;
            var why = "Fosco non sa usare " + Items.Name(i.Needs) + ": ";
            return why + (i.Slot == Slot.Arma ? "-2 a colpire e niente maestria." : i.Slot == Slot.Corpo ? "niente magie e svantaggio con l’arma." : "nessun bonus alla Difesa.");
        }

        /// <summary>Un numero prima e dopo uno scambio.</summary>
        public readonly struct Row
        {
            public readonly string What, Now, Then;
            /// <summary>Quanto cambia, con il segno: "+2 meglio", "uguale".</summary>
            public readonly string Change;
            public readonly int Sign;

            /// <summary>Solo da leggere: il confronto sta in un'altra riga.</summary>
            public Row(string what, string now, string then) => (What, Now, Then, Change, Sign) = (what, now, then, "", 0);

            public Row(string what, string now, string then, float by)
            {
                (What, Now, Then) = (what, now, then);
                Sign = by > 0.04f ? 1 : by < -0.04f ? -1 : 0;
                Change = Sign == 0 ? "uguale" : (by > 0 ? "+" : "") + Number(by) + (by > 0 ? " meglio" : " peggio");
            }
        }

        private static string Number(float n) => Math.Round(n, 1).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',');

        /// <summary>Gli stessi panni con questa cosa addosso; quello che occupava il suo posto si toglie.</summary>
        public static Kit With(Kit kit, Item i)
        {
            var then = new Kit { who = kit.who, worn = new List<string>(kit.worn) };
            then[i.Slot] = i.Id;
            if (i.TwoHanded) then[Slot.Sinistra] = "";
            return then;
        }

        /// <summary>I numeri di due modi di vestirsi, uno accanto all'altro: quelli che contano per quel posto, e tutti quelli che cambiano.</summary>
        public static List<Row> Rows(Kit now, Kit then, Body body, Slot slot)
        {
            Fighter Dressed(Kit k) => Wardrobe.Dress(Bestiary.Fosco(1, 1, 0), k, body);
            Fighter a = Dressed(now), b = Dressed(then);
            var all = new List<Row>();
            void Add(string what, float from, float to, bool always, Func<float, string> say = null)
            {
                say ??= x => Plus((int)x);
                if (always || Math.Abs(to - from) > 0.04f) all.Add(new Row(what, say(from), say(to), to - from));
            }
            float Average(Fighter f) => Math.Max(1, f.damageDice) * (f.damageDie + 1) / 2f + f.damageBonus;
            var weapon = slot == Slot.Arma;
            Add("A colpire", a.toHit, b.toHit, weapon);
            if (weapon || a.DamageText != b.DamageText)
            {
                // Il dado si legge, ma il confronto lo fa la media.
                all.Add(new Row("Danni", a.DamageText, b.DamageText));
                all.Add(new Row("In media", Number(Average(a)), Number(Average(b)), Average(b) - Average(a)));
            }
            Add("Difesa", a.armor, b.armor, slot == Slot.Corpo || slot == Slot.Sinistra, x => ((int)x).ToString());
            Add("Punti vita", now.Worn.Sum(i => i.Life), then.Worn.Sum(i => i.Life), false);
            Add("Passo", now.Worn.Sum(i => i.Stride) * 1.5f, then.Worn.Sum(i => i.Stride) * 1.5f, false, x => $"+{Number(x)} m");
            Add("Deflagrazione", a.boltHit, b.boltHit, false);
            Add("Contro le magie", a.will, b.will, false);
            Add("Iniziativa", a.initiative, b.initiative, false);
            Add("Pozioni", now.Worn.Sum(i => i.Potions), then.Worn.Sum(i => i.Potions), false);
            return all;
        }

        /// <summary>Le parole di una cosa che non stanno già nei numeri: maestria e poteri.</summary>
        public static List<string> Words(Item i)
        {
            var l = new List<string>();
            if (i.Slot == Slot.Arma && i.Mastery != Mastery.Nessuna) l.Add($"{Items.Name(i.Mastery)}: {Lower(Items.Text(i.Mastery))}");
            if (i.PerkText.Length > 0) l.Add($"{i.PerkName}{Only(i)}: {Lower(i.PerkText)}");
            if (l.Count == 0) l.Add(i.Slot == Slot.Arma ? "Nessuna maestria, nessun potere." : "Nessun potere.");
            return l;
        }

        /// <summary>I numeri di chi si sta guardando.</summary>
        public static List<(string What, string Value)> Sheet(Fighter f)
        {
            var l = new List<(string, string)>
            {
                ("Punti vita", f.maxHp.ToString()), ("Difesa", f.armor.ToString()), (Capital(f.weapon), $"{Plus(f.toHit)}, {f.DamageText}"),
                ("Movimento", $"{(f.speed * 1.5f).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',')} m")
            };
            if (f.pacted || f.potions > 0) l.Add(("Pozioni", f.potions.ToString()));
            return l;
        }
    }
}
