#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Gormash da governare: si clicca sulla mappa, si sceglie cosa costruire, e si può guardare dall'alto mentre il viaggio continua.
    /// Le regole sono in <see cref="City"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>La scheda della città è aperta (resta aperta anche se nel frattempo c'è un'altra scena), e il paese si sta guardando dall'alto.</summary>
        private bool _cityOpen, _peeking;
        /// <summary>Quello che è successo a Gormash e che non si è ancora letto.</summary>
        private readonly Queue<string> _cityNews = new Queue<string>();
        private float _cityTold;
        /// <summary>Come va la città adesso: le notizie si riscrivono solo quando cambia.</summary>
        private string _cityNow;

        private void ListenCity()
        {
            ListenPact();
            _view.WorksAsked += () =>
            {
                var closing = _cityOpen && _cityPage == PhaseOneView.WorksPage;
                _cityPage = PhaseOneView.WorksPage;
                OpenCity(!closing);
            };
            _view.CityClosed += () => OpenCity(false);
            _view.PlaceClosed += () => OpenVillage(null);
            _view.WorkOrdered += id =>
            {
                if (!Playing || !City.Order(State, id)) return;
                _game.SavePhaseOne();
                ShowCity();
                TellNews();
            };
            _view.CaravanSent += id =>
            {
                if (!Playing) return;
                City.Send(State, Trip.Map, id);
                ShowCity();
            };
            _view.PeekAsked += on =>
            {
                if (_onMap && on != _peeking) Peek(on);
            };
        }

        private void OpenCity(bool on)
        {
            if (on) OpenVillage(null);
            _cityOpen = on && City.Open(State);
            if (_cityOpen) ShowCity();
            else _view.HideCity();
        }

        private void ShowCity()
        {
            if (!_cityOpen || !_onMap) return;
            if (_cityPage != PhaseOneView.WorksPage)
            {
                if (_cityPage == PhaseOneView.NestPage) ShowNests();
                else ShowRite();
                return;
            }
            var s = State;
            var works = City.Works.Select(w => new PhaseOneView.WorkRow
            {
                Id = w.Id, Name = w.Name, Effect = w.Effect, Cost = w.Cost, Done = City.Has(s, w.Id), Progress = s.city.building == w.Id ? City.Progress(s) : -1,
                Status = s.city.building == w.Id ? $"Ci lavorano. Ancora {City.TimeLeft(s)}." : City.WhyNot(s, w)
            }).ToList();
            var cities = !City.Has(s, City.Stable) ? new List<(string, string, bool)>()
                : City.Targets(Trip.Map).Select(r => (r.Id, $"{r.Name} · {City.Journey(Trip.Map, r.Id)} · {City.Gain(s, Trip.Map, r.Id)} Potere", s.city.caravan.next == r.Id)).ToList();
            _view.ShowCity("Gormash", City.Summary(s), works, City.Caravan(s, Trip.Map), cities);
        }

        /// <summary>Più volte al secondo, sulla mappa: la città va avanti, e se è successo qualcosa lo si legge.</summary>
        private void CityFrame()
        {
            if (!City.Open(State)) return;
            var rite = State.rite.phase;
            var news = City.Tick(State, Trip.Map);
            RiteFrame(rite);
            foreach (var n in news) _cityNews.Enqueue(n + ".");
            _view.WorldPower(State.power);
            var now = string.Join(" ", City.News(State, Trip.Map).Lines);
            if (news.Count > 0 || now != _cityNow) TellNews();
            _cityNow = now;
            ShowCity();
            ShowVillage();
            if (_cityNews.Count > 0 && Time.unscaledTime >= _cityTold)
            {
                var text = _cityNews.Dequeue();
                var seconds = Timing.Reading(text);
                _cityTold = Time.unscaledTime + seconds + 0.4f;
                _view.Toast(text, seconds);
            }
            if (!_peeking) return;
            if (_peeked != null)
            {
                _view.PeekText(_peeked.name, string.Join(" ", Villages.Report(State, _peeked).Take(_peeked.taken ? 2 : 1)));
                return;
            }
            ShowWorks();
            _view.PeekText("Gormash", State.city.building.Length > 0 ? $"{City.Find(State.city.building).Name}: ancora {City.TimeLeft(State)}." : City.Summary(State));
        }

        /// <summary>In paese si vedono le opere finite, e il cantiere di quella a cui lavorano.</summary>
        private void ShowWorks()
        {
            foreach (var w in City.Works)
            {
                _rig.ShowProp(w.Id, City.Has(State, w.Id));
                _rig.ShowProp(w.Id + "-cantiere", State.city.building == w.Id);
            }
        }

        // ---------------------------------------------------------------- il paese dall'alto

        /// <summary>Si guarda Gormash dai tetti (o la piazzetta di un paesino), mentre il gruppo fa quello che sta facendo; o si torna alla mappa.</summary>
        private void Peek(bool on, VillageState village = null)
        {
            // La scena è una sola, e adesso ci stanno loro.
            if (on && _away)
            {
                _view.Toast("Adesso no: il gruppo è nel mezzo di qualcosa.");
                return;
            }
            SetNear(false);
            _peeking = on;
            _peeked = village;
            _view.Peek(on);
            ClearFigures();
            _eachFrame = null;
            if (!on)
            {
                _villageShown = null;
                return;
            }
            if (village != null) PeekVillage(village);
            else PeekGormash();
            _rig.Pan = Vector2.zero;
            _rig.Zoom = 1;
            _rig.Pace = 0.05f;
            if (village != null) Look(Shot.Above, 0, -0.6f, 0, true);
            else Look(Shot.Roofs, cut: true);
            _eachFrame = _ =>
            {
                _rig.Hour = State.Hour;
                var keys = _view.Arrows;
                if (keys == Vector2.zero) return;
                Slide(_rig.Pan + keys * (16 * _rig.Zoom * Real));
                _rig.Pace = 0.12f;
            };
            CityFrame();
        }

        /// <summary>La gente del posto; il gruppo no, che è in viaggio o sta in locanda.</summary>
        private void PeekGormash()
        {
            Enter("gormash");
            _rig.Evening = false;
            _rig.ShowProp("culla", false);
            foreach (var w in State.town.people.Where(w => w.room.Length == 0 && Cast.Fosco != w.id && Cast.Ottavia != w.id && Cast.Nello != w.id))
            {
                var f = Add(w.id, w.id, w.At, exact: true).Figure;
                f.OpenSky = true;
                f.Ground = TownMap.Height(w.At);
                f.Left = w.left;
                f.Shuffle();
            }
        }
    }
}
#endif
