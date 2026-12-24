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

        private static bool NearOnly(Act act) => act == Act.Lama || act == Act.Spinta || act == Act.MorsoAffamato || act == Act.OttoZampe;
        /// <summary>Non è un colpo: è il bersaglio a tirare per evitarla.</summary>
        private static bool Resisted(Act act) => act == Act.Ronzio || act == Act.Voce || act == Act.OttoZampe || act == Act.TreNodi;
        /// <summary>Si usa su se stessi, senza scegliere niente.</summary>
        public static bool OnSelf(Act act) => act == Act.Pozione || act == Act.Seta || act == Act.Bozzolo;
        /// <summary>Prende tutti i bersagli mostrati, non uno solo.</summary>
        public static bool TakesAll(Act act) => act == Act.OttoZampe || act == Act.TreNodi;

        private Odds ResistOdds(Fighter b)
        {
            var why = new List<string>();
            var need = Difficulty - 1 - b.will;
            var p = need / 20.0;
            if (b.knots > 0) { p += Hindrance / 20; why.Add("annodato"); }
            if (b.dazed) { p = 1 - (1 - p) * (1 - p); why.Add("confuso"); }
            return new Odds(Math.Max(0.05, Math.Min(0.95, p)), string.Join(", ", why));
        }

        /// <summary>Tira per resistere; il ronzio in testa vale per una volta sola.</summary>
        private bool Resists(Fighter b)
        {
            var p = ResistOdds(b).Chance;
            b.dazed = false;
            return Dice.NextDouble() >= p;
        }

        public bool CanWeaveAt(Spot p) => Current != null && WhyNot(Act.Ragnatela) == null && Arena.Room.Has(p) && Current.At.To(p) <= BoltRange;

        /// <summary>Tesse una ragnatela: chi c'è dentro e non ha un patto resta bloccato.</summary>
        public List<FightEvent> Weave(Spot at) => Collect(() =>
        {
            if (!CanWeaveAt(at)) return;
            S.action = false;
            Current.charges--;
            Spin(Current, at);
        });

        private void Spin(Fighter a, Spot at)
        {
            S.webs.Add(new WebPatch { x = at.X, d = at.D });
            var e = Tell(FightEventKind.Ragnatela, a);
            e.Path = new List<Spot> { at };
            e.Text = "La ragnatela si apre a terra.";
            foreach (var f in Living.Where(f => !f.pacted && !f.stuck && at.To(f.At) < WebRadius).ToList()) Catch(f);
        }

        /// <summary>Lancia un trucchetto o una magia su <paramref name="b"/> (che non conta per quelle che prendono tutti o solo Fosco).</summary>
        private void Cast(Fighter a, Fighter b, Act act)
        {
            var spell = Spells.Find(act);
            if (spell != null && !spell.Cantrip) a.charges--;
            switch (act)
            {
                case Act.FiloCheTira:
                    if (Throw(a, b, act, Dice.Die(6)) && b.Alive && !S.over) Drag(a, b);
                    break;
                case Act.MorsoAffamato:
                    Throw(a, b, act, Dice.Die(b.hp < b.maxHp ? 12 : 8));
                    break;
                case Act.Ronzio:
                    var hums = !Resists(b);
                    Announce(a, b, act, hums, hums ? $"Un ronzio riempie la testa di {b.name}." : $"{b.name} scuote la testa e il ronzio passa.");
                    if (!hums) break;
                    b.dazed = true;
                    Hurt(b, Dice.Die(6) + Marked(a, b));
                    break;
                case Act.Seta:
                    a.silk = true;
                    Announce(a, a, act, true, $"La seta avvolge {a.name}: colpirlo è più difficile.");
                    Mark(a, "Seta");
                    break;
                case Act.Voce:
                    var turns = !Resists(b);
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
                        Hurt(f, (Resists(f) ? blow / 2 : blow) + Marked(a, f));
                    }
                    break;
                case Act.TreNodi:
                    var three = Knotted(a).ToList();
                    Announce(a, three[0], act, true, "Tre fili partono insieme, e ognuno cerca un polso.");
                    foreach (var f in three)
                    {
                        var held = !Resists(f);
                        if (held) f.knots = 3;
                        Mark(f, held ? "Annodato" : "Resiste");
                    }
                    break;
                case Act.FiloVivo:
                    if (!Throw(a, b, act, Dice.Die(8) + Dice.Die(8)) || !b.Alive || S.over) break;
                    a.tied = b.id;
                    a.tiedNow = true;
                    Mark(b, "Legato");
                    break;
                case Act.Strappo:
                    Announce(a, b, act, true, $"{a.name} dà uno strappo al filo.");
                    Hurt(b, Dice.Die(8) + Marked(a, b));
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
        private bool Throw(Fighter a, Fighter b, Act act, int damage)
        {
            var hit = Dice.NextDouble() < OddsFor(a, b, act).Chance;
            damage += Marked(a, b);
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
            var (at, falls) = PullEnd(a, b);
            if (at.To(b.At) < 0.05f) return;
            var e = Tell(FightEventKind.Trascina, a, b);
            e.Text = falls ? $"{b.name} precipita giù!" : $"Il filo trascina {b.name}.";
            Shove(b, at, falls, e);
        }

        /// <summary>Sposta qualcuno di peso: può cadere nella fossa o finire in una ragnatela.</summary>
        private void Shove(Fighter b, Spot at, bool falls, FightEvent e)
        {
            e.Path = new List<Spot> { b.At, at };
            b.MoveTo(at);
            if (falls)
            {
                b.hp = 0;
                Tell(FightEventKind.Precipita, b);
                Fallen(b);
            }
            else if (!b.pacted && !b.stuck && InWeb(at)) Catch(b);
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

        // ---------------------------------------------------------------- in automatico

        /// <summary>Quanto vale una carica: una magia si lancia solo se rende almeno questo più di un trucchetto.</summary>
        private const double ChargeWorth = 2.5;

        /// <summary>Quello che si può lanciare e basta, senza pensare a dove mettersi. Rende vero se ha usato l'azione bonus.</summary>
        private void AutoBonus(Fighter a, bool fleeing)
        {
            bool Can(Act act) => S.bonus && (a.Knows(act) || act == Act.Strappo) && WhyNot(act) == null;
            void Do(Act act, Fighter b)
            {
                S.bonus = false;
                Cast(a, b, act);
            }
            int Near(float r) => FoesOf(a).Count(f => f.At.To(a.At) < r);
            if (Can(Act.Strappo)) Do(Act.Strappo, Find(a.tied));
            else if (Can(Act.Bozzolo) && a.shell <= 0 && Near(5) >= 2) Do(Act.Bozzolo, a);
            else if (Can(Act.Marchio) && !S.fighters.Any(f => f.marked) && TargetsOf(Act.Marchio).Any(b => b.hp >= 8))
                Do(Act.Marchio, TargetsOf(Act.Marchio).Where(b => b.hp >= 8).OrderBy(b => a.At.To(b.At)).First());
            else if (Can(Act.Voce) && fleeing && TargetsOf(Act.Voce).Any(b => b.reaction && !b.stuck && a.At.To(b.At) < Reach))
                Do(Act.Voce, TargetsOf(Act.Voce).First(b => b.reaction && !b.stuck && a.At.To(b.At) < Reach));
            else if (Can(Act.Seta) && Near(7) > 0) Do(Act.Seta, a);
        }

        /// <summary>
        /// L'azione migliore da dove si trova: danni probabili, più i turni tolti ai nemici, meno il valore della carica.
        /// Senza poteri nuovi resta la Deflagrazione sul più malconcio.
        /// </summary>
        private void AutoAction(Fighter a)
        {
            double best = 0;
            Action go = null;
            void Consider(double vote, Action what)
            {
                if (vote <= best) return;
                best = vote;
                go = what;
            }
            double Blow(Fighter b, Act act, double average)
            {
                if (b.marked) average += 3.5;
                var p = OddsFor(a, b, act).Chance;
                return p * (Math.Min(average, b.hp) + (average >= b.hp ? 3 : 0));
            }
            void Each(Act act, Func<Fighter, double> vote)
            {
                if (act != Act.Deflagrazione && !a.Knows(act) || WhyNot(act) != null) return;
                foreach (var b in TargetsOf(act)) Consider(vote(b) - (Spells.Find(act)?.Cantrip == false ? ChargeWorth : 0), () =>
                {
                    if (act == Act.Deflagrazione) Bolt(a, b);
                    else Cast(a, b, act);
                });
            }
            Each(Act.Deflagrazione, b => Blow(b, Act.Deflagrazione, 5.5) + 0.01 * (100 - b.hp) / 100);
            Each(Act.MorsoAffamato, b => Blow(b, Act.MorsoAffamato, b.hp < b.maxHp ? 6.5 : 4.5));
            Each(Act.Ronzio, b => Blow(b, Act.Ronzio, 3.5));
            Each(Act.FiloCheTira, b =>
            {
                var (at, falls) = PullEnd(a, b);
                return Blow(b, Act.FiloCheTira, 3.5) + OddsFor(a, b, Act.FiloCheTira).Chance * (falls ? b.hp : !b.stuck && InWeb(at) ? 5 : 0);
            });
            Each(Act.FiloVivo, b => Blow(b, Act.FiloVivo, 9) + (b.hp > 9 ? 4 : 0));
            Each(Act.OttoZampe, _ => TargetsOf(Act.OttoZampe).Sum(b => Math.Min(b.hp, 5.5) + 1));
            Each(Act.TreNodi, _ => TargetsOf(Act.TreNodi).Count(b => b.knots <= 0) * 2.3);
            if (a.Knows(Act.Ragnatela) && WhyNot(Act.Ragnatela) == null)
            {
                var foes = FoesOf(a).ToList();
                foreach (var one in foes)
                foreach (var two in foes)
                {
                    var at = one.At.Toward(two.At, 0.5f);
                    if (!CanWeaveAt(at)) continue;
                    var vote = Living.Where(f => !f.pacted && !f.stuck && f.At.To(at) < WebRadius).Sum(f => f.mine ? -8 : 5.5) - ChargeWorth;
                    Consider(vote, () =>
                    {
                        a.charges--;
                        Spin(a, at);
                    });
                }
            }
            if (go == null) return;
            S.action = false;
            go();
        }
    }
}
