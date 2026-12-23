using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Chi decide da solo: nemici, compagni senza patto e warlock lasciati in automatico. Ognuno secondo il suo carattere.</summary>
    public sealed partial class Fight
    {
        private static readonly string[] Scared = { "No no no no no!", "Io qui non ci sto!", "Ci vediamo dopo!" };
        private static readonly string[] Safe = { "Da qui va benissimo.", "Uno di noi è di troppo. Spero lui.", "Mamma non deve saperlo." };
        private static readonly string[] Brave = { "Questo è mio!", "Nessuno mi comanda.", "Avanti, fatti sotto!" };

        /// <summary>Gioca tutto quello che resta del turno di chi è di turno.</summary>
        public List<FightEvent> AutoTurn() => Collect(() =>
        {
            var a = Current;
            if (a == null || !a.Alive) return;
            if (a.pacted) Coward(a);
            else Brawler(a);
        });

        /// <summary>Il fifone: si cura presto, scappa se è ferito e gli sono addosso, e usa l'ambiente quando conviene.</summary>
        private void Coward(Fighter a)
        {
            if (S.bonus && a.potions > 0 && a.hp < a.maxHp * 0.45f)
            {
                S.bonus = false;
                Drink(a);
            }
            // Una spinta nella fossa vale più di qualunque colpo.
            var falling = S.bonus ? TargetsOf(Act.Spinta).FirstOrDefault(b => PushEnd(a, b).falls) : null;
            if (falling != null)
            {
                S.bonus = false;
                Push(a, falling);
                if (S.over) return;
            }
            var scared = Crowded(a) && a.hp < a.maxHp * 0.7f;
            Say(a, Pick(scared ? Scared : Safe));
            if (scared && S.moveLeft > 0)
            {
                var foes = FoesOf(a).Select(b => b.At).ToList();
                var path = Field().PathTo(Field().Best((p, _) => foes.Min(f => f.To(p))));
                S.moveLeft = 0;
                if (path != null) Walk(a, path);
                if (S.over || !a.Alive) return;
            }
            if (S.action) BestAction(a);
        }

        /// <summary>Confronta i danni che si aspetta da ogni azione e fa la migliore.</summary>
        private void BestAction(Fighter a)
        {
            var best = 0.0;
            Action chosen = null;
            void Weigh(double score, Action act)
            {
                if (score <= best) return;
                best = score;
                chosen = act;
            }

            // Finire un nemico vale più che ferirne uno sano: un nemico in meno sono turni in meno da subire.
            double Value(Fighter b, double average) => Math.Min(average, b.hp) + (b.hp <= average ? 3 : 0);
            foreach (var foe in TargetsOf(Act.Deflagrazione))
                Weigh(OddsFor(a, foe, Act.Deflagrazione).Chance * Value(foe, 5.5), () => Bolt(a, foe));
            foreach (var foe in TargetsOf(Act.Lama))
                Weigh(OddsFor(a, foe, Act.Lama).Chance * Value(foe, (a.damageDie + 1) / 2.0 + a.damageBonus), () => Strike(a, foe));
            if (CanTargetLamp)
            {
                var under = Living.Where(f => f.At.To(Arena.Lamp.At) < Arena.Lamp.R).ToList();
                Weigh(under.Sum(f => f.mine ? -14 : Value(f, 7)), LampFalls);
            }
            if (chosen == null) return;
            S.action = false;
            chosen();
        }

        /// <summary>Va dritto dal nemico più vicino (i mostri preferiscono di poco chi ha un patto) e picchia.</summary>
        private void Brawler(Fighter a)
        {
            var b = FoesOf(a).OrderBy(f => a.At.To(f.At) - (!a.mine && f.pacted ? 1 : 0)).FirstOrDefault();
            if (b == null) return;
            if (a.mine && Dice.NextDouble() < 0.5) Say(a, Pick(Brave));
            if (a.At.To(b.At) > Reach && S.moveLeft > 0)
            {
                var field = Field();
                var to = field.Best((p, cost) =>
                {
                    var l = p.To(b.At);
                    return -(l < Reach - 0.1f ? 0 : l * 10) - cost * 0.1f;
                });
                var path = field.PathTo(to);
                S.moveLeft = 0;
                if (path != null) Walk(a, path);
            }
            if (S.over || !a.Alive || !b.Alive || a.stuck || !S.action || a.At.To(b.At) > Reach + 0.05f) return;
            S.action = false;
            Strike(a, b);
        }

        private string Pick(string[] lines) => lines[Dice.Range(0, lines.Length)];
    }
}
