#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

using Joint = FreeWarlockPacts.Core.PhaseOne.Joint;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>I lavori fatti da due gruppi: il tavolo dove si decide se chiamare gli altri, e gli altri nelle scene. Regole e parole sono in <see cref="Joint"/>.</summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>In locanda, con il foglio o la lettera in mano. L'altro warlock c'è solo se è già in città.</summary>
        private IEnumerator JointCouncil()
        {
            yield return Curtain(true);
            Gather(false);
            if (Joint.InTown(State)) Strangers(new[] { State.joint.who });
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Joint.Council(State, WorldMap));
            yield return Curtain(true);
            State.GoTo(Joint.Settle(State, WorldMap));
            Board.Sync();
        }

        private static readonly Spot[] Row = { new Spot(0, 0), new Spot(-1.5f, 0.9f), new Spot(-2.2f, -0.7f) };
        private static Spot Beside(Spot first, int i) => new Spot(first.X + Row[i % Row.Length].X, first.D + Row[i % Row.Length].D);

        /// <summary>Chi lavora con loro, in fila dietro a chi sta in <paramref name="first"/>.</summary>
        private List<Shown> Follow(Spot first) => Joint.Company(State).Select((who, i) => Add(who, who, Beside(first, i))).ToList();
    }
}
#endif
