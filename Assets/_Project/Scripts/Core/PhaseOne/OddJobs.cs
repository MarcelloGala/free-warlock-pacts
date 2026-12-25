using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il giorno dei lavoretti: ognuno dei tre ne prende uno, il giocatore ne segue uno solo e gli altri li sente raccontare la sera.
    /// Chi si guarda da vicino dà un indizio per uno dei lavori grossi (<see cref="Errands"/>).
    /// </summary>
    public static class OddJobs
    {
        private const string F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, M = Cast.Tessitrice, Tale = "";

        /// <summary>L'indizio sentito seguendo Fosco, Nello o Ottavia.</summary>
        public const string HeardCart = "indizio-carro", HeardLights = "indizio-luci", HeardBoy = "indizio-garzone";
        /// <summary>Quanto Potere portano, e quante pozioni sta dietro alla cintura nuova.</summary>
        public const int Reward = 1, Potions = 2;
        /// <summary>L'esperienza di chi la porta a termine.</summary>
        public const int Xp = 100;

        /// <summary>Chi segue il giocatore, e in che casa lavora.</summary>
        public static (string who, string room) Followed(PhaseOneState s) =>
            s.Has(HeardBoy) ? (O, "fabbro") : s.Has(HeardLights) ? (N, "erborista") : (F, "ortolana");

        public static List<Line> Morning(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "La borsa del gruppo è sul tavolo. Dentro ci sono tre monete e un bottone."), new Line(O, "Il bottone non lo accettano. Ho chiesto."),
            new Line(N, "In bacheca ci sono dei lavoretti. Li ho letti tutti. Uno è molto triste."), new Line(O, "Il fabbro cerca braccia. L’erborista cerca uno che sappia leggere le etichette."),
            new Line(F, "E l’altro?"), new Line(O, "L’ortolana cerca uno spaventapasseri. Ha scritto: «magro, pallido, che stia fermo»."), new Line(F, "È un ritratto, non un lavoro."),
            new Line(Tale, "Si dividono. Tu hai un filo solo da tendere. Chi segui?",
                new Choice { Text = "Segui Ottavia dal fabbro.", Kind = "Guarda", Fact = HeardBoy, Note = "Hai seguito Ottavia dal fabbro", Then = new[] { new Line(O, "Se entro stasera non torno, sono ricca.") } },
                new Choice { Text = "Segui Nello dall’erborista.", Kind = "Guarda", Fact = HeardLights, Note = "Hai seguito Nello dall’erborista", Then = new[] { new Line(N, "Speriamo che non ci sia niente da assaggiare.") } },
                new Choice { Text = "Segui Fosco nell’orto.", Kind = "Guarda", Fact = HeardCart, Note = "Hai seguito Fosco dall’ortolana", Then = new[] { new Line(F, "Fermo. Magro. Pallido. Ce la posso fare.") } })
        });

        public static List<Line> Work(PhaseOneState s) => Dialogues.Chain(s, s.Has(HeardBoy) ? Smith : s.Has(HeardLights) ? Herbs : Garden);

        private static readonly Line[] Smith =
        {
            new Line("fabbro", "Il mantice. Su e giù. Non è filosofia."), new Line(O, "Di solito chi lo tira?"), new Line("fabbro", "Il garzone."), new Line(O, "E dov’è?"),
            new Line("fabbro", "In giro. Non sono preoccupato."), new Line(Tale, "Il fabbro conta dei chiodi. Arriva a undici, si ferma, ricomincia. Sul gancio c’è un grembiule piccolo."),
            new Line(O, "Da quanto?"), new Line("fabbro", "Due sere. Non sono preoccupato."), new Line(O, "L’ha già detto."), new Line("fabbro", "Aveva preso a giocare a dadi. Con gente che ha gli stivali buoni."),
            new Line(O, "Mio fratello giocava a dadi."), new Line("fabbro", "E adesso?"), new Line(O, "Adesso tiro il mantice.",
                new Choice
                {
                    Text = "Fai cadere il grembiule dal gancio.", Kind = "Mostrati", Note = "Hai fatto cadere il grembiule del garzone",
                    Then = new[] { new Line(Tale, "Il fabbro lo raccoglie, lo scuote e lo riappende. Dritto, stavolta."), new Line("fabbro", "Domani scrivo un foglio. Per il mantice, sia chiaro.") }
                },
                new Choice { Text = "Guarda e basta.", Kind = "Silenzio", Then = new[] { new Line(Tale, "Ottavia lavora fino a sera senza parlare. Il fabbro le dà una moneta in più, e fa finta di aver contato male.") } }).OnTheirOwn()
        };

        private static readonly Line[] Herbs =
        {
            new Line("erborista", "Quello è per la tosse. Quello è per chi ti fa venire la tosse. Non scambiarli."), new Line(N, "Sono uguali."), new Line("erborista", "Per questo ho chiesto uno che legge."),
            new Line(Tale, "Nello scrive etichette con la lingua tra i denti. Su ognuna aggiunge «auguri»."), new Line(N, "Qui manca un vaso."), new Line("erborista", "Non manca. È stato rubato. Erbe per ferite, tre notti di fila."),
            new Line(N, "Qualcuno sta male, allora."), new Line("erborista", "Qualcuno, o qualcosa. La notte al santuario vecchio si vedono delle luci."),
            new Line("erborista", "Il ladro però chiude il cancello, quando esce."), new Line(N, "Uno spettro educato."), new Line("erborista", "Sono i peggiori.",
                new Choice
                {
                    Text = "«Tienine un vaso per te, ragazzo. Ti servirà.»", Kind = "Sussurro", Note = "Hai provato a sussurrare a Nello",
                    Then = new[] { new Line(Tale, "Nello alza la testa. Non ha un patto, quindi non dovrebbe sentirti."), new Line(N, "Ha detto qualcosa?"), new Line("erborista", "Io no. E in questa stanza ci siamo solo noi due. Di solito.") }
                },
                new Choice { Text = "Guarda e basta.", Kind = "Silenzio", Then = new[] { new Line(Tale, "Nello finisce le etichette e lascia sulla mensola una moneta sua, per lo spettro. Non si sa mai.") } }).OnTheirOwn()
        };

        private static readonly Line[] Garden =
        {
            new Line("ortolana", "Braccia larghe. Faccia triste."), new Line(F, "Così?"), new Line("ortolana", "Quella ce l’avevi già. Bene."), new Line(Tale, "Prima di uscire nell’orto Fosco prova davanti ai cavoli. I cavoli non si muovono, ma non era in dubbio."),
            new Line("ortolana", "Il carrettiere mi ha pagato un anno di cavoli. Tutto insieme, e con monete nuove."), new Line(F, "Gli piacciono i cavoli."), new Line("ortolana", "Li odia. E lo sanno tutti che non ha un soldo."),
            new Line("ortolana", "Dopodomani parte con la carovana. Sudava come un formaggio."), new Line(F, "Io sudo sempre. Non vuol dire che..."), new Line("ortolana", "Gli spaventapasseri non sudano."),
            new Line(Tale, "Un corvo entra dalla finestra e si posa sulla testa di Fosco. Si trova bene.",
                new Choice
                {
                    Text = "Fallo volare via con un filo.", Kind = "Mostrati", Devotion = 1, Note = "Hai scacciato il corvo dalla testa di Fosco",
                    Then = new[] { new Line(Tale, "Il corvo si volta, vede qualcosa dietro Fosco, e se ne va senza ali. Quasi."), new Line("ortolana", "Sei bravissimo."), new Line(F, "Non sono stato io. Cioè, sì.") }
                },
                new Choice
                {
                    Text = "«Fermo, tesoro. Gli piaci.»", Kind = "Consola", Devotion = 1, Note = "Hai tenuto compagnia allo spaventapasseri",
                    Then = new[] { new Line(F, "Finalmente qualcuno a cui piaccio che non vuole la mia anima."), new Line(M, "Gelosa io? No."), new Line(Tale, "Il corvo rimane tutto il pomeriggio. L’orto non ha mai avuto così tanti corvi.") }
                }).OnTheirOwn()
        };

        public static List<Line> Evening(PhaseOneState s)
        {
            var l = new List<Line> { new Line(Tale, "La sera rovesciano sul tavolo quello che hanno guadagnato. Il bottone adesso ha compagnia.") };
            if (!s.Has(HeardBoy)) l.AddRange(new[] { new Line(O, "Io ho tirato un mantice per otto ore. Il fabbro parla meno di me. È stato bello.") });
            if (!s.Has(HeardLights)) l.AddRange(new[] { new Line(N, "Io ho scritto quaranta etichette. Due le ho sbagliate. Se vi offrono qualcosa per la tosse, dite di no.") });
            if (!s.Has(HeardCart)) l.AddRange(new[] { new Line(F, "Io ho fatto lo spaventapasseri. Un corvo mi ha dormito in testa."), new Line(O, "Quindi non funzionavi."), new Line(F, "Funzionavo per lui.") });
            l.Add(new Line(O, "Con i soldi ho preso una cintura. Due tasche, due pozioni."));
            l.Add(new Line(F, "Per me?"));
            l.Add(new Line(O, "Sei quello che muore. Mi sembrava logico."));
            l.Add(new Line(N, "Al tavolo accanto dicono che prima o poi in bacheca arriva un foglio grande."));
            l.Add(new Line(F, "Grande quanto?"));
            l.Add(new Line(O, "Quanto basta per farti venire quella faccia. Dormi."));
            return l;
        }

        /// <summary>La giornata è finita: la cintura e un po' di Potere.</summary>
        public static void Finish(PhaseOneState s)
        {
            if (s.potions >= Potions) return;
            s.potions = Potions;
            for (var i = 0; i < Potions; i++) s.Give(Items.Potion);
            s.power += Reward;
            s.sinceSilk++;
            s.Learn(Xp);
        }
    }
}
