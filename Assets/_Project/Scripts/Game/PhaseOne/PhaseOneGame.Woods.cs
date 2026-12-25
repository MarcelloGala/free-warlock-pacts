#if FWP_URP
using System.Collections;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La ricerca di Dagna: le tracce nel bosco, i lupi, la capanna, il ritorno al mulino.</summary>
    public sealed partial class PhaseOneGame
    {
        private IEnumerator PotsDay()
        {
            yield return Curtain(true);
            yield return Tell(Dagna.Pots);
            Clock.Sleep(State);
            State.GoTo(Steps.VersoBosco);
        }

        private IEnumerator Woods()
        {
            yield return Curtain(true);
            Enter("bosco");
            ClearFigures();
            var trace = WoodsFight.TraceAt;
            var fresh = State.line == 0;
            var fosco = AddFosco(fresh ? new Spot(-24.5f, 1) : trace, 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, fresh ? new Spot(-22.4f, 1.7f) : new Spot(trace.X + 2.9f, 1.7f));
            var nelloAt = new Spot(trace.X + 1.5f, 2.7f);
            var nello = State.WithNello ? Add(Cast.Nello, Cast.Nello, fresh ? new Spot(-26, 2.2f) : nelloAt) : null;
            Look(Shot.Walk, trace.X - (fresh ? 3 : 0), 0.6f, 0, true);
            yield return Curtain(false);
            if (fresh)
            {
                _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 1.6f, trace.X - 3, trace.X + 0.5f), 0.6f);
                StartCoroutine(Bubble(ottavia, "Occhi a terra.", 1.8f));
                StartCoroutine(Walk(ottavia, new Spot(trace.X + 2.9f, 1.7f)));
                if (nello != null) StartCoroutine(Walk(nello, nelloAt));
                yield return Walk(fosco, trace);
                yield return Bubble(fosco, "I miei ci sono già.", 1.8f);
                _eachFrame = null;
            }
            ottavia.Figure.Left = true;
            Look(Shot.Scene, trace.X + 1.4f, 0.9f);
            yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Dagna.Traces(State));

            foreach (var w in WoodsFight.Wolves(State)) Add(w.id, w.kind, w.At).Figure.Left = true;
            ottavia.Figure.Left = false;
            _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 3, trace.X + 1.4f, -1), 0.6f);
            StartCoroutine(Walk(ottavia, new Spot(-9.5f, 1.2f), WoodsFight.OttaviaAt));
            if (nello != null) StartCoroutine(Walk(nello, new Spot(-11, 0.2f), WoodsFight.NelloAt));
            yield return Walk(fosco, new Spot(-10.5f, 0.8f), WoodsFight.FoscoAt);
            _eachFrame = null;
            _rig.Pace = 0.03f;
            Look(Shot.Above, 2.5f, -0.5f);
            yield return new WaitForSeconds(1.6f);
            yield return Talk(() => Dagna.Wolves(State));
            _rig.Pace = 0.06f;
            State.OpenFight();
        }

        private IEnumerator WoodsBattle()
        {
            Enter("bosco");
            yield return Battle("Buoni. Sono magro. Lei è più buona.", "Li abbiamo convinti.");
            yield return Curtain(true);
        }

        private IEnumerator Hut()
        {
            yield return Curtain(true);
            Enter("bosco");
            ClearFigures();
            _rig.SetLamp(true);
            var door = WoodsFight.DoorAt;
            AddFosco(new Spot(door.X - 1.5f, door.D + 0.7f), 0);
            Add(Cast.Dagna, Cast.Dagna, door).Figure.Left = true;
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(door.X + 1.7f, door.D + 0.6f)).Figure.Left = true;
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(door.X - 0.2f, door.D + 1.5f));
            Look(Shot.Scene, door.X, door.D + 0.6f, Arena.Woods.DaisHeight, true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Dagna.Hut(State), picked: c =>
            {
                if (c.Fact == Dagna.Dreaming) _rig.Sparks(_shown[Cast.Dagna].Figure.Feet + Vector3.up * 0.8f, Violet, 14);
            });
            yield return Curtain(true);
            Clock.Pass(State, 5);
            State.GoTo(Steps.Ritorno);
        }

        /// <summary>Al tramonto, davanti al mulino.</summary>
        private IEnumerator Homecoming()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, TownDay.MillHour);
            OpenDay();
            var beside = _day.AtTheMill(State.WithNello);
            ShowTown();
            if (Dagna.Result(State) == Dagna.Ending.Back)
            {
                var she = Add(Cast.Dagna, Cast.Dagna, beside).Figure;
                she.OpenSky = true;
                she.Ground = TownMap.Height(beside);
            }
            _rig.Hour = _day.S.hour;
            var mill = _day.TalkPlace;
            LookAtTalk(mill.Door, new Vector3(mill.Camera.X, mill.Camera.Y, mill.Camera.D), true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => Dagna.Home(State));
            Dagna.Finish(State);
            yield return Curtain(true);
            _day.S.talk = "";
            LeaveTown();
            yield return Tell($"Fosco ha finito la sua prima missione: +{Dagna.Xp} esperienza. A te tornano {Dagna.Reward} di Potere.",
                "Quando l’esperienza basta, sale di livello la notte dopo: i poteri nuovi si scelgono nel suo sogno.");
            State.Sleep(Quests.Next(State));
        }
    }
}
#endif
