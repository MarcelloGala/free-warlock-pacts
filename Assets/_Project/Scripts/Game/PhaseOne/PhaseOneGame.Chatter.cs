#if FWP_URP
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Game.Scene3D;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// I fumetti: chi si vede chiacchiera mentre il gruppo cammina, mentre si gira per Gormash, e prima di ogni dialogo, quando il giocatore sorvola la scena
    /// e decide lui quando cominciare. Cosa dicono lo sceglie <see cref="Chatter"/>; se il narratore integrato è acceso ne scrive di nuove, e finché scrive
    /// si usano quelle già pronte.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        private Chatter _chatter;
        /// <summary>Chi sta parlando adesso, per non farlo parlare due volte insieme.</summary>
        private readonly HashSet<string> _speaking = new HashSet<string>();
        private readonly List<PhaseOneView.HeadSign> _bubbles = new List<PhaseOneView.HeadSign>();
        /// <summary>Cambia quando si zittiscono tutti: chi stava parlando se ne accorge e smette.</summary>
        private int _hush;
        private int _chats;
        private float _nextChat;
        private Task<string> _writing;
        /// <summary>L'ultima era generata: adesso tocca a una già scritta, che di solito fa più ridere.</summary>
        private bool _generated;
        private ChatSpot _writingFor;

        private void OpenChatter()
        {
            _chatter = new Chatter(State, new SeededRandom(UnityEngine.Random.Range(1, int.MaxValue)));
            Hush();
        }

        /// <summary>Tutti zitti: comincia qualcosa di importante, o cambia scena.</summary>
        private void Hush()
        {
            _hush++;
            _chats = 0;
            _speaking.Clear();
            foreach (var b in _bubbles) Ui.SetVisible(b.Bubble, false);
            _bubbles.Clear();
            _roadSpeaker = null;
            _view.RoadBubble(null, default);
            _writing = null;
            _nextChat = 1.2f;
        }

        /// <summary>Un frame di chiacchiere: ogni tanto ne comincia una.</summary>
        /// <param name="where">Chi può parlare adesso e dove, o null.</param>
        /// <param name="here">Questa persona si vede ancora e non è occupata.</param>
        /// <param name="say">Mostra la battuta, o la toglie se il testo è null.</param>
        /// <param name="atMost">Quante chiacchiere insieme.</param>
        /// <param name="rest">Secondi di silenzio tra una e l'altra, circa.</param>
        private void ChatFrame(Func<ChatSpot> where, Func<string, bool> here, Action<string, string> say, int atMost, float rest)
        {
            _nextChat -= Time.deltaTime;
            if (_nextChat > 0 || _chats >= atMost) return;
            _nextChat = rest * UnityEngine.Random.Range(0.7f, 1.4f);
            var spot = where();
            IReadOnlyList<Line> lines = null;
            if (!_generated && _writing != null && _writing.IsCompleted)
            {
                if (_writing.Status == TaskStatus.RanToCompletion) lines = _chatter.Read(_writing.Result, _writingFor);
                _writing = null;
                // Intanto se ne può essere andato qualcuno.
                if (lines != null && lines.Any(l => !here(l.Who) || _speaking.Contains(l.Who))) lines = null;
            }
            _generated = lines != null;
            if (lines == null && spot != null) lines = _chatter.Next(spot);
            if (lines != null) StartCoroutine(Converse(lines, say));
            Ask(where());
        }

        /// <summary>Chiede al narratore la prossima chiacchiera, da dire quando è pronta.</summary>
        private void Ask(ChatSpot spot)
        {
            if (_writing != null || spot == null || !_game.Narrator.Generative) return;
            var packet = _chatter.Packet(spot);
            if (packet == null) return;
            _writingFor = spot;
            _writing = _game.Narrator.ChatAsync(packet);
        }

        private IEnumerator Converse(IReadOnlyList<Line> lines, Action<string, string> say)
        {
            var run = _hush;
            _chats++;
            var who = lines.Select(l => l.Who).Distinct().ToList();
            foreach (var w in who) _speaking.Add(w);
            foreach (var l in lines)
            {
                say(l.Who, l.Text);
                for (var t = Chatter.Seconds(l.Text); t > 0 && run == _hush; t -= _paused ? 0 : Time.deltaTime) yield return null;
                if (run != _hush) yield break;
                say(l.Who, null);
            }
            foreach (var w in who) _speaking.Remove(w);
            _chats--;
        }

        // ---------------------------------------------------------------- nelle scene

        /// <summary>La figura di chi parla: Nello in paese è un abitante come gli altri.</summary>
        private Shown Speaker(string who) => Find(who) ?? (who == Cast.Nello ? Find("nello") : null);

        private void SayAloud(string who, string text)
        {
            var s = Speaker(who);
            if (s == null) return;
            _bubbles.Remove(s.Sign);
            if (text != null)
            {
                s.Sign.Bubble.text = text;
                _bubbles.Add(s.Sign);
            }
            Ui.SetVisible(s.Sign.Bubble, text != null && s.Figure.Visible);
        }

        /// <summary>Si vede, ed è dentro lo schermo.</summary>
        private bool OnScreen(Shown s)
        {
            if (s == null || !s.Figure.Visible) return false;
            var at = _rig.Project(s.Figure.Feet + Vector3.up);
            return at.x > 0.03f && at.x < 0.97f && at.y > 0.12f && at.y < 0.95f;
        }

        /// <summary>Gormash parla da sola, che la si guardi dai tetti o da vicino.</summary>
        private void TownChatter()
        {
            if (_day.S.stopped || _day.Rushing || _outing != null) return;
            bool Free(Walker w) => OnScreen(Find(w.id)) && !_speaking.Contains(_chatter.Voice(w.id)) && !Busy(w.id);
            ChatFrame(() => _chatter.InTown(_day.S, Free), who => OnScreen(Speaker(who)), SayAloud, _rig.View == Shot.Roofs ? 2 : 1, 2.5f);
        }

        /// <summary>È in una scena che sta per essere guardata: quello che dice si sente lì.</summary>
        private bool Busy(string id) => TownMap.Places.Select(p => _day.ActiveAt(p.Id)).Any(s => s != null && (s.Cast.Contains(id) || s.With == id));

        // ---------------------------------------------------------------- in cammino

        private string _roadSpeaker, _roadText;
        /// <summary>Dov'è ognuno nella vista da vicino.</summary>
        private readonly Dictionary<string, Vector2> _nearAt = new Dictionary<string, Vector2>();

        private void RoadChatter()
        {
            if (_paused) return;
            ChatFrame(() => Trip.Camping ? Chatter.Camp(State) : Chatter.OnTheRoad(State, Land, Trip.Title), who => Journal.Party(State).Contains(who), (who, text) => (_roadSpeaker, _roadText) = (text == null ? null : who, text), 1, 9);
        }

        /// <summary>Il fumetto sulla strada: sopra la testa da vicino, sopra il gruppo e col nome sulla mappa.</summary>
        private void PlaceRoadBubble()
        {
            if (_roadSpeaker == null)
            {
                _view.RoadBubble(null, default);
                return;
            }
            if (_near && _road.Ready && _nearAt.TryGetValue(_roadSpeaker, out var at))
            {
                var p = _road.Project(_nearX, at.x, at.y, 1.75f);
                _view.RoadBubble(_roadText, new Vector2(p.x * _view.NearSize.x, p.y * _view.NearSize.y));
            }
            else _view.RoadBubble($"<b>{Cast.Name(_roadSpeaker)}</b>\n{_roadText}", _view.WorldMap.Above(Board.X, Board.Y));
        }

        /// <summary>Che terra attraversano, a parole.</summary>
        private string Land
        {
            get
            {
                var g = WorldAssets.Grid;
                if (g == null) return "";
                var cell = Trip.Map.Width / g.W;
                int x = Mathf.Clamp(Mathf.FloorToInt(Board.X / cell), 0, g.W - 1), y = Mathf.Clamp(Mathf.FloorToInt(Board.Y / cell), 0, g.H - 1);
                return g.Biomes[g.Biome[y * g.W + x]].Name;
            }
        }

        // ---------------------------------------------------------------- prima di un dialogo

        /// <summary>Il giocatore sorvola la scena, e il dialogo lo aspetta.</summary>
        private bool _flying;
        private Vector2 _flyMiddle, _flyReach;

        /// <summary>Lascia guardare in giro finché il giocatore non decide di cominciare. I personaggi intanto parlano nei fumetti.</summary>
        private IEnumerator Linger(string start = "Inizia il dialogo")
        {
            if (_rig.Place == null || _view.Curtain > 0 || !_shown.Values.Any(s => s.Figure.Visible)) yield break;
            var (view, center, pan, zoom, pace) = (_rig.View, _rig.Center, _rig.Pan, _rig.Zoom, _rig.Pace);
            Hush();
            _view.Hint(null);
            // Si parte da loro, o dalla porta davanti a cui si parla.
            var party = new[] { Cast.Fosco, Cast.Ottavia, Cast.Nello }.Select(Find).Where(s => s != null && s.Figure.Visible).Select(s => s.Figure.At).ToList();
            var middle = view == Shot.Talk || party.Count == 0 ? center : new Vector3(party.Average(a => a.X), center.y, -party.Average(a => a.D));
            (_flyMiddle, _flyReach) = Reach(_rig.Place.Id);
            _rig.Center = new Vector3(0, middle.y, 0);
            _rig.Zoom = 1;
            _rig.Pace = 0.05f;
            _rig.View = Shot.Fly;
            FlyTo(new Vector2(middle.x, -middle.z));
            _flying = true;
            var go = false;
            _view.ShowStart(start, () => go = true);
            var spot = Chatter.Before(State, _rig.Place.Id, _rig.Evening, new string[0]);
            while (!go)
            {
                yield return null;
                var keys = _view.Arrows;
                if (keys != Vector2.zero)
                {
                    FlyTo(_rig.Pan + keys * (9 * _rig.Zoom * Time.deltaTime));
                    _rig.Pace = 0.12f;
                }
                ChatFrame(() =>
                {
                    spot.Present = _shown.Where(s => s.Value.Figure.Visible && !_speaking.Contains(_chatter.Voice(s.Key))).Select(s => _chatter.Voice(s.Key))
                        .OrderBy(w => w == Cast.Fosco ? 0 : w == Cast.Ottavia ? 1 : w == Cast.Nello ? 2 : 3).ToList();
                    return spot;
                }, who => Speaker(who) != null, SayAloud, 1, 2);
            }
            _flying = false;
            _view.HideStart();
            Hush();
            (_rig.View, _rig.Center, _rig.Pan, _rig.Zoom, _rig.Pace) = (view, center, pan, zoom, Mathf.Max(pace, 0.06f));
        }

        /// <summary>Fin dove si può andare: il centro del luogo e quanto ci si allontana, x di lato e y verso chi guarda.</summary>
        private static (Vector2 middle, Vector2 reach) Reach(string place)
        {
            var room = TownRooms.Find(place);
            if (room != null) return (Vector2.zero, new Vector2(Mathf.Max(2, room.Width / 2 - 5), 1.6f));
            switch (place)
            {
                case "cripta": return (Vector2.zero, new Vector2(6.5f, 2.5f));
                case "sogno": return (Vector2.zero, new Vector2(2, 1.5f));
                case "gormash": return (Vector2.zero, new Vector2(14, 8));
                case "piazza": return (new Vector2(0, 3), new Vector2(8, 3));
                case "salone": return (Vector2.zero, new Vector2(2, 1.6f));
                case "porta": return (Vector2.zero, new Vector2(8, 2.5f));
                default: return (Vector2.zero, new Vector2(20, 3));
            }
        }

        private void FlyTo(Vector2 at) => _rig.Pan = new Vector2(
            Mathf.Clamp(at.x, _flyMiddle.x - _flyReach.x, _flyMiddle.x + _flyReach.x), Mathf.Clamp(at.y, _flyMiddle.y - _flyReach.y, _flyMiddle.y + _flyReach.y));

        /// <summary>Toccato qualcuno mentre si sorvola: ci si avvicina.</summary>
        private void FlyTap(Vector2 at)
        {
            var near = _shown.Values.Where(s => s.Figure.Visible).Select(s => (s, l: (_rig.Project(s.Figure.Feet + Vector3.up * 0.7f) - at).magnitude)).OrderBy(o => o.l).FirstOrDefault();
            if (near.s == null || near.l > 0.08f) return;
            _rig.Pace = 0.06f;
            _rig.Zoom = Mathf.Min(_rig.Zoom, 0.75f);
            FlyTo(new Vector2(near.s.Figure.At.X, near.s.Figure.At.D));
        }
    }
}
#endif
