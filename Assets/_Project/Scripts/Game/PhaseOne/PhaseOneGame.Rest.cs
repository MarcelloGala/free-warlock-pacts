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

        /// <summary>Un riposo breve: si fasciano, dicono due parole, e per due ore restano dove sono. Vale anche visto dalla mappa.</summary>
        private IEnumerator ShortRest()
        {
            yield return Curtain(true);
            Gather(Clock.Dark(State.Hour) > 0.5f);
            yield return Curtain(false);
            var began = Clock.Now(State);
            float Waited() => Clock.Now(State) - began;
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Rest.Talk(State));
            yield return Linger("Riparti", Mathf.Max(0, Rest.Hours - Waited()) * Timing.IdleHour, passing: dt => Clock.Pass(State, dt / Timing.IdleHour));
            var before = _shown.Keys.ToDictionary(who => who, who => Rest.Hp(State, who));
            // Finché dura il racconto la mappa del mondo può non essere ancora aperta.
            State.GoTo(State.InWorld ? Trip.Rested(Waited()) : Rest.Again(State, Waited()));
            foreach (var p in before)
            {
                var gained = Rest.Hp(State, p.Key) - p.Value;
                if (gained <= 0) continue;
                Rise(_shown[p.Key], "+" + gained, HealColor);
                _rig.Sparks(_shown[p.Key].Figure.Feet + Vector3.up * 0.8f, HealColor, 10);
            }
            if (!_away) yield return new WaitForSeconds(1.6f);
            yield return Curtain(true);
            _rig.Evening = false;
        }

        /// <summary>Un riposo lungo: la sera insieme, poi si addormentano e comincia il sogno.</summary>
        private IEnumerator LongRest()
        {
            yield return Curtain(true);
            Gather(true);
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

        /// <summary>Ha vinto un altro: l'ultimo sogno, e poi cento anni dopo.</summary>
        private IEnumerator Century()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Ages.Dream(State));
            yield return Awaken();
            Ages.Wake(State, Trip.Map);
            State.GoTo(Steps.Mondo);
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
    }
}
#endif
