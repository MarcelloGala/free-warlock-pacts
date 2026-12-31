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
        private MapRig _land;
        private bool _landTried;
        private DioramaRig _road;
        private bool _roadTried, _near, _onMap;
        /// <summary>Strada fatta nella vista da vicino, in unità del diorama.</summary>
        private float _nearX, _nearFrame;
        private float _mapRefresh;
        private readonly List<DioramaRig.Figure> _pair = new List<DioramaRig.Figure>();
        /// <summary>Quanto vanno veloci i passi nella vista da vicino, e quanto stanno distanti tra loro.</summary>
        private const float NearPace = 1.1f, NearGap = 1.6f;

        private WorldTrip Trip => Board.Trip;
        /// <summary>Da vicino i passi accelerano meno della strada, o sembrerebbero correre sul posto.</summary>
        private float NearSpeed => Mathf.Sqrt(GameSpeed);

        private void ListenWorld()
        {
            ListenCity();
            _view.WarlockClicked += () =>
            {
                if (_away) GoSee();
                else if (Watched is { } p ? Bands.Walking(p) : Trip.Walking) SetNear(true);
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
                _main.world.speed = GameSpeed >= 4 ? 1 : GameSpeed * 2;
                KeepTime();
                TellTime();
            };
        }

        private void TellTime() => _view.WorldTime(GameSpeed);

        private WorldMap _map;
        /// <summary>Il mondo si legge la prima volta che serve: è grande.</summary>
        private WorldMap WorldMap => _map ??= WorldAssets.CreateMap(WorldAssets.WorldId) ?? throw new InvalidOperationException("Manca la mappa del mondo (Resources/Map/world.json)");

        /// <summary>La mappa da guardare, con sopra il gruppo.</summary>
        private WorldBoard Board
        {
            get
            {
                if (_board != null) return _board;
                _board = new WorldBoard(_main, WorldMap);
                _board.PlaceTapped += id =>
                {
                    if (!_onMap) return;
                    // Ci sono loro: si entra, e li si vede.
                    if (PartyPlace?.Id == id)
                    {
                        GoIn();
                        return;
                    }
                    var mine = id == WorldTrip.Home && City.Open(State);
                    OpenCity(mine);
                    if (mine) return;
                    OpenVillage(Villages.Find(State, id) != null || IsAltamura(id) || IsCrown(id) ? id : Siege.Ordered(State) && Trip.W.order == Scouts.Altamura ? "Vanno ad Altamura. Qualcun altro ci va da più tempo, più piano, e di notte." : null);
                    if (_villageOpen != null) return;
                    if (!Trip.Known().Contains(id)) _view.PlaceCard(null, null);
                    else _view.PlaceCard(Trip.NameOf(id), Trip.W.ideas.Contains(id) ? $"{Trip.About(id)}.\n{Trip.WhoWants(id)}" : Trip.About(id) + ".");
                };
                _board.PartyTapped += () =>
                {
                    if (!_onMap) return;
                    if (_away || PartyPlace != null) GoIn();
                    else if (Watched == null && Trip.Walking) SetNear(!_near);
                };
                _board.CaravanTapped += () =>
                {
                    if (!_onMap) return;
                    OpenCity(false);
                    OpenVillage(null);
                    _view.PlaceCard("Carovana di Gormash", City.Caravan(State, Trip.Map));
                };
                _board.OtherTapped += (name, about) =>
                {
                    if (!_onMap) return;
                    if (Watched is { } p && name == Cast.Name(p.who) && PartyPlace != null)
                    {
                        GoIn();
                        return;
                    }
                    OpenCity(false);
                    OpenVillage(null);
                    if (name == WorldBoard.Hunters && Watched == null) ShowHunt();
                    else _view.PlaceCard(name, about);
                };
                if (!_landTried)
                {
                    _landTried = true;
                    _land = MapRig.Create(WorldMap);
                    _view.WorldMap.Stage = _land;
                }
                _view.WorldMap.Bind(_board);
                return _board;
            }
        }

        /// <summary>Altamura ha una scheda tutta sua da quando se ne parla come di una cosa da prendere.</summary>
        private bool IsAltamura(string id) => id == Scouts.Altamura && Siege.Known(State);

        private void DropWorld()
        {
            _nameless = false;
            _view.HideNaming();
            CloseNight();
            _board = null;
            _map = null;
            _near = _onMap = _roadTried = _cityOpen = _peeking = false;
            _villageOpen = _scout = null;
            _cityPage = PhaseOneView.WorksPage;
            _place = null;
            _cityNews.Clear();
            if (_road != null) Destroy(_road.gameObject);
            _road = null;
            _view.WorldMap.Stage = null;
            if (_land != null) Destroy(_land.gameObject);
            _land = null;
            _landTried = false;
            _auto = null;
            _bandWait = 0;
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
            if (Watched == null) Trip.Open();
            Board.Sync();
            _near = _away = _wanted = false;
            _onMap = true;
            Hush();
            _mapRefresh = 0;
            _view.ShowWorld(true);
            FrameTrip();
            TellTime();
            TellNews();
            _view.Works(City.Open(State));
            ShowCity();
            _villageShown = null;
            ShowVillage();
        }

        /// <summary>Si vedono loro e tutte le mete di cui si parla; in cammino la mappa li segue, perché tutta la strada insieme è troppo lunga.</summary>
        private void FrameTrip()
        {
            if (Watched is { } p)
            {
                FrameParty(Bands.Walking(p));
                return;
            }
            if (Trip.Walking || Trip.W.ideas.Count == 0)
            {
                FrameParty(Trip.Walking);
                return;
            }
            var seen = Trip.W.ideas.Select(id => (x: Trip.Map.Get(id).X, y: Trip.Map.Get(id).Y)).Append((x: Board.X, y: Board.Y)).ToList();
            float x0 = seen.Min(p => p.x), x1 = seen.Max(p => p.x), y0 = seen.Min(p => p.y), y1 = seen.Max(p => p.y);
            _view.WorldMap.Frame(new Rect(x0, y0, x1 - x0, y1 - y0));
        }

        private void FrameParty(bool around = false)
        {
            var (x, y) = PartyAt;
            _view.WorldMap.Close(Watched is { } p ? WorldBoard.BandId(p.who) : WorldBoard.GroupId, x, y, around);
        }

        /// <summary>Dov'è sulla mappa il gruppo che si guarda.</summary>
        private (float x, float y) PartyAt
        {
            get
            {
                return Watched is { } p ? Board.Where(p) : (Board.X, Board.Y);
            }
        }

        private void TellNews()
        {
            var briefing = new List<JournalEntry>();
            if (Watched is { } p)
            {
                briefing.Add(new JournalEntry("Il gruppo di " + Cast.Name(p.who), Bands.Report(p).ToArray()));
                briefing.Add(new JournalEntry("Adesso", Bands.Doing(p, Trip.Map)));
                if (City.Open(State)) briefing.Add(City.News(State, Trip.Map));
                _view.WorldNews(briefing, Journal.Chronicle(State), Journal.Lord(State), State.power);
                return;
            }
            if (_away) briefing.Add(new JournalEntry("Adesso", Away.Doing(State)));
            if (State.InWorld || State.wounds.Count > 0) briefing.Add(new JournalEntry("Come stanno", Rest.Report(State).ToArray()));
            if (Trip.Walking) briefing.Add(new JournalEntry(Trip.Title, Trip.Leg?.Text ?? Trip.About(Trip.W.target) + "."));
            else briefing.AddRange(Trip.W.ideas.Distinct().Select(id => new JournalEntry((Trip.Deciding ? "Per " : "Si parla di ") + Trip.NameOf(id), Trip.About(id) + ".", Trip.WhoWants(id))));
            if (City.Open(State)) briefing.Add(City.News(State, Trip.Map));
            if (Devourer.News(State, Trip.Map) is { } rival) briefing.Add(rival);
            if (AshKing.News(State, Trip.Map) is { } king) briefing.Add(king);
            if (Warden.News(State, Trip.Map) is { } warden) briefing.Add(warden);
            if (Truces.News(State) is { } truce) briefing.Add(truce);
            if (Clashes.News(State) is { } clash) briefing.Add(clash);
            if (Ages.News(State) is { } century) briefing.Add(century);
            if (Hunt.News(State, Trip.Map) is { } heroes) briefing.Add(heroes);
            briefing.AddRange(Journal.Quests(State).Where(e => e.State == JournalEntry.Mark.Open));
            _view.WorldNews(briefing, Journal.Chronicle(State), Journal.Lord(State), State.power);
        }

        private void CloseMap()
        {
            if (_peeking) Peek(false);
            _onMap = _near = false;
            Hush();
            _view.ShowWorld(false);
        }

        /// <summary>Un frame di mappa. Falso se a schermo c'è un'altra scena.</summary>
        private bool WorldFrame()
        {
            if (!_onMap) return false;
            _mapRefresh -= Time.unscaledDeltaTime;
            var refresh = _mapRefresh <= 0;
            if (refresh)
            {
                _mapRefresh = 0.2f;
                CityFrame();
                if (_peeking) PlaceFrame();
            }
            // Il paese dall'alto è una scena come le altre; la mappa intanto è nascosta.
            if (_peeking) return false;
            Board.Move();
            if (refresh)
            {
                Board.Sync();
                _view.WorldMap.Refresh();
                _view.Narrator(_game.Narrator.Label);
                if (_away) TellAway();
                if (Watched is { } p) _view.WorldTitle(Bands.Walking(p) ? "In viaggio con " + Cast.Name(p.who) : p.cityName, $"Giorno {(int)(p.band.clock / 24)} · {Clock.Text(p.band.clock % 24)}");
                else 
                {
                    // Uno scontro conta mezz'ora, ma solo alla fine: intanto l'ora avanza a ogni giro, se no sembra tutto fermo.
                    var hour = State.Hour + (_away && State.fighting ? Mathf.Min(0.45f, State.fight.round * 0.05f) : 0);
                    _view.WorldTitle(_away ? AwayTitle : Trip.Walking ? Trip.Title : Trip.Stop?.Name ?? Trip.Title, $"Giorno {State.day + (hour >= 24 ? 1 : 0)} · {Clock.Text(hour % 24)}");
                }
            }
            var now = Watched is { } seen && seen.band.phase.Length > 0 ? seen.band.clock % 24 : State.Hour;
            // Sulla mappa in 3D è la luce stessa a cambiare con l'ora. Mentre li si guarda camminare da vicino, è coperta.
            if (_land != null) _land.Hour = now;
            _view.WorldMap.HighQuality = _game.OptScenes != SceneQuality.Bassa;
            if (!_near || !_view.WorldMap.In3D) _view.WorldMap.Animate();
            _view.WorldDark(_view.WorldMap.In3D && !_near ? 0 : Clock.Dark(now));
            // Arrivati, si torna alla mappa.
            if (_near && Watched is { } walker && !Bands.Walking(walker)) SetNear(false);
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
            var (hereX, hereY) = PartyAt;
            int cx = Mathf.FloorToInt(hereX / cell), cy = Mathf.FloorToInt(hereY / cell);
            var key = WorldAssets.SceneryKey(cx, cy);
            if (key == null) return;
            _nearX += Real * NearPace * NearSpeed;
            _nearFrame += Real * 8 * NearSpeed;
            _pair.Clear();
            var i = 0;
            foreach (var who in Watched is { } p ? p.band.mates.Select(m => m.id).Prepend(p.who) : Journal.Party(State).OrderBy(w => w != Cast.Ottavia))
            {
                var strip = SpriteLibrary.Get(Portraits.Sprite(who), "walk");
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

        /// <summary>Fermi da qualche parte: le ore passano e fanno tutto da soli (vedi <see cref="WorldTrip.Stay"/>). Si guarda.</summary>
        private IEnumerator World()
        {
            yield return Curtain(true);
            OpenMap();
            _view.WorldButtons();
            var next = "";
            var news = "";
            var told = 0f;
            string voice = null;
            yield return Curtain(false);
            while (next.Length == 0)
            {
                yield return null;
                // Chi sta partecipando a un discorso in paese lo finisce.
                if (_outing != null) yield return Outing();
                next = Trip.Stay(Step(0.1f) / Timing.IdleHour) ?? LetterCalls() ?? next;
                // Una notizia alla volta, il tempo di leggerla.
                told -= Real;
                if (told <= 0)
                {
                    news = Trip.News.Count > 0 ? Trip.News[0] + "." : "";
                    if (news.Length > 0) Trip.News.RemoveAt(0);
                    told = news.Length > 0 ? Timing.Reading(news) : 0;
                }
                var now = news.Length > 0 ? news : Trip.Doing;
                if (now == voice) continue;
                voice = now;
                _view.WorldVoice(now, hint: HowToSee);
                TellNews();
            }
            yield return LeaveMap(next);
            State.GoTo(next);
        }

        /// <summary>Il sogno di un riposo lungo, quando c'è una strada da scegliere.</summary>
        private IEnumerator WorldDream()
        {
            yield return Curtain(true);
            yield return DreamPlace();
            yield return Talk(() => Trip.Night());
            yield return Awaken();
            State.GoTo(Trip.EndNight());
        }

        /// <summary>Tutti insieme: al tavolo di una locanda, o attorno al fuoco. Di notte acceso, di giorno spento.</summary>
        private void Gather(bool evening)
        {
            _rig.Evening = evening;
            var who = new List<string> { Cast.Fosco, Cast.Ottavia };
            if (State.WithNello) who.Add(Cast.Nello);
            var indoors = !State.InWorld || Trip.Indoors;
            Enter(indoors ? InnOf(State.InWorld ? Trip.Stop : null) : "strada");
            if (indoors) _rig.Hour = evening ? 21 : Mathf.Clamp(State.Hour, TownDay.MorningHour, 18);
            Sit(indoors, who);
        }

        /// <summary>La locanda di un luogo: nelle città ha i colori della gente di lì.</summary>
        private static string InnOf(Region r) => r != null && r.Id != WorldTrip.Home && WorldTrip.IsCity(r) ? CityMap.RoomOf(r.Id, CityMap.Inn(r.Id).Id) : "locanda";

        /// <summary>Seduti insieme, al massimo in tre: al tavolo o attorno al fuoco.</summary>
        private void Sit(bool indoors, IReadOnlyList<string> who)
        {
            ClearFigures();
            var fire = RoadFight.CampAt;
            var seats = indoors ? new[] { new Spot(0.35f, -0.5f), new Spot(2.85f, -0.5f), new Spot(4.3f, 0.3f) }
                : new[] { new Spot(fire.X - 1.75f, fire.D + 0.35f), new Spot(fire.X + 1.75f, fire.D + 0.35f), new Spot(fire.X + 3, fire.D + 0.9f) };
            for (var i = 0; i < who.Count && i < seats.Length; i++)
            {
                var f = Add(who[i], who[i], seats[i]).Figure;
                f.Left = i > 0;
                if (i < 2 && SpriteLibrary.Has(Portraits.Sprite(who[i]), "sit")) f.Play("sit");
            }
            if (indoors) LookAtTalk(new Spot(1.6f, -0.6f), new Vector3(-0.4f, 3.9f, 9.2f), true);
            else Look(Shot.Scene, fire.X, fire.D, 0, true);
        }

        /// <summary>Votano: al tavolo di una locanda, o attorno a un fuoco.</summary>
        private IEnumerator WorldVote()
        {
            yield return Curtain(true);
            Gather(Clock.Dark(State.Hour) > 0.5f);
            yield return Curtain(false);
            if (State.line == 0) yield return new WaitForSeconds(0.9f);
            yield return Talk(() => Trip.Morning());
            _rig.Evening = false;
            yield return Curtain(true);
            State.GoTo(Trip.Depart());
        }

        /// <summary>Un viaggio del racconto: la strada è decisa.</summary>
        private IEnumerator StoryWalk() => OnTheRoad(Trip.Leg?.Text);

        private IEnumerator WorldWalk() => OnTheRoad(Trip.W.limping && Plea.Spared(State, Ambush.Lost) ? "Li hai trascinati fuori per i fili. Vanno piano, fino al primo posto con una porta."
            : Trip.W.limping ? "Hai ricucito Fosco sul ciglio della strada. Vanno piano, fino al primo posto con una porta."
            : Villages.Ordered(State) is { } v ? $"Hanno un ordine: {v.name}. Fosco cammina davanti, e non chiede a nessuno se è d’accordo."
            : Crowns.Is(State.world.order) ? $"Hanno un ordine: {Crowns.Name(State.world.order)}. Fosco cammina davanti, e ogni tanto si volta a vedere se c’è un esercito." : null);

        /// <summary>Dopo quanto compare l'avviso che si possono guardare da vicino, e quanto resta. Torna a ogni viaggio finché non lo si fa una volta.</summary>
        private const float TipAfter = 2, TipFor = 25;

        private IEnumerator OnTheRoad(string voice)
        {
            yield return Curtain(true);
            OpenMap();
            _view.WorldButtons();
            _view.WorldVoice(voice);
            string next = null;
            bool night = false, waiting = false;
            yield return Curtain(false);
            var walked = 0f;
            while (next == null)
            {
                yield return null;
                RoadChatter();
                walked += Real;
                _view.Tip(!Trip.W.looked && walked is > TipAfter and < TipAfter + TipFor);
                if (Clock.Dark(State.Hour) >= 1 != night)
                {
                    night = !night;
                    if (!waiting) _view.WorldVoice(night ? "È notte. Continuano a camminare." : voice);
                }
                if (Trip.Waiting && !waiting)
                {
                    waiting = true;
                    _view.WorldVoice(Trip.Leg.Waiting ?? voice, hint: HowToSee);
                }
                next = Trip.Walk(Step(0.1f)) ?? LetterCalls();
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
            yield return LeaveMap(next);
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
