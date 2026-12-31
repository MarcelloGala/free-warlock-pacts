using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le tre storie dei paesini, e le parole di quando ci arrivano, li prendono o ci riprovano. Ogni posto ha un motivo suo per non sognare: una
    /// campana che suona ogni ora, un capo diverso ogni mattina, un uomo che fa pagare la paura.
    /// </summary>
    public static class VillageTales
    {
        public const int Count = 3;
        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, Tale = "";

        /// <summary>Chi comanda, come si chiama tra i personaggi.</summary>
        public static string Boss(int tale) => tale == 0 ? Cast.Ringer : tale == 1 ? Cast.TurnChief : Cast.Protector;

        public static string Who(VillageState v) => v.tale switch
        {
            0 => "Comanda il campanaro. Suona ogni ora, giorno e notte, e nessuno finisce mai un sogno.",
            1 => "Comanda il capo di turno. Cambia ogni mattina, e di solito se ne accorge a pranzo.",
            _ => "Comanda il protettore. Si paga per entrare, per uscire, e per non sapere cosa succede a chi non paga."
        };

        /// <summary>Com'è il paesino da quando è della patrona.</summary>
        public static string Since(VillageState v) => v.tale switch
        {
            0 => "La campana suona ancora, ma piano, e solo per augurare la buonanotte.",
            1 => "Il capo cambia ancora ogni mattina. Le decisioni, chissà come, sono sempre le stesse.",
            _ => "La sbarra è alzata. Il protettore saluta chi passa, e restituisce i bottoni."
        };

        /// <summary>Nello non c'è ancora: le sue battute si saltano.</summary>
        private static Line[] Heard(PhaseOneState s, IEnumerable<Line> lines) => lines.Where(l => l.Who != N || s.WithNello).ToArray();

        // ---------------------------------------------------------------- la prima volta

        public static List<Line> Arrival(PhaseOneState s)
        {
            var v = Villages.Here(s);
            var c = Boss(v.tale);
            var l = v.tale switch
            {
                0 => new[]
                {
                    new Line(Tale, $"{v.name} è un pugno di tetti attorno a una piazzetta. In mezzo c’è un palo, e sul palo una campana molto più grande di quello che serve."),
                    new Line(c, "Chi arriva lo dice forte, che lo segno."), new Line(F, "Fosco."),
                    new Line(Tale, "Il campanaro suona un colpo. Da qualche parte un bambino comincia a piangere, senza sorpresa."),
                    new Line(O, "La suoni ogni volta che arriva qualcuno?"), new Line(c, "Ogni ora. Giorno e notte. Così nessuno si addormenta troppo."), new Line(N, "E quando dormono?"),
                    new Line(c, "Tra un colpo e l’altro. Basta organizzarsi."), new Line(M, "Un paese intero che non finisce mai un sogno. Che maleducazione."), new Line(F, "...Secondo me quella campana dà fastidio a qualcuno.")
                },
                1 => new[]
                {
                    new Line(Tale, $"A {v.name} ci sono undici case, e davanti alla cisterna undici sedie. Una è più alta delle altre, ma di poco."),
                    new Line(c, "Benvenuti. Oggi comando io. Domani no, quindi sbrigatevi."), new Line(F, "E domani chi comanda?"), new Line(c, "Uno che oggi non mi saluta."),
                    new Line(O, "E le guardie a chi ubbidiscono?"), new Line(c, "A quello di ieri. Sono un po’ indietro."), new Line(N, "Però sembra giusto."), new Line(c, "È giustissimo. Non abbiamo mai deciso niente."),
                    new Line(M, "Nessuno comanda due giorni di fila. Allora a nessuno mancherà il posto."), new Line(F, "...Mi è venuta voglia di sedermi. Non so su quale.")
                },
                _ => new[]
                {
                    new Line(Tale, $"All’ingresso di {v.name} c’è una sbarra. Accanto alla sbarra c’è un uomo che mangia una mela con un coltello troppo grande per una mela."),
                    new Line(c, "Si paga per entrare. È per la vostra protezione."), new Line(O, "Da chi?"), new Line(c, "Da me, se non pagate."), new Line(F, "Almeno è spiegato bene."),
                    new Line(Tale, "Fosco paga con un bottone. L’uomo lo morde, e se lo mette in tasca."), new Line(N, "E la gente è contenta?"), new Line(c, "Nessuno si è mai lamentato due volte."),
                    new Line(M, "Guarda come tengono gli occhi bassi. Questo posto è già di qualcuno. Che peccato, per lui."), new Line(F, "...Quel bottone mi serviva.")
                }
            };
            return Dialogues.Chain(s, Heard(s, l));
        }

        /// <summary>Ci sono entrati: da adesso si sa chi comanda.</summary>
        public static void Seen(PhaseOneState s)
        {
            var v = Villages.Here(s);
            if (v == null || v.seen) return;
            v.seen = true;
            s.notes.Add($"Sono arrivati a {v.name}. {Who(v)}".TrimEnd('.'));
        }

        // ---------------------------------------------------------------- la vigilia

        public static List<Line> Council(PhaseOneState s)
        {
            var v = Villages.Ordered(s);
            var l = new List<Line>();
            if (v.failed > 0)
                l.AddRange(new[] { new Line(F, $"Dobbiamo riprovarci. {v.name}, lo stesso di prima."), new Line(O, "Lo stesso di prima è andato male."), new Line(F, "Infatti. Così stavolta sappiamo com’è.") });
            else if (v.burned)
                l.AddRange(new[] { new Line(F, $"Dobbiamo riprenderci {v.name}."), new Line(O, "Non era già nostro?"), new Line(F, "Sì. Poi hanno acceso un fuoco, e noi eravamo quello che bruciava.") });
            else
            {
                l.Add(new Line(Tale, "Fosco non tocca la cena. Per Fosco è una dichiarazione."));
                l.Add(v.forced ? new Line(F, $"Dobbiamo prendere {v.name}. Non ho detto «vorrei». Me lo dicono le dita, e una non è più mia.") : new Line(F, $"Dobbiamo prendere {v.name}. Me l’ha chiesto lei. Con una certa educazione."));
                l.AddRange(v.tale switch
                {
                    0 => new[] { new Line(O, "Per una campana?"), new Line(F, "Per una campana."), new Line(O, "Stanotte ha suonato nove volte. Ci sto.") },
                    1 => new[] { new Line(O, "Chi si picchia, in un posto dove comanda uno diverso ogni giorno?"), new Line(F, "Quello di oggi."), new Line(O, "E se è simpatico?"), new Line(F, "Domani non lo è più.") },
                    _ => new[] { new Line(O, "Quello della sbarra? Per quello vengo anche gratis."), new Line(F, "È gratis."), new Line(O, "Appunto. Mi conviene.") }
                });
                l.AddRange(new[] { new Line(N, "Nessuno si fa male più del necessario."), new Line(O, "L’hai detto anche a Gormash."), new Line(N, "E infatti.") });
            }
            l.Add(new Line(Tale, "Poi contano chi, da quelle parti, deve loro un favore."));
            l.AddRange(v.threads.Select(t => new Line(Tale, Villages.Effect(t))));
            l.Add(new Line(O, "Resta da decidere quando.",
                new Choice
                {
                    Text = "«Di notte, tesoro. Quando ognuno pensa alla sua porta.»", Kind = "Una guardia dorme", Fact = Villages.ByNight, Note = $"Li hai mandati a prendere {v.name} di notte",
                    Then = new[] { new Line(F, "Di notte. Così non vedo dove metto i piedi, ma nemmeno loro."), new Line(O, "Loro ci abitano, Fosco.") }
                },
                new Choice
                {
                    Text = "«Di giorno, davanti a tutti. Voglio che guardino.»", Kind = $"Nessun aiuto, ma alla fine +{Villages.Watched} Potere", Fact = Villages.ByDay, Note = $"Li hai mandati a prendere {v.name} in pieno giorno",
                    Then = new[] { new Line(F, "Di giorno. Almeno se va male c’è il sole."), new Line(O, "Se va male il sole non ti serve.") }
                }));
            return Dialogues.Chain(s, Heard(s, l), Heard(s, new[] { new Line(Tale, v.tale == 0 ? "La campana suona. Per una volta, contano i colpi tutti insieme." : v.tale == 1 ? "Fuori, qualcuno sta già spostando le sedie per domani." : "Fuori la sbarra scende, e per stasera nessuno entra più.") }));
        }

        // ---------------------------------------------------------------- l'assalto

        public static Line[] Assault(PhaseOneState s)
        {
            var v = Villages.Ordered(s);
            var c = Boss(v.tale);
            var night = s.Has(Villages.ByNight);
            if (v.burned && v.failed == 0)
                return Heard(s, new[] { new Line(c, "Il pozzo l’abbiamo appena ripulito. Tre giorni, ci abbiamo messo."), new Line(F, "È venuto bene."), new Line(c, "E adesso lo sporcate di nuovo."), new Line(O, "È il suo mestiere. Tu spostati, che facciamo prima.") }.Concat(v.rival.Length > 0 ? new[] { Squatters.Greets(v) } : new Line[0]));
            if (v.failed > 0) return Heard(s, new[] { new Line(c, "Voi. Di nuovo. A uno avevamo anche fatto la buca."), new Line(F, "Era comoda?"), new Line(c, "Corta."), new Line(O, "Allora scavatene un’altra. Stavolta prendete bene le misure.") });
            return Heard(s, v.tale switch
            {
                0 => new[]
                {
                    new Line(Tale, night ? "Il campanaro ha già la corda in mano. Mancano pochi minuti all’ora." : "Il campanaro ha già la corda in mano. Alle finestre c’è tutto il paese, con la faccia di chi non dorme da anni."),
                    new Line(F, "Siamo venuti per la campana."), new Line(c, "Per sentirla?"), new Line(O, "Per farla smettere."),
                    new Line(c, "Se smette si addormentano. E se si addormentano, arriva quella dei fili. Mia nonna la conosceva."), new Line(F, "...Anche sua nonna aveva ragione su tutto?")
                },
                1 => new[]
                {
                    new Line(Tale, night ? "Il capo di turno è ancora seduto sulla sedia alta. Gli mancano due ore, e vuole usarle tutte." : "Il capo di turno è seduto sulla sedia alta. Le altre dieci sono occupate: oggi c’è qualcosa da vedere."),
                    new Line(c, "Per le conquiste bisogna fare domanda."), new Line(F, "A chi?"), new Line(c, "A me. Ma la guarda quello di domani."), new Line(O, "Noi abbiamo fretta oggi."),
                    new Line(c, "Allora devo difendere il paese. Proprio oggi. Scambio il turno con qualcuno?"), new Line(Tale, "Nessuno alza la mano.")
                },
                _ => new[]
                {
                    new Line(Tale, night ? "Il protettore è seduto accanto al fuoco, e conta bottoni e monete in due mucchi diversi." : "Il protettore conta le monete in mezzo alla piazzetta. Lo fa sempre lì, così lo vedono tutti."),
                    new Line(c, "Per stare in piazza si paga."), new Line(O, "Paghiamo dopo."), new Line(c, "Dopo costa di più."), new Line(F, "Sono qui per la protezione. Quella di loro. Da lei."),
                    new Line(Tale, "Da una finestra qualcuno ride, e poi si tappa la bocca. Il protettore posa la mela.")
                }
            });
        }

        public static (string opening, string ending) Words(PhaseOneState s) => Villages.Ordered(s).tale switch
        {
            0 => ("Qualcuno mi dica che ore sono. No, meglio di no.", "Adesso si sente il silenzio. Fa quasi rumore."),
            1 => ("Se vinciamo, comando io? Non voglio comandare io.", "Il turno è finito. In un certo senso, di tutti."),
            _ => ("Rivorrei il mio bottone. Lo dico prima, per correttezza.", "Eccolo. Era il mio preferito.")
        };

        // ---------------------------------------------------------------- la culla nel pozzo

        public static List<Line> Cradle(PhaseOneState s)
        {
            var v = Villages.Ordered(s);
            var c = Boss(v.tale);
            var l = new List<Line>
            {
                new Line(c, v.tale == 0 ? "Basta. Tanto ho sonno. Ho sonno da ventidue anni." : v.tale == 1 ? "Va bene. Mi dimetto. Era ora, tra l’altro: ho finito il turno." : "Va bene, va bene. Quanto volete? Ho anche dei bottoni."),
                new Line(Tale, "Fosco si affaccia sulla cisterna. Dalla manica gli scende un filo, poi dieci, poi non si contano più. Nell’acqua, in fondo, qualcosa si gira su un fianco."),
                new Line(M, v.tale == 0 ? "Senti che pace, piccolo mio. Adesso si può cominciare." : v.tale == 1 ? "Che bella sedia. Resterà vuota, e nessuno saprà dire perché si sta così bene." : "Ti proteggo io, adesso. Tutti quanti. E non voglio nemmeno una moneta."),
                new Line(N, "Nell’acqua c’è qualcosa."), new Line(F, "Sì. Non bevetela per un po’. O bevetela. Non lo so."),
            };
            l.Add(new Line(O, "E a questi, domani, cosa gli diciamo?",
                new Choice
                {
                    Text = "«Niente. Domani crederanno di averlo deciso loro.»", Kind = "Con dolcezza", Devotion = 1, Note = $"A {v.name} non si ricordano di te",
                    Then = new[] { new Line(F, "Niente. Se lo raccontano da soli."), new Line(Tale, "Una finestra dopo l’altra, le candele si spengono. Nessuno le ha soffiate.") }
                },
                new Choice
                {
                    Text = "«Che si ricordino gli occhi. Solo quelli.»", Kind = $"Spaventa: +{Villages.Remembered} Potere", Bond = -1, Fact = Villages.Feared, Note = $"Hai lasciato che a {v.name} si ricordassero dei tuoi occhi",
                    Then = new[] { new Line(Tale, "Per un respiro la cisterna ha otto riflessi, tutti uguali. Poi torna acqua."), new Line(O, "Fosco. Che cos’era?"), new Line(F, "La luna?"), new Line(O, "Erano otto.") }
                }));
            return Dialogues.Chain(s, Heard(s, l));
        }

        /// <summary>La mattina dopo, sullo schermo nero.</summary>
        public static string Morning(VillageState v) => v.tale switch
        {
            0 => $"La mattina dopo, a {v.name}, si svegliano tutti a mezzogiorno. Il campanaro per ultimo. Nessuno chiede che ore sono.",
            1 => $"La mattina dopo, a {v.name}, il nuovo capo si siede e prende la prima decisione in quarant’anni. Non sa da dove gli sia venuta.",
            _ => $"La mattina dopo, a {v.name}, la sbarra è alzata. Il protettore saluta tutti per nome, e gli tremano un po’ le mani."
        };

        // ---------------------------------------------------------------- se va male

        /// <summary>Hanno perso l'ultimo assalto a un paesino.</summary>
        public const string Fell = "paesino-perso";

        public static List<Line> Retreat(PhaseOneState s)
        {
            // L'ordine è già caduto: conta il paesino in cui sono.
            var v = Villages.Here(s);
            var l = Plea.Spared(s, Fell) ? Plea.Told(s, "una stalla fuori dal paese").ToList() : new List<Line>
            {
                new Line(Tale, "Due giorni dopo Fosco li ritrova in una stalla fuori dal paese. La stalla è di qualcuno che fa finta di non saperlo."), new Line(F, "Com’è finita?"),
                new Line(O, "Tu all’inizio. Noi un po’ dopo."), new Line(N, "Ci hanno lasciato andare. Credo che gli abbiamo fatto pena.")
            };
            if (v != null && v.torn.Length > 0) l.Add(new Line(Tale, $"{Upper(Folk.Find(v.torn).The)} non vuole più farsi vedere con loro. Un filo si è strappato."));
            l.Add(new Line(F, "Allora ricominciamo da capo. Chi ha bisogno di qualcosa, qui?"));
            return Dialogues.Chain(s, Heard(s, l));
        }

        private static string Upper(string t) => char.ToUpper(t[0]) + t.Substring(1);
    }
}
