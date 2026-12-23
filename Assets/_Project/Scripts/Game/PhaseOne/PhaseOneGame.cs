using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// La Fase 1 giocata: manda avanti le tappe di <see cref="PhaseOneState"/>, mostra gli eventi dello scontro uno alla volta
    /// e raccoglie i comandi. Le regole stanno tutte in <see cref="Fight"/>.
    /// </summary>
    public sealed partial class PhaseOneGame : MonoBehaviour
    {
        private const string FoscoSprite = "popolano-umani-m";

        private static readonly Dictionary<string, string> Sprites = new Dictionary<string, string>
        {
            ["fosco"] = FoscoSprite, ["ottavia"] = "avv-guerriero-umani-f", ["goblin"] = "srd-goblin", ["lupo"] = "srd-wolf"
        };

        public PhaseOneState State { get; private set; }
        public bool Playing => State != null;

        private GameController _game;
        private PhaseOneView _view;

        public void Bind(GameController game, VisualElement root)
        {
            _game = game;
            _view = new PhaseOneView(root);
            _view.SaveClicked += () => ShowSlots(true, -1);
            _view.ReloadClicked += () => ShowSlots(false, -1);
            _view.QuitClicked += () => _game.QuitToTitle();
#if FWP_URP
            Listen();
#endif
        }

        /// <summary>I 3 slot, per salvare o caricare. Per sovrascrivere serve un secondo clic (<paramref name="sure"/>).</summary>
        private void ShowSlots(bool save, int sure)
        {
            var items = new List<(string, string, bool, Action)>();
            for (var i = 0; i < SaveSlots.Count; i++)
            {
                var slot = i;
                var data = SaveSlots.Load(slot);
                var info = data == null ? "vuoto" : $"{(data.IsPhaseOne ? "Fase 1" : "Gioco vecchio")}, {data.heroName} liv. {data.heroLevel}, salvato il {data.savedAt}";
                if (save)
                    items.Add((sure == slot ? $"Slot {slot + 1}: sicuro? Sovrascrivi" : $"Slot {slot + 1}", info, true, () =>
                    {
                        if (data != null && sure != slot)
                        {
                            ShowSlots(true, slot);
                            return;
                        }
                        _view.HideSlots();
                        _view.Toast(_game.SavePhaseOne(slot) ? $"Partita salvata nello slot {slot + 1}." : "Salvataggio non riuscito.");
                    }));
                else
                    items.Add(($"Slot {slot + 1}", info, data != null && data.IsPhaseOne && data.Playable, () => _game.Continue(slot)));
            }
            _view.ShowSlots(save ? "Salva" : "Carica", items);
        }

        /// <summary>Chiude tutto e spegne la scena.</summary>
        public void Close()
        {
            StopAllCoroutines();
            State = null;
            _view.Reset();
            _view.Show(false);
#if FWP_URP
            DropRoom();
#endif
        }

#if !FWP_URP
        public bool Open(PhaseOneState state) => false;
#endif
    }

#if FWP_URP
    public sealed partial class PhaseOneGame
    {
        /// <summary>Un personaggio a schermo: la figura 3D e il segno sulla testa.</summary>
        private sealed class Shown
        {
            public Scene3D.RoomFigure Figure;
            public PhaseOneView.HeadSign Sign;
            public string Name;
            public int MaxHp;
        }

        private struct Rising
        {
            public Label Label;
            public Vector3 At;
            public float Born;
        }

        private static readonly Color HurtColor = new Color(1f, 0.56f, 0.49f), HealColor = new Color(0.56f, 0.88f, 0.66f), CalmColor = new Color(0.81f, 0.78f, 0.87f);
        private static readonly Color WebColor = new Color(0.85f, 0.78f, 1f), GoldColor = new Color(1f, 0.85f, 0.56f);
        private static readonly Color Violet = new Color(1.1f, 0.5f, 1.8f);

        private Scene3D.RoomRig _rig;
        private readonly Dictionary<string, Shown> _shown = new Dictionary<string, Shown>();
        private readonly List<Rising> _rising = new List<Rising>();
        private Texture2D _spider;

        /// <summary>Apre la partita sulla tappa in cui era. Falso se la scena 3D non si può mostrare.</summary>
        public bool Open(PhaseOneState state)
        {
            Close();
            _rig = Scene3D.RoomRig.Create();
            if (_rig == null) return false;
            if (_spider == null)
            {
                _spider = Scene3D.DioramaRig.Pixels(Core.PhaseOne.CryptModel.SpiderTexture(), false);
                _spider.filterMode = FilterMode.Point;
                _view.SetSpider(_spider);
            }
            State = state;
            _view.Show(true);
            _view.SetSpeed(state.doubleSpeed);
            _view.SetThread(state.taut);
            StartCoroutine(Run());
            return true;
        }

        private void DropRoom()
        {
            _shown.Clear();
            _rising.Clear();
            _command = null;
            _select = null;
            _field = null;
            _hover = null;
            _fight = null;
            _view.SetImage(null);
            if (_rig != null) Destroy(_rig.gameObject);
            _rig = null;
        }

        private void OnDestroy()
        {
            if (_spider != null) Destroy(_spider);
        }

        // ---------------------------------------------------------------- le tappe

        private IEnumerator Run()
        {
            while (true)
            {
                _game.SavePhaseOne();
                switch (State.step)
                {
                    case Steps.Buio: yield return Dark(); break;
                    case Steps.Risveglio: yield return Awakening(); break;
                    case Steps.Soglia: yield return Threshold(); break;
                    case Steps.Scontro: yield return FightScene(); break;
                    case Steps.Vittoria: yield return Victory(); break;
                    default:
                        yield return TheEnd();
                        yield break;
                }
            }
        }

        private IEnumerator Dark()
        {
            foreach (var text in Dialogues.Dark)
            {
                var next = false;
                _view.ShowDark(text, () => next = true);
                while (!next) yield return null;
            }
            _view.HideDark();
            State.step = Steps.Risveglio;
            State.line = 0;
        }

        private IEnumerator Awakening()
        {
            ClearFigures();
            _rig.SetLamp(true);
            var fosco = AddFosco(FirstFight.CocoonAt);
            if (State.line == 0)
            {
                // Il bozzolo si apre da solo, poi Fosco si tira su (la caduta, al contrario).
                _rig.SetCocoon(false);
                fosco.Figure.Visible = false;
                _rig.CloseUp = 1;
                _rig.Cut();
                yield return new WaitForSeconds(1.6f);
                var at = _rig.Model.Arena.Cocoon.At;
                _rig.SetCocoon(true);
                _rig.Shake = 0.12f;
                _rig.Sparks(new Vector3(at.X, 2.1f, -at.D - 0.2f), Violet, 34);
                fosco.Figure.Visible = true;
                yield return new WaitForSeconds(fosco.Figure.Once("death", 5, reverse: true) + 0.5f);
                fosco.Figure.Play("idle");
            }
            _rig.CloseUp = 0.55f;
            yield return Talk(Dialogues.AtCocoon(State.deaths));
            if (State.deaths == 0)
            {
                _rig.Sparks(fosco.Figure.Feet + Vector3.up, Violet, 40);
                fosco.Figure.Flash = 1;
                fosco.Figure.Pull = 1;
                _view.Voice("Il patto è stretto: Fosco ha un filo del tuo potere.");
                yield return new WaitForSeconds(2f);
                _view.Voice("");
            }
            State.step = Steps.Soglia;
            State.line = 0;
        }

        private IEnumerator Threshold()
        {
            ClearFigures();
            _rig.SetLamp(true);
            _rig.CloseUp = 0;
            var fosco = AddFosco(FirstFight.CocoonAt);
            fosco.Figure.Pull = 0;
            _rig.Focus = fosco.Figure;
            var goblin = Add("goblin", "goblin", "Goblin", false, FirstFight.GoblinAt, 12, 12);
            goblin.Figure.Left = true;
            Ui.SetVisible(goblin.Sign.Root, false);
            var path = new MoveField(_rig.Model.Arena, FirstFight.CocoonAt, new Spot[0], 30).PathTo(FirstFight.FoscoAt);
            yield return Walk(fosco, path, 3.2f);
            fosco.Figure.Left = false;
            yield return Bubble(fosco, State.deaths == 0 ? "C'è qualcuno. Ha un coltello. Perché ha un coltello?" : "È ancora lì. Con lo stesso coltello.", 2.4f);
            State.OpenFight();
        }

        private IEnumerator Victory()
        {
            ClearFigures();
            _rig.CloseUp = 0;
            var fosco = AddFosco(FirstFight.FoscoAt);
            yield return Talk(Dialogues.Victory);
            var path = new MoveField(_rig.Model.Arena, FirstFight.FoscoAt, new Spot[0], 40).PathTo(new Spot(8.5f, 2.2f));
            yield return Walk(fosco, path, 3.6f);
            State.step = Steps.Fine;
        }

        private IEnumerator TheEnd()
        {
            ClearFigures();
            _view.ShowEnd("Fuori dalla rovina",
                $"Qui finisce il primo pezzo della demo. Fosco verso di te: {State.DevotionText}." + (State.deaths > 0 ? $" Rinato dal bozzolo: {State.deaths}." : "") +
                "\n\nIl prossimo pezzo è la strada, con l'incontro con Ottavia.",
                ("Rifai lo scontro", () =>
                {
                    State.hp = State.maxHp;
                    State.potions = 1;
                    State.step = Steps.Soglia;
                    Open(State);
                }),
                ("Torna al titolo", () => _game.QuitToTitle()));
            yield break;
        }

        private IEnumerator Talk(IReadOnlyList<Line> lines)
        {
            _rig.Blurred = true;
            while (State.line < lines.Count)
            {
                var line = lines[State.line];
                var next = false;
                Whisper picked = null;
                _view.Say(line.Who, line.Text, FoscoSprite, () => next = true, line.Whispers, w => picked = w);
                while (!next && picked == null) yield return null;
                if (picked != null)
                {
                    // La scelta conta subito: se si salva durante la risposta, il sussurro è già stato detto.
                    State.Lean(picked.Lean);
                    State.line++;
                    next = false;
                    _view.Say(Dialogues.Fosco, picked.Reply, FoscoSprite, () => next = true);
                    while (!next) yield return null;
                }
                else State.line++;
            }
            State.line = 0;
            _view.HideTalk();
            _rig.Blurred = false;
        }

        // ---------------------------------------------------------------- figure

        private Shown Add(string id, string kind, string name, bool mine, Spot at, int hp, int maxHp)
        {
            var s = new Shown { Figure = _rig.AddFigure(Sprites[kind], at), Sign = _view.AddSign(name, mine), Name = name, MaxHp = maxHp };
            _shown[id] = s;
            SetHp(s, hp);
            return s;
        }

        private Shown AddFosco(Spot at)
        {
            var s = Add("fosco", "fosco", "Fosco", true, at, State.hp, State.maxHp);
            s.Figure.Pull = State.deaths > 0 || State.step != Steps.Risveglio ? 0 : -1;
            Ui.SetVisible(s.Sign.Root, false);
            return s;
        }

        private void ClearFigures()
        {
            foreach (var s in _shown.Values)
            {
                _rig.Remove(s.Figure);
                s.Sign.Root.RemoveFromHierarchy();
            }
            _shown.Clear();
        }

        private static void SetHp(Shown s, int hp) => s.Sign.Fill.style.width = Length.Percent(Mathf.Clamp01(hp / (float)s.MaxHp) * 100);

        private float Pace => State != null && State.doubleSpeed && State.fighting ? 2f : 1f;

        /// <summary>Aspetta, dimezzando a 2x (anche se si cambia velocità a metà).</summary>
        private IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime * Pace) yield return null;
        }

        private IEnumerator Walk(Shown s, IReadOnlyList<Spot> path, float speed = 4.6f)
        {
            if (path == null) yield break;
            s.Figure.Play("walk", 11);
            for (var i = 1; i < path.Count; i++)
            {
                Spot from = path[i - 1], to = path[i];
                s.Figure.Face(to);
                var length = Mathf.Max(0.001f, from.To(to));
                for (var d = 0f; d < length;)
                {
                    yield return null;
                    d = Mathf.Min(length, d + Time.deltaTime * speed * Pace);
                    _rig.Place(s.Figure, from.Toward(to, d / length));
                }
            }
            s.Figure.Play("idle");
        }

        private IEnumerator Bubble(Shown s, string text, float seconds)
        {
            Ui.SetVisible(s.Sign.Root, true);
            s.Sign.Bubble.text = text;
            Ui.SetVisible(s.Sign.Bubble, true);
            yield return Wait(seconds);
            Ui.SetVisible(s.Sign.Bubble, false);
        }

        private void Rise(Shown s, string text, Color color) =>
            _rising.Add(new Rising { Label = _view.Number(text, color), At = s.Figure.Feet + Vector3.up * (s.Figure.Height + 0.2f), Born = Time.time });

        // ---------------------------------------------------------------- ogni frame

        private void Update()
        {
            if (_view == null || !Playing) return;
            _view.Tick();
            if (_rig == null) return;
            var size = _view.Stage.contentRect.size;
            var root = _view.Stage.panel?.visualTree.layout.width ?? 0f;
            if (float.IsNaN(size.x) || size.x < 1 || size.y < 1 || root <= 0) return;
            var pixels = Screen.width / root;
            _rig.Tick(Mathf.RoundToInt(size.x * pixels), Mathf.RoundToInt(size.y * pixels), _game.OptScenes != SceneQuality.Bassa);
            _view.SetImage(_rig.Output);

            foreach (var s in _shown.Values) _view.Pin(s.Sign.Root, _rig.Project(s.Figure.Feet + Vector3.up * (s.Figure.Height + 0.12f)));
            for (var i = _rising.Count - 1; i >= 0; i--)
            {
                var r = _rising[i];
                var age = (Time.time - r.Born) / 1.3f;
                if (age >= 1)
                {
                    r.Label.RemoveFromHierarchy();
                    _rising.RemoveAt(i);
                    continue;
                }
                r.Label.style.opacity = 1 - age * age;
                _view.Pin(r.Label, _rig.Project(r.At + Vector3.up * age));
            }
        }
    }
#endif
}
