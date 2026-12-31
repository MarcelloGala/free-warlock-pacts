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
    /// qui si mostrano le persone dove stanno e si muove la telecamera. La giornata non si ferma mai: il giocatore guarda, e se vuole partecipa.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        private TownDay _day;
        /// <summary>Chi segue la telecamera; null = tutto il paese.</summary>
        private string _followed;
        /// <summary>La conversazione a cui si sta partecipando.</summary>
        private IEnumerator _outing;
        private bool _toEvening;
        /// <summary>La giornata va avanti.</summary>
        private bool _open;
        /// <summary>Il giocatore gira con la vista per il paese (niente discorsi, niente sipario).</summary>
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
            if (place == "gormash") ShowWorks();
            if (!_shown.ContainsKey("oste"))
            {
                ClearFigures();
                foreach (var w in _day.S.people)
                {
                    var s = Add(w.id, w.id, w.At, exact: true);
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
                f.Play(w.Walking && !_day.Held(w.id) && (_open || _arriving) ? "walk" : w.sitting && SpriteLibrary.Has(Portraits.Sprite(w.id), "sit") ? "sit" : "idle");
            }
            _shown[Cast.Fosco].Figure.Pull = _arriving ? -1 : 0;
        }

        /// <summary>Un frame di paese: passa il tempo, si muovono le persone, la telecamera segue, si aggiornano cartelli e fili.</summary>
        private void TownFrame(float dt)
        {
            if (_peeking) _free = _outing == null && _view.Curtain <= 0;
            PassDay(dt);
            // Chi si segue è entrato in una casa, o ne è uscito.
            if (_free && _outing == null && Followed != (Indoors?.Id ?? "")) Follow(_followed);
            MovePeople(dt);
            _rig.Hour = _day.S.hour;

            var keys = _view.Arrows;
            if (_free && _followed == null && keys != Vector2.zero)
            {
                Slide(_rig.Pan + keys * (16 * _rig.Zoom * Real));
                _rig.Pace = 0.12f;
            }
            if (_free) Aim();
            var outside = _free && _rig.Place.Id == "gormash";
            foreach (var p in TownMap.Places)
                _rig.Thread(p.Id, outside && _day.ActiveAt(p.Id) != null ? new Vector3(p.Door.X, p.Top, 1.4f - p.Door.D) : (Vector3?)null);
            if (!_free)
            {
                HideShop();
                return;
            }
            var round = State.step == Steps.Mondo && _day.Rounds != null && State.life.town == WorldTrip.Home;
            _view.Day(_day, _followed, _followed == null && _rig.Pan == Vector2.zero, Near() is { } chat ? "Partecipa: " + Talkers(chat) : null, round ? who => Routine.Brief(State.life, who, Clock.Now(State)) : (Func<string, string>)null);
            ShowTrail(round ? State.life : null, Clock.Now(State));
            TownChatter();
            _view.Labels(outside ? OutsideLabels() : RoomLabels());
        }

        /// <summary>Le persone vanno avanti, che qualcuno le guardi o no.</summary>
        private void PassDay(float dt)
        {
            // Nel mondo l'ora la fa passare la sosta (WorldTrip.Stay), tranne mentre si partecipa a un discorso: lì la sosta aspetta.
            var clock = State.step != Steps.Mondo || _outing != null;
            // A 4x un frame è lungo: a pezzetti, o salterebbero gli angoli.
            for (var left = dt; left > 0; left -= 0.05f)
            {
                var part = Mathf.Min(0.05f, left);
                if (_arriving) _day.TickArrival(part);
                if (_open) _day.Tick(part, clock);
            }
        }

        // ---------------------------------------------------------------- telecamera

        /// <summary>Sposta la vista sopra i tetti, senza uscire dal paese.</summary>
        private void Slide(Vector2 to) => _rig.Pan = new Vector2(Mathf.Clamp(to.x, -14, 14), Mathf.Clamp(to.y, -8, 8));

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
            var chats = _day.Chats();
            foreach (var p in TownMap.Places)
            {
                var chat = chats.Find(c => c.Where == p.Id);
                var who = chat != null ? Talkers(chat) : Guests(p.Id) is var g && g.Count > 0 ? string.Join(", ", g.Select(w => Cast.Name(_chatter.Voice(w)))) : null;
                var at = _rig.Project(new Vector3(p.Door.X, who != null ? p.Top : p.Sign, 1.4f - p.Door.D));
                if (who == null && (at.x < -0.05f || at.x > 1.05f || at.y < 0 || at.y > 0.95f)) continue;
                list.Add((p.Id, at, who));
            }
            return list;
        }

        /// <summary>Chi del gruppo è in questa casa.</summary>
        private List<string> Guests(string room) => _day.S.people.Where(w => w.room == room && Journal.Party(State).Contains(_chatter.Voice(w.id))).Select(w => w.id).ToList();

        /// <summary>In una casa: quello di cui si sta parlando, e l'uscita.</summary>
        private List<(string, Vector2, string)> RoomLabels()
        {
            var list = new List<(string, Vector2, string)>();
            var room = Indoors;
            var chats = _day.Chats();
            foreach (var p in room.Spots)
            {
                var chat = chats.Find(c => c.Where == p.Id || p.Id == room.HostSpot && c.Where == room.Id);
                if (chat == null && p.Id != TownRooms.Exit) continue;
                list.Add((p.Id, _rig.Project(new Vector3(p.Sign.X, p.Sign.Y, -p.Sign.D)), chat == null ? null : Talkers(chat)));
            }
            return list;
        }

        /// <summary>Chi parla in una conversazione, per nome.</summary>
        private static string Talkers(TownChat c) => string.Join(" e ", c.Lines.Select(l => l.Who).Where(w => w.Length > 0).Distinct().Select(Cast.Name));

        // ---------------------------------------------------------------- comandi

        private void ListenTown()
        {
            void IfFree(Action go)
            {
                if (Strolling && _outing == null) go();
            }
            _view.PlaceClicked += id =>
            {
                if (_walk != null) AskPlace(id);
                else IfFree(() => Touch(id));
            };
            _view.PartyClicked += id =>
            {
                if (_walk != null) FollowInCity(_followed == id ? null : id);
                else IfFree(() => Follow(_followed == id ? null : id));
            };
            _view.RoofsClicked += () =>
            {
                if (_walk != null) FollowInCity(null);
                else IfFree(() => Follow(null));
            };
            _view.EveningClicked += () => IfFree(() => _toEvening = true);
            _view.UsePressed += () => IfFree(() =>
            {
                if (Near() is { } chat) _outing = TakePart(chat);
            });
        }

        /// <summary>Toccato un cartello: si partecipa a quello che succede lì, oppure si va a vedere chi del gruppo è entrato lì.</summary>
        private void Touch(string id)
        {
            var room = Indoors;
            // Un cartello dell'altro luogo, rimasto a schermo per un istante mentre si entra o si esce.
            if (!(room != null ? room.Spots.Any(p => p.Id == id) : TownMap.Places.Any(p => p.Id == id))) return;
            if (id == TownRooms.Exit) Follow(null);
            else if (_day.Chats().Find(c => c.Where == id || room != null && id == room.HostSpot && c.Where == room.Id) is { } chat) _outing = TakePart(chat);
            else if (room == null && Guests(id) is var g && g.Count > 0) Follow(g[0]);
            else if (room == null) _view.TownVoice($"{TownMap.Find(id).Name}: adesso è tutto tranquillo.");
        }

        /// <summary>La conversazione di chi segue la telecamera, se sta parlando.</summary>
        private TownChat Near() => _followed == null ? null : _day.Chats().Find(c => InChat(c, _followed) || _followed == Cast.Fosco && c.Talk == _day.S.visit);

        // ---------------------------------------------------------------- partecipare

        /// <summary>Toccato qualcuno: se sta parlando si partecipa.</summary>
        private void TakePart(string who)
        {
            if (who != null && _day.Chats().Find(c => InChat(c, who) || who == Cast.Fosco && c.Talk == _day.S.visit) is { } chat) _outing = TakePart(chat);
        }

        /// <summary>Si entra in una conversazione dalla battuta a cui è arrivata.</summary>
        private IEnumerator TakePart(TownChat chat)
        {
            // Se è in un altro luogo da quello che si guarda ci si arriva al buio.
            var inside = chat.Where == "locanda" ? "locanda" : chat.Talk.StartsWith("sala:") ? _day.Fosco.room : "";
            if (inside != (Indoors?.Id ?? "")) yield return Curtain(true, 0.25f);
            // Intanto possono aver finito.
            if (_day.Chats().Find(c => c.Talk == chat.Talk) is { } now)
            {
                State.line = Mathf.Clamp(now.At, 0, now.Lines.Count - 1);
                _day.Join(now);
                yield return TownTalk();
            }
            yield return Curtain(false, 0.25f);
        }

        /// <summary>Inquadra chi parla e fa sentire il discorso, mentre il resto del paese va avanti.</summary>
        private IEnumerator TownTalk()
        {
            var scene = _day.Watching;
            var door = _day.TalkPlace;
            var spot = _day.TalkInside;
            var hidden = Veil > 0;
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
            yield return new WaitForSeconds(0.4f);
            yield return Talk(() => _day.TalkLines(), door != null && scene != null ? scene.Cast[0] : Cast.Fosco, atOnce: true, town: true);

            _day.EndTalk(_left);
            var moved = Followed != (Indoors?.Id ?? "");
            if (moved) yield return Curtain(true, 0.25f);
            ShowTown(Followed);
            _rig.Pace = 0.05f;
            Aim();
            if (moved) _rig.Cut();
            yield return Curtain(false, 0.25f);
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

        /// <summary>Il primo giorno in paese. Va avanti anche se nessuno guarda: si entra cliccando Gormash sulla mappa.</summary>
        private IEnumerator Town()
        {
            var fresh = _day != null;
            if (_day == null) OpenDay();
            _followed = null;
            _open = true;
            // Una partita salvata a metà di un discorso: dalla mappa lo finiscono da soli.
            if (_away && _day.S.talk.Length > 0) _day.EndTalk(true);
            _outing = _day.S.talk.Length > 0 ? TownTalk() : null;
            _toEvening = false;
            ShowTown(Followed);
            Aim();
            if (Veil >= 1) _rig.Cut();
            var seen = !_away;
            if (seen) _view.ShowTown(true, true);
            if (fresh && seen)
            {
                _rig.Pace = 0.03f;
                _view.TownVoice(TownHint);
            }
            if (_outing == null) yield return Curtain(false);
            while (!_day.Over && !_toEvening)
            {
                if (seen == _away)
                {
                    seen = !_away;
                    if (seen) SeeTown();
                }
                _free = _outing == null && !_away;
                if (_outing != null) yield return Outing();
                yield return null;
                if (_away) PassDay(Step(0.05f));
            }
            _open = _free = false;
            Hush();
            _view.TownVoice(null);
            if (!_away) _view.ShowTown(true, false);
            if (State.step == Steps.Giro)
            {
                yield return Curtain(true);
                LeaveTown();
                State.GoTo(Steps.Mondo);
            }
            else State.GoTo(Steps.Sera);
        }

        private const string TownHint = "Il paese va avanti da solo. Tocca chi parla, o un filo che vibra, per partecipare.";

        /// <summary>Si entra in paese: per primo si vede il gruppo.</summary>
        private void SeeTown()
        {
            _view.ShowTown(true, true);
            _view.TownVoice(TownHint);
            Follow(Cast.Fosco);
            _rig.Cut();
        }

        /// <summary>Il giocatore partecipa a un discorso in paese, fino alla fine o finché non smette.</summary>
        private IEnumerator Outing()
        {
            _free = false;
            Hush();
            _view.ShowTown(true, false);
            _view.TownVoice(null);
            yield return _outing;
            _outing = null;
            if (_leaving) Peek(false);
            else if (!_away) _view.ShowTown(true, true, !_peeking);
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
            _view.Trail(null, null);
            HideShop();
            _rig.ClearThreads();
            _open = false;
            _eachFrame = null;
            ClearFigures();
            _day = null;
        }
    }
}
#endif
