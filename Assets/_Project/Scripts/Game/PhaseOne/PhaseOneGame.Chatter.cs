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
    /// I fumetti: chi si vede chiacchiera mentre il gruppo cammina, mentre si gira per Gormash, e prima di arrivare al punto di un dialogo.
    /// Cosa dicono lo sceglie <see cref="Chatter"/>; se il narratore integrato è acceso ne scrive di nuove, e finché scrive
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
            _live.Clear();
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
                for (var t = Chatter.Seconds(l.Text); t > 0 && run == _hush; t -= Time.deltaTime) yield return null;
                if (run != _hush) yield break;
                say(l.Who, null);
            }
            foreach (var w in who) _speaking.Remove(w);
            _chats--;
        }

        // ---------------------------------------------------------------- nelle scene

        /// <summary>La figura di chi parla: Nello in paese è un abitante come gli altri.</summary>
        private Shown Speaker(string who) => Find(who) ?? (who == Cast.Nello ? Find("nello") : null);

        /// <param name="live">Fa parte di una conversazione: toccando il fumetto si partecipa.</param>
        private void SayAloud(string who, string text, bool live = false)
        {
            var s = Speaker(who);
            if (s == null) return;
            _bubbles.Remove(s.Sign);
            s.Sign.Touchable = live;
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
            TownLines();
            bool Free(Walker w) => OnScreen(Find(w.id)) && !_speaking.Contains(_chatter.Voice(w.id)) && !Busy(w.id);
            ChatFrame(() => _chatter.InTown(_day.S, Free), who => OnScreen(Speaker(who)), (who, text) => SayAloud(who, text), _rig.View == Shot.Roofs ? 2 : 1, 2.5f);
        }

        /// <summary>È in una conversazione vera: niente chiacchiere.</summary>
        private bool Busy(string id) => _day.Chats().Any(c => InChat(c, id));

        private static bool InChat(TownChat c, string id) => c.Lines.Any(l => l.Who == id);

        /// <summary>Le battute che si vedono adesso in paese, una per conversazione.</summary>
        private readonly Dictionary<string, (string who, string text)> _live = new Dictionary<string, (string, string)>();

        /// <summary>Le conversazioni vere del paese vanno avanti nei fumetti di chi parla, che qualcuno le guardi o no.</summary>
        private void TownLines()
        {
            var now = _day.Chats().Where(c => c.Now != null && c.Now.Who.Length > 0).ToDictionary(c => c.Talk, c => (c.Now.Who, c.Now.Text));
            foreach (var old in _live.Where(l => !now.TryGetValue(l.Key, out var n) || n != l.Value).ToList())
            {
                SayAloud(old.Value.who, null);
                _live.Remove(old.Key);
            }
            foreach (var n in now)
            {
                if (!_live.ContainsKey(n.Key)) SayAloud(n.Value.Item1, n.Value.Item2, true);
                _live[n.Key] = n.Value;
                // Si può essere spostata la vista, o chi parla può essere entrato in una casa.
                if (Speaker(n.Value.Item1) is { } s) Ui.SetVisible(s.Sign.Bubble, s.Figure.Visible);
            }
        }

        // ---------------------------------------------------------------- in cammino

        private string _roadSpeaker, _roadText;
        /// <summary>Dov'è ognuno nella vista da vicino.</summary>
        private readonly Dictionary<string, Vector2> _nearAt = new Dictionary<string, Vector2>();

        private void RoadChatter()
        {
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
    }
}
#endif
