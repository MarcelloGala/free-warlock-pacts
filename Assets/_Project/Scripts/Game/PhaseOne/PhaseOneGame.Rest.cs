#if FWP_URP
using System.Collections;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>I riposi del gruppo. Quando toccano, quanto curano e cosa viene dopo sta in <see cref="Rest"/>.</summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>La giornata a Gormash è finita: riposano, se serve.</summary>
        private void EndDay() => State.GoTo(Quests.EndOfDay(State));

        /// <summary>Un riposo breve: si fasciano, dicono due parole, passa un'ora.</summary>
        private IEnumerator ShortRest()
        {
            yield return Curtain(true);
            Gather(Clock.Dark(State.Hour) > 0.5f);
            ShowLife(false);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Rest.Talk(State));
            var before = _shown.Keys.ToDictionary(who => who, who => Rest.Hp(State, who));
            // Finché dura il racconto la mappa del mondo può non essere ancora aperta.
            State.GoTo(State.InWorld ? Trip.Rested() : Rest.Again(State)); // subito: chi salva mentre si riposano non deve curarli due volte
            foreach (var p in before)
            {
                var gained = Rest.Hp(State, p.Key) - p.Value;
                if (gained > 0) Rise(_shown[p.Key], "+" + gained, HealColor);
            }
            ShowLife(true);
            yield return Linger("Riparti", Timing.Nap);
            yield return Curtain(true);
            _rig.Evening = false;
        }

        /// <summary>Un riposo lungo: la sera insieme, poi si addormentano e comincia il sogno.</summary>
        private IEnumerator LongRest()
        {
            yield return Curtain(true);
            Gather(true);
            ShowLife(false);
            yield return Curtain(false);
            yield return Linger("Falli dormire", Timing.Evening);
            yield return Curtain(true);
            _rig.Evening = false;
            State.GoTo(Rest.FallAsleep(State));
        }

        /// <summary>Il sogno di un riposo lungo quando non c'è niente da decidere.</summary>
        private IEnumerator RestDream()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Rest.Dream(State), picked: c =>
            {
                if (c.Cost > 0) _rig.Shake = 0.3f;
            });
            yield return Awaken();
            Rest.WakeUp(State);
            State.GoTo(State.afterRest);
        }

        /// <summary>Fosco si sveglia: una luce, e il sogno si chiude.</summary>
        private IEnumerator Awaken()
        {
            var fosco = Find(Cast.Fosco);
            _rig.Sparks(fosco.Figure.Feet + Vector3.up, Color.white, 40);
            fosco.Figure.Flash = 1;
            yield return new WaitForSeconds(0.5f);
            yield return Curtain(true);
        }

        /// <summary>La vita di ognuno sopra la testa.</summary>
        private void ShowLife(bool healed)
        {
            foreach (var s in _shown)
            {
                s.Value.MaxHp = Rest.MaxHp(State, s.Key);
                SetHp(s.Value, Rest.Hp(State, s.Key));
                s.Value.Sign.ShowLife(true);
                if (healed) _rig.Sparks(s.Value.Figure.Feet + Vector3.up * 0.8f, HealColor, 10);
            }
        }
    }
}
#endif
