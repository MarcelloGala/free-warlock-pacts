using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Dove si chiacchiera, e chi c'è: tutto quello che serve per scegliere (o far scrivere) due battute.</summary>
    public sealed class ChatSpot
    {
        public const string Road = "strada", Town = "paese", Fire = "fuoco", Table = "tavola", Dream = "sogno", Pause = "sosta";

        /// <summary>Uno dei posti qui sopra.</summary>
        public string Where = Pause;
        /// <summary>Chi può parlare, per nome di <see cref="Cast"/> o di abitante.</summary>
        public IReadOnlyList<string> Present = new string[0];
        /// <summary>Dove sono, in una frase, per chi scrive le battute nuove.</summary>
        public string Place = "";
        /// <summary>Falso nei momenti troppo delicati per battute scritte al volo.</summary>
        public bool Free = true;
    }

    /// <summary>
    /// Le chiacchiere dei fumetti: quelle già scritte (<see cref="ChatterLines"/>) e quelle del narratore integrato. Non cambiano niente nella partita.
    /// Al narratore si dicono i fatti veri; quello che risponde si controlla riga per riga, e se non va bene si usa una battuta già scritta.
    /// </summary>
    public sealed class Chatter
    {
        /// <summary>Battute al massimo in una chiacchiera, e lettere in una battuta.</summary>
        public const int MaxLines = 3, MaxLength = 130;

        private readonly PhaseOneState _s;
        private readonly IRandom _random;
        private readonly Queue<string> _written = new Queue<string>();

        public Chatter(PhaseOneState state, IRandom random)
        {
            _s = state;
            _random = random;
        }

        // ---------------------------------------------------------------- battute già scritte

        /// <summary>Una chiacchiera già scritta adatta a chi c'è, o null. Finché può non si ripete.</summary>
        public IReadOnlyList<Line> Next(ChatSpot spot)
        {
            var all = ChatterLines.All.Where(c => c.Where == spot.Where && c.Fits(_s)).Select(c => (chat: c, lines: c.For(spot.Present))).Where(o => o.lines != null).ToList();
            if (all.Count == 0) return null;
            var fresh = all.Where(o => !_s.said.Contains(o.chat.Id)).ToList();
            if (fresh.Count == 0)
            {
                // Le ha dette tutte: si dimenticano, tranne le ultime sentite.
                var recent = _s.said.Skip(Math.Max(0, _s.said.Count - Math.Min(8, all.Count - 1))).ToList();
                _s.said.RemoveAll(id => !recent.Contains(id) && all.Any(o => o.chat.Id == id));
                fresh = all.Where(o => !recent.Contains(o.chat.Id)).ToList();
                if (fresh.Count == 0) fresh = all;
            }
            // Meglio uno scambio che uno che parla da solo.
            var together = fresh.Where(o => o.lines.Count > 1).ToList();
            var (chat, lines) = _random.Pick(together.Count > 0 && _random.Chance(0.75) ? together : fresh);
            _s.said.Remove(chat.Id);
            _s.said.Add(chat.Id);
            return lines;
        }

        // ---------------------------------------------------------------- battute del narratore integrato

        private static readonly string[] Topics =
        {
            "cosa mangeranno", "le scarpe e i piedi", "un rumore che nessuno ha sentito bene", "il tempo che fa", "una cosa persa", "come si dorme per terra", "i soldi che non hanno",
            "una superstizione del posto", "un vecchio debito", "un odore strano", "chi russa", "una coperta corta", "la legna bagnata", "un uccello che fa troppo rumore",
            "una borsa troppo pesante", "l’acqua che è finita", "quanto manca", "un sasso nella scarpa", "un bottone che manca", "la zuppa"
        };

        /// <summary>I fatti da dare al narratore, o null se qui non deve scrivere.</summary>
        public Dictionary<string, object> Packet(ChatSpot spot)
        {
            var who = spot.Present.Where(ChatterLines.Voices.ContainsKey).Take(3).ToList();
            if (!spot.Free || who.Count == 0) return null;
            var facts = new List<string>();
            if (who.Contains(Cast.Ottavia) && who.Contains(Cast.Fosco)) facts.Add("Fosco e Ottavia: " + s(_s.BondText));
            if (who.Contains(Cast.Nello) && who.Contains(Cast.Fosco)) facts.Add("Fosco e Nello: " + s(_s.NelloText));
            if (_s.deaths > 0 && !_s.roadWon && who.Contains(Cast.Ottavia) && who.Contains(Cast.Fosco)) facts.Add("Ottavia ha visto Fosco morire e tornare, e ne parlano poco");
            if (_s.threads.Contains(Dagna.MillThread) && who.Contains(Cast.Ottavia)) facts.Add("Hanno trovato Dagna, la figlia del mugnaio, in una capanna nel bosco");
            if (_s.threads.Contains(Beast.PoacherThread) && who.Contains(Cast.Nello)) facts.Add("Hanno risolto la faccenda dell’orsa che scendeva ai pascoli");
            var packet = new Dictionary<string, object>
            {
                ["chi_parla"] = who.Select(w => $"{ChatterLines.Voices[w].name}: {ChatterLines.Voices[w].about}").ToArray(),
                ["dove"] = spot.Place,
                ["argomento"] = _random.Pick(Topics)
            };
            if (facts.Count > 0) packet["regole_fisse"] = facts.ToArray();
            // Qualche chiacchiera già scritta dà il tono meglio di qualunque spiegazione: con una sola il modello divaga.
            var tone = ChatterLines.All.Where(c => c.Where == spot.Where && c.Fits(_s)).Select(c => c.For(who)).Where(l => l != null && l.Count > 1 == who.Count > 1).ToList();
            var examples = new List<string>();
            while (tone.Count > 0 && examples.Count < 5)
            {
                var one = _random.Pick(tone);
                tone.Remove(one);
                examples.Add(string.Join(" / ", one.Select(l => $"{ChatterLines.Voices[l.Who].name}: {l.Text}")));
            }
            if (examples.Count > 0) packet["esempi"] = examples.ToArray();
            return packet;

            string s(string bond) => bond == "Amicizia" ? "amici" : bond == "Rancore" ? "si sopportano a fatica" : "compagni di viaggio";
        }

        private static readonly Regex Spoken = new Regex(@"^[\s\-–•*""«“]*([\p{L}’' ]+?)[\s*]*:[\s*]*(.+?)\s*$");
        /// <summary>Parole che rovinano il segreto o escono dal gioco.</summary>
        private static readonly Regex Secret = new Regex(@"\bvoc[ei]\b", RegexOptions.IgnoreCase);
        private static readonly Regex SecondSpeaker = new Regex(@"[.!?…]\s+\p{Lu}[\p{L}’' ]{1,24}:\s");
        private static readonly Regex Forbidden = new Regex(@"tessitrice|warlock|giocator|personaggi|intelligenza artificiale|\btren[oi]\b|telefon|computer|automobil|battut[ae]:|\bNPC\b", RegexOptions.IgnoreCase);

        /// <summary>
        /// Legge quello che ha scritto il narratore ("Nome: battuta", una per riga). Null se non si può usare: parla chi non c'è, è troppo lungo, non è italiano,
        /// racconta azioni, o ripete.
        /// </summary>
        public IReadOnlyList<Line> Read(string text, ChatSpot spot)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var lines = new List<Line>();
            foreach (var row in text.Split('\n').Where(r => r.Trim().Length > 0))
            {
                var m = Spoken.Match(row);
                if (!m.Success) return null;
                var name = m.Groups[1].Value.Trim();
                var who = spot.Present.FirstOrDefault(p => ChatterLines.Voices.TryGetValue(p, out var v) && string.Equals(v.name, name, StringComparison.OrdinalIgnoreCase));
                if (who == null) return null;
                var said = m.Groups[2].Value.Trim().Trim('"', '«', '»', '“', '”').Trim().Replace('\'', '’');
                if (said.Length < 2 || said.Length > MaxLength || said.IndexOfAny(new[] { '*', '(', '[', '{', '<', '_', '#' }) >= 0) return null;
                // Lettere di altri alfabeti: ogni tanto i modelli piccoli cambiano lingua.
                if (said.Any(c => char.IsLetter(c) && c > '\u024F') || Forbidden.IsMatch(said)) return null;
                if (!spot.Present.Contains(Cast.Nello) && said.Contains("Nello")) return null;
                // Due battute sulla stessa riga; o Fosco che si lascia scappare la voce davanti agli altri.
                if (SecondSpeaker.IsMatch(said) || who == Cast.Fosco && spot.Present.Count > 1 && Secret.IsMatch(said)) return null;
                lines.Add(new Line(who, said));
                if (lines.Count == MaxLines) break;
            }
            if (lines.Count == 0 || lines.Select(l => l.Text).Distinct().Count() < lines.Count) return null;
            if (lines.Any(l => _written.Contains(l.Text) || ChatterLines.IsWritten(l.Text))) return null;
            foreach (var l in lines)
            {
                _written.Enqueue(l.Text);
                if (_written.Count > 40) _written.Dequeue();
            }
            return lines;
        }

        // ---------------------------------------------------------------- posti

        /// <summary>Per quanti secondi resta un fumetto: il tempo di leggerlo con calma.</summary>
        public static float Seconds(string text) => Math.Min(7, 1.7f + text.Length * 0.052f);

        /// <summary>Il posto di un dialogo che sta per cominciare. Nei momenti in cui non si conoscono, o c'è un pericolo, il narratore tace.</summary>
        public static ChatSpot Before(PhaseOneState s, string place, bool evening, IReadOnlyList<string> present)
        {
            var spot = new ChatSpot { Present = present };
            switch (place)
            {
                case "sogno":
                    (spot.Where, spot.Place) = (ChatSpot.Dream, "Dentro il sogno di Fosco: una grande ragnatela nel buio. È solo, e parla tra sé");
                    break;
                case "cripta" when s.level >= 4:
                    (spot.Where, spot.Free) = ("ritorno", false);
                    break;
                case "cripta":
                    (spot.Where, spot.Free) = ("cripta", false);
                    break;
                case "locanda":
                    (spot.Where, spot.Place) = (ChatSpot.Table, "Al tavolo di una locanda, davanti al camino. Stanno per parlare di cose serie, e per ora parlano d’altro");
                    break;
                case "strada" when s.step == Steps.Strada:
                    (spot.Where, spot.Free) = ("incontro", false);
                    break;
                case "strada":
                    (spot.Where, spot.Place) = evening ? (ChatSpot.Fire, "La sera attorno al fuoco dell’accampamento, lungo la strada") : (ChatSpot.Pause, "Fermi in una radura lungo la strada");
                    break;
                case "bosco":
                    (spot.Where, spot.Place) = (ChatSpot.Pause, "Nel bosco di Gormash. Parlano piano, perché ci sono i lupi");
                    break;
                case "pascoli":
                    (spot.Where, spot.Place) = (ChatSpot.Pause, "Ai pascoli alti, sulle tracce di qualcosa di grosso. Parlano piano");
                    break;
                case "gormash":
                    (spot.Where, spot.Place) = (ChatSpot.Town, "Per le strade di Gormash, un paese di orchi");
                    break;
                case "paesino":
                    (spot.Where, spot.Place) = (ChatSpot.Pause, "Nella piazzetta di un paesino di orchi, vicino a Gormash");
                    break;
                default:
                    spot.Place = "Fermi un momento, prima di qualcosa di importante";
                    break;
            }
            return spot;
        }

        public static ChatSpot OnTheRoad(PhaseOneState s, string land, string towards) => new ChatSpot
        {
            Where = ChatSpot.Road, Present = Journal.Party(s), Place = $"In cammino{(string.IsNullOrEmpty(land) ? "" : ", attraversando " + land.ToLowerInvariant())}{(string.IsNullOrEmpty(towards) ? "" : ". " + towards)}"
        };

        /// <summary>Quanto devono essere vicini due abitanti per parlarsi.</summary>
        public const float Earshot = 4;

        /// <summary>
        /// Chi, tra quelli che si vedono in paese, può scambiare due parole adesso: due vicini nello stesso posto, oppure uno da solo.
        /// </summary>
        /// <param name="free">Chi si vede e non sta già parlando.</param>
        public ChatSpot InTown(TownState town, Func<Walker, bool> free)
        {
            var people = town.people.Where(p => ChatterLines.Voices.ContainsKey(Voice(p.id)) && free(p)).ToList();
            if (people.Count == 0) return null;
            var pairs = new List<Walker[]>();
            for (var i = 0; i < people.Count; i++)
            for (var j = i + 1; j < people.Count; j++)
                if (people[i].room == people[j].room && people[i].At.To(people[j].At) < Earshot) pairs.Add(new[] { people[i], people[j] });
            var who = pairs.Count > 0 && _random.Chance(0.75) ? _random.Pick(pairs) : new[] { _random.Pick(people) };
            var room = who[0].room;
            return new ChatSpot
            {
                Where = ChatSpot.Town, Present = who.Select(p => Voice(p.id)).ToList(),
                Place = (room.Length > 0 ? $"A Gormash, un paese di orchi, {TownRooms.Find(room).Where}" : "Per le strade di Gormash, un paese di orchi") + (town.hour >= 17.4f ? ", verso sera" : town.hour < 12 ? ", di mattina" : ", di giorno")
            };
        }

        /// <summary>Nello in paese ha due nomi: quello da sconosciuto, e quello da compagno.</summary>
        public string Voice(string walker) => walker == "nello" && _s.WithNello ? Cast.Nello : walker;
    }

    /// <summary>Una chiacchiera già scritta.</summary>
    public sealed class Chat
    {
        public string Id, Where;
        public Line[] Lines;
        public Func<PhaseOneState, bool> If;

        public bool Fits(PhaseOneState s) => If == null || If(s);

        /// <summary>Le battute dette da chi c'è, con i passanti al posto dei segnaposto; null se manca qualcuno.</summary>
        public IReadOnlyList<Line> For(IReadOnlyList<string> present)
        {
            var roles = new Dictionary<string, string>();
            foreach (var l in Lines)
            {
                if (roles.ContainsKey(l.Who)) continue;
                var who = ChatterLines.IsAnyone(l.Who) ? present.FirstOrDefault(p => ChatterLines.Passersby.Contains(p) && !roles.ContainsValue(p)) : present.Contains(l.Who) ? l.Who : null;
                if (who == null) return null;
                roles[l.Who] = who;
            }
            return Lines.Select(l => new Line(roles[l.Who], l.Text)).ToList();
        }
    }
}
