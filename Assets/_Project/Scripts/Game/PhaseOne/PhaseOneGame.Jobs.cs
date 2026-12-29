#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

using Joint = FreeWarlockPacts.Core.PhaseOne.Joint;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il giorno dei lavoretti e i lavori grossi della bacheca: quale si fa lo dice <see cref="PhaseOneState.errand"/>, qui il giro è lo stesso per tutti.</summary>
    public sealed partial class PhaseOneGame
    {
        // ---------------------------------------------------------------- i lavoretti

        private IEnumerator JobsMorning()
        {
            yield return Curtain(true);
            if (State.line == 0) Quests.Dawn(State);
            OpenDay();
            _day.AllAtTheTable(false);
            ShowTable();
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => OddJobs.Morning(State));
            yield return Curtain(true);
            LeaveTown();
            State.GoTo(Steps.GiroLavori);
        }

        /// <summary>Uno dei tre al lavoro, nella casa di chi lo paga.</summary>
        private IEnumerator JobsWork()
        {
            yield return Curtain(true);
            var (who, room) = OddJobs.Followed(State);
            if (State.line == 0) Clock.Until(State, TownDay.WorkHour);
            OpenDay();
            _day.AtWork(room, who == Cast.Nello ? "nello" : who);
            ShowTown(room);
            _rig.Hour = _day.S.hour;
            var spot = TownRooms.Find(room).Spots[0];
            LookAtTalk(new Spot((spot.Door.X + spot.Sign.X) / 2, spot.Door.D - 0.2f), new Vector3(0, 3.6f, 8.2f), true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => OddJobs.Work(State), who);
            yield return Curtain(true);
            LeaveTown();
            State.GoTo(Steps.SeraLavori);
        }

        private IEnumerator JobsEvening()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, TownDay.EveningHour);
            OpenDay();
            _day.AllAtTheTable(true);
            ShowTable();
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => OddJobs.Evening(State));
            OddJobs.Finish(State);
            yield return Curtain(true);
            LeaveTown();
            yield return Tell($"Fosco ha due pozioni nuove, e una tasca in più per tenerle di scorta. +{OddJobs.Xp} esperienza, e a te torna {OddJobs.Reward} di Potere.");
            EndDay();
        }

        /// <summary>La sera in cui propongono una missione con un filo: Fosco chiede alla patrona se sono pronti.</summary>
        private IEnumerator SilkEvening()
        {
            yield return Curtain(true);
            if (State.line == 0 && State.Hour > 5 && State.Hour < TownDay.EveningHour) Clock.Until(State, TownDay.EveningHour);
            OpenDay();
            _day.AllAtTheTable(true);
            ShowTable();
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Silk.Evening(State));
            yield return Curtain(true);
            LeaveTown();
            EndDay();
        }

        /// <summary>La notte prima della bacheca: l'unico momento in cui il giocatore può dire la sua.</summary>
        private IEnumerator SheetsNight()
        {
            yield return Curtain(true);
            if (State.line == 0 && State.picks.Count == 0)
            {
                Errands.Clear(State);
                Quests.Refresh(State, WorldMap);
            }
            yield return DreamPlace();
            yield return Talk(() => Errands.Night(State));
            yield return Curtain(true);
            Rest.WakeUp(State);
            State.sheetsDreamt = true;
            State.GoTo(Steps.Bacheca);
        }

        // ---------------------------------------------------------------- la bacheca

        private IEnumerator NoticeBoard()
        {
            yield return Curtain(true);
            if (State.line == 0)
            {
                Quests.Dawn(State);
                Quests.Look(State, WorldMap);
            }
            var home = Quests.Town(State) == WorldTrip.Home;
            if (home)
            {
                OpenDay();
                _day.AtTheBoard(State.WithNello);
                ShowTown();
                _rig.Hour = _day.S.hour;
                var board = _day.TalkPlace;
                LookAtTalk(board.Door, new Vector3(board.Camera.X, board.Camera.Y, board.Camera.D), true);
            }
            // Altrove i fogli sono appesi in locanda, e se ne parla a colazione.
            else Gather(false);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Errands.Board(State));
            State.sheetsDreamt = false;
            yield return Curtain(true);
            if (home)
            {
                _day.S.talk = "";
                LeaveTown();
                // Nel mondo ci va ognuno per conto suo, durante il suo giro (Routine).
                var market = State.InWorld ? new List<string>() : Market.Visit(State);
                if (market.Count > 0) yield return Tell("Prima passano dal mercato. " + string.Join(". ", market) + ".");
            }
            if (State.errand == Errands.Leave)
            {
                Trip.Enough();
                State.GoTo(Steps.Mondo);
                yield break;
            }
            if (State.errand == Relic.Name || State.errand == Beast.PoacherThread)
            {
                State.GoTo(State.errand == Relic.Name ? Steps.DalCapo : Steps.Mattina);
                yield break;
            }
            State.GoTo(Joint.BeforeJob(State, WorldMap));
        }

        // ---------------------------------------------------------------- sul posto

        private void EnterErrand(Errand errand, bool dusk = false)
        {
            Enter(errand.Place);
            _rig.Evening = dusk;
            if (errand.Prop != null) _rig.ShowProp(errand.Prop, true);
        }

        /// <summary>I tre dove cominceranno a combattere, e chi hanno trovato.</summary>
        private void AddErrandParty(Errand errand)
        {
            AddFosco(errand.FoscoAt, 0);
            Add(Cast.Ottavia, Cast.Ottavia, errand.OttaviaAt);
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, errand.NelloAt);
            if (errand.Stays(State)) Add(errand.Found, errand.Found, errand.FoundAt).Figure.Left = true;
            foreach (var f in Joint.Fighters(State, errand.Arena, errand.FoscoAt, new[] { errand.FoscoAt, errand.OttaviaAt, errand.NelloAt, errand.FoundAt })) Add(f.id, f.kind, f.At);
        }

        private IEnumerator ErrandTraces()
        {
            yield return Curtain(true);
            var errand = Errands.Of(State);
            EnterErrand(errand);
            ClearFigures();
            var trace = errand.TraceAt;
            var fresh = State.line == 0;
            Spot ottaviaAt = new Spot(trace.X + 2.9f, 1.7f), nelloAt = new Spot(trace.X + 1.5f, 2.7f);
            var fosco = AddFosco(fresh ? new Spot(-24.5f, 1) : trace, 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, fresh ? new Spot(-22.4f, 1.7f) : ottaviaAt);
            var nello = State.WithNello ? Add(Cast.Nello, Cast.Nello, fresh ? new Spot(-26, 2.2f) : nelloAt) : null;
            var allies = Follow(new Spot(fresh ? -28 : trace.X - 2.4f, 1.6f));
            Look(Shot.Walk, trace.X - (fresh ? 3 : 0), 0.6f, 0, true);
            yield return Curtain(false);
            if (fresh)
            {
                _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 1.6f, trace.X - 3, trace.X + 0.5f), 0.6f);
                var (first, text, answer) = errand.Arriving;
                StartCoroutine(Bubble(Find(first), text, 1.8f));
                StartCoroutine(Walk(ottavia, ottaviaAt));
                if (nello != null) StartCoroutine(Walk(nello, nelloAt));
                for (var i = 0; i < allies.Count; i++) StartCoroutine(Walk(allies[i], Beside(new Spot(trace.X - 2.4f, 1.6f), i)));
                yield return Walk(fosco, trace);
                yield return Bubble(fosco, answer, 1.8f);
                _eachFrame = null;
            }
            ottavia.Figure.Left = true;
            Look(Shot.Scene, trace.X + 1.4f, 0.9f);
            yield return new WaitForSeconds(0.9f);
            yield return Talk(() => errand.Approach(State));
            State.GoTo(Steps.Bivio);
        }

        private IEnumerator ErrandChoice()
        {
            var errand = Errands.Of(State);
            var walking = State.line == 0 && _rig.Place?.Id == errand.Place && Find(Cast.Ottavia) != null;
            if (walking)
            {
                // Dalle tracce a chi le ha lasciate senza stacchi.
                Shown fosco = Find(Cast.Fosco), ottavia = Find(Cast.Ottavia), nello = Find(Cast.Nello);
                Add(errand.Found, errand.Found, errand.FoundAt).Figure.Left = true;
                ottavia.Figure.Left = false;
                _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 3, errand.TraceAt.X + 1.4f, -1), 0.6f);
                StartCoroutine(Walk(ottavia, new Spot(-9.5f, 1.4f), errand.OttaviaAt));
                if (nello != null) StartCoroutine(Walk(nello, new Spot(-10, 2.4f), errand.NelloAt));
                foreach (var f in Joint.Fighters(State, errand.Arena, errand.FoscoAt, new[] { errand.FoscoAt, errand.OttaviaAt, errand.NelloAt, errand.FoundAt }))
                    if (Find(f.id) is { } ally) StartCoroutine(Walk(ally, f.At));
                yield return Walk(fosco, new Spot(-10.5f, 0.8f), errand.FoscoAt);
                _eachFrame = null;
            }
            else
            {
                yield return Curtain(true);
                EnterErrand(errand);
                ClearFigures();
                AddErrandParty(errand);
            }
            _rig.Pace = 0.03f;
            Look(Shot.Above, (errand.FoscoAt.X + errand.FoundAt.X) / 2 + 0.1f, -0.5f, 0, !walking);
            yield return Curtain(false);
            yield return new WaitForSeconds(1.4f);
            yield return Talk(() => errand.Decide(State), picked: c =>
            {
                if (c.Cost == 0) return;
                _rig.Shake = 0.3f;
                _rig.Sparks(Find(errand.Found).Figure.Feet + Vector3.up * 0.8f, Violet, 16);
            });
            _rig.Pace = 0.06f;
            State.GoTo(errand.Peaceful(State) ? Steps.DopoLavoro : Steps.AttesaLavoro);
        }

        /// <summary>Arriva qualcuno che non era stato invitato.</summary>
        private IEnumerator BeforeErrandFight()
        {
            yield return Curtain(true);
            var errand = Errands.Of(State);
            if (errand.Dusk && State.line == 0) Clock.NotBefore(State, 18.8f);
            EnterErrand(errand, errand.Dusk);
            ClearFigures();
            AddErrandParty(errand);
            foreach (var f in errand.Others(State).Where(f => !f.mine)) Add(f.id, f.kind, f.At).Figure.Left = true;
            Look(Shot.Above, 1.9f, -0.5f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => errand.Before(State), atOnce: true);
            State.OpenFight();
        }

        private IEnumerator ErrandBattle()
        {
            var errand = Errands.Of(State);
            EnterErrand(errand, errand.Dusk);
            var (opening, ending) = errand.Words(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }

        private IEnumerator AfterErrand()
        {
            yield return Curtain(true);
            var errand = Errands.Of(State);
            EnterErrand(errand, errand.Dusk && !State.Has(errand.Lost));
            ClearFigures();
            _rig.SetLamp(true);
            var at = errand.FoundAt;
            Spot Near(Spot by) => new Spot(at.X + by.X, at.D + by.D);
            var (foscoAt, ottaviaAt, nelloAt) = errand.Around;
            AddFosco(Near(foscoAt), 0).Figure.Left = foscoAt.X > 0;
            Add(Cast.Ottavia, Cast.Ottavia, Near(ottaviaAt));
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, Near(nelloAt)).Figure.Left = true;
            if (errand.Stays(State)) Add(errand.Found, errand.Found, at).Figure.Left = foscoAt.X < 0;
            Follow(Near(new Spot(foscoAt.X > 0 ? 4.4f : -4.6f, -0.4f))).ForEach(f => f.Figure.Left = foscoAt.X > 0);
            Look(Shot.Scene, at.X + foscoAt.X * 0.4f, at.D + 0.6f, 0, true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => errand.After(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            });
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Steps.DalLavoro);
        }

        // ---------------------------------------------------------------- il ritorno

        private IEnumerator ErrandHome()
        {
            yield return Curtain(true);
            var errand = Errands.Of(State);
            var home = Quests.Town(State) == WorldTrip.Home;
            // Nelle locande del mondo si entra a qualsiasi ora.
            if (home && State.line == 0) Clock.NotBefore(State, TownDay.HomeHour);
            if (home) BackInTown(errand);
            else BackAtTheInn(errand);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => errand.Home(State));
            var (xp, power) = (State.Experience, State.power);
            errand.Finish(State);
            yield return Curtain(true);
            _rig.Evening = false;
            if (home)
            {
                _day.S.talk = "";
                LeaveTown();
            }
            yield return Tell($"+{State.Experience - xp} esperienza." + (State.power > power ? $" A te {(State.power - power == 1 ? "torna" : "tornano")} {State.power - power} di Potere." : ""));
            EndDay();
        }

        /// <summary>A Gormash: davanti alla porta di chi l'ha chiesto.</summary>
        private void BackInTown(Errand errand)
        {
            OpenDay();
            var (giver, found) = _day.BackAt(errand.Door, errand.Giver, State.WithNello);
            ShowTown();
            void Beside(string who, Spot at)
            {
                var f = Add(who, who, at).Figure;
                f.OpenSky = true;
                f.Ground = TownMap.Height(at);
                f.Left = true;
            }
            if (_day.S.Find(errand.Giver) == null) Beside(errand.Giver, giver);
            if (errand.Returns(State)) Beside(errand.Found, found);
            _rig.Hour = _day.S.hour;
            var door = _day.TalkPlace;
            LookAtTalk(door.Door, new Vector3(door.Camera.X, door.Camera.Y, door.Camera.D), true);
        }

        /// <summary>Altrove: al loro tavolo in locanda, dove chi ha appeso il foglio li sta aspettando.</summary>
        private void BackAtTheInn(Errand errand)
        {
            Gather(true);
            Add(errand.Giver, errand.Giver, new Spot(-1.2f, 0.3f));
            if (errand.Returns(State)) Add(errand.Found, errand.Found, new Spot(-2.3f, 0.7f));
            // Degli altri si siede a parlare solo chi comanda: il tavolo è quello.
            foreach (var p in Joint.Allies(State)) Add(p.who, p.who, new Spot(5.6f, 0.6f)).Figure.Left = true;
        }
    }
}
#endif
