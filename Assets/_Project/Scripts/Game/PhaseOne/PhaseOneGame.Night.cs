#if FWP_URP
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// IN PROVA. Di notte, dentro un paese: si vede chi dorme, si sceglie, e si entra nel suo sogno. Le regole stanno in <see cref="Sleepers"/>.
    /// Spento dalle opzioni non c'è nemmeno il bottone, e il resto va avanti uguale.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        private SleepTalk _sleeper;
        private Sleepers.Sleeper _asleep;

        private void ListenNight()
        {
            _view.NightAsked += () =>
            {
                if (CanSleepwalk) ShowSleepers();
            };
            _view.SleeperPicked += EnterDream;
            _view.DreamTyped += TellWords;
            _view.BubbleDropped += (b, text) =>
            {
                if (_dreaming) _view.DreamText(Sleepers.Drop(_main, _sleeper, text, b));
            };
            _view.DreamSaid += text =>
            {
                if (_dreaming && Sleepers.Speak(_main, _sleeper, text)) ShowDream(false);
            };
            _view.DreamLeft += () =>
            {
                if (_dreaming) LeaveDream(_sleeper.over ? $"{_asleep.Name} non dorme più, stanotte. A {_place.Name} qualcuno comincia a fare domande." : null);
            };
            _view.DreamSent += () =>
            {
                if (_dreaming && Sleepers.Send(_main, _sleeper)) LeaveDream($"{_asleep.Name} si sveglierà convinto che l’idea sia sua. Adesso tocca aspettare.".Replace("convinto", _asleep.Bed.EndsWith("-f") ? "convinta" : "convinto"));
            };
        }

        private bool CanSleepwalk => _peeking && !_dreaming && _outing == null && _game.OptDreams && Sleepers.Ready(_main, _place.Id);

        /// <summary>Più volte al secondo mentre si è dentro un luogo.</summary>
        private void NightFrame()
        {
            // Dove non si è ancora passati di sera la gente non ha ancora un nome.
            if (_game.OptDreams && Sleepers.Open(_main) && Visits.IsNight(_main.Hour) && Residents.Find(_main, _place.Id) == null) Residents.Open(_main, WorldMap, _place.Id);
            var can = CanSleepwalk;
            _view.NightReady(can);
            if (!can) _view.HideSleepers();
        }

        private void ShowSleepers() => _view.ShowSleepers(_place.Name, Sleepers.Report(_main, _place.Id), Sleepers.Asleep(_main, _place.Id));

        private void EnterDream(int who)
        {
            if (!CanSleepwalk)
            {
                _view.HideSleepers();
                return;
            }
            _asleep = Sleepers.Asleep(_main, _place.Id).FirstOrDefault(x => x.Id == who);
            _sleeper = _asleep == null ? null : Sleepers.Enter(_main, _place.Id, who);
            if (_sleeper == null)
            {
                // L'elenco era vecchio: si rifà.
                ShowSleepers();
                return;
            }
            _dreaming = true;
            KeepTime();
            ShowDream(true);
        }

        private void ShowDream(bool fresh)
        {
            var (s, k) = (_main, _sleeper);
            _view.ShowDream(new DreamPage
            {
                Name = _asleep.Name, Bed = _asleep.Bed, Said = k.said, Answer = k.answer, Fear = k.fear, Awake = k.over, Power = s.power, Ready = k.ready, Wait = k.ready ? Sleepers.WhyNot(s, k) : null,
                Names = Sleepers.Names(s, k), Threads = Sleepers.Threads(s, k), Offers = Sleepers.Offers(s, k)
            }, fresh);
        }

        private void TellWords(string text)
        {
            if (!_dreaming || _sleeper.over) return;
            var cost = Sleepers.CostOf(_main, _sleeper, text);
            _view.DreamWords(Sleepers.Words(_main, _sleeper, text), cost, cost <= _main.power);
        }

        /// <summary>Si torna a vedere chi dorme.</summary>
        private void LeaveDream(string news)
        {
            Sleepers.Leave(_sleeper);
            EndDream();
            if (news != null) _view.Toast(news, 6);
            if (CanSleepwalk) ShowSleepers();
        }

        private void EndDream()
        {
            _dreaming = false;
            _sleeper = null;
            _view.HideDream();
            KeepTime();
        }

        private void CloseNight()
        {
            if (_dreaming) EndDream();
            _view.HideNight();
        }
    }
}
#endif
