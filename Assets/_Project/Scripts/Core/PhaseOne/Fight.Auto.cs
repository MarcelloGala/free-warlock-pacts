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
        /// <summary>Sotto questa parte della vita chi ha una pozione la beve.</summary>
        private const float Hurting = 0.45f;

        /// <summary>Gioca tutto quello che resta del turno di chi è di turno.</summary>
        public List<FightEvent> AutoTurn() => Collect(() =>
        {
            var a = Current;
            if (a == null || !a.Alive) return;
            a.loose = true;
            if (a.mine && a.fleeing <= 0) AutoItems(a);
            if (S.over || !a.Alive) return;
            if (a.fleeing > 0) Flee(a);
            else if (a.pacted && !a.clumsy) Coward(a);
            else if (a.calls > 0 && Call(a)) return;
            else if (a.stone > 0 && Lift(a)) return;
            else if (a.cls.Length > 0 && !a.clumsy && a.turned <= 0) Skilled(a);
            else if (a.archer && !Crowded(a) && Archer(a)) return;
            else Brawler(a);
        });

        /// <summary>Il fifone: si cura quando sta male, scappa se è ferito e gli sono addosso, poi tira da lontano al nemico più malconcio.</summary>
        private void Coward(Fighter a)
        {
            var scared = Crowded(a);
            if (S.bonus && a.potions > 0 && !Vanishes(a) && a.hp < a.maxHp * Hurting)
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
            // Con mezza vita e un nemico avvelenato davanti, si beve lui.
            if (!S.over && S.action && a.Knows(Act.BacioAmaro) && a.hp < a.maxHp * 0.5f && WhyNot(Act.BacioAmaro) == null
                && TargetsOf(Act.BacioAmaro).Where(b => b.poison > 0 && Allowed(a, Act.BacioAmaro, b)).OrderByDescending(b => b.hp).FirstOrDefault() is Fighter sweet)
            {
                S.action = false;
                Cast(a, sweet, Act.BacioAmaro);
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
            if (!scared && AutoRaise(a, true)) return;
            if (S.over || !a.Alive || !S.action) return;
            if (a.spells.Count > 0 || a.Reads)
            {
                AutoAction(a);
                return;
            }
            var target = TargetsOf(Act.Deflagrazione).OrderBy(b => b.hp).FirstOrDefault();
            if (target == null) return;
            S.action = false;
            Bolt(a, target);
        }

        /// <summary>
        /// Sta lontano, si mette dietro qualcosa e tira a chi prende meglio. Con un nemico addosso si arrangia col coltello, come gli altri.
        /// Falso se non c'è nessuno a cui tirare: allora si comporta come tutti.
        /// </summary>
        private bool Archer(Fighter a)
        {
            var turned = a.turned > 0;
            bool Sees(Spot p, Fighter b) => !InShadow(b.At) || InShadow(p);
            var all = (turned ? Living.Where(f => f != a) : FoesOf(a)).Where(f => !f.Overlooked && (a.mine ? !Spared(f) : true)).ToList();
            if (all.Count == 0) return false;
            if (turned) a.turned--;
            var enemies = FoesOf(a).Where(f => !f.Absent).Select(f => f.At).ToList();
            // Il bersaglio: chi è più vicino pesa, e i mostri preferiscono di poco chi ha un patto. Chi è manovrato tira al più vicino.
            var b = all.OrderBy(f => a.At.To(f.At) - (!a.mine && f.pacted && !turned ? 1.5f : 0) + (Sees(a.At, f) ? 0 : 20)).First();
            if (S.moveLeft > 0)
            {
                var field = Field(a, S.moveLeft, true);
                float Worth(Spot p, float cost)
                {
                    var l = p.To(b.At);
                    var near = enemies.Count == 0 ? 9 : enemies.Min(f => f.To(p));
                    // Un riparo che ferma chi gli tira, ma non lui.
                    var behind = Arena.Covered(b.At, p) && !Arena.Covered(p, b.At, Peek);
                    return -Math.Max(0, l - BoltRange + 0.3f) * 10 - Math.Max(0, 4.5f - near) * 2 + (behind ? 4 : 0) - (Arena.Covered(p, b.At, Peek) ? 4 : 0)
                        + (Arena.Height(p) > Arena.Height(b.At) + 0.3f ? 3 : 0) - cost * 0.25f - (Sees(p, b) ? 0 : 8) - (InBlades(p) ? 8 : 0) - (a.scared > 0 ? PactedAt(a, p) : 0);
                }
                var to = field.Best(Worth);
                var stay = field.PathTo(to);
                if (stay != null && to.To(a.At) > 0.4f && Worth(to, MoveField.Length(stay)) > Worth(a.At, 0) + 0.5f)
                {
                    S.moveLeft = 0;
                    Walk(a, stay);
                }
            }
            if (S.over || !a.Alive || !b.Alive || a.stuck || !S.action || a.At.To(b.At) > BoltRange || !Sees(a.At, b)) return true;
            S.action = false;
            // Dal livello 5 chi combatte tira due volte: caduto il primo, il secondo va a chi è più vicino.
            for (var i = 0; i <= (a.cls.Length > 0 ? a.extraBlows : 0) && a.Alive && b != null && !S.over; i++)
            {
                Shoot(a, b);
                if (!b.Alive) b = all.Where(f => f.Alive && !f.Overlooked && a.At.To(f.At) <= BoltRange && Sees(a.At, f)).OrderBy(f => a.At.To(f.At)).FirstOrDefault();
            }
            return true;
        }

        /// <summary>Va dritto dal nemico più vicino (i mostri preferiscono di poco chi ha un patto) e picchia.</summary>
        private void Brawler(Fighter a)
        {
            if (S.bonus && a.potions > 0 && a.hp < a.maxHp * Hurting)
            {
                S.bonus = false;
                Drink(a);
            }
            if (a.prayers > 0) Pray(a);
            if (a.mine && AutoRaise(a, false)) return;
            Brawl(a);
        }

        /// <summary>Si avvicina e colpisce, e basta.</summary>
        private void Brawl(Fighter a)
        {
            // Chi è manovrato se la prende con il più vicino, chiunque sia. Gli altri lasciano stare chi dorme, se c'è altro da fare.
            var turned = a.turned > 0;
            if (turned) a.turned--;
            var all = (turned ? Living.Where(f => f != a) : FoesOf(a)).Where(f => !f.Overlooked && !(a.scared > 0 && f.pacted && a.At.To(f.At) > Reach)).ToList();
            if (a.mine && all.Any(f => !Spared(f))) all.RemoveAll(f => Spared(f) && !Finishes(a, f));
            var b = all.OrderBy(f => a.At.To(f.At) - (!a.mine && f.pacted && !turned ? 1 : 0)).FirstOrDefault();
            if (b == null) return;
            if (a.mine && a.id != Brood && a.cls.Length == 0 && Dice.NextDouble() < 0.5) Say(a, Pick(a.id == PhaseOne.Cast.Nello ? Kind : Brave));
            // Al buio si colpisce solo da dentro.
            bool Sees(Spot p) => !InShadow(b.At) || InShadow(p);
            if ((a.At.To(b.At) > a.Arm || !Sees(a.At) || InBlades(a.At)) && S.moveLeft > 0)
            {
                var field = Field(a, S.moveLeft, true);
                var to = field.Best((p, cost) =>
                {
                    var l = p.To(b.At);
                    var fear = a.scared > 0 ? PactedAt(a, p) : 0;
                    return -(l < a.Arm - 0.1f ? 0 : l * 10) - cost * 0.1f - (Sees(p) ? 0 : 5) - (InBlades(p) ? 6 : 0) - fear;
                });
                var path = field.PathTo(to);
                S.moveLeft = 0;
                if (path != null) Walk(a, path);
            }
            if (S.over || !a.Alive || !b.Alive || a.stuck || !S.action || a.At.To(b.At) > a.Arm + 0.05f || !Sees(a.At)) return;
            S.action = false;
            for (var i = 0; i <= a.extraBlows && a.Alive && b != null && !S.over; i++)
            {
                Strike(a, b);
                // Caduto uno, il colpo che resta va a chi ha più vicino.
                if (a.nimble && S.bonus && b.Alive && a.Alive && !S.over)
                {
                    S.bonus = false;
                    Again(a, b);
                }
                if (!b.Alive) b = all.Where(f => f.Alive && !f.Overlooked && a.At.To(f.At) <= a.Arm + 0.05f && Sees(a.At)).OrderBy(f => a.At.To(f.At)).FirstOrDefault();
            }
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
