using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Chi cade non è perso: un compagno accanto a lui può spendere la sua azione per rimetterlo in piedi.</summary>
    public sealed partial class Fight
    {
        /// <summary>Con quanta della sua vita si rialza.</summary>
        private const float RaisedWith = 0.25f;
        /// <summary>E se chi lo rialza ha una borsa del guaritore, che poi è finita.</summary>
        private const float Bandaged = 0.5f;

        /// <summary>È a terra ma si può ancora rialzare. Fosco no: lui si disfa, e lo scontro finisce lì.</summary>
        public static bool CanRise(Fighter f) => !f.Alive && f.mine && !f.pacted && !f.lost && !f.hollow && f.id != Brood;

        /// <summary>I compagni a terra che <paramref name="a"/> può rialzare, vicini o lontani.</summary>
        public IEnumerable<Fighter> Downed(Fighter a) => S.fighters.Where(f => a.mine && f != a && CanRise(f));

        /// <param name="life">Con quanta vita si rialza; 0 = un quarto della sua.</param>
        private void Raise(Fighter a, Fighter b, int life = 0)
        {
            // Si rialza con la testa libera: quello che aveva addosso è rimasto a terra.
            Clean(b);
            // Se nel frattempo qualcuno si è messo proprio lì, si rialza nel posto libero più vicino.
            if (Living.Any(f => f.At.To(b.At) < 0.6f)) b.MoveTo(NextTo(b.At));
            var satchel = a.supplies.Remove(Items.Satchel);
            if (satchel) a.spent.Add(Items.Satchel);
            b.hp = life > 0 ? Math.Min(b.maxHp, life) : Math.Max(1, (int)Math.Ceiling(b.maxHp * (satchel ? Bandaged : RaisedWith)));
            b.reaction = true;
            var e = Tell(FightEventKind.Rialza, a, b);
            e.Amount = e.Hp = b.hp;
            e.Path = new List<Spot> { b.At };
            e.Text = $"{a.name} rimette in piedi {b.name}: +{b.hp}.";
            if (Back.TryGetValue(b.id, out var lines)) Say(b, Pick(lines));
        }

        /// <summary>Il posto libero più vicino a <paramref name="at"/>; se non ce n'è, resta lì.</summary>
        private Spot NextTo(Spot at)
        {
            for (var r = 0.8f; r < 3; r += 0.4f)
            for (var i = 0; i < 12; i++)
            {
                var p = new Spot(at.X + r * (float)Math.Cos(i * Math.PI / 6), at.D + r * (float)Math.Sin(i * Math.PI / 6));
                if (Free(p)) return p;
            }
            return at;
        }

        private static readonly Dictionary<string, string[]> Back = new Dictionary<string, string[]>
        {
            [PhaseOne.Cast.Ottavia] = new[] { "Stavo riposando gli occhi.", "Questa non la racconti a nessuno.", "Dov’è la mia spada? Ah. In mano." },
            [PhaseOne.Cast.Nello] = new[] { "Si stava così tranquilli.", "Ho visto una luce. Mi ha detto che è occupata.", "Scusate. Sono caduto un po'." }
        };

        /// <summary>In automatico: se arriva in tempo da un compagno a terra lo rialza. Vero se ha speso così la sua azione.</summary>
        /// <param name="careful">Ci va solo se lì accanto non c'è nessuno pronto a colpirlo.</param>
        private bool AutoRaise(Fighter a, bool careful)
        {
            if (!S.action || a.turned > 0 || a.id == Brood) return false;
            var foes = FoesOf(a).Where(f => !f.Absent).ToList();
            // Se ne resta uno solo, già mezzo morto e a portata, prima si chiude la faccenda.
            if (foes.Count == 1 && foes[0].hp <= 5 && a.At.To(foes[0].At) <= Reach) return false;
            foreach (var b in Downed(a).OrderBy(f => a.At.To(f.At)).ToList())
            {
                List<Spot> path = null;
                var to = a.At;
                if (a.At.To(b.At) > Reach)
                {
                    if (S.moveLeft <= 0) continue;
                    var field = Field(a, S.moveLeft, true);
                    to = field.Best((p, cost) => -Math.Max(0, p.To(b.At) - Reach + 0.15f) * 10 - cost * 0.1f - (InBlades(p) ? 6 : 0)
                        - (careful && foes.Any(f => f.At.To(p) < Reach + 0.2f) ? 3 : 0));
                    path = field.PathTo(to);
                    if (path == null || to.To(b.At) > Reach) continue;
                }
                if (careful && foes.Any(f => f.At.To(to) < Reach + 0.2f)) continue;
                if (path != null)
                {
                    S.moveLeft = 0;
                    Walk(a, path);
                    if (S.over || !a.Alive || a.stuck || a.At.To(b.At) > Reach + 0.05f) return true;
                }
                S.action = false;
                Raise(a, b);
                return true;
            }
            return false;
        }
    }
}
