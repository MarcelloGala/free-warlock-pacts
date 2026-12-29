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
        public const string Road = "strada", Town = "paese", Fire = "fuoco", Table = "tavola", Dream = "sogno", Pause = "sosta", Square = "piazza", Ruin = "rovina", Band = "banda";

        /// <summary>Uno dei posti qui sopra.</summary>
        public string Where = Pause;
        /// <summary>Chi può parlare, per nome di <see cref="Cast"/> o di abitante.</summary>
        public IReadOnlyList<string> Present = new string[0];
        /// <summary>Dove sono, in una frase, per chi scrive le battute nuove.</summary>
        public string Place = "";
        /// <summary>Falso nei momenti troppo delicati per battute scritte al volo.</summary>
        public bool Free = true;
    }

    /// <summary>Una chiacchiera pronta da dire: di cosa parlano, e le battute. Chi borbotta da solo non ha un argomento.</summary>
    public sealed class Chitchat
    {
        public string Topic = "";
        public IReadOnlyList<Line> Lines;
        public IReadOnlyList<string> Who => Lines.Select(l => l.Who).Distinct().ToList();
    }

    /// <summary>
    /// Le chiacchiere dei fumetti: quelle già scritte (<see cref="ChatterLines"/>) e quelle del narratore integrato. Non cambiano niente nella partita.
    /// Al narratore si dicono i fatti veri; quello che risponde si controlla riga per riga, e se non va bene si usa una battuta già scritta.
    /// </summary>
    public sealed class Chatter
    {
        /// <summary>Quante battute dura un discorso tra due o più; quante al massimo se uno parla da solo; e lettere in una battuta.</summary>
        public const int MinLines = 7, MaxLines = 10, MaxAlone = 3, MaxLength = 130;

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
        public Chitchat Next(ChatSpot spot)
        {
            var all = ChatterLines.All.Where(c => c.Where == spot.Where && c.Fits(_s)).Select(c => (chat: c, lines: c.For(spot.Present))).Where(o => o.lines != null).ToList();
            if (all.Count == 0) return null;
            // Chi è in compagnia parla con qualcuno: borbotta solo se non ha niente da dirgli.
            if (all.Any(o => o.chat.Together)) all.RemoveAll(o => !o.chat.Together);
            var fresh = all.Where(o => !_s.said.Contains(o.chat.Id)).ToList();
            if (fresh.Count == 0)
            {
                // Le ha dette tutte: si dimenticano, tranne le ultime sentite.
                var recent = _s.said.Skip(Math.Max(0, _s.said.Count - Math.Min(8, all.Count - 1))).ToList();
                _s.said.RemoveAll(id => !recent.Contains(id) && all.Any(o => o.chat.Id == id));
                fresh = all.Where(o => !recent.Contains(o.chat.Id)).ToList();
                if (fresh.Count == 0) fresh = all;
            }
            var (chat, lines) = _random.Pick(fresh);
            _s.said.Remove(chat.Id);
            _s.said.Add(chat.Id);
            return new Chitchat { Topic = chat.Topic, Lines = lines };
        }

        // ---------------------------------------------------------------- si cambia discorso

        private static readonly string[] Turns = { "Ah, un’altra cosa.", "Cambiamo discorso.", "Senti, piuttosto.", "Tutt’altra cosa." };
        private static readonly Dictionary<string, string[]> OwnTurns = new Dictionary<string, string[]>
        {
            [Cast.Fosco] = new[] { "Intanto pensavo a un’altra cosa.", "Questo non c’entra niente.", "Ah, un’altra cosa." },
            [Cast.Ottavia] = new[] { "Cambio discorso.", "Basta così. Altra cosa.", "Senti, piuttosto." },
            [Cast.Nello] = new[] { "Posso cambiare argomento?", "Ah! Tutt’altra cosa.", "Questo non c’entra, però lo dico." }
        };
        private IReadOnlyList<string> _last = new string[0];
        private string _turn;

        /// <summary>
        /// Comincia questa chiacchiera. Se qualcuno di loro parlava d'altro poco fa, la prima battuta dice che si cambia discorso.
        /// </summary>
        public Chitchat Start(Chitchat chat)
        {
            var who = chat.Who;
            var turns = who.Count > 1 && who.Any(_last.Contains);
            _last = who.Count > 1 ? who : _last;
            if (!turns) return chat;
            var first = chat.Lines[0];
            _turn = _random.Pick((OwnTurns.TryGetValue(first.Who, out var own) ? own : Turns).Where(t => t != _turn).ToList());
            return new Chitchat { Topic = chat.Topic, Lines = chat.Lines.Skip(1).Prepend(new Line(first.Who, _turn + " " + first.Text)).ToList() };
        }

        /// <summary>È cambiata la scena, o si è parlato di cose serie: il discorso di prima non conta più.</summary>
        public void Forget() => _last = new string[0];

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
            // Di chi è arrivato dopo il narratore non sa niente: per lui parlano solo le chiacchiere già scritte.
            var who = spot.Present.Where(w => ChatterLines.Voices.ContainsKey(w) && !Cast.Replaced(w)).Take(3).ToList();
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
            var tone = ChatterLines.All.Where(c => c.Where == spot.Where && c.Fits(_s)).Select(c => c.For(who)).Where(l => l != null && l.Select(x => x.Who).Distinct().Count() > 1 == who.Count > 1).ToList();
            var examples = new List<string>();
            while (tone.Count > 0 && examples.Count < (who.Count > 1 ? 3 : 5))
            {
                var one = _random.Pick(tone);
                tone.Remove(one);
                examples.Add(string.Join("\n", one.Select(l => $"{ChatterLines.Voices[l.Who].name}: {l.Text}")));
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
        /// racconta azioni, ripete, non si chiamano mai per nome, o in compagnia sono meno di <see cref="MinLines"/> battute.
        /// </summary>
        /// <param name="topic">Di cosa gli si era chiesto di parlare.</param>
        public Chitchat Read(string text, ChatSpot spot, string topic = "")
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var together = spot.Present.Count > 1;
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
                // I modelli piccoli a volte si incantano su una frase: fin lì può andare bene, da lì in poi no.
                if (together && lines.Any(l => Alike(l.Text, said))) break;
                lines.Add(new Line(who, said));
                if (lines.Count == (together ? MaxLines : MaxAlone)) break;
            }
            if (lines.Count == 0 || lines.Select(l => l.Text).Distinct().Count() < lines.Count) return null;
            // Un "Sì, Ottavia" può tornare; un discorso intero no.
            var old = lines.Count(l => _written.Contains(l.Text) || ChatterLines.IsWritten(l.Text));
            if (old > 1 || old > 0 && (!together || _written.Contains(lines[0].Text) || ChatterLines.IsWritten(lines[0].Text))) return null;
            if (together)
            {
                if (lines.Count < MinLines || lines.Select(l => l.Who).Distinct().Count() < 2) return null;
                if (!lines.Any(l => spot.Present.Any(p => p != l.Who && Named(l.Text, ChatterLines.Voices[p].name)))) return null;
            }
            foreach (var l in lines)
            {
                _written.Enqueue(l.Text);
                if (_written.Count > 120) _written.Dequeue();
            }
            return new Chitchat { Topic = topic.Length == 0 ? "" : char.ToUpper(topic[0]) + topic.Substring(1), Lines = lines };
        }

        /// <summary>Dicono la stessa cosa con quasi le stesse parole. Due risposte cortissime uguali ci possono stare.</summary>
        private static bool Alike(string a, string b)
        {
            HashSet<string> Words(string t) => new HashSet<string>(Regex.Split(t.ToLowerInvariant(), @"\P{L}+").Where(w => w.Length > 1 && !ChatterLines.Voices.Values.Any(v => v.name.ToLowerInvariant() == w)));
            HashSet<string> x = Words(a), y = Words(b);
            if (Math.Min(x.Count, y.Count) < 2) return a == b;
            return x.Intersect(y).Count() >= 0.6f * x.Union(y).Count();
        }

        /// <summary>In questa frase c'è questo nome, intero.</summary>
        internal static bool Named(string text, string name)
        {
            for (var at = 0; (at = text.IndexOf(name, at, StringComparison.OrdinalIgnoreCase)) >= 0; at++)
                if ((at == 0 || !char.IsLetter(text[at - 1])) && (at + name.Length == text.Length || !char.IsLetter(text[at + name.Length]))) return true;
            return false;
        }

        // ---------------------------------------------------------------- posti

        /// <summary>Per quanti secondi resta un fumetto: il tempo di leggerlo con calma.</summary>
        public static float Seconds(string text) => Math.Min(7, 1.7f + text.Length * 0.052f);

        /// <summary>Il posto di un dialogo che sta per cominciare. Nei momenti in cui non si conoscono, o c'è un pericolo, il narratore tace.</summary>
        public static ChatSpot Before(PhaseOneState s, string place, bool evening, IReadOnlyList<string> present)
        {
            var spot = new ChatSpot { Present = present };
            switch (CityMap.KindOf(place))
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
        /// Chi, tra quelli che si vedono in paese, può parlare adesso: due vicini nello stesso posto che hanno qualcosa da dirsi, oppure uno da solo.
        /// </summary>
        /// <param name="free">Chi si vede e non sta già parlando.</param>
        /// <param name="stays">Può fermarsi per tutto il discorso.</param>
        public ChatSpot InTown(TownState town, Func<Walker, bool> free, Func<Walker, bool> stays = null)
        {
            var people = town.people.Where(p => ChatterLines.Voices.ContainsKey(Voice(p.id)) && free(p)).ToList();
            if (people.Count == 0) return null;
            var pairs = new List<Walker[]>();
            var chatty = people.Where(p => stays == null || stays(p)).ToList();
            for (var i = 0; i < chatty.Count; i++)
            for (var j = i + 1; j < chatty.Count; j++)
                if (chatty[i].room == chatty[j].room && chatty[i].At.To(chatty[j].At) < Earshot) pairs.Add(_random.Chance(0.5) ? new[] { chatty[i], chatty[j] } : new[] { chatty[j], chatty[i] });
            // Prima chi ha ancora qualcosa di nuovo da dirsi.
            pairs.RemoveAll(p => !CanTalk(p, false));
            if (pairs.Any(p => CanTalk(p, true))) pairs.RemoveAll(p => !CanTalk(p, true));
            var who = pairs.Count > 0 && _random.Chance(0.85) ? _random.Pick(pairs) : new[] { _random.Pick(people) };
            var room = who[0].room;
            return new ChatSpot
            {
                Where = ChatSpot.Town, Present = who.Select(p => Voice(p.id)).ToList(),
                Place = (room.Length > 0 ? $"A Gormash, un paese di orchi, {TownRooms.Find(room).Where}" : "Per le strade di Gormash, un paese di orchi") + (town.hour >= 17.4f ? ", verso sera" : town.hour < 12 ? ", di mattina" : ", di giorno")
            };
        }

        private bool CanTalk(Walker[] pair, bool fresh)
        {
            var who = pair.Select(p => Voice(p.id)).ToList();
            return ChatterLines.All.Any(c => c.Where == ChatSpot.Town && c.Together && c.Fits(_s) && !(fresh && _s.said.Contains(c.Id)) && c.For(who) != null);
        }

        /// <summary>Nello in paese ha due nomi: quello da sconosciuto, e quello da compagno.</summary>
        public string Voice(string walker) => walker == "nello" && _s.WithNello ? Cast.Nello : walker;
    }

    /// <summary>Una chiacchiera già scritta.</summary>
    public sealed class Chat
    {
        public string Id, Where, Topic = "";
        public Line[] Lines;
        public Func<PhaseOneState, bool> If;

        public bool Fits(PhaseOneState s) => If == null || If(s);
        /// <summary>Parlano in due o più.</summary>
        public bool Together => Lines.Any(l => l.Who != Lines[0].Who);

        /// <summary>Le battute dette da chi c'è, con i passanti al posto dei segnaposto; null se manca qualcuno.</summary>
        public IReadOnlyList<Line> For(IReadOnlyList<string> present)
        {
            var roles = new Dictionary<string, string>();
            // Prima chi ha un nome, poi i passanti con chi resta.
            foreach (var role in Lines.Select(l => l.Who).Distinct().OrderBy(ChatterLines.IsAnyone))
            {
                var who = ChatterLines.IsAnyone(role) ? present.FirstOrDefault(p => ChatterLines.Passersby.Contains(p) && !roles.ContainsValue(p) && !Mentions(p)) : present.Contains(role) ? role : null;
                if (who == null) return null;
                roles[role] = who;
            }
            return Lines.Select(l => new Line(roles[l.Who], Called(l.Text, roles))).ToList();

            // Nessuno parla di sé come se fosse un altro.
            bool Mentions(string who) => Lines.Any(l => Chatter.Named(l.Text, ChatterLines.Voices[who].name));
        }

        /// <summary>I passanti si chiamano con il loro mestiere: {uno}, o {uno+} a inizio frase.</summary>
        private static string Called(string text, Dictionary<string, string> roles)
        {
            foreach (var r in roles.Where(r => ChatterLines.IsAnyone(r.Key)))
            {
                var name = ChatterLines.Voices[r.Value].name;
                text = text.Replace("{" + r.Key + "}", name.ToLowerInvariant()).Replace("{" + r.Key + "+}", name);
            }
            return text;
        }
    }
}
