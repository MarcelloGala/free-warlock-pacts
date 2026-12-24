#if FWP_URP
using System.Collections;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La bestia dei pascoli: il pastore e Nello a colazione, la salita, la tana, lo scontro, la porta del capo.</summary>
    public sealed partial class PhaseOneGame
    {
        private IEnumerator ShepherdAsks()
        {
            yield return Curtain(true);
            OpenDay();
            var beside = _day.ShepherdMorning();
            ShowTable();
            Add(Cast.Shepherd, Cast.Shepherd, beside);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Beast.Morning(State));
            yield return Curtain(true);
            LeaveTown();
            Beast.Leave(State);
            State.GoTo(Steps.VersoPascoli);
        }

        private IEnumerator Pastures()
        {
            yield return Curtain(true);
            Enter("pascoli");
            ClearFigures();
            var trace = PastureFight.TraceAt;
            var fresh = State.line == 0;
            Spot ottaviaAt = new Spot(trace.X + 2.9f, 1.7f), nelloAt = new Spot(trace.X + 1.5f, 2.7f);
            var fosco = AddFosco(fresh ? new Spot(-24.5f, 1) : trace, 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, fresh ? new Spot(-22.4f, 1.7f) : ottaviaAt);
            var nello = Add(Cast.Nello, Cast.Nello, fresh ? new Spot(-26, 2.2f) : nelloAt);
            Look(Shot.Walk, trace.X - (fresh ? 3 : 0), 0.6f, 0, true);
            yield return Curtain(false);
            if (fresh)
            {
                _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 1.6f, trace.X - 3, trace.X + 0.5f), 0.6f);
                StartCoroutine(Bubble(nello, "Buongiorno, pecore.", 1.8f));
                StartCoroutine(Walk(ottavia, ottaviaAt));
                StartCoroutine(Walk(nello, nelloAt));
                yield return Walk(fosco, trace);
                yield return Bubble(fosco, "Non hanno belato. Brutto segno.", 1.8f);
                _eachFrame = null;
            }
            ottavia.Figure.Left = true;
            Look(Shot.Scene, trace.X + 1.4f, 0.9f);
            yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Beast.Grass(State));
            State.GoTo(Steps.Tana);
        }

        /// <summary>L'orsa davanti alla tana, con i cuccioli dietro.</summary>
        private void AddBear(Spot at)
        {
            Add("orsa", "orsa", at).Figure.Left = true;
            for (var i = 0; i < PastureFight.CubsAt.Length; i++) Add("cucciolo" + i, "cucciolo", PastureFight.CubsAt[i]).Figure.Left = i == 0;
        }

        /// <summary>I tre dove cominceranno a combattere.</summary>
        private void AddParty()
        {
            AddFosco(PastureFight.FoscoFrom(State), 0);
            Add(Cast.Ottavia, Cast.Ottavia, PastureFight.OttaviaAt);
            Add(Cast.Nello, Cast.Nello, PastureFight.NelloAt);
        }

        private IEnumerator Den()
        {
            var walking = State.line == 0 && _rig.Place?.Id == "pascoli" && Find(Cast.Nello) != null;
            if (walking)
            {
                // Dalle tracce alla tana senza stacchi.
                Shown fosco = Find(Cast.Fosco), ottavia = Find(Cast.Ottavia), nello = Find(Cast.Nello);
                AddBear(PastureFight.BearAt);
                ottavia.Figure.Left = false;
                _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 3, PastureFight.TraceAt.X + 1.4f, -1), 0.6f);
                StartCoroutine(Walk(ottavia, new Spot(-9.5f, 1.4f), PastureFight.OttaviaAt));
                StartCoroutine(Walk(nello, new Spot(-10, 2.4f), PastureFight.NelloAt));
                yield return Walk(fosco, new Spot(-10.5f, 0.8f), PastureFight.FoscoAt);
                if (State.Has(Beast.Ambush)) yield return Walk(fosco, new Spot(-3.6f, -0.9f), new Spot(-3.7f, -2.7f), PastureFight.LedgeAt);
                _eachFrame = null;
            }
            else
            {
                yield return Curtain(true);
                Enter("pascoli");
                ClearFigures();
                AddParty();
                AddBear(PastureFight.BearAt);
            }
            _rig.Pace = 0.03f;
            Look(Shot.Above, 2.5f, -0.5f, 0, !walking);
            yield return Curtain(false);
            yield return new WaitForSeconds(1.4f);
            yield return Talk(() => Beast.Den(State));
            _rig.Pace = 0.06f;
            State.GoTo(Beast.Peaceful(State) ? Steps.Cuccioli : Steps.Attesa);
        }

        /// <summary>Il bracconiere arriva al tramonto; l'orsa non aspetta nessuno.</summary>
        private IEnumerator BeforeTheDen()
        {
            var hunt = Beast.Result(State) == Beast.Ending.Hunt;
            if (hunt && State.line == 0) Clock.Until(State, 18.8f);
            if (hunt || _rig.Place?.Id != "pascoli" || Find("orsa") == null)
            {
                yield return Curtain(true);
                Enter("pascoli");
                _rig.Evening = hunt;
                ClearFigures();
                AddParty();
                if (hunt)
                    foreach (var f in PastureFight.Foes(State)) Add(f.id, f.kind, f.At).Figure.Left = true;
                else AddBear(PastureFight.BearAt);
                Look(Shot.Above, 2.5f, -0.5f, 0, true);
                yield return Curtain(false);
            }
            yield return Talk(() => Beast.Before(State));
            State.OpenFight();
        }

        private IEnumerator PastureBattle()
        {
            Enter("pascoli");
            var hunt = Beast.Result(State) == Beast.Ending.Hunt;
            _rig.Evening = hunt;
            yield return Battle(hunt ? "Possiamo ancora parlarne. No? No." : "Brava. Buona. Seduta.", hunt ? "Si è arreso. A me. L’avete visto?" : Beast.Result(State) == Beast.Ending.Heal ? "Si è seduta davvero." : "Non mi sento meglio.");
            yield return Curtain(true);
            _rig.Evening = false;
        }

        private IEnumerator AfterTheDen()
        {
            yield return Curtain(true);
            Enter("pascoli");
            ClearFigures();
            _rig.SetLamp(true);
            var end = Beast.Result(State);
            _rig.Evening = end == Beast.Ending.Hunt && !State.Has(Beast.Lost);
            var den = PastureFight.DenAt;
            AddFosco(new Spot(den.X - 2.3f, den.D + 1.9f), 0);
            Add(Cast.Nello, Cast.Nello, new Spot(den.X - 0.9f, den.D + 1.7f)).Figure.Left = true;
            Add(Cast.Ottavia, Cast.Ottavia, new Spot(den.X - 3.3f, den.D + 3));
            if (end == Beast.Ending.Hunt) Add(Cast.Poacher, Cast.Poacher, new Spot(den.X + 1.5f, den.D + 2.1f)).Figure.Left = true;
            else AddBear(new Spot(den.X + 1.3f, den.D + 1));
            if (end == Beast.Ending.Kill) Find("orsa").Figure.Once("death", 60);
            Look(Shot.Scene, den.X - 0.6f, den.D + 1.8f, 0, true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Beast.After(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
                if (c.Cost > 0 || c.Fact == Beast.NelloKnows) _rig.Sparks(Find(Cast.Nello).Figure.Feet + Vector3.up * 0.8f, Violet, 16);
            });
            yield return Curtain(true);
            _rig.Evening = false;
            Beast.Descend(State);
            Clock.Pass(State, 5);
            State.GoTo(Steps.RitornoPascoli);
        }

        /// <summary>Il pomeriggio dopo, davanti alla casa del capo.</summary>
        private IEnumerator ChiefsDoor()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, TownDay.ChiefHour);
            OpenDay();
            var (shepherd, bound) = _day.AtTheChief();
            ShowTown();
            void Beside(string who, Spot at)
            {
                var f = Add(who, who, at).Figure;
                f.OpenSky = true;
                f.Ground = TownMap.Height(at);
                f.Left = true;
            }
            Beside(Cast.Shepherd, shepherd);
            if (Beast.Result(State) == Beast.Ending.Hunt) Beside(Cast.Poacher, bound);
            _rig.Hour = _day.S.hour;
            var door = _day.TalkPlace;
            LookAtTalk(door.Door, new Vector3(door.Camera.X, door.Camera.Y, door.Camera.D), true);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => Beast.Home(State));
            Beast.Finish(State);
            yield return Curtain(true);
            _day.S.talk = "";
            LeaveTown();
            yield return Tell($"Fosco è al livello 3: {State.MaxHp} punti vita e {Spells.Charges(State.level)} cariche per scontro. A te tornano {Beast.Reward} di Potere.",
                "Nello resta nel gruppo. Combatte da solo, e quando qualcuno sta male prova a pregare.");
            State.GoTo(Steps.TerzaNotte);
        }
    }
}
#endif
