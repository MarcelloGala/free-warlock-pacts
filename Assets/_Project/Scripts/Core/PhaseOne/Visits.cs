using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Entrare in un luogo della mappa e vedere chi c'è: che scena si apre a quest'ora, di cosa parlano e dove vanno a passo d'uomo. Vale per città,
    /// paesini, avamposti e rovine. Quello che succede nel mondo non cambia: guardarli non li ferma e non li fa correre.
    /// </summary>
    public static class Visits
    {
        /// <summary>La sera ci si ritrova al chiuso o attorno al fuoco da quando è quasi buio.</summary>
        private const float Night = 0.6f;

        public static bool IsNight(float hour) => Clock.Dark(hour) >= Night;

        /// <summary>La scena di questo luogo a quest'ora (un file in Resources/Luoghi).</summary>
        /// <param name="outside">Sono fuori dalle porte, ad aspettare.</param>
        public static string Place(Region r, float hour, bool outside = false)
        {
            if (outside) return "porta";
            var night = IsNight(hour);
            switch (r.SiteType)
            {
                case "locanda": return "locanda";
                case "accampamento": return "strada";
                case "capanna": return night ? "strada" : "bosco";
                case "rovine": return r.Id == WorldTrip.Ruin ? "cripta" : "santuario";
                case "dungeon":
                case "caverna": return "cripta";
            }
            var city = r.Id != WorldTrip.Home && WorldTrip.IsCity(r) && r.Inhabited;
            if (night && r.Inhabited) return city ? CityMap.RoomOf(r.Id, CityMap.Inn(r.Id).Id) : "locanda";
            return r.Id == WorldTrip.Home ? "gormash" : city ? CityMap.SceneOf(r.Id) : r.Inhabited ? "paesino" : "strada";
        }

        /// <summary>Qui si sta seduti insieme: al tavolo, o attorno al fuoco acceso.</summary>
        public static bool Seated(string place, float hour) => CityMap.KindOf(place) == "locanda" || place == "strada" && IsNight(hour);

        /// <summary>Di cosa si parla qui. <paramref name="band"/>: è il gruppo di un altro warlock, che ha i suoi discorsi.</summary>
        public static ChatSpot Talk(Region r, string place, float hour, bool band)
        {
            var kind = WorldTrip.KindName(r);
            var spot = new ChatSpot { Place = $"{r.Name}, {kind}. Sono fermi qui, senza fretta" };
            if (band) spot.Where = ChatSpot.Band;
            else if (CityMap.KindOf(place) == "locanda") spot.Where = ChatSpot.Table;
            else if (place == "strada") spot.Where = Seated(place, hour) ? ChatSpot.Fire : ChatSpot.Pause;
            else if (place == "cripta" || place == "santuario") spot.Where = ChatSpot.Ruin;
            else spot.Where = place == "bosco" ? ChatSpot.Pause : ChatSpot.Square;
            // Il narratore integrato conosce le voci del gruppo di Fosco, non quelle degli altri.
            spot.Free = !band;
            return spot;
        }

        // ---------------------------------------------------------------- a spasso

        /// <summary>Uno del gruppo che gira per il luogo.</summary>
        public sealed class Stroller
        {
            public string Id;
            public Spot At;
            public bool Left;
            public bool Walking => _way.Count > 0;
            /// <summary>Dove sta, o dove sta andando.</summary>
            public Spot To => _way.Count > 0 ? _way[_way.Count - 1] : At;
            /// <summary>Quanti secondi resta ancora fermo.</summary>
            internal float Rest;
            internal readonly List<Spot> _way = new List<Spot>();
        }

        /// <summary>Quanto fanno al secondo: da passeggio.</summary>
        private const float Pace = 1.5f;
        /// <summary>Fin dove gira il primo, e quanto gli stanno vicino gli altri.</summary>
        private const float Wide = 6.5f, Back = -0.8f, Front = 3.4f, Company = 2.3f;

        /// <summary>Il gruppo a spasso in un luogo: uno sceglie dove andare, gli altri gli stanno dietro, e chi parla si ferma.</summary>
        public sealed class Walkabout
        {
            private readonly Arena _place;
            private readonly Random _random;
            private readonly List<Spot> _busy;
            public readonly List<Stroller> People = new List<Stroller>();

            /// <param name="busy">Dove c'è già qualcun altro, che non si muove.</param>
            public Walkabout(string place, IEnumerable<string> who, int seed, IEnumerable<Spot> busy = null)
            {
                _busy = busy?.ToList() ?? new List<Spot>();
                _place = Arena.Of(place);
                _random = new Random(seed);
                var i = 0;
                foreach (var id in who)
                {
                    var p = new Stroller { Id = id };
                    p.At = Stand(p, new Spot(-1 + i * 1.5f, 1.2f + i % 2 * 0.8f));
                    p.Left = i > 0;
                    p.Rest = Between(1, 5);
                    People.Add(p);
                    i++;
                }
            }

            private float Between(float a, float b) => a + (float)_random.NextDouble() * (b - a);

            private Spot Stand(Stroller me, Spot want) => _place.Stand(want, People.Where(o => o != me).Select(o => o.To).Concat(_busy).ToList());

            /// <param name="talks">Sta parlando: si ferma, e guarda chi parla con lui.</param>
            public void Tick(float dt, Func<string, bool> talks)
            {
                foreach (var p in People)
                {
                    if (talks(p.Id))
                    {
                        // Si finisce sempre il passo prima di fermarsi: dove si è fermi si sta comodi.
                        if (p._way.Count > 0) Step(p, dt);
                        else if (People.Find(o => o != p && talks(o.Id)) is { } other && Math.Abs(other.At.X - p.At.X) > 0.1f) p.Left = other.At.X < p.At.X;
                        p.Rest = Math.Max(p.Rest, Between(2, 5));
                        continue;
                    }
                    if (p._way.Count > 0)
                    {
                        Step(p, dt);
                        if (p._way.Count == 0) p.Rest = Between(4, 11);
                        continue;
                    }
                    if ((p.Rest -= dt) > 0) continue;
                    var first = People[0];
                    var want = p == first ? new Spot(Between(-Wide, Wide), Between(Back, Front)) : new Spot(first.To.X + Between(-Company, Company), first.To.D + Between(-1.1f, 1.1f));
                    want = new Spot(Math.Max(-Wide, Math.Min(Wide, want.X)), Math.Max(Back, Math.Min(Front, want.D)));
                    var to = Stand(p, want);
                    var way = _place.Route(p.At, to);
                    // Dove non si arriva girando attorno alle cose non si va: ci pensa un altro momento.
                    if (Through(way)) p.Rest = 0.5f;
                    else p._way.AddRange(way.Skip(1));
                }
            }

            /// <summary>Questa strada passa in mezzo a qualcosa per più di un passo.</summary>
            private bool Through(List<Spot> way)
            {
                for (var i = 1; i < way.Count; i++)
                {
                    var n = (int)Math.Ceiling(way[i - 1].To(way[i]) / 0.1f);
                    var inside = 0;
                    for (var k = 1; k < n; k++)
                        if (Standing.Inside(_place.Place, way[i - 1].Toward(way[i], k / (float)n)) && ++inside > 2) return true;
                }
                return false;
            }

            private static void Step(Stroller p, float dt)
            {
                var left = dt * Pace;
                while (left > 0 && p._way.Count > 0)
                {
                    var to = p._way[0];
                    var l = p.At.To(to);
                    if (Math.Abs(to.X - p.At.X) > 0.05f) p.Left = to.X < p.At.X;
                    if (l > left)
                    {
                        p.At = p.At.Toward(to, left / l);
                        return;
                    }
                    p.At = to;
                    p._way.RemoveAt(0);
                    left -= l;
                }
            }
        }
    }
}
