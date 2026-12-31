using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.World;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un ragno ricognitore: di che nido è, dove va e cosa ha sentito. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class ScoutState
    {
        /// <summary>Cosa sta facendo: uno dei nomi in <see cref="Scouts"/>.</summary>
        public string phase = "";
        public string name = "";
        /// <summary>Il luogo del suo nido, e la strada da lì a dove va (vuota = è a casa).</summary>
        public string nest = "";
        public List<string> route = new List<string>();
        /// <summary>Da quando fa quello che fa, in ore dall'inizio della partita (<see cref="Clock.Now"/>).</summary>
        public float since;
        /// <summary>L'ultima cosa che ha raccontato.</summary>
        public string story = "";

        public string Goal => route.Count > 0 ? route[route.Count - 1] : "";
    }

    /// <summary>I ragni della patrona, e quello che hanno raccontato.</summary>
    [Serializable]
    public sealed class BroodState
    {
        public List<ScoutState> scouts = new List<ScoutState>();
        /// <summary>Quante uova ha deposto in tutto: serve per i nomi.</summary>
        public int laid;
        /// <summary>Le città in cui un ragno ha sentito qualcosa che vale il viaggio, finché il gruppo non ci va.</summary>
        public List<string> tips = new List<string>();
    }

    /// <summary>
    /// I ragni ricognitori. Si depongono come uova nei nidi della patrona, si schiudono in un giorno e si mandano ad ascoltare nelle città e nei
    /// paesini vicini. Dopo qualche giorno raccontano una storia: qualcuno che può interessare per un patto, il segreto di chi comanda, un lavoro.
    /// Ogni tanto qualcuno li schiaccia: si perde il ragno, ma nessuno capisce di chi era. I numeri da ritoccare sono tutti qui.
    /// </summary>
    public static class Scouts
    {
        public const string Egg = "uovo", Ready = "pronto", Going = "va", Listening = "ascolta", Back = "torna";
        /// <summary>Quanto costa un uovo, quante ore ci mette a schiudersi, e quanti ragni stanno in un nido.</summary>
        public const int Cost = 2, PerNest = 2;
        public const float Hatch = 24, Listen = 48;
        /// <summary>Quanto va più in fretta del gruppo: di notte non dorme, e di giorno si fa portare sotto ai carri.</summary>
        private const float Pace = 2 * WorldTrip.UnitsPerHour;
        /// <summary>Quanto è facile che lo schiaccino mentre ascolta.</summary>
        public const float Crushed = 1 / 6f;

        private static readonly string[] Names = { "Virgola", "Bottone", "Ago", "Cruna", "Nodo", "Spillo", "Settimo", "Briciola", "Ditale", "Rocchetto" };

        /// <summary>I luoghi in cui c'è un nido della patrona.</summary>
        public static List<string> Nests(PhaseOneState s) => City.Open(s) ? s.villages.Where(v => v.taken).Select(v => v.id).Prepend(WorldTrip.Home).Concat(s.siege.taken ? new[] { Altamura } : new string[0]).Concat(s.crowns.Where(c => c.taken).Select(c => c.id)).ToList() : new List<string>();

        public static IEnumerable<ScoutState> Of(PhaseOneState s, string nest) => s.brood.scouts.Where(x => x.nest == nest);
        public static ScoutState Find(PhaseOneState s, string name) => s.brood.scouts.Find(x => x.name == name);

        /// <summary>Perché in questo nido adesso non si può deporre; null se si può.</summary>
        public static string WhyNot(PhaseOneState s, string nest) =>
            !Nests(s).Contains(nest) ? "Lì non hai un nido."
            : Of(s, nest).Count() >= PerNest ? "Il nido è pieno."
            : s.power < Cost ? City.Short(Cost - s.power)
            : null;

        /// <summary>Depone un uovo. Falso se non si può.</summary>
        public static bool Lay(PhaseOneState s, string nest)
        {
            if (WhyNot(s, nest) != null) return false;
            s.power -= Cost;
            var name = Names[s.brood.laid % Names.Length];
            var turn = s.brood.laid / Names.Length + 1;
            s.brood.laid++;
            s.brood.scouts.Add(new ScoutState { name = turn > 1 ? $"{name} {turn}" : name, nest = nest, phase = Egg, since = Clock.Now(s) });
            return true;
        }

        // ---------------------------------------------------------------- dove vanno

        /// <summary>Dove si può mandare: le città più vicine a Gormash, e i paesini che non sono ancora della patrona.</summary>
        public static List<Region> Targets(PhaseOneState s, WorldMap map) =>
            City.Targets(map).Concat(s.villages.Where(v => !v.taken).Select(v => map.Get(v.id)).Where(r => r != null)).ToList();

        /// <summary>Manda un ragno pronto ad ascoltare. Falso se non si può.</summary>
        public static bool Send(PhaseOneState s, WorldMap map, string name, string to)
        {
            var x = Find(s, name);
            if (x == null || x.phase != Ready || Targets(s, map).All(r => r.Id != to)) return false;
            x.route = map.Path(x.nest, to);
            if (x.route.Count < 2) return false;
            Now(x, Going, Clock.Now(s));
            return true;
        }

        private static void Now(ScoutState x, string phase, float since) => (x.phase, x.since) = (phase, since);

        private static float Trip(ScoutState x, WorldMap map) => map.PathLength(x.route) / Pace;

        /// <summary>Quando finisce quello che sta facendo.</summary>
        private static float Until(ScoutState x, WorldMap map) => x.since + (x.phase == Egg ? Hatch : x.phase == Listening ? Listen : Trip(x, map));

        /// <summary>È in giro, e si vede sulla mappa.</summary>
        public static bool Outside(ScoutState x) => x.route.Count > 1;

        /// <summary>Dov'è sulla mappa, e l'ultimo luogo superato della sua strada.</summary>
        public static (float x, float y, int stop) Position(PhaseOneState s, WorldMap map, ScoutState x)
        {
            var length = map.PathLength(x.route);
            var gone = Math.Max(0, Math.Min(length, (Clock.Now(s) - x.since) * Pace));
            return WorldTrip.Along(map, x.route, x.phase == Listening ? length : x.phase == Back ? length - gone : gone);
        }

        /// <summary>Quanto ci mette ad arrivare da un nido a un luogo, a parole.</summary>
        public static string Journey(WorldMap map, string nest, string to) => City.Span(map.PathLength(map.Path(nest, to)) / Pace);

        /// <summary>Cosa sta facendo, in una frase.</summary>
        public static string Doing(PhaseOneState s, WorldMap map, ScoutState x)
        {
            var left = City.Span(x.phase == Ready ? 0 : Until(x, map) - Clock.Now(s));
            var goal = map.Get(x.Goal)?.Name;
            return x.phase switch
            {
                Egg => $"È ancora un uovo. Si schiude tra {left}.",
                Going => $"Va a {goal}. Arriva tra {left}.",
                Listening => $"È a {goal}, dietro a un quadro. Ascolta ancora per {left}.",
                Back => $"Torna al nido. Arriva tra {left}.",
                _ => "È nel nido, e si annoia."
            };
        }

        // ---------------------------------------------------------------- il tempo passa

        /// <summary>Porta i ragni all'ora di adesso. Rende quello che è successo, una riga per fatto.</summary>
        internal static void Tick(PhaseOneState s, WorldMap map, List<string> told)
        {
            var now = Clock.Now(s);
            // Dove il gruppo è già arrivato la voce non serve più.
            if (s.InWorld && s.world.target.Length == 0) s.brood.tips.Remove(s.world.at);
            foreach (var x in s.brood.scouts.ToList())
                while (x.phase != Ready && now >= Until(x, map))
                {
                    var at = Until(x, map);
                    if (x.phase == Egg)
                    {
                        Now(x, Ready, at);
                        told.Add($"Nel nido di {map.Get(x.nest).Name} si è schiuso un uovo. È un ragno piccolo, e ha già sentito tutto quello che avete detto. Lo hai chiamato {x.name}");
                    }
                    else if (x.phase == Going) Now(x, Listening, at);
                    else if (x.phase == Listening)
                    {
                        if (s.dice.NextDouble() < Crushed)
                        {
                            s.brood.scouts.Remove(x);
                            Hunt.Spotted(s, x.Goal);
                            told.Add($"A {map.Get(x.Goal).Name} qualcuno ha schiacciato {x.name}. Ha detto «che schifo», e ha pulito la scarpa. Non sa di chi era");
                            break;
                        }
                        x.story = Hear(s, map, x.Goal);
                        told.Add($"{x.name} racconta da {map.Get(x.Goal).Name}: {x.story}");
                        Now(x, Back, at);
                    }
                    else
                    {
                        x.route.Clear();
                        Now(x, Ready, at);
                    }
                }
        }

        // ---------------------------------------------------------------- le storie

        /// <summary>Quello che si dice del re di Altamura: servirà il giorno in cui la città cambierà padrone.</summary>
        private static readonly string[] King =
        {
            "il re cena da solo a un tavolo per dodici, e fa servire anche gli altri undici piatti",
            "il re ha alzato la tassa sulle porte. Chi può ha murato la sua, e adesso entra dalla finestra",
            "il re aveva un figlio. A corte non si può dire «aveva», e nemmeno «figlio»"
        };

        /// <summary>La città da prendere più avanti.</summary>
        public const string Altamura = "altamura";
        /// <summary>I fatti che restano delle voci sul re, da 0 a 2.</summary>
        public static string KingFact(int i) => "voce-re-" + i;

        /// <summary>
        /// Quello che un ragno sente in un luogo. In un paesino il segreto di qualcuno (un filo, uno solo per paesino); in una città, se c'è, qualcuno
        /// adatto a un patto; ad Altamura le voci sul re; se no un lavoro che vale il viaggio.
        /// </summary>
        private static string Hear(PhaseOneState s, WorldMap map, string place)
        {
            if (Villages.Find(s, place) is { } v)
            {
                var giver = v.spied ? null : Villages.Spy(s, v);
                return giver != null ? $"{Folk.Find(giver).The} parla nel sonno, e adesso sai cosa nasconde. È un filo, e lo tieni tu"
                    : v.taken ? "qui sognano già tutti la stessa cosa. Si è sentito a casa" : "non hanno altri segreti. Hanno ricominciato a raccontarsi quelli di prima";
            }
            var seat = Candidates.In(s, map, place);
            if (seat is { met: false, heard: false })
            {
                seat.heard = true;
                Tip(s, place);
                return $"{Candidates.Find(seat.who).Rumour}. Il gruppo dovrebbe passarci";
            }
            if (place == Altamura && !s.siege.taken)
                for (var i = 0; i < King.Length; i++)
                    if (!s.Has(KingFact(i)))
                    {
                        s.Remember(KingFact(i));
                        return King[i];
                    }
            var q = s.quests.Count(o => o.Open && o.town == place && o.whispered) > 0 ? null : Quests.Invent(s, map, place, true);
            if (q == null) return "parlano tutti del tempo. È bello, ma non basta";
            s.quests.Add(q);
            Tip(s, place);
            return $"c’è un lavoro, «{Story.Of(q).Title}», e il ragno ha visto chi c’è dietro. Chi ci andrà saprà dove guardare";
        }

        /// <summary>Di questa città adesso si parla: se stanno scegliendo la prossima meta, è tra quelle da votare.</summary>
        private static void Tip(PhaseOneState s, string city)
        {
            if (!s.brood.tips.Contains(city)) s.brood.tips.Add(city);
            var w = s.world;
            if (s.step == Steps.Mondo && w.goal.Length == 0 && w.fork.Length == 0 && w.at != city) Offer(w, city);
        }

        /// <summary>Mette la città al posto della voce di strada: le prime due idee restano quelle di Fosco e di Ottavia.</summary>
        internal static void Offer(WorldState w, string city)
        {
            if (w.ideas.Count < 2 || w.ideas.Contains(city)) return;
            if (w.ideas.Count > 2) w.ideas[2] = city;
            else w.ideas.Add(city);
        }
    }
}
