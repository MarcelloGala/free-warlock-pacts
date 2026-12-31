using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una tappa della giornata di qualcuno: cosa fa, in quale edificio, e da che ora a che ora (in ore dall'inizio della partita).</summary>
    [Serializable]
    public sealed class Stop
    {
        public string who = "", habit = "", place = "";
        /// <summary>L'edificio da cui ci arriva; vuoto = la porta della città.</summary>
        public string came = "";
        public float from, until;
        public bool done;
    }

    /// <summary>La vita di un gruppo nella città in cui si trova. Si salva.</summary>
    [Serializable]
    public sealed class TownLife
    {
        /// <summary>In quale città; vuoto = da nessuna parte.</summary>
        public string town = "";
        /// <summary>Il giorno per cui vale <see cref="plan"/>.</summary>
        public int plannedOn;
        public List<Stop> plan = new List<Stop>();
        /// <summary>Quello che hanno già fatto qui: "chi:abitudine".</summary>
        public List<string> did = new List<string>();
        /// <summary>Hanno votato di restare ancora un giorno, e non è ancora passato; e l'hanno già fatto una volta in questa città.</summary>
        public bool extra, stayed;
    }

    /// <summary>
    /// La giornata in città. Appena arrivano, e poi ogni mattina che restano, ognuno si fa un giro degli edifici: prima vendere, comprare e cercare
    /// missioni, poi le sue abitudini, da quella che manca da più tempo. Quante ce ne stanno dipende dalle ore che mancano alla sera: allora si
    /// ritrovano in locanda, e poi dormono. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Routine
    {
        /// <summary>A che ora si comincia, e a che ora si ritrovano tutti in locanda.</summary>
        public const float Starts = TownDay.MorningHour, Gather = 19;
        /// <summary>Le abitudini sue se le prende comode; e se avanza tempo si allunga tutto, ma non più di così.</summary>
        private const float Calm = 1.6f, Slack = 1.35f;
        /// <summary>Chi non fa almeno <see cref="Longing"/> delle sue abitudini da <see cref="Lately"/> giorni vota per restare un altro giorno.</summary>
        public const int Longing = 4, Lately = 6;
        /// <summary>Quanto si gioca al massimo in una volta.</summary>
        private const int Stake = 5;

        // ---------------------------------------------------------------- il giro

        /// <summary>Sono arrivati in una città: si comincia da capo.</summary>
        public static void Arrive(TownLife life, string town)
        {
            life.town = town;
            life.plannedOn = 0;
            life.plan.Clear();
            life.did.Clear();
            life.extra = life.stayed = false;
        }

        /// <summary>Hanno fatto tutti le tre cose che si fanno in ogni città.</summary>
        public static bool Toured(TownLife life, IEnumerable<string> party) => party.All(who => Habits.Musts.All(h => Has(life, who, h)));

        private static bool Has(TownLife life, string who, TownHabit h) => life.did.Contains(who + ":" + h.Id);

        /// <summary>
        /// Decide il giro di oggi per ognuno, da adesso fino a sera. Con dadi a parte: la giornata in città non cambia il resto della storia.
        /// </summary>
        /// <param name="now">In ore dall'inizio della partita (<see cref="Clock.Now"/>).</param>
        public static void Plan(PhaseOneState s, TownLife life, IEnumerable<string> party, float now)
        {
            var day = (int)(now / 24);
            // Prima di metterci mano, quello che si è fatto stamattina resta scritto.
            life.plan.RemoveAll(x => !x.done || (int)(x.from / 24) != day);
            life.plannedOn = day;
            float start = Math.Max(now, day * 24 + Starts), end = day * 24 + Gather;
            var n = 0;
            foreach (var who in party)
                One(s, life, who, start + 0.05f * n, end, new SavedDice { state = s.dice.state ^ 0x2545F4914F6CDD1DL ^ (day * 131L + n++) * 104729 });
        }

        private static void One(PhaseOneState s, TownLife life, string who, float start, float end, SavedDice dice)
        {
            var day = (int)(start / 24);
            var before = life.plan.LastOrDefault(x => x.who == who)?.place;
            // Chi si sveglia qui esce dalla locanda, chi arriva entra dalla porta.
            var at = before ?? (life.did.Count > 0 || start % 24 <= Starts + 0.2f ? CityMap.Inn(life.town).Id : "");
            var chosen = new List<Stop>();
            void Try(TownHabit h, float hours)
            {
                var all = CityMap.PlacesOf(life.town).Where(p => (p.Uses & h.Uses) != 0).ToList();
                var one = new Stop { who = who, habit = h.Id, place = all[dice.Range(0, all.Count)].Id, until = hours };
                chosen.Add(one);
                if (Length(life.town, at, chosen) > end - start) chosen.Remove(one);
            }
            var mine = Habits.Of(s, who, day);
            foreach (var h in Habits.Musts.Where(h => !Has(life, who, h))) Try(h, h.Hours);
            foreach (var h in mine.Own.OrderBy(h => Has(life, who, h)))
                if (!life.plan.Any(x => x.who == who && x.habit == h.Id)) Try(h, h.Hours * Calm);
            if (chosen.Count == 0) return;
            chosen = Shuffled(chosen, dice);
            // Il giro in un altro ordine può essere più lungo: allora l'ultima cosa salta, a meno che non sia una di quelle che fanno tutti.
            while (Length(life.town, at, chosen) > end - start)
            {
                var out_ = chosen.FindLast(x => !Habits.Find(x.habit).Must) ?? chosen[chosen.Count - 1];
                chosen.Remove(out_);
                if (chosen.Count == 0) return;
            }
            var busy = chosen.Sum(x => x.until);
            var slack = Math.Min(Slack, 1 + (end - start - Length(life.town, at, chosen)) / busy);
            var clock = start;
            foreach (var x in chosen)
            {
                x.came = at;
                x.from = clock + CityMap.Walk(life.town, at, x.place);
                clock = x.until = x.from + x.until * slack;
                at = x.place;
            }
            life.plan.AddRange(chosen);
            if (chosen.Any(x => x.habit == Habits.Buy)) Market.Lay(s, who);
        }

        /// <summary>Quanto dura un giro, strada compresa. Finché non c'è l'orario, in <see cref="Stop.until"/> c'è la durata.</summary>
        private static float Length(string town, string at, List<Stop> stops)
        {
            float l = 0;
            foreach (var x in stops)
            {
                l += CityMap.Walk(town, at, x.place) + x.until;
                at = x.place;
            }
            return l;
        }

        /// <summary>Ognuno le fa nell'ordine che gli pare, ma prima di comprare si vende.</summary>
        private static List<Stop> Shuffled(List<Stop> all, SavedDice dice)
        {
            var left = all.ToList();
            var order = new List<Stop>();
            while (left.Count > 0)
            {
                var one = left[dice.Range(0, left.Count)];
                left.Remove(one);
                order.Add(one);
            }
            int sell = order.FindIndex(x => x.habit == Habits.Sell), buy = order.FindIndex(x => x.habit == Habits.Buy);
            if (sell > buy && buy >= 0) (order[sell], order[buy]) = (order[buy], order[sell]);
            return order;
        }

        /// <summary>Il tempo passa: quello che hanno finito è fatto. Rende le tappe appena finite, in ordine.</summary>
        public static List<Stop> Advance(PhaseOneState s, TownLife life, float now)
        {
            var over = life.plan.Where(x => !x.done && x.until <= now).OrderBy(x => x.until).ToList();
            foreach (var x in over)
            {
                x.done = true;
                var key = x.who + ":" + x.habit;
                if (!life.did.Contains(key)) life.did.Add(key);
                Habits.Of(s, x.who, (int)(x.from / 24)).Did(x.habit, (int)(x.from / 24));
            }
            return over;
        }

        /// <summary>Quanta sosta è passata, da 0 a 1.</summary>
        public static float Part(Stop x, float now) => x.until <= x.from ? 1 : Math.Max(0, Math.Min(1, (now - x.from) / (x.until - x.from)));

        /// <summary>Chi è davanti a un banco compra un po' alla volta, mentre ci sta. Rende cosa si è saputo.</summary>
        public static List<string> Shopping(PhaseOneState s, TownLife life, float now)
        {
            var told = new List<string>();
            foreach (var x in life.plan.Where(x => !x.done && x.habit == Habits.Buy && x.from <= now)) Market.Shop(s, x.who, Part(x, now), told);
            return told;
        }

        /// <summary>Quello che cambia per il gruppo di Fosco quando uno ha finito una cosa: monete, pozioni, oggetti. Rende cosa si è saputo.</summary>
        public static List<string> Settle(PhaseOneState s, Stop x)
        {
            var told = new List<string>();
            var h = Habits.Find(x.habit);
            if (h.Id == Habits.Sell) Market.Sell(s, x.who, told);
            else if (h.Id == Habits.Buy) Market.Shop(s, x.who, 1, told);
            var kit = s.KitOf(x.who);
            if (h.Cost > 0 && kit.coins >= h.Cost) kit.coins -= h.Cost;
            if (h.Gamble && kit.coins > 0)
            {
                var dice = new SavedDice { state = s.dice.state ^ 0x6A09E667F3BCC909L ^ (long)(x.from * 1000) };
                var stake = 1 + dice.Range(0, Math.Min(Stake, kit.coins));
                var won = dice.NextDouble() < 0.5;
                kit.coins += won ? stake : -stake;
                told.Add($"{Cast.Name(x.who)} {h.Done}, e {(won ? "ha vinto" : "ha perso")} {(stake == 1 ? "una moneta" : stake + " monete")}");
            }
            return told;
        }

        // ---------------------------------------------------------------- restare o no

        /// <summary>Le abitudini che gli mancano da troppo; vuota se può anche partire.</summary>
        public static List<TownHabit> Misses(PhaseOneState s, string who, int day)
        {
            var missed = Habits.Of(s, who, day).Missed(day, Lately);
            return missed.Count >= Longing ? missed : new List<TownHabit>();
        }

        // ---------------------------------------------------------------- dove sono

        /// <summary>Il giro di oggi di uno, in ordine.</summary>
        public static List<Stop> Path(TownLife life, string who) => life.plan.Where(x => x.who == who).OrderBy(x => x.from).ToList();

        /// <summary>Dov'è adesso: la tappa in cui è, o quella verso cui cammina; null se ha finito, e sta in locanda.</summary>
        public static Stop Now(TownLife life, string who, float now) => Path(life, who).Find(x => x.until > now);

        /// <summary>Dove si trova uno: il punto, l'edificio in cui è (vuoto se è per strada, o ancora alla porta della città) e se cammina.</summary>
        public readonly struct Whereabouts
        {
            public readonly Spot At;
            public readonly string Place;
            public readonly bool Walking, Left;

            public Whereabouts(Spot at, string place, bool walking = false, bool left = false) => (At, Place, Walking, Left) = (at, place, walking, left);
        }

        /// <summary>Quanto resta in un posto: da quando ci arriva a quando ne riparte.</summary>
        public readonly struct Stay
        {
            /// <summary>L'edificio; vuoto = alla porta della città.</summary>
            public readonly string Place;
            public readonly float From, Until;

            public Stay(string place, float from, float until) => (Place, From, Until) = (place, from, until);
        }

        /// <summary>Dove sta oggi uno, in ordine: tra un posto e il successivo cammina. Parte in tempo per arrivare, e quando ha finito torna in locanda.</summary>
        public static List<Stay> Stays(TownLife life, string who)
        {
            var inn = CityMap.Inn(life.town).Id;
            var all = new List<Stay>();
            void Next(string place, float from, float until, float leaves)
            {
                var last = all.Count > 0 ? all[all.Count - 1] : default;
                if (all.Count == 0) all.Add(new Stay(place, from, until));
                // Due cose nello stesso edificio: ci resta.
                else if (last.Place == place) all[all.Count - 1] = new Stay(place, last.From, until);
                else
                {
                    all[all.Count - 1] = new Stay(last.Place, last.From, leaves);
                    all.Add(new Stay(place, from, until));
                }
            }
            foreach (var x in Path(life, who))
            {
                if (all.Count == 0) Next(x.came, float.NegativeInfinity, x.from, 0);
                Next(x.place, x.from, x.until, x.from - CityMap.Walk(life.town, x.came, x.place));
            }
            if (all.Count == 0) Next(inn, float.NegativeInfinity, float.PositiveInfinity, 0);
            else
            {
                var end = all[all.Count - 1];
                Next(inn, end.Until + CityMap.Walk(life.town, end.Place, inn), float.PositiveInfinity, end.Until);
            }
            return all;
        }

        /// <summary>L'edificio in cui è adesso, e da quando a quando; null se è per strada.</summary>
        public static Stay? Inside(TownLife life, string who, float now)
        {
            foreach (var s in Stays(life, who))
                if (now < s.Until) return now >= s.From && s.Place.Length > 0 ? s : (Stay?)null;
            return null;
        }

        /// <summary>Dov'è uno a quest'ora.</summary>
        public static Whereabouts Where(TownLife life, string who, float now)
        {
            var town = life.town;
            var stays = Stays(life, who);
            var i = stays.FindIndex(s => now < s.Until);
            var at = stays[i];
            if (now >= at.From) return new Whereabouts(CityMap.Find(town, at.Place)?.Door ?? CityMap.GateOf(town), at.Place);
            var left = stays[i - 1];
            return Along(CityMap.Way(town, left.Place, at.Place), (now - left.Until) / (at.From - left.Until));
        }

        private static Whereabouts Along(List<Spot> way, float part)
        {
            var left = Math.Max(0, Math.Min(1, part)) * way.Skip(1).Zip(way, (b, a) => a.To(b)).Sum();
            for (var i = 1; i < way.Count; i++)
            {
                var l = way[i - 1].To(way[i]);
                if (left <= l && l > 0) return new Whereabouts(way[i - 1].Toward(way[i], left / l), "", true, way[i].X < way[i - 1].X);
                left -= l;
            }
            return new Whereabouts(way[way.Count - 1], "", true);
        }

        /// <summary>L'edificio in cui è, o verso cui cammina.</summary>
        public static string Heading(TownLife life, string who, float now)
        {
            foreach (var x in Path(life, who))
            {
                if (now < x.from - CityMap.Walk(life.town, x.came, x.place)) return x.came.Length > 0 ? x.came : x.place;
                if (now < x.until) return x.place;
            }
            return CityMap.Inn(life.town).Id;
        }

        /// <summary>Cosa sta facendo, da mettere dopo il nome: "legge in biblioteca".</summary>
        public static string Doing(TownLife life, string who, float now)
        {
            var x = Now(life, who, now);
            if (x == null) return now % 24 >= WorldTrip.BedFrom || now % 24 < WorldTrip.BedTo ? "va a dormire" : "aspetta gli altri in locanda";
            var place = CityMap.Find(life.town, x.place);
            return x.from > now ? $"cammina: adesso va {place.Where}" : $"{Habits.Find(x.habit).Now}, {place.Where}";
        }

        /// <summary>Dov'è, in due parole: per i bottoni.</summary>
        public static string Brief(TownLife life, string who, float now)
        {
            var w = Where(life, who, now);
            return w.Place.Length > 0 ? CityMap.Find(life.town, w.Place).Where : w.Walking ? "va " + CityMap.Find(life.town, Heading(life, who, now)).Where : "appena in città";
        }

        /// <summary>Il giro di oggi a parole, una riga per tappa.</summary>
        public static List<string> Lines(TownLife life, string who, float now) =>
            Path(life, who).Select(x => $"{Hour(x.from)}  {CityMap.Find(life.town, x.place).Name}: {(x.done ? Habits.Find(x.habit).Done : x.from <= now ? Habits.Find(x.habit).Now : char.ToLower(Habits.Find(x.habit).Name[0]) + Habits.Find(x.habit).Name.Substring(1))}")
                .ToList();

        public static string Hour(float at) => $"{(int)(at % 24)}:{(int)(at % 1 * 6) * 10:00}";
    }
}
