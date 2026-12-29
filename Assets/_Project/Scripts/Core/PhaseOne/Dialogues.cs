using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una cosa che il giocatore può dire: cosa sposta, quanto costa e come va avanti il discorso.</summary>
    public sealed class Choice
    {
        public string Text;
        /// <summary>Che tipo di frase è (Chiedi, Spaventa...); vuoto = non si mostra.</summary>
        public string Kind;
        /// <summary>Potere che costa.</summary>
        public int Cost;
        public int Devotion, Bond;
        /// <summary>Come lo si manda nel bosco: <see cref="Dreams.Gentle"/>, <see cref="Dreams.Fear"/>, <see cref="Dreams.Lie"/> o niente.</summary>
        public string Forest;
        /// <summary>Si sveglia sconvolto.</summary>
        public bool Upset;
        /// <summary>Un fatto da ricordare in <see cref="PhaseOneState.facts"/>; vuoto = niente.</summary>
        public string Fact;
        /// <summary>Come si ricorda nel riassunto finale.</summary>
        public string Note;
        public Line[] Then = Array.Empty<Line>();

        /// <summary>È come non dire niente: da svegli non si offre, perché basta lasciar scadere il tempo.</summary>
        public bool SaysNothing => Cost == 0 && (Kind != null && (Kind.StartsWith("Lascial") || Kind == "Silenzio" || Kind == "Aspetta") || Text.Contains("silenzio"));
    }

    /// <summary>Una battuta. <see cref="Who"/> vuoto = racconto. Se ha delle scelte, dopo averla letta decide il giocatore, o decidono loro (<see cref="Theirs"/>).</summary>
    public sealed class Line
    {
        public readonly string Who, Text;
        public readonly Choice[] Choices;

        /// <summary>
        /// Da svegli il giocatore si intromette solo nelle missioni con un filo, nella conquista e quando qualcuno si rivolge a lui. Qui no: scelgono loro,
        /// e lui le scelte non le vede. Nei sogni non conta.
        /// </summary>
        public bool Theirs { get; private set; }

        /// <summary>I nomi qui dentro sono di chi li porta davvero, non di chi sta seduto adesso al loro posto (vedi <see cref="Cast.Voiced"/>).</summary>
        public bool Exact { get; private set; }

        public Line Exactly()
        {
            Exact = true;
            return this;
        }

        public Line OnTheirOwn()
        {
            Theirs = true;
            return this;
        }

        public Line(string who, string text, params Choice[] choices)
        {
            Who = who;
            Text = text;
            Choices = choices;
        }
    }

    /// <summary>I nomi di chi parla.</summary>
    public static class Cast
    {
        public const string Fosco = "fosco", Ottavia = "ottavia", Tessitrice = "tessitrice", Dagna = "dagna";
        /// <summary>Quello che Fosco si trova davanti nella terza notte. Ha la sua faccia.</summary>
        public const string Double = "uguale";
        /// <summary>Nello da quando si è presentato: prima, in paese, è solo <c>"nello"</c>, un ragazzo che prega.</summary>
        public const string Nello = "chierico";
        public const string Shepherd = "pastore", Poacher = "bracconiere";
        /// <summary>Il gufo che arriva all'alba (vedi <see cref="PhaseOne.Bolas"/>).</summary>
        public const string Bolas = "bolas";
        /// <summary>Chi si incontra nei lavori della bacheca.</summary>
        public const string Trader = "carovaniera", Carter = "carrettiere", Deserter = "disertore", Boy = "garzone", Collector = "esattore";
        /// <summary>Quello che comanda le guardie morte della rovina.</summary>
        public const string Gorrok = "gorrok";
        /// <summary>Chi comanda nei paesini (<see cref="VillageTales"/>).</summary>
        public const string Ringer = "campanaro", TurnChief = "capo-di-turno", Protector = "protettore";
        /// <summary>Altamura: il re, e chi c'è in piazza (<see cref="SiegeTales"/>).</summary>
        public const string King = "re", Citizen = "cittadina", OldCitizen = "cittadino";

        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            [Fosco] = "Fosco", [Ottavia] = "Ottavia", [Tessitrice] = "Tessitrice", ["nello"] = "Un ragazzo", ["oste"] = "Oste", ["fabbro"] = "Fabbro",
            ["erborista"] = "Erborista", ["capo"] = "Capo del paese", ["mugnaio"] = "Mugnaio", ["mercante"] = "Mercante", ["viandante"] = "Viandante", ["ortolana"] = "Ortolana", [Dagna] = "Dagna",
            [Nello] = "Nello", [Shepherd] = "Pastore", [Poacher] = "Bracconiere", [Double] = "Uno uguale a lui",
            [Trader] = "Carovaniera", [Carter] = "Carrettiere", [Deserter] = "Disertore", [Boy] = "Garzone", [Collector] = "Esattore", ["sgherro"] = "Uomo armato", ["compratore"] = "Uomo armato", ["guardia"] = "Guardia", ["bandito"] = "Bandito", ["ragazzo"] = "Ragazzo", ["ragazza"] = "Ragazza",
            ["affamata"] = "Donna affamata", ["ladro"] = "Ladro", ["complice"] = "Uomo con la pera", ["rivale"] = "Vecchio socio", ["fuggiasca"] = "Fuggiasca", ["scheletro"] = "Custode",
            ["contrabbandiere"] = "Contrabbandiere", ["sonnambulo"] = "Sonnambulo", ["domatore"] = "Signore gentile", [Gorrok] = "Gorrok", [Bolas] = "Bolas",
            [Ringer] = "Campanaro", [TurnChief] = "Capo di turno", [Protector] = "Protettore", [King] = "Re", [Citizen] = "Fornaia", [OldCitizen] = "Signore con il cane", [SiegeFight.Captain] = "Capitana", [SiegeFight.Guard] = "Guardia",
            [Candidates.Isotta] = "Isotta", [Candidates.Grumo] = "Grumo", [Candidates.Pepita] = "Pepita", [Candidates.Corvino] = "Corvino"
        };

        /// <summary>Chi sta davvero al posto di Ottavia e di Nello nella partita in corso (vedi <see cref="Partings"/>). I copioni parlano ai posti: qui si sa a chi.</summary>
        private static string _hers = Ottavia, _his = Nello;

        /// <summary>Da chiamare quando si apre una partita, e quando qualcuno cambia posto.</summary>
        internal static void Sit(PhaseOneState s) => (_hers, _his) = (Partings.Holder(s, Ottavia), Partings.Holder(s, Nello));

        /// <summary>La persona seduta a questo posto; chiunque altro è se stesso.</summary>
        public static string Seated(string id) => id == Ottavia ? _hers : id == Nello || id == "nello" && _his != Nello ? _his : id;

        /// <summary>A questo posto non c'è più, o non c'è adesso, chi c'era all'inizio.</summary>
        public static bool Replaced(string seat) => Seated(seat) != seat;

        /// <summary>Come si chiama chi è seduto lì.</summary>
        public static string Name(string id) => True(Seated(id));

        /// <summary>Come si chiama proprio questa persona, dovunque sia finita.</summary>
        public static string True(string id) => Names.TryGetValue(id ?? "", out var n) ? n : Residents.NameOf(id) ?? Guild.Find(id)?.Name ?? "";

        private static readonly Regex Hers = new Regex(@"\bOttavia\b"), His = new Regex(@"\bNello\b");

        /// <summary>Un testo scritto per Ottavia e Nello, con i nomi di chi c'è adesso.</summary>
        public static string Said(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (_hers != Ottavia) text = Hers.Replace(text, True(_hers));
            return _his != Nello ? His.Replace(text, True(_his)) : text;
        }

        /// <summary>La battuta da mostrare, con i nomi di chi c'è adesso, scelte comprese. Quella vera resta com'è scritta.</summary>
        public static Line Voiced(Line l)
        {
            if (l.Exact || _hers == Ottavia && _his == Nello) return l;
            return new Line(l.Who, Said(l.Text), Array.ConvertAll(l.Choices, c => new Choice { Text = Said(c.Text), Kind = c.Kind, Cost = c.Cost, Devotion = c.Devotion, Bond = c.Bond, Then = c.Then }));
        }
    }

    /// <summary>
    /// I dialoghi dal bozzolo al fuoco sulla strada, uguali alla demo HTML. Ogni discorso si ricostruisce dallo stato e dalle scelte già fatte
    /// (<see cref="PhaseOneState.picks"/>): così si può salvare a qualunque battuta.
    /// </summary>
    public static class Dialogues
    {
        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, Tale = "";

        /// <summary>Sullo schermo nero, prima di tutto.</summary>
        public static readonly string[] Dark =
        {
            "In una rovina lontana da tutto è rimasto lo zaino di un uomo che non è mai tornato a prenderlo.",
            "I tuoi fili si ricordano di lui. Lo rifanno com’era, un pezzo alla volta.",
            "Non è lui. È solo il suo ricordo. Tu lo sai, e lui non deve saperlo per forza."
        };

        /// <summary>Mette in fila le battute; dopo una scelta già fatta aggiunge le sue risposte e continua, altrimenti si ferma lì.</summary>
        internal static List<Line> Chain(PhaseOneState s, params Line[][] parts)
        {
            var all = new List<Line>();
            var pick = 0;
            foreach (var part in parts)
            {
                all.AddRange(part);
                var last = all.Count > 0 ? all[all.Count - 1] : null;
                if (last == null || last.Choices.Length == 0) continue;
                if (pick >= s.picks.Count) return all;
                all.AddRange(last.Choices[s.picks[pick++]].Then);
            }
            return all;
        }

        public static List<Line> Awakening(PhaseOneState s) => Chain(s, new[]
        {
            new Line(M, "Ben svegliato, tesoro. Hai dormito così bene che ho quasi deciso di mangiarti."),
            new Line(F, "Chi c’è? Dove sono... perché ho del filo in bocca?",
                new Choice
                {
                    Text = "«Sono quella che ti ha tenuto in vita.»", Devotion = 1, Note = "Al risveglio lo hai rassicurato, con mezza bugia",
                    Then = new[] { new Line(F, "In vita? Io mi ero solo appoggiato un attimo.") }
                },
                new Choice
                {
                    Text = "«Sono il sogno da cui non ti sei svegliato.»", Devotion = -1, Note = "Al risveglio lo hai spaventato",
                    Then = new[] { new Line(F, "Allora mi sveglio. Adesso."), new Line(F, "...Adesso.") }
                },
                new Choice
                {
                    Text = "Resta in silenzio.", Note = "Al risveglio sei rimasta in silenzio",
                    Then = new[] { new Line(F, "Va bene. Il silenzio è peggio.") }
                })
        }, new[]
        {
            new Line(F, "Ricordo un sogno. C’era un ragno grande come una chiesa, e mi chiamava per nome."),
            new Line(M, "Ti ho tenuto al caldo per anni, piccolo mio. Fuori ti hanno dimenticato tutti, e se urli non verrà nessuno."),
            new Line(F, "E io cosa ci guadagno?"),
            new Line(M, "Un dono, caro: un filo del mio potere. In cambio, quello che ti chiederò al momento giusto."),
            new Line(F, "E se dicessi di no?",
                new Choice
                {
                    Text = "«Allora resta qui con me. Non ti mancherà niente.»", Devotion = 1, Note = "Gli hai fatto accettare il patto con dolcezza",
                    Then = new[] { new Line(F, "Niente tranne le finestre. Va bene, dammi il filo.") }
                },
                new Choice
                {
                    Text = "«Provaci.»", Note = "Lo hai sfidato a dire di no",
                    Then = new[] { new Line(F, "N..."), new Line(F, "No, non mi viene. Va bene. Dammi questo filo.") }
                },
                new Choice
                {
                    Text = "«Non ti stavo chiedendo il permesso.»", Devotion = -1, Note = "Gli hai imposto il patto",
                    Then = new[] { new Line(F, "Ah. Allora sì. Con entusiasmo.") }
                })
        }, new[] { new Line(M, "Bravo, tesoro. Tieni ferme le mani, o le tengo io.") });

        public static readonly Line[] Pact =
        {
            new Line(Tale, "Il patto è fatto. Fosco adesso è il tuo warlock."),
            new Line(F, "Mi formicolano le dita. E viola non è un colore che avevo."),
            new Line(M, "Esci da qui. Dimostrami che lo meriti, o lo riprendo insieme alla mano.")
        };

        /// <summary>Rifatto nel bozzolo dopo una morte nella cripta. La prima volta scopre il patto.</summary>
        public static Line[] Remade(int deaths) => deaths <= 1
            ? new[]
            {
                new Line(F, "Ero morto. Ero proprio morto. Ho visto le mie mani diventare filo."),
                new Line(M, "Succede, tesoro. Ti ho fatto io, e ti rifaccio quante volte voglio."),
                new Line(F, "Fatto? In che senso fatto?"),
                new Line(M, "Nel senso delle calze, caro. Torna alla porta. Lui sanguina ancora.")
            }
            : new[] { new Line(F, "Di nuovo?"), new Line(M, "Di nuovo, piccolo mio. Io ho pazienza. Le tue ossa meno.") };

        public static List<Line> AfterGoblin(PhaseOneState s)
        {
            var l = new List<Line> { new Line(Tale, "Fosco ha usato il tuo potere, e un po’ ne è tornato a te. Il Potere serve di notte: per spaventare, o per mentire.") };
            if (s.deaths == 0) l.Add(new Line(M, "Visto, piccolo mio? Sei stato bravissimo. Cerca di non abituarti a essere vivo."));
            l.Add(new Line(F, "Vedo la luce. Quella vera, credo."));
            return l;
        }

        public static readonly Line[] MeetOttavia =
        {
            new Line(O, "Tu! Quello col filo in testa! Sai combattere?"),
            new Line(F, "Da stamattina."),
            new Line(O, "Non è come sembra. Li ho circondati io.")
        };

        public static string CampTale(PhaseOneState s) => s.roadWon
            ? "I Carovanieri sono ripartiti da poco. Hanno lasciato un fuoco ancora buono."
            : "Fosco si è risvegliato nel bozzolo e ha rifatto tutta la strada. Al vecchio accampamento dei Carovanieri c’è un fuoco acceso.";

        public static List<Line> Camp(PhaseOneState s)
        {
            var open = new List<Line>();
            if (!s.roadWon)
                open.AddRange(new[]
                {
                    new Line(O, "Tu sei morto."), new Line(F, "Un po’."), new Line(O, "Ti ho visto. Ti sei... sfilacciato."), new Line(F, "È una cosa di famiglia."),
                    new Line(O, "Mi hai tenuto occupati quei tre abbastanza da finirli, quindi non urlo. Ottavia. Vado a Gormash.")
                });
            else
            {
                if (s.ottaviaFell) open.AddRange(new[] { new Line(O, "Sono caduta. Se lo racconti, cadi anche tu."), new Line(F, "Non ho visto niente. Avevo gli occhi chiusi.") });
                else open.AddRange(new[] { new Line(O, "Combatti come uno che non sa dove ha le gambe."), new Line(F, "È esattamente così.") });
                open.Add(new Line(O, "Ottavia. Vado a Gormash. C’è lavoro, ed è un paese di orchi, quindi c’è poca fila."));
            }
            open.Add(new Line(O, s.roadWon ? "Prima, là in mezzo, parlavi da solo. Con chi?" : "Però adesso mi dici con chi parlavi, mentre morivi.",
                new Choice
                {
                    Text = "«Dille la verità, caro.»", Kind = "Sussurro", Bond = 1, Note = "Gli hai fatto dire la verità a Ottavia",
                    Then = new[]
                    {
                        new Line(F, "Con una voce. È gentile, poi peggiora."), new Line(O, "Mia nonna ne aveva una uguale. Poi ha bruciato il fienile."),
                        new Line(F, "E poi?"), new Line(O, "Poi niente. Era un brutto fienile.")
                    }
                },
                new Choice
                {
                    Text = "«Dille che pregavi.»", Kind = "Sussurro", Note = "Gli hai fatto dire a Ottavia che pregava",
                    Then = new[] { new Line(F, "Pregavo."), new Line(O, "Quale dio?"), new Line(F, "Uno... con molte gambe."), new Line(O, "Contento tu.") }
                },
                new Choice
                {
                    Text = "«Non sono affari suoi.»", Kind = "Sussurro", Bond = -1, Note = "Gli hai fatto tenere il segreto con Ottavia",
                    Then = new[] { new Line(F, "Non sono affari tuoi."), new Line(O, "No. Ma stanotte dormo con la spada."), new Line(F, "Anch’io dormirei con la tua spada.") }
                }).OnTheirOwn());
            return Chain(s, open.ToArray(), new[]
            {
                new Line(O, "Domani si parte presto. In due si litiga meglio."),
                new Line(Tale, "Ottavia non ha un patto. Combatte e sceglie da sola, e tu non puoi farci niente. Per ora.")
            });
        }

        public static readonly Line[] Arrival =
        {
            new Line(O, "Gormash. Non fissare le zanne."),
            new Line(F, "Le loro o quelle sui tetti?"),
            new Line(O, "Tutte."),
            new Line(Tale, "Oggi cercano un letto e un lavoro, ognuno per conto suo. Le cose che succedono sono più di quelle che puoi guardare."),
            new Line(Tale, "Con «Prendi Fosco» lo muovi tu e lo fai entrare nei luoghi. Se lo lasci, torna a fare di testa sua.")
        };
    }
}
