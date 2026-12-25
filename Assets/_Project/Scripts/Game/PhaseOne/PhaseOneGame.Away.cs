#if FWP_URP
using System.Collections;
using FreeWarlockPacts.Core.PhaseOne;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Le missioni vanno avanti da sole. Finché non si va a vedere, sopra la scena resta la mappa: sotto, il capitolo gira come sempre, con le stesse
    /// battute e gli stessi colpi, e chi entra lo trova al punto in cui è arrivato. Quali tappe lo dice <see cref="Away"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>C'è una scena in corso, ma a schermo c'è la mappa.</summary>
        private bool _away;
        /// <summary>Il giocatore ha chiesto di vederli mentre la scena cambia: si entra appena si apre.</summary>
        private bool _wanted;
        /// <summary>Com'è il sipario della scena sotto la mappa.</summary>
        private float _veil;
        /// <summary>La riga di racconto che si legge adesso sulla mappa.</summary>
        private string _told;
        /// <summary>Quanto dura una sera insieme se nessuno la guarda.</summary>
        private const float AwayRest = 8;

        private float Veil => _away ? _veil : _view.Curtain;
        /// <summary>Sulla mappa anche le missioni vanno alla velocità della strada.</summary>
        private float Haste => _away ? RoadSpeed : 1;
        /// <summary>Questa scena va avanti anche senza nessuno che guarda. Quelle di un altro warlock si aprono apposta per guardarle.</summary>
        private bool OnTheirOwn => _guest == null && Watched == null && Away.Goes(State.step);
        private bool CanStepAway => !_away && !_onMap && OnTheirOwn;

        private void ListenAway() => _view.AwayAsked += () =>
        {
            if (Playing && CanStepAway) StepOut();
        };

        /// <summary>Dalla scena alla mappa, senza stacchi: sotto, loro continuano.</summary>
        private void StepOut()
        {
            var veil = _view.Curtain;
            _joined = false;
            _view.HideTalk();
            SitDown();
            _view.HideDark();
            _view.HideSpoils();
            _view.ShowFight(false);
            // Chi se ne va lascia il filo.
            if (_fight != null) State.taut = false;
            OpenMap();
            _view.Curtain = 0;
            StepAway();
            _veil = veil;
        }

        /// <summary>Prima di una tappa: quelle che vanno avanti da sole si seguono dalla mappa, le altre si guardano.</summary>
        private IEnumerator Stand(string step)
        {
            // La mappa se la apre la tappa, e se c'è già non si vede nessuno stacco.
            if (Away.OnMap(step)) yield break;
            if (_away && !Away.Goes(step))
            {
                _away = false;
                yield return Curtain(true);
                CloseMap();
            }
            else if (CanStepAway)
            {
                OpenMap();
                yield return Curtain(false);
                StepAway();
            }
        }

        /// <summary>La strada è finita. Se la tappa dopo va avanti da sola si resta sulla mappa.</summary>
        private IEnumerator LeaveMap(string next)
        {
            if (Away.Goes(next))
            {
                StepAway();
                yield break;
            }
            yield return Curtain(true);
            CloseMap();
        }

        private void StepAway()
        {
            if (_peeking) Peek(false);
            SetNear(false);
            _away = true;
            _veil = 1;
            _told = null;
            _view.WorldButtons(("Vai a vedere", false, GoSee));
        }

        /// <summary>Il giocatore va a vedere: la scena è già lì. Se combattono, prende il filo.</summary>
        private void GoSee()
        {
            if (!Playing || !_away || State.step == Steps.Fine) return;
            // Tra una scena e l'altra ci sarebbe solo nero: si aspetta qui che comincino.
            _wanted = _veil > 0.5f;
            if (_wanted)
            {
                _view.WorldButtons(("Un attimo, arrivano", false, () => { }));
                return;
            }
            _away = false;
            CloseMap();
            _view.Curtain = 0;
            if (_fight == null) return;
            if (!_fight.S.over) State.taut = true;
            ShowFightBar();
        }

        private string AwayTitle => Errands.Of(State) is { } job && State.step == Steps.RitornoLavoro ? job.Title : Trip.Stop?.Name ?? "In missione";

        private string _awayNow;

        /// <summary>Cosa stanno facendo, in basso e tra le notizie.</summary>
        private void TellAway()
        {
            var now = _told ?? Away.Doing(State);
            _view.WorldVoice(now, _told != null);
            if (now == _awayNow) return;
            _awayNow = now;
            TellNews();
        }
    }
}
#endif
