#if FWP_URP
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La seconda notte: il sogno, la scelta dei poteri, la prova contro i lupi sognati.</summary>
    public sealed partial class PhaseOneGame
    {
        private IEnumerator SecondNight()
        {
            yield return Curtain(true);
            if (State.line == 0) yield return Tell("Quella notte, in locanda, Fosco si addormenta con gli stivali ai piedi. Tu lo aspettavi.");
            yield return DreamPlace();
            yield return Talk(() => Lesson.Night(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            });
            State.GoTo(Steps.Poteri);
        }

        /// <summary>Fosco davanti alla tela, a sipario aperto.</summary>
        private IEnumerator DreamPlace()
        {
            Enter("sogno");
            ClearFigures();
            AddFosco(new Spot(0, 0.6f), 1);
            Look(Shot.Scene, 0, 0.4f, 0, true);
            yield return Curtain(false);
        }

        private IEnumerator ChoosePowers()
        {
            if (_rig.Place?.Id != "sogno" || Find(Cast.Fosco) == null)
            {
                yield return Curtain(true);
                yield return DreamPlace();
            }
            var cantrip = Spells.Cantrips.FirstOrDefault(s => State.spells.Contains(s.Act.ToString()));
            var spell = Spells.Common.FirstOrDefault(s => State.spells.Contains(s.Act.ToString()));
            var done = false;
            void Show()
            {
                IEnumerable<PhaseOneView.PowerCard> Cards(Spell[] all, Spell chosen, System.Action<Spell> pick) => all.Select(s => new PhaseOneView.PowerCard
                {
                    Name = s.Name, Cost = s.Cost, Text = s.Text, On = s == chosen, Go = () =>
                    {
                        pick(s);
                        Show();
                    }
                });
                _view.ShowPowers($"Livello {State.level}: cosa gli insegni?", $"{Spells.Web.Name}, che impara sempre. {Spells.Web.Text}",
                    ("Un trucchetto", Cards(Spells.Cantrips, cantrip, s => cantrip = s)), ("Una magia", Cards(Spells.Common, spell, s => spell = s)),
                    cantrip != null && spell != null ? "Insegnaglieli" : "Scegli un trucchetto e una magia", cantrip != null && spell != null, () => done = true);
            }
            Show();
            while (!done) yield return null;
            _view.HidePowers();
            Spells.Learn(State, cantrip.Act, spell.Act);
            var fosco = Find(Cast.Fosco);
            fosco.Figure.Once("cast", 10);
            for (var i = 0; i < 3; i++)
            {
                _rig.Sparks(fosco.Figure.Feet + Vector3.up * (0.4f + i * 0.4f), Violet, 14);
                yield return new WaitForSeconds(0.25f);
            }
            fosco.Figure.Flash = 1;
            yield return new WaitForSeconds(0.6f);
            State.GoTo(Steps.Prova);
        }

        private IEnumerator Trial()
        {
            yield return Curtain(true);
            Enter("bosco");
            _rig.Evening = true;
            ClearFigures();
            AddFosco(WoodsFight.DreamerAt, 1);
            Add(Cast.Ottavia, Cast.Ottavia, WoodsFight.OttaviaAt);
            foreach (var w in WoodsFight.Nightmare(State).Where(f => !f.mine)) Add(w.id, w.kind, w.At).Figure.Left = true;
            Look(Shot.Above, 2.5f, -0.5f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Lesson.Before);
            State.OpenFight();
        }

        private IEnumerator TrialBattle()
        {
            Enter("bosco");
            _rig.Evening = true;
            yield return Battle("È un sogno. È solo un sogno. Morde lo stesso.", "Sono bravissimo, quando dormo.");
            yield return Curtain(true);
            _rig.Evening = false;
        }

        private IEnumerator AfterTrial()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Lesson.After(State));
            var pick = State.picks[State.picks.Count - 1];
            if (pick == Lesson.Change)
            {
                State.GoTo(Steps.Poteri);
                yield break;
            }
            yield return Curtain(true);
            if (pick == Lesson.Again)
            {
                State.GoTo(Steps.Prova);
                yield break;
            }
            State.day++;
            State.GoTo(Steps.Mattina);
        }
    }
}
#endif
