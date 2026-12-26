using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Dentro un edificio di una città mentre lo si guarda: chi serve, un po' di gente del posto, e quelli del gruppo che ci sono adesso
    /// (<see cref="Routine.Inside"/>). Entrano dalla porta, girano tra le cose da fare ed escono in tempo per la tappa dopo. Mostra soltanto.
    /// </summary>
    public sealed class CityRoom
    {
        public sealed class Person
        {
            public string Id;
            public Spot At;
            public bool Left;
            public bool Walking => _way.Count > 0;
            /// <summary>Dove sta, o dove sta andando.</summary>
            public Spot To => _way.Count > 0 ? _way[_way.Count - 1] : At;
            /// <summary>Uno del gruppo: ha il suo giro. Gli altri sono di qui.</summary>
            public bool Mine;
            internal bool Leaving;
            internal float Rest, Look;
            internal readonly List<Spot> _way = new List<Spot>();
        }

        /// <summary>Quanto si cammina piano in una stanza, in passi al secondo a 1x.</summary>
        private const float Pace = 1.7f;
        /// <summary>Chi è entrato da meno di così lo si vede arrivare dalla porta, in ore.</summary>
        private const float Fresh = 0.05f;

        private readonly TownLife _life;
        private readonly IReadOnlyList<string> _party;
        private readonly Random _random;
        /// <summary>L'edificio, come nel giro.</summary>
        public readonly string Place;
        public readonly TownRoom Room;
        public readonly List<Person> People = new List<Person>();

        /// <param name="folk">La gente del posto, oltre a chi serve.</param>
        public CityRoom(TownLife life, string place, IReadOnlyList<string> party, IEnumerable<string> folk, float now, int seed)
        {
            (_life, Place, _party) = (life, place, party);
            _random = new Random(seed);
            Room = TownRooms.Find(CityMap.RoomOf(life.town, place));
            People.Add(new Person { Id = TownRooms.Keeper, At = Room.HostAt, Left = Room.Visitors[0].Look >= Room.Visitors[0].At.X && Room.HostAt.X > 0, Rest = float.PositiveInfinity });
            foreach (var id in folk) Appear(new Person { Id = id }, false);
            Tick(0, now, _ => false);
        }

        private float Between(float a, float b) => a + (float)_random.NextDouble() * (b - a);
        private Spot Door => Room.Find(TownRooms.Exit).Door;

        private void Appear(Person p, bool atDoor)
        {
            p.At = Door;
            var (spot, look) = Free(p);
            if (atDoor)
            {
                p.At = Room.Map.Stand(Door, Others(p));
                Go(p, spot, look);
            }
            else (p.At, p.Look, p.Left, p.Rest) = (spot, look, look < spot.X, Between(3, 14));
            People.Add(p);
        }

        private List<Spot> Others(Person me) => People.Where(o => o != me).Select(o => o.To).ToList();

        /// <summary>Un posto in cui non c'è nessuno, diverso da quello in cui è.</summary>
        private (Spot, float) Free(Person me)
        {
            var others = Others(me);
            var all = Room.Visitors.Where(v => v.At.To(me.At) > 1 && others.All(o => o.To(v.At) > 1.2f)).ToList();
            var (at, look) = all.Count > 0 ? all[_random.Next(all.Count)] : Room.Visitors[_random.Next(Room.Visitors.Length)];
            return (Room.Map.Stand(at, others), look);
        }

        private void Go(Person p, Spot to, float look)
        {
            p._way.Clear();
            p._way.AddRange(Room.Map.Path(p.At, to));
            // La strada finisce lì vicino: l’ultimo passo porta proprio dove non dà fastidio a nessuno.
            p._way.Add(to);
            p.Look = look;
            p.Rest = Between(6, 16);
        }

        /// <param name="now">In ore dall'inizio della partita (<see cref="Clock.Now"/>).</param>
        /// <param name="talks">Sta parlando: resta dov'è, a meno che non debba andare.</param>
        public void Tick(float dt, float now, Func<string, bool> talks)
        {
            foreach (var id in _party)
            {
                var stay = Routine.Inside(_life, id, now);
                var p = People.Find(x => x.Mine && x.Id == id);
                if (!(stay is { } s) || s.Place != Place)
                {
                    if (p != null) People.Remove(p);
                    continue;
                }
                if (p == null) Appear(p = new Person { Id = id, Mine = true }, now - s.From < Fresh);
                // In tempo per essere sulla porta quando deve ripartire.
                if (p.Leaving || s.Until - now > (p.At.To(Door) * 1.25f / Pace + 0.6f) / Timing.TownHour) continue;
                p.Leaving = true;
                Go(p, Room.Map.Stand(Door, Others(p)), 0);
            }
            foreach (var p in People)
            {
                if (p.Walking)
                {
                    Step(p, dt * Pace);
                    continue;
                }
                if (p.Leaving || talks(p.Id) || (p.Rest -= dt) > 0) continue;
                var (to, look) = Free(p);
                Go(p, to, look);
            }
        }

        private static void Step(Person p, float left)
        {
            while (left > 0 && p.Walking)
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
                if (!p.Walking && !p.Leaving) p.Left = p.Look < p.At.X;
            }
        }
    }
}
