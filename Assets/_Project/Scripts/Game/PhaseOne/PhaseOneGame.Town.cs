#if FWP_URP
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.Scene3D;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Il primo giorno a Gormash e la sera in locanda. L'orologio, le strade e le scene li decide <see cref="TownDay"/>:
    /// qui si mostrano le persone dove stanno, si muove la telecamera e si passano i comandi.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        private TownDay _day;
        /// <summary>Chi segue la telecamera; null = tutto il paese.</summary>
        private string _followed;
        /// <summary>Quello che si sta per fare: entrare da qualche parte o guardare una scena.</summary>
        private IEnumerator _outing;
        private bool _toEvening;
        /// <summary>Il giocatore ha in mano la giornata (niente discorsi, niente sipario).</summary>
        private bool _free;

        private bool Strolling => _day != null && _free;

        // ---------------------------------------------------------------- persone

        /// <summary>Rimette in scena la giornata com'era, con tutte le sue persone.</summary>
        private void OpenDay()
        {
            _day = new TownDay(State.town, State.dice);
            _free = false;
        }

        /// <summary>La casa che si sta guardando; null = il paese da fuori.</summary>
        private TownRoom Indoors => _rig.Place == null ? null : TownRooms.Find(_rig.Place.Id);

        /// <summary>Quello che si sta guardando è il luogo in cui si trova questa persona.</summary>
        private bool Here(Walker w) => w.room == (Indoors?.Id ?? "");

        /// <summary>Mostra il paese (con <paramref name="room"/> vuoto) o l'interno di una casa, con chi ci sta.</summary>
        private void ShowTown(string room = "")
        {
            var place = room.Length > 0 ? room : "gormash";
            if (_rig.Place?.Id != place)
            {
                // Tra paese e case le persone restano le stesse: basta cambiare luogo.
                if (_rig.Place != null && Indoors == null && _rig.Place.Id != "gormash") ClearFigures();
                if (!_rig.Open(place)) throw new InvalidOperationException("Non riesco ad aprire il luogo " + place);
            }
            _rig.ShowProp("culla", place == "capo" && State.Has(Conquest.Planted));
            if (!_shown.ContainsKey("oste"))
            {
                ClearFigures();
                foreach (var w in _day.S.people)
                {
                    var s = Add(w.id, w.id, w.At);
                    s.Figure.OpenSky = true;
                    s.Figure.Ground = Floor(w);
                    s.Figure.Shuffle();
                }
            }
            _eachFrame = TownFrame;
            MovePeople(1);
        }

        private static float Floor(Walker w) => !w.inside ? TownMap.Height(w.At) : TownRooms.Find(w.room) is var r && r.Host == w.id ? r.HostHeight : 0;

        private void MovePeople(float dt)
        {
            foreach (var w in _day.S.people)
            {
                var f = _shown[w.id].Figure;
                var jumped = f.At.To(w.At) > 1;
                f.At = w.At;
                f.Left = w.left;
                f.Visible = Here(w) && !_day.InTheWay(w) && !(_arriving && w.id == "cacciatore");
                // Su scalini e ponte sale e scende piano, non a scatti.
                f.Ground = jumped ? Floor(w) : Mathf.Lerp(f.Ground, Floor(w), Mathf.Min(1, dt * 12));
                var walking = w.Walking || w.id == Cast.Fosco && _day.S.mine && _free && _day.Steering;
                f.Play(walking && (_free || _arriving) ? "walk" : w.sitting && SpriteLibrary.Has(Portraits.Sprite(w.id), "sit") ? "sit" : "idle");
            }
            _shown[Cast.Fosco].Figure.Pull = _arriving ? -1 : _day.S.mine ? 1 : 0;
        }

        /// <summary>Un frame di paese: passa il tempo, si muovono le persone, la telecamera segue, si aggiornano cartelli e fili.</summary>
        private void TownFrame(float dt)
        {
            if (_arriving) _day.TickArrival(dt);
            if (_free)
            {
                var keys = _view.Arrows;
                var rushing = _day.Rushing;
                var arrived = _day.Tick(dt, keys.x, keys.y);
                if (rushing && !_day.Rushing) _view.TownVoice(null);
                if (arrived != null && _outing == null) _outing = Visit(arrived);
            }
            MovePeople(dt);
            _rig.Hour = _day.S.hour;
            var fosco = _day.Fosco;
            _rig.Goal(_free && _day.S.mine && fosco.Walking && Here(fosco) ? Ending(fosco) : (Vector3?)null);

            if (_free) Aim();
            var outside = _free && _rig.Place.Id == "gormash";
            foreach (var p in TownMap.Places)
                _rig.Thread(p.Id, outside && _day.ActiveAt(p.Id) != null ? new Vector3(p.Door.X, p.Top, 1.4f - p.Door.D) : (Vector3?)null);
            if (!_free) return;
            var near = _day.Near;
            var home = _followed == null && _rig.Pan == Vector2.zero;
            _view.Day(_day, _followed, home, near == null ? null : _day.EnterText(near));
            TownChatter();
            _view.Labels(outside ? OutsideLabels() : RoomLabels());
        }

        private static Vector3 Ending(Walker w)
        {
            var end = new Spot(w.path[w.path.Count - 2], w.path[w.path.Count - 1]);
            return new Vector3(end.X, w.inside ? 0 : TownMap.Height(end), -end.D);
        }

        // ---------------------------------------------------------------- telecamera

        private void Aim()
        {
            if (_followed == null)
            {
                Look(Shot.Roofs);
                return;
            }
            var w = _day.S.Find(_followed);
            Look(w.inside ? Shot.Room : Shot.Follow, w.x, w.d, w.inside ? 0 : _shown[_followed].Figure.Ground);
        }

        /// <summary>La casa in cui si trova chi segue la telecamera; vuoto = si guarda il paese.</summary>
        private string Followed => _followed == null ? "" : _day.S.Find(_followed).room;

        /// <summary>Segue qualcuno, o torna sopra i tetti con null. Se cambia luogo ci arriva di colpo.</summary>
        private void Follow(string id)
        {
            _followed = id;
            var room = Followed;
            var moved = room != (Indoors?.Id ?? "");
            ShowTown(room);
            _rig.Zoom = 1;
            _rig.Pan = Vector2.zero;
            _rig.Pace = 0.05f;
            Aim();
            if (moved) _rig.Cut();
        }

        /// <summary>L'inquadratura bassa sui discorsi: dove sta la porta (o il tavolo) e da dove si guarda.</summary>
        private void LookAtTalk(Spot at, Vector3 from, bool cut)
        {
            _rig.Pace = 0.06f;
            _rig.Offset = new Vector3(from.x, from.y, -from.z);
            Look(Shot.Talk, at.X, at.D, Indoors != null ? 0 : TownMap.Height(at), cut);
        }

        /// <summary>Il tavolo davanti al camino, la sera e la mattina.</summary>
        private void ShowTable()
        {
            ShowTown("locanda");
            _rig.Hour = _day.S.hour;
            LookAtTalk(new Spot(1.6f, -0.6f), new Vector3(-0.4f, 3.9f, 9.2f), true);
        }

        // ---------------------------------------------------------------- cartelli

        private List<(string, Vector2, string)> OutsideLabels()
        {
            var list = new List<(string, Vector2, string)>();
            foreach (var p in TownMap.Places)
            {
                var s = _day.ActiveAt(p.Id);
                var at = _rig.Project(new Vector3(p.Door.X, s != null ? p.Top : p.Sign, 1.4f - p.Door.D));
                if (s == null && (at.x < -0.05f || at.x > 1.05f || at.y < 0 || at.y > 0.95f)) continue;
                list.Add((p.Id, at, s == null ? null : string.Join(" e ", Array.ConvertAll(s.Cast, Cast.Name))));
            }
            return list;
        }

        private List<(string, Vector2, string)> RoomLabels()
        {
            var list = new List<(string, Vector2, string)>();
            var room = Indoors;
            foreach (var p in room.Spots)
                list.Add((p.Id, _rig.Project(new Vector3(p.Sign.X, p.Sign.Y, -p.Sign.D)), p.Id == room.HostSpot && _day.ActiveAt(room.Id) != null ? "succede qualcosa" : null));
            return list;
        }

        // ---------------------------------------------------------------- comandi

        private void ListenTown()
        {
            void IfFree(Action go)
            {
                if (Strolling && _outing == null) go();
            }
            _view.PlaceClicked += id => IfFree(() => Touch(id));
            _view.PartyClicked += id => IfFree(() => Follow(_followed == id ? null : id));
            _view.RoofsClicked += () => IfFree(() => Follow(null));
            _view.HoldClicked += () => IfFree(Hold);
            _view.StopClicked += () => IfFree(() => _day.S.stopped = !_day.S.stopped);
            _view.EveningClicked += () => IfFree(() => _toEvening = true);
            _view.UsePressed += () => IfFree(() =>
            {
                var near = _day.Near;
                if (near != null) _outing = Visit(near);
            });
        }

        /// <summary>Prende o lascia il filo di Fosco.</summary>
        private void Hold()
        {
            var mine = !_day.S.mine;
            _day.Take(mine);
            Follow(mine ? Cast.Fosco : null);
            _view.TownVoice(mine ? "Il filo è teso: tocca dove vuoi mandare Fosco, o usa le frecce." : "Hai lasciato il filo. Fosco si guarda intorno e torna ai fatti suoi.");
        }

        private void TapGround(Spot at)
        {
            if (_outing != null) return;
            if (!_day.S.mine)
            {
                _view.TownVoice("Tocca un filo che vibra per guardare la scena.");
                return;
            }
            // Era in una casa, ma si sta guardando il paese da fuori: lo si manda in giro.
            if (_day.Fosco.inside && Indoors == null) _day.Leave();
            _day.SendTo(at);
        }

        /// <summary>Toccato un cartello: si guarda la scena, oppure ci si manda Fosco.</summary>
        private void Touch(string id)
        {
            var fosco = _day.Fosco;
            var room = Indoors;
            // Un cartello dell'altro luogo, rimasto a schermo per un istante mentre si entra o si esce.
            if (!(room != null ? room.Spots.Any(p => p.Id == id) : TownMap.Places.Any(p => p.Id == id))) return;
            if (room != null)
            {
                if (Here(fosco) && _day.SendToPlace(id)) _outing = Visit(id);
                return;
            }
            var scene = _day.ActiveAt(id);
            if (_day.S.mine && fosco.room == id && (scene == null || id == "locanda"))
            {
                Follow(Cast.Fosco);
                return;
            }
            if (scene != null)
            {
                _outing = _day.S.mine && id == "locanda" ? GoInside(id) : Watch(scene);
                return;
            }
            if (!_day.S.mine)
            {
                _view.TownVoice($"{TownMap.Find(id).Name}: adesso è tutto tranquillo. Prendi Fosco se vuoi entrarci.");
                return;
            }
            if (fosco.inside) _day.Leave();
            if (_day.SendToPlace(id)) _outing = Visit(id);
        }

        // ---------------------------------------------------------------- entrare e guardare

        /// <summary>Fosco è arrivato da qualche parte: cosa ci trova.</summary>
        private IEnumerator Visit(string id)
        {
            var fosco = _day.Fosco;
            if (fosco.inside && id == TownRooms.Exit)
            {
                yield return Curtain(true, 0.25f);
                _day.Leave();
                Follow(Cast.Fosco);
                yield return Curtain(false, 0.25f);
                yield break;
            }
            // Se sulla porta sta succedendo qualcosa si guarda prima quello; in locanda invece le scene sono dentro.
            var scene = id == "locanda" ? null : _day.ActiveAt(!fosco.inside ? id : id == _day.Room.HostSpot ? fosco.room : "");
            if (scene != null)
            {
                yield return Watch(scene);
                yield break;
            }
            if (!fosco.inside && TownRooms.Find(id) != null)
            {
                yield return GoInside(id);
                yield break;
            }
            _day.Visit(id);
            yield return TownTalk();
        }

        private IEnumerator GoInside(string place)
        {
            yield return Curtain(true, 0.25f);
            _day.Enter(place);
            Follow(Cast.Fosco);
            yield return Curtain(false, 0.25f);
            _view.TownVoice("Fosco è dentro. Tocca un nome per parlare, «Esci» per tornare in paese.");
        }

        private IEnumerator Watch(TownScene scene)
        {
            // Se la scena è in un altro luogo da quello che si guarda (l'oste è dentro, gli altri sulla porta) ci si arriva al buio.
            if (scene.Place == "locanda" || Indoors != null) yield return Curtain(true, 0.25f);
            _day.Watch(scene);
            yield return TownTalk();
        }

        /// <summary>Inquadra chi parla, fa sentire il discorso e lascia passare il tempo.</summary>
        private IEnumerator TownTalk()
        {
            var scene = _day.Watching;
            var door = _day.TalkPlace;
            var spot = _day.TalkInside;
            var hidden = _view.Curtain > 0;
            if (door != null)
            {
                ShowTown();
                LookAtTalk(door.Door, new Vector3(door.Camera.X, door.Camera.Y, door.Camera.D), hidden);
            }
            else
            {
                ShowTown(_day.Fosco.room);
                if (spot != null) LookAtTalk(new Spot((spot.Door.X + spot.Sign.X) / 2, spot.Door.D - 0.2f), new Vector3(0, 3.6f, 8.2f), hidden);
                else LookAtTalk(new Spot(-4, -1.4f), new Vector3(0.7f, 3.4f, 8.2f), true);
            }
            if (hidden) yield return Curtain(false, 0.25f);
            yield return new WaitForSeconds(door == null && scene != null ? 0.4f : scene != null ? 1.3f : 1);
            yield return Talk(() => _day.TalkLines(), door != null && scene != null ? scene.Cast[0] : Cast.Fosco, atOnce: true);

            // Se la scena era in locanda e nessuno tiene il filo, Fosco esce e la telecamera con lui.
            // E se era dietro una porta ad ascoltare, si torna dentro da lui.
            var leaving = scene != null && (door == null || Followed.Length > 0);
            if (leaving) yield return Curtain(true, 0.25f);
            _day.EndTalk();
            ShowTown(Followed);
            _rig.Pace = 0.05f;
            Aim();
            if (leaving) _rig.Cut();
            yield return Curtain(false, 0.25f);
            _view.TownVoice(scene != null ? "Intanto il tempo è passato anche per gli altri." : null);
            _game.SavePhaseOne();
        }

        // ---------------------------------------------------------------- le tappe

        private bool _arriving;

        private IEnumerator Arrival()
        {
            yield return Curtain(true);
            OpenDay();
            _day.ComeIn();
            _arriving = true;
            ShowTown();
            _view.ShowTown(true, false);
            _view.Day(_day, null, true, null);
            LookAtTalk(new Spot(1, 5.6f), new Vector3(0.8f, 5, 10.5f), true);
            yield return Curtain(false);
            yield return new WaitForSeconds(1.5f);
            yield return Talk(() => Dialogues.Arrival);
            _arriving = false;
            State.GoTo(Steps.Gormash);
        }

        private IEnumerator Town()
        {
            var fresh = _day != null;
            if (_day == null) OpenDay();
            _followed = _day.S.mine ? Cast.Fosco : null;
            _outing = _day.S.talk.Length > 0 ? TownTalk() : null;
            _toEvening = false;
            ShowTown(Followed);
            Aim();
            _view.ShowTown(true, true);
            if (_view.Curtain >= 1) _rig.Cut();
            if (fresh)
            {
                _rig.Pace = 0.03f;
                _view.TownVoice("Quando un filo vibra succede qualcosa: toccalo e guarda.");
            }
            if (_outing == null) yield return Curtain(false);
            _floorTapped = TapGround;
            while (!_day.Over && !_toEvening)
            {
                _free = _outing == null;
                if (_outing != null)
                {
                    Hush();
                    _view.ShowTown(true, false);
                    _view.TownVoice(null);
                    yield return _outing;
                    _outing = null;
                    _view.ShowTown(true, true);
                }
                yield return null;
            }
            _free = false;
            Hush();
            _floorTapped = null;
            _view.TownVoice(null);
            _view.ShowTown(true, false);
            if (State.step == Steps.Giro)
            {
                // Dal mondo si torna sulla mappa: il racconto della sera è solo del primo giorno.
                yield return Curtain(true);
                if (_toEvening && State.Hour < TownDay.EveningHour) Clock.Until(State, TownDay.EveningHour);
                LeaveTown();
                State.GoTo(Steps.Mondo);
            }
            else State.GoTo(Steps.Sera);
        }

        private IEnumerator Evening()
        {
            yield return Curtain(true);
            if (_day == null) OpenDay();
            if (State.line == 0 && _day.S.hour < TownDay.EveningHour) _day.Evening();
            ShowTable();
            _view.ShowTown(true, false);
            _view.Day(_day, null, true, null);
            yield return new WaitForSeconds(0.3f);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(1.2f);
            yield return Talk(() => _day.EveningLines());
            yield return Curtain(true);
            LeaveTown();
            State.GoTo(Steps.Sogno);
        }

        private void LeaveTown()
        {
            _view.ShowTown(false, false);
            _rig.ClearThreads();
            _rig.Goal(null);
            _eachFrame = null;
            ClearFigures();
            _day = null;
        }
    }
}
#endif
