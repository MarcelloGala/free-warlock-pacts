using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Una storia: i fatti nati uno dall'altro, a partire da un fatto nato da solo.</summary>
    public sealed class Tale
    {
        public Deed Root;
        /// <summary>In ordine di tempo.</summary>
        public List<Deed> Deeds = new List<Deed>();
        public List<int> Cast = new List<int>();
        /// <summary>Quanti passi ha la catena più lunga.</summary>
        public int Depth;
        public int Score;
    }

    /// <summary>
    /// Il filtro. In una città succede sempre qualcosa a qualcuno: qui i fatti diventano storie, e si sceglie quali far vedere al giocatore.
    /// Una storia conta se è lunga, se tocca molta gente e se dentro succedono cose grosse; quelle di chi si segue passano sempre.
    /// </summary>
    public static class Tales
    {
        public static List<Tale> Of(Town t)
        {
            var root = new int[t.deeds.Count];
            var depth = new int[t.deeds.Count];
            var tales = new Dictionary<int, Tale>();
            foreach (var d in t.deeds)
            {
                (root[d.id], depth[d.id]) = d.cause < 0 ? (d.id, 1) : (root[d.cause], depth[d.cause] + 1);
                if (!tales.TryGetValue(root[d.id], out var tale)) tales[root[d.id]] = tale = new Tale { Root = d };
                tale.Deeds.Add(d);
                tale.Depth = Math.Max(tale.Depth, depth[d.id]);
                tale.Cast = tale.Cast.Union(d.cast).ToList();
            }
            foreach (var x in tales.Values) x.Score = x.Deeds.Sum(d => d.weight >= 5 ? d.weight : 1) + 2 * x.Depth + x.Cast.Count;
            return tales.Values.OrderByDescending(x => x.Score).ThenBy(x => x.Root.id).ToList();
        }

        /// <summary>Le notizie di una settimana: al massimo <paramref name="most"/>, più quelle grosse di chi si segue.</summary>
        public static List<Deed> News(Town t, int week, int most = 3, ICollection<int> followed = null)
        {
            var hot = Of(t).SelectMany(x => x.Deeds.Select(d => (d.id, x.Deeds.Count))).ToDictionary(x => x.id, x => x.Count);
            var days = t.deeds.Where(d => d.day > week * 7 && d.day <= week * 7 + 7).ToList();
            bool Mine(Deed d) => followed != null && d.weight >= 3 && d.cast.Any(followed.Contains);
            return days.Where(Mine).Concat(days.Where(d => !Mine(d) && d.weight >= 4).OrderByDescending(d => d.weight + Math.Min(4, hot[d.id] / 4)).ThenBy(d => d.id).Take(most)).OrderBy(d => d.id).ToList();
        }
    }
}
