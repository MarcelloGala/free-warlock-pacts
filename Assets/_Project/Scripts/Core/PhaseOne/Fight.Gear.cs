using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Quello che l'equipaggiamento cambia nello scontro: maestrie delle armi, poteri degli oggetti, set della patrona.</summary>
    public sealed partial class Fight
    {
        /// <summary>Tre metri, in passi.</summary>
        private const float ThreeMeters = 2f;
        private const int LooseDefense = 2, TautDamage = 2, EchoDamage = 2;

        private static Mastery MasteryOf(Fighter a) => Enum.TryParse(a.mastery, out Mastery m) ? m : Mastery.Nessuna;

        /// <summary>La Difesa di adesso: può cambiare secondo chi tiene il filo.</summary>
        private static int DefenseOf(Fighter b) => b.armor + (b.loose && b.Has(Items.LooseThread) ? LooseDefense : 0) + (b.faith > 0 ? 2 : 0) + (b.DidNow(Act.Scudo) ? ShieldSpell : 0);

        private int Roll(Fighter a)
        {
            if (a.unarmed > 0) return Dice.Die(4);
            var sum = 0;
            for (var i = 0; i < Math.Max(1, a.damageDice); i++)
            {
                var n = Dice.Die(a.damageDie);
                // Con lo stile delle armi a due mani gli 1 e i 2 valgono 3.
                sum += a.style == Classes.TwoHanded && n < 3 ? 3 : n;
            }
            return sum;
        }

        /// <summary>I danni in più dell'arma, contro questo bersaglio.</summary>
        private int Edge(Fighter a, Fighter b) =>
            (a.Has(Items.LiveTrap) && b.stuck ? Dice.Die(6) : 0) + (a.Has(Items.Despair) && a.hp * 2 < a.maxHp ? 2 : 0) + (a.Has(Items.Undead) && b.bones ? Dice.Die(6) : 0) + Sharper(a, b);

        /// <summary>I danni in più della Deflagrazione, secondo quello che ha addosso.</summary>
        private static int BoltEdge(Fighter a)
        {
            var more = (a.Has(Items.TautThread) && !a.loose ? TautDamage : 0) + (a.echo ? EchoDamage : 0) + Brighter(a);
            a.echo = false;
            return more;
        }

        /// <summary>Un attacco consuma i vantaggi e gli svantaggi che valevano per uno solo.</summary>
        private static void Spend(Fighter a, Fighter b)
        {
            a.sapped = b.lit = false;
            a.now.Remove(nameof(Act.MiraFerma));
            if (b.vexedBy == a.id) b.vexedBy = "";
        }

        /// <summary>Dopo un colpo d'arma a segno. Il bersaglio può essere già a terra.</summary>
        private void AfterHit(Fighter a, Fighter b, bool second)
        {
            if (S.over || !a.Alive) return;
            FollowUp(a, b, second);
            if (S.over || !a.Alive) return;
            if (a.Has(Items.Echo)) a.echo = true;
            AfterMagic(a, b);
            if (S.over || !a.Alive) return;
            if (!b.Alive && a.Has(Items.Thirst) && a == Current)
            {
                S.moveLeft += ThreeMeters;
                Mark(a, "Sete");
            }
            switch (MasteryOf(a))
            {
                case Mastery.Rapida:
                    if (!second && a == Current) a.nimble = true;
                    break;
                case Mastery.Fendente:
                    if (!second) Cleave(a, b);
                    break;
                case Mastery.Spingere:
                    // Fin sul bordo, non di sotto: per quello c'è la Spinta.
                    if (!b.Alive || b.stuck || b.weight > 2) break;
                    var (at, falls) = SlideEnd(b, a.At, -1, ThreeMeters);
                    if (falls || at.To(b.At) < 0.1f) break;
                    var e = Tell(FightEventKind.Trascina, a, b);
                    e.Text = $"{b.name} arretra.";
                    Shove(b, at, false, e);
                    break;
                case Mastery.Fiaccare:
                    if (!b.Alive || b.sapped) break;
                    b.sapped = true;
                    Mark(b, "Fiaccato");
                    break;
                case Mastery.Rallentare:
                    if (!b.Alive || b.slowed) break;
                    b.slowed = true;
                    Mark(b, "Rallentato");
                    break;
                case Mastery.Atterrare:
                    if (!b.Alive || b.prone || Dice.NextDouble() >= 0.6 - b.weight * 0.1 - b.will * 0.05) break;
                    b.prone = true;
                    Mark(b, "A terra");
                    break;
                case Mastery.Incalzare:
                    if (b.Alive) b.vexedBy = a.id;
                    break;
            }
        }

        /// <summary>Il Fendente prosegue su un secondo nemico accanto al primo.</summary>
        private void Cleave(Fighter a, Fighter b)
        {
            var c = FoesOf(a).Where(f => f != b && a.At.To(f.At) <= a.Arm + 0.05f && b.At.To(f.At) <= Reach && !(a.mine && Spared(f))).OrderBy(f => f.hp).FirstOrDefault();
            if (c == null) return;
            var hit = Lands(a, c, Act.Lama, out _);
            var damage = Roll(a);
            if (hit) damage = Soften(a, c, damage);
            var e = Tell(FightEventKind.Colpo, a, c);
            e.Hit = hit;
            e.Text = hit ? $"Il colpo prosegue su {c.name}: {damage} danni." : $"Il colpo prosegue, ma {c.name} si scansa.";
            if (hit) Hurt(c, damage);
        }

        /// <summary>Il secondo colpo delle armi rapide, con l'azione bonus.</summary>
        private void Again(Fighter a, Fighter b)
        {
            a.nimble = false;
            Strike(a, b, "", true);
        }

        /// <summary>All'inizio del suo turno: si rialza, e sconta i passi persi.</summary>
        private void StandUp(Fighter a)
        {
            a.nimble = false;
            if (a.prone)
            {
                a.prone = false;
                S.moveLeft /= 2;
                Mark(a, "Si rialza");
            }
            if (!a.slowed) return;
            a.slowed = false;
            S.moveLeft = Math.Max(0, S.moveLeft - ThreeMeters);
        }

        /// <summary>La tela della patrona, per chi porta abbastanza del suo set.</summary>
        private Fighter Weaver(Fighter caught, int pieces) => S.fighters.Find(f => f.Alive && f.mine != caught.mine && f.setPieces >= pieces);

        private void Recharge(Fighter caught)
        {
            var w = Weaver(caught, Items.WeaverBonus[2].Pieces);
            if (w == null || w.rewoven) return;
            w.rewoven = true;
            w.charges++;
            Mark(w, "+1 carica");
        }

        /// <summary>Il mantello della tela: una volta a scontro la fossa lo restituisce.</summary>
        private bool Floats(Fighter b, Spot edge)
        {
            if (!b.Has(Items.Feather) && (!b.Has(Items.SoftFall) || b.floated)) return false;
            b.floated = true;
            b.MoveTo(Free(edge) ? edge : NextTo(edge));
            var e = Tell(FightEventKind.Balza, b);
            e.Path = new System.Collections.Generic.List<Spot> { b.At };
            e.Text = $"{(b.Has(Items.Feather) ? "L’anello lo tiene su" : "Il mantello si apre")}, e {b.name} risale dalla fossa.";
            return true;
        }
    }
}
