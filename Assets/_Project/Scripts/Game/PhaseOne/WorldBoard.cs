using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;
using UnityEngine;

using Siege = FreeWarlockPacts.Core.PhaseOne.Siege;
using Joint = FreeWarlockPacts.Core.PhaseOne.Joint;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>
    /// Il gruppo della Fase 1 messo sulla mappa del mondo del gioco vecchio. Le regole sono quelle di <see cref="WorldTrip"/>: la simulazione qui
    /// serve solo a disegnare, non avanza mai (niente rivali, preghiere, assedi).
    /// </summary>
    public sealed class WorldBoard : IMapHost
    {
        public GameState S { get; }
        public Simulation Sim { get; }
        public WorldTrip Trip { get; }
        /// <summary>I nomi delle compagnie sulla mappa: quella di Fosco e quelle degli altri warlock.</summary>
        public const string GroupId = "gruppo";
        public static string BandId(string who) => "warlock-" + who;
        private readonly Party _party = new Party(GroupId);
        private readonly Hero[] _heroes;
        /// <summary>La carovana di Gormash: c'è solo mentre viaggia (<see cref="City"/>).</summary>
        private readonly Party _caravan = new Party("carovana") { Label = "Carovana" };
        private readonly Hero[] _drivers;

        /// <summary>Tutto il resto che si muove o sta sulla mappa per conto della patrona: la lettera, i ragni, gli altri warlock.</summary>
        private sealed class Extra
        {
            public Party Party;
            public Hero Hero;
            /// <summary>Chi cammina con lui, e come sono adesso sulla mappa.</summary>
            public Func<IEnumerable<string>> Mates;
            public readonly List<Hero> Company = new List<Hero>();
            /// <summary>La strada, dalla partenza all'arrivo; e dov'è adesso.</summary>
            public Func<List<string>> Route;
            public Func<(float x, float y, int stop)> At;
            public Func<bool> Still;
            public Func<string> About;
        }

        private readonly Dictionary<string, Extra> _extras = new Dictionary<string, Extra>();

        /// <summary>Toccata una di queste cose: come si chiama, e cosa sta facendo.</summary>
        public event Action<string, string> OtherTapped;
        /// <summary>Toccato un luogo della mappa.</summary>
        public event Action<string> PlaceTapped;
        /// <summary>Toccato il gruppo.</summary>
        public event Action PartyTapped;
        /// <summary>Toccata la carovana.</summary>
        public event Action CaravanTapped;

        public WorldBoard(PhaseOneState state, WorldMap map)
        {
            Trip = new WorldTrip(state, map);
            S = new GameState(1, LordCatalog.Tessitrice, new[] { LordCatalog.Tessitrice }, map) { Story = true };
            Sim = new Simulation(S);
            Hero Person(string id, HeroClass c, Party party = null) => new Hero(id, Cast.Name(id), c, "", new Trait[0], state.world.at) { Look = Portraits.Sprite(id), PartyId = (party ?? _party).Id };
            _heroes = new[]
            {
                Person(Cast.Fosco, HeroClass.Warlock), Person(Cast.Ottavia, HeroClass.All.First(c => c.Name == "Guerriero")), Person(Cast.Nello, HeroClass.All.First(c => c.Name == "Chierico"))
            };
            _heroes[0].Pact = new PactBond(S.Player.Id, 1, starter: false);
            var plain = HeroClass.All.First(c => c.Name == "Guerriero");
            _drivers = new[] { Person(Cast.Trader, plain, _caravan), Person(Cast.Carter, plain, _caravan) };
            S.Heroes.AddRange(_heroes);
            S.Heroes.AddRange(_drivers);
            _caravan.MemberIds.AddRange(_drivers.Select(h => h.Id));
            _party.LordId = _caravan.LordId = S.Player.Id;
            S.Parties.Add(_party);
            Sync();
        }

        /// <summary>Rimette sulla mappa il gruppo e la nebbia come dice la partita.</summary>
        public void Sync()
        {
            foreach (var id in Trip.W.visited)
            {
                S.Visited.Add(id);
                S.Discovered.Add(id);
                foreach (var n in S.Map.Neighbors(id)) S.Discovered.Add(n);
            }
            foreach (var id in Trip.Told.Concat(Trip.S.city.reached).Concat(Trip.S.villages.Select(v => v.id)).Concat(Trip.Known())) S.Discovered.Add(id);
            SyncHeroes();
            _party.MemberIds.Clear();
            _party.MemberIds.AddRange(Journal.Party(Trip.S));
            _party.Path = Trip.Path().ToList();
            _party.TargetRegionId = _party.Path[_party.Path.Count - 1];
            // In mezzo alla strada ma fermi (un riposo, un agguato) non segnano il passo.
            _party.State = Away.OnMap(Trip.S.step) && Trip.Walking && !Trip.Waiting ? PartyState.Viaggio : PartyState.Presidio;
            var goes = City.Travelling(Trip.S);
            if (!goes) S.Parties.Remove(_caravan);
            else if (!S.Parties.Contains(_caravan)) S.Parties.Add(_caravan);
            SyncExtras();
            Move();
        }

        /// <summary>Accanto a Fosco può essersi seduto qualcun altro: sulla mappa si vede lui.</summary>
        private void SyncHeroes()
        {
            for (var i = 0; i < _heroes.Length; i++)
            {
                var old = _heroes[i];
                if (old.Name == Cast.Name(old.Id)) continue;
                S.Heroes.Remove(old);
                S.Heroes.Add(_heroes[i] = new Hero(old.Id, Cast.Name(old.Id), old.Class, "", new Trait[0], old.RegionId) { Look = Portraits.Sprite(old.Id), PartyId = _party.Id });
            }
        }

        /// <summary>Solo la posizione, a ogni frame.</summary>
        public void Move()
        {
            var (x, y, stop) = Trip.Position();
            // La tappa può essere cambiata dall'ultima volta, e con lei la strada.
            if (stop >= _party.Path.Count) _party.Path = Trip.Path().ToList();
            (_party.X, _party.Y, _party.Segment) = (x, y, stop);
            foreach (var h in _heroes) h.RegionId = _party.Path[stop];
            if (City.Travelling(Trip.S)) MoveCaravan();
            foreach (var e in _extras.Values) Move(e);
        }

        /// <summary>Fa comparire e sparire la lettera, i ragni e gli altri warlock come dice la partita.</summary>
        private void SyncExtras()
        {
            var s = Trip.S;
            var here = new HashSet<string>();
            void Show(string id, string label, string kind, Func<Extra> make)
            {
                here.Add(id);
                if (_extras.ContainsKey(id)) return;
                var e = _extras[id] = make();
                e.Party = new Party(id) { Label = label, LordId = S.Player.Id };
                e.Hero = new Hero(id, label, HeroClass.All.First(c => c.Name == "Guerriero"), "", new Trait[0], WorldTrip.Home) { Look = Portraits.Sprite(kind), PartyId = id };
                e.Party.MemberIds.Add(id);
                S.Heroes.Add(e.Hero);
                S.Parties.Add(e.Party);
            }
            if (Rite.Travelling(s))
                Show("lettera", "Lettera", Cast.Carter, () => new Extra
                {
                    Route = () => s.rite.route, At = () => Rite.Position(s, Trip.Map), Still = () => false, About = () => Rite.Status(s, Trip.Map)
                });
            foreach (var x in s.brood.scouts.Where(Scouts.Outside))
                Show("ragno-" + x.name, x.name, "ragno", () => new Extra
                {
                    Route = () => x.phase == Scouts.Back ? Enumerable.Reverse(x.route).ToList() : x.route, At = () => Scouts.Position(s, Trip.Map, x), Still = () => x.phase == Scouts.Listening, About = () => Scouts.Doing(s, Trip.Map, x)
                });
            if (s.siege.phase.Length > 0)
                Show("esercito", "Esercito", SiegeFight.Soldier, () => new Extra
                {
                    Route = () => Siege.Route(s, Trip.Map), At = () => Siege.Position(s, Trip.Map), Still = () => Siege.Still(s), About = () => Siege.Doing(s, Trip.Map)
                });
            if (Hunt.Hunting(s))
                Show("eroi", Hunters, Hunt.Find(s.hunt.party[0]).Voice, () => new Extra
                {
                    Route = () => Hunt.Route(s), At = () => Hunt.Position(s, Trip.Map), Still = () => Hunt.Still(s), About = () => Hunt.Doing(s, Trip.Map)
                });
            foreach (var p in Bands.Living(s))
                Show(BandId(p.who), Cast.Name(p.who), p.who, () => new Extra
                {
                    Route = () => With(p) ? Trip.Path().ToList() : Bands.Route(p), At = () => With(p) ? Trip.Position(Behind) : Bands.Position(p, Trip.Map), Still = () => With(p) ? _party.State != PartyState.Viaggio : !Bands.Walking(p), Mates = () => p.band.mates.Select(m => m.id), About = () => Bands.Doing(p, Trip.Map) + "\n" + Rite.About(p)
                });
            foreach (var e in _extras.Values.Where(e => e.Mates != null)) Join(e);
            foreach (var id in _extras.Keys.Where(id => !here.Contains(id)).ToList())
            {
                S.Parties.Remove(_extras[id].Party);
                S.Heroes.Remove(_extras[id].Hero);
                foreach (var h in _extras[id].Company) S.Heroes.Remove(h);
                _extras.Remove(id);
            }
        }

        /// <summary>Quanto più indietro cammina il gruppo che lavora con quello di Fosco.</summary>
        private const float Behind = 3;
        private bool With(PactedState p) => Joint.Allies(Trip.S).Contains(p) || Hunt.Ally(Trip.S) == p;
        /// <summary>Come si chiama sulla mappa il gruppo degli eroi (vedi <see cref="Hunt"/>).</summary>
        public const string Hunters = "Eroi";

        /// <summary>Dov'è sulla mappa il gruppo di un altro warlock: per la sua strada, o dietro a Fosco.</summary>
        public (float x, float y) Where(PactedState p)
        {
            var (x, y, _) = With(p) ? Trip.Position(Behind) : Bands.Position(p, Trip.Map);
            return (x, y);
        }

        private void Join(Extra e)
        {
            var now = e.Mates().ToList();
            if (now.SequenceEqual(e.Company.Select(h => h.Id.Substring(e.Party.Id.Length + 1)))) return;
            foreach (var h in e.Company)
            {
                S.Heroes.Remove(h);
                e.Party.MemberIds.Remove(h.Id);
            }
            e.Company.Clear();
            foreach (var who in now)
            {
                var h = new Hero(e.Party.Id + "-" + who, Cast.Name(who), HeroClass.All.First(c => c.Name == "Guerriero"), "", new Trait[0], WorldTrip.Home) { Look = Portraits.Sprite(who), PartyId = e.Party.Id };
                e.Company.Add(h);
                S.Heroes.Add(h);
                e.Party.MemberIds.Add(h.Id);
            }
        }

        private static void Move(Extra e)
        {
            var route = e.Route();
            // Nello stesso frame può essere già arrivato a casa: sparisce al prossimo aggiornamento.
            if (route.Count == 0) return;
            var (x, y, stop) = e.At();
            e.Party.Path = route.ToList();
            e.Party.TargetRegionId = route[route.Count - 1];
            (e.Party.X, e.Party.Y, e.Party.Segment) = (x, y, Math.Min(stop, route.Count - 1));
            e.Party.State = e.Still() ? PartyState.Presidio : PartyState.Viaggio;
            e.Hero.RegionId = route[e.Party.Segment];
        }

        private void MoveCaravan()
        {
            var c = Trip.S.city.caravan;
            var (x, y, stop) = City.Position(Trip.S, Trip.Map);
            // Al ritorno la strada si legge al contrario, così sulla mappa guardano verso casa.
            _caravan.Path = c.back ? Enumerable.Reverse(c.route).ToList() : c.route.ToList();
            _caravan.TargetRegionId = _caravan.Path[_caravan.Path.Count - 1];
            (_caravan.X, _caravan.Y, _caravan.Segment) = (x, y, c.back ? Math.Max(0, c.route.Count - 2 - stop) : stop);
            _caravan.State = City.Resting(Trip.S) ? PartyState.Presidio : PartyState.Viaggio;
            foreach (var h in _drivers) h.RegionId = c.route[stop];
        }

        public float X => _party.X;
        public float Y => _party.Y;

        public IEnumerable<string> Owned => City.Open(Trip.S) ? Trip.S.villages.Where(v => v.taken).Select(v => v.id).Concat(Trip.S.siege.taken ? new[] { Scouts.Altamura } : new string[0]).Concat(Trip.S.crowns.Where(c => c.taken).Select(c => c.id)).Prepend(WorldTrip.Home) : Enumerable.Empty<string>();

        private static readonly Color Gold = new Color(1.9f, 1.15f, 0.35f), Teal = new Color(0.35f, 1.35f, 1.5f), Violet = new Color(1.5f, 0.6f, 1.9f);

        /// <summary>Fosco, gli altri warlock i ragni e l'esercito sono legati alla patrona; la carovana e la lettera no.</summary>
        public Color? ThreadOf(string partyId) =>
            partyId == _party.Id ? Gold : partyId.StartsWith(BandId(""), StringComparison.Ordinal) ? Teal : partyId == "esercito" || partyId.StartsWith("ragno-", StringComparison.Ordinal) ? Violet : (Color?)null;

        public string DangerText(Region r) => Danger.Text(Trip.DangerOf(r));
        public void ShowInn(string regionId) => PlaceTapped?.Invoke(regionId);
        public void FocusParty(string partyId)
        {
            if (_extras.TryGetValue(partyId, out var e)) OtherTapped?.Invoke(e.Party.Label, e.About());
            else (partyId == _caravan.Id ? CaravanTapped : PartyTapped)?.Invoke();
        }
    }
}
