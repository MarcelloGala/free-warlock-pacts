using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Chi comanda nelle grandi città, e le parole di quando le prendono o ci riprovano. Ogni città ha un sovrano scritto a mano, con la sua mania; il
    /// resto della scena è lo stesso dappertutto.
    /// </summary>
    public static class CrownTales
    {
        private const string M = Cast.Tessitrice, F = Cast.Fosco, O = Cast.Ottavia, N = Cast.Nello, Tale = "";

        /// <summary>Chi comanda in una grande città.</summary>
        public sealed class Ruler
        {
            public string City, CityName, Race, Name, Class, Weapon;
            public bool Female;
            /// <summary>Com'è, in due frasi; e com'è la città da quando ubbidisce alla patrona.</summary>
            public string Who, Since;
            /// <summary>Cosa dice quando entrano, cosa gli rispondono e chi, l'ultima parola, e la resa.</summary>
            public string Hello, Answer, Last, Yield;
            public string Answers = Cast.Fosco;
            /// <summary>La voce, con dentro il disegno e il nome (<see cref="Residents.SpriteOf"/>).</summary>
            public string Voice => Residents.Prefix + $"avv-{Class}-{Race}-{(Female ? "f" : "m")}:{Name}";
        }

        public static readonly Ruler[] Rulers =
        {
            new Ruler
            {
                City = "lanvento", CityName = "Lanvento", Race = "umani", Name = "Duchessa Ilda", Class = "chierico", Female = true, Weapon = "la mazza di famiglia",
                Who = "Comanda la duchessa Ilda, che decide tutto con una moneta. La moneta ha due facce uguali.",
                Hello = "La moneta dice che oggi vinco io. Volete vederla?", Answer = "Da tutte e due le parti, grazie.", Last = "Ecco. Questa domanda non me l’aveva mai fatta nessuno. Guardie!",
                Yield = "Testa. Di nuovo testa. Allora ho perso, e non so come dirglielo.", Since = "La duchessa lancia ancora la moneta. Adesso, prima, aspetta un parere."
            },
            new Ruler
            {
                City = "barrak", CityName = "Barrak", Race = "nani", Name = "Re Bronn", Class = "guerriero", Weapon = "il piccone",
                Who = "Comanda re Bronn, che scava un palazzo sotto al palazzo. In quello di sopra c’è troppa gente.",
                Hello = "Avete sporcato il pavimento. È anche il soffitto di quello di sotto.", Answer = "Ci scusiamo con tutti e due.", Last = "Il soffitto accetta. Il pavimento no.",
                Yield = "Fermi. Se cade una colonna ne cadono undici, e le ho contate io.", Since = "Re Bronn scava ancora. Sotto, adesso, c’è qualcuno che gli tiene la lampada."
            },
            new Ruler
            {
                City = "morezar", CityName = "Morezar", Race = "tiefling", Name = "Zaira la Puntuale", Class = "mago", Female = true, Weapon = "il bastone dei decreti",
                Who = "Comanda Zaira la Puntuale. Le sue leggi scadono ogni sera, e la mattina si rifirma tutto.",
                Hello = "Avevate un appuntamento? È scaduto. Scade tutto.", Answer = "Anche la pena?", Last = "Quella la rinnovo subito.",
                Yield = "Rinnovo. Rinnovo tutto. Dove devo firmare?", Since = "Le leggi di Zaira scadono ancora ogni sera. Una sola no, e Zaira non ricorda di averla scritta."
            },
            new Ruler
            {
                City = "rhessk", CityName = "Rhessk", Race = "dragonidi", Name = "Generale Kardash", Class = "guerriero", Weapon = "lo spadone",
                Who = "Comanda il generale Kardash, che ha vinto trentadue guerre. Trentuna contro lo stesso vicino di casa.",
                Hello = "Trentadue vittorie. Nessuna in salotto, però. Sarà una novità.", Answer = "Anche per il salotto.", Answers = Cast.Ottavia, Last = "Spostate il tappeto. È un regalo.",
                Yield = "Trentadue a uno. Con trentadue a uno si può vivere.", Since = "Kardash dice di aver vinto trentatré guerre. Nessuno lo corregge, nemmeno lui."
            },
            new Ruler
            {
                City = "neroth", CityName = "Neroth", Race = "tiefling", Name = "Contessa Malvina", Class = "chierico", Female = true, Weapon = "il candelabro",
                Who = "Comanda la contessa Malvina, che dorme in una bara per risparmiare le lenzuola. Non è un vampiro: lo ha chiesto a tutti.",
                Hello = "Se avete portato i paletti, vi avverto: gli scherzi li ho già sentiti.", Answer = "Abbiamo portato un filo.", Last = "Questo mi è nuovo. Non mi piace lo stesso.",
                Yield = "Va bene. Basta. Domani mi compro un letto.", Since = "La contessa adesso ha un letto. Ci sogna, per la prima volta, e non sa di chi sono i sogni."
            },
            new Ruler
            {
                City = "fizlina", CityName = "Fizlina", Race = "gnomi", Name = "Pip Settecardini", Class = "mago", Weapon = "la chiave inglese",
                Who = "Comanda Pip Settecardini, che ha costruito un trono capace di decidere da solo. Il trono ha chiesto le sue dimissioni.",
                Hello = "Attenti al trono. Morde chi ha torto, e finora ha morso solo me.", Answer = "Allora resto in piedi.", Last = "Lo dicevo anch’io, i primi tempi.",
                Yield = "Mi arrendo. Anche il trono si arrende. Lui per primo, a dire il vero.", Since = "Il trono decide ancora da solo. Decide quello che vuoi tu, e non morde più nessuno."
            },
            new Ruler
            {
                City = "ficodolce", CityName = "Ficodolce", Race = "halfling", Name = "Balia Prugna", Class = "bardo", Female = true, Weapon = "il mestolo grande",
                Who = "Comanda la balia Prugna, e le leggi si fanno a pranzo. Chi non mangia è un traditore.",
                Hello = "Siete venuti a farmi la guerra, e siete magri. Prima si mangia.", Answer = "C’è tempo?", Last = "No. È questo che mi fa arrabbiare.",
                Yield = "Basta, basta. Si fredda.", Since = "Prugna cucina ancora per tutti. Da un po’ mette un piatto in più, e non dice per chi."
            },
            new Ruler
            {
                City = "zuggul", CityName = "Zuggul", Race = "orchi", Name = "Gruk il Mite", Class = "barbaro", Weapon = "l’ascia dei consigli",
                Who = "Comanda Gruk il Mite, che ha tolto la pena di morte. Adesso è solo consigliata.",
                Hello = "Io non vi faccio del male. Vi consiglio di farvelo da soli.", Answer = "Che pensiero gentile.", Answers = Cast.Ottavia, Last = "Me lo dicono tutti. Una volta sola, di solito.",
                Yield = "Va bene. Vi consiglio di smettere. Per favore.", Since = "Gruk non consiglia più niente. Prima di parlare chiede il permesso, piano, a un muro."
            },
            new Ruler
            {
                City = "erionde", CityName = "Eriondë", Race = "elfi", Name = "Reggente Sililla", Class = "mago", Female = true, Weapon = "lo scettro di un altro",
                Who = "Comanda la reggente Sililla, in attesa che il re torni dal bagno. È lì da ottant’anni.",
                Hello = "Il re vi riceve appena esce. Vi conviene sedervi.", Answer = "Da quanto è dentro?", Last = "Che domanda poco educata. Guardie.",
                Yield = "Diteglielo voi, al re. Io non ho più il coraggio di bussare.", Since = "Sililla bussa a quella porta ogni mattina. Da qualche giorno qualcuno risponde, e non è il re."
            },
            new Ruler
            {
                City = "porto", CityName = "Porto Malvento", Race = "umani", Name = "Ammiraglio Oreste", Class = "guerriero", Weapon = "la sciabola",
                Who = "Comanda l’ammiraglio Oreste, che soffre il mare. Dà gli ordini da una finestra che guarda un muro.",
                Hello = "Non muovetevi tutti insieme. Mi gira la stanza.", Answer = "La stanza è ferma.", Last = "Dicono sempre così, prima dell’onda.",
                Yield = "Mi siedo. Non è una resa. Be’, sì. Ma soprattutto mi siedo.", Since = "All’ammiraglio non gira più la stanza. Qualcuno la tiene ferma, e lui non chiede chi."
            },
            new Ruler
            {
                City = "gromrak", CityName = "Gromrak", Race = "nani", Name = "Dorna la Contabile", Class = "ladro", Female = true, Weapon = "il tagliacarte",
                Who = "Comanda Dorna la Contabile, che segna i debiti di tutti. Anche dei morti: dice che sono i più puntuali.",
                Hello = "Per essere entrati qui mi dovete tre inchini.", Answer = "Segna.", Answers = Cast.Ottavia, Last = "Segno. Con gli interessi.",
                Yield = "Siamo pari. Non lo dico mai. Siamo pari.", Since = "In fondo al libro di Dorna c’è un conto nuovo. È il suo, e non riesce a leggere a chi lo deve."
            },
            new Ruler
            {
                City = "maloth", CityName = "Maloth", Race = "tiefling", Name = "Ezer l’Incredulo", Class = "ladro", Weapon = "lo stiletto",
                Who = "Comanda Ezer l’Incredulo, che crede solo a quello che vede. Ha fatto togliere le tende a tutta la città.",
                Hello = "Una padrona nei sogni? Bella storia. Fatemela vedere.", Answer = "Poi però la vede.", Last = "È quello che ho chiesto.",
                Yield = "Ho visto. Ho visto. Adesso vorrei smettere.", Since = "Ezer ha rimesso le tende. Le tiene chiuse, e di notte non guarda mai in alto."
            },
            new Ruler
            {
                City = "valcorna", CityName = "Valcorna", Race = "nani", Name = "Mastro Ulf", Class = "bardo", Weapon = "il corno",
                Who = "Comanda mastro Ulf, che ha suonato il corno della valle una volta sola. Aspetta ancora che rispondano.",
                Hello = "Siete voi quelli che ho chiamato? Ci avete messo quarant’anni.", Answer = "C’era fango.", Last = "Non siete voi. Peccato, il corno era così bello.",
                Yield = "Lo sapevo che non dovevo suonarlo.", Since = "Ulf ha suonato il corno un’altra volta. Gli hanno risposto, e da allora sorride sempre."
            },
            new Ruler
            {
                City = "gorthar", CityName = "Gorthar", Race = "orchi", Name = "Ushka Bracciolungo", Class = "barbaro", Female = true, Weapon = "il braccio buono",
                Who = "Comanda Ushka Bracciolungo. I capitribù erano sei: gli altri cinque hanno perso a braccio di ferro.",
                Hello = "Si fa a braccio di ferro, oppure male. Scegliete, tanto è uguale.", Answer = "Male, grazie.", Answers = Cast.Ottavia, Last = "Mi piaci. Peccato.",
                Yield = "Era l’altro braccio. Quello buono è l’altro. Va bene, va bene.", Since = "Ushka sfida ancora tutti a braccio di ferro. Di notte perde, contro qualcuno che di braccia ne ha otto."
            },
            new Ruler
            {
                City = "portosalso", CityName = "Porto Salso", Race = "tiefling", Name = "Salvo Trerate", Class = "bardo", Weapon = "il bastone da passeggio",
                Who = "Comanda Salvo Trerate, che ha venduto il porto tre volte. I tre padroni non si sono ancora incontrati.",
                Hello = "Vi piace il palazzo? Ve lo vendo.", Answer = "Quanto?", Last = "Vedete? Con le persone educate si parla. Guardie, il contratto. Quello con la punta.",
                Yield = "Venduto! Fermi, venduto. A voi. È l’ultima volta, giuro.", Since = "Salvo ha venduto il porto una quarta volta. Stavolta chi l’ha comprato è venuto a ritirarlo."
            },
            new Ruler
            {
                City = "malakos", CityName = "Malakos", Race = "tiefling", Name = "Inquisitrice Vesna", Class = "paladino", Female = true, Weapon = "la spada della verità",
                Who = "Comanda l’inquisitrice Vesna, che cerca spie da vent’anni. Ne ha trovata una, ed era la sua.",
                Hello = "Lo sapevo. Sono vent’anni che lo dico. Siete in ritardo, ma avevo ragione io.", Answer = "Complimenti.", Last = "Grazie. Prendeteli.",
                Yield = "Avevo ragione. Scrivetelo da qualche parte. Ho perso, ma avevo ragione.", Since = "Vesna cerca ancora le spie. La sera fa rapporto, e non si chiede a chi."
            },
            new Ruler
            {
                City = "porto_valvento", CityName = "Porto Valvento", Race = "umani", Name = "Governatrice Bice", Class = "ranger", Female = true, Weapon = "il manico dell’ombrello",
                Who = "Comanda la governatrice Bice, che ha tassato il vento. Quando non soffia lo cerca casa per casa.",
                Hello = "Avete fatto entrare uno spiffero. Sono quattro monete.", Answer = "Non è nostro.", Last = "Dicono tutti così. Perquisiteli.",
                Yield = "Tenetevi la città. Tenetevi lo spiffero. Siamo pari.", Since = "Bice ha tolto la tassa sul vento. Ha messo quella sui sogni, e la riscuote per conto di qualcuno."
            },
            new Ruler
            {
                City = "porto_grashrok", CityName = "Porto Grashrok", Race = "orchi", Name = "Capitan Murg", Class = "guerriero", Weapon = "l’uncino",
                Who = "Comanda capitan Murg, che ha perso la nave e dà gli ordini al palazzo. Dice che prima o poi salpa.",
                Hello = "Siete saliti a bordo senza permesso. Da noi si finisce in acqua.", Answer = "Siamo in collina.", Last = "Per ora.",
                Yield = "Abbandonate la nave! Prima io. No, io per ultimo. Com’era?", Since = "Murg dice che il palazzo si è mosso, di poco. Ha ragione, e non sa chi rema."
            }
        };

        public static Ruler Of(string city) => Array.Find(Rulers, r => r.City == city) ?? throw new ArgumentException("Nessuno comanda a " + city);

        /// <summary>«seconda», «terza»: Altamura è la prima.</summary>
        public static string Count(int cities) => cities switch { 1 => "prima", 2 => "seconda", 3 => "terza", 4 => "quarta", 5 => "quinta", _ => "ennesima" };

        /// <summary>Com'è la città da quando è della patrona.</summary>
        public static string Since(CrownState c) => c.fresh ? $"Comanda {Crowns.Who(c.ruler)}. Dice che i consigli migliori arrivano di notte, e li segue tutti."
            : c.named ? $"{Cast.True(c.ruler)} recita ancora la parte del re. Le battute nuove arrivano di notte, e non ne sbaglia una." : Of(c.id).Since;

        /// <summary>Quello che ci ha lasciato un Lord rivale, e cosa cambia nel palazzo.</summary>
        public static string Gift(string lord) => lord == Rivals.Hunger ? "Il pane alle guardie lo porti tu. Il giorno dell’ordine non arriva, e sono tutte più deboli."
            : lord == Rivals.Ash ? "Il re conosce già il finale, e si arrende molto prima. Una guardia ha perso la parte ed è andata a casa." : "Una guardia è ferma da giorni con la mano sulla maniglia, e non conta più. Un’altra ci metterà un po’ a muoversi.";

        /// <summary>Cosa cambia ogni filo, a parole.</summary>
        public static string Effect(string thread)
        {
            if (thread == Crowns.Memory) return "Qualcuno, da cento anni, lascia una porta aperta e non sa perché. La guardia di quella porta dorme benissimo.";
            var who = Crowns.Who(thread);
            if (thread.StartsWith(Crowns.Guest, StringComparison.Ordinal)) return $"{who} ha dato appuntamento a una guardia, dall’altra parte della città.";
            return Residents.NameOf(thread) == null ? Villages.Effect(thread) : Crowns.HelpOf(thread) switch
            {
                Villages.Help.Sleepy => $"{who} ha portato del vino alle guardie. Una ha ringraziato, e ha appoggiato la testa un momento.",
                Villages.Help.Blunt => $"{who} ha scambiato le spade buone con quelle della parata: al primo colpo si spezzano.",
                Villages.Help.Weak => $"{who} ha suonato il tamburo sotto la caserma, tre notti di fila. Le guardie sono stanche morte.",
                _ => $"{who} ha denunciato un furto inventato. Una guardia sta ancora prendendo appunti."
            };
        }

        /// <summary>Nello non c'è ancora: le sue battute si saltano.</summary>
        private static Line[] Heard(PhaseOneState s, IEnumerable<Line> lines) => lines.Where(l => l.Who != N || s.WithNello).ToArray();

        // ---------------------------------------------------------------- la vigilia

        public static List<Line> Council(PhaseOneState s)
        {
            var c = Crowns.Ordered(s);
            var city = Crowns.Name(c.id);
            var l = new List<Line>();
            if (c.failed > 0)
                l.AddRange(new[] { new Line(F, $"Dobbiamo riprovarci. {city}."), new Line(O, "L’altra volta ci hanno buttati fuori dalla finestra."), new Line(F, "Era aperta. È già qualcosa.") });
            else
            {
                l.Add(new Line(Tale, $"Dalla locanda si vede il palazzo di {city}. È molto alto. Fosco guarda anche i propri stivali, per confronto."));
                l.Add(c.forced ? new Line(F, "Dobbiamo prendere tutto questo. Io ho detto di no. Le mie gambe hanno detto di sì.") : new Line(F, "Dobbiamo prendere tutto questo. Me l’ha chiesto lei. Con garbo."));
                l.AddRange(new[]
                {
                    new Line(O, "E l’esercito?"), new Line(F, "Niente esercito. Siamo già dentro."), new Line(O, "Siamo in locanda, Fosco."), new Line(F, "Appunto. È dentro."),
                    new Line(N, "Qui abbiamo aiutato qualcuno. Per bene, intendo."), new Line(F, "Sì. Adesso ce lo ricambiano. Per bene un po’ meno.")
                });
            }
            l.Add(new Line(Tale, c.named ? $"Comanda {Cast.True(c.ruler)}. Lo ha messo lì una storia, e il nome l’hai scelto tu." : Of(c.id).Who));
            if (Crowns.Rival(s, c.id) is { } lord) l.Add(new Line(Tale, Gift(lord)));
            l.AddRange(c.threads.Select(t => new Line(Tale, Effect(t))));
            l.Add(new Line(O, "E da dove si entra?",
                new Choice
                {
                    Text = "«Dalle cucine, caro. Di notte i palazzi russano.»", Kind = "Una guardia dorme", Fact = Crowns.ByKitchen, Note = $"A {city} li hai fatti entrare dalle cucine",
                    Then = new[] { new Line(F, "Dalle cucine."), new Line(O, "Finalmente un piano con dentro qualcosa da mangiare.") }
                },
                new Choice
                {
                    Text = "«Dal portone, tesoro. Che vi guardino bene.»", Kind = $"Nessun aiuto, ma alla fine +{Crowns.Watched} Potere", Fact = Crowns.ByDoor, Note = $"A {city} li hai fatti entrare dal portone",
                    Then = new[] { new Line(F, "Dal portone. Devo pulirmi gli stivali?"), new Line(O, "Tu sì.") }
                }));
            return Dialogues.Chain(s, Heard(s, l));
        }

        // ---------------------------------------------------------------- il palazzo

        public static Line[] Palace(PhaseOneState s)
        {
            var c = Crowns.Ordered(s);
            var r = Of(c.id);
            if (c.failed > 0) return new[] { new Line(c.ruler, "Di nuovo voi. Avevo fatto cambiare la serratura."), new Line(F, "Bella. Un po’ rigida."), new Line(c.ruler, "Era quello il punto. Guardie!") };
            var enter = new Line(Tale, s.Has(Crowns.ByDoor) ? "Entrano dal portone, a mezzogiorno. Qualcuno annuncia i loro nomi, e ne sbaglia uno." : "Passano dalle cucine, poi da una scala stretta. In fondo c’è la sala del trono, e qualcuno è ancora sveglio.");
            if (c.named)
                return new[]
                {
                    enter, new Line(c.ruler, "Questa scena non la conosco. Chi l’ha scritta?"), new Line(F, "Una che conosco io."), new Line(c.ruler, "Allora so come finisce. Ma la devo fare lo stesso."),
                    new Line(Tale, "Ha in testa una corona di cenere. Quando si alza ne cade un po’, e tutti fanno finta di niente.")
                };
            return new[] { enter, new Line(c.ruler, r.Hello), new Line(r.Answers, r.Answer), new Line(c.ruler, r.Last) };
        }

        public static (string opening, string ending) Words(PhaseOneState s) => ("Chiedo scusa per il tappeto. Lo dico adesso, che è ancora intero.", "Il tappeto no. Il resto si può ancora usare.");

        // ---------------------------------------------------------------- la corona

        public static List<Line> Throne(PhaseOneState s)
        {
            var c = Crowns.Ordered(s);
            var heir = Crowns.Heir(c);
            var many = Crowns.Held(s) + 1;
            var l = new List<Line>
            {
                new Line(c.ruler, c.named ? "E il re si siede, e la città si inchina. No, aspettate. Era il contrario." : Of(c.id).Yield),
                new Line(Tale, "Fosco si siede sul primo gradino. Dalla manica gli scende un filo, e trova da solo la crepa sotto al trono."),
                new Line(M, $"Eccola. La {Count(many)}. Ci sta comoda anche la culla, piccolo mio."),
                new Line(N, "Di chi è la voce che non ho sentito?"), new Line(F, "Di nessuno. Non rispondere, comunque.")
            };
            var stays = new Choice
            {
                Text = "«Chi c’era già, caro. Una testa abituata alla corona fa meno domande.»", Kind = $"Il nido rende {Crowns.Old} al giorno", Fact = Crowns.Kept, Note = $"A {Crowns.Name(c.id)} hai lasciato sul trono chi c’era",
                Then = new[]
                {
                    new Line(Tale, "Un filo sale lungo la schiena del trono, piano, e si annoda dove finiscono i capelli."), new Line(c.ruler, "Che strano. Mi sento meglio di prima."), new Line(O, "Io no."), new Line(F, "Passa. Credo.")
                }
            };
            var changes = heir == null ? null : new Choice
            {
                Text = $"«{Upper(Crowns.Who(heir))}. Un trono è un bel modo di restituire un favore.»", Kind = $"Il nido rende {Crowns.New} al giorno, ma in città +{Crowns.Gossip} Sospetto", Fact = Crowns.Crowned,
                Note = $"A {Crowns.Name(c.id)} hai messo sul trono {Crowns.Who(heir)}",
                Then = new[]
                {
                    new Line(Tale, $"Vanno a chiamare {Crowns.Who(heir)}. Arriva in ciabatte, e si siede in punta, come su una sedia d’altri."), new Line(O, "E chi c’era prima?"), new Line(F, "Gli troviamo un orto."),
                    new Line(c.ruler, "Un orto. In effetti un orto.")
                }
            };
            l.Add(new Line(O, "E adesso lì sopra chi ci va?", changes == null ? new[] { stays } : new[] { stays, changes }));
            return Dialogues.Chain(s, Heard(s, l), many >= Ages.Cities
                ? new[] { new Line(M, "Cinque. Contale con me, piccolo mio."), new Line(F, "Cinque. Non mi sento diverso."), new Line(M, "Tu no.") }
                : new[] { new Line(Tale, "Le candele del palazzo si spengono una alla volta, dall’alto. Domani sembrerà una decisione della città.") });
        }

        private static string Upper(string t) => char.ToUpper(t[0]) + t.Substring(1);

        /// <summary>La mattina dopo, sullo schermo nero.</summary>
        public static string Morning(CrownState c) => $"La mattina dopo, a {Crowns.Name(c.id)}, hanno dormito tutti bene. " + Since(c);

        // ---------------------------------------------------------------- se va male

        /// <summary>Hanno perso l'ultima volta che hanno provato a prendere una grande città.</summary>
        public const string Fell = "citta-persa";

        public static List<Line> Retreat(PhaseOneState s)
        {
            // L'ordine è già caduto: conta la città in cui sono.
            var c = Crowns.Look(s, s.world.at);
            var l = Plea.Spared(s, Fell) ? Plea.Told(s, "un vicolo dietro al palazzo").ToList() : new List<Line>
            {
                new Line(Tale, "Due giorni dopo Fosco li ritrova in un vicolo dietro al palazzo. Qualcuno, da una finestra, ha buttato giù una coperta."), new Line(F, "Abbiamo vinto?"),
                new Line(O, "Abbiamo una coperta."), new Line(N, "È una buona coperta.")
            };
            if (c.torn.Length > 0) l.Add(new Line(Tale, $"{Upper(Crowns.Who(c.torn))} non c’è più per nessuno. Un filo si è strappato."));
            l.Add(new Line(F, "Ci serve un altro amico. Chi ha bisogno di qualcosa, qui?"));
            return Dialogues.Chain(s, Heard(s, l));
        }
    }
}
