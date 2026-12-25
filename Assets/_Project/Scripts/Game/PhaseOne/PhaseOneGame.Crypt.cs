#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il risveglio: il bozzolo, il patto, il goblin alla porta.</summary>
    public sealed partial class PhaseOneGame
    {
        private static Vector3 Cocoon(float height) => new Vector3(-6.9f, height, 4.1f);

        private IEnumerator Dark()
        {
            for (; State.line < Dialogues.Dark.Length; State.line++) yield return Tell(Dialogues.Dark[State.line]);
            State.GoTo(Steps.Risveglio);
        }

        private IEnumerator Awakening()
        {
            Enter("cripta");
            ClearFigures();
            var fosco = AddFosco(FirstFight.CocoonAt, -1);
            if (State.line > 0)
            {
                Look(Shot.Scene, -6.6f, -3.4f, 0.8f, true);
                yield return Curtain(false);
            }
            else
            {
                _rig.SetCocoon(false);
                fosco.Figure.Visible = false;
                Look(Shot.Above, -4, -1, 0, true);
                yield return Curtain(false);
                _rig.Pace = 0.018f;
                Look(Shot.Scene, -6.6f, -3.4f, 0.8f);
                yield return new WaitForSeconds(3.6f);
                _view.Hint("Tocca il bozzolo");
                var touched = false;
                _tapped = () => touched = true;
                for (var left = Timing.Cocoon; !touched && left > 0; left -= Time.deltaTime) yield return null;
                _tapped = null;
                _view.Hint(null);
                for (var i = 0; i < 3; i++)
                {
                    _rig.Sparks(Cocoon(1.4f + i * 0.5f), Violet);
                    _rig.Shake = 0.06f;
                    yield return new WaitForSeconds(0.42f);
                }
                yield return StepOut(fosco, 1.7f);
                yield return new WaitForSeconds(0.5f);
                _rig.Pace = 0.06f;
            }
            yield return Talk(() => Dialogues.Awakening(State), atOnce: true);
            State.GoTo(Steps.Patto);
        }

        /// <summary>Il bozzolo si apre e Fosco ci si ritrova seduto davanti.</summary>
        private IEnumerator StepOut(Shown fosco, float sitting)
        {
            _rig.SetCocoon(true);
            _rig.Sparks(Cocoon(2), Pale, 40);
            _rig.Shake = 0.18f;
            fosco.Figure.Visible = true;
            fosco.Figure.Flash = 1;
            fosco.Figure.Play("sit");
            yield return new WaitForSeconds(sitting);
            fosco.Figure.Play("idle");
        }

        private IEnumerator Pact()
        {
            Enter("cripta");
            var fosco = Find(Cast.Fosco) ?? AddFosco(FirstFight.CocoonAt, 0);
            fosco.Figure.Pull = 1;
            Look(Shot.Eyes, -6.2f, -3, 0.8f, _view.Curtain >= 1);
            yield return Curtain(false);
            if (State.line == 0)
            {
                yield return new WaitForSeconds(0.9f);
                for (var i = 0; i < 5; i++)
                {
                    _rig.Sparks(fosco.Figure.Feet + Vector3.up * (0.5f + i * 0.25f), i % 2 == 0 ? Violet : Color.white, 16);
                    fosco.Figure.Flash = 0.9f;
                    _rig.Shake = 0.05f;
                    yield return new WaitForSeconds(0.26f);
                }
                yield return new WaitForSeconds(0.7f);
            }
            yield return Talk(() => Dialogues.Pact, atOnce: true);
            State.GoTo(Steps.Soglia);
        }

        /// <summary>Dal bozzolo alla porta, da solo. Poi spunta il goblin.</summary>
        private IEnumerator Threshold()
        {
            Enter("cripta");
            var fosco = Find(Cast.Fosco) ?? AddFosco(FirstFight.CocoonAt, 1);
            fosco.Figure.Pull = 0;
            _rig.Focus = fosco.Figure;
            Look(Shot.Low, cut: _view.Curtain >= 1);
            yield return Curtain(false);
            _view.Hint("Il filo è molle: cammina da solo. Lo tiri tu solo quando combatte.");
            yield return Walk(fosco, new MoveField(_rig.Arena, fosco.Figure.At, new Spot[0], 60).PathTo(FirstFight.FoscoAt));
            var hp = State.goblinHp > 0 ? State.goblinHp : 7;
            var goblin = Add("goblin", "goblin", FirstFight.GoblinFrom, "Goblin", false, hp, 7);
            goblin.Sign.ShowLife(false);
            yield return Walk(goblin, FirstFight.GoblinAt);
            _view.Hint(null);
            State.OpenFight();
        }

        private IEnumerator CryptFight()
        {
            Enter("cripta");
            return Battle(State.deaths > 0 ? "Ancora lui. E stavolta sembra più lui spaventato di me." : "C’è qualcuno. Ha un coltello. Perché ha un coltello?", "Ho vinto. O hai vinto tu? Non mi piace questa domanda.");
        }

        /// <summary>È morto: i fili lo rifanno nel bozzolo. La prima volta scopre com'è fatto.</summary>
        private IEnumerator Rebirth()
        {
            yield return Curtain(true);
            Enter("cripta");
            ClearFigures();
            _rig.SetLamp(true);
            var fosco = AddFosco(FirstFight.CocoonAt, -1);
            _rig.SetCocoon(State.line > 0);
            fosco.Figure.Visible = State.line > 0;
            Look(Shot.Scene, -6.6f, -3.4f, 0.8f, true);
            yield return Curtain(false);
            if (State.line == 0)
            {
                yield return new WaitForSeconds(0.9f);
                yield return StepOut(fosco, 1.3f);
            }
            yield return Talk(() => Dialogues.Remade(State.deaths));
            State.GoTo(Steps.Soglia);
        }

        private IEnumerator Victory()
        {
            Enter("cripta");
            var fosco = Find(Cast.Fosco) ?? AddFosco(FirstFight.FoscoAt, 1);
            Look(Shot.Low, cut: _view.Curtain >= 1);
            yield return Curtain(false);
            yield return Talk(() => Dialogues.AfterGoblin(State));
            _rig.Focus = fosco.Figure;
            var out1 = new Spot(6.2f, 2.3f);
            yield return Walk(fosco, new MoveField(_rig.Arena, fosco.Figure.At, new Spot[0], 60).PathTo(out1));
            yield return Walk(fosco, new Spot(8.7f, 2.2f));
            yield return Curtain(true);
            State.GoTo(Steps.Partenza);
        }
    }
}
#endif
