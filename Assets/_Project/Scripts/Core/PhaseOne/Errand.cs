using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Un lavoro preso dalla bacheca: chi lo chiede, dove si va, cosa sembra e cosa è davvero. Tutti hanno lo stesso passo (le tracce,
    /// il bivio, a volte uno scontro, il ritorno); le parole e i finali sono di ognuno. Quelli scritti a mano danno un filo di Gormash, gli altri
    /// nascono dal generatore (<see cref="Story"/>).
    /// </summary>
    public abstract class Errand
    {
        protected const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, Tale = "";
        public const int Reward = 2;
        /// <summary>L'esperienza di chi la porta a termine.</summary>
        public const int Xp = 300;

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
        /// <summary>La tappa in cui si cammina sulla mappa per arrivarci, e cosa si legge intanto.</summary>
        public virtual string Walk => Steps.VersoLavoro;
        public virtual string OnTheWay(PhaseOneState s) => "";
        /// <summary>Un oggetto del luogo che si vede solo in questo lavoro.</summary>
        public virtual string Prop => null;

        /// <summary>Quanto paga (0-3), quanto tocca il cuore (0-2), quanta paura fa (0-2), e se è una faccenda da chierici: pesano sul voto (vedi <see cref="Errands"/>).</summary>
        public abstract int Pay { get; }
        public abstract int Heart { get; }
        public virtual int Fear => 0;
        public virtual bool Holy => false;
        /// <summary>Il pericolo per il gruppo di adesso.</summary>
        public virtual Danger.Grade Grade(PhaseOneState s) => Danger.Of(s, Others(s).Where(f => !f.mine).ToList());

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

        /// <summary>Il pezzo che resta a chi ha finito il lavoro, secondo com'è andata.</summary>
        internal virtual string Prize(PhaseOneState s) => "";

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
            if (!(this is Story)) ThreadChecks.Turn(s, Id, end, s.Has(Forced(end)));
        }

        /// <summary>Gli hai detto una cosa e ne ha fatta un'altra.</summary>
        protected bool Ignored(PhaseOneState s) => Enumerable.Range(0, Endings).Any(i => s.Has(Said(i)) && End(s) != i);

        // ---------------------------------------------------------------- scontro e ritorno

        public List<Fighter> Fighters(PhaseOneState s)
        {
            var all = new List<Fighter> { PhaseOneState.Put(s.Fosco(), FoscoAt), PhaseOneState.Put(s.Ottavia(), OttaviaAt) };
            if (s.WithNello) all.Add(PhaseOneState.Put(s.Nello(), NelloAt));
            all.AddRange(Others(s));
            ThreadChecks.Match(s, Id, all);
            all.AddRange(Joint.Fighters(s, Arena, FoscoAt, all.Select(f => f.At)));
            return all;
        }

        /// <summary>Il ritorno in paese, fino al filo nuovo.</summary>
        public virtual List<Line> Home(PhaseOneState s)
        {
            var l = Ending(s).ToList();
            if (ThreadChecks.Shame(Id, Half(s)) is { } shame) l.Add(shame);
            if (Keepsakes.PrizeLine(s, Id) is { } prize) l.Add(prize);
            // Il filo di questo lavoro arriva alla fine del discorso, ma se si ricarica subito dopo è già contato.
            var count = s.threads.Count + (s.threads.Contains(Id) ? 0 : 1);
            l.Add(new Line(Tale, count == 3 ? "Hai il terzo filo di Gormash. Da stasera il capo del paese chiede in giro chi è quell’uomo pallido."
                : count == 4 ? "Hai il quarto filo di Gormash. In paese ormai Fosco lo salutano prima che saluti lui."
                : "Hai tutti e cinque i fili di Gormash. Non è ancora tuo. Però trema quando lo tocchi."));
            l.Add(new Line(M, count == 3 ? "Tre, tesoro. Con tre fili una cosa comincia a stare su da sola." : count == 4 ? "Quattro. Adesso senti come tira?" : "Cinque, piccolo mio. Come le dita di una mano. Chiudila."));
            return l;
        }

        /// <summary>Il lavoro è finito: filo, Potere ed esperienza.</summary>
        public virtual void Finish(PhaseOneState s)
        {
            if (s.threads.Contains(Id)) return;
            s.threads.Add(Id);
            Keepsakes.Award(s, Id);
            s.sinceSilk = 0;
            ThreadChecks.Pay(s, Reward, Xp, Half(s));
        }

        /// <summary>Una missione con un filo riuscita a metà (vedi <see cref="ThreadChecks"/>).</summary>
        private bool Half(PhaseOneState s) => ThreadChecks.Failed(s, Id, Peaceful(s) || s.Has(Lost) && !Plea.Spared(s, Lost));

        /// <summary>Le tracce e il bivio di quelle scritte a mano: cosa si legge sulla scelta, e cosa succede dopo.</summary>
        protected string Sniff(PhaseOneState s, int way) => ThreadChecks.Sniff(s, Id, way);
        protected Line[] After(PhaseOneState s, int way, params Line[] well) => ThreadChecks.After(s, Id, way, well);
        protected string Try(PhaseOneState s, int end) => ThreadChecks.Try(s, Id, end, "Con dolcezza");

        /// <summary>I nemici crescono con Fosco: dal livello 4 sono più duri.</summary>
        protected static int Tougher(PhaseOneState s, int hp) => s.level >= 4 ? (int)(hp * 1.35f) : hp;

        protected static Fighter Foe(Fighter f, float x, float d)
        {
            f.MoveTo(new Spot(x, d));
            return f;
        }
    }
}
