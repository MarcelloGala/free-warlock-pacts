using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Qualcuno che sta o cammina in paese.</summary>
    [Serializable]
    public sealed class Walker
    {
        public string id;
        public float x, d;
        /// <summary>È dentro una casa: quale, lo dice <see cref="room"/>.</summary>
        public bool inside;
        /// <summary>L'interno in cui si trova (un <see cref="TownRoom"/>); vuoto = all'aperto.</summary>
        public string room = "";
        /// <summary>Guarda a sinistra.</summary>
        public bool left;
        public bool sitting;
        /// <summary>L'ora in cui decide cosa fare dopo.</summary>
        public float rest;
        /// <summary>Verso cosa sta andando: una scena, "casa:", "visita:" o "sala:" più il nome.</summary>
        public string goal = "";
        /// <summary>I punti ancora da toccare: x, d, x, d...</summary>
        public List<float> path = new List<float>();

        public Spot At => new Spot(x, d);
        public bool Walking => path.Count > 1;

        internal void Go(List<Spot> to)
        {
            path.Clear();
            foreach (var p in to)
            {
                path.Add(p.X);
                path.Add(p.D);
            }
        }
    }

    /// <summary>A che punto è una scena della giornata.</summary>
    public enum SceneStatus
    {
        Waiting,
        /// <summary>Sta succedendo: il filo vibra.</summary>
        Active,
        Seen,
        /// <summary>È successa e non l'hai vista: la raccontano la sera.</summary>
        Missed,
        /// <summary>Non è mai successa: il tutorial è stato saltato.</summary>
        Never
    }

    /// <summary>La giornata in paese, da salvare in qualunque momento.</summary>
    [Serializable]
    public sealed class TownState
    {
        public float hour = TownDay.Start;
        /// <summary>Il discorso a cui partecipa il giocatore: "scena:", "visita:" o "sala:" (dentro una casa) più il nome. Vuoto = nessuno.</summary>
        public string talk = "";
        /// <summary>La scena che va avanti da sola dopo che il giocatore ha smesso di partecipare.</summary>
        public string still = "";
        /// <summary>Quello che Fosco sta guardando per conto suo ("visita:" o "sala:" più il nome), e da che ora.</summary>
        public string visit = "";
        public float visitAt;
        /// <summary>Quello che ha già visto oggi.</summary>
        public List<string> visited = new List<string>();
        /// <summary>Quante ne aveva viste quando è entrato nella casa in cui è.</summary>
        public int entered;
        /// <summary>Non è più il primo giorno: succedono le cose di <see cref="TownStories.Later"/>.</summary>
        public bool later;
        /// <summary><see cref="SceneStatus"/> delle scene dei giorni dopo.</summary>
        public List<int> laterScenes = new List<int>();
        /// <summary><see cref="SceneStatus"/> di ogni scena, nell'ordine di <see cref="TownStories.Scenes"/>.</summary>
        public List<int> scenes = new List<int>();
        public List<Walker> people = new List<Walker>();

        public SceneStatus Status(string id)
        {
            for (var i = 0; i < scenes.Count; i++)
                if (TownStories.Scenes[i].Id == id) return (SceneStatus)scenes[i];
            return SceneStatus.Waiting;
        }

        public bool Happened(string id) => Status(id) == SceneStatus.Seen || Status(id) == SceneStatus.Missed;
        public Walker Find(string id) => people.Find(p => p.id == id);
    }

    /// <summary>Una conversazione che va avanti da sola in paese.</summary>
    public sealed class TownChat
    {
        /// <summary>Come <see cref="TownState.talk"/>, se il giocatore ci entra.</summary>
        public string Talk;
        /// <summary>Il luogo, o la cosa nella stanza.</summary>
        public string Where;
        public IReadOnlyList<Line> Lines;
        /// <summary>A che battuta sono: -1 se non hanno ancora cominciato, oltre l'ultima se hanno finito.</summary>
        public int At;
        public Line Now => At >= 0 && At < Lines.Count ? Lines[At] : null;
    }

    /// <summary>
    /// Una giornata a Gormash: chi va dove, le scene che succedono anche se non le guardi, e la sera in locanda. L'ora è quella di tutta la partita
    /// (<see cref="Clock"/>): chi arriva tardi trova le scene già passate. Nessuno aspetta il giocatore, e nessuno si fa guidare: lui guarda, e se vuole partecipa.
    /// Decide tutto qui; la scena 3D mostra soltanto dove stanno le persone.
    /// </summary>
    public sealed class TownDay
    {
        public const float Start = 8.4f, End = 18.4f;
        /// <summary>Dopo il primo giorno si può restare in giro anche la sera, finché la locanda chiude.</summary>
        public const float LateEnd = 22.5f;
        public const float EveningHour = 20.2f, MorningHour = 9.2f;
        /// <summary>Quando si va a vedere chi lavora, e quando tornano dai lavori grossi.</summary>
        public const float WorkHour = 11.5f, HomeHour = 17.2f;
        /// <summary>A che ora tornano dal bosco, e dai pascoli.</summary>
        public const float MillHour = 17.8f, ChiefHour = 16.8f;
        /// <summary>Il respiro prima della prima battuta e dopo l'ultima, in secondi.</summary>
        private const float Breath = 1.5f;
        /// <summary>Quante cose guarda Fosco ogni volta che entra in una casa.</summary>
        private const int PerHouse = 3;

        /// <summary>Tutti quelli che si vedono in paese: dove stanno di solito, e chi sta sempre in casa.</summary>
        private static readonly (string id, float x, float d, string room)[] Homes =
        {
            ("fosco", -4.4f, 1.6f, ""), ("ottavia", -5.8f, 1.5f, ""), ("nello", 13.4f, 0.9f, ""), ("oste", -3.4f, -2.8f, "locanda"), ("mercante", -3.45f, 1.6f, "locanda"),
            ("viandante", 4.65f, 1.95f, "locanda"), ("fabbro", -12.1f, -0.2f, ""), ("erborista", -12.7f, -7.6f, ""), ("capo", 1.5f, -6.9f, ""), ("mugnaio", 6.2f, -0.75f, ""),
            ("guardia", 5, -7.1f, ""), ("musica", -1.2f, 2.2f, ""), ("cacciatore", 2.4f, 7.4f, ""), ("p1", 3, 2.6f, ""), ("p2", -9.2f, 1.4f, ""), ("p3", 6, 1.4f, ""),
            ("ortolana", -0.3f, -1.2f, "ortolana")
        };

        private static readonly string[] Actors = { "fosco", "ottavia", "nello" };
        private static readonly string[] Wanderers = { "musica", "cacciatore", "p1", "p2", "p3" };

        private static readonly Spot[] Corners =
        {
            new Spot(-1.2f, 2.6f), new Spot(2.8f, 2.4f), new Spot(-9.2f, 1.2f), new Spot(6, 1.2f), new Spot(-9.2f, -6.8f), new Spot(-3, -6.9f), new Spot(15.6f, 1.4f),
            new Spot(1, 6), new Spot(-13.6f, 1.2f), new Spot(8, 1.8f), new Spot(4.4f, 0.2f), new Spot(-6.6f, 2.2f)
        };

        public TownState S { get; }
        private readonly SavedDice _dice;
        private TownScene[] Scenes => S.later ? TownStories.Later : TownStories.Scenes;
        private List<int> Marks => S.later ? S.laterScenes : S.scenes;

        public Walker Fosco => S.Find("fosco");

        public TownDay(TownState state, SavedDice dice)
        {
            S = state;
            _dice = dice;
            if (S.people.Count == 0) Begin();
            else Repair();
        }

        /// <summary>Le partite salvate quando l'unico interno era la locanda: mancano le stanze, e chi ci abita adesso.</summary>
        private void Repair()
        {
            foreach (var p in S.people)
                if (p.inside && string.IsNullOrEmpty(p.room)) p.room = "locanda";
            foreach (var h in Homes)
            {
                if (S.Find(h.id) != null) continue;
                S.people.Add(new Walker { id = h.id });
                Home(h.id);
            }
            // Prima nelle case si parlava sulla porta: quel discorso non c'è più.
            if (S.talk.StartsWith("visita:") && !TownStories.Visits.ContainsKey(TalkId)) S.talk = "";
        }

        // ---------------------------------------------------------------- la giornata comincia

        private void Begin()
        {
            S.hour = Start;
            S.scenes.Clear();
            foreach (var _ in TownStories.Scenes) S.scenes.Add((int)SceneStatus.Waiting);
            foreach (var h in Homes)
            {
                S.people.Add(new Walker { id = h.id });
                Home(h.id);
            }
            Fosco.rest = Start + 0.15f;
            S.Find("ottavia").rest = Start + 0.27f;
        }

        private void Home(string id)
        {
            var h = Homes.First(o => o.id == id);
            // Chi abita dove è entrato qualcuno del gruppo sta dentro con lui; gli altri stanno al loro posto.
            var room = TownRooms.Of(id);
            var p = room != null && Guests(room.Id) ? Put(id, room.HostAt.X, room.HostAt.D, room.Id, true) : Put(id, h.x, h.d, h.room, h.room.Length > 0);
            p.left = id == "guardia" || id == "viandante" || room != null && p.room == room.Id;
            p.sitting = id == "mercante" || id == "viandante";
        }

        /// <summary>In questa casa c'è qualcuno del gruppo.</summary>
        private bool Guests(string room) => S.people.Any(p => p.room == room && Actors.Contains(p.id));

        /// <param name="still">Sta seduto, o dietro al suo banco: proprio lì. Gli altri si mettono dove non finiscono dentro niente e nessuno.</param>
        private Walker Put(string id, float x, float d, string room = "", bool still = false)
        {
            var p = S.Find(id);
            var at = new Spot(x, d);
            if (!still) at = (room.Length > 0 ? TownRooms.Find(room).Map : TownMap.Town).Stand(at, Others(p, room));
            p.x = at.X;
            p.d = at.D;
            p.inside = room.Length > 0;
            p.room = room;
            p.sitting = false;
            p.path.Clear();
            return p;
        }

        /// <summary>Dove stanno gli altri che sono qui, o dove stanno andando.</summary>
        private IEnumerable<Spot> Others(Walker me, string room) =>
            S.people.Where(o => o != me && o.room == room).Select(o => o.Walking ? new Spot(o.path[o.path.Count - 2], o.path[o.path.Count - 1]) : o.At);

        /// <param name="inside">In locanda.</param>
        private void Put(string id, float x, float d, bool inside, bool left, bool sitting = false)
        {
            var p = Put(id, x, d, inside ? "locanda" : "", sitting);
            p.left = left;
            p.sitting = sitting;
        }

        /// <summary>Fosco e Ottavia entrano dalla porta sud, camminando.</summary>
        public void ComeIn()
        {
            Put("fosco", 0.3f, 8.3f).Go(new List<Spot> { new Spot(0.2f, 5.4f) });
            Put("ottavia", 1.9f, 8.1f).Go(new List<Spot> { new Spot(1.9f, 5.3f) });
        }

        /// <summary>Solo per l'arrivo: muove i due che entrano, senza che passi il tempo.</summary>
        public void TickArrival(float dt)
        {
            Walk(Fosco, dt * 2.5f);
            Walk(S.Find("ottavia"), dt * 2.5f);
        }

        // ---------------------------------------------------------------- il tempo passa

        public string TimeText => Clock.Text(S.hour);

        public float Progress => Math.Max(0, Math.Min(1, (S.hour - Start) / (Close - Start)));
        private float Close => S.later ? LateEnd : End;
        public bool Over => S.hour >= Close;

        /// <summary>Fa passare il tempo e muove tutti, anche mentre il giocatore partecipa a un discorso.</summary>
        /// <param name="clock">Falso se l'ora la fa già passare qualcun altro: qui si muovono soltanto.</param>
        public void Tick(float dt, bool clock = true)
        {
            if (dt <= 0) return;
            if (clock) S.hour += dt / Timing.TownHour;
            UpdateScenes();
            var step = dt * 2.5f;
            foreach (var p in S.people)
            {
                if (Engaged(p.id)) continue;
                if (_held.Contains(p.id))
                {
                    if (!Wanted(p, 0.5f)) continue;
                    _held.Clear();
                }
                if (Actors.Contains(p.id)) Think(p);
                else if (Wanderers.Contains(p.id)) Wander(p);
                else Reside(p);
                Walk(p, step);
            }
        }

        // Chi si è fermato a fare due chiacchiere: poi riprende la sua strada. Non si salva.
        private readonly HashSet<string> _held = new HashSet<string>();
        /// <summary>Quanto dura al massimo un discorso qualunque, in ore del paese.</summary>
        private const float ChatHours = 1.4f;

        public bool Held(string id) => _held.Contains(id);

        /// <summary>Ha il tempo di fermarsi a parlare: non ha una scena tra poco, e Fosco non sta andando a vedere qualcosa.</summary>
        public bool CanStay(string id)
        {
            var p = S.Find(id);
            return !Engaged(id) && !Wanted(p, ChatHours) && !(Actors.Contains(id) && p.Walking) && !(id == "fosco" && (S.visit.Length > 0 || p.goal.IndexOf(':') >= 0 && !p.goal.StartsWith(Round)));
        }

        /// <summary>Si fermano a parlare, uno di fronte all'altro.</summary>
        public void Hold(IReadOnlyList<string> ids)
        {
            foreach (var id in ids)
            {
                _held.Add(id);
                var p = S.Find(id);
                var other = ids.FirstOrDefault(o => o != id);
                if (other != null && !p.sitting) p.left = S.Find(other).x < p.x;
            }
        }

        public void Release(IEnumerable<string> ids) => _held.ExceptWith(ids);

        /// <summary>Una scena ha bisogno di lui, adesso o entro queste ore.</summary>
        private bool Wanted(Walker p, float within) =>
            Enumerable.Range(0, Marks.Count).Any(i => (Scenes[i].Cast.Contains(p.id) || Scenes[i].With == p.id) && (Going(i) || Marks[i] == (int)SceneStatus.Waiting && Scenes[i].From - S.hour < within));

        /// <summary>Sta parlando con il giocatore in ascolto: resta dov'è.</summary>
        private bool Engaged(string id)
        {
            if (S.talk.Length == 0) return false;
            var s = Watching;
            return s != null ? s.Cast.Contains(id) || s.With == id : id == "fosco";
        }

        private void UpdateScenes()
        {
            for (var i = 0; i < Marks.Count; i++)
            {
                var s = Scenes[i];
                var now = (SceneStatus)Marks[i];
                if (now <= SceneStatus.Active && S.hour >= s.To) Marks[i] = (int)SceneStatus.Missed;
                else if (now == SceneStatus.Waiting && S.hour >= s.From) Marks[i] = (int)SceneStatus.Active;
            }
        }

        /// <summary>Questa scena sta andando avanti adesso, che il giocatore l'abbia già guardata un po' o no.</summary>
        private bool Going(int i) => Marks[i] == (int)SceneStatus.Active || Marks[i] == (int)SceneStatus.Seen && Scenes[i].Id == S.still && S.hour < Scenes[i].To;

        /// <summary>Un compagno va dove lo aspetta la prossima scena, altrimenti gironzola.</summary>
        private void Think(Walker p)
        {
            for (var i = 0; i < Marks.Count; i++)
            {
                var s = Scenes[i];
                var going = Going(i);
                if (!s.Cast.Contains(p.id) || !going && !(Marks[i] == (int)SceneStatus.Waiting && s.From - S.hour < 0.5f)) continue;
                if (p.inside)
                {
                    // In locanda la scena è dentro. Se è in un'altra casa finisce quello che guarda, finché ha tempo.
                    if (p.room == s.Place) return;
                    if (p.id == "fosco" && S.visit.Length > 0 && !going && S.hour < VisitEnd) return;
                    GoOut(p);
                }
                if (p.id == "fosco") S.visit = "";
                var door = TownMap.Find(s.Place).Door;
                var seat = Array.IndexOf(s.Cast, p.id);
                if (p.At.To(door) > 1.6f)
                {
                    if (p.goal == s.Id) return;
                    p.goal = s.Id;
                    Go(p, new Spot(door.X - 0.8f + seat * 1.6f, door.D + 0.3f));
                }
                else if (s.Place == "locanda" && p.id == "fosco" && going) ToTheCounter();
                else if (!p.Walking) p.left = seat > 0;
                return;
            }
            if (OnRound(p)) return;
            if (p.id == "fosco" && Browse(p)) return;
            if (p.goal.IndexOf(':') < 0) p.goal = "";
            if (p.Walking || S.hour <= p.rest) return;
            p.rest = S.hour + 0.25f + (float)_dice.NextDouble() * 0.4f;
            Go(p, Corners[_dice.Range(0, Corners.Length)]);
        }

        // ---------------------------------------------------------------- il giro della giornata

        /// <summary>Per chi gira il mondo: in quale edificio va uno a quest'ora (vedi <see cref="Routine"/>); vuoto se fa come gli pare. Null = nessuno ha un giro.</summary>
        public Func<string, string> Rounds;
        private const string Round = "giro:";

        /// <summary>Va dove lo porta il suo giro, ed entra se è una casa. Falso se non ne ha uno.</summary>
        private bool OnRound(Walker p)
        {
            var place = Rounds?.Invoke(p.id);
            if (string.IsNullOrEmpty(place)) return false;
            if (p.inside)
            {
                if (p.room == place)
                {
                    if (p.id == "fosco") Browse(p);
                    else LookAround(p);
                    return true;
                }
                GoOut(p);
            }
            var door = TownMap.Find(place).Door;
            if (p.goal != Round + place)
            {
                p.goal = Round + place;
                Go(p, new Spot(door.X, door.D + 0.3f));
            }
            else if (!p.Walking && TownRooms.Find(place) != null) GoIn(p, place);
            return true;
        }

        private void GoIn(Walker p, string place)
        {
            if (p.id == "fosco") Enter(place);
            else
            {
                var room = TownRooms.Find(place);
                Put(p.id, room.Enter.X, room.Enter.D, place);
                Home(room.Host);
            }
            p.goal = "";
        }

        /// <summary>Un compagno in una casa: ogni tanto va a vedere qualcos'altro. Senza dadi, che sono della storia.</summary>
        private void LookAround(Walker p)
        {
            if (p.Walking || S.hour <= p.rest) return;
            p.rest = S.hour + 0.35f;
            var spots = TownRooms.Find(p.room).Spots.Where(x => x.Id != TownRooms.Exit && x.Door.To(p.At) > 1).ToList();
            var at = spots[((int)(S.hour * 10) + p.id.Length) % spots.Count];
            Go(p, TownRooms.Find(p.room).Map.Stand(at.Door, Others(p, p.room)));
        }

        private void GoOut(Walker p)
        {
            var door = TownMap.Find(p.room).Door;
            if (p.id == "fosco")
            {
                S.visit = "";
                Leave();
            }
            else
            {
                var host = TownRooms.Find(p.room).Host;
                Put(p.id, door.X, door.D + 0.4f);
                Home(host);
            }
            p.goal = "";
        }

        /// <summary>Lo mette dov'è adesso nel suo giro: in una casa, o in un punto del paese.</summary>
        public void Join(string id, Spot at, string place)
        {
            var p = S.Find(id);
            if (p.inside && p.room != place) GoOut(p);
            if (p.inside) return;
            if (TownRooms.Find(place) != null) GoIn(p, place);
            else
            {
                Put(id, at.X, at.D);
                p.goal = "";
            }
        }

        private void Wander(Walker p)
        {
            if (p.Walking || S.hour <= p.rest) return;
            p.rest = S.hour + 0.3f + (float)_dice.NextDouble() * 0.85f;
            var c = Corners[_dice.Range(0, Corners.Length)];
            Go(p, new Spot(c.X + ((float)_dice.NextDouble() - 0.5f) * 1.4f, c.D + ((float)_dice.NextDouble() - 0.5f) * 1.4f));
        }

        /// <summary>Chi abita qui sta al suo posto, e se una scena lo vuole altrove ci va.</summary>
        private void Reside(Walker p)
        {
            var room = TownRooms.Of(p.id);
            if (room != null && Fosco.room == room.Id) return;
            var i = Marks.Count - 1;
            while (i >= 0 && !(Going(i) && Scenes[i].With == p.id && Scenes[i].Place != "locanda")) i--;
            if (i < 0 && room != null && Guests(room.Id))
            {
                p.goal = "";
                if (p.room != room.Id) Home(p.id);
                return;
            }
            var goal = i < 0 ? "" : Scenes[i].Id;
            if (p.goal == goal)
            {
                if (i >= 0 && !p.Walking) p.left = true;
                return;
            }
            p.goal = goal;
            var h = Homes.First(o => o.id == p.id);
            if (i < 0)
            {
                if (h.room.Length > 0) Home(p.id);
                else Go(p, new Spot(h.x, h.d));
                return;
            }
            var door = TownMap.Find(Scenes[i].Place).Door;
            var to = new Spot(door.X + 0.9f, door.D - 0.1f);
            if (p.inside) Put(p.id, to.X, to.D);
            else Go(p, to);
        }

        // ---------------------------------------------------------------- Fosco per conto suo

        /// <summary>Fosco gira per il paese: entra nelle case, parla con chi ci abita, guarda le cose. Falso se adesso non ha niente da vedere.</summary>
        private bool Browse(Walker p)
        {
            if (S.visit.Length > 0)
            {
                if (S.hour >= VisitEnd) Seen();
                return true;
            }
            if (p.Walking) return p.goal.IndexOf(':') >= 0;
            var goal = p.goal;
            var name = goal.Substring(goal.IndexOf(':') + 1);
            p.goal = "";
            if (goal.StartsWith("casa:") && !Wanted(name))
            {
                Enter(name);
                p.rest = S.hour + 0.05f;
                return true;
            }
            if (goal.StartsWith("visita:") && !Wanted(name) || goal.StartsWith("sala:") && p.inside)
            {
                S.visit = goal;
                S.visitAt = S.hour;
                Pose(goal);
                return true;
            }
            if (S.hour <= p.rest) return true;
            if (p.inside)
            {
                var spots = Room.Spots.Where(x => x.Id != TownRooms.Exit).ToList();
                var next = spots.FirstOrDefault(x => !S.visited.Contains("sala:" + x.Id));
                if (next == null || Wanted(p.room) || S.visited.Count > 0 && S.visited.Count - S.entered >= PerHouse)
                {
                    // Chi ha un giro esce quando è ora, non quando ha finito di guardare.
                    if (Rounds != null)
                    {
                        p.rest = S.hour + 0.3f;
                        return true;
                    }
                    Leave();
                    p.rest = S.hour + 0.2f;
                    return true;
                }
                p.goal = "sala:" + next.Id;
                Go(p, next.Door);
                return true;
            }
            var all = TownStories.Visits.Keys.Where(id => !S.visited.Contains("visita:" + id)).Select(id => "visita:" + id)
                .Concat(TownRooms.All.Where(r => r.Spots.Any(x => x.Id != TownRooms.Exit && !S.visited.Contains("sala:" + x.Id))).Select(r => "casa:" + r.Id))
                .Where(id => !Wanted(id.Substring(id.IndexOf(':') + 1))).ToList();
            // Ogni tanto cammina e basta.
            if (all.Count == 0 || _dice.NextDouble() < 0.15) return false;
            p.goal = all[_dice.Range(0, all.Count)];
            Go(p, TownMap.Find(p.goal.Substring(p.goal.IndexOf(':') + 1)).Door);
            return true;
        }

        /// <summary>Lì sta per succedere qualcosa, o ha bisogno di chi ci abita: Fosco non si mette in mezzo.</summary>
        private bool Wanted(string place)
        {
            var host = TownRooms.Find(place)?.Host;
            return Enumerable.Range(0, Marks.Count).Any(i => (Going(i) || Marks[i] == (int)SceneStatus.Waiting && Scenes[i].From - S.hour is > 0 and < 1.1f) && (Scenes[i].Place == place || host != null && Scenes[i].With == host));
        }

        private static IReadOnlyList<Line> LinesOf(string visit)
        {
            var id = visit.Substring(visit.IndexOf(':') + 1);
            return visit.StartsWith("sala:") ? TownStories.Rooms[id] : TownStories.Visits[id];
        }

        private float VisitEnd => S.visitAt + (LinesOf(S.visit).Sum(l => Timing.Reading(l.Text)) + 2 * Breath) / Timing.TownHour;

        private void Seen()
        {
            S.visited.Add(S.visit);
            S.visit = "";
            Fosco.rest = S.hour + 0.08f;
        }

        private void Go(Walker p, Spot to)
        {
            var map = MapOf(p);
            to = map.Stand(to, Others(p, p.room));
            var path = map.Path(p.At, to);
            // Le strade vanno di casella in casella: l'ultimo passo arriva proprio lì.
            if (path.Count > 0 && map.Straight(path[path.Count - 1], to)) path.Add(to);
            p.Go(path);
        }

        private static TownMap MapOf(Walker p) => p.inside ? TownRooms.Find(p.room).Map : TownMap.Town;

        private static void Walk(Walker p, float left)
        {
            while (left > 0 && p.Walking)
            {
                var to = new Spot(p.path[0], p.path[1]);
                var l = p.At.To(to);
                if (Math.Abs(to.X - p.x) > 0.08f) p.left = to.X < p.x;
                var at = l <= left ? to : p.At.Toward(to, left / l);
                p.x = at.X;
                p.d = at.D;
                if (l <= left) p.path.RemoveRange(0, 2);
                left -= l;
            }
        }

        private static float Distance(Walker p, string place) =>
            p.inside ? place == p.room ? 0 : 99 : p.At.To(TownMap.Find(place).Door);

        /// <summary>La casa in cui si trova Fosco; null all'aperto.</summary>
        public TownRoom Room => Fosco.inside ? TownRooms.Find(Fosco.room) : null;

        /// <summary>Fosco entra in una casa, e chi ci abita lo aspetta dentro.</summary>
        public void Enter(string place)
        {
            var room = TownRooms.Find(place);
            S.entered = S.visited.Count;
            Put("fosco", room.Enter.X, room.Enter.D, room.Id);
            Home(room.Host);
        }

        public void Leave()
        {
            var room = Room;
            var door = TownMap.Find(room.Id).Door;
            Put("fosco", door.X, door.D + 0.4f);
            Home(room.Host);
        }

        /// <summary>Dove si trova qualcuno, a parole.</summary>
        public string Where(string id)
        {
            // In paese Nello si chiama ancora come quando era solo un ragazzo che prega.
            if (id == Cast.Nello) id = "nello";
            var p = S.Find(id);
            if (p.inside) return TownRooms.Find(p.room).Where;
            for (var i = 0; i < Marks.Count; i++)
                if (Going(i) && Scenes[i].Cast.Contains(id)) return TownMap.Find(Scenes[i].Place).Name;
            if (p.Walking) return "in giro";
            var near = TownMap.Places.FirstOrDefault(l => Distance(p, l.Id) < 2.6f);
            return near != null ? near.Name : "in piazza";
        }

        // ---------------------------------------------------------------- scene e visite

        public TownScene ActiveAt(string place)
        {
            for (var i = 0; i < Marks.Count; i++)
                if (Going(i) && Scenes[i].Place == place) return Scenes[i];
            return null;
        }

        /// <summary>Tutto quello che si sta dicendo adesso, tranne il discorso a cui partecipa il giocatore.</summary>
        public List<TownChat> Chats()
        {
            var all = new List<TownChat>();
            for (var i = 0; i < Marks.Count; i++)
                if (Going(i)) all.Add(Chat("scena:" + Scenes[i].Id, Scenes[i].Place, Scenes[i].Lines, Scenes[i].From, Scenes[i].To));
            if (S.visit.Length > 0) all.Add(Chat(S.visit, S.visit.Substring(S.visit.IndexOf(':') + 1), LinesOf(S.visit), S.visitAt, VisitEnd));
            all.RemoveAll(c => c.Talk == S.talk);
            return all;
        }

        /// <summary>A che battuta sono lo dice l'ora: se il tempo non basta, parlano un po' più in fretta.</summary>
        private TownChat Chat(string talk, string where, IReadOnlyList<Line> lines, float from, float to)
        {
            var left = (S.hour - from) * Timing.TownHour - Breath;
            var at = -1;
            if (left >= 0)
            {
                var pace = Math.Min(1, ((to - from) * Timing.TownHour - 2 * Breath) / lines.Sum(l => Timing.Reading(l.Text)));
                for (at = 0; at < lines.Count && (left -= Timing.Reading(lines[at].Text) * pace) >= 0;) at++;
            }
            return new TownChat { Talk = talk, Where = where, Lines = lines, At = at };
        }

        /// <summary>Il giocatore partecipa a una conversazione, dalla battuta a cui è arrivata.</summary>
        public void Join(TownChat c)
        {
            if (c.Talk.StartsWith("scena:")) Watch(Scenes.First(s => "scena:" + s.Id == c.Talk));
            else
            {
                S.talk = c.Talk;
                Pose(c.Talk);
            }
        }

        /// <summary>La scena non è più persa, e chi parla si mette in posa.</summary>
        public void Watch(TownScene s)
        {
            Marks[Array.IndexOf(Scenes, s)] = (int)SceneStatus.Seen;
            S.talk = "scena:" + s.Id;
            S.still = "";
            if (s.Place == "locanda")
            {
                ToTheCounter();
                return;
            }
            var door = TownMap.Find(s.Place).Door;
            for (var i = 0; i < s.Cast.Length; i++) Put(s.Cast[i], door.X - 0.9f + i * 1.8f, door.D + 0.1f, false, i > 0);
            if (s.With != null) Put(s.With, door.X + 0.9f, door.D - 0.1f, false, true);
        }

        private void ToTheCounter()
        {
            Put("fosco", -4.7f, -1.1f, true, false);
            S.Find("oste").left = true;
        }

        /// <summary>Fosco davanti a quello che sta guardando.</summary>
        private void Pose(string visit)
        {
            var id = visit.Substring(visit.IndexOf(':') + 1);
            if (visit.StartsWith("sala:"))
            {
                var room = Room;
                var at = room.Find(id);
                Put("fosco", at.Door.X, at.Door.D, room.Id).left = at.Sign.X < at.Door.X;
                var host = S.Find(room.Host);
                if (id == room.HostSpot) host.left = at.Door.X < host.x;
                return;
            }
            var door = TownMap.Find(id).Door;
            Put("fosco", door.X - 0.9f, door.D + 0.1f, false, false);
        }

        private string TalkId => S.talk.Substring(S.talk.IndexOf(':') + 1);
        public TownScene Watching => S.talk.StartsWith("scena:") ? Scenes.First(s => s.Id == TalkId) : null;
        /// <summary>Il luogo del discorso in corso; null se è dentro una casa, o se nessuno parla.</summary>
        public TownPlace TalkPlace => S.talk.Length == 0 || S.talk.StartsWith("sala:") || Watching?.Place == "locanda" ? null : TownMap.Find(Watching?.Place ?? TalkId);
        /// <summary>La cosa nella stanza con cui si parla; null all'aperto e per la scena della locanda.</summary>
        public RoomSpot TalkInside => S.talk.StartsWith("sala:") ? Room.Find(TalkId) : null;

        public IReadOnlyList<Line> TalkLines() => Watching?.Lines ?? LinesOf(S.talk);

        /// <summary>Chi non c'entra e starebbe davanti all'inquadratura.</summary>
        public bool InTheWay(Walker p)
        {
            if (TalkPlace == null || p.inside || !Actors.Contains(p.id) && !Wanderers.Contains(p.id)) return false;
            var s = Watching;
            if (s != null && s.Cast.Contains(p.id) || p.id == "fosco" && s == null) return false;
            if ((p.id == "ottavia" || p.id == "nello") && S.talk.StartsWith(Homecoming)) return false;
            var door = TalkPlace.Door;
            return Math.Abs(p.x - door.X) <= 3 && p.d >= door.D - 0.6f && p.d <= door.D + 11;
        }

        /// <summary>Il discorso è finito e tutti tornano ai fatti loro; oppure il giocatore ha smesso di partecipare (<paramref name="early"/>), e loro vanno avanti.</summary>
        public void EndTalk(bool early = false)
        {
            var s = Watching;
            S.talk = "";
            if (early)
            {
                if (s != null) S.still = s.Id;
                return;
            }
            if (s != null)
                foreach (var c in s.Cast) S.Find(c).rest = S.hour + 0.2f;
            else if (S.visit.Length > 0) Seen();
        }

        /// <summary>Nessuno sta più andando da nessuna parte: si prepara un'altra scena.</summary>
        private void Settle()
        {
            S.visit = S.still = S.talk = "";
            foreach (var p in S.people) p.goal = "";
        }

        // ---------------------------------------------------------------- la sera e la mattina dopo

        /// <summary>Tutti in locanda, al tavolo davanti al camino.</summary>
        public void Evening()
        {
            for (var i = 0; i < S.scenes.Count; i++)
                if (S.scenes[i] <= (int)SceneStatus.Active)
                    S.scenes[i] = (int)SceneStatus.Missed;
            Settle();
            S.hour = EveningHour;
            AtTheTable();
            foreach (var r in TownRooms.All) Home(r.Host);
            Put("musica", -0.9f, -2.6f, true, false);
            Put("p1", -1.4f, 1.25f, true, true, true);
            S.Find("oste").left = false;
            foreach (var id in new[] { "cacciatore", "p2", "p3", "nello" }) S.Find(id).path.Clear();
        }

        /// <summary>
        /// Un altro giorno in paese, dall'ora che è: ognuno torna al suo posto. Le scene del primo giorno non si ripetono; di quelle dei giorni dopo
        /// si perdono quelle di prima che arrivassero, e le già viste tornano solo quando sono finite.
        /// </summary>
        public void Again()
        {
            Settle();
            S.visited.Clear();
            foreach (var h in Homes)
            {
                Home(h.id);
                S.Find(h.id).rest = S.hour;
            }
            for (var i = 0; i < S.scenes.Count; i++)
                if (S.scenes[i] <= (int)SceneStatus.Active) S.scenes[i] = (int)SceneStatus.Missed;
            S.later = true;
            while (S.laterScenes.Count < TownStories.Later.Length) S.laterScenes.Add((int)SceneStatus.Waiting);
            var all = S.laterScenes.All(m => m == (int)SceneStatus.Seen);
            for (var i = 0; i < S.laterScenes.Count; i++)
                if (all || S.laterScenes[i] != (int)SceneStatus.Seen) S.laterScenes[i] = (int)(S.hour >= TownStories.Later[i].To ? SceneStatus.Missed : SceneStatus.Waiting);
        }

        /// <summary>Quante cose restano da sentire oggi, da quest'ora in poi.</summary>
        public int StillToHear => Marks.Count(m => m <= (int)SceneStatus.Active);

        /// <summary>
        /// Le scene del racconto vogliono la loro luce. L'ora giusta la prepara chi racconta con <see cref="Clock.NotBefore"/>; qui si rimette solo se è
        /// lontana, come in una partita salvata quando il tempo ripartiva da capo a ogni scena.
        /// </summary>
        private void Around(float hour)
        {
            if (Math.Abs(S.hour - hour) > 3) S.hour = hour;
        }

        public void Morning()
        {
            Around(MorningHour);
            Settle();
            AtTheTable();
            Home("musica");
            Home("p1");
        }

        /// <summary>Il tramonto in cui tornano dal bosco: il gruppo e il mugnaio davanti al mulino. Rende dove sta Dagna, se è con loro.</summary>
        public Spot AtTheMill(bool nello = true)
        {
            Around(MillHour);
            Settle();
            S.talk = Homecoming + "mulino";
            foreach (var h in Homes) Home(h.id);
            var door = TalkPlace.Door;
            Put("mugnaio", door.X + 1.1f, door.D - 0.1f, false, true);
            Put("fosco", door.X - 1.7f, door.D + 0.3f, false, false);
            Put("ottavia", door.X - 2.9f, door.D - 0.1f, false, false);
            if (nello) Put("nello", door.X - 3.8f, door.D + 0.5f, false, false);
            return Beside(door.X - 0.4f, door.D + 0.1f);
        }

        /// <summary>La colazione in cui arriva il pastore: Nello è già in sala. Rende dove sta il pastore.</summary>
        public Spot ShepherdMorning()
        {
            Morning();
            Put("nello", 4.3f, 0.3f, true, true);
            return TownRooms.Find("locanda").Map.Stand(new Spot(-1, -0.1f), S.people.Where(p => p.room == "locanda").Select(p => p.At));
        }

        /// <summary>Il pomeriggio in cui tornano dai pascoli: tutti davanti alla porta del capo. Rende dove stanno il pastore e chi portano legato.</summary>
        public (Spot shepherd, Spot bound) AtTheChief()
        {
            Around(ChiefHour);
            Settle();
            S.talk = Homecoming + "capo";
            foreach (var h in Homes) Home(h.id);
            var door = TalkPlace.Door;
            Put("capo", door.X + 0.5f, door.D - 0.1f, false, true);
            Put("fosco", door.X - 1.2f, door.D + 0.5f, false, false);
            Put("ottavia", door.X - 2.3f, door.D + 0.1f, false, false);
            Put("nello", door.X - 3.3f, door.D + 0.5f, false, false);
            Put("guardia", door.X + 5, door.D - 0.3f, false, true);
            var shepherd = Beside(door.X + 1.8f, door.D + 0.6f);
            return (shepherd, Beside(door.X + 3, door.D + 0.3f, shepherd));
        }

        /// <summary>La mattina davanti alla bacheca, tutti e tre.</summary>
        /// <param name="nello">Nello viaggia già con loro.</param>
        public void AtTheBoard(bool nello = true)
        {
            Around(MorningHour);
            Settle();
            S.talk = Homecoming + "bacheca";
            foreach (var h in Homes) Home(h.id);
            var door = TalkPlace.Door;
            Put("fosco", door.X - 0.7f, door.D + 0.2f, false, false);
            Put("ottavia", door.X + 0.8f, door.D + 0.1f, false, true);
            if (nello) Put("nello", door.X + 1.9f, door.D + 0.5f, false, true);
            MillerAway();
        }

        /// <summary>Il ritorno da un lavoro, davanti alla porta di chi l'ha chiesto. Rende dove stanno chi l'ha chiesto, se non è uno del paese, e chi hanno riportato.</summary>
        public (Spot giver, Spot found) BackAt(string place, string giver, bool nello = true)
        {
            Around(HomeHour);
            Settle();
            S.talk = Homecoming + place;
            foreach (var h in Homes) Home(h.id);
            var door = TalkPlace.Door;
            var at = new Spot(door.X + 0.9f, door.D + 0.1f);
            if (S.Find(giver) != null) Put(giver, at.X, at.D, false, true);
            Put("fosco", door.X - 0.9f, door.D + 0.4f, false, false);
            Put("ottavia", door.X - 2, door.D + 0.1f, false, false);
            // Davanti alla bacheca il pozzo lo coprirebbe.
            if (nello && place == "bacheca") Put("nello", door.X - 1.5f, door.D + 1.3f, false, false);
            else if (nello) Put("nello", door.X - 2.9f, door.D + 0.6f, false, false);
            if (place == "bacheca") MillerAway();
            if (S.Find(giver) == null) at = Beside(at.X, at.D);
            return (at, Beside(door.X + 2.4f, door.D + 0.6f, at));
        }

        /// <summary>Un posto libero in paese per chi non è di qui.</summary>
        private Spot Beside(float x, float d, params Spot[] more) =>
            TownMap.Town.Stand(new Spot(x, d), S.people.Where(p => p.room == "").Select(p => p.At).Concat(more));

        /// <summary>Il mulino è accanto alla bacheca: se sta sulla porta, il mugnaio finisce dietro a chi parla.</summary>
        private void MillerAway()
        {
            var mill = TownRooms.Of("mugnaio");
            Put("mugnaio", mill.HostAt.X, mill.HostAt.D, mill.Id, true);
        }

        /// <summary>Uno dei tre a lavorare in una casa del paese, con chi ci abita.</summary>
        public void AtWork(string room, string who)
        {
            Around(WorkHour);
            Settle();
            foreach (var h in Homes) Home(h.id);
            var r = TownRooms.Find(room);
            Put(who, r.Spots[0].Door.X, r.Spots[0].Door.D, room);
            var host = Put(r.Host, r.HostAt.X, r.HostAt.D, room, true);
            host.left = true;
            S.Find(who).left = false;
        }

        /// <summary>Tutti e tre dal capo, davanti al trono: la mattina che li chiama, o la sera in cui gli portano la reliquia.</summary>
        public void InChiefHouse(bool evening)
        {
            Around(evening ? HomeHour : MorningHour);
            Settle();
            foreach (var h in Homes) Home(h.id);
            Put("fosco", -0.7f, -0.6f, "capo").left = false;
            Put("ottavia", -1.9f, -0.2f, "capo").left = false;
            Put("nello", -2.8f, 0.4f, "capo").left = false;
            Put("capo", 1.3f, -0.9f, "capo").left = true;
            if (evening) Put("guardia", 2.9f, 0.1f, "capo").left = true;
        }

        /// <summary>La mattina dopo la conquista: in piazza, davanti al capo che dà il buongiorno.</summary>
        public void Greets()
        {
            Around(MorningHour);
            Settle();
            foreach (var h in Homes) Home(h.id);
            Put("capo", 1, 3.6f, false, true);
            Put("mugnaio", 2.3f, 4.1f, false, true);
            Put("ortolana", 3.4f, 4.7f, false, true);
            Put("guardia", 0, 0.4f, false, true);
            Put("cacciatore", 5.6f, 2.4f, false, true);
            Put("fosco", -0.8f, 4.3f, false, false);
            Put("ottavia", -1.9f, 3.9f, false, false);
            Put("nello", -2.4f, 5, false, false);
        }

        /// <summary>Il tavolo della locanda con tutti e tre, la mattina o la sera.</summary>
        public void AllAtTheTable(bool evening)
        {
            var hour = S.hour;
            Morning();
            if (evening)
            {
                S.hour = hour;
                Around(EveningHour);
            }
            Put("nello", 4.3f, 0.3f, true, true);
        }

        private const string Homecoming = "ritorno:";

        private void AtTheTable()
        {
            Put("fosco", 0.35f, -0.5f, true, false, true);
            Put("ottavia", 2.85f, -0.5f, true, true, true);
        }

        public List<Line> EveningLines()
        {
            const string f = Cast.Fosco, o = Cast.Ottavia;
            var lines = new List<Line> { new Line("", "La sera si ritrovano in locanda, al tavolo che nessuno vuole.") };
            var missed = TownStories.Scenes.Where(s => S.Status(s.Id) == SceneStatus.Missed).ToList();
            if (missed.Count == 0) lines.Add(new Line(o, "Giornata lunga. Non ho niente da raccontare che tu non sappia già."));
            foreach (var s in missed) lines.AddRange(s.Gossip);
            lines.Add(new Line(o, "Per domani ci sono due lavori. La ragazza scomparsa nel bosco, o la scorta al carro di pentole."));
            lines.Add(new Line(f, "Le pentole. Le pentole non si perdono nei boschi."));
            lines.Add(new Line(o, "Si vota a colazione. Dormici sopra."));
            lines.Add(new Line("", "Il fuoco si abbassa. Fosco sale a dormire."));
            return lines;
        }
    }
}
