#if FWP_URP
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.Scene3D;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// La mappa del mondo. Durante il racconto ci si cammina da un capitolo all'altro; dopo la fine la notte si entra nel sogno, la mattina votano,
    /// poi camminano.
    /// Le regole sono in <see cref="WorldTrip"/>.
    /// </summary>
    public sealed partial class PhaseOneGame
    {
        private WorldBoard _board;
        private DioramaRig _road;
        private bool _gathered, _roadTried, _near, _onMap;
        /// <summary>Strada fatta nella vista da vicino, in unità del diorama.</summary>
        private float _nearX, _nearFrame;
        private float _mapRefresh;
        private readonly List<DioramaRig.Figure> _pair = new List<DioramaRig.Figure>();
        /// <summary>Quanto vanno veloci i passi nella vista da vicino, e quanto stanno distanti tra loro.</summary>
        private const float NearPace = 1.1f, NearGap = 1.6f;

        private WorldTrip Trip => Board.Trip;
        private int RoadSpeed => Mathf.Clamp(Trip.W.speed, 1, 4);
        /// <summary>Da vicino i passi accelerano meno della strada, o sembrerebbero correre sul posto.</summary>
        private float NearSpeed => Trip.Camping ? 0 : Mathf.Sqrt(RoadSpeed);

        private void ListenWorld()
        {
            _view.WarlockClicked += () =>
            {
                if (Trip.Walking) SetNear(true);
                else FrameParty();
            };
            _view.MapClicked += () =>
            {
                SetNear(false);
                FrameTrip();
            };
            _view.TipClicked += () => SetNear(true);
            _view.RoadSpeedClicked += () =>
            {
                Trip.W.speed = RoadSpeed >= 4 ? 1 : RoadSpeed * 2;
                TellTime();
            };
        }

        private void TellTime() => _view.WorldTime(RoadSpeed);

        private WorldMap _map;
        /// <summary>Il mondo si legge la prima volta che serve: è grande.</summary>
        private WorldMap WorldMap => _map ??= WorldAssets.CreateMap(WorldAssets.WorldId) ?? throw new InvalidOperationException("Manca la mappa del mondo (Resources/Map/world.json)");

        /// <summary>La mappa da guardare, con sopra il gruppo.</summary>
        private WorldBoard Board
        {
            get
            {
                if (_board != null) return _board;
                _board = new WorldBoard(State, WorldMap);
                _board.PlaceTapped += id =>
                {
                    if (!_onMap || !Trip.Known().Contains(id)) _view.PlaceCard(null, null);
                    else _view.PlaceCard(Trip.NameOf(id), !Trip.Walking && id == Trip.Stop?.Id ? "Sono qui." : Trip.W.ideas.Contains(id) ? $"{Trip.About(id)}.\n{Trip.WhoWants(id)}" : Trip.About(id) + ".");
                };
                _board.PartyTapped += () =>
                {
                    if (_onMap && Trip.Walking) SetNear(!_near);
                };
                _view.WorldMap.Bind(_board);
                return _board;
            }
        }

        private void DropWorld()
        {
            _board = null;
            _map = null;
            _gathered = _near = _onMap = _roadTried = false;
            if (_road != null) Destroy(_road.gameObject);
            _road = null;
        }

        private void IntoTheWorld()
        {
            _view.HideEnd();
            _view.Curtain = 1;
            State.GoTo(Steps.Mondo);
            StartCoroutine(Run());
        }

        // ---------------------------------------------------------------- la mappa

        private void OpenMap()
        {
            Trip.Open();
            Board.Sync();
            _near = false;
            _onMap = true;
            Hush();
            _mapRefresh = 0;
            _view.ShowWorld(true);
            FrameTrip();
            TellTime();
            TellNews();
        }

        /// <summary>Si vedono loro e tutte le mete: quelle di cui si parla, o la strada da fare.</summary>
        private void FrameTrip()
        {
            var seen = Trip.Walking ? Trip.Stretch() : Trip.W.ideas.Select(id => (x: Trip.Map.Get(id).X, y: Trip.Map.Get(id).Y)).Append((x: Board.X, y: Board.Y)).ToList();
            float x0 = seen.Min(p => p.x), x1 = seen.Max(p => p.x), y0 = seen.Min(p => p.y), y1 = seen.Max(p => p.y);
            _view.WorldMap.Frame(new Rect(x0, y0, x1 - x0, y1 - y0));
        }

        private void FrameParty() => _view.WorldMap.Frame(new Rect(Board.X - 30, Board.Y - 30, 60, 60));

        private void TellNews()
        {
            var briefing = new List<JournalEntry>();
            if (Trip.Walking) briefing.Add(new JournalEntry(Trip.Title, Trip.Leg?.Text ?? Trip.About(Trip.W.target) + "."));
            else briefing.AddRange(Trip.W.ideas.Distinct().Select(id => new JournalEntry((Trip.Deciding ? "Per " : "Si parla di ") + Trip.NameOf(id), Trip.About(id) + ".", Trip.WhoWants(id))));
            briefing.AddRange(Journal.Quests(State).Where(e => e.State == JournalEntry.Mark.Open));
            _view.WorldNews(briefing, Journal.Chronicle(State), Journal.Lord(State), State.power);
        }

        private void CloseMap()
        {
            _onMap = _near = false;
            Hush();
            _view.ShowWorld(false);
        }

        /// <summary>Un frame di mappa. Falso se a schermo c'è un'altra scena.</summary>
        private bool WorldFrame()
        {
            if (!_onMap) return false;
            Board.Move();
            _mapRefresh -= Time.unscaledDeltaTime;
            if (_mapRefresh <= 0)
            {
                _mapRefresh = 0.2f;
                Board.Sync();
                _view.WorldMap.Refresh();
                _view.Narrator(_game.Narrator.Label);
                _view.WorldTitle(Trip.Walking ? Trip.Title : Trip.Stop?.Name ?? Trip.Title, $"Giorno {State.day} · {Clock.Text(State.Hour)}");
            }
            _view.WorldMap.Animate();
            _view.WorldDark(Clock.Dark(State.Hour));
            if (_near) NearFrame();
            PlaceRoadBubble();
            return true;
        }

        private void SetNear(bool on)
        {
            if (on && _road == null && !_roadTried)
            {
                _roadTried = true;
                _road = DioramaRig.Create();
            }
            _near = on && _road != null;
            if (_near)
            {
                Trip.W.looked = true;
                _view.Tip(false);
            }
            if (on && !_near) _view.Toast("La vista da vicino su questo PC non parte.");
            if (!_near) _view.WorldNear(null);
        }

        private void NearFrame()
        {
            var g = WorldAssets.Grid;
            var root = _view.Stage.panel?.visualTree.layout.width ?? 0f;
            var size = _view.NearSize;
            if (g == null || root <= 0 || float.IsNaN(size.x) || size.x < 1) return;
            var cell = Trip.Map.Width / g.W;
            int cx = Mathf.FloorToInt(Board.X / cell), cy = Mathf.FloorToInt(Board.Y / cell);
            var key = WorldAssets.SceneryKey(cx, cy);
            if (key == null) return;
            _nearX += Time.deltaTime * NearPace * NearSpeed;
            _nearFrame += Time.deltaTime * 8 * NearSpeed;
            _pair.Clear();
            var i = 0;
            foreach (var who in Journal.Party(State).OrderBy(w => w != Cast.Ottavia))
            {
                var strip = SpriteLibrary.Get(Portraits.Sprite(who), Trip.Camping ? "idle" : "walk");
                if (strip == null) continue;
                _nearAt[who] = new Vector2((0.5f - i) * NearGap, i == 0 ? -0.1f : 0.15f);
                _pair.Add(new DioramaRig.Figure
                {
                    Strip = strip, Frame = (int)(_nearFrame + i * 3) % strip.Frames, Tint = Color.white, Offset = _nearAt[who].x, Side = _nearAt[who].y
                });
                i++;
            }
            var pixels = Screen.width / root;
            _road.Tick(key, () => WorldAssets.Diorama(cx, cy), _nearX, Mathf.RoundToInt(size.x * pixels), Mathf.RoundToInt(size.y * pixels), _game.OptScenes != SceneQuality.Bassa, _pair);
            _view.WorldNear(_road.Ready ? _road.Output : null);
        }

        // ---------------------------------------------------------------- le tappe

        /// <summary>Fermi da qualche parte: le ore passano, e la sera comincia da sola se il giocatore non li chiama prima.</summary>
        private IEnumerator World()
        {
            yield return Curtain(true);
            OpenMap();
            var next = "";
            // Prima la sera insieme, poi il sogno.
            var night = Trip.Offers ? Steps.SognoFogli : Steps.SognoMondo;
            string offered = null;
            void Offer()
            {
                var stroll = Trip.CanStroll && State.Hour > 6;
                var label = State.Hour > 6 && State.Hour < 19 ? "Aspetta la sera e passala con loro" : "Passa la sera con loro";
                if (offered == label + stroll) return;
                offered = label + stroll;
                var sleep = (label, true, (Action)(() => next = night));
                if (stroll) _view.WorldButtons(("Scendi a Gormash", false, () => next = Steps.Giro), sleep);
                else _view.WorldButtons(sleep);
            }
            Offer();
            var hours = State.Hour is > 6 and < Timing.EveningAt - Timing.LateEvening ? Timing.EveningAt - State.Hour : Timing.LateEvening;
            _view.WorldVoice(Trip.Deciding ? Trip.Stop != null ? "Qui la strada si divide. Si fermano a dormire, e domattina scelgono." : "Domani la strada si divide. Si accampano e ne parlano attorno al fuoco."
                : Trip.W.fell ? "Sono arrivati zoppicando. Fosco ha le gambe nuove, Ottavia non ha fatto domande."
                : Trip.W.stayedOn == State.day ? "Per oggi restano a Gormash."
                : Trip.W.trips > 0 && Trip.StayChance > 0.4f ? "Sono arrivati tardi: in paese resta poco da sentire, e domani è facile che vogliano fermarsi."
                : Trip.Offers && Trip.W.jobs == 0 && Trip.W.trips > 0 ? "In locanda c’è una bacheca, e un po’ di gente che spera la legga qualcuno."
                : Trip.W.trips == 0 ? "Fuori da Gormash è quasi tutto nebbia. La prossima città la votano loro: tu puoi parlargli stanotte." : null);
            yield return Curtain(false);
            while (next.Length == 0)
            {
                yield return null;
                var passed = Time.deltaTime * RoadSpeed / Timing.IdleHour;
                Clock.Pass(State, passed);
                if ((hours -= passed) <= 0 && next.Length == 0) next = night;
                Offer();
            }
            yield return Curtain(true);
            CloseMap();
            if (next == Steps.Giro) Trip.Stroll();
            State.GoTo(next);
        }

        /// <summary>La sera stanno insieme per un po' (<see cref="Timing.Evening"/>), o finché il giocatore non li manda a letto; poi dormono, e si entra nel sogno.</summary>
        private IEnumerator WorldDream()
        {
            yield return Curtain(true);
            if (JustArrived) yield return EveningTogether(Steps.SognoMondo);
            if (_gathered) yield break;
            Enter("sogno");
            ClearFigures();
            var fosco = AddFosco(new Spot(0, 0.6f), 1);
            Look(Shot.Scene, 0, 0.4f, 0, true);
            yield return Curtain(false);
            yield return Talk(() => Trip.Night());
            _rig.Sparks(fosco.Figure.Feet + Vector3.up, Color.white, 40);
            fosco.Figure.Flash = 1;
            yield return new WaitForSeconds(0.5f);
            yield return Curtain(true);
            Trip.EndNight();
            State.GoTo(Steps.VotoMondo);
        }

        /// <summary>La notte comincia adesso, e la serata insieme non l'hanno ancora fatta.</summary>
        private bool JustArrived
        {
            get
            {
                var together = _gathered;
                _gathered = false;
                return State.line == 0 && State.picks.Count == 0 && !together;
            }
        }

        /// <summary>Prima di sognare stanno insieme. Se è pronto un livello il suo sogno viene prima, e poi si torna a <paramref name="night"/> senza rifare la serata.</summary>
        private IEnumerator EveningTogether(string night)
        {
            _awake = true;
            Gather(true);
            yield return Curtain(false);
            yield return Linger("Falli dormire", Timing.Evening);
            yield return Curtain(true);
            _awake = false;
            _rig.Evening = false;
            if (!State.LevelReady) yield break;
            _gathered = true;
            State.Sleep(night);
        }

        /// <summary>Tutti insieme: al tavolo di una locanda, o attorno al fuoco. La sera acceso, la mattina spento.</summary>
        private void Gather(bool evening)
        {
            _rig.Evening = evening;
            Shown fosco, ottavia;
            if (Trip.Indoors)
            {
                Enter("locanda");
                ClearFigures();
                _rig.Hour = evening ? 21 : TownDay.MorningHour;
                fosco = AddFosco(new Spot(0.35f, -0.5f), 0);
                ottavia = Add(Cast.Ottavia, Cast.Ottavia, new Spot(2.85f, -0.5f));
                if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(4.3f, 0.3f)).Figure.Left = true;
                LookAtTalk(new Spot(1.6f, -0.6f), new Vector3(-0.4f, 3.9f, 9.2f), true);
            }
            else
            {
                Enter("strada");
                ClearFigures();
                var at = RoadFight.CampAt;
                fosco = AddFosco(new Spot(at.X - 1.75f, at.D + 0.35f), 0);
                ottavia = Add(Cast.Ottavia, Cast.Ottavia, new Spot(at.X + 1.75f, at.D + 0.35f));
                if (State.WithNello) Add(Cast.Nello, Cast.Nello, new Spot(at.X + 3, at.D + 0.9f)).Figure.Left = true;
                Look(Shot.Scene, at.X, at.D, 0, true);
            }
            ottavia.Figure.Left = true;
            fosco.Figure.Play("sit");
            ottavia.Figure.Play("sit");
        }

        /// <summary>La mattina votano: al tavolo di una locanda, o attorno al fuoco spento.</summary>
        private IEnumerator WorldVote()
        {
            yield return Curtain(true);
            Gather(false);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Trip.Morning());
            yield return Curtain(true);
            State.GoTo(Trip.Depart());
        }

        /// <summary>Un viaggio del racconto: la strada è decisa.</summary>
        private IEnumerator StoryWalk() => OnTheRoad(Trip.Leg?.Text);

        private IEnumerator WorldWalk() => OnTheRoad(Trip.W.limping ? "Hai ricucito Fosco sul ciglio della strada. Vanno piano, fino al primo posto con una porta." : null);

        /// <summary>Dopo quanto compare l'avviso che si possono guardare da vicino, e quanto resta. Torna a ogni viaggio finché non lo si fa una volta.</summary>
        private const float TipAfter = 2, TipFor = 25;

        private IEnumerator OnTheRoad(string voice)
        {
            yield return Curtain(true);
            OpenMap();
            _view.WorldButtons();
            _view.WorldVoice(voice);
            string next = null;
            bool camping = false, waiting = false;
            yield return Curtain(false);
            var walked = 0f;
            while (next == null)
            {
                yield return null;
                RoadChatter();
                walked += Time.deltaTime;
                _view.Tip(!Trip.W.looked && walked is > TipAfter and < TipAfter + TipFor);
                if (Trip.Camping != camping)
                {
                    camping = !camping;
                    _view.WorldVoice(camping ? "È notte. Si accampano lungo la strada." : voice);
                }
                if (Trip.Waiting && !waiting)
                {
                    waiting = true;
                    _view.WorldVoice(Trip.Leg.Waiting ?? voice);
                }
                next = Trip.Walk(Mathf.Min(0.1f, Time.deltaTime) * RoadSpeed);
            }
            _view.Tip(false);
            if (next == Steps.Agguato)
            {
                _view.WorldVoice("Qualcuno li aspettava.");
                yield return new WaitForSeconds(1.2f);
            }
            else if (next == Steps.Gufo)
            {
                _view.WorldVoice("Qualcosa si è posato sull’albero sopra di loro.");
                yield return new WaitForSeconds(1.2f);
            }
            yield return Curtain(true);
            CloseMap();
            State.GoTo(next);
        }

        private IEnumerator WorldFight()
        {
            _rig.Evening = false;
            Enter("strada");
            var (opening, ending) = Ambush.Words(State);
            yield return Battle(opening, ending);
            yield return Curtain(true);
        }
    }
}
#endif
