using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// La prima missione vera: la figlia del mugnaio, sparita nel bosco. Sembra rapita, invece è scappata.
    /// Il finale lo decidono Fosco e Ottavia; la patrona può solo spingere Fosco.
    /// </summary>
    public static class Dagna
    {
        /// <summary>Fatti da ricordare: il giorno perso con le pentole, come sono arrivati alla capanna, i lupi che vincono, il filo lasciato addosso a lei.</summary>
        public const string Late = "pentole", Called = "dagna-chiamata", Quiet = "dagna-silenzio", Lost = "dagna-lupi", Dreaming = "dagna-sogna";
        /// <summary>Cosa ha detto Fosco dopo il sussurro.</summary>
        private const string SaidBack = "dagna-voto-casa", SaidFree = "dagna-voto-libera", SaidLie = "dagna-voto-bugia", SaidOwn = "dagna-voto-suo";
        /// <summary>Il filo di Gormash che si guadagna: il mugnaio, che tiene le scorte del paese.</summary>
        public const string MillThread = "mulino";
        public const int Reward = 2;
        /// <summary>L'esperienza di chi la porta a termine.</summary>
        public const int Xp = 200;

        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, D = Cast.Dagna, P = "mugnaio", Tale = "";

        public enum Ending
        {
            /// <summary>Torna a casa con loro.</summary>
            Back,
            /// <summary>La lasciano andare, e al padre dicono la verità.</summary>
            Free,
            /// <summary>La lasciano andare, e al padre dicono che è morta.</summary>
            Lie
        }

        public static readonly string[] Pots =
        {
            "Il carro di pentole arriva dove doveva arrivare. Nessuno lo assalta. Pagano sei monete e un mestolo.",
            "Fosco si tiene il mestolo. Lo chiama «il giorno più bello della mia vita», e forse è vero, perché ne ha avuti quattro.",
            "Nel bosco Dagna passa un’altra notte."
        };

        // ---------------------------------------------------------------- nel bosco

        public static List<Line> Traces(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Nel fango del sentiero ci sono delle impronte. Piccole, di stivali buoni."),
            new Line(O, "Una persona sola. Passo lungo, niente strisciate."),
            new Line(F, "Quindi chi l’ha rapita volava."),
            new Line(O, "Quindi non l’ha rapita nessuno."),
            new Line(Tale, "Sul ceppo accanto c’è un fagotto vuoto. Odora ancora di pane."),
            new Line(O, "Pane, coperta, stivali buoni. Chi viene portato via non fa i bagagli."),
            new Line(F, "Allora forse non vuole essere trovata. Io la capirei. Torniamo?"),
            s.WithNello ? new Line(N, "Magari vuole essere trovata piano.") : new Line(O, "No."),
            new Line(Tale, "Più avanti, fra gli alberi, qualcosa ulula. Poi ulula qualcos’altro.",
                new Choice
                {
                    Text = "«Chiamala, tesoro. Il padre dice che risponde sempre.»", Kind = ThreadChecks.Sniff(s, MillThread, 0), Fact = Called, Note = "Nel bosco gli hai fatto chiamare Dagna",
                    Then = ThreadChecks.After(s, MillThread, 0, new Line(F, "Dagna? Siamo brave persone! Una e mezza!"), new Line(Tale, "Lontano, una porta si chiude. Più vicino, tre paia di orecchie si alzano."),
                        new Line(O, "Bravo. Adesso lo sanno tutti."))
                },
                new Choice
                {
                    Text = "«Zitto e cammina piano, caro. Non siete soli.»", Kind = ThreadChecks.Sniff(s, MillThread, 1), Fact = Quiet, Note = "Nel bosco lo hai fatto andare in silenzio",
                    Then = ThreadChecks.After(s, MillThread, 1, new Line(F, "..."), new Line(O, "Perché non parli? Stai male?"), new Line(Tale, "Fosco si mette un dito sulle labbra. Uno dei lupi passa oltre senza sentirli."))
                },
                new Choice
                {
                    Text = "«Manda avanti lei. Tu mi servi intero.»", Kind = ThreadChecks.Sniff(s, MillThread, 2), Bond = -1, Note = "Nel bosco gli hai fatto mandare avanti Ottavia",
                    Then = ThreadChecks.After(s, MillThread, 2, new Line(F, "Dopo di te. Per cavalleria."), new Line(O, "Hai paura."), new Line(F, "Una paura molto cavalleresca."))
                })
        });

        public static Line[] Wolves(PhaseOneState s) => new[]
        {
            new Line(Tale, $"Una capanna da cacciatori. {new[] { "Due", "Tre", "Quattro" }[(s.Has(Quiet) ? 0 : 1) + (s.WithNello ? 1 : 0)]} lupi ci girano intorno senza fretta."),
            new Line(F, "Forse aspettano che apra."),
            new Line(D, "Se siete amici dei lupi, andate via! Se siete amici di mio padre, pure!"),
            s.WithNello ? new Line(N, "Io suo padre l’ho visto una volta sola. Conta?") : new Line(F, "Noi il padre lo conosciamo appena."),
            new Line(O, "Questa ragazza mi piace.")
        };

        // ---------------------------------------------------------------- alla capanna

        public static List<Line> Hut(PhaseOneState s)
        {
            var open = new List<Line>();
            void Add(params Line[] lines) => open.AddRange(lines);
            if (Plea.Spared(s, Lost))
                Add(Plea.Told(s, "la veranda della capanna, e i lupi che guardavano da un’altra parte").Append(new Line(D, "I lupi se ne sono andati piano piano, camminando all’indietro. Non l’avevano mai fatto.")).ToArray());
            else if (s.Has(Lost))
                Add(new Line(Tale, "Fosco si è riformato nel bozzolo e ha rifatto tutta la strada. I lupi non ci sono più. Ottavia è seduta sulla veranda."),
                    new Line(O, "Due giorni. Sai cosa si mangia qui dopo il primo giorno?"), new Line(F, "I lupi?"), new Line(O, "I lupi."),
                    new Line(D, "Lei mi ha detto che saresti tornato. Io le ho detto che dai lupi non si torna."), new Line(F, "Ho una costituzione particolare."));
            else
                Add(new Line(D, "Se ne sono andati?"), new Line(F, "In un certo senso."), new Line(D, "Allora potete andarvene anche voi."));
            if (s.Has(Late)) Add(new Line(D, "Il pane è finito ieri. Se mi cercavate davvero, venivate ieri."), new Line(F, "Ieri avevamo delle pentole."));
            Add(new Line(O, "Ci manda tuo padre. Paga doppia."), new Line(D, "Paga sempre doppio, quando ha torto."));
            if (s.Has(Called)) Add(new Line(D, "Ti ho sentito chiamare, prima. Lui non chiama. Lui conta."));
            Add(new Line(F, "Conta?"),
                new Line(D, "I miei passi. Da quando è morta mia madre. Dal letto alla macina, dalla macina al pozzo. Li segna sul muro."),
                new Line(D, "Ho ventidue anni e non ho mai visto cosa c’è dopo questo bosco."),
                new Line(O, "Altro bosco."), new Line(D, "Voglio vederlo lo stesso."));
            if (s.WithNello) Add(new Line(N, "Io sono andato via di casa per una chiamata. Poi non ha più richiamato. Però il viaggio era bello."));
            Add(
                new Line(O, "Io dico che torni, glielo dici in faccia e poi esci dalla porta. Come fa la gente."),
                new Line(D, "E tu? Non dici niente. Hai la faccia di uno che ascolta un altro.",
                    new Choice
                    {
                        Text = "«Scegli tu, piccolo mio. Sono curiosa.»", Kind = "Lascialo scegliere", Devotion = 1, Fact = SaidOwn, Note = "Alla capanna hai lasciato scegliere Fosco",
                        Then = Vote(s)
                    },
                    new Choice
                    {
                        Text = "«A casa, caro. Un padre grato apre tutte le porte.»", Kind = ThreadChecks.Try(s, MillThread, (int)Ending.Back, "Con dolcezza"), Fact = SaidBack, Note = "Gli hai detto di riportare Dagna a casa",
                        Then = Vote(s)
                    },
                    new Choice
                    {
                        Text = "«Lasciala andare. Qualcuno deve pur vedere il mondo.»", Kind = ThreadChecks.Try(s, MillThread, (int)Ending.Free, "Con dolcezza"), Fact = SaidFree, Note = "Gli hai detto di lasciare andare Dagna",
                        Then = Vote(s)
                    },
                    new Choice
                    {
                        Text = "«Va via, e per suo padre l’hanno mangiata i lupi. O ci mangiano te.»", Kind = "Spaventa", Cost = 1, Devotion = -2, Fact = SaidLie,
                        Note = "Lo hai costretto a mentire al mugnaio", Then = Vote(s)
                    }));
            return Dialogues.Chain(s, open.ToArray(), new[]
            {
                new Line(D, "Hai le mani strane. Non sono fredde. Non sono niente."),
                new Line(Tale, s.WithNello ? "Dagna gli stringe la mano. Per un momento il gruppo ha una persona in più." : "Dagna gli stringe la mano. Per un momento siete in tre.",
                    new Choice
                    {
                        Text = "Lasciale addosso un filo. Uno sottile.", Kind = "Lega", Cost = 1, Fact = Dreaming, Note = "Hai lasciato un filo addosso a Dagna",
                        Then = new[] { new Line(D, "Mi è passato un ragno sul polso."), new Line(F, "Porta fortuna."), new Line(Tale, "Stanotte Dagna sognerà una tela, e non saprà di chi è.") }
                    },
                    new Choice
                    {
                        Text = "Ritira la zampa.", Kind = "Lasciala stare", Devotion = 1, Note = "Non hai toccato Dagna",
                        Then = new[] { new Line(F, "Strano. Per un attimo ho sentito silenzio.") }
                    })
            });
        }

        /// <summary>
        /// Il giocatore ha parlato: qui si decide com'è finita, una volta sola. Fosco vuole quello che gli hai detto, se si fida o se ha paura;
        /// Ottavia vuole riportarla, e cede solo se lui le sta simpatico.
        /// </summary>
        internal static void Settle(PhaseOneState s)
        {
            if (Settled(s)) return;
            var wish = Ending.Back;
            if (s.Has(SaidLie)) wish = Ending.Lie;
            else if (s.Has(SaidFree) && s.devotion >= -1) wish = Ending.Free;
            // Da solo: se si sente al sicuro è generoso, altrimenti sta con chi ha la spada. (3 = 2 più il punto appena preso lasciandolo scegliere.)
            else if (s.Has(SaidOwn) && s.devotion >= 3) wish = Ending.Free;
            var end = s.bond >= 1 ? wish : Ending.Back;
            s.Remember(end == Ending.Free ? EndedFree : end == Ending.Lie ? EndedLie : EndedBack);
            if (end != wish)
            {
                s.Remember(Overruled);
                s.bond--;
            }
            else if (end == Ending.Lie) s.bond -= 2;
            else if (end == Ending.Free) s.bond++;
            ThreadChecks.Turn(s, MillThread, (int)end, s.Has(SaidLie) && end == Ending.Lie);
        }

        private static bool Settled(PhaseOneState s) => s.Has(EndedBack) || s.Has(EndedFree) || s.Has(EndedLie);

        /// <summary>Cosa si dicono dopo il sussurro; vuoto finché il giocatore non ha scelto.</summary>
        private static Line[] Vote(PhaseOneState s) => ThreadChecks.Turned(s, MillThread, Voted(s));

        private static Line[] Voted(PhaseOneState s)
        {
            if (!Settled(s)) return new Line[0];
            var l = new List<Line>();
            var end = Result(s);
            var wish = !s.Has(Overruled) ? end : s.Has(SaidLie) ? Ending.Lie : Ending.Free;
            if (wish == Ending.Lie) l.Add(new Line(F, "Vai. Noi diciamo che... che ti hanno mangiata i lupi. Scusa. È una cosa che si dice."));
            else if (wish == Ending.Free) l.Add(new Line(F, "Io la lascerei andare. Non conosco molta gente che decide da sola dove andare. Vorrei vederne una."));
            else if (s.Has(SaidFree)) l.Add(new Line(F, "C’è chi vorrebbe che ti lasciassi andare. Proprio per questo dico di no."));
            else l.Add(new Line(F, s.Has(SaidOwn) ? "Io sto con quella che ha la spada." : "Ti accompagniamo. Se conta i passi, almeno stavolta li conta in compagnia."));

            if (wish == Ending.Back) l.Add(new Line(D, "Un giorno solo. Poi esco dalla porta, e voi vi mettete in mezzo."));
            else if (end == Ending.Back)
                l.AddRange(new[]
                {
                    new Line(O, "No. Non ti conosco abbastanza per darti ragione."), new Line(O, "Torna con noi. Se tuo padre chiude la porta, la apro io."),
                    new Line(D, "...Lei mi convince più di te."), new Line(F, "Capita spesso.")
                });
            else
                l.AddRange(wish == Ending.Lie
                    ? new[] { new Line(O, "Questa non mi piace."), new Line(F, "Neanche a me."), new Line(D, "Meglio morta che contata. Diteglielo piano.") }
                    : new[] { new Line(O, "Ci costa la paga."), new Line(F, "Lo so."), new Line(O, "Va bene. Però glielo dici tu, e gli dici la verità.") });
            return l.ToArray();
        }

        /// <summary>Com'è finita. Vale dopo la scelta alla capanna.</summary>
        public static Ending Result(PhaseOneState s) => s.Has(EndedFree) ? Ending.Free : s.Has(EndedLie) ? Ending.Lie : Ending.Back;

        private const string EndedBack = "dagna-tornata", EndedFree = "dagna-libera", EndedLie = "dagna-bugia", Overruled = "dagna-ottavia-decide";

        // ---------------------------------------------------------------- al mulino

        public static List<Line> Home(PhaseOneState s)
        {
            var l = new List<Line>();
            void Add(params Line[] lines) => l.AddRange(lines);
            switch (Result(s))
            {
                case Ending.Back:
                    Add(new Line(P, "Dagna."), new Line(Tale, "Il cane arriva prima di lui. A Fosco ringhia, ma senza convinzione."),
                        new Line(D, "Sono tornata a dirti che me ne vado."), new Line(P, "Dopo cena?"), new Line(D, "Dopo cena."),
                        new Line(P, "Dal bosco a qui sono tremila passi. Questa volta non li ho contati."), new Line(O, "Tremila è un numero, vecchio."),
                        new Line(P, "Prendete la paga. E il pane, finché ho farina. La porta è aperta. Per tutti."),
                        new Line(Tale, "Il mugnaio tiene le scorte di tutto il paese, e adesso si fida di Fosco."));
                    break;
                case Ending.Free:
                    Add(new Line(P, s.WithNello ? "Siete in tre. E lei non c’è." : "Siete in due."), new Line(F, "Sta bene. Ha mangiato. Ha anche insultato dei lupi."), new Line(P, "Dov’è?"), new Line(F, "Dopo il bosco."),
                        new Line(Tale, "Il mugnaio guarda il muro. È pieno di tacche. Ne conta qualcuna, poi smette."),
                        new Line(P, "Niente paga."), new Line(O, "Lo immaginavo."),
                        new Line(P, "Però tornate. Se la vedete, se sentite qualcosa. Venite a dirmelo. Anche di notte."),
                        new Line(Tale, "Il mugnaio tiene le scorte di tutto il paese. Chi aspetta notizie non chiude mai la porta."));
                    break;
                default:
                    Add(new Line(F, "I lupi."), new Line(P, "Cosa, i lupi?"), new Line(F, "Siamo arrivati tardi."),
                        new Line(Tale, "Dietro la porta il cane smette di ringhiare. È peggio."), new Line(P, "Prendete la farina. Prendetela tutta. A chi la lascio?"),
                        new Line(Tale, "Ottavia guarda Fosco per tutto il tempo. Non dice niente, e non lo dirà neanche dopo."),
                        new Line(Tale, "Il mugnaio tiene le scorte di tutto il paese, e adesso non gliene importa più. Se un giorno scopre la bugia, il filo si spezza."));
                    break;
            }
            if (ThreadChecks.Shame(MillThread, Half(s)) is { } shame) Add(shame);
            Add(Keepsakes.PrizeLine(s, MillThread), new Line(Tale, "Hai il primo filo di Gormash. Con tre su cinque il capo del paese comincerà a cercare Fosco."),
                new Line(M, "Bravo, piccolo mio. Un paese si prende così, una porta alla volta. Poi si chiudono tutte insieme."));
            return l;
        }

        /// <summary>Riuscita a metà: qui dopo la scelta non si combatte più, quindi non c’è modo di rimediare.</summary>
        private static bool Half(PhaseOneState s) => ThreadChecks.Failed(s, MillThread, true);

        /// <summary>La missione è finita: il filo, il Potere e l'esperienza.</summary>
        public static void Finish(PhaseOneState s)
        {
            if (s.threads.Contains(MillThread)) return;
            s.threads.Add(MillThread);
            Keepsakes.Award(s, MillThread);
            s.sinceSilk = 0;
            ThreadChecks.Pay(s, Reward, Xp, Half(s));
        }

        public static string Outcome(PhaseOneState s) => Result(s) == Ending.Back ? "Dagna è tornata a casa. Dopo cena è uscita dalla porta, e suo padre non ha contato."
            : Result(s) == Ending.Free ? "Dagna è oltre il bosco. Suo padre lascia la porta aperta."
            : "Dagna è oltre il bosco. Per suo padre è morta, e solo in " + (s.Has(Beast.Joined) ? "quattro" : "tre") + " sanno che non è vero.";
    }
}
