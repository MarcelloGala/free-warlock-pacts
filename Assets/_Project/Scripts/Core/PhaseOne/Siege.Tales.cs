using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le parole dell'assedio di Altamura: la vigilia, le mura viste da dentro, Fosco davanti a tutti, il re, e la prigione.</summary>
    public static class SiegeTales
    {
        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, K = Cast.King, C = Cast.Citizen, U = Cast.OldCitizen, Tale = "";

        /// <summary>Chi non c'è non parla.</summary>
        private static Line[] Heard(PhaseOneState s, IEnumerable<Line> lines) => lines.Where(l => l.Who != N || s.WithNello).ToArray();

        /// <summary>L'altro warlock che è venuto, o null.</summary>
        private static PactedState Other(PhaseOneState s) => Bands.Living(s).FirstOrDefault(p => p.band.phase == Bands.Siege);

        /// <summary>Una battuta dell'altro warlock, con la sua voce.</summary>
        private static string Joins(string who) => who switch
        {
            Candidates.Isotta => "Ho letto quattro libri sugli assedi. In tutti, quelli dentro perdono. Noi siamo dentro: ho chiesto spiegazioni.",
            Candidates.Grumo => "Grumo è pronto. Grumo ha anche mangiato. Due cose su due.",
            Candidates.Pepita => "Ho già la canzone. Manca solo la parte in cui vinciamo, e una rima per Altamura.",
            Candidates.Corvino => "Sono entrato dalla porta principale. È stata una sensazione orribile.",
            _ => "Sono qui. Non fatemi domande a cui devo rispondere."
        };

        // ---------------------------------------------------------------- la vigilia

        public static List<Line> Council(PhaseOneState s)
        {
            var l = new List<Line>();
            if (s.siege.failed > 0)
                l.AddRange(new[] { new Line(F, "Ci riproviamo. La porta è nuova, l’hanno anche dipinta."), new Line(O, "Che peccato."), new Line(F, "È quello che ha detto lei. Con un altro tono.") });
            else
                l.AddRange(new[]
                {
                    new Line(Tale, "Sono in una locanda di Altamura, la notte prima. Dalla finestra si vedono le mura. Dopo le mura si vedono degli alberi, e gli alberi, ogni tanto, si danno il cambio."),
                    new Line(F, s.siege.forced ? "Domani all’alba attaccano la città. Me l’ha detto lei. Ho risposto di no, e la mia mano ha preso appunti." : "Domani all’alba attaccano la città. Me l’ha detto lei, con molto anticipo. È stata gentile."),
                    new Line(O, "Chi, attacca?"), new Line(F, "Delle bestie. Brutte. Io non le conosco."), new Line(O, "Non ti ho chiesto se le conosci."),
                    new Line(N, "Dobbiamo avvisare qualcuno."), new Line(F, "Dobbiamo salvare tutti. È diverso. Prima deve esserci qualcosa da cui salvarli.")
                });
            if (Other(s) is { } p) l.Add(new Line(p.who, Joins(p.who)));
            var told = Siege.Told(s).ToList();
            l.Add(new Line(Tale, told.Count > 1 ? "Poi mettono in fila quello che si dice del re." : "Poi ripetono l’unica cosa che si dice del re."));
            l.AddRange(told.Select(x => new Line(Tale, x.Text)));
            l.Add(new Line(F, "Resta da decidere quando esco io. Lei cosa dice?",
                new Choice
                {
                    Text = "«Appena cade la porta, tesoro. Prima che qualcuno si faccia male sul serio.»", Kind = "Con dolcezza", Devotion = 1, Bond = 1, Fact = Siege.Soon, Note = "Ad Altamura hai mandato Fosco appena è caduta la porta",
                    Then = new[] { new Line(F, "Appena cade la porta. Bene. Mi metto vicino, allora. Ma non troppo."), new Line(O, "Io ti sto davanti. Come sempre.") }
                },
                new Choice
                {
                    Text = "«Quando avranno smesso di sperarci. Un salvatore in anticipo è solo uno che passava.»", Kind = "Una guardia in meno dal re", Bond = -1, Fact = Siege.Late, Note = "Ad Altamura hai fatto aspettare Fosco finché non piangevano",
                    Then = new[] { new Line(F, "Devo... aspettare. Mentre gridano."), new Line(O, "Aspettare cosa?"), new Line(F, "Il momento. Non l’ho scelto io.") }
                }));
            return Dialogues.Chain(s, Heard(s, l), new[] { new Line(Tale, "Sotto le mura una guardia conta gli alberi. Le viene un numero diverso ogni volta, e dà la colpa alla scuola.") });
        }

        // ---------------------------------------------------------------- le mura

        /// <summary>Nessuno di loro sa parlare: parlano le guardie. Lo scontro lo fa l'esercito, da solo.</summary>
        public static List<Line> Walls(PhaseOneState s) => s.siege.failed > 0
            ? new List<Line>
            {
                new Line(SiegeFight.Captain, "Di nuovo. Prendete gli archi. Quelli veri, non quelli della parata."), new Line(Tale, "L’ariete guarda la porta nuova. È di un bel verde. Gli dispiace quasi.")
            }
            : new List<Line>
            {
                new Line(Tale, "All’alba il bosco sotto Altamura si alza in piedi."), new Line(SiegeFight.Guard, "Capitana. Quello è un cespuglio?"), new Line(SiegeFight.Captain, "Quello ha una fronte."),
                new Line(SiegeFight.Guard, "Apriamo, chiudiamo, o facciamo finta di non esserci?"), new Line(SiegeFight.Captain, "La porta ha trecento anni. Non l’ha mai aperta nessuno che non avesse la chiave."),
                new Line(Tale, "L’ariete non ha la chiave.")
            };

        /// <summary>A che battuta dopo il discorso sulla porta l'ariete la prende: lo decide la scena, qui c'è solo cosa si legge.</summary>
        public const string Breaks = "La porta aveva trecento anni. Adesso ne ha trecento e un minuto, e sta per terra.";

        public static (string opening, string ending) WallWords(PhaseOneState s) => ("Tenete la porta! Quello che resta della porta!", "Non ci pagano da tre mesi. Io resto giù.");

        // ---------------------------------------------------------------- la piazza

        public static List<Line> Square(PhaseOneState s)
        {
            var late = s.Has(Siege.Late);
            var l = new List<Line>
            {
                new Line(Tale, late ? "I soldati arrivano fino alla piazza, e nessuno li ferma. La gente smette di gridare: è finito il fiato, e poi la speranza." : "I soldati entrano dalla porta caduta, e la gente scappa verso la piazza. Lì in mezzo c’è uno che non scappa. Non per coraggio: non sa da che parte."),
                new Line(C, "Le guardie? Dove sono le guardie?"), new Line(U, "Una l’ho vista. Correva più forte di me."), new Line(Tale, "Fosco fa un passo avanti. Poi uno indietro. Poi qualcosa gli tira il polso, e fa due passi avanti."),
                new Line(F, "Fermi!"), new Line(Tale, "Si fermano. Tutti, nello stesso momento. Anche i piccioni."), new Line(F, "...Oh.")
            };
            l.Add(new Line(M, "Bravo, piccolo mio. Adesso ti guardano. Come li mandiamo via?",
                new Choice
                {
                    Text = "«Alza la mano e basta. Se ne andranno da soli.»", Kind = "I soldati si salvano", Devotion = 1, Fact = Siege.Spared, Note = "Hai fatto ritirare i soldati con un gesto di Fosco",
                    Then = new[] { new Line(Tale, "Fosco alza una mano. I soldati fanno un inchino piccolo, quasi per sbaglio, e tornano da dove sono venuti. Uno chiude quello che resta della porta."), new Line(C, "L’avete visto? Gli ha detto di andare, e sono andati!"), new Line(O, "L’ho visto. Li ha anche ringraziati.") }
                },
                new Choice
                {
                    Text = "«Con la lama. Qualcuno dei miei deve cadere davvero, o non ci crederanno.»", Kind = $"Perdi {Siege.Sacrifice} soldati, ma alla fine +{Siege.Believed} Potere", Fact = Siege.Struck, Note = "Hai lasciato che Fosco uccidesse i tuoi soldati, per farlo sembrare vero",
                    Then = new[] { new Line(Tale, "I primi due non alzano nemmeno la lancia. Lo guardano, e aspettano. Gli altri scappano, come da accordi."), new Line(F, "Non si sono difesi."), new Line(C, "Li ha abbattuti da solo! In due colpi!"), new Line(F, "Non si sono... difesi.") }
                }));
            var after = new List<Line>
            {
                new Line(U, "Io quella faccia la conosco. Il principe Aldemaro aveva la stessa. Solo, più contenta."), new Line(C, "Il principe è morto."), new Line(U, "Il principe è scomparso. È diverso: per i morti si paga una tassa sola.")
            };
            var told = Siege.Told(s).Count();
            after.Add(new Line(C, told >= 5 ? "Il re si chiude in casa, e il figlio ci salva. Io so da che parte sto. Lo sanno tutti." : told >= 3 ? "Il re dov’era? A cena, dov’era." : "E il re? Qualcuno ha visto il re?"));
            after.Add(new Line(Tale, told >= 3 ? "Qualcuno comincia a camminare verso il palazzo. Poi qualcun altro. Poi è una fila, e Fosco ci è finito davanti." : "Non sono in molti ad andare verso il palazzo. Ma Fosco è davanti, e da davanti non si vede."));
            after.Add(new Line(N, "Fosco, tu sei un principe?"));
            after.Add(new Line(F, "Non credo. Me lo ricorderei. Mi ricordo solo di uno zaino."));
            return Dialogues.Chain(s, Heard(s, l), Heard(s, after));
        }

        // ---------------------------------------------------------------- la sala del trono

        public static List<Line> Hall(PhaseOneState s) => Dialogues.Chain(s, Heard(s, s.siege.failed > 0
            ? new[] { new Line(K, "Ancora tu. Ancora con quella faccia."), new Line(F, "Ho solo questa."), new Line(K, "No. Quella non è tua."), new Line(O, "Stavolta mi metto io davanti.") }
            : new[]
            {
                new Line(Tale, "Il tavolo è apparecchiato per dodici. Undici piatti sono puliti. Dietro all’ultimo c’è un vecchio in armatura, e sta tagliando la carne molto piano."),
                new Line(K, "Hanno detto che c’era un salvatore. Io non l’ho chiamato."), new Line(F, "Nemmeno io. Buonasera. È successa una cosa, fuori."),
                new Line(Tale, "Il re alza gli occhi. Il coltello gli cade nel piatto, e fa un rumore da piatto vuoto."), new Line(K, "Aldemaro."), new Line(F, "Fosco."),
                new Line(K, "Ti ho cercato per undici anni. Ti ho cercato sotto a quella rovina, a mani nude. So com’è fatto mio figlio, e so cosa c’era laggiù al posto suo."),
                new Line(Tale, "Il re si avvicina, e guarda il polso di Fosco. Poi segue con gli occhi qualcosa che sale, fino al soffitto."), new Line(K, "Hai un filo. GUARDIE.")
            }));

        public static (string opening, string ending) HallWords(PhaseOneState s) => ("Possiamo parlarne a tavola? È già apparecchiato.", "Si è arreso. Si è arreso e continua a guardarmi.");

        // ---------------------------------------------------------------- il re deposto

        public static List<Line> Deposed(PhaseOneState s)
        {
            var l = new List<Line>
            {
                new Line(Tale, "Il re è in ginocchio. La corona è finita sotto al tavolo, e nessuno vuole essere quello che la raccoglie. La gente è entrata fin nella sala."),
                new Line(K, "Ascoltatemi. Quello non è mio figlio. È qualcosa che si ricorda di lui."), new Line(U, "Poveretto."), new Line(K, "Le bestie si sono fermate perché sono sue. Sue, o di chi lo tiene!"), new Line(C, "Undici piatti ogni sera. Era chiaro da un pezzo."),
                new Line(K, "Sto dicendo la verità!"), new Line(Tale, "Lo dice così forte che non gli crede più nessuno."), new Line(O, "Fosco. Di cosa parla?")
            };
            l.Add(new Line(F, "Signora? Di cosa parla?",
                new Choice
                {
                    Text = "«È un vecchio che ha perso tutto, tesoro. Vede fili dappertutto. Non andarlo più a trovare.»", Kind = "Menti", Cost = 2, Fact = Siege.KingSilenced, Note = "Hai detto a Fosco che il re è solo un vecchio confuso",
                    Then = new[] { new Line(F, "È confuso. Capita. Capita anche a me, e nessuno mi ha mai dato una corona."), new Line(Tale, "Il re smette di gridare. Guarda Fosco come si guarda una stanza vuota.") }
                },
                new Choice
                {
                    Text = "«Di te. Ma non sa dire cosa sei, e non lo so dire nemmeno io.»", Kind = "Quasi la verità", Devotion = 1, Fact = Siege.KingHeard, Note = "Hai lasciato che Fosco ascoltasse il re",
                    Then = new[] { new Line(F, "Allora gli porto la cena, qualche volta. Se vuole parlarne."), new Line(K, "...Lui teneva la forchetta con la sinistra."), new Line(Tale, "Fosco guarda la sua mano. È la sinistra. Non sa chi gliel’ha insegnato.") }
                }));
            var end = new List<Line>
            {
                new Line(C, "Allora comanda lui? Il principe?"), new Line(F, "Io? No, io ho già da fare. Ho... uno zaino."), new Line(O, "Serve qualcuno che governi mentre lui è via."), new Line(U, "Il ciambellano. Ha una bella calligrafia."),
                new Line(Tale, "Il ciambellano apre la bocca per rifiutare. Poi la chiude, e fa di sì. Non ricorderà mai perché."), new Line(M, "Un trono comodo, e sotto tanto spazio. Qui la mia culla starà al caldo."),
                new Line(Tale, "Portano via il re. Vivo: su questo Fosco ha insistito. Nelle prigioni di Altamura, da stanotte, c’è un uomo che sa tutto.")
            };
            return Dialogues.Chain(s, Heard(s, l), Heard(s, end));
        }

        /// <summary>La mattina dopo, sullo schermo nero.</summary>
        public static string Morning(PhaseOneState s) => "La mattina dopo, ad Altamura, dei soldati con il cappello calato rimettono in piedi la porta. Nessuno li ha mai visti prima. Li chiamano già «i nostri».";

        // ---------------------------------------------------------------- se va male

        public static List<Line> Retreat(PhaseOneState s)
        {
            var walls = !s.Has(Fell);
            var l = walls
                ? new List<Line>
                {
                    new Line(Tale, "Davanti alla porta di Altamura non c’è più nessuno in piedi. La porta sì."), new Line(F, "Io ero pronto. Avevo anche preparato la faccia."), new Line(O, "Pronto a cosa?"), new Line(F, "A salvare tutti."),
                    new Line(O, "Si sono salvati da soli."), new Line(M, "Ne farò altri. Più testardi."), new Line(N, "In città fanno festa. Ci hanno offerto da bere, mi sembrava brutto dire di no.")
                }
                : Plea.Spared(s, Fell) ? Plea.Told(s, "una stalla fuori dalle mura").Append(new Line(N, "Il re ci ha guardati sparire. Ha detto «di nuovo», e si è seduto.")).ToList()
                : new List<Line>
                {
                    new Line(Tale, "Due giorni dopo Fosco li ritrova in una stalla fuori dalle mura. Alla porta di Altamura stanno già inchiodando le assi nuove."), new Line(F, "Com’è finita?"), new Line(O, "Il re ti ha fatto a pezzi. Poi si è seduto accanto ai pezzi, e piangeva."),
                    new Line(F, "...Per me?"), new Line(O, "Non credo che fosse per te."), new Line(N, "Ci ha lasciati andare. Ha detto di non riportarti più."), new Line(M, "E invece.")
                };
            return Dialogues.Chain(s, Heard(s, l));
        }

        /// <summary>Hanno perso nella sala del trono, non alle mura.</summary>
        public const string Fell = "altamura-caduto";
    }
}
