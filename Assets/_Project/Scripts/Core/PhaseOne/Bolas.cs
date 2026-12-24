using System;
using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>A che punto è la storia con Bolas. Si salva con il resto della partita.</summary>
    [Serializable]
    public sealed class BolasState
    {
        /// <summary>Quante volte lo hanno incontrato, da 0 a 4.</summary>
        public int met;
        /// <summary>Quale cosa inutile gli hanno dato la prima volta (indice in <see cref="Bolas.Trinkets"/>).</summary>
        public int trinket;
        /// <summary>Se ne sono andati dopo l'ultimo incontro: resta da raccontare la mattina.</summary>
        public bool gone;
        /// <summary>Le cose che Fosco si porta dietro per via di Bolas (vedi le costanti di <see cref="Bolas"/>).</summary>
        public List<string> things = new List<string>();
    }

    /// <summary>
    /// Bolas, il gufo dell'alba: non è un nemico. Mentre il gruppo è accampato in viaggio può arrivare tra le 4:20 e le 8, al massimo quattro volte
    /// e mai due nella stessa notte. Questa storia capita una volta per ogni warlock: oggi il warlock è solo Fosco, quindi sta nello stato della partita.
    /// Con più warlock ognuno avrà il suo <see cref="BolasState"/>. Ogni volta scambia quello che gli hanno dato la volta prima.
    /// </summary>
    public static class Bolas
    {
        public const int Meetings = 4;
        /// <summary>Le 4:20, e l'ora oltre la quale non arriva più (alle 8 il gruppo riparte).</summary>
        public const float From = 4 + 1 / 3f, LastArrival = 7.5f;
        /// <summary>Quanto è facile che arrivi, in una notte in cui può farlo.</summary>
        public const double Chance = 0.4;

        public const string Trinket = "cianfrusaglia", Flask = "fiaschetta", Lamp = "lampada", Stone = "pietra", Holding = "borsa-conservante";

        /// <summary>Le cose inutili tra cui scegliere la prima volta: con l'articolo, e come "il tuo/la tua".</summary>
        public static readonly (string name, string his)[] Trinkets =
        {
            ("uno stuzzicadenti", "il suo stuzzicadenti"), ("uno spazzolino", "il suo spazzolino"), ("una moneta che non vale niente", "la sua moneta")
        };

        private const string B = Cast.Bolas, F = Cast.Fosco, O = Cast.Ottavia, Tale = "";

        public static bool Has(PhaseOneState s, string thing) => s.bolas.things.Contains(thing);

        // ---------------------------------------------------------------- quando arriva

        /// <summary>Può arrivare solo se hanno già quello che sta per chiedere.</summary>
        public static bool CanCome(PhaseOneState s) => s.bolas.met switch
        {
            0 => true,
            1 => Has(s, Lamp),
            2 => Has(s, Stone),
            3 => true,
            _ => false
        };

        /// <summary>
        /// Una notte al campo è andata avanti fino a <see cref="PhaseOneState.Hour"/>. Il dado si tira una volta sola, quando passano le 4:20.
        /// Se arriva, l'orologio si ferma all'ora in cui lo vedono.
        /// </summary>
        public static bool Comes(PhaseOneState s, float before)
        {
            // La sera prima di mezzanotte l'ora è più alta: le 4:20 devono ancora venire.
            var passed = s.Hour >= From && s.Hour < 12 && (before < From || before > 12);
            if (!passed || !CanCome(s) || s.dice.NextDouble() >= Chance) return false;
            s.Hour = From + (LastArrival - From) * (float)s.dice.NextDouble();
            return true;
        }

        /// <summary>Arrivati da qualche parte: tra uno scambio e l'altro trovano la cosa che lui chiederà.</summary>
        public static void Arrive(PhaseOneState s)
        {
            if (s.bolas.met == 1 && !Has(s, Lamp)) Find(s, Lamp, "Fosco ha trovato una lampada senza padrone, e se l’è tenuta");
            else if (s.bolas.met == 2 && !Has(s, Stone)) Find(s, Stone, "Fosco ha raccolto una pietra con un segno sopra. Non serve a niente");
        }

        private static readonly string[] TrinketItems = { "stuzzicadenti", "spazzolino", "moneta-falsa" };

        /// <summary>
        /// Mette nell'inventario le cose di Bolas che Fosco ha, e toglie quelle che ha dato via. La storia si regge su <see cref="BolasState.things"/>:
        /// così vale anche per le partite salvate prima, e se l'inventario era pieno la cosa compare appena c'è posto.
        /// </summary>
        public static void Pack(PhaseOneState s)
        {
            string Item(string thing) => thing == Trinket ? TrinketItems[s.bolas.trinket] : thing == Stone ? "pietra-segno" : thing;
            var mine = s.bolas.things.ConvertAll(Item);
            foreach (var i in Items.All)
            {
                if (!i.Story) continue;
                if (!mine.Contains(i.Id)) s.Take(i.Id);
                else if (s.Count(i.Id) == 0) s.Give(i.Id);
            }
        }

        private static void Find(PhaseOneState s, string thing, string note)
        {
            s.bolas.things.Add(thing);
            Pack(s);
            s.notes.Add(note);
        }

        // ---------------------------------------------------------------- gli scambi

        /// <summary>Finisce il discorso: le cose passano di mano. Da chiamare prima di cambiare tappa, finché le scelte ci sono ancora.</summary>
        public static void Close(PhaseOneState s)
        {
            var b = s.bolas;
            void Give(string thing) => b.things.Remove(thing);
            switch (b.met++)
            {
                case 0:
                    b.trinket = s.picks.Count > 0 ? s.picks[0] : 0;
                    b.things.Add(Flask);
                    s.notes.Add($"Un gufo di nome Bolas ha voluto {Trinkets[b.trinket].name}, e in cambio ha dato una fiaschetta d’argento");
                    break;
                case 1:
                    Give(Lamp);
                    b.things.Add(Trinket);
                    s.notes.Add("Bolas ha voluto la lampada, e ha restituito " + Trinkets[b.trinket].his.Replace("suo", "vecchio").Replace("sua", "vecchia"));
                    break;
                case 2:
                    Give(Stone);
                    b.things.Add(Lamp);
                    s.notes.Add("Bolas ha ridato la lampada in cambio della pietra con il segno");
                    break;
                case 3:
                    b.things.Add(Holding);
                    b.gone = true;
                    s.notes.Add("Bolas ha perso la pietra. Al suo posto ha dato una Borsa Conservante");
                    break;
            }
            Pack(s);
        }

        /// <summary>
        /// Fosco ha la Borsa Conservante: il suo inventario non ha limiti (vedi <see cref="PhaseOneState.Bag"/>).
        /// </summary>
        public static bool EndlessInventory(PhaseOneState s) => Has(s, Holding);

        /// <summary>Quello che le sue cose cambiano in battaglia: nella fiaschetta ci sta una pozione in più.</summary>
        public static void Equip(PhaseOneState s, Fighter f)
        {
            if (Has(s, Flask)) f.potions++;
        }

        /// <summary>Le righe per il diario, una per cosa.</summary>
        public static IEnumerable<string> Pockets(PhaseOneState s)
        {
            foreach (var thing in s.bolas.things)
                yield return thing switch
                {
                    Flask => "La fiaschetta d’argento di Bolas: ci sta una pozione in più a scontro.",
                    Lamp => "Una lampada. Fa luce, quando ne ha voglia.",
                    Stone => "Una pietra con un segno sopra. Non serve a niente.",
                    Holding => "Una Borsa Conservante. Dentro ci sta tutto: il suo inventario è infinito.",
                    _ => Capital(Trinkets[s.bolas.trinket].name) + ". È tornato indietro."
                };
        }

        private static string Capital(string t) => char.ToUpper(t[0]) + t.Substring(1);

        // ---------------------------------------------------------------- cosa dice

        public static List<Line> Talk(PhaseOneState s) => s.bolas.met switch
        {
            0 => First(s),
            1 => Second(s),
            2 => Third(s),
            _ => Fourth(s)
        };

        private static List<Line> First(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Il fuoco è basso e il bosco intorno è nero. Sull’albero secco, in alto, c’è un gufo con la pipa. Un attimo fa non c’era."),
            new Line(B, "Buongiorno. Non vi alzate, e non salite. Quel cespuglio è vostro?"),
            new Line(O, "È un cespuglio."),
            new Line(B, "È quello che sembra. Un attimo, scusate."),
            new Line(Tale, "Guarda il cespuglio. Guarda dietro di sé. Riguarda il cespuglio, di scatto, per coglierlo sul fatto."),
            new Line(B, "Fermo. È rimasto fermo. Bene. Mi chiamo Bolas. Quasi sempre."),
            new Line(F, "E gli altri giorni?"),
            new Line(B, "Gli altri giorni non sono sicuro che ci siano. Questo sasso era qui anche prima? Non rispondete. Lo ha sentito, il sasso."),
            new Line(Tale, "Bussa sul ramo due volte, aspetta, e si raddrizza in bocca la pipa spenta con molta dignità."),
            new Line(B, "Il ramo è pieno. Ottimo. Allora possiamo parlare d’affari. Mi serve una cosa piccola, inutile e vera. In cambio do questa fiaschetta. È d’argento, tiene bene, l’ho interrogata. Mettete la vostra cosa nel cestino e fate tre passi indietro. Tre."),
            new Line(F, "Dal ramo scende un cestino legato a uno spago. Una fiaschetta d’argento, per una cosa inutile?",
                Offer(0, "Il cestino risale. Annusa lo stuzzicadenti, poi lo appoggia al ramo per vedere se affonda."),
                Offer(1, "Il cestino risale. Conta le setole dello spazzolino. Le riconta. Il numero è lo stesso, e la cosa lo commuove quasi."),
                Offer(2, "Il cestino risale. Batte la moneta sul ramo, ascolta il rumore, la batte un’altra volta. Lo stesso rumore."))
        }, new[]
        {
            new Line(B, "Questa c’è. Si sente che c’è. La fiaschetta è nel cestino, è stato un piacere, non guardate l’albero a sinistra."),
            new Line(F, "Perché? Cos’ha l’albero?"),
            new Line(B, "Prima era a destra.")
        });

        private static Choice Offer(int i, string check) => new Choice
        {
            Text = $"Dagli {Trinkets[i].name}.", Kind = "Scambia", Then = new[] { new Line(Tale, check) }
        };

        private static List<Line> Second(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Non è ancora giorno. In cima all’albero secco due occhi rossi e spalancati passano da un tronco all’altro."),
            new Line(B, "Quattordici. Buongiorno. Quattordici, tenetelo a mente anche voi."),
            new Line(O, "Bolas. Che cosa stai facendo?"),
            new Line(B, "Il conto degli alberi. L’altra notte erano tredici e il cielo aveva una piega, lassù, vicino alla stella brutta. Adesso è stirato. Chi stira il cielo, di notte? Per dire."),
            new Line(F, "Forse era una nuvola."),
            new Line(B, "Forse. È una parola che usano molto, le nuvole."),
            new Line(Tale, "Si volta di colpo verso il buio. Nel buio non c’è niente. Lui gli fa un cenno educato lo stesso."),
            new Line(B, $"Veniamo a noi. Ho qui {Trinkets[s.bolas.trinket].his}. Funzionava benissimo, ma di notte non si vede, e se non si vede chi mi dice che c’è? Mi serve la vostra lampada."),
            new Line(F, "Come sai che abbiamo una lampada?",
                new Choice { Text = "Dagli la lampada.", Kind = "Scambia", Then = new[] { new Line(B, "Il cestino risale. Fa un’ombra. Una sola, dalla parte giusta. Meraviglioso.") } },
                new Choice
                {
                    Text = "Prima chiedigli che cosa ci deve illuminare.", Kind = "Chiedi",
                    Then = new[] { new Line(B, "Gli angoli. Fuori non ce ne sono, dicono. Appunto."), new Line(Tale, "La lampada sale piano nel cestino. Lui la aspetta con tutte e due le ali aperte, come si aspetta un neonato.") }
                })
        }, new[]
        {
            new Line(B, $"Ecco {Trinkets[s.bolas.trinket].his}. È lo stesso, l’ho segnato. Ho cancellato il segno, per non rovinarlo."),
            new Line(Tale, "Vola via facendo luce dietro di sé. Mai davanti."),
            new Line(O, "Sono dodici, gli alberi."), new Line(F, "Non dirglielo.")
        });

        private static List<Line> Third(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Una luce passa tra gli alberi, si ferma, torna indietro, si ferma. Bolas si posa sull’albero secco volando all’indietro."),
            new Line(B, "Buongiorno. Volo così perché il bosco, quando non lo guardo, si accorcia. Ne ho le prove. Le avevo."),
            new Line(O, "Da quanto sei sveglio?"),
            new Line(B, "Dalle quattro e venti. È sempre dalle quattro e venti. Sentite questo silenzio? È lo stesso di ieri. Identico. Lo stanno riusando."),
            new Line(Tale, "Spegne la lampada. La riaccende. Guarda se intorno qualcosa ha cambiato posto. Si sistema le penne del petto."),
            new Line(B, "La lampada non va. Fa vedere le cose, sì, ma le fa vedere tutte allo stesso modo, quelle che ci sono e le altre. Ve la rendo. Mi serve una pietra. Con un segno sopra. Grigia, piatta, brutta."),
            new Line(F, "Ne ho una. Credevo che non servisse a niente."),
            new Line(B, "A niente! Proprio quella. Una cosa finta servirebbe a qualcosa.",
                new Choice { Text = "Dagli la pietra.", Kind = "Scambia", Then = new[] { new Line(Tale, "La pietra sale nel cestino. Bolas passa la punta dell’ala sul segno, una volta sola. Per qualche secondo non controlla niente.") } },
                new Choice
                {
                    Text = "Chiedigli che cosa vuol dire il segno.", Kind = "Chiedi",
                    Then = new[] { new Line(B, "Vuol dire che qualcuno era qui e aveva una punta. È moltissimo. Lei lo sa quante cose non hanno nemmeno quello?"), new Line(Tale, "Tira su la pietra con lo spago e la pesa, prima su un’ala e poi sull’altra.") }
                })
        }, new[]
        {
            new Line(B, "Pesa uguale da tutte e due le parti. Grazie. Riprendete la lampada, e se vi mostra una porta in mezzo al bosco non è mia."),
            new Line(Tale, "Riparte all’indietro, salutando con la pipa. Si sente un ramo rompersi, poi le sue scuse al ramo.")
        });

        private static List<Line> Fourth(PhaseOneState s) => Dialogues.Chain(s, new[]
        {
            new Line(Tale, "Bolas è già sull’albero. Ha spezzato tutti i rametti secchi, e li ha rimessi in fila in ordine di grandezza."),
            new Line(B, "Buongiorno. Ho perso la pietra. Lo dico subito, così è detto."),
            new Line(F, "Quella con il segno? Ti aiutiamo a cercarla."),
            new Line(B, "Ho cercato. Ho cercato qui, ho cercato dove ero ieri, e dove ero ieri non c’è più nemmeno il posto. Quell’ombra vi segue? No. È del palo. Il palo è vostro?"),
            new Line(O, "È nostro. Scendi, Bolas. Siediti un momento."),
            new Line(B, "Scendere è il modo in cui comincia il basso. Quindi non ho niente da scambiare, ed è una cosa molto poco seria. Ho solo questa."),
            new Line(Tale, "Cala dal ramo una borsa di tela, vecchia e floscia. Quando lo spago si allenta, tira un sospiro."),
            new Line(B, "Ci ho messo dentro un’ala per cercare il fondo. Poi un ramo. Poi un ramo più lungo. Il fondo non c’è. Io una cosa senza fondo non la posso tenere, capite? A me non serve. Dicono che sia rarissima.",
                new Choice { Text = "Accettala e ringrazialo.", Kind = "Accetta", Then = new[] { new Line(B, "Prego. Se dentro sentite bussare, non sono io. Credo.") } },
                new Choice
                {
                    Text = "Digli che non gli hai dato niente in cambio.", Kind = "Accetta",
                    Then = new[] { new Line(B, "Mi avete dato una pietra. Che io l’abbia persa è un problema tra me e la pietra.") }
                })
        }, new[]
        {
            new Line(Tale, "Si liscia le penne che ha, bussa sul ramo due volte. Aspetta la risposta più a lungo del solito."),
            new Line(B, "Bene. Buongiorno a tutti. Anche al palo.")
        });

        /// <summary>
        /// La mattina dopo l'ultimo incontro. Si dice cosa è successo, non come. Il perché non c'è ancora: lo deve decidere Tosca, e qui nessuno lo sa.
        /// </summary>
        public static List<Line> Morning(PhaseOneState s) => new List<Line>
        {
            new Line(Tale, "Quando fa chiaro trovano la pipa sotto l’albero secco. È spenta, come sempre, ma pulita con cura."),
            new Line(Tale, "Bolas è poco lontano. Si è tolto la vita."),
            new Line(O, "Era lassù. Un’ora fa era lassù."),
            new Line(F, "Ha salutato anche il palo."),
            new Line(Tale, "Nessuno dei due sa perché. Lo seppelliscono sotto un albero, e Ottavia ci mette sopra una pietra. Fosco ci incide un segno."),
            new Line(Tale, "Ripartono tardi. Prima di andare, Fosco bussa sul tronco due volte.")
        };

        /// <summary>L'ultima mattina è raccontata.</summary>
        public static void Bury(PhaseOneState s)
        {
            s.bolas.gone = false;
            s.notes.Add("Bolas è morto. Lo hanno sepolto lungo la strada, sotto una pietra con un segno");
        }
    }
}
