using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una ragnatela tessuta durante lo scontro. Resta a terra fino alla fine.</summary>
    [Serializable]
    public sealed class WebPatch
    {
        public float x, d;
    }

    /// <summary>Trucchetti e magie: chi si può prendere, quanto è probabile, cosa fanno.</summary>
    public sealed partial class Fight
    {
        /// <summary>Appena più corta di un braccio: chi ci sta in mezzo si può ancora colpire dal bordo.</summary>
        public const float WebRadius = 1.3f;
        /// <summary>Oltre questa distanza (9 metri) il Filo vivo si spezza.</summary>
        public const float ThreadLength = 6f;
        private const int Difficulty = 13, Thorns = 5;
        /// <summary>Quanto vale in media un -1d4.</summary>
        private const float Hindrance = 2.5f;

        public bool InWeb(Spot p) => Arena.InWeb(p) || InWoven(p);
        private bool InWoven(Spot p) => S.webs.Any(w => p.To(new Spot(w.x, w.d)) < WebRadius);

        /// <summary>Se una tela in quel punto lo blocca. Quelle tessute nello scontro prendono ognuno una volta sola; quella del luogo no, c'era già.</summary>
        private bool Snares(Fighter f, Spot p) => !f.pacted && !f.stuck && !f.Has(Items.SpiderStep) && !f.Has(Items.Trail) && (Arena.InWeb(p) || !f.snared && InWoven(p));

        private static bool NearOnly(Act act) => act == Act.Lama || act == Act.Rapida || act == Act.Rialza || act == Act.Spinta || act == Act.MorsoAffamato || act == Act.OttoZampe || act == Act.MorsoVedova || act == Act.BacioAmaro || act == Act.StrettaFolgorante;
        /// <summary>Non è un colpo: è il bersaglio a tirare per evitarla.</summary>
        private static bool Resisted(Act act) => act == Act.Ronzio || act == Act.Voce || act == Act.OttoZampe || act == Act.TreNodi
            || act == Act.Strattone || act == Act.ColpisciLui || act == Act.CambioPosto || act == Act.InPosa || act == Act.SanguePesante || act == Act.NinnaNanna || act == Act.GuardaDietro || act == Act.CosaStriscia || act == Act.FacciaAmica || act == Act.Teatrino || act == Act.StessoIncubo || ItemResisted(act);
        /// <summary>Si usa su se stessi, senza scegliere niente.</summary>
        public static bool OnSelf(Act act) => act == Act.Pozione || act == Act.Seta || act == Act.Bozzolo || act == Act.ZampeRagno || act == Act.Nidiata || act == Act.Doppi || act == Act.NessunoRicorda || ItemOnSelf(act);
        /// <summary>Si sceglie un punto a terra, non un bersaglio.</summary>
        public static bool OnGround(Act act) => act == Act.Ragnatela || act == Act.PassoSogno || act == Act.TelaOmbra || act == Act.LameSeta || act == Act.Teatrino || act == Act.Triboli;
        /// <summary>Prende tutti i bersagli mostrati, non uno solo.</summary>
        public static bool TakesAll(Act act) => act == Act.OttoZampe || act == Act.TreNodi || act == Act.StessoIncubo;

        private Odds ResistOdds(Fighter b, Act act)
        {
            if (act == Act.SanguePesante && b.bones) return new Odds(0, "non ha sangue");
            if (act == Act.SanguePesante && b.poison > 0) return new Odds(1, "avvelenato");
            var why = new List<string>();
            // Con un ramo Fosco è più bravo, e resistergli è più difficile.
            var need = Difficulty - 1 - b.will + (S.fighters.Any(f => f.pacted && f.branch.Length > 0) ? 1 : 0) + S.fighters.Where(f => f.pacted).Sum(f => f.art);
            var p = need / 20.0;
            if (b.knots > 0) { p += Hindrance / 20; why.Add("annodato"); }
            if (b.dazed) { p = 1 - (1 - p) * (1 - p); why.Add("confuso"); }
            if ((act == Act.Strattone || act == Act.Teatrino) && b.weight > 0) { p -= b.weight * 0.05; why.Add("pesante"); }
            if (act == Act.NinnaNanna && b.hp >= b.maxHp) { p = 1 - (1 - p) * (1 - p); why.Add("ancora intero"); }
            if (act == Act.FacciaAmica && b.hp > b.maxHp / 2) { p *= p; why.Add("ancora in forze"); }
            return new Odds(Math.Max(0.05, Math.Min(0.95, p)), string.Join(", ", why));
        }

        /// <summary>Tira per resistere; il ronzio in testa vale per una volta sola.</summary>
        private bool Resists(Fighter b, Act act)
        {
            var p = ResistOdds(b, act).Chance;
            b.dazed = false;
            return Dice.NextDouble() >= p;
        }

        public bool CanUseAt(Act act, Spot p) => Current != null && WhyNot(act) == null && Arena.Room.Has(p) && Current.At.To(p) <= (act == Act.PassoSogno ? LeapRange : RangeOf(act))
            && (act != Act.PassoSogno || Free(p));

        /// <summary>Una magia che si lancia su un punto: ragnatela, buio, lame, o il passo che ci arriva.</summary>
        public List<FightEvent> UseAt(Act act, Spot at) => Collect(() =>
        {
            if (!OnGround(act) || !CanUseAt(act, at)) return;
            if (IsBonus(act)) S.bonus = false;
            else S.action = false;
            CastAt(Current, act, at);
        });

        private void CastAt(Fighter a, Act act, Spot at)
        {
            if (act == Act.Triboli)
            {
                Scatter(a, at);
                return;
            }
            Pay(a, act);
            if (act == Act.Ragnatela) Spin(a, at);
            else if (act == Act.PassoSogno) Leap(a, at);
            else if (act == Act.Teatrino) Stage(a, at);
            else Spread(a, act, at);
            Reveal(a);
        }

        /// <summary>Tesse una ragnatela: chi c'è dentro e non ha un patto resta bloccato, se non ci è già cascato in questo scontro.</summary>
        private void Spin(Fighter a, Spot at)
        {
            S.webs.Add(new WebPatch { x = at.X, d = at.D });
            var e = Tell(FightEventKind.Ragnatela, a);
            e.Act = Act.Ragnatela;
            e.Path = new List<Spot> { at };
            e.Text = "La ragnatela si apre a terra.";
            foreach (var f in Living.Where(f => at.To(f.At) < WebRadius).ToList())
                if (Snares(f, f.At)) Catch(f);
                else if (f.snared && !f.stuck) Mark(f, "Non ci ricasca");
        }

        /// <summary>Lancia un trucchetto o una magia su <paramref name="b"/> (che non conta per quelle che prendono tutti o solo Fosco).</summary>
        private void Cast(Fighter a, Fighter b, Act act)
        {
            var spell = Spells.Find(act);
            if (spell != null && !spell.Cantrip) Pay(a, act);
            Affect(a, b, act);
            if (act != Act.NessunoRicorda) Reveal(a);
        }

        private void Affect(Fighter a, Fighter b, Act act)
        {
            switch (act)
            {
                case Act.FiloCheTira:
                    if (Throw(a, b, act, 1, 6) && b.Alive && !S.over) Drag(a, b);
                    break;
                case Act.MorsoAffamato:
                    Throw(a, b, act, 1, b.hp < b.maxHp ? 12 : 8);
                    break;
                case Act.Ronzio:
                    var hums = !Resists(b, act);
                    Announce(a, b, act, hums, hums ? $"Un ronzio riempie la testa di {b.name}." : $"{b.name} scuote la testa e il ronzio passa.");
                    if (!hums) break;
                    b.dazed = true;
                    Hurt(b, Dice.Die(6) + Marked(a, b) + Bitter(a, b));
                    break;
                case Act.Seta:
                    a.silk = true;
                    Announce(a, a, act, true, $"La seta avvolge {a.name}: colpirlo è più difficile.");
                    Mark(a, "Seta");
                    break;
                case Act.Voce:
                    var turns = !Resists(b, act);
                    Announce(a, b, act, turns, turns ? $"{b.name} si volta. Dietro non c’è nessuno." : $"{b.name} non ci casca.");
                    if (!turns) break;
                    b.reaction = false;
                    Mark(b, "Distratto");
                    break;
                case Act.Marchio:
                    foreach (var f in S.fighters) f.marked = false;
                    b.marked = true;
                    Announce(a, b, act, true, $"{b.name} adesso è una preda.");
                    Mark(b, "Marchiato");
                    break;
                case Act.Bozzolo:
                    a.shell = 5;
                    Announce(a, a, act, true, "Un bozzolo di spine si chiude attorno a " + a.name + ".");
                    Mark(a, "+5 spine");
                    break;
                case Act.OttoZampe:
                    var near = FoesOf(a).Where(f => a.At.To(f.At) <= Reach).ToList();
                    Announce(a, near[0], act, true, $"Otto zampe escono dalla schiena di {a.name}. Le conta anche lui.");
                    var blow = Dice.Die(6) + Dice.Die(6);
                    foreach (var f in near)
                    {
                        if (S.over) break;
                        f.reaction = false;
                        Hurt(f, (Resists(f, act) ? blow / 2 : blow) + Marked(a, f));
                    }
                    break;
                case Act.TreNodi:
                    var three = Knotted(a).ToList();
                    Announce(a, three[0], act, true, "Tre fili partono insieme, e ognuno cerca un polso.");
                    foreach (var f in three)
                    {
                        var held = !Resists(f, act);
                        if (held) f.knots = 3;
                        Mark(f, held ? "Annodato" : "Resiste");
                    }
                    break;
                case Act.FiloVivo:
                    if (!Throw(a, b, act, 2, 8) || !b.Alive || S.over) break;
                    a.tied = b.id;
                    a.tiedNow = true;
                    Mark(b, "Legato");
                    break;
                case Act.Strappo:
                    Announce(a, b, act, true, $"{a.name} dà uno strappo al filo.");
                    Hurt(b, Dice.Die(8) + Marked(a, b) + Bitter(a, b));
                    break;
                default:
                    AffectDeep(a, b, act);
                    break;
            }
        }

        private IEnumerable<Fighter> Knotted(Fighter a) => FoesOf(a).Where(b => a.At.To(b.At) <= BoltRange).OrderBy(b => a.At.To(b.At)).Take(3);

        private FightEvent Announce(Fighter a, Fighter b, Act act, bool hit, string text)
        {
            var e = Tell(FightEventKind.Magia, a, b);
            e.Act = act;
            e.Hit = hit;
            e.Text = text;
            return e;
        }

        private void Mark(Fighter who, string text) => Tell(FightEventKind.Stato, who).Text = text;

        /// <summary>Una magia che è un colpo: rende vero se va a segno.</summary>
        private bool Throw(Fighter a, Fighter b, Act act, int dice, int faces)
        {
            var damage = 0;
            for (var i = 0; i < dice; i++) damage += Dice.Die(faces);
            var hit = Dice.NextDouble() < OddsFor(a, b, act).Chance;
            damage += Marked(a, b);
            if (hit) damage += Bitter(a, b);
            // Da vicino, su chi dorme o sta in posa, i dadi raddoppiano.
            if (hit && NearOnly(act) && (b.asleep > 0 || b.posed))
                for (var i = 0; i < dice; i++) damage += Dice.Die(faces);
            var name = Spells.Find(act).Name;
            Announce(a, b, act, hit, hit ? $"{name} prende {b.name}: {damage} danni." : $"{name} manca {b.name}.");
            if (hit) Hurt(b, damage);
            return hit;
        }

        private int Marked(Fighter a, Fighter b) => a.pacted && b.marked ? Dice.Die(6) : 0;

        /// <summary>Dove finisce chi viene tirato verso <paramref name="a"/>, e se per strada cade nella fossa.</summary>
        public (Spot at, bool falls) PullEnd(Fighter a, Fighter b) => SlideEnd(b, a.At, 1, Math.Min(PushLength, a.At.To(b.At) - 0.75f));

        private void Drag(Fighter a, Fighter b)
        {
            var (at, falls, bumps, into) = Slide(b, a.At, 1, Math.Min(PushLength, a.At.To(b.At) - 0.75f));
            if (at.To(b.At) < 0.05f) return;
            var e = Tell(FightEventKind.Trascina, a, b);
            e.Text = falls ? $"{b.name} precipita giù!" : $"Il filo trascina {b.name}.";
            Shove(b, at, falls, e);
            if (bumps) Bump(a, b, into);
        }

        /// <summary>Sposta qualcuno di peso: può cadere nella fossa o finire in una ragnatela.</summary>
        private void Shove(Fighter b, Spot at, bool falls, FightEvent e)
        {
            e.Path = new List<Spot> { b.At, at };
            b.MoveTo(at);
            if (falls && Floats(b, e.Path[0])) return;
            if (falls)
            {
                b.hp = 0;
                b.lost = true;
                Tell(FightEventKind.Precipita, b);
                Fallen(b);
            }
            else if (Snares(b, at)) Catch(b);
            else if (Treads(b) is { } trap) Spring(b, trap);
        }

        /// <summary>Qualcuno è appena caduto: il marchio passa al nemico più vicino, e si vede se lo scontro è finito.</summary>
        private void Fallen(Fighter b)
        {
            CheckEnd();
            if (!b.marked) return;
            b.marked = false;
            if (S.over) return;
            var next = S.fighters.Where(f => f.Alive && f.mine == b.mine).OrderBy(f => f.At.To(b.At)).FirstOrDefault();
            if (next == null) return;
            next.marked = true;
            Mark(next, "Marchiato");
        }

        /// <summary>I fili vivi troppo tesi si spezzano.</summary>
        private void CheckThreads()
        {
            foreach (var a in S.fighters)
            {
                if (a.tied.Length == 0) continue;
                var b = Find(a.tied);
                if (a.Alive && b != null && b.Alive && a.At.To(b.At) <= ThreadLength) continue;
                a.tied = "";
                if (a.Alive && b != null && b.Alive) Mark(b, "Filo spezzato");
            }
        }
    }
}
