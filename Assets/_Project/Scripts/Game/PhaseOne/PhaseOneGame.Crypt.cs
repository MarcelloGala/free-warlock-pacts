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
                while (!touched) yield return null;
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
            yield return Talk(() => Dialogues.Awakening(State));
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

        /// <summary>Dal bozzolo alla porta: è la prima volta che il giocatore lo muove. Poi spunta il goblin.</summary>
        private IEnumerator Threshold()
        {
            Enter("cripta");
            var fosco = Find(Cast.Fosco) ?? AddFosco(FirstFight.CocoonAt, 1);
            fosco.Figure.Pull = 1;
            _rig.Focus = fosco.Figure;
            Look(Shot.Low, cut: _view.Curtain >= 1);
            yield return Curtain(false);
            _view.Hint("Il filo è teso: lo muovi tu. Tocca il pavimento per portarlo verso la porta, a destra.");
            yield return Stroll(fosco, FirstFight.DoorAt, FirstFight.DoorReach);
            _view.Hint(null);
            var hp = State.goblinHp > 0 ? State.goblinHp : 7;
            var goblin = Add("goblin", "goblin", FirstFight.GoblinFrom, "Goblin", false, hp, 7);
            goblin.Sign.ShowLife(false);
            yield return Walk(goblin, FirstFight.GoblinAt);
            State.OpenFight(fosco.Figure.At);
        }

        /// <summary>A passeggio, senza turni: va dove si tocca, finché arriva vicino alla meta.</summary>
        private IEnumerator Stroll(Shown who, Spot goal, float near)
        {
            List<Spot> path = null;
            _floorTapped = to =>
            {
                var found = new MoveField(_rig.Arena, who.Figure.At, new Spot[0], 60).PathTo(to);
                if (found == null || found.Count < 2) return;
                path = found;
                path.RemoveAt(0);
                _rig.Marks.Clear();
                _rig.Marks.Ring(to.X, to.D, 0.33f, new Color32(227, 204, 255, 255));
            };
            var walked = false;
            while (path != null || !walked || who.Figure.At.To(goal) >= near)
            {
                yield return null;
                if (path == null) continue;
                who.Figure.Play("walk", 11);
                for (var left = Time.deltaTime * 4.6f * Pace; left > 0 && path.Count > 0;)
                {
                    Spot at = who.Figure.At, to = path[0];
                    var l = at.To(to);
                    who.Figure.Face(to);
                    _rig.Put(who.Figure, l <= left ? to : at.Toward(to, left / l));
                    if (l <= left) path.RemoveAt(0);
                    left -= l;
                }
                if (path.Count > 0) continue;
                path = null;
                walked = true;
                who.Figure.Play("idle");
                _rig.Marks.Clear();
            }
            _floorTapped = null;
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
