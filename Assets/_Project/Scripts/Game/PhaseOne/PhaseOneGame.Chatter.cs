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
        private string _writingAbout = "";
        /// <summary>Fino a quando sta zitto chi ha appena finito un discorso.</summary>
        private readonly Dictionary<string, float> _quiet = new Dictionary<string, float>();
        private const float Quiet = 10;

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
            _chatter?.Forget();
            _day?.Release(_day.S.people.Select(p => p.id));
            _quiet.Clear();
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
        /// <param name="rest">Secondi di silenzio tra la fine di una e l'inizio dell'altra, circa: si deve capire che parlano d'altro.</param>
        /// <param name="town">In paese: chi parla si ferma finché ha finito.</param>
        private void ChatFrame(Func<ChatSpot> where, Func<string, bool> here, Action<string, string> say, int atMost, float rest, bool town = false)
        {
            if (_chats >= atMost) return;
            _nextChat -= Time.deltaTime;
            if (_nextChat > 0) return;
            _nextChat = rest * UnityEngine.Random.Range(0.7f, 1.4f);
            var spot = where();
            Chitchat chat = null;
            if (!_generated && _writing != null && _writing.IsCompleted)
            {
                if (_writing.Status == TaskStatus.RanToCompletion) chat = _chatter.Read(_writing.Result, _writingFor, _writingAbout);
                _writing = null;
                // Intanto se ne può essere andato qualcuno.
                if (chat != null && (chat.Who.Any(w => !here(w) || _speaking.Contains(w)) || town && !Together(chat.Who) || !InEarshot(chat.Who))) chat = null;
            }
            _generated = chat != null;
            if (chat == null && spot != null) chat = _chatter.Next(spot);
            if (chat != null) StartCoroutine(Converse(_chatter.Start(chat), say, rest, town));
            Ask(where());
        }

        /// <summary>Chiede al narratore la prossima chiacchiera, da dire quando è pronta.</summary>
        private void Ask(ChatSpot spot)
        {
            if (_writing != null || spot == null || !_game.Narrator.Generative) return;
            var packet = _chatter.Packet(spot);
            if (packet == null) return;
            _writingFor = spot;
            _writingAbout = (string)packet["argomento"];
            _writing = _game.Narrator.ChatAsync(packet);
        }

        private IEnumerator Converse(Chitchat chat, Action<string, string> say, float rest, bool town)
        {
            var run = _hush;
            _chats++;
            var who = chat.Who;
            var held = town && who.Count > 1 ? who.Select(WalkerOf).ToList() : new List<string>();
            if (held.Count > 0) _day.Hold(held);
            bool Staying() => (held.Count == 0 || _day != null && held.All(_day.Held)) && InEarshot(who);
            foreach (var w in who) _speaking.Add(w);
            foreach (var l in chat.Lines)
            {
                // Sopra la prima battuta si legge di cosa parlano.
                var title = chat.Topic.Length > 0 && l == chat.Lines[0];
                say(l.Who, title ? $"<size=14><color=#96641a><b>{chat.Topic}</b></color></size>\n{Cast.Said(l.Text)}" : Cast.Said(l.Text));
                for (var t = Chatter.Seconds(l.Text) + (title ? 0.8f : 0); t > 0 && run == _hush && Staying(); t -= Time.deltaTime) yield return null;
                if (run != _hush) yield break;
                say(l.Who, null);
                // L'ha chiamato una scena: il discorso finisce qui.
                if (!Staying()) break;
            }
            _day?.Release(held);
            foreach (var w in who)
            {
                _speaking.Remove(w);
                _quiet[w] = Time.time + Quiet;
            }
            _chats--;
            _nextChat = Mathf.Max(_nextChat, rest * UnityEngine.Random.Range(0.8f, 1.3f));
        }

        private static string WalkerOf(string voice) => voice == Cast.Nello ? "nello" : voice;

        /// <summary>Sono ancora abbastanza vicini per parlarsi, e nessuno ha fretta.</summary>
        private bool Together(IReadOnlyList<string> who)
        {
            var people = who.Select(w => _day.S.Find(WalkerOf(w))).ToList();
            return people.Count < 2 || people.All(p => _day.CanStay(p.id) && p.room == people[0].room && p.At.To(people[0].At) < Chatter.Earshot);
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
            bool Free(Walker w) => OnScreen(Find(w.id)) && !_speaking.Contains(_chatter.Voice(w.id)) && !Resting(_chatter.Voice(w.id)) && !Busy(w.id);
            ChatFrame(() => _chatter.InTown(_day.S, Free, w => _day.CanStay(w.id)), who => OnScreen(Speaker(who)) && !Resting(who) && !Busy(WalkerOf(who)), (who, text) => SayAloud(who, text), _rig.View == Shot.Roofs ? 2 : 1, 4, true);
        }

        /// <summary>Ha appena finito un discorso: prende fiato, prima di attaccarne un altro.</summary>
        private bool Resting(string who) => _quiet.TryGetValue(who, out var until) && Time.time < until;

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
                if (!_live.ContainsKey(n.Key)) SayAloud(n.Value.Item1, Cast.Said(n.Value.Item2), true);
                _live[n.Key] = n.Value;
                // Si può essere spostata la vista, o chi parla può essere entrato in una casa.
                if (Speaker(n.Value.Item1) is { } s) Ui.SetVisible(s.Sign.Bubble, s.Figure.Visible);
            }
        }

        // ---------------------------------------------------------------- in cammino

        private string _roadSpeaker, _roadText;
        /// <summary>Dov'è ognuno nella vista da vicino.</summary>
        private readonly Dictionary<string, Vector2> _nearAt = new Dictionary<string, Vector2>();

        /// <summary>In viaggio parlano solo quando li si guarda camminare: dalla mappa si gestisce, non si osserva.</summary>
        private void RoadChatter()
        {
            if (!_near || Watched != null)
            {
                if (_chats > 0) Hush();
                return;
            }
            ChatFrame(() => Chatter.OnTheRoad(State, Land, Trip.Title), who => Journal.Party(State).Contains(who), (who, text) => (_roadSpeaker, _roadText) = (text == null ? null : who, text), 1, 8);
        }

        /// <summary>Il fumetto sulla strada: sopra la testa di chi parla, nella vista da vicino.</summary>
        private void PlaceRoadBubble()
        {
            if (_roadSpeaker != null && _near && _road.Ready && _nearAt.TryGetValue(_roadSpeaker, out var at))
            {
                var p = _road.Project(_nearX, at.x, at.y, 1.75f);
                _view.RoadBubble(_roadText, new Vector2(p.x * _view.NearSize.x, p.y * _view.NearSize.y));
            }
            else _view.RoadBubble(null, default);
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
