#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La missione del capo: la chiamata, la cripta con le sue guardie, il tradimento, e la notte del primo ordine.</summary>
    public sealed partial class PhaseOneGame
    {
        // ---------------------------------------------------------------- dal capo

        /// <summary>I tre davanti al trono, a sipario ancora chiuso.</summary>
        private void ShowChief(bool evening)
        {
            OpenDay();
            _day.InChiefHouse(evening);
            ShowTown(Relic.Name);
            _rig.Hour = _day.S.hour;
            LookAtTalk(new Spot(0.1f, -0.5f), new Vector3(0, 3.6f, 8.6f), true);
        }

        private IEnumerator AtTheChief()
        {
            yield return Curtain(true);
            ShowChief(false);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => Relic.AtTheChief(State));
            Relic.Leave(State);
            yield return Curtain(true);
            LeaveTown();
            State.GoTo(Steps.VersoRovina);
        }

        // ---------------------------------------------------------------- la cripta

        private void EnterCrypt()
        {
            Enter("cripta");
            _rig.SetCocoon(true);
        }

        private IEnumerator BackToTheCrypt()
        {
            yield return Curtain(true);
            EnterCrypt();
            ClearFigures();
            _rig.SetLamp(true);
            var fresh = State.line == 0;
            Spot foscoAt = new Spot(-4.4f, 0.2f), ottaviaAt = new Spot(-2.6f, 0.9f), nelloAt = new Spot(-5.6f, 1.2f);
            var fosco = AddFosco(fresh ? new Spot(8.6f, 2.2f) : foscoAt, 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, fresh ? new Spot(8.7f, 3) : ottaviaAt);
            var nello = Add(Cast.Nello, Cast.Nello, fresh ? new Spot(8.8f, 1.6f) : nelloAt);
            Look(fresh ? Shot.Above : Shot.Scene, fresh ? 1 : -4.6f, fresh ? 0 : -1, fresh ? 0 : 0.4f, true);
            yield return Curtain(false);
            if (fresh)
            {
                System.Collections.Generic.IReadOnlyList<Spot> To(Shown s, Spot to) => new MoveField(_rig.Arena, s.Figure.At, new Spot[0], 60).PathTo(to);
                StartCoroutine(Bubble(fosco, "Attenti al terzo gradino. Me l’ha detto uno.", 2.4f));
                StartCoroutine(Walk(ottavia, To(ottavia, ottaviaAt)));
                StartCoroutine(Walk(nello, To(nello, nelloAt)));
                yield return Walk(fosco, To(fosco, foscoAt));
                Look(Shot.Scene, -4.6f, -1, 0.4f);
                yield return new WaitForSeconds(1.6f);
            }
            foreach (var s in new[] { fosco, ottavia, nello }) s.Figure.Left = true;
            var seen = -1;
            _eachFrame = _ =>
            {
                // Quando parla Gorrok, le guardie morte sono già in piedi e si guarda da quella parte.
                if (seen == State.line || Find(Cast.Gorrok) != null) return;
                seen = State.line;
                if (Relic.Crypt(State).Take(seen + 1).All(l => l.Who != Cast.Gorrok)) return;
                foreach (var f in RelicFight.Dead(State)) Add(f.id, f.kind, f.At).Figure.Left = true;
                foreach (var s in new[] { fosco, ottavia, nello }) s.Figure.Left = false;
                Look(Shot.Above, 1.6f, 0.3f);
            };
            yield return Talk(() => Relic.Crypt(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.2f;
            });
            _eachFrame = null;
            State.OpenFight();
        }

        private IEnumerator BonesBattle()
        {
            EnterCrypt();
            yield return Battle("Ma perché non restano morti? Io ci metto tanto impegno.", "Scusate il disturbo. Conosco l’uscita.");
            yield return Curtain(true);
        }

        private IEnumerator RelicFound()
        {
            yield return Curtain(true);
            EnterCrypt();
            ClearFigures();
            _rig.SetLamp(true);
            AddFosco(new Spot(-5.2f, -2.4f), 0).Figure.Left = true;
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(-3.4f, -0.4f)).Figure.Left = true;
            Add(Cast.Nello, Cast.Nello, new Spot(-5.4f, -0.6f)).Figure.Left = true;
            Look(Shot.Scene, -5.4f, -1.8f, 0.5f, true);
            yield return Curtain(false);
            if (State.line == 0)
            {
                yield return new WaitForSeconds(0.9f);
                for (var i = 0; i < 3; i++)
                {
                    _rig.Sparks(Cocoon(0.7f), Violet, 20);
                    yield return new WaitForSeconds(0.45f);
                }
            }
            yield return Talk(() => Relic.Found(State), picked: c =>
            {
                if (c.Cost == 0) return;
                _rig.Shake = 0.3f;
                _rig.Sparks(Find(Cast.Fosco).Figure.Feet + Vector3.up * 0.8f, Violet, 16);
            });
            yield return Curtain(true);
            State.GoTo(Steps.VersoCapo);
        }

        // ---------------------------------------------------------------- il tradimento

        private IEnumerator Betrayal()
        {
            yield return Curtain(true);
            // Da feriti non vanno dal capo: Gormash è una città, quindi ci dormono, e lo vedono il giorno dopo.
            if (State.line == 0 && Rest.Needed(State))
            {
                State.GoTo(Rest.InTown(State, Steps.Tradimento));
                yield break;
            }
            if (State.line == 0) Clock.NotBefore(State, TownDay.HomeHour);
            ShowChief(true);
            Add("guardia2", "guardia-2", new Spot(3.8f, 1)).Figure.Left = true;
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => Relic.Betrayal(State), picked: c =>
            {
                if (c.Cost == 0) return;
                _rig.Shake = 0.35f;
                var fosco = Find("fosco");
                fosco.Figure.Flash = 1;
                _rig.Sparks(fosco.Figure.Feet + Vector3.up * 1.4f, Violet, 40);
            });
            yield return Curtain(true);
            LeaveTown();
            State.GoTo(Steps.Scorta);
        }

        private void EnterEscortRoad()
        {
            Enter("strada");
            _rig.Evening = true;
        }

        private IEnumerator EscortOut()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.NotBefore(State, 18.8f);
            EnterEscortRoad();
            ClearFigures();
            _rig.SetLamp(true);
            AddFosco(RelicFight.FoscoAt, 0);
            Add(Cast.Ottavia, Cast.Ottavia, RelicFight.OttaviaAt);
            Add(Cast.Nello, Cast.Nello, RelicFight.NelloAt);
            foreach (var f in RelicFight.Escort(State)) Add(f.id, f.kind, f.At).Figure.Left = true;
            Look(Shot.Above, 0.7f, -0.5f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Relic.Before(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator EscortBattle()
        {
            EnterEscortRoad();
            yield return Battle("Potevate dirlo prima. Avrei messo gli stivali brutti.", "Riferite che siamo morti benissimo.");
            yield return Curtain(true);
        }

        private IEnumerator CampAfterEscort()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.NotBefore(State, 20.5f);
            EnterEscortRoad();
            ClearFigures();
            var at = RoadFight.CampAt;
            var fosco = AddFosco(new Spot(at.X - 1.75f, at.D + 0.35f), 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, new Spot(at.X + 1.75f, at.D + 0.35f));
            var nello = Add(Cast.Nello, Cast.Nello, new Spot(at.X + 0.6f, at.D - 1.2f));
            fosco.Figure.Left = false;
            ottavia.Figure.Left = nello.Figure.Left = true;
            foreach (var s in new[] { fosco, ottavia, nello }) s.Figure.Play("sit");
            Look(Shot.Scene, at.X, at.D, 0, true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Relic.Camp(State));
            Relic.Finish(State);
            yield return Curtain(true);
            _rig.Evening = false;
            yield return Tell($"+{Relic.Xp} esperienza. A te tornano {Relic.Reward} di Potere.",
                "Fuori dal paese, sotto gli alberi, Fosco si addormenta per ultimo. Tu hai una cosa da dirgli.");
            State.GoTo(Steps.QuintaNotte);
        }

        // ---------------------------------------------------------------- la quinta notte

        private IEnumerator FifthNight()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Relic.FifthNight(State), picked: c =>
            {
                if (c.Cost == 0) return;
                _rig.Shake = 0.4f;
                var fosco = Find(Cast.Fosco);
                fosco.Figure.Flash = 1;
                _rig.Sparks(fosco.Figure.Feet + Vector3.up, Violet, 40);
            });
            if (!State.Has(Relic.Ordered))
            {
                yield return Curtain(true);
                Clock.Sleep(State);
                Clock.Until(State, TownDay.EveningHour);
                State.power += Relic.Patience;
                State.Learn(PhaseOneState.Practice);
                yield return Tell($"Passa un giorno. Restano lontani dal paese, e Fosco fa pratica con i suoi poteri. +{PhaseOneState.Practice} esperienza, e a te torna {Relic.Patience} di Potere.");
                State.GoTo(Steps.QuintaNotte);
                yield break;
            }
            yield return Curtain(true);
            State.Sleep(Steps.Consiglio);
        }

        /// <summary>Il sogno del livello 5.</summary>
        private IEnumerator LastLevel()
        {
            yield return Curtain(true);
            if (State.line == 0) yield return Tell(Rises + Friends);
            yield return DreamPlace();
            yield return Talk(() => Lesson.FifthNight(State));
            State.GoTo(Steps.UltimaCrescita);
        }

        private IEnumerator ChooseLast()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            var branch = Spells.BranchOf(State.branch);
            // Quelle che sa già partono scelte: ne aggiunge una, e se vuole cambia le altre.
            var chosen = Spells.LastChoices(branch).Where(s => State.spells.Contains(s.Act.ToString())).ToList();
            var known = chosen.ToList();
            var done = false;
            PhaseOneView.PowerCard Card(Spell s) => new PhaseOneView.PowerCard
            {
                Name = s.Name, Cost = known.Contains(s) ? "La sa già" : s.Cost, Text = s.Text, On = chosen.Contains(s), Go = () =>
                {
                    if (!chosen.Remove(s))
                    {
                        if (chosen.Count == Spells.ChosenLast) chosen.RemoveAt(chosen.Count - 1);
                        chosen.Add(s);
                    }
                    Show();
                }
            };
            void Show()
            {
                var ready = chosen.Count == Spells.ChosenLast;
                _view.ShowPowers($"Livello {State.level}: l’ultimo nodo", $"Restano Ragnatela, {branch.First.Name}, i trucchetti e la Deflagrazione, che adesso è doppia. Le magie a scelta sono quattro in tutto.",
                    ready ? "Annodaglielo" : $"Scegli quattro magie: {chosen.Count} su {Spells.ChosenLast}", ready, () => done = true,
                    ("Le più forti", branch.Strongest.Concat(Spells.Fifth).Select(Card)),
                    ("Magie: " + branch.Name, branch.Others.Select(Card)),
                    ("Magie per tutti", Spells.Common.Concat(Spells.Deeper).Select(Card)));
            }
            Show();
            while (!done) yield return null;
            _view.HidePowers();
            Spells.Crown(State, chosen.Select(s => s.Act).ToArray());
            State.facts.Remove(Lesson.Tried);
            yield return Receives();
            State.GoTo(Steps.DopoUltima);
        }

        private IEnumerator AfterLast()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            yield return Talk(() => Lesson.AfterFifth(State));
            var pick = State.picks[State.picks.Count - 1];
            if (pick == Lesson.Change)
            {
                State.GoTo(Steps.UltimaCrescita);
                yield break;
            }
            yield return Curtain(true);
            if (pick == Lesson.Again)
            {
                State.GoTo(Steps.ProvaUltima);
                yield break;
            }
            State.AfterLevel();
        }

        private IEnumerator GorrokTrial()
        {
            yield return Curtain(true);
            State.Remember(Lesson.Tried);
            State.OpenFight();
        }

        private IEnumerator GorrokBattle()
        {
            EnterCrypt();
            yield return Battle("Buonasera. Sì, di nuovo. No, non la so.", "Due colpi, due buchi. Sto diventando preciso.");
            yield return Curtain(true);
        }
    }
}
#endif
