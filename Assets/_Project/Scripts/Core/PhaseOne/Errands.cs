using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// La bacheca: quali fogli ci sono, e chi decide. Votano a punti, ognuno con il suo carattere: Fosco vuole il meno pericoloso, Ottavia chi paga
    /// e dove serve una spada, Nello chi ha bisogno. Il giocatore può pesare solo la notte prima, nel sogno di Fosco. I numeri non si vedono mai:
    /// si sentono i motivi.
    /// </summary>
    public static class Errands
    {
        private const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, M = Cast.Tessitrice, Tale = "";

        /// <summary>Quelli scritti a mano: sono loro a portare i fili di Gormash.</summary>
        public static readonly Errand[] All = { new StolenCart(), new ShrineLights(), new MissingBoy() };
        /// <summary>Nessun foglio: si riparte. Si può votare solo quando girano il mondo.</summary>
        public const string Leave = "via";

        private static Errand Get(PhaseOneState s, string id) => Array.Find(All, e => e.Id == id) ?? (Quests.Find(s, id) is { } q ? Story.Of(q) : null);
        /// <summary>Il lavoro in corso, o l'ultimo fatto; null se non hanno ancora preso un foglio.</summary>
        public static Errand Of(PhaseOneState s) => Get(s, s.errand);

        /// <summary>Con tre fili il capo di Gormash li manda a chiamare.</summary>
        internal static bool ChiefCalls(PhaseOneState s) => !s.InWorld && s.threads.Count >= Relic.Threads && !s.Has(Relic.Finished);

        /// <summary>Quello che si può scegliere: i fogli della seta appesi finora, quelli qualunque, la chiamata del capo; oppure ripartire.</summary>
        public static List<string> Open(PhaseOneState s)
        {
            var all = Quests.Waiting(s).Concat(Quests.Here(s).Select(q => q.id)).ToList();
            if (ChiefCalls(s)) all.Add(Relic.Name);
            if (s.InWorld) all.Add(Leave);
            return all;
        }

        private const string Said = "bacheca-detto-", Own = "bacheca-suo";

        /// <summary>I sussurri di una notte valgono per la mattina dopo.</summary>
        public static void Clear(PhaseOneState s)
        {
            s.facts.RemoveAll(f => f.StartsWith("bacheca-", StringComparison.Ordinal));
            s.errand = "";
        }

        private static string Told(PhaseOneState s, List<string> open) => open.FirstOrDefault(id => s.Has(Said + id));

        // ---------------------------------------------------------------- i punti

        /// <summary>Quanto pesa un sussurro su Fosco, che è uno su tre. A chi non ti dà più retta fa l'effetto contrario.</summary>
        private const int Whisper = 3;
        /// <summary>Il foglio del capo da soli non lo toccherebbero: lì la voce della patrona conta il doppio.</summary>
        private const int Urged = 6;
        /// <summary>Con meno monete di così a testa, Ottavia guarda solo la paga.</summary>
        private const int Poor = 10;

        private static IEnumerable<string> Voters(PhaseOneState s) => s.WithNello ? new[] { F, O, N } : new[] { F, O };

        /// <summary>Un foglio che resta lì attira sempre di più.</summary>
        private static int Patience(PhaseOneState s, int since) => Math.Max(0, Math.Min(4, (s.day - since) / 2));

        /// <summary>Quanto <paramref name="who"/> vuole prendere questo foglio.</summary>
        internal static int Wants(PhaseOneState s, string who, string id)
        {
            var points = who == F && s.Has(Said + id) ? (id == Relic.Name ? Urged : Whisper) * (s.devotion >= -1 ? 1 : -1) : 0;
            if (id == Leave) return points + (who == O ? s.world.jobs > 0 ? 2 : -1 : who == F ? -1 : 0);
            if (id == Relic.Name) return points + (who == F ? -2 : who == O ? 2 : -1) + (who == O ? Patience(s, s.calledOn) : 0) + (All.All(e => s.threads.Contains(e.Id)) ? 1 : 0);
            var e = Get(s, id);
            var g = e.Grade(s);
            points += Math.Sign(Quests.RegardOf(s, e.Giver));
            if (!id.StartsWith(Quests.Prefix, StringComparison.Ordinal) && who == O) points += Patience(s, s.postedOn);
            if (who == F) return points + (g == Danger.Grade.Easy ? 1 : g == Danger.Grade.Medium ? 0 : g == Danger.Grade.Hard ? -1 : -3) - e.Fear;
            if (who == N) return points + e.Heart + (e.Holy ? 1 : 0) - (g == Danger.Grade.Impossible ? 2 : 0);
            return points + e.Pay - 1 + (g == Danger.Grade.Easy ? 0 : g == Danger.Grade.Impossible ? -2 : 1) + (e.Pay >= 2 && s.KitOf(O).coins < Poor ? 1 : 0);
        }

        /// <summary>Quello che vorrebbe se decidesse da solo.</summary>
        private static string Best(PhaseOneState s, List<string> open, string who) => open.OrderByDescending(id => Wants(s, who, id)).First();

        /// <summary>
        /// Che foglio staccano, e lo decidono loro: vince quello che nell'insieme vogliono di più. Se due valgono uguale si fidano di Fosco quando gli
        /// vogliono bene, se no sceglie Ottavia.
        /// </summary>
        public static void Settle(PhaseOneState s)
        {
            if (s.errand.Length > 0) return;
            var open = Open(s);
            var trusted = s.bond + s.nello >= 0 ? F : O;
            s.errand = open.OrderByDescending(id => Voters(s).Sum(who => Wants(s, who, id))).ThenByDescending(id => Wants(s, trusted, id)).First();
        }

        // ---------------------------------------------------------------- la notte prima

        private static string TitleOf(PhaseOneState s, string id) => id == Leave ? "ripartire" : id == Relic.Name ? "la chiamata del capo" : $"«{Get(s, id).Title}»";

        /// <summary>La notte prima: i fogli arrivano in sogno, ed è l'unico momento in cui si può pesare sulla scelta.</summary>
        public static List<Line> Night(PhaseOneState s)
        {
            var open = Open(s);
            var sheets = open.Where(id => id != Relic.Name && id != Leave).ToList();
            var chief = open.Contains(Relic.Name);
            var answer = s.devotion >= -1 ? "Lo dirò agli altri come se l’avessi pensato io." : "Lo sento. Non vuol dire che lo ascolto.";
            var dreams = new List<Choice>
            {
                new Choice
                {
                    Text = "«Dormi, tesoro. Domani scegliete voi.»", Kind = "Lascialo dormire", Devotion = 1, Fact = Own,
                    Then = new[] { new Line(F, "Davvero? E se scegliamo male?"), new Line(M, "Allora sarà un errore vostro. Di solito sono i più belli.") }
                }
            };
            foreach (var id in open)
                dreams.Add(new Choice
                {
                    Text = Nudge(s, id), Kind = "Suggerisci " + TitleOf(s, id), Fact = Said + id, Note = $"In sogno gli hai suggerito {TitleOf(s, id)}", Then = new[] { new Line(F, answer) }
                });
            var l = new List<Line> { new Line(Tale, sheets.Count == 0 ? "Nel sogno la bacheca è appesa alla tela, ed è vuota." : sheets.Count == 1 ? "Nel sogno c’è un foglio solo, appeso alla tela." : "Nel sogno i fogli della bacheca sono appesi alla tela, e si muovono piano.") };
            foreach (var id in sheets)
            {
                var e = Get(s, id);
                l.Add(new Line(Tale, $"«{e.Title}». {e.Sheet} Per loro è {Danger.Text(e.Grade(s))}."));
            }
            if (chief) l.Add(new Line(Tale, "Più in alto ce n’è uno piccolo, con una testa di toro. Quello sta fermo. È inchiodato."));
            l.Add(new Line(F, s.quests.Count(q => q.done) == 0 && s.threads.Count < 3 ? "È la bacheca. Perché la bacheca è qui?" : "Ancora la bacheca. Sogno il lavoro."));
            if (chief) l.Add(new Line(M, "Il capo vuole vederti, piccolo mio. Dopo di lui i miei fili non li raccoglie più nessuno: scegli bene quando."));
            l.Add(new Line(M, "Da svegli votate voi, caro. Io posso solo parlarti adesso.", dreams.ToArray()));
            return Dialogues.Chain(s, l.ToArray());
        }

        private static string Nudge(PhaseOneState s, string id)
        {
            if (id == Leave) return "«La strada, caro. Qui comincio ad annoiarmi.»";
            if (id == Relic.Name) return "«Va’ dal capo, caro. Uno così non chiama due volte.»";
            if (id == StolenCart.Name) return "«Il carro, caro. Chi conosce le strade conosce tutti.»";
            if (id == ShrineLights.Name) return "«Le luci. Quel posto una volta era quasi mio.»";
            if (id == MissingBoy.Name) return "«Il garzone, piccolo mio. I ragazzi in debito crescono bene.»";
            switch (((Story)Get(s, id)).Fact)
            {
                case Fact.Missing: return "«Chi si è perso, tesoro. Chi viene ritrovato non dimentica la voce.»";
                case Fact.Beast: return "«La bestia, caro. Voglio sapere di cosa ha paura.»";
                case Fact.Stolen: return "«Il furto. Dietro a un ladro c’è sempre una storia, e io ho fame.»";
                default: return "«Quel posto che fa paura a tutti. Di solito è lì che mi trovo bene.»";
            }
        }

        // ---------------------------------------------------------------- la mattina

        /// <summary>La mattina: ognuno dice la sua e si vota. Il giocatore guarda.</summary>
        public static List<Line> Board(PhaseOneState s)
        {
            Settle(s);
            var open = Open(s);
            var l = new List<Line>();
            foreach (var q in s.quests.Where(q => q.missed && q.town == Quests.Town(s)))
            {
                l.Add(new Line(Tale, $"Un foglio non c’è più. {Story.Of(q).TooLate}"));
                l.Add(s.WithNello ? new Line(N, "L’avevamo letto. Tutti e tre.") : new Line(O, "L’avevamo letto. Tutti e due."));
            }
            var sheets = open.Count(id => id != Relic.Name && id != Leave);
            l.Add(new Line(Tale, sheets == 0 ? $"{Clock.Moment(s.Hour)} in bacheca non c’è niente per loro." : sheets == 1 ? $"{Clock.Moment(s.Hour)} in bacheca c’è un foglio solo." : $"{Clock.Moment(s.Hour)} in bacheca ci sono {(sheets == 2 ? "due" : "tre")} fogli, e gente che fa finta di non leggerli."));
            if (open.Contains(Relic.Name)) l.Add(new Line(Tale, "Più in alto c’è un foglio piccolo, inchiodato, con una testa di toro. «Il capo vuole vedere i tre stranieri. Presto»."));
            if (open.Count == 1)
            {
                l.Add(new Line(O, open[0] == Relic.Name ? "Il capo. Era ora. Quello paga in monete, non in cavoli." : open[0] == Leave ? "Allora si riparte. Il pane lo prendo io." : "Questo è facile. Ce n’è uno."));
                l.Add(new Line(F, "Potremmo votare lo stesso. Per abitudine."));
                return l;
            }
            string hers = Best(s, open, O), his = s.WithNello ? Best(s, open, N) : null, mine = Best(s, open, F);
            l.Add(new Line(O, Her(s, hers)));
            if (his != null) l.Add(new Line(N, his == hers ? "Sono d’accordo con Ottavia. Capita, e mi fa sempre piacere." : His(s, his)));
            var said = Told(s, open);
            if (said != null && s.devotion < -1) l.Add(new Line(F, "Stanotte mi è venuta in mente una cosa. Quindi facciamo il contrario."));
            l.Add(new Line(F, mine == said ? $"Io dico {Short(s, mine)}. Stanotte l’ho sognato, e nel sogno sembrava una mia idea." : mine == hers || mine == his ? $"Anch’io direi {Short(s, mine)}. {Mine(s, mine)}" : $"Io dico {Short(s, mine)}. {Mine(s, mine)}"));
            l.AddRange(Verdict(s, hers, his, mine));
            return l;
        }

        private static string Short(PhaseOneState s, string id) => id == Leave ? "di ripartire" : id == Relic.Name ? "il capo" : id == StolenCart.Name ? "il carro" : id == ShrineLights.Name ? "le luci" : id == MissingBoy.Name ? "il garzone" : TitleOf(s, id);

        /// <summary>Uno dei modi di dire la stessa cosa: dipende dal foglio, così rileggendo non cambia.</summary>
        private static string Either(string id, string one, string other) => id.Sum(c => c) % 2 == 0 ? one : other;

        private static string Her(PhaseOneState s, string id)
        {
            if (id == Leave) return "Io voto la strada. Qui ormai mi salutano per nome, e poi mi chiedono favori.";
            if (id == Relic.Name) return "Dal capo. Chi comanda paga meglio di chi obbedisce.";
            if (id == StolenCart.Name) return "Il carro. I mercanti pagano, e pagano subito.";
            if (id == MissingBoy.Name) return "Il garzone. Il fabbro è orgoglioso: se chiede aiuto, paga bene.";
            var e = Get(s, id);
            var g = e.Grade(s);
            var name = Up(Short(s, id));
            if (e.Pay >= 3) return $"{name}. {Either(id, "Quello paga. L’ho visto pagare.", "Guardate la cifra. Poi guardate le nostre scarpe.")}";
            if (g == Danger.Grade.Medium || g == Danger.Grade.Hard) return $"{name}. {Either(id, "Lì serve una spada, e io ne ho una.", "Gli altri li può fare chiunque. Questo no.")}";
            return $"{name}. {Either(id, "Un lavoro è un lavoro. Ne ho fatti di peggiori, e pagavano meno.", "Si va, si torna, si mangia. In quest’ordine.")}";
        }

        private static string His(PhaseOneState s, string id)
        {
            if (id == Leave) return "La strada. Qui stanno tutti abbastanza bene. Ho controllato.";
            if (id == Relic.Name) return "Il capo. Se uno così chiede aiuto, deve sentirsi molto solo.";
            if (id == ShrineLights.Name) return "Le luci. Se in quel santuario c’è qualcuno, è solo da molto tempo.";
            if (id == MissingBoy.Name) return "Il garzone. Avrà quindici anni. Le monete non si perdono nei boschi.";
            var e = Get(s, id);
            var name = Up(Short(s, id));
            if (e.Heart >= 2) return $"{name}. {Either(id, "C’è qualcuno che stanotte non ha dormito, a casa sua.", "Le monete aspettano. Le persone no.")}";
            return $"{name}. {Either(id, "Chi ha scritto il foglio ha premuto forte. Si vede dal retro.", "Mi sembra quello scritto con più paura.")}";
        }

        private static string Mine(PhaseOneState s, string id)
        {
            if (id == Leave) return "Chi si muove è più difficile da trovare.";
            if (id == Relic.Name) return "Prima ci andiamo, prima smetto di pensarci.";
            if (id == StolenCart.Name) return "I goblin almeno so che faccia hanno.";
            if (id == ShrineLights.Name) return "Di notte. Al santuario. L’ho detto io? L’ho detto io.";
            if (id == MissingBoy.Name) return "Nessuno è mai stato ucciso da un garzone.";
            return Get(s, id).Grade(s) == Danger.Grade.Easy ? Either(id, "Sembra quello in cui si muore di meno.", "È vicino, ed è breve. Come vorrei fosse tutto.") : Either(id, "Gli altri mi fanno più paura. Non è che questo non me ne faccia.", "Non mi piace. Però è quello che mi dispiace di meno.");
        }

        private static IEnumerable<Line> Verdict(PhaseOneState s, string hers, string his, string mine)
        {
            var won = s.errand;
            var votes = new[] { hers, his, mine }.Count(v => v == won);
            var all = s.WithNello ? 3 : 2;
            if (votes == all) yield return new Line(O, all == 3 ? "Tre su tre. Non fateci l’abitudine." : "Due su due. Non farci l’abitudine.");
            else if (votes == 2) yield return new Line(won == his ? N : O, won == his ? "Due su tre. Grazie. Porto le bende. Le porto sempre." : "Due su tre. Mangiate, che si parte.");
            else if (won == hers) yield return new Line(O, $"Non siamo d’accordo. Allora decido io, che sono quella che vi porta a casa. {Up(Short(s, won))}.");
            else if (won == his) yield return new Line(O, "Non siamo d’accordo. Però Nello ha fatto quella faccia, e con quella faccia non si discute.");
            else if (won == mine) yield return new Line(O, "Non siamo d’accordo. Va bene, ci fidiamo di Fosco. Ma le monete le conto io.");
            else yield return new Line(O, $"Nessuno molla. Allora {Short(s, won)}: non è il preferito di nessuno, e non fa arrabbiare nessuno.");
            yield return new Line(Tale, won == Leave ? "Passano la giornata a chiedere delle strade." : won == Relic.Name ? "Ottavia stacca il foglio con la testa di toro. Il chiodo resta lì." : $"Staccano il foglio {TitleOf(s, won)}.");
        }

        private static string Up(string text)
        {
            var at = text[0] == '«' ? 1 : 0;
            return text.Substring(0, at) + char.ToUpper(text[at]) + text.Substring(at + 1);
        }
    }
}
