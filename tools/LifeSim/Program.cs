// Fa vivere una città e misura le storie che ne escono.
//   dotnet run -c Release --project tools/LifeSim -- misura [semi=200] [abitanti=30] [giorni=365]
//   dotnet run -c Release --project tools/LifeSim -- leggi [seme=1] [abitanti=30] [giorni=365]     le storie più grosse, a parole
//   dotnet run -c Release --project tools/LifeSim -- farfalla [semi=20]                            quante vite cambia un sussurro solo
//   dotnet run -c Release --project tools/LifeSim -- freno                                         quanto succederebbe senza il freno
//   dotnet run -c Release --project tools/LifeSim -- mondo                                         quanto ci mette il PC con tutto il mondo
//   dotnet run -c Release --project tools/LifeSim -- pagina <cartella> [seme=1]                    l'anno e tutti i sussurri, per la pagina da sfogliare
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Life;

static int Arg(string[] a, int i, int def) => a.Length > i ? int.Parse(a[i]) : def;
static Town Gormash(int seed, int size) => Settlers.Found("Gormash", "orchi", size, seed, Settlers.Gormash);
static Town Year(Town t, int days) { for (var i = 0; i < days; i++) t.Pass(); return t; }

var mode = args.Length > 0 ? args[0] : "misura";
if (mode == "misura")
{
    var (seeds, size, days) = (Arg(args, 1, 200), Arg(args, 2, 30), Arg(args, 3, 365));
    var clock = Stopwatch.StartNew();
    var all = new Town[seeds];
    Parallel.For(0, seeds, s => all[s] = Year(Gormash(s, size), days));
    Console.WriteLine($"{seeds} anni in {clock.Elapsed.TotalSeconds:0.0} s");
    void Row(string what, Func<Town, double> of) { var v = all.Select(of).OrderBy(x => x).ToList(); Console.WriteLine($"{what,-46}{v.Average(),8:0.0}   da {v[seeds / 10]:0.0} a {v[seeds * 9 / 10]:0.0}   estremi {v[0]:0.0} e {v[seeds - 1]:0.0}"); }
    Row("fatti", t => t.deeds.Count);
    Row("  nati da altri fatti, %", t => 100.0 * t.deeds.Count(d => d.cause >= 0) / t.deeds.Count);
    for (var q = 0; q < 4; q++) { var k = q; Row($"  nel trimestre {q + 1}", t => t.deeds.Count(d => (d.day - 1) * 4 / days == k)); }
    Row("eventi enormi (faide e rivolte)", t => t.deeds.Count(d => d.kind is "faida" or "rivolta"));
    Row("morti", t => t.people.Count(p => p.dead));
    Row("  uccisi", t => t.deeds.Count(d => d.kind is "omicidio" or "duello-morte" or "scontro-morte" or "capo-caduto"));
    Row("nati", t => t.deeds.Count(d => d.kind == "nascita"));
    Row("gruppi di passaggio", t => t.deeds.Count(d => d.kind == "gruppo"));
    Row("  livello del più forte", t => t.bands.SelectMany(b => b.who).Select(t.Get).Select(p => p.level).DefaultIfEmpty(0).Max());
    Row("livello medio di chi abita qui, alla fine", t => t.Living.Where(p => p.Adult).Average(p => p.level));
    Row("matrimoni", t => t.deeds.Count(d => d.kind == "matrimonio"));
    Row("banditi", t => t.deeds.Count(d => d.kind == "bando"));
    Row("partiti", t => t.deeds.Count(d => d.kind is "partenza" or "fuga"));
    Row("arrivati", t => t.deeds.Count(d => d.kind == "arrivo"));
    Row("capi nuovi", t => t.deeds.Count(d => d.kind == "nuovo-capo"));
    Row("abitanti alla fine", t => t.Living.Count());
    Row("storie da 5 fatti in su", t => Tales.Of(t).Count(x => x.Deeds.Count >= 5));
    Row("la storia più lunga, fatti", t => Tales.Of(t).Max(x => x.Deeds.Count));
    Row("la storia più lunga, passi", t => Tales.Of(t).Max(x => x.Depth));
    Row("fatti nella storia più grande, %", t => 100.0 * Tales.Of(t).Max(x => x.Deeds.Count) / t.deeds.Count);
    Row("abitanti in almeno 3 fatti, %", t => { var p = t.people.Where(x => x.Adult && x.since == 0).ToList(); return 100.0 * p.Count(x => t.deeds.Count(d => d.cast.Contains(x.id)) >= 3) / p.Count; });
    Row("notizie a settimana, dopo il filtro", t => Enumerable.Range(0, days / 7).Average(w => (double)Tales.News(t, w).Count));
    Row("stesso testo ripetuto più di 3 volte", t => t.deeds.GroupBy(d => t.people.OrderByDescending(p => p.name.Length).Aggregate(d.text, (x, p) => x.Replace(p.name, "_"))).Count(g => g.Count() > 3));
    Console.WriteLine();
    foreach (var g in all.SelectMany(t => t.deeds).GroupBy(d => d.kind).OrderByDescending(g => g.Count())) Console.Write($"{g.Key} {g.Count() / (double)seeds:0.0}  ");
    Console.WriteLine();
}
else if (mode == "farfalla")
{
    // Un sussurro solo, il primo giorno: quante vite cambiano dopo un anno, e quante restano identiche.
    var seeds = Arg(args, 1, 20);
    var rows = new System.Collections.Concurrent.ConcurrentBag<(string w, double lives, double fates, int deaths, bool touched, int tale)>();
    string Life(Town t, int id) => string.Join("|", t.deeds.Where(d => d.cast.Contains(id) && d.kind != "sussurro").Select(d => d.day + d.kind + string.Join(",", d.cast)));
    string End(Person p) => $"{p.dead}{p.gone}{p.job}{string.Join(",", p.bonds.Where(b => b.kin != Kin.None).Select(b => b.who + b.kin.ToString()))}";
    Parallel.For(0, seeds, s =>
    {
        var plain = Year(Gormash(s, 30), 365);
        foreach (var w in Whispers.All)
            for (var i = 0; i < 30; i += 3)
            {
                var t = Year(Gormash(s, 30), 1);
                if (Whispers.Send(t, t.people[i], w) == null) continue;
                Year(t, 364);
                rows.Add((w, 100.0 * Enumerable.Range(0, 30).Count(k => Life(t, k) != Life(plain, k)) / 30, 100.0 * Enumerable.Range(0, 30).Count(k => End(t.people[k]) != End(plain.people[k])) / 30, t.people.Count(p => p.dead) - plain.people.Count(p => p.dead), t.deeds.Any(d => d.cause >= 0 && t.deeds[d.cause].kind == "sussurro"), Tales.Of(t).First(x => x.Deeds.Any(d => d.kind == "sussurro")).Deeds.Count - 1));
            }
    });
    foreach (var g in rows.GroupBy(r => r.w)) Console.WriteLine($"{g.Key,-10} attecchisce {100.0 * g.Count(r => r.touched) / g.Count(),4:0}%   vite cambiate {g.Average(r => r.lives),4:0}%   destini diversi (morte, partenza, mestiere, famiglia) {g.Average(r => r.fates),4:0}%   morti in più {g.Average(r => r.deaths),5:0.0}   fatti nati dal sussurro {g.Average(r => r.tale),4:0.0}, al massimo {g.Max(r => r.tale)}");
}
else if (mode == "freno")
{
    // Quanti fatti al mese con il freno di adesso e senza.
    foreach (var busy in new[] { Town.Busy, 1000 })
    {
        Town.Busy = busy;
        var all = Enumerable.Range(0, 40).AsParallel().Select(s => Year(Gormash(s, 30), 365)).ToList();
        Console.WriteLine($"freno {busy,6}: " + string.Join(" ", Enumerable.Range(0, 12).Select(m => all.Average(t => t.deeds.Count(d => d.day > m * 30 && d.day <= m * 30 + 30)).ToString("0"))) + $"   morti {all.Average(t => t.people.Count(p => p.dead)):0.0}");
    }
}
else if (mode == "secolo")
{
    // Cento anni, venti paesi: quanti nascono e muoiono, e quanti discendono da chi c'era il primo giorno.
    var rate = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : Rules.Cradles;
    Rules.Cradles = rate;
    double births = 0, deaths = 0, comes = 0, goes = 0, living = 0, kin = 0, kids = 0;
    const int Towns = 8, Years = 100;
    for (var seed = 1; seed <= Towns; seed++)
    {
        var t = Settlers.Found("Gormash", "orchi", 30, seed, Settlers.Gormash);
        var first = t.people.Count;
        for (var d = 0; d < Years * 365; d++) t.Pass();
        births += t.deeds.Count(d => d.kind == "nascita");
        comes += t.deeds.Count(d => d.kind == "arrivo" || d.kind == "si-ferma");
        deaths += t.people.Count(p => p.dead);
        goes += t.people.Count(p => p.gone && !p.dead);
        living += t.Living.Count();
        kids += t.Living.Count(p => !p.Adult);
        var blood = new HashSet<int>(Enumerable.Range(0, first));
        foreach (var p in t.people.Skip(first)) if (p.bonds.Any(b => b.kin == Kin.Parent && blood.Contains(b.who))) blood.Add(p.id);
        kin += t.Living.Count(p => blood.Contains(p.id));
    }
    Console.WriteLine($"culle {rate}: all'anno nati {births / Towns / Years:0.0}, morti {deaths / Towns / Years:0.0}, arrivati {comes / Towns / Years:0.0}, partiti {goes / Towns / Years:0.0}; dopo un secolo {living / Towns:0} abitanti ({kids / Towns:0} bambini), {kin / Towns:0.0} discendono da quelli di oggi");
}
else if (mode == "guai")
{
    // Quanti guai aperti ci sono di solito da appendere in bacheca, e di che genere.
    var open = new Dictionary<string, int>();
    int days = 0, none = 0;
    foreach (var seed in Enumerable.Range(1, 60))
    {
        var t = Year(Gormash(seed, 30), 60);
        for (var d = 0; d < 300; d += 3)
        {
            Year(t, 3);
            var all = Rules.Troubles(t);
            days++;
            if (all.Count == 0) none++;
            foreach (var k in all.Select(x => x.Kind).Distinct()) open[k] = open.TryGetValue(k, out var n) ? n + 1 : 1;
        }
    }
    Console.WriteLine($"giorni senza guai {100.0 * none / days:0}%");
    foreach (var (k, n) in open.OrderByDescending(x => x.Value)) Console.WriteLine($"  {k}: {100.0 * n / days:0}% dei giorni");
}
else if (mode == "mondo")
{
    // Quanto pesa far vivere tutto il mondo: 19 città da 100 e 25 paesi da 30, un giorno alla volta, su un filo solo.
    var world = Enumerable.Range(0, 44).Select(i => Settlers.Found("Luogo", Races.All[i % 8], i < 19 ? 100 : 30, i)).ToList();
    foreach (var t in world) Year(t, 60);
    var clock = Stopwatch.StartNew();
    var worst = 0.0;
    for (var d = 0; d < 300; d++) { var a = clock.Elapsed.TotalMilliseconds; foreach (var t in world) t.Pass(); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds - a); }
    Console.WriteLine($"{world.Sum(t => t.Living.Count())} abitanti: {clock.Elapsed.TotalMilliseconds / 300:0.0} ms per giorno di gioco, il peggiore {worst:0.0} ms; {world.Sum(t => t.deeds.Count)} fatti");
}
else if (mode == "leggi")
{
    var t = Year(Gormash(Arg(args, 1, 1), Arg(args, 2, 30)), Arg(args, 3, 365));
    foreach (var p in t.people) Console.WriteLine($"{p.name}: {p.race} {p.E("m", "f")} {p.age}, {p.job}, {p.cls} {p.level}, {string.Join(" ", p.traits)}. {p.past} Vuole {p.desire}{(p.dead ? ", MORTO" : p.gone ? ", via" : "")}");
    foreach (var x in Tales.Of(t).Take(4))
    {
        Console.WriteLine($"\n=== {x.Deeds.Count} fatti, {x.Depth} passi, {x.Cast.Count} persone, punti {x.Score}");
        void Tree(Deed d, int at) { Console.WriteLine($"{new string(' ', at * 2)}g{d.day} [{d.kind}{(d.hidden ? ", segreto" : "")}] {d.text}"); foreach (var c in x.Deeds.Where(c => c.cause == d.id)) Tree(c, at + 1); }
        Tree(x.Root, 0);
    }
}
else if (mode == "pagina")
{
    var seed = Arg(args, 2, 1);
    // Quando ognuno è in paese: coppie primo giorno, ultimo giorno. Chi è in viaggio o di passaggio va e viene.
    static (Town t, List<List<int>> stays) Walk(Town t, int days)
    {
        var stays = new List<List<int>>();
        for (var i = 0; i <= days; i++)
        {
            if (i > 0) t.Pass();
            while (stays.Count < t.people.Count) stays.Add(new List<int>());
            foreach (var p in t.people.Where(t.Here))
                if (stays[p.id] is var s && s.Count > 0 && s[^1] == t.day - 1) s[^1] = t.day; else stays[p.id].AddRange(new[] { t.day, t.day });
        }
        return (t, stays);
    }
    static object Pack((Town t, List<List<int>> stays) year) => Packed(year.t, year.stays);
    static object Packed(Town t, List<List<int>> stays) => new
    {
        people = t.people.Select(p => new object[] { p.name, p.race, p.female ? 1 : 0, p.age, p.job, p.cls, p.level, p.traits.Select(x => x.ToString()), p.desire.ToString(), p.dead ? 2 : p.gone ? 1 : 0, p.since, t.chief == p.id ? 1 : 0, p.dead || p.gone ? t.deeds.Last(d => d.cast.Contains(p.id)).day : 999, p.past, p.guest ? 1 : 0, stays[p.id] }),
        deeds = t.deeds.Select(d => new object[] { d.day, d.kind, d.text, d.cast, d.cause, d.weight, d.hidden ? 1 : 0 })
    };
    var start = Gormash(seed, 30);
    var kin = start.people.Select(p => p.bonds.Where(b => b.kin != Kin.None || Math.Abs(b.value) >= 5).Select(b => new object[] { b.who, b.value, b.kin.ToString() })).ToList();
    var o = new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    Directory.CreateDirectory(args[1]);
    File.WriteAllText(Path.Combine(args[1], "anno.json"), JsonSerializer.Serialize(new { seed, kin, year = Pack(Walk(Gormash(seed, 30), 365)) }, o));
    // Un file per persona, con l'anno che viene fuori da ogni sussurro.
    Parallel.ForEach(start.people, p =>
    {
        var all = new Dictionary<string, object>();
        foreach (var w in Whispers.All)
        {
            var t = Year(Gormash(seed, 30), 1);
            if (Whispers.Send(t, t.people[p.id], w) != null) all[w] = Pack(Walk(t, 364));
        }
        if (all.Count > 0) File.WriteAllText(Path.Combine(args[1], $"sussurri-{p.id}.json"), JsonSerializer.Serialize(all, o));
    });
}
