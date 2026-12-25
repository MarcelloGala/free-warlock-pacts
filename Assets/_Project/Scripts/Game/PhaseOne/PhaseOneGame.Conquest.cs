#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La conquista di Gormash: il consiglio, i tre scontri di fila o la strada di nascosto, la culla, e il paese che saluta.</summary>
    public sealed partial class PhaseOneGame
    {
        private bool WithOttavia => !State.Has(Conquest.Alone);

        /// <summary>La compagnia ferma nel posto da cui comincia uno scontro, e chi ha davanti.</summary>
        private void LineUp(string step)
        {
            ClearFigures();
            _rig.SetLamp(true);
            foreach (var f in ConquestFight.Party(State, step))
                if (f.pacted) AddFosco(f.At, 0);
                else Add(f.id, f.kind, f.At);
            foreach (var f in ConquestFight.Foes(State, step)) Add(f.id, f.kind, f.At).Figure.Left = true;
        }

        /// <summary>Uno dei luoghi dell'assalto, all'ora scelta al consiglio.</summary>
        private void EnterSiege(string place)
        {
            Enter(place);
            _rig.Hour = State.Hour;
        }

        // ---------------------------------------------------------------- il consiglio

        private IEnumerator Council()
        {
            yield return Curtain(true);
            Enter("strada");
            _rig.Evening = false;
            ClearFigures();
            var at = RoadFight.CampAt;
            var fosco = AddFosco(new Spot(at.X - 1.75f, at.D + 0.35f), 0);
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(at.X + 1.75f, at.D + 0.35f)).Figure.Left = true;
            Add(Cast.Nello, Cast.Nello, new Spot(at.X + 0.6f, at.D - 1.2f)).Figure.Left = true;
            fosco.Figure.Left = false;
            Look(Shot.Scene, at.X, at.D, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Conquest.Council(State));
            yield return Curtain(true);
            State.GoTo(Conquest.Next(State));
        }

        // ---------------------------------------------------------------- i tre scontri

        private IEnumerator AtTheGate()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, Conquest.StartHour(State));
            EnterSiege("porta");
            LineUp(State.step);
            Look(Shot.Above, 0.6f, -0.4f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Conquest.Gate(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator GateBattle()
        {
            EnterSiege("porta");
            yield return Battle("Si può anche bussare. Io lo dico.", "Permesso.");
            yield return Curtain(true);
        }

        private IEnumerator InTheSquare()
        {
            yield return Curtain(true);
            // Chi ha saltato la porta arriva adesso: gli altri sono già qui.
            if (State.line == 0 && !State.Has(Conquest.GateWon)) Clock.Until(State, Conquest.StartHour(State));
            EnterSiege("piazza");
            LineUp(State.step);
            Look(Shot.Above, -0.6f, 3.2f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Conquest.Square(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator SquareBattle()
        {
            EnterSiege("piazza");
            yield return Battle("Io qui ci avevo quasi comprato casa.", "Se qualcuno è caduto nel pozzo, dica qualcosa.");
            yield return Curtain(true);
        }

        private void EnterHall()
        {
            EnterSiege("salone");
            _rig.ShowProp("reliquia", !State.Has(Conquest.Planted));
        }

        private IEnumerator InTheHall()
        {
            yield return Curtain(true);
            EnterHall();
            LineUp(State.step);
            Look(Shot.Above, 0.2f, 0.2f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Conquest.Hall(State), picked: c =>
            {
                if (c.Fact == Conquest.Shown)
                {
                    _rig.Shake = 0.35f;
                    var fosco = Find(Cast.Fosco);
                    fosco.Figure.Flash = 1;
                    _rig.Sparks(fosco.Figure.Feet + Vector3.up * 1.4f, Violet, 40);
                }
                // La guardia posa la lancia ed esce.
                else if (c.Fact == Conquest.Blackmail && Find("guardia1") is Shown guard) StartCoroutine(WalkOut(guard));
            }, atOnce: true);
            State.OpenFight();
        }

        private IEnumerator WalkOut(Shown s)
        {
            yield return Walk(s, new Spot(2.8f, 1.8f), new Spot(3.2f, 3.8f));
            s.Figure.Visible = false;
        }

        private IEnumerator HallBattle()
        {
            EnterHall();
            yield return Battle("Buonasera. Siamo quelli dell’altra volta. Più o meno.", "Ha vinto lui, però si è seduto. Quindi abbiamo vinto noi.");
            yield return Curtain(true);
        }

        // ---------------------------------------------------------------- la culla

        /// <summary>La casa del capo a cose fatte: lui in ginocchio, loro intorno alla pietra.</summary>
        private void AroundTheStone()
        {
            EnterHall();
            ClearFigures();
            _rig.SetLamp(true);
            AddFosco(new Spot(-0.9f, 1), 0);
            if (WithOttavia) Add(Cast.Ottavia, Cast.Ottavia, new Spot(-2.2f, 1.5f));
            Add(Cast.Nello, Cast.Nello, new Spot(2.7f, 1.5f)).Figure.Left = true;
            Add("capo", "capo", new Spot(1.5f, -0.5f)).Figure.Left = true;
            Look(Shot.Scene, 0, 0.6f, 0.3f, true);
        }

        private IEnumerator InSecret()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, Conquest.StartHour(State));
            AroundTheStone();
            yield return Curtain(false);
            yield return Talk(() => Conquest.InSecret(State));
            State.GoTo(Steps.Culla);
        }

        private IEnumerator Cradle()
        {
            if (_view.Curtain >= 1 || _rig.Place?.Id != "salone")
            {
                yield return Curtain(true);
                if (State.line == 0 && State.Has(Conquest.HallWon)) Clock.Pass(State, 0.25f);
                AroundTheStone();
                yield return Curtain(false);
            }
            var grown = false;
            _eachFrame = _ =>
            {
                // Appena la Tessitrice la chiama per nome, la culla c'è.
                if (grown || Conquest.Cradle(State).Take(State.line + 1).All(l => l.Who != Cast.Tessitrice)) return;
                grown = true;
                _rig.ShowProp("reliquia", false);
                _rig.ShowProp("culla", true);
                _rig.Shake = 0.3f;
                _rig.Sparks(new Vector3(0, 1, -0.3f), Violet, 60);
            };
            yield return Talk(() => Conquest.Cradle(State), atOnce: true);
            _eachFrame = null;
            Conquest.Plant(State);
            yield return Curtain(true);
            Clock.Sleep(State);
            State.GoTo(Steps.Saluto);
        }

        // ---------------------------------------------------------------- la mattina dopo

        private IEnumerator Greeting()
        {
            yield return Curtain(true);
            OpenDay();
            _day.Greets();
            ShowTown();
            _rig.ShowProp("ingresso", false);
            _rig.Hour = _day.S.hour;
            LookAtTalk(new Spot(0.2f, 4.4f), new Vector3(0, 3.8f, 9.4f), true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => Conquest.Greeting(State));
            Conquest.Finish(State);
            yield return Curtain(true);
            LeaveTown();
            yield return Tell($"Gormash è tua, e continua a credersi libera. A te tornano {Conquest.Reward + (State.Has(Conquest.ByDay) ? Conquest.Feared : 0)} di Potere, e la culla ne rende {Nest.PerDay(State)} ogni giorno.",
                "Sul bordo della tela, molto lontano, si muovono altri fili. Alcuni non li hai tessuti tu.");
            State.GoTo(Steps.Fine);
        }

        // ---------------------------------------------------------------- se va male

        private IEnumerator Retreat()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, 20.5f);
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
            yield return Talk(() => Conquest.Retreat(State));
            yield return Curtain(true);
            _rig.Evening = false;
            Clock.Sleep(State);
            if (Conquest.Regroup(State)) yield return Tell("Passano due giorni di scuse, regali piccoli e passi indietro. Il filo si ricuce: si vede il nodo, ma tiene.");
        }
    }
}
#endif
