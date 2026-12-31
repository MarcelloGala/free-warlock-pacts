using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Il livello 5: le magie più forti di ogni ramo, e quella che spezza le magie degli altri.</summary>
    public sealed partial class Fight
    {
        /// <summary>3 metri: quanto si sposta ognuno nel Teatrino, e da quanto lontano dal punto scelto si viene presi.</summary>
        private const float StageLength = 2, StageReach = 5;
        private const int Actors = 3, HollowTurns = 3;

        // ---------------------------------------------------------------- Taglia il filo

        /// <summary>Qualcuno sta lanciando una magia: chi ha un patto può spezzarla, se gli resta una reazione. Vero se ci riesce.</summary>
        private bool Cut(Fighter caster)
        {
            var id = Act.TagliaFilo.ToString();
            var b = Living.FirstOrDefault(f => f.pacted && f.mine != caster.mine && f.reaction && f.charges > 0 && f.asleep <= 0 && f.Knows(Act.TagliaFilo) && !f.never.Contains(id)
                && (!f.strongOnly.Contains(id) || Strong(f, caster)) && f.At.To(caster.At) <= BoltRange);
            if (b == null) return Counter(caster);
            b.reaction = false;
            b.charges--;
            Announce(b, caster, Act.TagliaFilo, true, $"{b.name} pizzica un filo che non aveva visto nessuno. La magia di {caster.name} finisce lì.");
            Mark(caster, "Interrotto");
            return true;
        }

        // ---------------------------------------------------------------- Teatrino

        /// <summary>Chi si muove con il Teatrino, se lo si apre in questo punto: i tre nemici più vicini.</summary>
        public List<Fighter> Staged(Fighter a, Spot at) => FoesOf(a).Where(b => a.At.To(b.At) <= BoltRange && b.At.To(at) <= StageReach && b.At.To(at) > 0.3f).OrderBy(b => b.At.To(at)).Take(Actors).ToList();

        /// <summary>Dove arriva ognuno, senza contare chi resiste.</summary>
        public Spot StageEnd(Fighter b, Spot at) => SlideEnd(b, at, 1, Math.Min(StageLength, b.At.To(at))).at;

        private void Stage(Fighter a, Spot at)
        {
            var actors = Staged(a, at);
            Announce(a, a, Act.Teatrino, true, "I fili scendono tutti insieme. Si apre il sipario.");
            foreach (var b in actors)
            {
                if (S.over || !b.Alive) continue;
                if (Resists(b, Act.Teatrino)) Mark(b, "Resiste");
                else Send(a, b, at, StageLength, Act.Teatrino);
            }
        }

        // ---------------------------------------------------------------- Burattino vuoto

        /// <summary>I nemici caduti che si possono ancora appendere ai fili.</summary>
        public IEnumerable<Fighter> Husks(Fighter a) => S.fighters.Where(f => !f.Alive && f.mine != a.mine && Remains(f));

        /// <summary>Il corpo è ancora lì: non è in fondo alla fossa, e non si è disfatto.</summary>
        public static bool Remains(Fighter f) => !f.Alive && !f.pacted && !f.lost && !f.hollow && f.id != Brood;

        private void Hang(Fighter a, Fighter b)
        {
            Announce(a, b, Act.BurattinoVuoto, true, $"{b.name} si rialza. Non da solo: ha un filo per ogni dito.");
            Clean(b);
            b.mine = a.mine;
            b.hollow = true;
            b.strings = HollowTurns;
            b.yields = b.calls = 0;
            b.hp = Math.Max(1, b.maxHp / 2);
            b.reaction = true;
            if (Living.Any(f => f != b && f.At.To(b.At) < 0.6f)) b.MoveTo(NextTo(b.At));
            Tell(FightEventKind.Arriva, b).Path = new List<Spot> { b.At };
        }

        /// <summary>Alla fine del suo turno il filo si accorcia; finiti i turni torna a terra, e ci resta.</summary>
        private void Unhook(Fighter a)
        {
            if (a.strings <= 0 || !a.Alive || --a.strings > 0) return;
            Mark(a, "I fili si spezzano");
            a.hp = 0;
            Tell(FightEventKind.Cade, a);
            Fallen(a);
        }

        // ---------------------------------------------------------------- Bacio amaro

        private void Kiss(Fighter a, Fighter b)
        {
            var before = b.hp;
            var sweet = b.poison > 0;
            Throw(a, b, Act.BacioAmaro, 3, 6);
            var drunk = sweet ? before - b.hp : (before - b.hp) / 2;
            if (drunk > 0 && a.Alive && a.hp < a.maxHp) Heal(a, drunk, n => $"{a.name} si pulisce la bocca. +{n}, e non vuole sapere di cosa sapeva.");
        }

        // ---------------------------------------------------------------- Lo stesso incubo

        private void Dread(Fighter a)
        {
            var all = TargetsOf(Act.StessoIncubo).OrderBy(b => a.At.To(b.At)).ToList();
            Announce(a, a, Act.StessoIncubo, true, $"Per un momento fanno tutti lo stesso sogno. È quello di {a.name}.");
            foreach (var b in all)
            {
                var runs = !Resists(b, Act.StessoIncubo);
                if (runs)
                {
                    b.fleeing = 1;
                    b.scared = Math.Max(b.scared, 2);
                }
                Mark(b, runs ? "Scappa" : "Resiste");
            }
        }

        /// <summary>Corre lontano da chi gli fa paura, e non guarda dove mette i piedi.</summary>
        private void Flee(Fighter a)
        {
            a.fleeing--;
            var foes = FoesOf(a).Select(b => b.At).ToList();
            S.action = S.bonus = false;
            if (foes.Count == 0 || S.moveLeft <= 0) return;
            var field = Field(a, S.moveLeft);
            var path = field.PathTo(field.Best((p, _) => foes.Min(f => f.To(p))));
            S.moveLeft = 0;
            if (path != null) Walk(a, path);
        }

        // ---------------------------------------------------------------- chi richiama i morti

        /// <summary>Se uno dei suoi è a terra spende l'azione per rimetterlo in piedi. Vero se ci ha provato.</summary>
        private bool Call(Fighter a)
        {
            var b = S.fighters.Where(f => f != a && f.mine == a.mine && f.bones && Remains(f)).OrderByDescending(f => f.maxHp).FirstOrDefault();
            if (b == null || !S.action || a.turned > 0 || a.scared > 0) return false;
            S.action = false;
            a.calls--;
            Say(a, Pick(Calls));
            if (Cut(a)) return true;
            Announce(a, b, Act.Richiamo, true, $"{a.name} batte l’ascia a terra. {b.name} si ricompone.");
            Clean(b);
            if (Living.Any(f => f.At.To(b.At) < 0.6f)) b.MoveTo(NextTo(b.At));
            b.hp = Math.Max(1, b.maxHp / 2);
            b.reaction = true;
            var e = Tell(FightEventKind.Rialza, a, b);
            e.Amount = e.Hp = b.hp;
            e.Path = new List<Spot> { b.At };
            e.Text = $"{b.name} è di nuovo in piedi: +{b.hp}.";
            return true;
        }

        private static readonly string[] Calls = { "In piedi. Il turno non è finito.", "Vi pago ancora.", "Nessuno muore senza permesso." };

        /// <summary>Quello che aveva addosso è rimasto a terra.</summary>
        private static void Clean(Fighter b)
        {
            b.stuck = b.pinned = b.burning = b.oiled = b.posed = b.charmed = b.dazed = b.marked = false;
            b.still = b.glow = b.unarmed = 0;
            b.lit = b.briars = false;
            b.poison = b.asleep = b.scared = b.weak = b.haunted = b.turned = b.knots = b.fleeing = 0;
        }
    }
}
