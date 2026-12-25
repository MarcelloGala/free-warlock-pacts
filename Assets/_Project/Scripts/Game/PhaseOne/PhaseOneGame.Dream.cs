#if FWP_URP
using System.Collections;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La notte nel sogno di Fosco, e il voto della mattina dopo.</summary>
    public sealed partial class PhaseOneGame
    {
        private IEnumerator Dream()
        {
            yield return Curtain(true);
            var fresh = State.line == 0;
            if (fresh) yield return Tell("Fosco dorme. È l’unico posto in cui non può scappare da te.");
            Enter("sogno");
            ClearFigures();
            var fosco = AddFosco(new Spot(0, 0.6f), 1);
            if (fresh)
            {
                Look(Shot.Above, 0, 0, 0, true);
                yield return Curtain(false);
                _rig.Pace = 0.02f;
                Look(Shot.Scene, 0, 0.4f);
                yield return new WaitForSeconds(3);
            }
            else
            {
                Look(Shot.Scene, 0, 0.4f, 0, true);
                yield return Curtain(false);
            }
            yield return Talk(() => Dreams.Night(State), picked: c =>
            {
                if (c.Upset) _rig.Shake = 0.3f;
            });
            _rig.Sparks(fosco.Figure.Feet + Vector3.up, Color.white, 40);
            fosco.Figure.Flash = 1;
            yield return new WaitForSeconds(0.5f);
            yield return Curtain(true);
            Clock.Sleep(State);
            State.GoTo(Steps.Colazione);
        }

        private IEnumerator Breakfast()
        {
            yield return Curtain(true);
            OpenDay();
            _day.AllAtTheTable(false);
            ShowTable();
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Dreams.Breakfast(State));
            yield return Curtain(true);
            LeaveTown();
            Dreams.CloseVote(State);
            State.GoTo(State.Has(Dagna.Late) ? Steps.Pentole : Steps.VersoBosco);
        }
    }
}
#endif
