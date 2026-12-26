#if FWP_URP
using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Una città vista da dentro: ognuno del gruppo fa il suo giro degli edifici (<see cref="Routine"/>), e toccandolo si vede la strada che fa oggi,
    /// a terra e in una lista con gli orari. Dove sono lo dice <see cref="CityWalk"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Chi si vede per strada; null = non si sta guardando una città.</summary>
        private CityWalk _walk;
        private TownLife _walkLife;
        /// <summary>Il giro disegnato a terra, per non ridisegnarlo a ogni frame.</summary>
        private string _drawn;
        /// <summary>Fino a quando si legge la risposta di un edificio, in secondi veri.</summary>
        private float _answered;

        private static readonly string[] Folk = { "p1", "p2", "p3", "guardia", "musica" };
        private const string CityHint = "Ognuno fa il suo giro fino a sera. Tocca qualcuno per vedere la sua strada.";
        private static readonly Color32 RoadDone = new Color32(190, 160, 230, 70), RoadAhead = new Color32(214, 170, 255, 190), RoadStop = new Color32(255, 216, 144, 220);

        /// <summary>La giornata di chi si guarda, se è quella di questa città; se no una vuota.</summary>
        private TownLife LifeHere
        {
            get
            {
                var life = !_withParty ? null : Watched is { } p ? p.band.life : State.life;
                return life != null && life.town == _place.Id ? life : _walkLife != null && _walkLife.town == _place.Id && _walkLife.plan.Count == 0 ? _walkLife : new TownLife { town = _place.Id };
            }
        }

        private float NowHere => Watched is { } p && p.band.phase.Length > 0 ? p.band.clock : Clock.Now(State);

        private List<string> PartyHere => !_withParty ? new List<string>() : Watched is { } p ? Bands.Company(p) : Journal.Party(State).ToList();

        private void OpenCityWalk()
        {
            Enter(CityMap.Scene);
            _rig.Hour = HourNow;
            StartWalk();
            _view.PeekText(null, null, null);
            _view.ShowTown(true, true, false);
            _eachFrame = WalkFrame;
            FollowInCity(null);
            _rig.Cut();
        }

        private void StartWalk()
        {
            ClearFigures();
            _walkLife = LifeHere;
            _walk = new CityWalk(_walkLife, PartyHere, Visits.IsNight(HourNow) ? new string[0] : Folk, NowHere, UnityEngine.Random.Range(1, int.MaxValue));
            foreach (var p in _walk.Everyone)
            {
                var f = Add(p.Id, p.Id, p.At, exact: true).Figure;
                f.OpenSky = true;
                f.Shuffle();
            }
            _view.TownName(_place.Name, PartyHere);
            _drawn = null;
        }

        private void CloseCityWalk()
        {
            if (_walk == null) return;
            _walk = null;
            _walkLife = null;
            _followed = null;
            _rig.Marks?.Clear();
            _view.Trail(null, null);
            _view.ShowTown(false, false);
            _view.TownVoice(null);
        }

        /// <summary>Segue qualcuno, o torna sopra i tetti con null.</summary>
        private void FollowInCity(string id)
        {
            _followed = id;
            _view.TownVoice(_withParty ? CityHint : null);
            _rig.Zoom = 1;
            _rig.Pan = Vector2.zero;
            _rig.Pace = 0.05f;
            if (id == null) Look(Shot.Roofs);
        }

        private void WalkFrame(float dt)
        {
            // Sono appena arrivati, o è cambiato qualcuno del gruppo.
            if (_walkLife != LifeHere || !_walk.Party.Select(p => p.Id).SequenceEqual(PartyHere)) StartWalk();
            _rig.Hour = HourNow;
            _walk.Tick(dt, NowHere, who => _speaking.Contains(_chatter.Voice(who)));
            foreach (var p in _walk.Everyone)
            {
                var s = Find(p.Id);
                s.To = p.At;
                _rig.Put(s.Figure, p.At);
                s.Figure.Left = p.Left;
                s.Figure.Visible = !p.Hidden;
                s.Figure.Play(p.Walking ? "walk" : "idle");
                if (p.Hidden) Ui.SetVisible(s.Sign.Bubble, false);
            }
            if (_answered > 0 && Time.unscaledTime > _answered)
            {
                _answered = 0;
                _view.TownVoice(_withParty ? CityHint : null);
            }
            var keys = _view.Arrows;
            if (_followed == null && keys != Vector2.zero)
            {
                Slide(_rig.Pan + keys * (16 * _rig.Zoom * Real));
                _rig.Pace = 0.12f;
            }
            if (_followed != null && _walk.Party.Find(p => p.Id == _followed) is { } leader) Look(Shot.Follow, leader.At.X, leader.At.D);
            else Look(Shot.Roofs);
            _view.Day(Clock.Text(HourNow), Mathf.InverseLerp(Routine.Starts, Routine.Gather, HourNow), who => Routine.Brief(_walkLife, who, NowHere), _followed, _followed == null && _rig.Pan == Vector2.zero, null);
            ShowTrail(_walkLife, NowHere);
            DrawTrail();
            _view.Labels(CityLabels(), true);
            var spot = Visits.Talk(_place, _placeNow, HourNow, Watched != null);
            ChatFrame(() => Close(Around(spot)), who => OnScreen(Speaker(who)), (who, text) => SayAloud(who, text), 1, 4);
        }

        /// <summary>Si parla con chi si ha vicino, non da un capo all'altro della città.</summary>
        private ChatSpot Close(ChatSpot spot)
        {
            var near = spot.Present.Where(w => Speaker(w) != null).ToList();
            var first = near.FirstOrDefault(w => near.Any(o => o != w && Speaker(o).Figure.At.To(Speaker(w).Figure.At) < Chatter.Earshot));
            if (first == null) return null;
            spot.Present = near.Where(o => Speaker(o).Figure.At.To(Speaker(first).Figure.At) < Chatter.Earshot).ToList();
            return spot;
        }

        /// <summary>In città ognuno va per la sua strada: chi si allontana troppo smette di parlare. Altrove sempre vero.</summary>
        private bool InEarshot(IReadOnlyList<string> who) =>
            _walk == null || who.All(w => Speaker(w) is { } s && s.Figure.Visible && Speaker(who[0]) is { } first && s.Figure.At.To(first.Figure.At) < Chatter.Earshot * 1.6f);

        // ---------------------------------------------------------------- il giro di uno

        /// <summary>La lista delle tappe di oggi di chi si segue.</summary>
        private void ShowTrail(TownLife life, float now)
        {
            var path = life == null || _followed == null ? null : Routine.Path(life, _followed);
            if (path == null || path.Count == 0)
            {
                _view.Trail(null, null);
                return;
            }
            var lines = Routine.Lines(life, _followed, now);
            var rows = path.Select((x, i) => ($"{i + 1}.  {lines[i]}", x.until <= now, x.from <= now && now < x.until)).ToList();
            rows.Add(($"{Routine.Hour(Routine.Gather)}  Si ritrovano in locanda", false, now % 24 >= Routine.Gather));
            _view.Trail("Oggi " + Cast.Name(_followed), rows);
        }

        /// <summary>La strada di oggi disegnata a terra: tratteggiata dove è già passato, piena dove deve ancora andare.</summary>
        private void DrawTrail()
        {
            var now = NowHere;
            var path = _followed == null ? new List<Stop>() : Routine.Path(_walkLife, _followed);
            var key = _followed + _walkLife.plannedOn + ":" + string.Join(",", path.Select(x => x.from <= now ? 1 : 0));
            if (key == _drawn) return;
            _drawn = key;
            var m = _rig.Marks;
            m.Clear();
            if (path.Count == 0) return;
            void Road(string from, string to, bool gone)
            {
                var way = CityMap.Way(_walkLife.town, from, to);
                for (var i = 1; i < way.Count; i++) m.Line(way[i - 1].X, way[i - 1].D, way[i].X, way[i].D, gone ? RoadDone : RoadAhead, gone ? 0.08f : 0.13f, gone ? 0.3f : 0);
            }
            foreach (var x in path) Road(x.came, x.place, x.from <= now);
            Road(path[path.Count - 1].place, CityMap.Inn(_walkLife.town).Id, false);
            foreach (var x in path)
            {
                var door = CityMap.Find(x.place).Door;
                m.Ring(door.X, door.D, 0.45f, x.from <= now ? RoadDone : RoadStop, 0.1f);
            }
        }

        /// <summary>I nomi degli edifici: chi c'è dentro, e a che tappa ci passa chi si segue.</summary>
        private List<(string, Vector2, string)> CityLabels()
        {
            var list = new List<(string, Vector2, string)>();
            var path = _followed == null ? new List<Stop>() : Routine.Path(_walkLife, _followed);
            foreach (var p in CityMap.Places)
            {
                var here = _walk.Party.Where(w => w.Place == p.Id).Select(w => Cast.Name(w.Id)).ToList();
                var stops = path.Select((x, i) => (x, i)).Where(s => s.x.place == p.Id).Select(s => $"{s.i + 1}ª tappa, {Routine.Hour(s.x.from)}").ToList();
                var who = here.Count > 0 ? string.Join(", ", here) : stops.Count > 0 ? string.Join("\n", stops) : null;
                var at = _rig.Project(new Vector3(p.Door.X, p.Sign, 1.4f - p.Door.D));
                if (at.x < 0.05f || at.x > 0.95f || at.y < 0.03f || at.y > 0.9f) continue;
                list.Add((p.Id, at, who));
            }
            return list;
        }

        // ---------------------------------------------------------------- comandi

        /// <summary>Toccato qualcuno del gruppo: lo si segue.</summary>
        private void TouchInCity(Vector2 at)
        {
            var who = Touched(at);
            if (who != null && _walk.Party.Any(p => p.Id == who)) FollowInCity(_followed == who ? null : who);
        }

        /// <summary>Toccato il nome di un edificio: a cosa serve, e chi c'è.</summary>
        private void AskPlace(string id)
        {
            var p = CityMap.Places.FirstOrDefault(x => x.Id == id);
            if (p == null) return;
            var here = _walk.Party.Where(w => w.Place == id).Select(w => $"{Cast.Name(w.Id)} {Routine.Doing(_walkLife, w.Id, NowHere)}.").ToList();
            var uses = Habits.All.Where(h => (h.Uses & p.Uses) != 0).Select(h => h.Name.ToLowerInvariant()).ToList();
            _answered = Time.unscaledTime + 7;
            _view.TownVoice(here.Count > 0 ? string.Join(" ", here) : $"{p.Name}. Qui si viene per {string.Join(", ", uses.Take(5))}{(uses.Count > 5 ? "…" : "")}");
        }
    }
}
#endif
