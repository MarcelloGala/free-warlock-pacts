using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Lo scontro con il capo di Gormash: le armi limate, la pietra che non gli obbedisce sempre, e chi arriva quando è a metà.</summary>
    public sealed partial class Fight
    {
        /// <summary>Quanta armatura perde buttando via lo scudo.</summary>
        private const int Shield = 3;

        /// <summary>L'arma limata dal fabbro tiene per un colpo solo.</summary>
        private void Snap(Fighter a)
        {
            if (!a.brittle) return;
            a.brittle = false;
            a.damageDie = 4;
            a.damageBonus = 1;
            a.weapon = "il manico";
            Mark(a, "L’arma si spezza");
        }

        /// <summary>Chi è sceso sotto la metà butta lo scudo, picchia una volta in più, e chiama chi aspetta fuori.</summary>
        private void Rouse()
        {
            var a = Living.FirstOrDefault(f => f.rage > 0 && f.hp <= f.rage && !f.Absent);
            if (a == null) return;
            a.rage = 0;
            a.armor -= Shield;
            a.extraBlows++;
            a.stone = 0;
            Say(a, "Basta scudo. Basta contare.");
            Mark(a, "Butta lo scudo");
            foreach (var f in S.reserves)
            {
                if (Living.Any(o => o.At.To(f.At) < 0.6f)) f.MoveTo(NextTo(f.At));
                f.reaction = true;
                S.fighters.Add(f);
                Tell(FightEventKind.Arriva, f).Path = new List<Spot> { f.At };
            }
            if (S.reserves.Count > 0) Say(S.reserves[0], "Siamo qui! Chi dobbiamo...? Ah.");
            S.reserves = new List<Fighter>();
        }

        /// <summary>Alza la pietra contro chi ha un patto. Se è quella vera fa male; se c'è annodato un filo fa male a lui; se è un sasso, è un sasso.</summary>
        private bool Lift(Fighter a)
        {
            var b = FoesOf(a).FirstOrDefault(f => f.pacted && !f.hidden && a.At.To(f.At) <= BoltRange);
            // Un turno sì e uno no: in mezzo picchia come tutti.
            if (b == null || !S.action || S.round % 2 != 0 || a.turned > 0 || a.scared > 0) return false;
            S.action = false;
            a.stone--;
            Say(a, "Torna da dove sei venuta!");
            switch ((Relic.Ending)a.stoneKind)
            {
                case Relic.Ending.Swap:
                    a.stone = 0;
                    Announce(a, b, Act.Pietra, false, $"{a.name} alza la pietra. Non succede niente. È un sasso.");
                    Mark(a, "È un sasso");
                    break;
                case Relic.Ending.Thread:
                    a.stone = 0;
                    Announce(a, a, Act.Pietra, true, $"{a.name} alza la pietra. Il filo annodato intorno si stringe, ma dalla parte sbagliata.");
                    Hurt(a, Dice.Die(6) + Dice.Die(6));
                    break;
                default:
                    if (Cut(a)) break;
                    Announce(a, b, Act.Pietra, true, $"{a.name} alza la pietra. I fili di {b.name} tirano tutti insieme.");
                    Hurt(b, Dice.Die(8) + Dice.Die(8));
                    break;
            }
            return true;
        }
    }
}
