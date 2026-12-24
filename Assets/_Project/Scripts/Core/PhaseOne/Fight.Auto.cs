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

        private static readonly string[] Kind = { "Scusa! Scusa.", "Chi si è fatto male?", "Non voglio farti male. Non troppo." };
        private static readonly string[] Prayers = { "Per favore. Solo stavolta.", "Sono sempre io.", "Se sei occupato faccio in fretta." };
        /// <summary>Quante volte il dio di Nello risponde.</summary>
        private const double Answered = 0.75;

        /// <summary>Gioca tutto quello che resta del turno di chi è di turno.</summary>
        public List<FightEvent> AutoTurn() => Collect(() =>
        {
            var a = Current;
            if (a == null || !a.Alive) return;
            if (a.pacted) Coward(a);
            else Brawler(a);
        });

        /// <summary>Il fifone: si cura quando sta male, scappa se è ferito e gli sono addosso, poi tira da lontano al nemico più malconcio.</summary>
        private void Coward(Fighter a)
        {
            var scared = Crowded(a);
            if (S.bonus && a.potions > 0 && !Vanishes(a) && a.hp < a.maxHp * 0.45f)
            {
                S.bonus = false;
                Drink(a);
            }
            scared &= a.hp < a.maxHp * 0.7f;
            Say(a, Pick(scared ? Scared : Safe));
            AutoBonus(a, scared);
            // Con due nemici addosso prima le zampe, poi la fuga: così non gli possono più rispondere.
            if (!S.over && S.action && a.Knows(Act.OttoZampe) && WhyNot(Act.OttoZampe) == null && TargetsOf(Act.OttoZampe).Count() > 1)
            {
                S.action = false;
                Cast(a, null, Act.OttoZampe);
            }
            if (S.over) return;
            // Appena dimenticato: si allontana e sta zitto per un turno, così il colpo dopo arriva a sorpresa.
            var waits = a.hidden && !S.bonus;
            if (waits) scared = true;
            if (!scared && S.moveLeft > 0 && PathToBite(a) is List<Spot> bite)
            {
                S.moveLeft = 0;
                Walk(a, bite);
                if (S.over || !a.Alive) return;
            }
            if (scared && S.moveLeft > 0)
            {
                var foes = FoesOf(a).Select(b => b.At).ToList();
                var field = Field();
                var path = field.PathTo(field.Best((p, _) => foes.Min(f => f.To(p))));
                S.moveLeft = 0;
                if (path != null) Walk(a, path);
                if (S.over || !a.Alive) return;
            }
            else if (S.moveLeft > 0 && S.action && !TargetsOf(Act.Deflagrazione).Any())
            {
                // Sono tutti troppo lontani: fa solo i passi che servono per arrivare a tiro.
                var near = FoesOf(a).OrderBy(b => a.At.To(b.At)).First().At;
                var field = Field();
                var path = field.PathTo(field.Best((p, cost) => -Math.Max(0, p.To(near) - BoltRange + 0.3f) * 10 - cost));
                S.moveLeft = 0;
                if (path != null) Walk(a, path);
                if (S.over || !a.Alive) return;
            }
            if (!S.action || waits) return;
            if (a.spells.Count > 0)
            {
                AutoAction(a);
                return;
            }
            var target = TargetsOf(Act.Deflagrazione).OrderBy(b => b.hp).FirstOrDefault();
            if (target == null) return;
            S.action = false;
            Bolt(a, target);
        }

        /// <summary>Va dritto dal nemico più vicino (i mostri preferiscono di poco chi ha un patto) e picchia.</summary>
        private void Brawler(Fighter a)
        {
            if (a.prayers > 0) Pray(a);
            // Chi è manovrato se la prende con il più vicino, chiunque sia. Gli altri lasciano stare chi dorme, se c'è altro da fare.
            var turned = a.turned > 0;
            if (turned) a.turned--;
            var all = (turned ? Living.Where(f => f != a) : FoesOf(a)).Where(f => !f.hidden && !(a.scared > 0 && f.pacted && a.At.To(f.At) > Reach)).ToList();
            if (a.mine && all.Any(f => !Spared(f))) all.RemoveAll(Spared);
            var b = all.OrderBy(f => a.At.To(f.At) - (!a.mine && f.pacted && !turned ? 1 : 0)).FirstOrDefault();
            if (b == null) return;
            if (a.mine && a.id != Brood && Dice.NextDouble() < 0.5) Say(a, Pick(a.id == PhaseOne.Cast.Nello ? Kind : Brave));
            // Al buio si colpisce solo da dentro.
            bool Sees(Spot p) => !InShadow(b.At) || InShadow(p);
            if ((a.At.To(b.At) > Reach || !Sees(a.At) || InBlades(a.At)) && S.moveLeft > 0)
            {
                var field = Field(a, S.moveLeft, true);
                var to = field.Best((p, cost) =>
                {
                    var l = p.To(b.At);
                    var fear = a.scared > 0 ? PactedAt(a, p) : 0;
                    return -(l < Reach - 0.1f ? 0 : l * 10) - cost * 0.1f - (Sees(p) ? 0 : 5) - (InBlades(p) ? 6 : 0) - fear;
                });
                var path = field.PathTo(to);
                S.moveLeft = 0;
                if (path != null) Walk(a, path);
            }
            if (S.over || !a.Alive || !b.Alive || a.stuck || !S.action || a.At.To(b.At) > Reach + 0.05f || !Sees(a.At)) return;
            S.action = false;
            for (var i = 0; i <= a.extraBlows && a.Alive && b.Alive && !S.over; i++) Strike(a, b);
        }

        /// <summary>Per chi ha paura: quanto quel punto lo porterebbe più vicino a chi ha un patto.</summary>
        private float PactedAt(Fighter a, Spot p) => FoesOf(a).Where(f => f.pacted).Select(f => Math.Max(0, a.At.To(f.At) - p.To(f.At)) * 30).DefaultIfEmpty(0).Max();

        /// <summary>Con l'azione bonus cura l'amico messo peggio, se sta male davvero. Non sempre qualcuno risponde.</summary>
        private void Pray(Fighter a)
        {
            var hurt = Living.Where(f => f.mine && f.hp <= f.maxHp * 0.5f).OrderBy(f => f.hp / (float)f.maxHp).FirstOrDefault();
            if (hurt == null || !S.bonus) return;
            S.bonus = false;
            a.prayers--;
            Say(a, Pick(Prayers));
            if (Dice.NextDouble() >= Answered)
            {
                Mark(a, "Nessuno risponde");
                return;
            }
            Heal(hurt, Dice.Die(8) + 3, n => $"Qualcuno risponde a {a.name}. {hurt.name}: +{n}.");
        }

        private string Pick(string[] lines) => lines[Dice.Range(0, lines.Length)];
    }
}
