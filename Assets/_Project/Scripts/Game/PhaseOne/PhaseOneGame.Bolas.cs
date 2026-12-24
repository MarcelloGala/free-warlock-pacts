#if FWP_URP
using System;
using System.Collections;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Bolas all'accampamento, all'alba. Cosa dice e cosa scambia sta in <see cref="Bolas"/>.</summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>L'albero secco dietro al fuoco, e quanto è alta la forcella su cui sta Bolas.</summary>
        private const float TreeAside = 0.05f, TreeBehind = 1.5f, Perch = 2.75f;

        private IEnumerator OwlAtDawn()
        {
            yield return Curtain(true);
            if (!State.bolas.gone)
            {
                var owl = Camp(true);
                _eachFrame = Twitch(owl);
                yield return Curtain(false);
                if (State.line == 0) yield return new WaitForSeconds(0.9f);
                yield return Talk(() => Bolas.Talk(State));
                yield return Curtain(true);
                _eachFrame = null;
                Bolas.Close(State);
                // Il discorso dopo riparte da capo, anche se si ricarica qui.
                State.GoTo(State.step);
                _game.SavePhaseOne();
            }
            if (State.bolas.gone)
            {
                Camp(false);
                yield return new WaitForSeconds(1.2f);
                yield return Curtain(false, 1.6f);
                yield return Talk(() => Bolas.Morning(State));
                yield return Curtain(true, 1.6f);
                Bolas.Bury(State);
            }
            _rig.Evening = false;
            _rig.Hour = 10;
            State.GoTo(Steps.Cammino);
        }

        /// <summary>L'accampamento in mezzo al bosco, con il gufo sull'albero (e allora lo rende) o senza.</summary>
        private Shown Camp(bool visit)
        {
            _rig.Evening = visit;
            _rig.Hour = State.Hour;
            Enter("strada");
            ClearFigures();
            var at = RoadFight.CampAt;
            AddFosco(new Spot(at.X - 1.75f, at.D + 0.35f), 0).Figure.Play("sit");
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, new Spot(at.X + 1.75f, at.D + 0.35f));
            ottavia.Figure.Left = true;
            ottavia.Figure.Play("sit");
            if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(at.X + 3, at.D + 0.9f)).Figure.Left = true;
            Add("albero-morto", "albero-morto", new Spot(at.X + TreeAside, at.D - TreeBehind));
            // Dal basso: lui sta in alto al centro, e nessuno ci arriva.
            _rig.Offset = new Vector3(0, 1.2f, -8.6f);
            Look(Shot.Talk, at.X, at.D, 0.75f, true);
            if (!visit) return null;
            var owl = Add(Cast.Bolas, Cast.Bolas, new Spot(at.X, at.D - TreeBehind + 0.06f));
            owl.Figure.Sunk = -Perch;
            return owl;
        }

        /// <summary>Si guarda intorno di scatto, a intervalli irregolari, e ogni tanto fa un mezzo passo.</summary>
        private Action<float> Twitch(Shown owl)
        {
            var home = owl.Figure.At;
            var wait = 0.6f;
            return dt =>
            {
                wait -= dt;
                if (wait > 0) return;
                wait = UnityEngine.Random.value < 0.35f ? 0.14f : UnityEngine.Random.Range(0.5f, 2.2f);
                owl.Figure.Left = !owl.Figure.Left;
                if (UnityEngine.Random.value < 0.4f) _rig.Put(owl.Figure, new Spot(home.X + UnityEngine.Random.Range(-0.12f, 0.12f), home.D));
            };
        }
    }
}
#endif
