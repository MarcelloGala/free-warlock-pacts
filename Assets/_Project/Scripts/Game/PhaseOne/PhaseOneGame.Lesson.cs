#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Le notti in cui Fosco impara: il sogno, la scelta dei poteri o del ramo, la prova.</summary>
    public sealed partial class PhaseOneGame
    {
        private string Rises => $"Ha abbastanza esperienza: adesso è al livello {State.level}, con {State.MaxHp} punti vita.";
        private string Friends => State.WithNello ? $" Anche {Cast.Name(Cast.Ottavia)} e {Cast.Name(Cast.Nello)} sono più forti." : $" Anche {Cast.Name(Cast.Ottavia)} è più forte.";

        private IEnumerator SecondNight()
        {
            yield return Curtain(true);
            if (State.line == 0) yield return Tell("Quella notte Fosco si addormenta con gli stivali ai piedi. Tu lo aspettavi.", Rises);
            yield return DreamPlace();
            yield return Talk(() => Lesson.Night(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            });
            State.GoTo(Steps.Poteri);
        }

        /// <summary>Fosco davanti alla tela, a sipario aperto.</summary>
        private IEnumerator DreamPlace()
        {
            Enter("sogno");
            ClearFigures();
            AddFosco(new Spot(0, 0.6f), 1);
            Look(Shot.Scene, 0, 0.4f, 0, true);
            yield return Curtain(false);
        }

        private IEnumerator ChoosePowers()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            var cantrip = Spells.Cantrips.FirstOrDefault(s => State.spells.Contains(s.Act.ToString()));
            var spell = Spells.Common.FirstOrDefault(s => State.spells.Contains(s.Act.ToString()));
            var done = false;
            void Show()
            {
                IEnumerable<PhaseOneView.PowerCard> Cards(Spell[] all, Spell chosen, System.Action<Spell> pick) => all.Select(s => new PhaseOneView.PowerCard
                {
                    Name = s.Name, Cost = s.Cost, Text = s.Text, On = s == chosen, Go = () =>
                    {
                        pick(s);
                        Show();
                    }
                });
                _view.ShowPowers($"Livello {State.level}: cosa gli insegni?", $"{Spells.Web.Name}, che impara sempre. {Spells.Web.Text}",
                    cantrip != null && spell != null ? "Insegnaglieli" : "Scegli un trucchetto e una magia", cantrip != null && spell != null, () => done = true,
                    ("Un trucchetto", Cards(Spells.Cantrips, cantrip, s => cantrip = s)), ("Una magia", Cards(Spells.Common, spell, s => spell = s)));
            }
            Show();
            while (!done) yield return null;
            _view.HidePowers();
            Spells.Learn(State, cantrip.Act, spell.Act);
            yield return Receives();
            State.GoTo(Steps.Prova);
        }

        /// <summary>I poteri nuovi gli entrano addosso.</summary>
        private IEnumerator Receives()
        {
            var fosco = Find(Cast.Fosco);
            fosco.Figure.Once("cast", 10);
            for (var i = 0; i < 3; i++)
            {
                _rig.Sparks(fosco.Figure.Feet + Vector3.up * (0.4f + i * 0.4f), Violet, 14);
                yield return new WaitForSeconds(0.25f);
            }
            fosco.Figure.Flash = 1;
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator Trial()
        {
            yield return Curtain(true);
            Enter("bosco");
            _rig.Evening = true;
            ClearFigures();
            AddFosco(WoodsFight.DreamerAt, 1);
            Add(Cast.Ottavia, Cast.Ottavia, WoodsFight.OttaviaAt);
            foreach (var w in WoodsFight.Nightmare(State).Where(f => !f.mine)) Add(w.id, w.kind, w.At).Figure.Left = true;
            Look(Shot.Above, 2.5f, -0.5f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Lesson.Before(State));
            State.OpenFight();
        }

        private IEnumerator TrialBattle()
        {
            Enter("bosco");
            _rig.Evening = true;
            yield return Battle("È un sogno. È solo un sogno. Morde lo stesso.", "Sono bravissimo, quando dormo.");
            yield return Curtain(true);
            _rig.Evening = false;
        }

        private IEnumerator AfterTrial()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Lesson.After(State));
            var pick = State.picks[State.picks.Count - 1];
            if (pick == Lesson.Change)
            {
                State.GoTo(Steps.Poteri);
                yield break;
            }
            yield return Curtain(true);
            if (pick == Lesson.Again)
            {
                State.GoTo(Steps.Prova);
                yield break;
            }
            State.AfterLevel();
        }

        // ---------------------------------------------------------------- la terza notte

        private IEnumerator ThirdNight()
        {
            yield return Curtain(true);
            if (State.line == 0) yield return Tell(State.WithNello ? "Quella notte Nello prega sottovoce lì accanto. Fosco si addormenta prima dell’amen." : "Quella notte Fosco si addormenta a metà di una frase. Ottavia non gli chiede come finiva.", $"{Rises} Le cariche adesso sono {Spells.Charges(State.level)} per scontro.");
            yield return DreamPlace();
            yield return Talk(() => Lesson.ThirdNight(State));
            State.GoTo(Steps.Ramo);
        }

        private IEnumerator ChooseBranch()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            var branch = Spells.BranchOf(State.branch);
            // La magia che sa già parte scelta: per cambiarla basta toglierla.
            var chosen = Spells.Common.Concat(Spells.Deeper).Concat(branch?.Others ?? new Spell[0]).Where(s => State.spells.Contains(s.Act.ToString())).ToList();
            var known = chosen.ToList();
            var done = false;
            void Take(Spell s)
            {
                if (!chosen.Remove(s))
                {
                    if (chosen.Count == Spells.Chosen) chosen.RemoveAt(chosen.Count - 1);
                    chosen.Add(s);
                }
                Show();
            }
            PhaseOneView.PowerCard Card(Spell s) => new PhaseOneView.PowerCard { Name = s.Name, Cost = known.Contains(s) ? "La sa già" : s.Cost, Text = s.Text, On = chosen.Contains(s), Go = () => Take(s) };
            void Show()
            {
                var ready = branch != null && chosen.Count == Spells.Chosen;
                _view.ShowPowers($"Livello {State.level}: che strada prende?", $"Resta tutto quello che sa: Ragnatela e {(Spells.CantripOf(State) ?? Spells.Cantrips[0]).Name}. Poi un ramo, e due magie in tutto tra quelle qui sotto.",
                    ready ? "Annodaglielo" : branch == null ? "Scegli un ramo" : $"Scegli due magie: {chosen.Count} su {Spells.Chosen}", ready, () => done = true,
                    ("Il ramo", Spells.Branches.Select(b => new PhaseOneView.PowerCard
                    {
                        Name = b.Name, Cost = "Prima magia: " + b.First.Name, Text = $"{b.Motto} {b.Passive}\n{b.First.Name}: {b.First.Text}", On = b == branch, Go = () =>
                        {
                            if (b != branch) chosen.RemoveAll(s => branch != null && branch.Others.Contains(s));
                            branch = b;
                            Show();
                        }
                    })),
                    ("Magie per tutti", Spells.Common.Concat(Spells.Deeper).Select(Card)),
                    (branch == null ? "Magie del ramo" : "Magie: " + branch.Name, branch == null ? new PhaseOneView.PowerCard[0] : branch.Others.Select(Card)));
            }
            Show();
            while (!done) yield return null;
            _view.HidePowers();
            Spells.Specialize(State, branch.Id, chosen.Select(s => s.Act).ToArray());
            yield return Receives();
            State.GoTo(Steps.ProvaRamo);
        }

        private IEnumerator DoubleTrial()
        {
            yield return Curtain(true);
            Enter("cripta");
            _rig.SetCocoon(false);
            ClearFigures();
            AddFosco(DoubleFight.FoscoAt, 1);
            Add(Cast.Ottavia, Cast.Ottavia, DoubleFight.OttaviaAt);
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, DoubleFight.NelloAt);
            foreach (var f in DoubleFight.Fighters(State).Where(f => !f.mine)) Add(f.id, f.kind, f.At).Figure.Left = true;
            Look(Shot.Above, 0, 0.5f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Lesson.BeforeDouble(State));
            State.OpenFight();
        }

        private IEnumerator DoubleBattle()
        {
            Enter("cripta");
            _rig.SetCocoon(false);
            yield return Battle("Se colpisco lui, a chi fa male?", "Ho vinto io. Credo. Quale dei due sono?");
            yield return Curtain(true);
        }

        private IEnumerator AfterDouble()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Lesson.AfterDouble(State));
            var pick = State.picks[State.picks.Count - 1];
            if (pick == Lesson.Change)
            {
                State.GoTo(Steps.Ramo);
                yield break;
            }
            yield return Curtain(true);
            if (pick == Lesson.Again)
            {
                State.GoTo(Steps.ProvaRamo);
                yield break;
            }
            State.AfterLevel();
        }

        // ---------------------------------------------------------------- la quarta notte

        private IEnumerator FourthNight()
        {
            yield return Curtain(true);
            if (State.line == 0) yield return Tell(State.age.count > 0 ? "Quella notte Fosco si addormenta contando i saluti. Cent’anni fa ne aveva di più." : "Quella notte Ottavia si mette tra Fosco e la porta. Dice che è per l’aria. Fosco si addormenta contando i saluti.", Rises + Friends);
            yield return DreamPlace();
            yield return Talk(() => Lesson.FourthNight(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            });
            State.GoTo(Steps.Crescita);
        }

        private IEnumerator ChooseGrowth()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            var branch = Spells.BranchOf(State.branch);
            var gift = Gifts.Find(State.gift);
            var first = Spells.CantripOf(State) ?? Spells.Cantrips[0];
            var cantrip = Spells.CantripsOf(State).FirstOrDefault(c => c != first);
            // Le magie che sa già partono scelte: ne aggiunge una, e se vuole cambia le altre.
            var chosen = Spells.Choices(branch).Where(s => State.spells.Contains(s.Act.ToString())).ToList();
            var known = chosen.ToList();
            var done = false;
            PhaseOneView.PowerCard Card(string name, string cost, string text, bool on, System.Action pick) => new PhaseOneView.PowerCard
            {
                Name = name, Cost = cost, Text = text, On = on, Go = () =>
                {
                    pick();
                    Show();
                }
            };
            void Take(Spell s)
            {
                if (chosen.Remove(s)) return;
                if (chosen.Count == Spells.ChosenLater) chosen.RemoveAt(chosen.Count - 1);
                chosen.Add(s);
            }
            void Show()
            {
                var ready = gift != null && cantrip != null && chosen.Count == Spells.ChosenLater;
                _view.ShowPowers($"Livello {State.level}: come cresce?", $"Restano Ragnatela, {first.Name} e {branch.First.Name}. Poi un dono, un altro trucchetto, e tre magie in tutto.",
                    ready ? "Cuciglielo addosso" : gift == null ? "Scegli un dono" : cantrip == null ? "Scegli un trucchetto" : $"Scegli tre magie: {chosen.Count} su {Spells.ChosenLater}", ready, () => done = true,
                    ("Un dono", Gifts.All.Select(g => Card(g.Name, g.Kind, g.Text, g == gift, () => gift = g))),
                    ("Un altro trucchetto", Spells.Cantrips.Where(c => c != first).Select(c => Card(c.Name, c.Cost, c.Text, c == cantrip, () => cantrip = c))),
                    ("Tre magie", Spells.Choices(branch).Select(s => Card(s.Name, known.Contains(s) ? "La sa già" : s.Cost, s.Text, chosen.Contains(s), () => Take(s)))));
            }
            Show();
            while (!done) yield return null;
            _view.HidePowers();
            Spells.Grow(State, gift.Id, cantrip.Act, chosen.Select(s => s.Act).ToArray());
            yield return Receives();
            State.GoTo(Steps.DopoCrescita);
        }

        private IEnumerator AfterGrowth()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            yield return Talk(() => Lesson.AfterGrowth(State));
            if (State.picks[State.picks.Count - 1] == Lesson.Change)
            {
                State.GoTo(Steps.Crescita);
                yield break;
            }
            yield return Curtain(true);
            State.AfterLevel();
        }
    }
}
#endif
