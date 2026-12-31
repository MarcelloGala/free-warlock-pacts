#if FWP_URP
using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Una città vista da dentro: ognuno del gruppo fa il suo giro degli edifici (<see cref="Routine"/>), e toccandolo si vede la strada che fa oggi,
    /// a terra e in una lista con gli orari. Dove sono lo dice <see cref="CityWalk"/>. Chi entra in un edificio lo si segue dentro
    /// (<see cref="CityRoom"/>), e in un edificio si può entrare anche da soli, toccandone il nome.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Chi si vede per strada; null = non si sta guardando una città.</summary>
        private CityWalk _walk;
        private TownLife _walkLife;
        /// <summary>La stanza che si sta guardando; null = la città da fuori.</summary>
        private CityRoom _room;
        /// <summary>L'edificio in cui è entrato chi gioca, senza seguire nessuno.</summary>
        private string _indoors;
        /// <summary>Il giro disegnato a terra, per non ridisegnarlo a ogni frame.</summary>
        private string _drawn;
        /// <summary>Fino a quando si legge la risposta di un edificio, in secondi veri.</summary>
        private float _answered;

        private static readonly string[] Folk = { "p1", "p2", "p3", "guardia", "musica" };
        private const string CityHint = "Ognuno fa il suo giro fino a sera. Tocca qualcuno per seguirlo, o un edificio per entrarci.";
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

        private int _signs;

        private void OpenCityWalk()
        {
            Enter(CityMap.SceneOf(_place.Id));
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
            _walkLife = LifeHere;
            _walk = new CityWalk(_walkLife, PartyHere, Visits.IsNight(HourNow) ? new string[0] : Folk, NowHere, UnityEngine.Random.Range(1, int.MaxValue));
            _view.TownName(_place.Name, PartyHere);
            ShowRoom(null);
        }

        /// <summary>Mostra l'interno di un edificio, o la città da fuori con null. Le persone sono le stesse, viste dove sono.</summary>
        private void ShowRoom(string place)
        {
            var town = _walkLife.town;
            _room = place == null ? null : new CityRoom(_walkLife, place, PartyHere, Visits.IsNight(HourNow) ? new string[0] : Folk.Skip(place.Length % 4).Take(2), NowHere, UnityEngine.Random.Range(1, int.MaxValue));
            ClearFigures();
            var scene = place == null ? CityMap.SceneOf(town) : CityMap.RoomOf(town, place);
            if (!_rig.Open(scene)) throw new InvalidOperationException("Non riesco ad aprire il luogo " + scene);
            _rig.Hour = HourNow;
            _signs = Blight.None;
            ShowSigns();
            foreach (var (id, at) in _room != null ? _room.People.Select(p => (p.Id, p.At)) : _walk.Everyone.Select(p => (p.Id, p.At))) Appear(id, at);
            _drawn = null;
            _answered = 0;
            _view.TownVoice(!_withParty ? null : _room == null ? CityHint : $"Qui {(_room.People.Any(p => p.Mine) ? "c’è chi fa il suo giro" : "adesso non c’è nessuno del gruppo")}. Tocca «Esci» per tornare fuori.");
        }

        /// <summary>I segni di chi sta bevendo sotto la città. Se cambiano mentre si guarda, cambiano lì.</summary>
        private void ShowSigns()
        {
            var stage = _room != null ? Blight.None : Devourer.StageAt(State, _walkLife.town);
            if (stage == _signs) return;
            _signs = stage;
            foreach (var sign in Devourer.Signs) _rig.ShowProp(sign, Devourer.Shows(sign, stage));
        }

        private Shown Appear(string id, Spot at)
        {
            var s = Add(id, Array.IndexOf(Folk, id) >= 0 || id == TownRooms.Keeper ? Local(id) : id, at, exact: true);
            s.Figure.OpenSky = _room == null;
            s.Figure.Ground = id == TownRooms.Keeper ? _room.Room.HostHeight : 0;
            s.Figure.Shuffle();
            return s;
        }

        /// <summary>Che aspetto ha la gente di qui: quella della sua città. Chi serve in un edificio è vestito per il mestiere che fa.</summary>
        private string Local(string id)
        {
            var town = _walkLife.town;
            var trade = id switch
            {
                TownRooms.Keeper => _room.Place switch
                {
                    "biblioteca" => "avv-mago", "tempio" => "avv-chierico", "speziale" => "avv-ranger", "gilda" => "avv-guerriero", "armaiolo" => "avv-barbaro", "bisca" => "avv-ladro", _ => "popolano"
                },
                "guardia" => "avv-guerriero", "musica" => "avv-bardo", _ => "popolano"
            };
            // Uomo o donna: sempre lo stesso per lo stesso posto, ma mai identico a uno del gruppo o a un altro che è lì.
            var man = (town.Length + town[1] + id[id.Length - 1] + (_room?.Place.Length ?? 0)) % 2 == 0;
            var taken = PartyHere.Select(Portraits.Sprite).Concat(_shown.Values.Select(s => s.Kind)).ToList();
            var looks = new[] { trade, "popolano", "avv-ladro", "avv-bardo", "avv-ranger" }.SelectMany(t => new[] { man, !man }.Select(m => $"{t}-{CityMap.PeopleOf(town)}-{(m ? "m" : "f")}")).ToList();
            return looks.Find(l => !taken.Contains(l)) ?? looks[0];
        }

        private void CloseCityWalk()
        {
            if (_walk == null) return;
            _walk = null;
            _walkLife = null;
            _room = null;
            _indoors = null;
            _followed = null;
            _rig.Marks?.Clear();
            _view.Trail(null, null);
            HideShop();
            _view.ShowTown(false, false);
            _view.TownVoice(null);
        }

        /// <summary>Segue qualcuno, o torna sopra i tetti con null.</summary>
        private void FollowInCity(string id)
        {
            _followed = id;
            _indoors = null;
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
            ShowSigns();
            _walk.Tick(dt, NowHere, who => _speaking.Contains(_chatter.Voice(who)));
            // Chi si segue è entrato da qualche parte, o ne è uscito.
            var leader = _followed == null ? null : _walk.Party.Find(p => p.Id == _followed);
            var room = leader == null ? _indoors : leader.Hidden ? leader.Place : null;
            if (room != _room?.Place)
            {
                ShowRoom(room);
                _rig.Pan = Vector2.zero;
                AimInCity(leader);
                _rig.Cut();
            }
            if (_room != null) RoomPeople(dt);
            else
                foreach (var p in _walk.Everyone)
                {
                    var s = Find(p.Id);
                    s.Figure.Visible = !p.Hidden;
                    Place(s, p.At, p.Left, p.Walking);
                    if (p.Hidden) Ui.SetVisible(s.Sign.Bubble, false);
                }
            if (_answered > 0 && Time.unscaledTime > _answered)
            {
                _answered = 0;
                _view.TownVoice(_withParty ? CityHint : null);
            }
            var keys = _view.Arrows;
            if (_followed == null && _room == null && keys != Vector2.zero)
            {
                Slide(_rig.Pan + keys * (16 * _rig.Zoom * Real));
                _rig.Pace = 0.12f;
            }
            AimInCity(leader);
            _view.Day(Clock.Text(HourNow), Mathf.InverseLerp(Routine.Starts, Routine.Gather, HourNow), who => Routine.Brief(_walkLife, who, NowHere), _followed, _followed == null && _room == null && _rig.Pan == Vector2.zero, null);
            ShowTrail(_walkLife, NowHere);
            if (_room == null) DrawTrail();
            _view.Labels(_room == null ? CityLabels() : ExitLabel(), true);
            var spot = Visits.Talk(_place, _placeNow, HourNow, Watched != null);
            if (_room != null) spot.Place = $"{_place.Name}, {_room.Room.Where}. Ognuno fa le sue cose, senza fretta";
            ChatFrame(() => Close(Around(spot)), who => OnScreen(Speaker(who)), (who, text) => SayAloud(who, text), 1, 4);
        }

        private void Place(Shown s, Spot at, bool left, bool walking)
        {
            s.To = at;
            _rig.Put(s.Figure, at);
            s.Figure.Left = left;
            s.Figure.Play(walking ? "walk" : "idle");
        }

        /// <summary>Chi è nella stanza, con chi entra e chi esce.</summary>
        private void RoomPeople(float dt)
        {
            _room.Tick(dt, NowHere, who => _speaking.Contains(_chatter.Voice(who)));
            foreach (var id in _shown.Keys.Where(id => _room.People.All(p => p.Id != id)).ToList())
            {
                _shown[id].Figure.Visible = false;
                Ui.SetVisible(_shown[id].Sign.Bubble, false);
            }
            foreach (var p in _room.People)
            {
                var s = Find(p.Id) ?? Appear(p.Id, p.At);
                s.Figure.Visible = true;
                Place(s, p.At, p.Left, p.Walking);
            }
        }

        private void AimInCity(CityWalk.Person leader)
        {
            if (_room != null)
            {
                var at = leader == null ? null : _room.People.Find(p => p.Id == leader.Id);
                Look(Shot.Room, at?.At.X ?? 0, at?.At.D ?? 0);
            }
            else if (leader != null) Look(Shot.Follow, leader.At.X, leader.At.D);
            else Look(Shot.Roofs);
        }

        private List<(string, Vector2, string)> ExitLabel()
        {
            var sign = _room.Room.Find(TownRooms.Exit).Sign;
            return new List<(string, Vector2, string)> { (TownRooms.Exit, _rig.Project(new Vector3(sign.X, sign.Y, -sign.D)), null) };
        }

        /// <summary>Si parla con chi si ha vicino, non da un capo all'altro della città. I discorsi degli altri gruppi sono solo tra loro: non sono per i passanti.</summary>
        private ChatSpot Close(ChatSpot spot)
        {
            var near = spot.Present.Where(w => w != TownRooms.Keeper && Speaker(w) != null && (Watched == null || PartyHere.Contains(w))).ToList();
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
            // Chi compra apre il banco, e il suo giro intanto si toglie di mezzo.
            var path = ShowShop(life, now) || life == null || _followed == null ? null : Routine.Path(life, _followed);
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
                var door = CityMap.Find(_walkLife.town, x.place).Door;
                m.Ring(door.X, door.D, 0.45f, x.from <= now ? RoadDone : RoadStop, 0.1f);
            }
        }

        /// <summary>I nomi degli edifici: chi c'è dentro, e a che tappa ci passa chi si segue.</summary>
        private List<(string, Vector2, string)> CityLabels()
        {
            var list = new List<(string, Vector2, string)>();
            var path = _followed == null ? new List<Stop>() : Routine.Path(_walkLife, _followed);
            foreach (var p in CityMap.PlacesOf(_walkLife.town))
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
            if (who == null || _walk.Party.All(p => p.Id != who)) return;
            var room = _room?.Place;
            var stop = _followed == who;
            FollowInCity(stop ? null : who);
            // Chi smette di seguire qualcuno in una stanza resta lì.
            if (stop) _indoors = room;
        }

        /// <summary>Toccato il nome di un edificio: se è una casa si entra; se è all'aperto si dice a cosa serve, e chi c'è.</summary>
        private void AskPlace(string id)
        {
            if (id == TownRooms.Exit)
            {
                FollowInCity(null);
                return;
            }
            var p = CityMap.Find(_walkLife.town, id);
            if (p == null || _room != null) return;
            if (!p.Open)
            {
                FollowInCity(null);
                _indoors = id;
                return;
            }
            var here = _walk.Party.Where(w => w.Place == id).Select(w => $"{Cast.Name(w.Id)} {Routine.Doing(_walkLife, w.Id, NowHere)}.").ToList();
            var uses = Habits.All.Where(h => (h.Uses & p.Uses) != 0).Select(h => h.Name.ToLowerInvariant()).ToList();
            _answered = Time.unscaledTime + 7;
            _view.TownVoice(here.Count > 0 ? string.Join(" ", here) : $"{p.Name}. Qui si viene per {string.Join(", ", uses.Take(5))}{(uses.Count > 5 ? "…" : "")}");
        }
    }
}
#endif
