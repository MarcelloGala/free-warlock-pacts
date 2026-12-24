#if FWP_URP
using System.Collections;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La strada: il bosco, Ottavia, tre nemici, e la sera attorno al fuoco.</summary>
    public sealed partial class PhaseOneGame
    {
        private IEnumerator Road()
        {
            _rig.Evening = false;
            Enter("strada");
            ClearFigures();
            if (State.line == 0)
            {
                var fosco = AddFosco(new Spot(-22.5f, 1), 0);
                Look(Shot.Walk, -16.5f, 0.6f, 0, true);
                yield return Curtain(false);
                _view.Hint("In viaggio la strada la sceglie lui. Tu lo guardi.");
                _eachFrame = _ => Look(Shot.Walk, Mathf.Clamp(fosco.Figure.At.X + 1.6f, -16.5f, 2), 0.6f);
                var arrived = false;
                IEnumerator Go()
                {
                    yield return Walk(fosco, new Spot(-16.5f, 1.7f), new Spot(-11, 1.2f), RoadFight.FoscoAt);
                    arrived = true;
                }
                StartCoroutine(Go());
                yield return new WaitForSeconds(2.6f);
                yield return Bubble(fosco, "Alberi. Mi ricordavo che fossero più bassi.", 2.3f);
                yield return new WaitForSeconds(0.9f);
                _view.Hint(null);
                yield return Bubble(fosco, State.devotion < 0 ? "Se cammino piano, forse non se ne accorge." : "Quella voce è gentile. All’inizio delle frasi.", 2.5f);
                while (!arrived) yield return null;
                _eachFrame = null;
            }
            else AddFosco(RoadFight.FoscoAt, 0);

            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, RoadFight.OttaviaAt);
            ottavia.Figure.Left = true;
            foreach (var (id, kind, at) in new[] { ("goblin1", "goblin", RoadFight.GoblinAt), ("goblin2", "goblin-storto", RoadFight.OtherGoblinAt), ("lupo", "lupo", RoadFight.WolfAt) })
                Add(id, kind, at).Figure.Left = true;
            Look(Shot.Scene, -4, 0.8f, 0, _view.Curtain >= 1);
            yield return Curtain(false);
            yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Dialogues.MeetOttavia);
            State.OpenFight();
        }

        private IEnumerator RoadBattle()
        {
            _rig.Evening = false;
            Enter("strada");
            yield return Battle("Siamo in due contro tre. Io contavo di scappare.", "Abbiamo vinto. Abbiamo? Sì, c’eri anche tu.");
            yield return Curtain(true);
        }

        private IEnumerator Campfire()
        {
            yield return Curtain(true);
            if (State.line == 0) Clock.Until(State, 20.5f);
            _rig.Evening = true;
            Enter("strada");
            ClearFigures();
            var at = RoadFight.CampAt;
            var fosco = AddFosco(new Spot(at.X - 1.75f, at.D + 0.35f), 0);
            var ottavia = Add(Cast.Ottavia, Cast.Ottavia, new Spot(at.X + 1.75f, at.D + 0.35f));
            fosco.Figure.Left = false;
            ottavia.Figure.Left = true;
            fosco.Figure.Play("sit");
            ottavia.Figure.Play("sit");
            Look(Shot.Scene, at.X, at.D, 0, true);
            if (State.line == 0) yield return Tell(Dialogues.CampTale(State));
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Dialogues.Camp(State));
            yield return Curtain(true);
            State.GoTo(Steps.VersoGormash);
        }
    }
}
#endif
