using System;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Lords;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.World;
using FreeWarlockPacts.Game.UI;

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
        private readonly Party _party = new Party("gruppo");
        private readonly Hero[] _heroes;
        /// <summary>La carovana di Gormash: c'è solo mentre viaggia (<see cref="City"/>).</summary>
        private readonly Party _caravan = new Party("carovana") { Label = "Carovana" };
        private readonly Hero[] _drivers;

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
            foreach (var id in Trip.Told.Concat(Trip.S.city.reached).Concat(Trip.S.villages.Select(v => v.id))) S.Discovered.Add(id);
            _party.MemberIds.Clear();
            _party.MemberIds.AddRange(Journal.Party(Trip.S));
            _party.Path = Trip.Path().ToList();
            _party.TargetRegionId = _party.Path[_party.Path.Count - 1];
            _party.State = Trip.Walking || Trip.Deciding ? PartyState.Viaggio : PartyState.Presidio;
            var goes = City.Travelling(Trip.S);
            if (!goes) S.Parties.Remove(_caravan);
            else if (!S.Parties.Contains(_caravan)) S.Parties.Add(_caravan);
            Move();
        }

        /// <summary>Solo la posizione, a ogni frame.</summary>
        public void Move()
        {
            var (x, y, stop) = Trip.Position();
            (_party.X, _party.Y, _party.Segment) = (x, y, stop);
            foreach (var h in _heroes) h.RegionId = _party.Path[stop];
            if (City.Travelling(Trip.S)) MoveCaravan();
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

        public string DangerText(Region r) => Danger.Text(Trip.DangerOf(r));
        public void ShowInn(string regionId) => PlaceTapped?.Invoke(regionId);
        public void FocusParty(string partyId) => (partyId == _caravan.Id ? CaravanTapped : PartyTapped)?.Invoke();
    }
}
