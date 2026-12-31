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
    /// I dialoghi. Da svegli vanno avanti da soli, nei fumetti, mentre il giocatore sorvola la scena: se tocca chi parla partecipa, e se non risponde in
    /// tempo decidono loro. Nei sogni è tutto fermo e si va avanti solo quando vuole lui. Quanto dura ogni cosa lo dice <see cref="Timing"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        /// <summary>Partecipa al dialogo: lo vede grande, da vicino. Altrimenti lo guarda da lontano.</summary>
        private bool _joined;
        /// <summary>Da dove si segue un dialogo: dalla mappa (e non si sente), dall'alto con i fumetti, o da dentro.</summary>
        private enum Seat { Away, Above, Inside }
        /// <summary>Ha smesso di partecipare a un discorso in paese prima che finisse.</summary>
        private bool _left;
        /// <summary>Entra nel dialogo che si sta guardando; null se non ce n'è uno.</summary>
        private Action _join;

        private IEnumerator Tell(params string[] lines)
        {
            // Niente schermo nero: si legge in basso sulla mappa.
            if (CanStepAway) StepOut();
            foreach (var text in lines)
            {
                var next = false;
                bool? away = null;
                for (var left = Timing.Reading(text) + 1; !next && (Still || left > 0); left -= Time.deltaTime)
                {
                    if (away != _away)
                    {
                        away = _away;
                        if (_away) _view.WorldVoice(_told = text, true);
                        else _view.ShowDark(text, () => next = true);
                    }
                    yield return null;
                }
            }
            _told = null;
            _view.HideDark();
        }

        /// <summary>
        /// Un discorso, dalla battuta a cui si era. Il copione si richiede a ogni battuta, perché dopo una scelta si allunga con la risposta.
        /// </summary>
        /// <param name="main">Chi sta a sinistra.</param>
        /// <param name="picked">Avvisato di ogni scelta, dopo i suoi effetti.</param>
        /// <param name="atOnce">Si comincia da dentro: parlano con il giocatore, o la scena si guarda solo così.</param>
        /// <param name="town">In paese: chi smette di partecipare torna a girare, e intanto loro vanno avanti.</param>
        private IEnumerator Talk(Func<IReadOnlyList<Line>> script, string main = Cast.Fosco, Action<Choice> picked = null, bool atOnce = false, bool town = false)
        {
            var still = Still;
            _joined = !_away && (still || town || atOnce && !OnTheirOwn || !CanFly);
            _left = false;
            if (!atOnce && State.line == 0 && State.picks.Count == 0)
            {
                if (still) yield return Linger("Inizia il dialogo");
                else if (!_joined && !_away) yield return SmallTalk();
            }
            Hush();
            var skipping = false;
            for (var lines = script(); State.line < lines.Count && !_left; lines = script())
            {
                var line = lines[State.line];
                var from = State.line;
                var offered = Timing.Offered(State, line);
                var choice = -1;
                if (offered.Length > 0) skipping = false;
                if (!skipping)
                {
                    var next = false;
                    Seat? shown = null;
                    // La linea che si accorcia c'è solo per chi ha già aperto la conversazione: se no decidono loro, appena finito di parlare.
                    float Limit() => offered.Length > 0 && _joined ? Timing.Choosing(line) : Timing.Reading(line.Text);
                    float limit = Limit(), left = limit;
                    void Skip() => skipping = true;
                    while (!next && !skipping && choice < 0 && !_left && (still || left > 0))
                    {
                        var seat = _away ? Seat.Away : _joined || !CanFly ? Seat.Inside : Seat.Above;
                        _joined = seat == Seat.Inside;
                        if (shown != seat)
                        {
                            // Chi entra adesso ha tutto il tempo per leggere le scelte.
                            if (shown != null && offered.Length > 0) left = limit = Limit();
                            shown = seat;
                            if (seat == Seat.Inside)
                            {
                                SitDown();
                                bool Other(Line l) => l.Who.Length > 0 && l.Who != main;
                                var dream = _rig.Place?.Id == "sogno";
                                var other = lines.Take(State.line + 1).LastOrDefault(Other) ?? lines.Skip(State.line).FirstOrDefault(Other);
                                // Nel sogno resta in alto sulla tela finché non parla: solo allora si cala.
                                if (dream && other?.Who == Cast.Tessitrice && !lines.Take(State.line + 1).Contains(other)) other = null;
                                _rig.ShowWeaver(other?.Who != Cast.Tessitrice);
                                _view.Say(Cast.Voiced(line), lines.Any(l => l.Who == main) ? main : null, other?.Who, dream, State.power, offered, () => next = true, Skip, i => choice = i);
                                _view.CanLeave(still || !town && !CanFly ? null : () =>
                                {
                                    if (town) _left = true;
                                    else _joined = false;
                                });
                            }
                            else
                            {
                                _view.HideTalk();
                                if (seat == Seat.Above)
                                {
                                    Fly();
                                    Overhear(line, offered.Length > 0);
                                    _view.CanSkip(offered.Length > 0 ? null : Skip);
                                }
                            }
                        }
                        _view.TimeLeft(!still && offered.Length > 0 && _joined ? left / limit : -1);
                        yield return null;
                        if (seat == Seat.Above) FlyWithKeys();
                        // Per scegliere c'è sempre lo stesso tempo vero.
                        left -= offered.Length > 0 && _joined ? Real : Time.deltaTime;
                    }
                    if (!_joined) SayAloud(line.Who, null);
                    if (_left) break;
                }
                if (choice >= 0)
                {
                    if (State.Pick(line, choice)) picked?.Invoke(line.Choices[choice]);
                }
                else if (line.Choices.Length > 0 && !(skipping && offered.Length > 0))
                {
                    choice = Timing.Silence(line, State.dice);
                    if (State.Pick(line, choice, alone: true)) picked?.Invoke(line.Choices[choice]);
                }
                else if (offered.Length == 0) State.line++;
                Clock.Talk(State, State.line - from);
            }
            State.line = 0;
            SitDown();
            _view.HideTalk();
        }

        /// <summary>Una battuta sentita da lontano: nel fumetto di chi parla o, se non si vede, scritta in basso.</summary>
        private void Overhear(Line line, bool asking)
        {
            line = Cast.Voiced(line);
            var seen = Speaker(line.Who)?.Figure.Visible == true;
            if (seen) SayAloud(line.Who, line.Text, true);
            _view.ShowStart("Partecipa", _join, asking ? "Qui puoi dire la tua: entra adesso, o decidono loro." : null, seen ? null : line.Who.Length == 0 ? line.Text : $"<b>{Cast.Name(line.Who)}</b>   {line.Text}");
        }

        /// <summary>Due chiacchiere qualunque prima di arrivare al punto, se ne hanno. Il dialogo poi comincia da solo.</summary>
        private IEnumerator SmallTalk()
        {
            var spot = Chatter.Before(State, _rig.Place.Id, _rig.Evening, new string[0]);
            // In missione i fumetti sono la conversazione vera, dalla prima battuta: di altro si parla solo la sera, attorno a un fuoco o a un tavolo.
            if (spot.Where != ChatSpot.Fire && spot.Where != ChatSpot.Table || State.step == Steps.RitornoLavoro) yield break;
            Fly();
            _view.ShowStart("Partecipa", _join, null, null);
            _nextChat = 0.5f;
            var talked = false;
            for (var left = 1.5f; !_joined && !_away && (_chats > 0 || !talked && left > 0); left -= Time.deltaTime)
            {
                yield return null;
                FlyWithKeys();
                if (!talked) ChatFrame(() => Around(spot), who => Speaker(who) != null, (who, text) => SayAloud(who, text, true), 1, 2);
                talked |= _chats > 0;
            }
            // Un attimo di silenzio, e poi le cose serie.
            for (var left = 2.5f; talked && !_joined && !_away && left > 0; left -= Time.deltaTime)
            {
                yield return null;
                FlyWithKeys();
            }
            Hush();
        }

        // ---------------------------------------------------------------- guardarsi intorno

        /// <summary>Il giocatore sorvola la scena.</summary>
        private bool _flying;
        private Vector2 _flyMiddle, _flyReach;
        /// <summary>L'inquadratura del capitolo, da rimettere quando si smette di volare.</summary>
        private (Shot view, Vector3 center, Vector2 pan, float zoom, float pace) _seat;

        private bool CanFly => _flying || _rig.Place != null && Veil <= 0 && _shown.Values.Any(s => s.Figure.Visible);

        private void Fly()
        {
            _join = () => _joined = true;
            _rig.ShowWeaver(true);
            if (_flying) return;
            _seat = (_rig.View, _rig.Center, _rig.Pan, _rig.Zoom, _rig.Pace);
            _view.Hint(null);
            // Si parte da loro, o dalla porta davanti a cui si parla.
            var party = new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello }.Select(Find).Where(s => s != null && s.Figure.Visible).Select(s => s.Figure.At).ToList();
            var middle = _seat.view == Shot.Talk || party.Count == 0 ? _seat.center : new Vector3(party.Average(a => a.X), _seat.center.y, -party.Average(a => a.D));
            (_flyMiddle, _flyReach) = Reach(_rig.Place.Id);
            _rig.Center = new Vector3(0, middle.y, 0);
            _rig.Zoom = 1;
            _rig.Pace = 0.05f;
            _rig.View = Shot.Fly;
            FlyTo(new Vector2(middle.x, -middle.z));
            _flying = true;
        }

        /// <summary>Si torna all'inquadratura del capitolo.</summary>
        private void SitDown()
        {
            _join = null;
            _view.HideStart();
            if (!_flying) return;
            _flying = false;
            Hush();
            (_rig.View, _rig.Center, _rig.Pan, _rig.Zoom, _rig.Pace) = (_seat.view, _seat.center, _seat.pan, _seat.zoom, Mathf.Max(_seat.pace, 0.06f));
        }

        /// <summary>Lascia guardare in giro finché il giocatore non decide di cominciare, o finché dura. I personaggi intanto parlano nei fumetti.</summary>
        /// <param name="passing">Il tempo che passa intanto; con questo dura tutto quanto anche visto dalla mappa.</param>
        private IEnumerator Linger(string start, float seconds = float.PositiveInfinity, System.Action<float> passing = null)
        {
            if (!_away && !CanFly) yield break;
            Hush();
            var go = false;
            bool? away = null;
            var spot = Chatter.Before(State, _rig.Place.Id, _rig.Evening, new string[0]);
            for (; !go && seconds > 0; seconds -= Time.deltaTime)
            {
                if (away != _away)
                {
                    away = _away;
                    if (!_away)
                    {
                        Fly();
                        _join = null;
                        _view.ShowStart(start, () => go = true, null, null);
                    }
                    // Dalla mappa non c'è niente da guardare: si fa in fretta.
                    else if (passing == null) seconds = Mathf.Min(seconds, AwayRest);
                }
                yield return null;
                passing?.Invoke(Time.deltaTime);
                if (_away) continue;
                FlyWithKeys();
                ChatFrame(() => Around(spot), who => Speaker(who) != null, (who, text) => SayAloud(who, text), 1, 4);
            }
            SitDown();
        }

        /// <summary>Chi c'è in scena e non sta già parlando.</summary>
        private ChatSpot Around(ChatSpot spot)
        {
            spot.Present = _shown.Where(s => s.Value.Figure.Visible && !_speaking.Contains(_chatter.Voice(s.Key))).Select(s => _chatter.Voice(s.Key))
                .OrderBy(w => w == Cast.Fosco ? 0 : w == Cast.Ottavia ? 1 : w == Cast.Nello ? 2 : 3).ToList();
            return spot;
        }

        private void FlyWithKeys()
        {
            var keys = _view.Arrows;
            if (keys == Vector2.zero || !_flying) return;
            FlyTo(_rig.Pan + keys * (9 * _rig.Zoom * Real));
            _rig.Pace = 0.12f;
        }

        /// <summary>Fin dove si può andare: il centro del luogo e quanto ci si allontana, x di lato e y verso chi guarda.</summary>
        private static (Vector2 middle, Vector2 reach) Reach(string place)
        {
            var room = TownRooms.Find(place);
            if (room != null) return (Vector2.zero, new Vector2(Mathf.Max(2, room.Width / 2 - 5), 1.6f));
            if (CityMap.IsCity(place)) return (Vector2.zero, new Vector2(16, 8));
            switch (place)
            {
                case "cripta": return (Vector2.zero, new Vector2(6.5f, 2.5f));
                case "sogno": return (Vector2.zero, new Vector2(2, 1.5f));
                case "gormash": return (Vector2.zero, new Vector2(14, 8));
                case "piazza": return (new Vector2(0, 3), new Vector2(8, 3));
                case "salone": return (Vector2.zero, new Vector2(2, 1.6f));
                case "trono": return (Vector2.zero, new Vector2(3, 1.6f));
                case "porta":
                case "mura":
                case "paesino": return (Vector2.zero, new Vector2(8, 2.5f));
                default: return (Vector2.zero, new Vector2(20, 3));
            }
        }

        private void FlyTo(Vector2 at) => _rig.Pan = new Vector2(
            Mathf.Clamp(at.x, _flyMiddle.x - _flyReach.x, _flyMiddle.x + _flyReach.x), Mathf.Clamp(at.y, _flyMiddle.y - _flyReach.y, _flyMiddle.y + _flyReach.y));

        /// <summary>La figura toccata, o null.</summary>
        private string Touched(Vector2 at)
        {
            var near = _shown.Where(s => s.Value.Figure.Visible).Select(s => (s.Key, l: (_rig.Project(s.Value.Figure.Feet + Vector3.up * 0.7f) - at).magnitude)).OrderBy(o => o.l).FirstOrDefault();
            return near.Key == null || near.l > 0.08f ? null : near.Key;
        }

        /// <summary>Toccato qualcuno mentre si sorvola: se parlano si partecipa, altrimenti ci si avvicina.</summary>
        private void FlyTap(Vector2 at)
        {
            var who = Touched(at);
            if (who == null) return;
            if (_join != null)
            {
                _join();
                return;
            }
            _rig.Pace = 0.06f;
            _rig.Zoom = Mathf.Min(_rig.Zoom, 0.75f);
            var spot = _shown[who].Figure.At;
            FlyTo(new Vector2(spot.X, spot.D));
        }

        /// <summary>Toccato un fumetto: si entra in quella conversazione.</summary>
        private void BubbleTap(PhaseOneView.HeadSign sign)
        {
            if (_join != null) _join();
            else if (Strolling && _outing == null) TakePart(_shown.FirstOrDefault(s => s.Value.Sign == sign).Key);
        }
    }
}
#endif
