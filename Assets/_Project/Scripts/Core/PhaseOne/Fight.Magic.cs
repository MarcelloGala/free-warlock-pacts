using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>I poteri degli oggetti magici, un livello dopo l'altro (vedi Items.Magic).</summary>
    public sealed partial class Fight
    {
        private const float SixMeters = 4f, Hurry = 3f;
        private const int MendedMore = 3, Regrown = 2;

        private static bool Halved(Fighter f) => f.hp * 2 < f.maxHp;

        /// <summary>Prima che cominci.</summary>
        private static void Enchant(Fighter f)
        {
            if (f.Has(Items.Spare)) f.charges++;
            f.blurred = f.Has(Items.Blurred);
        }

        /// <summary>All'inizio del suo turno.</summary>
        private void Kindle(Fighter a)
        {
            if (a.perks.Count == 0) return;
            a.blurred = a.Has(Items.Blurred);
            if (S.round == 1 && a.Has(Items.Haste)) S.moveLeft += SixMeters;
            if (Halved(a) && a.Has(Items.Runaway)) S.moveLeft += Hurry;
            if (!Halved(a) || !a.Has(Items.Regrowth)) return;
            a.hp = Math.Min(a.maxHp, a.hp + Regrown);
            var e = Tell(FightEventKind.Cura, a, a);
            (e.Amount, e.Hp, e.Text) = (Regrown, a.hp, $"{a.name} si rimargina un po’.");
        }

        /// <summary>Quanto è più difficile colpirlo, e chi parte svantaggiato.</summary>
        private void Charm(Fighter a, Fighter b, bool magic, ref int edge, ref float hinder, List<string> why)
        {
            if (!magic && a.missed && a.Has(Items.Stubborn)) { hinder -= 2; why.Add("ci riprova"); }
            if (b.blurred) { edge--; why.Add("sfocato"); }
            if (Halved(b) && b.Has(Items.Cornered)) { hinder += 2; why.Add("spalle al muro"); }
            if (b.Has(Items.Hermit) && Lonely(b)) { hinder += 1; why.Add("sta bene da solo"); }
            if (Living.Any(f => f != b && f.mine == b.mine && f.Has(Items.Escort) && f.At.To(b.At) < Beside + 0.5f)) { hinder += 1; why.Add("ha la scorta"); }
        }

        /// <summary>I danni in più dell'arma. Si chiama solo se il colpo è andato a segno.</summary>
        private int Sharper(Fighter a, Fighter b)
        {
            if (a.perks.Count == 0) return 0;
            var more = (a.Has(Items.Flame) ? Dice.Die(6) : 0) + (Halved(b) && a.Has(Items.Finisher) ? Dice.Die(6) : 0) + ((b.stuck || b.slowed || b.prone) && a.Has(Items.Hunter) ? 2 : 0);
            if (!a.opened && a.Has(Items.Opener)) more += Dice.Die(6);
            a.opened = true;
            if (!a.Has(Items.Keen) || Dice.Die(6) < 6) return more;
            Mark(b, "In pieno");
            return more + Roll(a);
        }

        private static int Brighter(Fighter a) => a.Has(Items.Storm) ? 2 : a.Has(Items.Spark) ? 1 : 0;

        /// <summary>Dopo un colpo d'arma a segno.</summary>
        private void AfterMagic(Fighter a, Fighter b)
        {
            Drain(a, b);
            if (!a.archer && b.Alive && b.Has(Items.Thorny) && a.Alive && !S.over)
            {
                Mark(b, "Aculei");
                Hurt(a, Dice.Die(4));
            }
        }

        /// <summary>Dopo una Deflagrazione a segno.</summary>
        private void AfterBolt(Fighter a, Fighter b)
        {
            if (S.over || !a.Alive) return;
            Drain(a, b);
            if (!b.Alive || b.sapped || !a.Has(Items.Jinx)) return;
            b.sapped = true;
            Mark(b, "Malaugurio");
        }

        private void Drain(Fighter a, Fighter b)
        {
            if (!b.Alive && a.hp < a.maxHp && a.Has(Items.Leech)) Heal(a, Dice.Die(8), n => $"L’anello si scalda: {a.name} recupera {n}.");
        }

        /// <summary>I danni che prende davvero: l'amuleto, una volta, non lo lascia cadere.</summary>
        private int Endure(Fighter b, int amount)
        {
            b.blurred = false;
            if (amount < b.hp || b.endured || !b.Has(Items.Second)) return amount;
            b.endured = true;
            Mark(b, "Non ancora");
            return b.hp - 1;
        }
    }
}
