using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Qualcosa lasciato a terra dal gruppo: scatta sotto i nemici che ci passano, una volta ciascuno.</summary>
    [Serializable]
    public sealed class Trap
    {
        public string item = "";
        public float x, d;
        /// <summary>Di chi è: i suoi sanno dove sta, e ci girano attorno.</summary>
        public bool mine;
        public List<string> met = new List<string>();

        public Spot At => new Spot(x, d);
        public float Radius => item == Items.Snare ? Fight.SnareRadius : Fight.CaltropsRadius;
    }

    /// <summary>Le cose che si usano in uno scontro: quelle che si consumano, e quelle magiche che funzionano una volta sola.</summary>
    public sealed partial class Fight
    {
        public const float SnareRadius = 0.6f, CaltropsRadius = 1.1f;
        /// <summary>Fin dove si lancia una boccetta: 9 metri.</summary>
        public const float ThrowRange = 6f;
        private const int OilDamage = 5;

        private static readonly Act[] Handy =
        {
            Act.PozioneMaggiore, Act.Antitossina, Act.Fuoco, Act.Olio, Act.AcquaSanta, Act.Triboli, Act.Dardi, Act.Ariete, Act.Campanaccio, Act.Ruota, Act.CandelaBenedetta
        };

        /// <summary>Si fa con un oggetto, non con un potere.</summary>
        public static bool WithItem(Act act) => Array.IndexOf(Handy, act) >= 0;

        private static bool ItemOnSelf(Act act) => act == Act.PozioneMaggiore || act == Act.Antitossina || act == Act.CandelaBenedetta;
        private static bool ItemBonus(Act act) => ItemOnSelf(act) || act == Act.Olio || act == Act.Campanaccio;
        private static bool ItemResisted(Act act) => act == Act.Fuoco || act == Act.AcquaSanta || act == Act.Campanaccio || act == Act.Ruota;

        private static float RangeOf(Act act) => act == Act.Fuoco || act == Act.Olio || act == Act.AcquaSanta || act == Act.Triboli ? ThrowRange : BoltRange;

        private IEnumerable<Fighter> ItemTargets(Fighter a, Act act) =>
            FoesOf(a).Where(b => (act != Act.AcquaSanta || b.bones) && (act != Act.Campanaccio || b.beast) && a.At.To(b.At) <= RangeOf(act));

        /// <summary>Quello più malconcio del gruppo, se qualcuno è ferito.</summary>
        private Fighter Worst(Fighter a) => Living.Where(f => f.mine == a.mine && f.hp < f.maxHp).OrderBy(f => f.hp / (float)f.maxHp).FirstOrDefault();

        private string WhyNotItem(Fighter a, Act act)
        {
            if (a.Holding(act) == null) return "finita";
            if (act == Act.PozioneMaggiore) return a.hp >= a.maxHp ? "sei sano" : null;
            if (act == Act.Antitossina) return a.poison <= 0 ? "non sei avvelenato" : null;
            if (act == Act.CandelaBenedetta) return Worst(a) == null ? "state tutti bene" : null;
            return act == Act.Triboli || ItemTargets(a, act).Any() ? null : act == Act.AcquaSanta ? "nessun morto vicino" : act == Act.Campanaccio ? "nessuna bestia" : "nessuno vicino";
        }

        /// <summary>Una carica in meno; se non la sa lanciare da solo, o le ha finite, usa la pergamena o la bacchetta.</summary>
        private static void Pay(Fighter a, Act act)
        {
            if (a.charges > 0 && a.spells.Contains(act.ToString()) || a.Holding(act) == null) a.charges--;
            else a.UseUp(act);
        }

        private void UseItem(Fighter a, Fighter b, Act act)
        {
            var item = Items.Find(a.Holding(act));
            a.UseUp(act);
            switch (act)
            {
                case Act.PozioneMaggiore:
                    Heal(a, Dice.Die(4) + Dice.Die(4) + Dice.Die(4) + Dice.Die(4) + 4, n => $"{a.name} beve quella buona: +{n}.");
                    return;
                case Act.Antitossina:
                    a.poison = 0;
                    Announce(a, a, act, true, $"{a.name} manda giù l’antitossina. Il veleno se ne va, il sapore no.");
                    return;
                case Act.CandelaBenedetta:
                    Heal(Worst(a), Dice.Die(8) + 3, n => $"La candela fa più luce: +{n}.");
                    return;
                case Act.Olio:
                    b.oiled = true;
                    Announce(a, b, act, true, $"{b.name} adesso è molto unto.");
                    Mark(b, "Unto");
                    return;
                case Act.Fuoco:
                    var lit = !Resists(b, act);
                    Announce(a, b, act, lit, lit ? $"La boccetta si rompe su {b.name}, e prende fuoco tutto." : $"{b.name} si scansa. Brucia solo il pavimento.");
                    if (!lit) break;
                    b.burning = true;
                    Mark(b, "In fiamme");
                    Hurt(b, Burnt(b));
                    break;
                case Act.AcquaSanta:
                    var hit = !Resists(b, act);
                    var pain = Dice.Die(8) + Dice.Die(8);
                    if (!hit) pain = Math.Max(1, pain / 2);
                    Announce(a, b, act, true, $"L’acqua santa frigge su {b.name}: {pain} danni.");
                    Hurt(b, pain);
                    break;
                case Act.Dardi:
                    Announce(a, b, act, true, "Tre dardi partono da soli. Sanno già dove andare.");
                    for (var i = 0; i < 3 && b != null && !S.over; i++)
                    {
                        Hurt(b, Dice.Die(4) + 1);
                        if (!b.Alive) b = ItemTargets(a, act).OrderBy(f => f.hp).FirstOrDefault();
                    }
                    break;
                case Act.Ariete:
                    var rams = Dice.NextDouble() < OddsFor(a, b, act).Chance;
                    var blow = Dice.Die(10) + Dice.Die(10);
                    Announce(a, b, act, rams, rams ? $"Qualcosa di grosso e invisibile travolge {b.name}: {blow} danni." : $"Qualcosa di grosso e invisibile manca {b.name}.");
                    if (!rams) break;
                    Hurt(b, blow);
                    if (!b.Alive || S.over || b.stuck || b.weight > 2) break;
                    var (at, falls) = PushEnd(a, b);
                    if (!falls && at.To(b.At) < 0.1f) break;
                    var e = Tell(FightEventKind.Trascina, a, b);
                    e.Text = falls ? $"{b.name} precipita giù!" : $"{b.name} arretra.";
                    Shove(b, at, falls, e);
                    break;
                case Act.Campanaccio:
                    var scares = !Resists(b, act);
                    Announce(a, b, act, scares, scares ? $"Il campanaccio suona. {b.name} si ricorda di qualcosa, e non le piace." : $"Il campanaccio suona. {b.name} ascolta e basta.");
                    if (scares) b.scared = 3;
                    break;
                case Act.Ruota:
                    var stops = !Resists(b, act);
                    Announce(a, b, act, stops, stops ? $"La ruota rotola, e finisce tra i piedi di {b.name}." : $"La ruota rotola. {b.name} la guarda passare.");
                    if (stops) Pin(b);
                    break;
            }
            // Chi lancia qualcosa si fa notare.
            if (item != null) Reveal(a);
        }

        // ---------------------------------------------------------------- fuoco e trappole

        private int Burnt(Fighter b)
        {
            var n = Dice.Die(4) + (b.oiled ? OilDamage : 0);
            b.oiled = false;
            return n;
        }

        /// <summary>All'inizio del turno di chi brucia: si fa male, e una volta su due riesce a spegnersi.</summary>
        private void Burn(Fighter a)
        {
            if (!a.burning || !a.Alive || S.over) return;
            Mark(a, "Brucia");
            Hurt(a, Burnt(a));
            if (!a.Alive || S.over || Dice.NextDouble() >= 0.5) return;
            a.burning = false;
            Mark(a, "Si spegne");
        }

        /// <summary>Bloccato per un turno, senza ragnatele.</summary>
        private void Pin(Fighter b)
        {
            b.stuck = b.pinned = true;
            Tell(FightEventKind.Bloccato, b).Text = $"{b.name} resta bloccato!";
        }

        private void Scatter(Fighter a, Spot at)
        {
            a.UseUp(Act.Triboli);
            S.traps.Add(new Trap { item = Items.Caltrops, x = at.X, d = at.D, mine = a.mine });
            var e = Tell(FightEventKind.Ragnatela, a);
            e.Act = Act.Triboli;
            e.Path = new List<Spot> { at };
            e.Text = $"{a.name} sparge i triboli. Luccicano appena.";
            Reveal(a);
        }

        /// <summary>La trappola su cui ha appena messo il piede, se non la evita.</summary>
        private Trap Treads(Fighter a)
        {
            if (S.traps.Count == 0 || a.climbing > 0 || a.stuck) return null;
            foreach (var t in S.traps)
            {
                if (t.mine == a.mine || t.met.Contains(a.id) || t.At.To(a.At) >= t.Radius) continue;
                t.met.Add(a.id);
                if (t.item == Items.Snare || !Resists(a, Act.Triboli)) return t;
                Mark(a, "Evita i triboli");
            }
            return null;
        }

        private void Spring(Fighter a, Trap t)
        {
            var jaw = t.item == Items.Snare;
            if (jaw) S.traps.Remove(t);
            Mark(a, jaw ? "Tagliola" : "Triboli");
            Hurt(a, jaw ? Dice.Die(4) : 1);
            if (a.Alive && !S.over) Pin(a);
        }

        /// <summary>
        /// Prima di uno scontro duro il gruppo mette una tagliola, se ce l'ha, sulla strada del nemico più vicino. Chi comincia con un mantello elfico
        /// non lo vede nessuno.
        /// </summary>
        private void Prepare()
        {
            foreach (var f in S.fighters)
            {
                Enchant(f);
                if (f.Has(Items.Elven)) f.hidden = true;
            }
            var a = S.fighters.Find(f => f.supplies.Contains(Items.Snare));
            if (a == null || !Hard(a)) return;
            var b = FoesOf(a).Where(f => !f.archer).OrderBy(f => f.At.To(a.At)).FirstOrDefault();
            if (b == null || b.At.To(a.At) < 3) return;
            var at = a.At.Toward(b.At, 0.5f);
            if (Arena.Blocked(at)) return;
            a.supplies.Remove(Items.Snare);
            a.spent.Add(Items.Snare);
            S.traps.Add(new Trap { item = Items.Snare, x = at.X, d = at.D, mine = a.mine });
        }

        /// <summary>I nemici sono abbastanza da non essere una passeggiata: solo allora si consuma qualcosa.</summary>
        private bool Hard(Fighter a) => FoesOf(a).Sum(f => f.hp) >= 0.7f * Living.Where(f => f.mine == a.mine).Sum(f => f.hp);

        /// <summary>Se non ha nessun amico a tiro di braccio.</summary>
        private bool Lonely(Fighter b) => !Living.Any(f => f != b && f.mine == b.mine && f.At.To(b.At) < Beside + 0.5f);

        // ---------------------------------------------------------------- in automatico

        /// <summary>
        /// Prima di tutto il resto, chi è lasciato a se stesso guarda cosa ha in tasca. Con l'azione usa un oggetto solo se rende più di quello che
        /// farebbe comunque.
        /// </summary>
        private void AutoItems(Fighter a)
        {
            if (a.turned > 0 || a.supplies.Count == 0 && a.gadgets.Count == 0) return;
            bool Can(Act act) => a.Holding(act) != null && WhyNot(act) == null;
            void Do(Act act, Fighter b)
            {
                if (IsBonus(act)) S.bonus = false;
                else S.action = false;
                UseItem(a, b, act);
            }
            Fighter Best(Act act, Func<Fighter, bool> fits) => Can(act) ? ItemTargets(a, act).Where(b => !Spared(b) && !b.hidden && fits(b)).OrderByDescending(Threat).ThenBy(b => b.hp).FirstOrDefault() : null;

            if (a.hp < a.maxHp * Hurting && a.maxHp - a.hp >= 10 && !(a.pacted && Vanishes(a)) && Can(Act.PozioneMaggiore)) Do(Act.PozioneMaggiore, a);
            else if (a.poison > 1 && Can(Act.Antitossina)) Do(Act.Antitossina, a);
            else if (Can(Act.CandelaBenedetta) && Worst(a) is Fighter w && w.hp <= w.maxHp * 0.5f) Do(Act.CandelaBenedetta, w);
            else if (Best(Act.Campanaccio, b => b.scared <= 0 && !b.stuck) is Fighter beast) Do(Act.Campanaccio, beast);
            if (S.over || !S.action || !Hard(a) && a.gadgets.Count == 0) return;

            // Chi combatte da vicino e può arrivare a colpire, colpisce.
            var reaches = !a.pacted && FoesOf(a).Any(b => !Spared(b) && a.At.To(b.At) <= (a.archer ? BoltRange : S.moveLeft + Reach));
            if (Best(Act.Dardi, b => b.hp >= 6) is Fighter sure) Do(Act.Dardi, sure);
            else if (Best(Act.Ariete, b => b.hp >= 8) is Fighter rammed) Do(Act.Ariete, rammed);
            else if (Best(Act.Ruota, b => !b.stuck && !b.Absent && Threat(b) >= 6) is Fighter runner && !reaches) Do(Act.Ruota, runner);
            else if (reaches || !Hard(a) || a.blasts > 1) return;
            else if (Best(Act.AcquaSanta, b => b.hp >= 5) is Fighter dead) Do(Act.AcquaSanta, dead);
            else if (Best(Act.Fuoco, b => !b.burning && b.hp >= 8) is Fighter target)
            {
                if (Can(Act.Olio) && !target.oiled) Do(Act.Olio, target);
                if (!S.over) Do(Act.Fuoco, target);
            }
            else if (Can(Act.Triboli) && FoesOf(a).Count(b => !b.archer && !b.stuck && !b.Absent && b.At.To(a.At) > 2.5f && b.At.To(a.At) < 9) >= 2)
            {
                var near = FoesOf(a).Where(b => !b.archer && !b.stuck && !b.Absent && b.At.To(a.At) > 2.5f).OrderBy(b => b.At.To(a.At)).First();
                var at = a.At.Toward(near.At, Math.Min(0.6f, 4 / a.At.To(near.At)));
                if (!CanUseAt(Act.Triboli, at)) return;
                S.action = false;
                Scatter(a, at);
            }
        }
    }
}
