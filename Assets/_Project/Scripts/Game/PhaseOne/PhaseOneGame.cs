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
    /// La Fase 1 giocata, dal bozzolo ai lavori della bacheca: manda avanti le tappe di <see cref="PhaseOneState"/> e mostra quello che succede.
    /// Le regole stanno in Core. Qui c'è il giro generale; ogni capitolo ha il suo file (Crypt, Road, Town, Dream, Woods, Lesson, Pastures, Jobs), e così gli scontri (Fight).
    /// </summary>
    public sealed partial class PhaseOneGame : MonoBehaviour
    {
        /// <summary>La partita vera, quella che si salva; e il momento di un altro warlock che si sta giocando, se c'è (vedi <see cref="Bands.Stage"/>).</summary>
        private PhaseOneState _main, _guest;
        public PhaseOneState Main => _main;
        /// <summary>Quello che è a schermo adesso.</summary>
        public PhaseOneState State => _guest ?? _main;
        public bool Playing => _main != null;

        private GameController _game;
        private PhaseOneView _view;

        public void Bind(GameController game, VisualElement root)
        {
            _game = game;
            _view = new PhaseOneView(root);
            _view.SaveClicked += () => ShowSlots(true, -1);
            _view.ReloadClicked += () => ShowSlots(false, -1);
            _view.TitleClicked += () => _game.QuitToTitle();
            _view.QuitClicked += () => _game.QuitGame();
            _view.QualityClicked += () =>
            {
                _game.OptScenes = _game.OptScenes == SceneQuality.Bassa ? SceneQuality.Alta : SceneQuality.Bassa;
                TellQuality();
            };
            TellQuality();
            _view.DreamsClicked += () =>
            {
                _game.OptDreams = !_game.OptDreams;
                _view.Dreams(_game.OptDreams);
            };
            _view.Dreams(_game.OptDreams);
            _view.BookAsked += Book;
            ListenBag();
#if FWP_URP
            ListenShop();
#endif
            _view.NarratorClicked += () =>
            {
                _game.OptUseLlm = !_game.Narrator.UseLocal;
                _view.Narrator(_game.Narrator.Label);
            };
            _view.SkipTutorialClicked += () =>
            {
                var state = _main;
                Tutorial.Skip(state);
                Open(state);
            };
            _view.MenuToggled += open =>
            {
                if (!Playing) return;
                _menuOpen = open;
                KeepTime();
                _view.Narrator(_game.Narrator.Label);
                _view.CanSkipTutorial(Tutorial.Running(State));
            };
#if FWP_URP
            Listen();
            ListenWorld();
            ListenBand();
            ListenAway();
            ListenNight();
#endif
        }

        public void Warn(string text) => _view.Toast(text);

        /// <summary>Si sogna: è tutto fermo, e si aspetta il giocatore.</summary>
        private bool Still => Timing.Waits(State.step);

        private bool _menuOpen;

        /// <summary>A che velocità va il gioco: la stessa sulla mappa e nelle scene.</summary>
        private int GameSpeed => _main == null ? 1 : Mathf.Clamp(_main.world.speed, 1, 4);

        /// <summary>
        /// 1x, 2x e 4x valgono per tutto quello che si muove o si dice, perché corre il tempo intero. Non si ferma nemmeno con un menu aperto, tranne nei sogni.
        /// Quello che serve al giocatore per decidere si conta con <see cref="Real"/>.
        /// </summary>
        private void KeepTime() => Time.timeScale = _dreaming || _menuOpen && Still ? 0 : GameSpeed;

        /// <summary>Si è nel sogno di un abitante (PhaseOneGame.Night.cs): lì il tempo non passa.</summary>
        private bool _dreaming;

        /// <summary>I secondi veri di questo frame, a qualunque velocità.</summary>
        private static float Real => Time.deltaTime / Mathf.Max(1, Time.timeScale);

        /// <summary>I secondi di gioco di questo frame, senza salti se il PC si impunta.</summary>
        private static float Step(float most) => Mathf.Min(most * Mathf.Max(1, Time.timeScale), Time.deltaTime);

        private void TellQuality() => _view.Quality(_game.OptScenes == SceneQuality.Bassa ? "bassa" : "alta");

        private static readonly (string id, string label)[] BookTabs = { ("compagnia", "Compagnia"), ("patti", "Patti"), ("missioni", "Missioni"), ("cronaca", "Cronaca") };

        private void Book(string tab)
        {
            if (Playing) _view.ShowBook(tab, BookTabs, tab == "patti" ? Journal.Pacts(_main) : tab == "missioni" ? Journal.Quests(_main) : tab == "cronaca" ? Journal.Chronicle(_main) : Journal.Company(_main));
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
            if (Playing) Time.timeScale = 1;
            _menuOpen = false;
            _main = _guest = null;
            _view.Reset();
            _view.Show(false);
#if FWP_URP
            DropScene();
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
            public string Kind;
            public int MaxHp;
            /// <summary>Dove sta, o dove sta andando.</summary>
            public Spot To;
        }

        private struct Rising
        {
            public Label Label;
            public Vector3 At;
            public float Born;
        }

        private static readonly Color HurtColor = Ui.Hex("#ff8f7d"), BoltHurtColor = Ui.Hex("#d9a6ff"), HealColor = Ui.Hex("#8fe0a8"), CalmColor = Ui.Hex("#cfc6df");
        private static readonly Color WebColor = Ui.Hex("#d9c6ff"), GoldColor = Ui.Hex("#ffd890");
        // Scintille: colori che si accendono, non quelli della scritta.
        private static readonly Color Violet = new Color(1.1f, 0.5f, 1.8f), Pale = new Color(1.3f, 1.1f, 1.7f), Red = new Color(1.5f, 0.35f, 0.18f);

        private Scene3D.PlaceRig _rig;
        private readonly Dictionary<string, Shown> _shown = new Dictionary<string, Shown>();
        private readonly List<Rising> _rising = new List<Rising>();
        /// <summary>Quello che il capitolo fa a ogni frame (telecamera che segue, paese che vive).</summary>
        private Action<float> _eachFrame;

        /// <summary>Apre la partita sulla tappa in cui era. Falso se la scena 3D non si può mostrare.</summary>
        public bool Open(PhaseOneState state)
        {
            return Launch(state, null);
        }

        /// <param name="map">Il mondo già letto, se c'è: leggerlo da capo è lento.</param>
        private bool Launch(PhaseOneState state, Core.World.WorldMap map)
        {
            Close();
            _rig = Scene3D.PlaceRig.Create();
            if (_rig == null) return false;
            _main = state;
            _map = map;
            State.CatchUp();
            OpenChatter();
            _view.Show(true);
            TellTime();
            _view.SetThread(state.taut);
            StartCoroutine(Run());
            return true;
        }

        private void DropScene()
        {
            if (_chatter != null) Hush();
            _shown.Clear();
            _rising.Clear();
            _eachFrame = null;
            _tapped = null;
            ForgetTurn();
            _day = null;
            _pleaLeft = -1;
            _outing = null;
            _free = _open = _arriving = _flying = _away = _wanted = _entered = false;
            _join = null;
            DropWorld();
            _view.SetImage(null);
            if (_rig != null) Destroy(_rig.gameObject);
            _rig = null;
        }

        // ---------------------------------------------------------------- le tappe

        private IEnumerator Run()
        {
            while (State.step != Steps.Fine)
            {
                if (Watched is { } other)
                {
                    _game.SavePhaseOne();
                    yield return Accompany(other);
                    continue;
                }
                // Se stanno per dormire, prima si va a vedere chi legge la lettera: i sogni si visitano uno dopo l’altro.
                if (State.step == Steps.RiposoLungo && LetterCalls() is { } letter) State.GoTo(letter);
                _game.SavePhaseOne();
                yield return Stand(State.step);
                yield return Chapter(State.step);
            }
            _game.SavePhaseOne();
            ShowEnd();
        }

        private IEnumerator Chapter(string step)
        {
            switch (step)
            {
                case Steps.Buio: return Dark();
                case Steps.Risveglio: return Awakening();
                case Steps.Patto: return Pact();
                case Steps.Soglia: return Threshold();
                case Steps.Scontro: return CryptFight();
                case Steps.Rinascita: return Rebirth();
                case Steps.Vittoria: return Victory();
                case Steps.Partenza: return StoryWalk();
                case Steps.Strada: return Road();
                case Steps.ScontroStrada: return RoadBattle();
                case Steps.Fuoco: return Campfire();
                case Steps.VersoGormash: return StoryWalk();
                case Steps.Arrivo: return Arrival();
                case Steps.Gormash: return Town();
                case Steps.Sera: return Evening();
                case Steps.Sogno: return Dream();
                case Steps.Colazione: return Breakfast();
                case Steps.Pentole: return PotsDay();
                case Steps.VersoBosco: return StoryWalk();
                case Steps.Bosco: return Woods();
                case Steps.ScontroBosco: return WoodsBattle();
                case Steps.Capanna: return Hut();
                case Steps.DalBosco: return StoryWalk();
                case Steps.Ritorno: return Homecoming();
                case Steps.Notte: return SecondNight();
                case Steps.Poteri: return ChoosePowers();
                case Steps.Prova: return Trial();
                case Steps.ScontroProva: return TrialBattle();
                case Steps.DopoProva: return AfterTrial();
                case Steps.Mattina: return ShepherdAsks();
                case Steps.VersoPascoli: return StoryWalk();
                case Steps.Pascoli: return Pastures();
                case Steps.Tana: return Den();
                case Steps.Attesa: return BeforeTheDen();
                case Steps.ScontroPascoli: return PastureBattle();
                case Steps.Cuccioli: return AfterTheDen();
                case Steps.DaiPascoli: return StoryWalk();
                case Steps.RitornoPascoli: return ChiefsDoor();
                case Steps.TerzaNotte: return ThirdNight();
                case Steps.Ramo: return ChooseBranch();
                case Steps.ProvaRamo: return DoubleTrial();
                case Steps.ScontroRamo: return DoubleBattle();
                case Steps.DopoRamo: return AfterDouble();
                case Steps.MattinaLavori: return JobsMorning();
                case Steps.GiroLavori: return JobsWork();
                case Steps.SeraLavori: return JobsEvening();
                case Steps.SeraFilo: return SilkEvening();
                case Steps.SognoFogli: return SheetsNight();
                case Steps.Bacheca: return NoticeBoard();
                case Steps.VersoCarro: return StoryWalk();
                case Steps.VersoTana: return StoryWalk();
                case Steps.VersoLavoro: return StoryWalk();
                case Steps.Lavoro: return ErrandTraces();
                case Steps.Bivio: return ErrandChoice();
                case Steps.AttesaLavoro: return BeforeErrandFight();
                case Steps.ScontroLavoro: return ErrandBattle();
                case Steps.DopoLavoro: return AfterErrand();
                case Steps.DalLavoro: return StoryWalk();
                case Steps.RitornoLavoro: return ErrandHome();
                case Steps.QuartaNotte: return FourthNight();
                case Steps.Crescita: return ChooseGrowth();
                case Steps.DopoCrescita: return AfterGrowth();
                case Steps.DalCapo: return AtTheChief();
                case Steps.VersoRovina: return StoryWalk();
                case Steps.Cripta: return BackToTheCrypt();
                case Steps.ScontroCripta: return BonesBattle();
                case Steps.Reliquia: return RelicFound();
                case Steps.VersoCapo: return StoryWalk();
                case Steps.Tradimento: return Betrayal();
                case Steps.Scorta: return EscortOut();
                case Steps.ScontroScorta: return EscortBattle();
                case Steps.FuocoScorta: return CampAfterEscort();
                case Steps.QuintaNotte: return FifthNight();
                case Steps.SognoQuinto: return LastLevel();
                case Steps.UltimaCrescita: return ChooseLast();
                case Steps.DopoUltima: return AfterLast();
                case Steps.ProvaUltima: return GorrokTrial();
                case Steps.ScontroUltima: return GorrokBattle();
                case Steps.Consiglio: return Council();
                case Steps.Ingresso: return AtTheGate();
                case Steps.ScontroIngresso: return GateBattle();
                case Steps.Piazza: return InTheSquare();
                case Steps.ScontroPiazza: return SquareBattle();
                case Steps.Salone: return InTheHall();
                case Steps.ScontroSalone: return HallBattle();
                case Steps.DiNascosto: return InSecret();
                case Steps.Culla: return Cradle();
                case Steps.Saluto: return Greeting();
                case Steps.Ritirata: return Retreat();
                case Steps.Mondo: return World();
                case Steps.SognoMondo: return WorldDream();
                case Steps.VotoMondo: return WorldVote();
                case Steps.Cammino: return WorldWalk();
                case Steps.Agguato: return WorldFight();
                case Steps.Gufo: return OwlAtDawn();
                case Steps.Riposo: return ShortRest();
                case Steps.RiposoLungo: return LongRest();
                case Steps.SognoRiposo: return RestDream();
                case Steps.Giro: return Town();
                case Steps.Addio: return FarewellSupper();
                case Steps.Gilda: return GuildTable();
                case Steps.Alleati: return JointCouncil();
                case Steps.Paesino: return VillageArrival();
                case Steps.Vigilia: return VillageCouncil();
                case Steps.Assalto: return VillageAssault();
                case Steps.ScontroPaesino: return VillageBattle();
                case Steps.CullaPaesino: return VillageCradle();
                case Steps.RitirataPaesino: return VillageRetreat();
                case Steps.VigiliaAltamura: return SiegeCouncil();
                case Steps.Mura: return AtTheWalls();
                case Steps.ScontroMura: return WallsBattle();
                case Steps.PiazzaAltamura: return InAltamura();
                case Steps.Trono: return ThroneRoom();
                case Steps.ScontroTrono: return ThroneBattle();
                case Steps.ReDeposto: return KingDown();
                case Steps.RitirataAltamura: return SiegeRetreat();
                case Steps.Incontro: return Encounter();
                case Steps.Lettera: return LetterNight();
                case Steps.SognoPatto: return PactDream();
                default: throw new InvalidOperationException("Tappa sconosciuta: " + step);
            }
        }

        // ---------------------------------------------------------------- scena, sipario, telecamera

        /// <summary>Apre un luogo (vuoto, se prima si era altrove) e lo mostra dietro al sipario.</summary>
        private void Enter(string place)
        {
            if (_rig.Place?.Id == place) return;
            ClearFigures();
            _eachFrame = null;
            if (!_rig.Open(place)) throw new InvalidOperationException("Non riesco ad aprire il luogo " + place);
        }

        /// <summary>Chiude o apre il sipario nero. Se è già così non aspetta.</summary>
        private IEnumerator Curtain(bool closed, float seconds = 0.8f)
        {
            var to = closed ? 1f : 0f;
            if (_away)
            {
                _veil = to;
                if (!closed && _wanted) GoSee();
                yield break;
            }
            if (Mathf.Approximately(_view.Curtain, to)) yield break;
            // Finita una scena niente nero, e non si salta in quella dopo: si torna a vederli dall'alto. Per rivederli da vicino si toccano.
            if (closed && CanStepAway)
            {
                StepOut();
                _veil = 1;
                yield break;
            }
            while (!Mathf.Approximately(_view.Curtain, to))
            {
                yield return null;
                if (_away)
                {
                    _veil = to;
                    yield break;
                }
                _view.Curtain = Mathf.MoveTowards(_view.Curtain, to, Time.deltaTime / seconds);
            }
            // Giusto giusto: un avanzo minuscolo sembrerebbe un sipario ancora chiuso.
            _view.Curtain = to;
        }

        /// <param name="x">Il centro dell'inquadratura, a terra: x e verso chi guarda, più l'altezza.</param>
        private void Look(Scene3D.Shot shot, float x = 0, float d = 0, float y = 0, bool cut = false)
        {
            // Mentre il giocatore si guarda intorno l'inquadratura è sua: questa vale da quando smette.
            if (_flying)
            {
                (_seat.view, _seat.center) = (shot, new Vector3(x, y, -d));
                return;
            }
            _rig.View = shot;
            _rig.Center = new Vector3(x, y, -d);
            if (cut) _rig.Cut();
        }

        // ---------------------------------------------------------------- figure

        /// <param name="id">Il nome con cui lo si ritrova; <paramref name="kind"/> dice che aspetto ha.</param>
        private Shown Add(string id, string kind, Spot at, string label = null, bool mine = true, int hp = 1, int maxHp = 1, bool exact = false)
        {
            // Negli scontri il posto lo decidono le regole; nelle scene, dove si sta comodi più vicino a quello voluto.
            if (label == null && !exact) at = Settle(at);
            var s = new Shown { To = at, Figure = _rig.AddFigure(Portraits.Sprite(kind), at), Sign = _view.AddSign(label ?? "", mine), Kind = kind, MaxHp = maxHp };
            (s.Figure.Tint, s.Figure.Size) = Portraits.Look(kind);
            _shown[id] = s;
            SetHp(s, hp);
            s.Sign.ShowLife(label != null);
            return s;
        }

        private Shown AddFosco(Spot at, float pull)
        {
            var s = Add(Cast.Fosco, Cast.Fosco, at);
            s.Figure.Pull = pull;
            return s;
        }

        private Shown Find(string id) => id != null && _shown.TryGetValue(id, out var s) ? s : null;

        private void ClearFigures()
        {
            Hush();
            foreach (var s in _shown.Values)
            {
                _rig.Remove(s.Figure);
                s.Sign.Root.RemoveFromHierarchy();
            }
            _shown.Clear();
        }

        private static void SetHp(Shown s, int hp) => s.Sign.Fill.style.width = Length.Percent(Mathf.Clamp01(hp / (float)s.MaxHp) * 100);

        /// <summary>Aspetta: a 2x la metà, a 4x un quarto, anche se si cambia velocità nel mezzo.</summary>
        private IEnumerator Wait(float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private IEnumerator Walk(Shown s, params Spot[] path) => Walk(s, (IReadOnlyList<Spot>)path.Prepend(s.Figure.At).ToList());

        /// <summary>Un posto dove non si finisce dentro niente e nessuno, vicino a quello voluto.</summary>
        private Spot Settle(Spot want, Shown me = null)
        {
            var others = _shown.Values.Where(s => s != me && s.Figure.Visible).Select(s => s.To).ToList();
            var place = _rig.Place.Id;
            return _rig.Arena != null ? _rig.Arena.Stand(want, others) : (place == "gormash" ? TownMap.Town : CityMap.IsCity(place) ? CityMap.MapOf(CityMap.TownOf(place)) : TownRooms.Find(place)?.Map)?.Stand(want, others) ?? want;
        }

        private IEnumerator Walk(Shown s, IReadOnlyList<Spot> path)
        {
            if (path == null || path.Count == 0) yield break;
            if (_fight == null)
            {
                var stops = path.ToList();
                s.To = stops[stops.Count - 1] = Settle(stops[stops.Count - 1], s);
                if (_rig.Arena != null) stops = stops.Take(1).Concat(Enumerable.Range(1, stops.Count - 1).SelectMany(i => _rig.Arena.Route(stops[i - 1], stops[i]).Skip(1))).ToList();
                path = stops;
            }
            s.Figure.Play("walk", 11);
            for (var i = 1; i < path.Count; i++)
            {
                Spot from = path[i - 1], to = path[i];
                s.Figure.Face(to);
                var length = Mathf.Max(0.001f, from.To(to));
                for (var d = 0f; d < length;)
                {
                    yield return null;
                    d = Mathf.Min(length, d + Time.deltaTime * 4.6f);
                    _rig.Put(s.Figure, from.Toward(to, d / length));
                }
            }
            s.Figure.Play("idle");
        }

        private IEnumerator Bubble(Shown s, string text, float seconds)
        {
            s.Sign.Bubble.text = text;
            Ui.SetVisible(s.Sign.Bubble, true);
            yield return Wait(seconds);
            // Nel frattempo può averne cominciato un altro.
            if (s.Sign.Bubble.text == text) Ui.SetVisible(s.Sign.Bubble, false);
        }

        private void Rise(Shown s, string text, Color color) =>
            _rising.Add(new Rising { Label = _view.Number(text, color), At = s.Figure.Feet + Vector3.up * 1.3f, Born = Time.time });

        // ---------------------------------------------------------------- ogni frame

        private void Update()
        {
            if (_view == null || !Playing) return;
            KeepTime();
            _view.Tick();
            _view.Power(State.power, (State.power > 0 || Started) && State.step != Steps.Fine);
            _view.Diary(Started);
            BandFrame();
            if (!Playing) return;
            _view.CanMap(CanStepAway || _peeking && _view.Curtain <= 0);
            if (WorldFrame()) return;
            if (_rig == null || _rig.Place == null) return;
            var size = _view.Stage.contentRect.size;
            var root = _view.Stage.panel?.visualTree.layout.width ?? 0f;
            if (float.IsNaN(size.x) || size.x < 1 || size.y < 1 || root <= 0) return;
            var dt = Step(0.05f);
            _eachFrame?.Invoke(dt);
            var pixels = Screen.width / root;
            _rig.Tick(Mathf.RoundToInt(size.x * pixels), Mathf.RoundToInt(size.y * pixels), _game.OptScenes != SceneQuality.Bassa);
            _view.SetImage(_rig.Output);

            foreach (var s in _shown.Values) _view.Pin(s.Sign.Root, _rig.Project(s.Figure.Feet + Vector3.up * (s.Figure.Height + 0.12f)));
            // La scritta sta sotto il bordo del cerchio più vicino a chi guarda.
            if (_fight != null && _rig.Arena != null) _view.PinDropNote(_rig.Project(new Vector3(_rig.Arena.Lamp.At.X, 0, -_rig.Arena.Lamp.At.D - _rig.Arena.Lamp.R - 0.75f)));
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

        /// <summary>La cripta è finita: da qui il Potere si vede anche a zero.</summary>
        private bool Started => State.step != Steps.Buio && State.step != Steps.Risveglio && State.step != Steps.Patto && State.step != Steps.Soglia && State.step != Steps.Scontro && State.step != Steps.Rinascita;

        // ---------------------------------------------------------------- mouse sulla scena

        /// <summary>Toccata la scena, dovunque.</summary>
        private Action _tapped;
        private Vector2 _pressedAt, _panFrom;
        private bool _pressed, _dragged;

        private Vector2 ToScreen(Vector3 local)
        {
            var size = _view.Stage.contentRect.size;
            return new Vector2(local.x / Mathf.Max(1, size.x), local.y / Mathf.Max(1, size.y));
        }

        private void Listen()
        {
            var stage = _view.Stage;
            stage.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_rig == null) return;
                if (e.button == 1) Deselect();
                if (e.button != 0) return;
                stage.CapturePointer(e.pointerId);
                (_pressed, _dragged, _pressedAt, _panFrom) = (true, false, e.localPosition, _rig.Pan);
            });
            stage.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (_rig == null) return;
                Vector2 at = e.localPosition, by = at - _pressedAt;
                if (_pressed && by.magnitude > 9) _dragged = true;
                if (_pressed && _dragged) Drag(by / Mathf.Max(1, stage.contentRect.height));
                else if (!_pressed) Hover(ToScreen(at));
            });
            stage.RegisterCallback<PointerUpEvent>(e =>
            {
                if (!_pressed || e.button != 0) return;
                _pressed = false;
                stage.ReleasePointer(e.pointerId);
                if (_dragged || _rig == null) return;
                var at = ToScreen(e.localPosition);
                _tapped?.Invoke();
                if (_flying) FlyTap(at);
                else if (_fight != null) Click(at);
                else if (Strolling && _outing == null) TakePart(Touched(at));
                else if (_walk != null) TouchInCity(at);
            });
            stage.RegisterCallback<PointerCaptureOutEvent>(_ => _pressed = false);
            stage.RegisterCallback<WheelEvent>(e =>
            {
                if (_rig == null || !Strolling && !_flying && !_peeking) return;
                _rig.Zoom = Mathf.Clamp(_rig.Zoom * Mathf.Exp(e.delta.y * 0.033f), _flying ? 0.6f : 0.45f, _flying ? 1.4f : 1.15f);
                _rig.Pace = 0.12f;
            });
            _view.BubbleClicked += BubbleTap;
            ListenFight();
            ListenTown();
        }

        /// <summary>Trascinando si sposta la vista: di lato negli scontri, dappertutto sopra i tetti e mentre si guarda un dialogo. <paramref name="by"/> è in altezze di schermo.</summary>
        private void Drag(Vector2 by)
        {
            if (_flying)
            {
                FlyTo(_panFrom - new Vector2(by.x, by.y * 1.4f) * (7 * _rig.Zoom));
                _rig.Pace = 0.2f;
            }
            else if (_rig.View == Scene3D.Shot.Low || _rig.View == Scene3D.Shot.High) _rig.Pan = new Vector2(Mathf.Clamp(_panFrom.x - by.x * 14, -9, 9), 0);
            else if (_rig.View == Scene3D.Shot.Roofs && (Strolling || _peeking))
            {
                var k = 19 * _rig.Zoom;
                Slide(_panFrom - new Vector2(by.x, by.y * 1.4f) * k);
                _rig.Pace = 0.2f;
            }
        }

        // ---------------------------------------------------------------- la fine

        private void ShowEnd()
        {
            List<string> Titles(params SceneStatus[] which) => TownStories.Scenes.Where(s => which.Contains(State.town.Status(s.Id))).Select(s => s.Title).ToList();
            var ends = new (string, Action)[]
            {
                ("Continua nel mondo", IntoTheWorld), ("Ricomincia dal bozzolo", () => _game.NewPhaseOne()), ("Carica una partita", () => ShowSlots(false, -1)), ("Torna al titolo", () => _game.QuitToTitle())
            };
            _view.ShowEnd(
                Conquest.Outcome(State),
                new[]
                {
                    ("Livello di Fosco", State.level.ToString()), ("Ramo di Fosco", Lesson.Path(State)), ("Dono di Fosco", Gifts.Find(State.gift)?.Name ?? "Nessuno, ancora"), ("Poteri di Fosco", Lesson.Known(State)), ("Fili di Gormash", $"{Conquest.Held(State)} su 5"), ("Fosco verso di te", State.DevotionText), ("Segni degli ordini", Relic.Marks(State)), ("Fosco e Ottavia", State.BondText), ("Fosco e Nello", State.NelloText), ("Potere rimasto", State.power.ToString()), ("Volte che Fosco è morto", State.deaths.ToString()),
                    ("Scene viste a Gormash", $"{Titles(SceneStatus.Seen).Count} su {TownStories.Scenes.Length}")
                },
                State.notes, Titles(SceneStatus.Missed, SceneStatus.Never),
                ends);
        }
    }
#endif
}
