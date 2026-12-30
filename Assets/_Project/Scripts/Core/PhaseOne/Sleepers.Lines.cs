using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le parole di chi dorme. {o} è la finale di chi parla; {x}, {xo}, {xlo}, {xgli} sono dell'altro. Prima si usano quelle fatte per il suo carattere.</summary>
    public static partial class Sleepers
    {
        private static readonly Dictionary<string, (Trait[] of, string text)[]> Lines = new Dictionary<string, (Trait[], string)[]>
        {
            ["apre"] = new[]
            {
                L("Chi sei? Esci dalla mia testa.", Trait.Iracondo, Trait.Orgoglioso), L("Siamo chiusi! Ma se paghi, siamo aperti.", Trait.Avido), L("C’è qualcuno? Per favore, di’ di no.", Trait.Pauroso),
                L("Finalmente una voce nuova. Le altre le conosco a memoria.", Trait.Curioso, Trait.Allegro), L("Chi va là? È il mio turno di riposo.", Trait.Leale, Trait.Coraggioso), L("Un’altra voce. Mettiti in fila.", Trait.Cinico),
                L("È un sogno? Di solito qui c’è una capra."), L("Chi ha lasciato aperta la porta?"), L("Sto dormendo. Torna quando sono peggio.")
            },
            ["ciao"] = new[] { L("Ciao niente. Che vuoi?", Trait.Iracondo, Trait.Cinico), L("Salve, salve! Compri o vendi?", Trait.Avido), L("Ciao. Sei gentile. Mi preoccupa.", Trait.Pauroso, Trait.Mite), L("Buonasera. Non ricordo di averti invitata."), L("Ciao. Parli sempre dentro la testa degli altri?") },
            ["tu"] = new[]
            {
                L("Una voce senza borsa. Cliente difficile.", Trait.Avido), L("Non ti vedo. Se ti vedessi ti avrei già tirato qualcosa.", Trait.Iracondo), L("Ho pregato per anni, e mi rispondi tu?", Trait.Devoto),
                L("Una voce che non dice il suo nome. Di solito a quelli chiedo i documenti."), L("Hai una bella voce. Per essere tutta quella ragnatela.")
            },
            ["offre"] = new[]
            {
                L("Davvero? Siediti, siediti. Quanto mi costa?", Trait.Avido, Trait.Allegro), L("Nessuno regala niente. Continua.", Trait.Cinico, Trait.Bugiardo), L("Lo puoi fare davvero? Parla piano, che mi confondo.", Trait.Mite, Trait.Pauroso),
                L("Come sai che lo voglio? Non l’ho detto nemmeno a me."), L("Ci penso da tre inverni. Continua.")
            },
            ["noOfferta"] = new[] { L("Bella merce, ma non fa per me. Hai altro?", Trait.Avido), L("Non mi serve. Riprova.", Trait.Orgoglioso, Trait.Iracondo), L("Grazie, ma di quello ne ho già."), L("Non è quello che mi tiene svegli{o} la notte.") },
            ["minaccia"] = new[]
            {
                L("Mi hanno minacciat{o} in cinque lingue. Tu almeno hai una bella voce.", Trait.Coraggioso, Trait.Orgoglioso), L("Provaci. Ho i pugni anche nei sogni.", Trait.Iracondo), L("Ah, si comincia dal bastone. Di solito dopo arriva lo sconto.", Trait.Avido, Trait.Cinico),
                L("Va bene, va bene. Ti ascolto. Non serve alzare la voce, qui rimbomba."), L("Ho capito. Però non dirlo così, che poi me lo ricordo.")
            },
            ["crede"] = new[]
            {
                L("{x}! E io che {xgli} facevo credito.", Trait.Avido), L("{x}? Domani mi sente.", Trait.Iracondo, Trait.Vendicativo), L("{x}, eh? Lo sapevo. Non avevo le prove, ma lo sapevo."), L("{x}. Certo. Sorrideva troppo.")
            },
            ["noncrede"] = new[] { L("{x} no. Non ti credo fino in fondo. Però adesso ci penso."), L("{x} non farebbe mai una cosa così. Vero? Dimmi che è vero."), L("Bugia. O no? Mi hai messo il dubbio, e adesso ce l’ho.") },
            ["bello"] = new[] { L("{x}? Davvero? Ripetilo. No, non ripeterlo.", Trait.Pauroso, Trait.Mite, Trait.Iracondo), L("{x} parla bene di me? Allora vuole un prestito.", Trait.Avido, Trait.Cinico), L("{x} pensa a me? Mah. Va bene. Continua.") },
            ["no"] = new[] { L("{x} non si tocca. È fuori catalogo.", Trait.Avido), L("A {x}? No. Trovami una ragione enorme, o lascia perdere."), L("{x} no. Ci tengo. Dammi un motivo grosso.") },
            ["mai"] = new[] { L("Uccidere {x}? Mai. Né per te né per nessuno."), L("{x}? No. Questo no, nemmeno in sogno.") },
            ["perche"] = new[] { L("Il lavoro l’ho capito. Manca il prezzo.", Trait.Avido), L("Bello. E perché non ci vai tu?", Trait.Cinico, Trait.Iracondo), L("Capito cosa. Non ho capito perché dovrei farlo io."), L("Ho capito cosa vuoi. Ma io che ci guadagno?") },
            ["pronta"] = new[]
            {
                L("Affare fatto! Ti darei la mano, ma tu una mano non ce l’hai.", Trait.Avido, Trait.Allegro), L("Va bene! Lo faccio. Prima che ci ripenso.", Trait.Iracondo, Trait.Coraggioso), L("Va bene. Se qualcuno chiede, dormivo.", Trait.Pauroso, Trait.Bugiardo),
                L("Va bene. È una pessima idea, ed è la mia preferita."), L("D’accordo. Sembrava più difficile dirti di no.")
            },
            ["si"] = new[] { L("Bene. Avanti.", Trait.Iracondo, Trait.Orgoglioso), L("D’accordo. Vai avanti."), L("Ti ascolto. Tanto sto dormendo.") },
            ["negato"] = new[] { L("No cosa? Parla chiaro.", Trait.Iracondo), L("No? Trattiamo, allora.", Trait.Avido), L("No, eh? E allora spiegati meglio.") },
            // Di qualcuno: per quanto gli vuole bene.
            ["chi2"] = new[] { L("{x} sa dove tengo la chiave di riserva. Non l’ho mai detto a nessun altro."), L("Se {x} ha freddo, io metto una coperta in più. Non ha senso, ma lo faccio."), L("{x} ride alle mie battute. Alcune non erano battute.") },
            ["chi1"] = new[] { L("{x} mi saluta sempre per nome. In questo paese è già molto."), L("Con {x} si sta bene. Parla poco, e solo a turno."), L("{x} mi ha aggiustato la porta una volta. Cigola ancora, ma con affetto.") },
            ["chi0"] = new[] { L("{x}? Ci salutiamo. Lontano dai pasti."), L("Di {x} non so niente. Quindi nasconde qualcosa, o è noios{xo}."), L("{x} abita qui da anni. Ogni tanto me lo ricordo.") },
            ["chi-1"] = new[] { L("{x} mi deve delle scuse. Ha smesso di chiedermi per cosa."), L("Quando arriva {x}, io mi ricordo di un impegno."), L("{x} parla sopra agli altri. Anche quando è sol{xo}.") },
            ["chi-2"] = new[] { L("{x}. Quando sento il nome mi si raffredda la zuppa."), L("Se {x} finisce nel pozzo, io bevo vino per una settimana e non dico niente."), L("Di {x} non parlo. Ho una lista, però. È lunga.") }
        };

        private static (Trait[], string) L(string text, params Trait[] of) => (of, text);

        internal sealed partial class Mind
        {
            /// <summary>Una battuta fatta per lui. Sempre la stessa: è così che parla.</summary>
            public string Say(string what, Bubble about = null)
            {
                var all = Lines[what];
                var mine = all.Where(l => l.of.Any(P.Is)).ToList();
                if (mine.Count == 0) mine = all.Where(l => l.of.Length == 0).ToList();
                return In(mine[(P.id * 5 + (about?.Who?.id ?? 0) * 3 + what.Length) % mine.Count].text, about?.Who, about);
            }

            private string In(string text, Person x, Bubble b)
            {
                text = text.Replace("{o}", P.O);
                // Di un luogo o di una cosa: "il mulino no", "al mulino? No".
                if (x == null && b != null) return Cap(text.Replace("A {x}", Cap(To("a", b))).Replace("{x}", b.Text));
                if (x == null) return text;
                return text.Replace("A {x}", Cap(x.Ad)).Replace("{x}", x.name).Replace("{xo}", x.O).Replace("{xlo}", x.Lo).Replace("{xgli}", x.Gli);
            }
        }

        /// <summary>Cosa dice di una persona, di un luogo o di una cosa.</summary>
        private static string About(Mind m, Bubble b)
        {
            var x = b.Who;
            if (x == null) return Of(m, b);
            var p = m.P;
            if (p.Has(Mark.Debt, x.id) is { amount: > 0 } debt) return $"Devo {(debt.amount == 1 ? "una moneta" : debt.amount + " monete")} {x.Ad}. Le conto tutte le notti, e non calano.";
            if (p.Has(Mark.Vengeance, x.id) != null || p.Has(Mark.Wrong, x.id) != null) return $"{x.name} me ne ha fatta una grossa. Io non dimentico: prendo appunti.";
            if (x == m.Loved) return $"{x.name}. No, niente. Non ho detto niente.";
            if (p.Has(Mark.Thanks, x.id) != null) return $"{x.name} mi ha dato una mano. Odio dovere un favore alle persone simpatiche.";
            if (p.KinOf(x) != Kin.None)
            {
                var kin = p.KinOf(x) switch
                {
                    Kin.Parent => x.E("mio padre", "mia madre"), Kin.Child => x.E("mio figlio", "mia figlia"), Kin.Sibling => x.E("mio fratello", "mia sorella"), Kin.Spouse => x.E("mio marito", "mia moglie"),
                    _ => x.E("il mio fidanzato", "la mia fidanzata")
                };
                return b.Heart < 0 ? $"{x.name} è {kin}. In famiglia ci parliamo attraverso il cane." : p.KinOf(x) == Kin.Spouse ? $"{x.name} è {kin}. Russa. Ho imparato a dormire solo così." : $"{x.name} è {kin}. In famiglia ci vogliamo bene, a turno.";
            }
            return m.Say("chi" + b.Heart, b);
        }

        private static string Of(Mind m, Bubble b) => Parched(m, b.Text) ?? b.Text switch
        {
            "la locanda" => m.P.job == "oste" ? "La locanda è mia. I debiti anche." : "In locanda ho un posto fisso. È quello vicino alla corrente.",
            "il portone" => "Il portone lo chiudono la sera, con due giri. Chi resta fuori impara.",
            "la casa del capo" => m.T.chief == m.P.id ? "La casa del capo è la mia. Di notte scricchiola come se qualcuno votasse." : "La casa del capo ha il tetto nuovo. Le altre no.",
            "il pozzo" => "Il pozzo è profondo. Da piccol{o} ci gridavo dentro. Una volta ha risposto.".Replace("{o}", m.P.O),
            "la cassa del paese" => "La cassa del paese è piena, dicono. Chi lo dice guarda sempre da un’altra parte.",
            "il sigillo del capo" => "Con il sigillo del capo un foglio qualunque diventa una legge. Pensa a quanto vale.",
            _ => b.Kind == Bubble.Place
                ? new[] { $"{Cap(b.Text)}: ci passo la vita. Di notte ci torno anche in sogno, e nessuno mi paga.", $"{Cap(b.Text)} conosce tutti i miei segreti. Per fortuna non parla." }[m.P.id % 2]
                : m.P.id % 2 == 0 ? $"{Cap(b.Text)}? È roba mia. Se sparisce, so già da chi andare." : $"{Cap(b.Text)}. {(b.Text.StartsWith("le ") ? "Le" : Many(b.Text) ? "Li" : b.Text.StartsWith("la ") || b.Text == "l’ascia" ? "La" : "Lo")} conosco meglio della mia faccia."
        };

        /// <summary>Quando qualcosa beve sotto il paese, nei sogni si sente. Chi sia non lo sa nessuno, quindi non lo dice nessuno.</summary>
        private static string Parched(Mind m, string the)
        {
            var stage = m.T.blight.Stage(m.T.day);
            if (the == "il pozzo")
                switch (stage)
                {
                    case Blight.None: return null;
                    case Blight.Fruit: return "Il pozzo è più basso di una spanna. Gli orti scoppiano, e nessuno ha annaffiato.";
                    case Blight.Beasts: return "Le bestie guardano il pozzo tutta la notte. Io guardo le bestie. Qualcuno deve pur farlo.";
                    case Blight.Wells: return "Il pozzo è chiuso con le assi. Io da sotto lo sento bere.";
                    case Blight.Hunger: return "Nel sogno mi affaccio al pozzo, e in fondo qualcuno ha più fame di me.";
                    default: return "Il pozzo adesso è gentile. Porta il pane, e nessuno chiede più niente.";
                }
            if (stage != Blight.None && (the == "il campo" || the == "l’orto" || the == "il mulino" || the == "i sacchi di farina"))
                return stage <= Blight.Beasts ? $"{Cap(the)}: mai vist{(the.StartsWith("i ") ? "i così pieni" : "o così pieno")}. Ho smesso di assaggiare." : stage == Blight.Lost ? null : $"{Cap(the)}? Polvere. La sogno, e mi sveglio con la bocca grigia.";
            return null;
        }

        private static bool Many(string the) => the.StartsWith("le ") || the.StartsWith("i ") || the.StartsWith("gli ");

        // ---------------------------------------------------------------- cosa desidera, cosa teme

        /// <summary>Come glielo si promette: capisce anche altre parole (<see cref="Longing"/>).</summary>
        private static string Promise(Mind m) => m.Wants switch
        {
            Desire.Ricchezza => "Avrai dell’oro",
            Desire.Amore => m.Loved != null ? m.Loved.name + " si accorgerà di te" : "Qualcuno si accorgerà di te",
            Desire.Gloria => "Il tuo nome finirà in una canzone",
            Desire.Comando => "Il posto di capo sarà tuo",
            Desire.Famiglia => "Avrai una casa piena di voci",
            Desire.Sapere => "Ti dirò un segreto che non sa nessuno",
            Desire.Partire => "Potrai partire, e la strada sarà tua",
            _ => "Avrai pace, finalmente"
        };

        /// <summary>Quello che riceve in cambio, nei fili della missione.</summary>
        private static string Prize(Mind m) => m.Wants switch
        {
            Desire.Ricchezza => "oro", Desire.Amore => m.Loved != null ? "lo sguardo di " + m.Loved.name : "qualcuno che si accorga di " + m.P.Lui, Desire.Gloria => "una canzone col suo nome", Desire.Comando => "il posto di capo", Desire.Famiglia => "una casa piena di voci",
            Desire.Sapere => "un segreto che non sa nessuno", Desire.Partire => "una strada per andarsene", _ => "un po’ di pace"
        };

        private static readonly Dictionary<Desire, Regex> Longings = new Dictionary<Desire, Regex>
        {
            [Desire.Ricchezza] = Words(@"\boro\b|\bricc|monet|\bsoldi|denar|\bpagh"), [Desire.Amore] = Words(@"\bamore|innamor|accorg|\bcuore|sposer"), [Desire.Gloria] = Words(@"\bgloria|canzon|famos|\beroe|\bfama\b|ricorder|leggend"),
            [Desire.Comando] = Words(@"posto (di|del) capo|comand|\bsarai (il |la )?capo|la sedia|governer|\bregn"), [Desire.Famiglia] = Words(@"famigli|\bfigl|piena di voci|\bcasa piena|\bculla"), [Desire.Sapere] = Words(@"segret|\bsaprai|conoscenz|\bverità|\blibr"),
            [Desire.Partire] = Words(@"\bpartir|\bstrada|\bviaggi|lontan|andartene|\bmare\b"), [Desire.Pace] = Words(@"\bpace\b|tranquill|dormirai|riposer|dimentic")
        };

        private static Regex Longing(Mind m) => Longings[m.Wants];

        private static string Yearning(Mind m) => (m.Wants switch
        {
            Desire.Ricchezza => "Oro. Abbastanza da smettere di contarlo. E poi contarlo lo stesso.",
            Desire.Amore => m.Loved != null ? m.Loved.name + ". Che si accorga di me, una volta. Basta una." : "Qualcuno che si accorga di me. Una volta. Basta una.",
            Desire.Gloria => "Una canzone con il mio nome. Anche corta. Anche stonata.",
            Desire.Comando => "Il posto di capo. Non per starci sedut{o}: per farlo funzionare.",
            Desire.Famiglia => "Una casa con troppe voci. Adesso sento anche i topi che pensano.",
            Desire.Sapere => "Sapere. Tutto. O almeno perché la luna ci segue.",
            Desire.Partire => "Andarmene. Ho la borsa pronta da due anni. Ogni tanto la spolvero.",
            _ => "Pace. Una notte intera, senza nessuno che parla. Tu, per esempio."
        }).Replace("{o}", m.P.O);

        private static string Dread(Mind m)
        {
            var p = m.P;
            var stage = m.T.blight.Stage(m.T.day);
            if (stage == Blight.Wells || stage == Blight.Hunger) return p.id % 2 == 0 ? "Di avere sete. Di notte il pozzo mi chiama per nome, e il nome lo dice giusto." : "Di quello che beve là sotto. Noi abbiamo smesso. Lui no.";
            foreach (var t in p.traits)
                switch (t)
                {
                    case Trait.Avido: return "Ho paura di morire in pari. Che spreco.";
                    case Trait.Orgoglioso: return "Ho paura che ridano. Non di me: vicino a me.";
                    case Trait.Pauroso: return "Di tutto. Ma soprattutto del rumore che fa la casa quando non fa rumore.";
                    case Trait.Coraggioso: return "Di niente. Cioè, dei ragni. Perché ridi?";
                    case Trait.Devoto: return "Che non mi ascolti nessuno. E che poi invece mi risponda qualcuno come te.";
                    case Trait.Bugiardo: return "Che un giorno mi credano. Poi mi toccherebbe ricordarmi tutto.";
                    case Trait.Iracondo: return "Delle mie mani, certe volte. Arrivano prima di me.";
                    case Trait.Leale: return "Di scegliere la parte sbagliata, e di restarci lo stesso.";
                }
            return "Ho paura di essere già tutto quello che sarò.".Replace("tutto quello", p.E("tutto quello", "tutta quella"));
        }
    }
}
