namespace FreeWarlockPacts.Core.Simulation
{
    public sealed partial class Simulation
    {
        /// <summary>
        /// Nebbia di guerra: il giocatore conosce i luoghi dove stanno o passano i suoi warlock e le sue compagnie,
        /// quelli che possiede, e i luoghi collegati da una strada (ne ha sentito parlare). Solo grafica: non cambia la simulazione.
        /// </summary>
        public void UpdateDiscovery()
        {
            var me = State.Player?.Id;
            if (me == null) return;
            foreach (var h in State.Alive)
                if (h.IsWarlock && h.Pact.LordId == me && h.RegionId != null)
                    Reveal(h.RegionId);
            foreach (var p in State.Parties)
            {
                if (Allegiance(p) != me) continue;
                for (var i = 0; i <= p.Segment && i < p.Path.Count; i++) Reveal(p.Path[i]);
                if (p.State != PartyState.Viaggio && p.TargetRegionId != null) Reveal(p.TargetRegionId);
            }
            foreach (var r in State.Map.Regions)
                if (r.OwnerLordId == me)
                    Reveal(r.Id);
        }

        private void Reveal(string regionId)
        {
            if (State.Map.Get(regionId) == null || !State.Visited.Add(regionId)) return;
            State.Discovered.Add(regionId);
            foreach (var n in State.Map.Neighbors(regionId)) State.Discovered.Add(n);
        }

        public bool IsDiscovered(string regionId) => State.Discovered.Contains(regionId);
    }
}
