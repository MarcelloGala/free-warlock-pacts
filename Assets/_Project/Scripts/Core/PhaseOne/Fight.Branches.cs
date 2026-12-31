using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un pezzo di terreno dove sta succedendo qualcosa: il buio o le lame. Svanisce dopo qualche turno di chi l'ha fatto.</summary>
    [Serializable]
    public sealed class Zone
    {
        public string act;
        public float x, d;
        public int turns;

        /// <summary>Di chi è, e quanto è difficile resistere: le spine e l'unto dei compagni non danno noia a chi sta dalla loro parte.</summary>
        public bool mine;
        public int hard;

        public Spot At => new Spot(x, d);
        public float Radius => Enum.TryParse(act, out Act a) ? Fight.RadiusOf(a) : Fight.BladesRadius;
    }

    /// <summary>Le magie del livello 3 e gli stati che lasciano: veleno, sonno, paura, buio e il resto.</summary>
    public sealed partial class Fight
    {
        public const float ShadowRadius = 1.8f, BladesRadius = 1.1f;
        /// <summary>9 metri: il Passo nel sogno e il Cambio di posto.</summary>
        public const float LeapRange = 6f;
        /// <summary>6 metri: quanto sposta lo Strattone.</summary>
        public const float TugLength = 4f;
        /// <summary>Quanto è vicino chi sta accanto, per il veleno che passa da uno all'altro.</summary>
        private const float Beside = 2f;
        /// <summary>Da qui in su un colpo fa scattare il Veleno di ritorno.</summary>
        private const int HardBlow = 4;
        private const int PoisonTurns = 3, ZoneTurns = 3, SleepTurns = 3;
        /// <summary>L'id di chi arriva con la Nidiata.</summary>
        private const string Brood = "nidiata";

        public bool InShadow(Spot p) => InZone(Act.TelaOmbra, p);
        private bool InBlades(Spot p) => InZone(Act.LameSeta, p);

        private bool InZone(Act act, Spot p)
        {
            foreach (var z in S.zones)
                if (z.act == act.ToString() && z.At.To(p) < z.Radius) return true;
            return false;
        }

        /// <summary>Chi combatte da solo gira attorno a quello che ha visto nascere, ma se ci sta già dentro deve poterne uscire.</summary>
        private Func<Spot, bool> Shunned(Fighter a)
        {
            var blades = S.zones.Any(z => z.act == Act.LameSeta.ToString()) && !InBlades(a.At);
            var rough = S.zones.Any(z => Rough(z, a)) && !InRough(a, a.At);
            if (S.webs.Count == 0 && !blades && !a.wary && !rough) return null;
            return p => InWoven(p) || a.wary && Arena.InWeb(p) || blades && InBlades(p) || rough && InRough(a, p);
        }

        /// <summary>Ci si può comparire: niente muri e nessuno addosso.</summary>
        private bool Free(Spot p) => Arena.Room.Has(p) && !Arena.Blocked(p) && Living.All(f => f.At.To(p) >= 0.75f);

        /// <summary>Gli stati di qualcuno in poche parole, da tenere scritti sotto il nome.</summary>
        public IEnumerable<string> StatesOf(Fighter f)
        {
            string Turns(string name, int n) => n > 1 ? $"{name} {n}" : name;
            if (CanRise(f)) yield return "a terra";
            if (!f.Alive) yield break;
            if (f.bones) yield return "ossa: niente veleno";
            if (f.hollow) yield return Turns("appeso ai fili", f.strings);
            if (f.fleeing > 0) yield return "in fuga";
            if (f.stuck) yield return "bloccato";
            if (f.burning) yield return "in fiamme";
            if (f.oiled) yield return "unto";
            if (f.poison > 0) yield return Turns("avvelenato", f.poison);
            if (f.asleep > 0) yield return Turns("dorme", f.asleep);
            if (f.scared > 0) yield return "spaventato";
            if (f.marked) yield return "marchiato";
            if (f.sapped) yield return "fiaccato";
            if (f.slowed) yield return "rallentato";
            if (f.prone) yield return "atterrato";
            if (f.knots > 0) yield return "annodato";
            if (f.weak > 0) yield return "debole";
            if (f.haunted > 0) yield return "vede un mostro";
            if (f.posed) yield return "in posa";
            if (f.turned > 0) yield return "manovrato";
            if (f.charmed) yield return "vi vuole bene";
            if (KnottedTo(f) != null) yield return "nodo doppio";
            if (f.shell > 0) yield return "spine " + f.shell;
            if (f.copies > 0) yield return "copie " + f.copies;
            if (f.hidden) yield return "dimenticato";
            if (f.climbing > 0) yield return Turns("in alto", f.climbing);
            foreach (var x in ClassStates(f)) yield return x;
        }

        // ---------------------------------------------------------------- a ogni turno

        /// <summary>Gli stati che si consumano alla fine del turno di chi li ha.</summary>
        private static void Tire(Fighter a)
        {
            if (a.knots > 0) a.knots--;
            if (a.scared > 0) a.scared--;
            if (a.weak > 0) a.weak--;
            Wane(a);
        }

        /// <summary>Quello che dura "tot turni di Fosco".</summary>
        private void Fade(Fighter a)
        {
            if (a.climbing > 0 && --a.climbing == 0) Mark(a, "Scende");
            foreach (var z in S.zones) z.turns--;
            S.zones.RemoveAll(z => z.turns <= 0);
            if (S.knotTurns > 0) S.knotTurns--;
        }

        /// <summary>I danni di inizio turno.</summary>
        private void Suffer(Fighter a)
        {
            if (a.poison > 0)
            {
                a.poison--;
                Mark(a, "Veleno");
                Hurt(a, Dice.Die(6));
            }
            if (!a.pacted && a.Alive && !S.over && InBlades(a.At))
            {
                Mark(a, "Lame");
                Hurt(a, Dice.Die(4) + Dice.Die(4) + Dice.Die(4) + Dice.Die(4));
            }
            if (a.haunted > 0 && a.Alive && !S.over)
            {
                Mark(a, "La cosa");
                Hurt(a, Dice.Die(6) + Dice.Die(6));
            }
            Burn(a);
            if (a.Alive && !S.over) SufferClasses(a);
        }

        /// <summary>Vero se passa il turno a fare altro: dormire, posare, combattere un mostro che non c'è.</summary>
        private bool Loses(Fighter a)
        {
            void Passes(string text) => Tell(FightEventKind.Libero, a).Text = text;
            if (a.asleep > 0)
            {
                Passes($"{a.name} dorme.");
                if (--a.asleep == 0) Wake(a, true);
                return true;
            }
            if (a.still > 0)
            {
                KeepStill(a);
                return true;
            }
            if (a.posed)
            {
                a.posed = false;
                Passes($"{a.name} resta in posa, e perde il turno.");
                return true;
            }
            if (a.haunted > 0)
            {
                a.haunted--;
                Passes($"{a.name} combatte contro qualcosa che vede solo lui.");
                if (a.haunted > 0 && Resists(a, Act.CosaStriscia))
                {
                    a.haunted = 0;
                    Mark(a, "Non c’è niente");
                }
                return true;
            }
            if (!a.charmed) return false;
            Passes($"{a.name} non ha voglia di farvi del male.");
            return true;
        }

        /// <param name="own">Si sveglia alla fine del suo turno perso: la paura deve durare fino a quello dopo.</param>
        private void Wake(Fighter b, bool own)
        {
            b.asleep = 0;
            var afraid = S.fighters.Any(f => f.pacted && f.Alive && f.branch == Spells.Nightmare);
            if (afraid) b.scared = Math.Max(b.scared, own ? 2 : 1);
            Mark(b, afraid ? "Si sveglia, spaventato" : "Si sveglia");
        }

        /// <summary>Ferito, ma vivo: si sveglia, e si ricorda da che parte sta.</summary>
        private void Stir(Fighter b)
        {
            if (b.asleep > 0) Wake(b, false);
            Shake(b);
            if (!b.charmed) return;
            b.charmed = false;
            Mark(b, "Non siete amici");
        }

        // ---------------------------------------------------------------- dentro i colpi

        /// <summary>Il passivo della Vedova.</summary>
        private int Bitter(Fighter a, Fighter b)
        {
            if (a.branch != Spells.Widow || a.fed || !b.stuck && b.poison <= 0) return 0;
            a.fed = true;
            return Dice.Die(6);
        }

        private void Poison(Fighter b)
        {
            if (b.bones)
            {
                Mark(b, "Non ha sangue");
                return;
            }
            if (b.Has(Items.CleanAir))
            {
                Mark(b, "Aria pulita");
                return;
            }
            b.poison = PoisonTurns;
            Mark(b, "Avvelenato");
        }

        /// <summary>Chi colpisce o lancia una magia torna in mente a tutti.</summary>
        private static void Reveal(Fighter a)
        {
            a.hidden = false;
            a.haven = 0;
        }

        /// <summary>Il colpo finisce su una delle copie.</summary>
        private bool Decoy(Fighter a, Fighter b, string before)
        {
            if (b.copies <= 0 || Dice.Range(0, b.copies + 1) == 0) return false;
            b.copies--;
            var e = Tell(FightEventKind.Colpo, a, b);
            e.Text = $"{before}{a.name} colpisce {b.name}. Quello sbagliato.";
            Mark(b, "Copia rotta");
            return true;
        }

        /// <summary>Il Veleno di ritorno: scatta da solo contro i colpi forti, o se può uccidere.</summary>
        private void Retort(Fighter b, Fighter a, int damage)
        {
            if (S.over || !a.Alive || !b.Alive || !b.reaction || b.charges <= 0 || !b.Knows(Act.VelenoRitorno) || b.never.Contains(Act.VelenoRitorno.ToString())) return;
            if (damage < HardBlow && a.hp > 11) return;
            b.reaction = false;
            b.charges--;
            var pain = Dice.Die(10) + Dice.Die(10);
            if (a.bones || Resists(a, Act.VelenoRitorno)) pain /= 2;
            Announce(b, a, Act.VelenoRitorno, true, $"Il sangue di {b.name} non è solo sangue. {a.name} se ne accorge tardi.");
            Hurt(a, Math.Max(1, pain));
        }

        private Fighter KnottedTo(Fighter b) => S.knotTurns <= 0 ? null : b.id == S.knotOne ? Find(S.knotTwo) : b.id == S.knotTwo ? Find(S.knotOne) : null;

        /// <summary>Il passivo del Burattinaio: chi sbatte si fa male, e anche il nemico contro cui sbatte.</summary>
        private void Bump(Fighter a, Fighter b, Fighter into)
        {
            if (a.branch != Spells.Puppeteer || S.over || !b.Alive) return;
            Mark(b, "Sbatte");
            Hurt(b, Dice.Die(6));
            if (into != null && into.Alive && into.mine != a.mine && !S.over) Hurt(into, Dice.Die(6));
        }

        // ---------------------------------------------------------------- magie su un punto

        private void Leap(Fighter a, Spot at)
        {
            var e = Tell(FightEventKind.Balza, a);
            e.Path = new List<Spot> { at };
            e.Text = $"{a.name} fa un passo nel sogno, ed esce da un’altra parte.";
            a.MoveTo(at);
        }

        private void Spread(Fighter a, Act act, Spot at)
        {
            S.zones.Add(new Zone { act = act.ToString(), x = at.X, d = at.D, turns = ZoneTurns });
            var e = Tell(FightEventKind.Ragnatela, a);
            e.Act = act;
            e.Path = new List<Spot> { at };
            e.Text = act == Act.TelaOmbra ? "Una tela nera si apre, e dentro non si vede più niente." : "Fili sottili si tendono nell’aria. Luccicano, e tagliano.";
        }

        // ---------------------------------------------------------------- Strattone e Cambio di posto

        /// <summary>Dove arriva davvero chi viene strattonato verso <paramref name="to"/>.</summary>
        public (Spot at, bool falls) TugEnd(Fighter b, Spot to) => SlideEnd(b, to, 1, Math.Min(TugLength, b.At.To(to)));

        /// <summary>Lo Strattone: prima chi, poi dove.</summary>
        public List<FightEvent> Tug(string targetId, Spot to) => Collect(() =>
        {
            var b = Find(targetId);
            if (WhyNot(Act.Strattone) != null || b == null || !TargetsOf(Act.Strattone).Contains(b)) return;
            S.action = false;
            CastTug(Current, b, to);
        });

        private void CastTug(Fighter a, Fighter b, Spot to)
        {
            a.charges--;
            var moved = !Resists(b, Act.Strattone);
            Announce(a, b, Act.Strattone, moved, moved ? $"I fili prendono {b.name}." : $"{b.name} strappa i fili prima che si tendano.");
            Reveal(a);
            if (!moved) return;
            Send(a, b, to, TugLength, Act.Strattone);
        }

        /// <summary>I fili lo portano verso un punto: può sbattere, finire in una tela o di sotto.</summary>
        private void Send(Fighter a, Fighter b, Spot to, float length, Act act)
        {
            var (at, falls, bumps, into) = Slide(b, to, 1, Math.Min(length, b.At.To(to)));
            // Chi era impigliato viene strappato via con la tela.
            if (!falls && !InWeb(at)) b.stuck = false;
            // Buttarlo di sotto è un'altra cosa: sul bordo può ancora aggrapparsi.
            var clings = falls && Resists(b, act);
            if (clings) (at, falls) = (Brink(b, at), false);
            var e = Tell(FightEventKind.Trascina, a, b);
            e.Text = falls ? $"{b.name} precipita giù!" : clings ? $"{b.name} si aggrappa al bordo." : $"{b.name} vola dove dici tu.";
            Shove(b, at, falls, e);
            if (bumps) Bump(a, b, into);
        }

        /// <summary>L'ultimo punto dove si sta in piedi, andando verso <paramref name="pit"/>.</summary>
        private Spot Brink(Fighter b, Spot pit)
        {
            var at = b.At;
            for (var t = 0.05f; t < 1; t += 0.05f)
            {
                var p = b.At.Toward(pit, t);
                if (Arena.Blocked(p)) break;
                at = p;
            }
            return at;
        }

        private void Swap(Fighter a, Fighter b)
        {
            var gives = b.mine == a.mine || !Resists(b, Act.CambioPosto);
            Announce(a, b, Act.CambioPosto, gives, gives ? $"{a.name} e {b.name} si scambiano di posto." : $"{b.name} resta dov’è.");
            if (!gives) return;
            Spot here = a.At, there = b.At;
            a.MoveTo(there);
            b.MoveTo(here);
            Tell(FightEventKind.Balza, a).Path = new List<Spot> { there };
            Tell(FightEventKind.Balza, b).Path = new List<Spot> { here };
            if (!InWeb(here)) b.stuck = false;
            else if (Snares(b, here)) Catch(b);
        }

        // ---------------------------------------------------------------- le altre

        private void AffectDeep(Fighter a, Fighter b, Act act)
        {
            // Quasi tutte vanno così: tira per resistere, e se no gli resta addosso uno stato.
            bool Takes(string yes, string no)
            {
                var ok = !Resists(b, act);
                Announce(a, b, act, ok, ok ? yes : no);
                return ok;
            }
            switch (act)
            {
                case Act.ZampeRagno:
                    a.climbing = 3;
                    Announce(a, a, act, true, $"{a.name} sale su un filo, e si appende a guardare.");
                    Mark(a, "In alto");
                    break;
                case Act.ColpisciLui:
                    if (!Takes($"«Lui.» {b.name} si gira verso chi ha accanto.", $"{b.name} sa ancora con chi ce l’ha.")) break;
                    b.turned = 2;
                    Mark(b, "Manovrato");
                    break;
                case Act.CambioPosto:
                    Swap(a, b);
                    break;
                case Act.NodoDoppio:
                    var other = FoesOf(a).Where(f => f != b).OrderBy(f => f.At.To(b.At)).First();
                    S.knotOne = b.id;
                    S.knotTwo = other.id;
                    S.knotTurns = 3;
                    Announce(a, b, act, true, $"Un filo solo per {b.name} e {other.name}. Quello che fa male a uno, lo sente l’altro.");
                    Mark(b, "Nodo");
                    Mark(other, "Nodo");
                    break;
                case Act.InPosa:
                    if (!Takes($"{b.name} resta con il braccio alzato. Bellissimo.", $"{b.name} non è portato per le statue.")) break;
                    b.posed = true;
                    Mark(b, "In posa");
                    break;
                case Act.MorsoVedova:
                    if (Throw(a, b, act, 2, 8) && b.Alive && !S.over) Poison(b);
                    break;
                case Act.UltimaGoccia:
                    var left = b.poison;
                    b.poison = 0;
                    Announce(a, b, act, true, $"Tutto il veleno di {b.name} arriva insieme.");
                    var near = FoesOf(a).Where(f => f != b && f.At.To(b.At) <= Beside).ToList();
                    var pain = 0;
                    for (var i = 0; i < left; i++) pain += Dice.Die(6);
                    Hurt(b, pain);
                    foreach (var f in near)
                        if (f.Alive && !S.over) Poison(f);
                    break;
                case Act.Nidiata:
                    Announce(a, a, act, true, $"Qualcosa esce dalla manica di {a.name}. Continua a uscire per un po’.");
                    var spider = Bestiary.Spider();
                    spider.MoveTo(Field(a, 3).Best((p, cost) => p.To(a.At) < 0.8f || InWeb(p) ? -9 : -cost));
                    S.fighters.RemoveAll(f => f.id == Brood);
                    S.fighters.Insert(S.fighters.IndexOf(a) + 1, spider);
                    S.turn = S.fighters.IndexOf(a);
                    var e = Tell(FightEventKind.Arriva, spider);
                    e.Path = new List<Spot> { spider.At };
                    break;
                case Act.SanguePesante:
                    if (!Takes($"Il braccio di {b.name} pesa come un morto.", $"{b.name} si scrolla di dosso il torpore.")) break;
                    b.weak = 3;
                    Mark(b, "Debole");
                    break;
                case Act.NinnaNanna:
                    if (!Takes($"{b.name} sbadiglia, e non finisce di sbadigliare.", $"{b.name} si dà uno schiaffo e resta sveglio.")) break;
                    b.asleep = SleepTurns;
                    Mark(b, "Dorme");
                    break;
                case Act.GuardaDietro:
                    if (!Takes($"{b.name} si volta. Quello che vede non gli piace.", $"{b.name} non si volta. Sa come finiscono queste cose.")) break;
                    b.scared = 2;
                    Mark(b, "Spaventato");
                    break;
                case Act.Doppi:
                    a.copies = 3;
                    Announce(a, a, act, true, $"Adesso ci sono quattro {a.name}. Hanno paura tutti e quattro.");
                    Mark(a, "3 copie");
                    break;
                case Act.CosaStriscia:
                    if (!Takes($"{b.name} vede qualcosa strisciare. Ha troppe zampe, e lo conosce.", $"{b.name} guarda bene: non c’è niente.")) break;
                    b.haunted = 3;
                    Mark(b, "Vede un mostro");
                    break;
                case Act.FacciaAmica:
                    if (!Takes($"{b.name} abbassa l’arma. Gli ricordi qualcuno.", $"{b.name} non ha amici con quella faccia.")) break;
                    b.charmed = true;
                    Mark(b, "Vi vuole bene");
                    CheckEnd();
                    break;
                case Act.BurattinoVuoto:
                    Hang(a, b);
                    break;
                case Act.BacioAmaro:
                    Kiss(a, b);
                    break;
                case Act.StessoIncubo:
                    Dread(a);
                    break;
                case Act.NessunoRicorda:
                    a.hidden = true;
                    Announce(a, a, act, true, $"Tutti guardano {a.name}, e nessuno sa più chi sia.");
                    Mark(a, "Dimenticato");
                    break;
            }
        }
    }
}
