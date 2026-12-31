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

        /// <summary>La riga sotto il nome: che cos'è, quanto è raro, cosa serve per usarlo.</summary>
        public static string Kind(Item i)
        {
            var what = !i.Wearable ? i.Spent ? "Si consuma" : "Oggetto"
                : i.Slot == Slot.Arma ? "Arma " + (i.Needs == Training.Guerra ? "da guerra" : "semplice") + (i.TwoHanded ? ", a due mani" : "")
                : i.Slot == Slot.Corpo ? "Armatura " + (i.Needs == Training.Leggere ? "leggera" : i.Needs == Training.Medie ? "media" : "pesante")
                : i.Slot == Slot.Sinistra && i.Needs == Training.Scudi ? "Scudo" : Items.SlotNames[(int)i.Slot];
            return what + (i.Rarity == Rarity.Comune ? "" : " · " + Items.Name(i.Rarity)) + (i.Level > 1 ? " · livello " + i.Level : "") + (i.Set == Items.WeaverSet ? " · set della Tessitrice" : "");
        }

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
            if (i.PerkText.Length > 0) l.Add($"{i.PerkName}: {i.PerkText}");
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

        /// <summary>Cosa cambia per Fosco a metterselo al posto di quello che ha, con il segno di ogni differenza.</summary>
        public static List<(string Text, int Sign)> Compare(PhaseOneState s, Item i)
        {
            var all = new List<(string, int)>();
            if (!i.Wearable) return all;
            var now = s.KitOf(Cast.Fosco);
            var then = new Kit { who = now.who, worn = new List<string>(now.worn) };
            then[i.Slot] = i.Id;
            if (i.TwoHanded) then[Slot.Sinistra] = "";
            var body = Wardrobe.BodyOf(s, Cast.Fosco);
            Fighter Dressed(Kit k) => Wardrobe.Dress(Bestiary.Fosco(s.MaxHp, s.MaxHp, 0), k, body);
            Fighter a = Dressed(now), b = Dressed(then);
            void Add(string what, float from, float to)
            {
                var d = (float)Math.Round(to - from, 1);
                if (d != 0) all.Add(((d > 0 ? "+" : "") + d.ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + " " + what, d > 0 ? 1 : -1));
            }
            float Average(Fighter f) => Math.Max(1, f.damageDice) * (f.damageDie + 1) / 2f + f.damageBonus;
            Add("Difesa", a.armor, b.armor);
            Add("a colpire", a.toHit, b.toHit);
            Add("danni medi", Average(a), Average(b));
            Add("vita", a.maxHp, b.maxHp);
            Add("metri di passo", a.speed * 1.5f, b.speed * 1.5f);
            Add("Deflagrazione", a.boltHit, b.boltHit);
            return all;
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
