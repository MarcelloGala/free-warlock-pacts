using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le magie in automatico: ogni mossa possibile prende un voto, e si fa la migliore.</summary>
    public sealed partial class Fight
    {
        /// <summary>Quanto vale una carica: una magia si lancia solo se rende almeno questo più di un trucchetto.</summary>
        private const double ChargeWorth = 2.5;
        /// <summary>Quanto vale in più l'ultima, se conviene tenerla da parte.</summary>
        private const double LastWorth = 14;

        /// <summary>L'ultima carica resta in tasca se c'è una magia da spezzare in arrivo, o se tra poco ci sarà un caduto da appendere ai fili.</summary>
        private bool Saves(Fighter a) => a.charges == 1
            && (a.Knows(Act.TagliaFilo) && !a.never.Contains(Act.TagliaFilo.ToString()) && FoesOf(a).Any(f => f.calls > 0 || f.stone > 0 && f.stoneKind == (int)Relic.Ending.Give)
                || a.Knows(Act.BurattinoVuoto) && Allowed(a, Act.BurattinoVuoto) && FoesOf(a).Count() > 2 && !S.fighters.Any(f => f.hollow));

        /// <summary>Dalla parte della Vedova: fino a dove si spinge un fifone per mordere chi non può rispondere.</summary>
        private const float Bravery = 0.45f;

        /// <summary>Un nemico forte: ha più vita di Fosco intero.</summary>
        private static bool Strong(Fighter a, Fighter b) => b.maxHp > a.maxHp;

        /// <summary>Se le abitudini scelte dal giocatore permettono di lanciarla, su <paramref name="b"/> o in generale.</summary>
        private bool Allowed(Fighter a, Act act, Fighter b = null)
        {
            var id = act.ToString();
            if (a.never.Contains(id)) return false;
            return !a.strongOnly.Contains(id) || (b != null ? Strong(a, b) : FoesOf(a).Any(f => Strong(a, f)));
        }

        /// <summary>Quanto fa male in un turno, a occhio: è quello che si risparmia fermandolo.</summary>
        private static double Threat(Fighter b) => b.Absent || b.stuck ? 0 : (Math.Max(1, b.damageDice) * (b.damageDie + 1) / 2.0 + b.damageBonus) * (1 + b.extraBlows) * 0.6 / (b.weak > 0 ? 2 : 1);

        /// <summary>Chi dorme o è diventato amico si lascia stare, finché c'è altro da fare.</summary>
        private static bool Spared(Fighter b) => b.asleep > 0 || b.charmed || b.still > 0 && b.stillBy == nameof(Act.TramaIpnotica);

        /// <summary>Sta male e gli sono quasi addosso: meglio farsi dimenticare che bere.</summary>
        private bool Vanishes(Fighter a) => S.bonus && a.hp < a.maxHp * 0.6f && a.Knows(Act.NessunoRicorda) && WhyNot(Act.NessunoRicorda) == null && Allowed(a, Act.NessunoRicorda)
            && FoesOf(a).Any(f => !f.Absent && f.At.To(a.At) < 6);

        /// <summary>Quello che si può lanciare e basta, senza pensare a dove mettersi.</summary>
        private void AutoBonus(Fighter a, bool fleeing)
        {
            var saves = Saves(a) && a.hp > a.maxHp * 0.4f;
            bool Can(Act act) => S.bonus && (!saves || act == Act.Strappo || Spells.Find(act).Cantrip) && (a.Knows(act) || act == Act.Strappo) && WhyNot(act) == null && Allowed(a, act);
            void Do(Act act, Fighter b)
            {
                S.bonus = false;
                Cast(a, b, act);
            }
            int Near(float r) => FoesOf(a).Count(f => !f.Absent && f.At.To(a.At) < r);
            Fighter Best(Act act, Func<Fighter, double> vote)
            {
                if (!Can(act)) return null;
                return TargetsOf(act).Where(b => Allowed(a, act, b)).Select(b => (b, v: vote(b))).Where(o => o.v > 0).OrderByDescending(o => o.v).Select(o => o.b).FirstOrDefault();
            }

            if (Can(Act.Strappo))
            {
                Do(Act.Strappo, Find(a.tied));
                return;
            }
            var weak = a.hp < a.maxHp * 0.45f;
            // Le difese: se ne ha uno quasi addosso, o se le ha già prese e si stanno avvicinando.
            var pressed = Near(3.5f) >= 1 || a.hp < a.maxHp * 0.7f && Near(7) >= 1;
            var friends = Living.Where(f => f.mine && f != a).ToList();
            var drop = Best(Act.UltimaGoccia, b => b.poison * 3.5 >= b.hp ? 20 : FoesOf(a).Count(f => f != b && f.poison <= 0 && f.At.To(b.At) <= Beside) * 6 + b.poison - 3);
            if (drop != null) Do(Act.UltimaGoccia, drop);
            else if (Vanishes(a)) Do(Act.NessunoRicorda, a);
            else if (fleeing && Can(Act.PassoSogno) && Escape(a) is Spot away)
            {
                S.bonus = false;
                CastAt(a, Act.PassoSogno, away);
            }
            else if (Best(Act.CambioPosto, b => SwapWorth(a, b, weak)) is Fighter partner) Do(Act.CambioPosto, partner);
            else if (Can(Act.Doppi) && pressed) Do(Act.Doppi, a);
            else if (Can(Act.ZampeRagno) && pressed) Do(Act.ZampeRagno, a);
            else if (Best(Act.GuardaDietro, b => b.Absent || b.stuck || b.scared > 0 || b.At.To(a.At) > 5 ? 0 : Threat(b) - 3) is Fighter bully) Do(Act.GuardaDietro, bully);
            else if (Can(Act.Bozzolo) && a.shell <= 0 && Near(5) >= 2) Do(Act.Bozzolo, a);
            else if (!S.fighters.Any(f => f.marked) && Best(Act.Marchio, b => b.hp >= 8 && !Spared(b) ? 100 - a.At.To(b.At) : 0) is Fighter prey) Do(Act.Marchio, prey);
            else if (fleeing && Best(Act.Voce, b => b.reaction && !b.stuck && !b.Absent && a.At.To(b.At) < Reach ? 1 : 0) is Fighter watcher) Do(Act.Voce, watcher);
            else if (Can(Act.Seta) && Near(7) > 0) Do(Act.Seta, a);
        }

        /// <summary>Il punto più lontano da tutti dove può arrivare con un passo nel sogno; in alto è meglio.</summary>
        private Spot? Escape(Fighter a)
        {
            Spot? best = null;
            var most = 0f;
            for (var ring = 1; ring <= 3; ring++)
            for (var i = 0; i < 16; i++)
            {
                var turn = i * Math.PI / 8;
                var r = LeapRange * ring / 3 - 0.05f;
                var p = new Spot(a.x + (float)Math.Cos(turn) * r, a.d + (float)Math.Sin(turn) * r);
                if (!Free(p)) continue;
                var vote = FoesOf(a).Where(f => !f.Absent).Select(f => f.At.To(p)).DefaultIfEmpty(0).Min() + (Arena.Height(p) > 0.4f ? 2 : 0);
                if (vote <= most) continue;
                most = vote;
                best = p;
            }
            return best;
        }

        private double SwapWorth(Fighter a, Fighter b, bool weak)
        {
            int Around(Fighter f) => FoesOf(a).Count(e => !e.Absent && e.At.To(f.At) < Reach + 0.3f);
            // Un nemico nella ragnatela, al posto di Fosco che ci cammina.
            if (!b.mine) return !b.Absent && Snares(b, a.At) && !InWeb(b.At) ? Threat(b) : 0;
            // Lui sta male e qualcuno lo picchia: ci va chi sa prenderle.
            if (weak && Around(a) > Around(b) && b.hp > a.hp) return 5;
            // Oppure è il compagno che sta per cadere, e Fosco è intero.
            return a.hp > a.maxHp * 0.7f && b.hp < b.maxHp * 0.3f && Around(b) > 0 && Around(a) == 0 ? 4 : 0;
        }

        /// <summary>
        /// L'azione migliore da dove si trova: danni probabili, più i turni tolti ai nemici, meno il valore della carica.
        /// Senza poteri nuovi resta la Deflagrazione sul più malconcio.
        /// </summary>
        private void AutoAction(Fighter a)
        {
            var worth = ChargeWorth + (Saves(a) ? LastWorth : 0);
            double best = 0;
            Action go = null;
            var foes = FoesOf(a).ToList();
            var busy = foes.Any(f => !Spared(f));
            void Consider(double vote, Action what)
            {
                if (vote <= best) return;
                best = vote;
                go = what;
            }
            double Blow(Fighter b, Act act, double average)
            {
                if (busy && Spared(b)) return 0;
                if (b.marked) average += 3.5;
                if (a.branch == Spells.Widow && !a.fed && (b.stuck || b.poison > 0)) average += 3.5;
                var p = OddsFor(a, b, act).Chance;
                return p * (Math.Min(average, b.hp) + (average >= b.hp ? 3 : 0) + (KnottedTo(b)?.Alive == true ? average / 2 : 0));
            }
            void Each(Act act, Func<Fighter, double> vote)
            {
                if (act != Act.Deflagrazione && !a.Knows(act) || WhyNot(act) != null) return;
                foreach (var b in TargetsOf(act))
                    if (Allowed(a, act, TakesAll(act) ? null : b))
                        Consider(vote(b) - (Spells.Find(act)?.Cantrip == false ? act == Act.BurattinoVuoto || act == Act.StessoIncubo ? ChargeWorth : worth : 0), () =>
                        {
                            if (act == Act.Deflagrazione) Blasts(b);
                            else Cast(a, b, act);
                        });
            }
            void EachSpot(Act act, IEnumerable<Spot> spots, Func<Spot, double> vote)
            {
                if (!a.Knows(act) || WhyNot(act) != null || !Allowed(a, act)) return;
                foreach (var at in spots)
                    if (CanUseAt(act, at)) Consider(vote(at) - worth, () => CastAt(a, act, at));
            }
            double Odds(Fighter b, Act act) => OddsFor(a, b, act).Chance;
            // Il primo colpo a chi conviene di più; caduto lui, gli altri vanno a chi resta.
            void Blasts(Fighter b)
            {
                for (var i = 0; i < a.blasts && b != null && !S.over; i++)
                {
                    Bolt(a, b);
                    b = TargetsOf(Act.Deflagrazione).OrderByDescending(f => Blow(f, Act.Deflagrazione, 5.5 + a.art)).ThenBy(f => f.hp).FirstOrDefault();
                }
            }

            Each(Act.Deflagrazione, b => Blow(b, Act.Deflagrazione, 5.5) * a.blasts + 0.01 * (100 - b.hp) / 100);
            Each(Act.MorsoAffamato, b => Blow(b, Act.MorsoAffamato, b.hp < b.maxHp ? 6.5 : 4.5));
            Each(Act.Ronzio, b => Blow(b, Act.Ronzio, 3.5));
            Each(Act.FiloCheTira, b =>
            {
                var (at, falls) = PullEnd(a, b);
                return Blow(b, Act.FiloCheTira, 3.5) + Odds(b, Act.FiloCheTira) * (falls ? b.hp : Snares(b, at) ? 5 : 0);
            });
            // La Vedova le cariche le spende meglio mordendo.
            Each(Act.FiloVivo, b => Blow(b, Act.FiloVivo, 9) + (b.hp > 9 && !(busy && Spared(b)) ? a.branch == Spells.Widow ? -1 : 4 : 0));
            Each(Act.OttoZampe, _ => TargetsOf(Act.OttoZampe).Sum(b => Math.Min(b.hp, 5.5) + 1));
            Each(Act.TreNodi, _ => TargetsOf(Act.TreNodi).Count(b => b.knots <= 0 && !b.Absent) * 2.3);
            var between = foes.SelectMany(one => foes.Select(two => one.At.Toward(two.At, 0.5f))).ToList();
            EachSpot(Act.Ragnatela, between, at => Living.Where(f => !f.pacted && !f.stuck && !f.snared && !f.Has(Items.SpiderStep) && !f.Has(Items.Trail) && !f.Absent && f.At.To(at) < WebRadius).Sum(f => f.mine ? -8 : 5.5));

            if (a.branch.Length > 0 || a.spells.Count > 3 || a.Reads)
            {
                // Chi è già fermo o quasi morto non merita una carica.
                double Stop(Fighter b) => b.stuck || b.Absent || b.hp <= 5 ? 0 : Math.Max(3, Threat(b));
                var allies = Living.Where(f => f.mine && f != a).ToList();
                EachSpot(Act.TelaOmbra, new[] { a.At }.Concat(allies.Select(f => f.At.Toward(a.At, 0.5f))), at => S.zones.Any(z => z.act == Act.TelaOmbra.ToString()) ? 0
                    : foes.Where(f => f.At.To(at) < 8).Sum(Threat) * 0.3 * Living.Count(f => f.mine && f.At.To(at) < ShadowRadius));
                EachSpot(Act.LameSeta, foes.Select(f => f.At), at => InBlades(at) ? 0
                    : Living.Where(f => !f.pacted && f.At.To(at) < BladesRadius).Sum(f => f.mine ? -12 : Spared(f) && busy ? -4 : Math.Min(f.hp, 10) * (f.stuck || f.posed || f.haunted > 0 ? 1.2 : 0.7)));
                if (a.Knows(Act.Strattone) && WhyNot(Act.Strattone) == null)
                    foreach (var b in TargetsOf(Act.Strattone).Where(b => Allowed(a, Act.Strattone, b)))
                    foreach (var to in TugSpots(b))
                        Consider(Odds(b, Act.Strattone) * TugWorth(a, b, to) * 1.3 - worth, () => CastTug(a, b, to));
                Each(Act.ColpisciLui, b =>
                {
                    var near = Living.Where(f => f != b).OrderBy(f => f.At.To(b.At)).First();
                    return b.stuck || b.Absent || b.turned > 0 || near.mine ? 0 : Odds(b, act: Act.ColpisciLui) * Threat(b) * 3;
                });
                Each(Act.NodoDoppio, b => S.knotTurns > 0 || Spared(b) ? 0 : 9 - b.hp * 0.03);
                Each(Act.InPosa, b => Odds(b, Act.InPosa) * (Stop(b) + (allies.Any(f => f.At.To(b.At) < f.speed + Reach) ? 9 : 0)));
                Each(Act.MorsoVedova, b => Blow(b, Act.MorsoVedova, 9) + (b.bones ? 0 : 1) * Odds(b, Act.MorsoVedova) * Math.Min(Math.Max(0, b.hp - 9), 9 - b.poison * 3));
                if (S.round <= 4) Consider(a.Knows(Act.Nidiata) && WhyNot(Act.Nidiata) == null && Allowed(a, Act.Nidiata) ? 10 - worth : 0, () => Cast(a, a, Act.Nidiata));
                Each(Act.SanguePesante, b => b.weak > 0 || b.hp < b.maxHp / 2 ? 0 : Odds(b, Act.SanguePesante) * Stop(b) * (b.poison > 0 ? 1.4 : 0.9));
                Each(Act.NinnaNanna, b => Odds(b, Act.NinnaNanna) * Stop(b) * (foes.Count(f => !Spared(f)) > 1 ? 3.6 : 2.7));
                Each(Act.CosaStriscia, b => Odds(b, Act.CosaStriscia) * (Math.Min(b.hp, 16) + Stop(b) * 2.2));
                Each(Act.BacioAmaro, b => Blow(b, Act.BacioAmaro, 10.5) + Odds(b, Act.BacioAmaro) * Math.Min(a.maxHp - a.hp, b.poison > 0 ? 10.5 : 5) * (a.hp < a.maxHp / 2 ? 1.2 : 0.6));
                EachSpot(Act.Teatrino, foes.Select(f => f.At).Concat(between).Concat(Traps()), at => Staged(a, at).Sum(b => Odds(b, Act.Teatrino) * TugWorth(a, b, at, Act.Teatrino)) * 1.2);
                if (foes.Count > 1) Each(Act.BurattinoVuoto, b => (((b.damageDie + 1) / 2.0 + b.damageBonus) * (1 + b.extraBlows) * 0.6 + 3) * 2.2);
                if (foes.Count(f => !Spared(f)) >= 2) Each(Act.StessoIncubo, _ => TargetsOf(Act.StessoIncubo).Where(b => !b.stuck && !b.Absent && b.scared <= 0).Sum(b => Odds(b, Act.StessoIncubo) * Threat(b) * 2.6));
                Each(Act.FacciaAmica, b => Odds(b, Act.FacciaAmica) * (b.charmed ? 0 : b.hp * 0.9));
            }
            if (go == null) return;
            S.action = false;
            go();
        }

        /// <summary>I punti da provare con lo Strattone: tutto intorno, contro gli altri nemici, e nella fossa.</summary>
        private IEnumerable<Spot> TugSpots(Fighter b)
        {
            for (var i = 0; i < 16; i++) yield return new Spot(b.x + (float)Math.Cos(i * Math.PI / 8) * TugLength, b.d + (float)Math.Sin(i * Math.PI / 8) * TugLength);
            foreach (var f in Living)
                if (f != b && f.mine == b.mine && f.At.To(b.At) <= TugLength) yield return f.At;
            foreach (var p in Traps()) yield return p;
        }

        /// <summary>Dove è bello mandare un nemico: ragnatele e fossa.</summary>
        private IEnumerable<Spot> Traps()
        {
            foreach (var w in S.webs) yield return new Spot(w.x, w.d);
            yield return Arena.Web.At;
            yield return new Spot((Arena.Pit.X0 + Arena.Pit.X1) / 2, (Arena.Pit.D0 + Arena.Pit.D1) / 2);
        }

        private double TugWorth(Fighter a, Fighter b, Spot to, Act act = Act.Strattone)
        {
            var (at, falls, bumps, into) = Slide(b, to, 1, Math.Min(act == Act.Teatrino ? StageLength : TugLength, b.At.To(to)));
            if (falls) return (b.hp + 4) * OddsFor(a, b, act).Chance;
            var vote = 0.0;
            if (bumps && a.branch == Spells.Puppeteer) vote += Math.Min(b.hp, 3.5) + (into != null && into.mine == b.mine ? Math.Min(into.hp, 3.5) : 0);
            if (Snares(b, at)) vote += Math.Max(5.5, Threat(b));
            if (InBlades(at)) vote += 5;
            // Se era addosso a qualcuno e adesso è troppo lontano per tornare, il turno lo perde.
            var nearest = Living.Where(f => f.mine != b.mine).Select(f => f.At.To(at)).Min();
            return vote + (nearest > b.speed + Reach ? Threat(b) * 0.8 : 0);
        }

        /// <summary>La Vedova si avvicina a mordere solo chi non può rispondere, o se è ancora abbastanza intera. Rende la strada, o null.</summary>
        private List<Spot> PathToBite(Fighter a)
        {
            if (!a.Knows(Act.MorsoVedova) || a.charges <= 0 || !S.action || !Allowed(a, Act.MorsoVedova) || TargetsOf(Act.MorsoVedova).Any()) return null;
            var brave = a.hp > a.maxHp * (1 - Bravery);
            var field = Field();
            foreach (var b in FoesOf(a).Where(b => !Spared(b) && b.poison <= 0 && Allowed(a, Act.MorsoVedova, b) && (b.stuck || b.Absent || brave && b.hp > 9)).OrderByDescending(b => b.stuck).ThenBy(b => a.At.To(b.At)))
            {
                // In mezzo a più nemici no: è pur sempre Fosco.
                var to = field.Best((p, cost) => p.To(b.At) > Reach - 0.1f ? -99 : -cost - 3 * FoesOf(a).Count(f => f != b && !f.stuck && !f.Absent && f.At.To(p) < Reach + 0.5f));
                if (to.To(b.At) <= Reach - 0.05f) return field.PathTo(to);
            }
            return null;
        }
    }
}
