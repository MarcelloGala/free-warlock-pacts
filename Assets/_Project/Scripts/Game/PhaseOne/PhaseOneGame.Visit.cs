#if FWP_URP
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.Scene3D;
using UnityEngine;

using Joint = FreeWarlockPacts.Core.PhaseOne.Joint;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Entrare in un luogo cliccandolo sulla mappa: se il gruppo è lì lo si vede girare e parlare, in città come nei paesini, negli avamposti e tra le
    /// rovine. Intanto fuori va tutto avanti. Che scena si apre lo dice <see cref="Visits"/>; se è già in corso una scena del racconto si entra in quella.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Si sta guardando dentro un luogo; quale, che scena è aperta, e se c'è il gruppo.</summary>
        private bool _peeking, _withParty;
        private Region _place;
        private string _placeNow = "";
        /// <summary>Il gruppo che gira, dove non è seduto e non è la giornata di Gormash.</summary>
        private Visits.Walkabout _walkabout;
        /// <summary>Si esce appena finisce il discorso a cui si partecipa.</summary>
        private bool _leaving;

        /// <summary>L'ora di chi si sta guardando.</summary>
        private float HourNow => Watched is { } p && p.band.phase.Length > 0 ? p.band.clock % 24 : State.Hour;

        /// <summary>Il luogo in cui è fermo il gruppo che si guarda, e dove si entra per vederlo; null se è per strada.</summary>
        private Region PartyPlace => Watched is { } p ? Bands.InTown(p) && !Joint.Allies(_main).Contains(p) ? WorldMap.Get(p.city) : null : Away.Where(Trip);

        /// <summary>Come si fa a vederli, a parole.</summary>
        private string HowToSee =>
            PartyPlace is not { } r ? "Clicca il gruppo sulla mappa per vederlo." : State.step == Steps.Lettera ? $"Clicca {r.Name} per vedere chi la legge." : $"Clicca {r.Name} per entrare e vederli.";

        /// <summary>Dove sono loro: nella scena in corso, se ce n'è una, o in giro per il luogo.</summary>
        private void GoIn()
        {
            if (!Playing) return;
            if (_away) GoSee();
            else if (PartyPlace is { } r) EnterPlace(r);
        }

        private void EnterPlace(Region r)
        {
            // La scena è una sola, e adesso ci stanno loro.
            if (_away) _view.Toast("Adesso no: il gruppo è nel mezzo di qualcosa.");
            else if (_onMap && !_peeking) Peek(true, r);
        }

        /// <summary>Si torna alla mappa. Chi sta partecipando a un discorso prima lo lascia.</summary>
        private void LeavePlace()
        {
            if (_outing == null)
            {
                Peek(false);
                return;
            }
            _left = _leaving = true;
        }

        private void Peek(bool on, Region place = null)
        {
            SetNear(false);
            CloseNight();
            if (_peeking) ClosePlace();
            _peeking = on;
            _place = place;
            _withParty = on && PartyPlace?.Id == place.Id;
            _villageShown = null;
            if (!on)
            {
                _view.Peek(false);
                return;
            }
            var village = Villages.Find(State, place.Id);
            var mine = place.Id == WorldTrip.Home && City.Open(State);
            _view.Peek(true, mine ? "Opere" : village != null || IsAltamura(place.Id) || IsCrown(place.Id) ? "Ordini" : null, () =>
            {
                if (_outing != null) return;
                Peek(false);
                if (mine) OpenCity(true);
                else OpenVillage(place.Id);
            });
            ShowPlace();
            PlaceFrame();
        }

        private string SceneNow => _withParty ? Visits.Place(_place, HourNow, Watched == null && Trip.Waiting) : _place.Id == WorldTrip.Home ? "gormash" : WorldTrip.IsCity(_place) ? CityMap.SceneOf(_place.Id) : "paesino";

        private void ShowPlace()
        {
            _placeNow = SceneNow;
            var night = Visits.IsNight(HourNow);
            _view.PeekText(null, null, null);
            if (_withParty && _placeNow == "gormash")
            {
                ClearFigures();
                Trip.Stroll();
                OpenDay();
                Trip.Guide(_day);
                _view.TownName(_place.Name, Journal.Party(State));
                _open = true;
                _outing = null;
                ShowTown();
                _view.ShowTown(true, true, false);
                _view.TownVoice(TownHint);
                Follow(Cast.Fosco);
                _rig.Cut();
                return;
            }
            if (CityMap.IsCity(_placeNow))
            {
                OpenCityWalk();
                return;
            }
            var village = Villages.Find(State, _place.Id);
            if (_placeNow == "paesino") EnterSquare(village);
            else Enter(_placeNow);
            ClearFigures();
            _rig.Evening = false;
            _rig.Hour = HourNow;
            if (_rig.Arena != null) _rig.SetLamp(true);
            if (_placeNow == "paesino") VillagePeople(PeopleAt.Length);
            else if (_placeNow == "gormash") Townsfolk();
            if (_withParty) Gather(night, CityMap.KindOf(_placeNow) == "locanda");
            if (_placeNow == "gormash")
            {
                _rig.Pan = Vector2.zero;
                _rig.Zoom = 1;
                _rig.Pace = 0.05f;
                Look(Shot.Roofs, cut: true);
            }
            else
            {
                if (_walkabout != null || !_withParty) Look(Shot.Above, 0, 0.6f, 0, true);
                Fly();
                _join = null;
                _rig.Cut();
            }
            _eachFrame = VisitFrame;
        }

        /// <summary>Il gruppo: seduto insieme, o a spasso.</summary>
        private void Gather(bool night, bool indoors)
        {
            var who = Watched is { } p ? p.band.mates.Select(m => m.id).Prepend(p.who).ToList() : Journal.Party(State);
            if (Visits.Seated(_placeNow, HourNow))
            {
                _rig.Evening = night;
                Sit(indoors, who);
                return;
            }
            var busy = _shown.Values.Select(s => s.To).ToList();
            _walkabout = new Visits.Walkabout(_placeNow, who, Random.Range(1, int.MaxValue), busy);
            foreach (var s in _walkabout.People) Add(s.Id, s.Id, s.At, exact: true).Figure.Left = s.Left;
        }

        /// <summary>La gente di Gormash quando il gruppo è altrove.</summary>
        private void Townsfolk()
        {
            _rig.ShowProp("culla", false);
            foreach (var w in State.town.people.Where(w => w.room.Length == 0 && Cast.Fosco != w.id && Cast.Ottavia != w.id && Cast.Nello != w.id && !(w.id == "nello" && State.WithNello)))
            {
                var f = Add(w.id, w.id, w.At, exact: true).Figure;
                f.OpenSky = true;
                f.Ground = TownMap.Height(w.At);
                f.Left = w.left;
                f.Shuffle();
            }
        }

        private void VisitFrame(float dt)
        {
            if (!_rig.Evening) _rig.Hour = HourNow;
            if (_flying) FlyWithKeys();
            else if (_view.Arrows is var keys && keys != Vector2.zero)
            {
                Slide(_rig.Pan + keys * (16 * _rig.Zoom * Real));
                _rig.Pace = 0.12f;
            }
            if (!_withParty) return;
            if (_walkabout != null)
            {
                _walkabout.Tick(dt, who => _speaking.Contains(_chatter.Voice(who)));
                foreach (var p in _walkabout.People)
                {
                    var s = Find(p.Id);
                    s.To = p.To;
                    _rig.Put(s.Figure, p.At);
                    s.Figure.Left = p.Left;
                    s.Figure.Play(p.Walking ? "walk" : "idle");
                }
            }
            var spot = Visits.Talk(_place, _placeNow, HourNow, Watched != null);
            ChatFrame(() => Around(spot), who => Speaker(who) != null, (who, text) => SayAloud(who, text), 1, 4);
        }

        /// <summary>Più volte al secondo mentre si è dentro: l'ora, cosa fanno, e la scena che cambia quando fa sera.</summary>
        private void PlaceFrame()
        {
            if (_dreaming) return;
            NightFrame();
            if (_outing != null) return;
            // Se ne sono andati: si torna a vedere dove.
            if (_withParty && PartyPlace?.Id != _place.Id)
            {
                Peek(false);
                return;
            }
            if (_placeNow != SceneNow)
            {
                ClosePlace();
                ShowPlace();
            }
            if (_placeNow == "gormash") ShowWorks();
            if (_day != null || _walk != null) return;
            var village = Villages.Find(State, _place.Id);
            var mine = _place.Id == WorldTrip.Home && City.Open(State);
            var text = _withParty ? Watched is { } p ? Bands.Doing(p, WorldMap) : Trip.Waiting ? Trip.Leg.Waiting ?? "" : Trip.Doing
                : village != null ? string.Join(" ", Villages.Report(State, village).Take(village.taken ? 2 : 1))
                : mine && State.city.building.Length > 0 ? $"{City.Find(State.city.building).Name}: ancora {City.TimeLeft(State)}." : mine ? City.Summary(State) : IsCrown(_place.Id) ? string.Join(" ", Crowns.Report(State, _place.Id).Take(2)) : IsAltamura(_place.Id) ? Siege.Report(State, WorldMap)[0] : "";
            _view.PeekText(_place.Name, Clock.Text(HourNow), text);
        }

        /// <summary>Via la scena del luogo, qualunque sia.</summary>
        private void ClosePlace()
        {
            _leaving = false;
            _walkabout = null;
            CloseCityWalk();
            if (_day != null)
            {
                LeaveTown();
                _view.TownVoice(null);
                _free = false;
                _followed = null;
            }
            if (_flying) SitDown();
            _eachFrame = null;
            ClearFigures();
            _rig.Evening = false;
        }
    }
}
#endif
