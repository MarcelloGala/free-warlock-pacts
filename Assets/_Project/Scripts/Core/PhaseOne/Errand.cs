using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un lavoro grosso preso dalla bacheca: chi lo chiede, dove si va, cosa sembra e cosa è davvero. Tutti hanno lo stesso passo (le tracce,
    /// il bivio, a volte uno scontro, il ritorno) e danno un filo di Gormash; le parole e i finali sono di ognuno.
    /// </summary>
    public abstract class Errand
    {
        protected const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, Tale = "";
        public const int Reward = 2;
        /// <summary>L'esperienza di chi la porta a termine.</summary>
        public const int Xp = 800;

        /// <summary>Come si salva, e il nome che ha sul foglio.</summary>
        public abstract string Id { get; }
        public abstract string Title { get; }
        /// <summary>Il foglio in bacheca, e come se ne parla nel diario finché è in corso.</summary>
        public abstract string Sheet { get; }
        /// <summary>Chi lo chiede, e dove lo si ritrova a lavoro finito (<see cref="TownPlace.Id"/>).</summary>
        public abstract string Giver { get; }
        public abstract string Door { get; }
        /// <summary>Il luogo 3D, e le sue misure.</summary>
        public abstract string Place { get; }
        public abstract Arena Arena { get; }
        /// <summary>Ci si va di notte; oppure ci si va di giorno, ma chi si mette in mezzo arriva al tramonto.</summary>
        public virtual bool ByNight => false;
        public virtual bool Dusk => false;
        /// <summary>La tappa in cui si cammina sulla mappa per arrivarci; null se è a due passi dal paese.</summary>
        public virtual string Walk => null;
        /// <summary>Un oggetto del luogo che si vede solo in questo lavoro.</summary>
        public virtual string Prop => null;

        /// <summary>Cosa dicono arrivando: prima uno dei compagni, poi Fosco.</summary>
        public abstract (string who, string text, string fosco) Arriving { get; }
        /// <summary>Cosa dice Fosco quando comincia lo scontro, e se lo vince.</summary>
        public abstract (string opening, string ending) Words(PhaseOneState s);

        /// <summary>Dove sono le tracce, e dove si mettono al bivio.</summary>
        public virtual Spot TraceAt => new Spot(-18, 1.5f);
        public virtual Spot FoscoAt => new Spot(-5, 0.6f);
        public virtual Spot OttaviaAt => new Spot(-2.6f, 1.2f);
        public virtual Spot NelloAt => new Spot(-4.4f, 2.7f);
        /// <summary>Dove si mettono attorno a lui quando è tutto finito, contando da dove sta.</summary>
        public virtual (Spot fosco, Spot ottavia, Spot nello) Around => (new Spot(-1.8f, 0.5f), new Spot(-3.1f, 1.1f), new Spot(1.2f, 0));
        /// <summary>Chi trovano al bivio, e dove.</summary>
        public abstract string Found { get; }
        public abstract Spot FoundAt { get; }

        public abstract List<Line> Approach(PhaseOneState s);
        public abstract List<Line> Decide(PhaseOneState s);
        public abstract Line[] Before(PhaseOneState s);
        public abstract List<Line> After(PhaseOneState s);
        protected abstract IEnumerable<Line> Ending(PhaseOneState s);
        public abstract string Outcome(PhaseOneState s);

        /// <summary>Chi c'è da combattere, già al suo posto; può esserci anche qualcuno dalla parte di Fosco.</summary>
        public abstract List<Fighter> Others(PhaseOneState s);
        /// <summary>Come si risolve senza combattere.</summary>
        public abstract bool Peaceful(PhaseOneState s);
        /// <summary>Chi si è trovato è ancora lì, a cose fatte.</summary>
        public virtual bool Stays(PhaseOneState s) => true;
        /// <summary>Torna in paese con loro.</summary>
        public abstract bool Returns(PhaseOneState s);

        // ---------------------------------------------------------------- il bivio

        /// <summary>La patrona ha suggerito il finale numero <paramref name="end"/>.</summary>
        protected string Said(int end) => $"{Id}-detto-{end}";
        /// <summary>L'ha imposto: con la paura o con una bugia funziona sempre.</summary>
        protected string Forced(int end) => $"{Id}-imposto-{end}";
        protected string SaidOwn => Id + "-voto-suo";
        private string Ended(int end) => $"{Id}-fine-{end}";
        public string Lost => Id + "-persa";

        private const int Endings = 3;

        /// <summary>Cosa fa Fosco se lo lasci scegliere, o se non ti dà più retta.</summary>
        protected abstract int Own(PhaseOneState s);
        /// <summary>Come cambiano i rapporti con questo finale.</summary>
        protected abstract void Settled(PhaseOneState s, int end);

        /// <summary>Com'è finita (0, 1, 2), o -1 prima del bivio.</summary>
        public int End(PhaseOneState s)
        {
            for (var i = 0; i < Endings; i++)
                if (s.Has(Ended(i))) return i;
            return -1;
        }

        /// <summary>Il giocatore ha parlato: si decide una volta sola.</summary>
        internal void Settle(PhaseOneState s)
        {
            if (End(s) >= 0) return;
            var end = Own(s);
            for (var i = 0; i < Endings; i++)
                if (s.Has(Forced(i)) || s.Has(Said(i)) && s.devotion >= -1) end = i;
            s.Remember(Ended(end));
            Settled(s, end);
        }

        /// <summary>Gli hai detto una cosa e ne ha fatta un'altra.</summary>
        protected bool Ignored(PhaseOneState s) => Enumerable.Range(0, Endings).Any(i => s.Has(Said(i)) && End(s) != i);

        // ---------------------------------------------------------------- scontro e ritorno

        public List<Fighter> Fighters(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), FoscoAt), PhaseOneState.Put(s.Ottavia(), OttaviaAt), PhaseOneState.Put(s.Nello(), NelloAt) };
            all.AddRange(Others(s));
            return all;
        }

        /// <summary>Il ritorno in paese, fino al filo nuovo.</summary>
        public List<Line> Home(PhaseOneState s)
        {
            var l = Ending(s).ToList();
            // Il filo di questo lavoro arriva alla fine del discorso, ma se si ricarica subito dopo è già contato.
            var count = s.threads.Count + (s.threads.Contains(Id) ? 0 : 1);
            l.Add(new Line(Tale, count == 3 ? "Hai il terzo filo di Gormash. Da stasera il capo del paese chiede in giro chi è quell’uomo pallido."
                : count == 4 ? "Hai il quarto filo di Gormash. In paese ormai Fosco lo salutano prima che saluti lui."
                : "Hai tutti e cinque i fili di Gormash. Non è ancora tuo. Però trema quando lo tocchi."));
            l.Add(new Line(M, count == 3 ? "Tre, tesoro. Con tre fili una cosa comincia a stare su da sola." : count == 4 ? "Quattro. Adesso senti come tira?" : "Cinque, piccolo mio. Come le dita di una mano. Chiudila."));
            return l;
        }

        /// <summary>Il lavoro è finito: filo, Potere ed esperienza.</summary>
        public void Finish(PhaseOneState s)
        {
            if (s.threads.Contains(Id)) return;
            s.threads.Add(Id);
            s.power += Reward;
            s.Learn(Xp);
        }

        /// <summary>I nemici crescono con Fosco: dal livello 4 sono più duri.</summary>
        protected static int Tougher(PhaseOneState s, int hp) => s.level >= 4 ? (int)(hp * 1.35f) : hp;

        protected static Fighter Foe(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }
    }

    /// <summary>La bacheca di Gormash con i lavori grossi: chi vuole cosa, e chi decide.</summary>
    public static class Errands
    {
        public static readonly Errand[] All = { new StolenCart(), new ShrineLights(), new MissingBoy() };

        public static Errand Find(string id) => Array.Find(All, e => e.Id == id);
        /// <summary>Il lavoro in corso, o l'ultimo fatto; null se non hanno ancora preso un foglio.</summary>
        public static Errand Of(PhaseOneState s) => Find(s.errand);
        public static List<Errand> Left(PhaseOneState s) => All.Where(e => !s.threads.Contains(e.Id)).ToList();

        // Ottavia vuole chi paga, Nello chi ha bisogno, Fosco il meno pericoloso. Dal capo ci va volentieri solo lei.
        private static readonly string[] Hers = { Relic.Name, StolenCart.Name, MissingBoy.Name, ShrineLights.Name }, His = { ShrineLights.Name, MissingBoy.Name, StolenCart.Name, Relic.Name }, Mine = { MissingBoy.Name, StolenCart.Name, ShrineLights.Name, Relic.Name };
        private static string Best(List<string> open, string[] order) => order.First(open.Contains);

        /// <summary>Quello che si può scegliere: i fogli rimasti e, con tre fili, la chiamata del capo.</summary>
        public static List<string> Open(PhaseOneState s)
        {
            var all = Left(s).Select(e => e.Id).ToList();
            if (s.threads.Count >= Relic.Threads) all.Add(Relic.Name);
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

        /// <summary>Per cosa vota Fosco: per quello che gli è rimasto in testa dal sogno, o per altro se non ti dà più retta.</summary>
        private static string Wish(PhaseOneState s, List<string> open)
        {
            var said = Told(s, open);
            if (said == null) return Best(open, Mine);
            if (s.devotion >= -1 || open.Count == 1) return said;
            return Best(open.Where(id => id != said).ToList(), Hers);
        }

        /// <summary>
        /// Che foglio staccano, e lo decidono loro: due voti su tre bastano. Se ognuno ne vuole uno diverso, si fidano di Fosco quando gli vogliono
        /// bene, se no sceglie Ottavia.
        /// </summary>
        public static void Settle(PhaseOneState s)
        {
            if (s.errand.Length > 0) return;
            var open = Open(s);
            string hers = Best(open, Hers), his = Best(open, His), wish = Wish(s, open);
            s.errand = wish == hers || wish == his || s.bond + s.nello >= 0 ? wish : hers;
        }

        /// <summary>La notte prima: i fogli arrivano in sogno, ed è l'unico momento in cui si può pesare sulla scelta.</summary>
        public static List<Line> Night(PhaseOneState s)
        {
            const string f = Cast.Fosco, m = Cast.Tessitrice;
            var left = Left(s);
            var chief = s.threads.Count >= Relic.Threads;
            var dreams = new List<Choice>
            {
                new Choice
                {
                    Text = "«Dormi, tesoro. Domani scegliete voi.»", Kind = "Lascialo dormire", Devotion = 1, Fact = Own, Note = "La notte prima della bacheca lo hai lasciato dormire",
                    Then = new[] { new Line(f, "Davvero? E se scegliamo male?"), new Line(m, "Allora sarà un errore vostro. Di solito sono i più belli.") }
                }
            };
            var answer = s.devotion >= -1 ? "Lo dirò agli altri come se l’avessi pensato io." : "Lo sento. Non vuol dire che lo ascolto.";
            foreach (var e in left)
                dreams.Add(new Choice { Text = Nudge(e.Id), Kind = "Sussurro", Fact = Said + e.Id, Note = $"In sogno gli hai suggerito il foglio «{e.Title}»", Then = new[] { new Line(f, answer) } });
            if (chief) dreams.Add(new Choice { Text = "«Va’ dal capo, caro. Uno così non chiama due volte.»", Kind = "Sussurro", Fact = Said + Relic.Name, Note = "In sogno gli hai suggerito di andare dal capo", Then = new[] { new Line(f, answer) } });
            var l = new List<Line>
            {
                new Line("", left.Count == All.Length ? "Nel sogno i fogli sono già appesi, ma alla tela. Sono tre, e si muovono piano."
                    : left.Count == 1 ? "Nel sogno è rimasto un foglio solo, appeso alla tela." : "Nel sogno i fogli rimasti sono appesi alla tela. Sono due, e si muovono piano.")
            };
            if (chief) l.Add(new Line("", "Sopra ce n’è uno più piccolo, con una testa di toro. Quello sta fermo. È inchiodato."));
            l.Add(new Line(f, "È la bacheca. Perché la bacheca è qui?"));
            if (chief) l.Add(new Line(m, "Il capo vuole vederti, piccolo mio. Dopo di lui gli altri fogli non li prende più nessuno: scegli bene quando."));
            l.Add(new Line(m, "Di giorno votate voi, caro. Io posso solo parlarti adesso.", dreams.ToArray()));
            return Dialogues.Chain(s, l.ToArray());
        }

        /// <summary>La mattina: ognuno dice la sua e si vota. Il giocatore guarda.</summary>
        public static List<Line> Board(PhaseOneState s)
        {
            const string f = Cast.Fosco, o = Cast.Ottavia, n = Cast.Nello;
            Settle(s);
            var left = Left(s);
            var open = Open(s);
            var chief = open.Contains(Relic.Name);
            var l = new List<Line>
            {
                new Line("", left.Count == All.Length ? "La mattina dopo in bacheca ci sono tre fogli nuovi. Grandi, e scritti in fretta." : left.Count == 2 ? "In bacheca restano due fogli grandi. Uno ha già un angolo strappato."
                    : left.Count == 1 ? "In bacheca resta un foglio grande solo. Gli altri li avete staccati voi." : "In bacheca non c’è più niente da prendere. Avete staccato tutto voi.")
            };
            foreach (var e in left) l.Add(new Line("", $"«{e.Title}». {e.Sheet}"));
            if (chief) l.Add(new Line("", "Più in alto c’è un foglio piccolo, inchiodato, con una testa di toro. «Il capo vuole vedere i tre stranieri. Presto»."));
            if (open.Count == 1)
            {
                l.Add(new Line(o, chief ? "Il capo. Era ora. Quello paga in monete, non in cavoli." : "Questo è facile. Ce n’è uno."));
                l.Add(new Line(f, chief ? "«Presto» è scritto più grande del resto. Non mi piace quando è scritto più grande." : "Potremmo votare lo stesso. Per abitudine."));
                return l;
            }
            string hers = Best(open, Hers), his = Best(open, His), wish = Wish(s, open);
            l.Add(new Line(o, hers == Relic.Name ? "Dal capo. Chi comanda paga meglio di chi obbedisce." : hers == StolenCart.Name ? "Il carro. I mercanti pagano, e pagano subito." : "Il garzone. Il fabbro è orgoglioso: se chiede aiuto, paga bene."));
            l.Add(new Line(n, his == ShrineLights.Name ? "Le luci. Se in quel santuario c’è qualcuno, è solo da molto tempo." : his == MissingBoy.Name ? "Il garzone. Avrà quindici anni. Le monete non si perdono nei boschi." : "Il carro. Il capo può aspettare: è seduto."));
            l.Add(new Line(f, "Uno a uno. Mi guardate tutti e due. Perché mi guardate tutti e due?"));
            var said = Told(s, open);
            if (said != null && said != wish) l.Add(new Line(f, "Stanotte mi è venuta in mente una cosa. Quindi facciamo il contrario."));
            l.Add(new Line(f, wish == Relic.Name ? "Dal capo. Prima ci andiamo, prima smetto di pensarci." : wish == StolenCart.Name ? "Il carro. I goblin almeno so che faccia hanno." : wish == ShrineLights.Name ? "Le luci. Di notte. Al santuario. L’ho detto io? L’ho detto io." : "Il garzone. Nessuno è mai stato ucciso da un garzone."));
            l.Add(s.errand == hers ? new Line(o, wish == hers ? "Due su tre. Mangiate, che si parte." : "Uno a uno a uno. Allora decido io, che sono quella che vi porta a casa. " + (hers == Relic.Name ? "Si va dal capo." : hers == StolenCart.Name ? "Il carro." : "Il garzone."))
                : s.errand == his ? new Line(n, "Due su tre. Grazie. Porto le bende. Le porto sempre.") : new Line(o, "Uno a uno a uno. Va bene, ci fidiamo di Fosco. Ma le monete le conto io."));
            return l;
        }

        private static string Nudge(string id) => id == StolenCart.Name ? "«Il carro, caro. Chi conosce le strade conosce tutti.»"
            : id == ShrineLights.Name ? "«Le luci. Quel posto una volta era quasi mio.»" : "«Il garzone, piccolo mio. I ragazzi in debito crescono bene.»";
    }
}
