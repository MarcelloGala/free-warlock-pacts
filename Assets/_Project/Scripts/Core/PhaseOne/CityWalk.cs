using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Chi si vede per strada in una città mentre la si guarda: il gruppo, ognuno dov'è nel suo giro (<see cref="Routine.Where"/>), e un po' di gente
    /// del posto. Chi è in un edificio chiuso non si vede. Non cambia niente di quello che succede: mostra soltanto.
    /// </summary>
    public sealed class CityWalk
    {
        public sealed class Person
        {
            public string Id;
            public Spot At;
            public bool Left, Walking, Hidden;
            /// <summary>L'edificio in cui è, o davanti al quale sta; vuoto = per strada.</summary>
            public string Place = "";
            /// <summary>Dove si è fermato davanti a quell'edificio: accanto agli altri, non sopra.</summary>
            internal Spot Stand;
            internal string StandAt;
            // Solo per la gente del posto.
            internal string From, To;
            internal float Gone, Rest;
        }

        /// <summary>Se resta più indietro di così ci arriva di colpo: è passato del tempo mentre non lo si guardava.</summary>
        private const float Lost = 3;
        /// <summary>Quanto passeggia piano la gente del posto.</summary>
        private const float Idle = 1.5f;

        /// <summary>Quanto più in là si mette chi arriva dopo.</summary>
        private static readonly float[] Beside = { 0, 1.3f, -1.3f, 2.6f, -2.6f };

        private readonly TownLife _life;
        private readonly Random _random;
        private readonly TownMap _map;
        public readonly List<Person> Party = new List<Person>(), Folk = new List<Person>();
        public IEnumerable<Person> Everyone => Party.Concat(Folk);

        /// <param name="folk">La gente del posto.</param>
        public CityWalk(TownLife life, IEnumerable<string> party, IEnumerable<string> folk, float now, int seed)
        {
            _life = life;
            _random = new Random(seed);
            _map = CityMap.MapOf(life.town);
            Party.AddRange(party.Select(id => new Person { Id = id, At = Routine.Where(life, id, now).At }));
            foreach (var id in folk)
            {
                var p = new Person { Id = id, Place = Any(""), Rest = Between(0, 12) };
                p.At = CityMap.Find(_life.town, p.Place).Door;
                Folk.Add(p);
            }
            Tick(0, now, _ => false);
        }

        private float Between(float a, float b) => a + (float)_random.NextDouble() * (b - a);

        private string Any(string but)
        {
            var all = CityMap.PlacesOf(_life.town).Where(p => p.Id != but).ToList();
            return all[_random.Next(all.Count)].Id;
        }

        /// <param name="now">In ore dall'inizio della partita (<see cref="Clock.Now"/>).</param>
        /// <param name="talks">Sta parlando: se è uno del posto si ferma.</param>
        public void Tick(float dt, float now, Func<string, bool> talks)
        {
            foreach (var p in Party)
            {
                var w = Routine.Where(_life, p.Id, now);
                p.Place = w.Place;
                Show(p, w.Walking ? w.At : Before(p, w.At), w.Walking, dt * CityMap.Pace * 1.6f);
                if (w.Walking) p.Left = w.Left;
            }
            foreach (var p in Folk)
            {
                if (p.To == null)
                {
                    Show(p, Before(p, CityMap.Find(_life.town, p.Place).Door), false, dt * Idle * 1.6f);
                    if ((p.Rest -= dt) > 0 || talks(p.Id)) continue;
                    (p.From, p.To, p.Gone, p.Place) = (p.Place, Any(p.Place), 0, "");
                    continue;
                }
                if (!talks(p.Id)) p.Gone += dt * Idle;
                var way = CityMap.Way(_life.town, p.From, p.To);
                var left = p.Gone;
                var i = 1;
                while (i < way.Count && left > way[i - 1].To(way[i])) left -= way[i - 1].To(way[i++]);
                if (i >= way.Count)
                {
                    (p.Place, p.To, p.Rest) = (p.To, null, Between(6, 25));
                    continue;
                }
                var l = way[i - 1].To(way[i]);
                p.Left = way[i].X < way[i - 1].X;
                Show(p, l > 0 ? way[i - 1].Toward(way[i], left / l) : way[i], !talks(p.Id), dt * Idle * 1.6f);
            }
        }

        /// <summary>Il posto di uno fermo davanti a un edificio: all'aperto ognuno il suo, alla porta di una casa basta la porta.</summary>
        private Spot Before(Person p, Spot door)
        {
            var place = CityMap.Find(_life.town, p.Place);
            if (place != null && !place.Open) return door;
            var key = p.Place + "!";
            if (p.StandAt == key) return p.Stand;
            p.StandAt = key;
            var others = Everyone.Where(o => o != p && o.StandAt == key).Select(o => o.Stand).ToList();
            // Uno di fianco all'altro: uno davanti all'altro, visti da sopra, si coprono.
            var spots = Beside.Select(x => _map.Stand(new Spot(door.X + x, door.D), others)).ToList();
            var free = spots.FindIndex(s => others.All(o => Math.Abs(o.X - s.X) > 1.1f || Math.Abs(o.D - s.D) > 2));
            return p.Stand = spots[Math.Max(0, free)];
        }

        private void Show(Person p, Spot to, bool walking, float step)
        {
            if (walking) p.StandAt = null;
            var place = CityMap.Find(_life.town, p.Place);
            var l = p.At.To(to);
            p.At = l <= step || l > Lost ? to : p.At.Toward(to, step / l);
            p.Walking = walking || p.At.To(to) > 0.02f;
            p.Hidden = !p.Walking && place != null && !place.Open;
            if (!p.Walking && place != null && place.Open) p.Left = place.Door.X < p.At.X - 0.2f;
        }
    }
}
