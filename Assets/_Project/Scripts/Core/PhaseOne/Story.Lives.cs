using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Una missione nata da un guaio vero di un abitante (<see cref="Trouble"/>): chi la chiede e chi c'è dietro sono persone del paese, e il finale
    /// cambia la loro vita. Dei tre finali il terzo (<see cref="Dark"/>) è quello della patrona: da soli non lo prendono mai, serve un sussurro.
    /// </summary>
    public abstract class LifeStory : Story
    {
        public const int Dark = 2;

        public static readonly LifeStory[] Lives = { new LifeTheft(), new LifeMissing(), new LifeThreat(), new LifeBlood(), new LifeMurder(), new LifeDebt(), new LifeWell(), new LifeBread(), new LifeLines(), new LifeStone() };
        public static LifeStory Find(string kind) => Array.Find(Lives, l => l.Truth == kind);
        public static Fact FactOf(string kind) => Find(kind).Fact;

        internal static Folk FolkOf(Quest q) => new Folk { Id = q.giver, The = q.asks.name, Of_ = q.asks.Di, To = q.asks.Ad, Door = Residents.Door(q.giver) };

        /// <summary>Chi chiede, chi c'è dietro, e il terzo.</summary>
        protected Role R => Q.asks;
        protected Role X => Q.other;
        protected Role Z => Q.third;
        /// <summary>La voce di chi si trova in fondo alle tracce.</summary>
        protected string A => X.voice;
        /// <summary>"Brogh, il fabbro"; "Ada, che fa la vasaia".</summary>
        protected static string Tag(Role r) => r.job.Length == 0 ? r.name : $"{r.name}, {Article(r)}{r.job}";

        private static string Article(Role r)
        {
            var vowel = "aeiou".IndexOf(r.job[0]) >= 0;
            var hard = r.job.StartsWith("sc") || r.job.StartsWith("sf") || r.job.StartsWith("st") || r.job.StartsWith("sp");
            return r.job.StartsWith("aiuto") || r.job.StartsWith("ex ") ? "" : vowel ? "l’" : r.female || r.job == "guardia" ? "la " : hard ? "lo " : "il ";
        }

        public override string[] Blames => new[] { "stranieri" };
        public override bool Suits(Folk f) => false;
        /// <summary>Quello che la patrona ha già sentito, passando per i sogni del paese.</summary>
        public abstract string Secret { get; }
        /// <summary>Come glielo fa sembrare interessante.</summary>
        public abstract string Lure { get; }
        /// <summary>Cosa succede se nessuno ci va, prima ancora di sapere come è andata a finire.</summary>
        protected abstract string Late { get; }
        public sealed override string TooLate => Q.after.Length > 0 ? Q.after : Late;

        // ---------------------------------------------------------------- il sussurro sul come

        /// <summary>Le scelte del sogno: come deve finire, se prenderanno questo foglio.</summary>
        internal Choice[] Aims(PhaseOneState s)
        {
            var closes = Closes(s);
            var all = new Choice[closes.Length + 1];
            all[0] = new Choice { Text = "«Il resto lo vedete voi, quando siete lì.»", Kind = "Lascialo scegliere", Then = new[] { new Line(F, "Va bene. Di solito quando siamo lì non vediamo niente.") } };
            for (var i = 0; i < closes.Length; i++)
            {
                var c = closes[i];
                all[i + 1] = new Choice
                {
                    Text = c.Text, Kind = c.Kind, Cost = c.Cost, Devotion = c.Devotion, Fact = c.Cost > 0 ? Forced(i) : Said(i), Note = "In sogno: " + c.Note.Substring(0, 1).ToLowerInvariant() + c.Note.Substring(1),
                    Then = new[] { c.Cost > 0 ? new Line(F, "Non mi piace. Però le mani hanno già detto di sì.") : s.devotion >= -1 ? new Line(F, "Me lo ricorderò. Mi sveglierò con l’idea di averci pensato tutta la notte.") : new Line(F, "Ho sentito. Poi, quando sono lì, vedo io.") }
                };
            }
            return all;
        }

        /// <summary>Il finale suggerito, o -1.</summary>
        internal int Aimed(PhaseOneState s)
        {
            for (var i = 0; i < 3; i++)
                if (s.Has(Said(i)) || s.Has(Forced(i))) return i;
            return -1;
        }

        /// <summary>Hanno preso un altro foglio: il sussurro non serve più, e il Potere torna indietro.</summary>
        internal void Dropped(PhaseOneState s)
        {
            var i = Aimed(s);
            if (i < 0) return;
            if (s.Has(Forced(i))) s.power += Closes(s)[i].Cost;
            s.facts.Remove(Said(i));
            s.facts.Remove(Forced(i));
        }

        protected override Line Before(PhaseOneState s, int end) => Aimed(s) == end ? new Line(F, end == Dark ? "Stanotte l’ho sognato. So già come finisce, e non mi piace che mi piaccia." : "Stanotte l’ho sognato. So come deve finire.") : null;
        protected override void Ripple(PhaseOneState s, int end) => Residents.Finish(s, Q, end, Aimed(s) == end);

        protected static Close Tempt(string text, string note) => new Close { Text = text, Kind = "Tenta", Cost = 1, Power = 0, Note = note };
        protected static Line L(string who, string text) => new Line(who, text);
    }

    /// <summary>Un furto in paese, e il ladro abita a tre porte di distanza.</summary>
    internal sealed class LifeTheft : LifeStory
    {
        public override string Truth => Life.Trouble.Theft;
        public override Fact Fact => Fact.Stolen;
        public override string[] Places => new[] { "bosco", "strada", "pascoli" };
        public override string Title => $"La roba {R.Di}";
        protected override string Notice => $"{Tag(R)}, è stat{R.O} derubat{R.O} di notte. Chi è stato non lo sa, e guarda male tutti. Le impronte vanno {Where}.";
        protected override string Worse => $"In fondo al foglio adesso c’è un elenco di sospetti. È lungo quanto il paese.";
        protected override string Late => $"{R.name} ha cambiato la serratura, e ha smesso di salutare metà del paese.";
        public override string Secret => $"Nel sogno di fianco, {X.name} conta le monete {R.Di}. Le conta sempre daccapo, perché ha paura di averle contate male.";
        public override string Lure => $"«Il furto, tesoro. Chi ha rubato {R.Ad} stanotte dorme male. Lo sento da qui.»";

        public override (string, string, string) Arriving => (O, "Passi corti, tutti storti. Aveva fretta.", "O aveva freddo. O tutti e due.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Le impronte escono dal paese, fanno il giro largo, e poi vengono qui dritte. Chi le ha lasciate conosceva la strada."), L(O, "Non è uno di passaggio. Chi è di passaggio non fa il giro largo."), L(F, "Quindi è uno che saluta la mattina."), L(Tale, "Sotto un sasso c’è terra smossa, e una luce bassa si muove lì vicino.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Spegnete la lanterna, e aspettate la sua.»", Note = "Li hai fatti avvicinare al buio", Then = new[] { L(F, "Al buio sono bravo. Ci ho passato un sacco di tempo."), L(Tale, "La luce si avvicina, si ferma, e non si accorge di loro.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Guarda i nodi del sacco, caro.»", Note = "Gli hai fatto guardare i nodi", Then = new[] { L(F, "Questo nodo l’ho già visto. In paese, stamattina."), L(O, $"È di {X.name}. Li fa tutti così, a orecchie di coniglio."), L(F, "Allora sappiamo già a chi chiedere, e come sta a casa.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Dite forte che l’avete visto in faccia.»", Note = "Gli hai fatto gridare una bugia", Then = new[] { L(F, "Ti ho visto in faccia! Hai proprio una faccia!"), L(Tale, "La luce si spegne. Si sentono dei passi, e poi altri passi, più pesanti, da un’altra parte.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, $"È {X.name}. Ha le mani nella terra e un sacco sulle ginocchia."), Knows(s) ? L(F, "I nodi sono i tuoi.") : L(O, $"Tu. Abiti a tre porte da {R.name}."), L(A, "Due, se si passa dall’orto."), L(F, "Perché?"), L(A, $"{R.name} ne aveva tante, e non le guardava mai. Io le guardavo sempre."), L(Tale, "Lo dice come se spiegasse una cosa facile.")
        };
        protected override Line Question => L(O, $"{R.name} vuole la roba. E vuole un nome.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«La roba e il nome. In paese le cose si dicono ad alta voce.»", Note = $"Hai fatto denunciare {X.name}", Regard = 2, Nello = -1, Pay = 1.3f, Returns = true,
                Vote = new[] { L(F, "Vieni con noi. E il sacco lo porto io."), L(A, "Mi guarderanno tutti."), L(O, "Sì. Dura circa un mese. Poi guardano un altro.") },
                Home = new[] { L(G, $"{X.name}?"), L(Tale, $"{R.name} lo dice piano, poi più forte, e alla terza volta lo sa tutta la via."), L(A, "Le monete ci sono tutte. Quasi."), L(G, "Quasi."), L(F, "Noi adesso andremmo.") },
                Outcome = $"{R.name} ha riavuto la sua roba, e un nome. {X.name} ha perso l’abitudine di passare dalla via grande."
            },
            new Close
            {
                Skill = Skill.Furtivita, Text = "«Rimettete tutto davanti alla porta. Certe cose si perdono, e poi si trovano.»", Note = $"Hai fatto coprire {X.name}", Regard = 1, Bond = 1, Nello = 1, Pay = 0.8f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(F, "Lo lasciamo sulla porta e bussiamo. Poi corriamo."), L(A, "Perché lo fate?"), L(N, "Perché domani tu lo saluterai, e ti costerà tantissimo."), L(O, "E perché mi pagano a roba trovata, non a gente trovata.") },
                Home = new[] { L(G, "Era sulla porta! Tutta!"), L(F, "Forse si era persa."), L(G, "Un baule si perde?"), L(O, "Succede. Vuole i dettagli o vuole il baule?") },
                Outcome = $"La roba {R.Di} si era persa, e poi si è trovata. {X.name} saluta per prim{X.O}, da allora."
            },
            Of(Tempt($"«Lascia tutto {X.Ad}, e {R.Ad} porta un altro nome. Chi ha rubato una volta e ha dormito, ruba meglio la seconda.»", $"Hai fatto incolpare un altro al posto di {X.name}"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-1, -1, 1, 0.6f, true, true);
                c.Vote = new[] { L(Tale, "Fosco richiude il sacco, e glielo rimette in braccio."), L(A, "Non capisco."), L(F, "Nemmeno io. Ma stanotte dormi. Vedrai che si dorme."), L(O, "E a chi ha pagato cosa diciamo?"), L(F, "Un nome. Ne ho uno sulla punta della lingua, e non so chi ce l’ha messo.") };
                c.Home = new[] { L(G, "Quindi chi è stato?"), L(Tale, "Fosco si china e dice un nome. Non è quello giusto."), L(G, "Lo sapevo. L’ho sempre saputo."), L(Tale, "Nessuno sa le cose meglio di chi si sbaglia.") };
                c.Outcome = $"{R.name} ce l’ha con la persona sbagliata. {X.name} dorme benissimo, e guarda le finestre degli altri.";
            })
        };
        protected override int Own(PhaseOneState s) => s.bond + s.nello >= 1 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Ricettatore", "Socio del ricettatore");
        protected override (string, string) FightWords => ("Il sacco è di un altro! Anche il mio, di solito!", "Ricomprano la roba degli altri, e la chiamano bottega.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(Tale, "Arrivano in tre, con un carretto vuoto. Avevano un appuntamento."), L("bandito", $"Il sacco ce l’aveva promesso {X.name}."), L(O, $"{X.name} ha cambiato idea."), L("bandito", "Noi no.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, $"{X.name} è già lontan{X.O}, con il sacco stretto al petto."), L(O, "Abbiamo appena lasciato andare il lavoro."), L(F, "Sì. E mi sento riposato. Non è strano?") }
            : new[] { L(Tale, "Nel sacco c’è tutto, e anche un pettine che non è nella lista."), L(O, "Il pettine è suo?"), L(F, $"È di {X.name}. Le cose proprie si nascondono insieme a quelle rubate, dopo un po’.") };

        private static Close Of(Close c, Action<Close> set) { set(c); return c; }
    }

    /// <summary>Qualcuno è partito per un viaggio, e a casa non dormono.</summary>
    internal sealed class LifeMissing : LifeStory
    {
        public override string Truth => Life.Trouble.Missing;
        public override Fact Fact => Fact.Missing;
        public override string[] Places => new[] { "strada", "bosco", "santuario" };
        public override string Title => $"{X.name} non torna";
        protected override string Notice => $"{X.name} è partit{X.O} per vedere {Q.what}, e non ha più mandato a dire niente. {Tag(R)}, chiede che qualcuno vada a cercarl{X.O} {Where}.";
        protected override string Worse => $"Sotto c’è scritto che {X.name} ha paura del buio, e che non bisogna dirgli chi l’ha detto.".Replace("dirgli", X.E("dirgli", "dirle"));
        protected override string Late => $"{R.name} ha tolto il piatto {X.Di} dalla tavola. Poi l’ha rimesso.";
        public override string Secret => $"{X.name} dorme sotto un mantello, lontano da casa, e sogna {R.name} alla finestra. È viv{X.O}. Non sa se vuole tornare.";
        public override string Lure => $"«Chi si è perso, caro. {X.name} stanotte ha sognato casa, e non ha aperto la porta.»";

        public override (string, string, string) Arriving => (O, "Un fuoco spento. Di ieri.", "Il mio, di solito, si spegne subito.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Accanto al fuoco spento c’è una gavetta lavata, e una benda che non è stata lavata."), L(N, "Il sangue è poco. La paura di più: guarda quanti nodi."), L(O, "Ha zoppicato fin qui, e poi ha continuato."), L(F, "Nella direzione di casa?"), L(O, "No.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Sopravvivenza, Text = "«Seguite la gamba buona. È quella che decide.»", Note = "Gli hai fatto seguire i passi piano", Then = new[] { L(F, "Quale delle due?"), L(O, "Quella che pesa. Zitto e cammina.") } },
            new Clue { Skill = Skill.Indagare, Text = "«C’è una lettera sotto la gavetta. Leggila, e poi rimettila.»", Note = "Gli hai fatto leggere la lettera", Then = new[] { L(F, $"È per {R.name}. Dice: «Sto bene». Poi è cancellato. Poi dice: «Sto quasi bene»."), L(N, "Non l’ha spedita."), L(O, "Perché non sapeva come finirla. Allora non l’ha rapit" + X.O + " nessuno.") } },
            new Clue { Skill = Skill.Persuasione, Text = "«Chiamal" + X.O + " per nome, forte.»", Note = $"Hai fatto chiamare {X.name}", Then = new[] { L(F, $"{X.name}! {X.name}!"), L(Tale, "Risponde qualcosa. Ha troppe voci per essere una persona sola.") } }
        };

        public override string Found => A;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, $"{X.name} è sedut{X.O} con una caviglia fasciata male e lo sguardo di chi aspettava qualcun altro."), L(A, $"Vi manda {R.name}."), Knows(s) ? L(F, "Abbiamo trovato la lettera. Quella che non finisce.") : L(F, "Come fai a saperlo?"),
            L(A, $"Perché è {R.E("l’unico", "l’unica")} che pagherebbe. Mi manca poco, capite? {Up(Q.what)}: sono quasi arrivat{X.O}. Se torno adesso, è come non essere partit{X.O}."), L(N, "Se non torni adesso, a casa pensano che sei mort" + X.O + ".")
        };
        protected override Line Question => L(O, "Qui attorno c’è gente che non accende fuochi. Decidiamo in fretta.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Persuasione, Text = "«A casa. Le avventure finiscono quando qualcuno viene a prenderti.»", Note = $"Hai fatto riportare a casa {X.name}", Regard = 2, Nello = 1, Pay = 1.2f, Returns = true,
                Vote = new[] { L(F, "Ti portiamo a casa. A spalla, se serve. A spalla di Ottavia."), L(O, "Lo sapevo."), L(A, "Mi mancava poco."), L(F, "Manca sempre poco. È così che si muore, l’ho provato.") },
                Home = new[] { L(Tale, $"{R.name} apre la porta, guarda {X.name}, e chiude la porta. Poi la riapre."), L(G, "La zuppa è fredda."), L(A, "Va bene fredda."), L(G, "È fredda da giorni.") },
                Outcome = $"{X.name} è tornat{X.O} a casa. Ogni tanto guarda la strada, e {R.name} guarda {X.Lui}."
            },
            new Close
            {
                Skill = Skill.Medicina, Text = "«Fasciate" + X.Gli + " bene quella caviglia, e lasciatel" + X.O + " finire.»", Note = $"Hai fatto continuare il viaggio {X.Ad}", Regard = 0, Bond = 1, Nello = 1, Pay = 0.7f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(N, "Fammi vedere. Chi ti ha fatto questo nodo?"), L(A, "Io."), L(N, "Si vede. Ecco. Adesso cammini."), L(O, "Prendi questa corda. E la strada bassa, non quella bella.") },
                Home = new[] { L(G, $"E {X.name}?"), L(F, "Sta bene. Torna tra poco. Ha detto di dirti che sta quasi bene."), L(G, "Quasi."), L(O, "È una brava parola. Fidati.") },
                Outcome = $"{X.name} ha finito il viaggio con una caviglia fasciata come si deve."
            },
            Set(Tempt($"«Convincil{X.O} a non tornare più. A casa scrive una riga, e la riga gliela detti tu.»", $"Hai convinto {X.name} a sparire"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-1, -2, -1, 0.5f, true, true);
                c.Vote = new[] { L(Tale, "Fosco si siede accanto al fuoco spento, e parla a lungo, a voce bassa. Ha la voce di chi sa di cosa parla."), L(A, "Se torno sarò sempre chi è tornat" + X.O + " indietro."), L(F, "Scrivilo. Una riga basta."), L(N, "Fosco. Cosa gli stai facendo scrivere?".Replace("gli", X.Gli)) };
                c.Home = new[] { L(Tale, $"{R.name} legge la riga. Poi gira il foglio, per vedere se continua."), L(G, "La scrittura è la sua."), L(F, "Sì."), L(G, "Le parole no."), L(Tale, "Ottavia guarda Fosco. Fosco guarda le scarpe.") };
                c.Outcome = $"{X.name} non è più tornat{X.O}. {R.name} tiene la lettera sotto il cuscino, e la notte la rilegge.";
            })
        };
        protected override int Own(PhaseOneState s) => s.WithNello && s.nello >= 2 ? 1 : 0;
        protected override List<Fighter> Foes() => Goblins();
        protected override (string, string) FightWords => ("Siamo in quattro! Uno zoppica, ma non vi dico chi!", "Volevano solo la gavetta. È una bella gavetta.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(Tale, "Dagli arbusti esce un goblin. Poi una pentola, con un goblin sotto. Poi gli altri."), L(A, "Ecco chi mi ruba il pane da tre notti."), L(O, "Resta seduto e non aiutare.".Replace("seduto", "sedut" + X.O))
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == 0
            ? new[] { L(A, "Posso camminare da sol" + X.O + "."), L(O, "Bene."), L(Tale, $"Fa tre passi. Poi Ottavia {X.E("lo", "la")} prende sotto un braccio, senza commentare.") }
            : new[] { L(Tale, $"{X.name} se ne va zoppicando, sempre un po’ meno."), L(O, "Ci hanno pagati per il contrario."), L(F, End(s) == Dark ? "Lo so. Non riesco a pentirmi, e sto provando forte." : "Lo so. Prepariamo una bella frase.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }

    /// <summary>La minaccia che tiene il paese chiuso in casa la notte.</summary>
    internal sealed class LifeThreat : LifeStory
    {
        public override string Truth => Life.Trouble.Threat;
        public override Fact Fact => Fact.Beast;
        public override string[] Places => new[] { "santuario", "strada", "bosco" };
        private bool Wolves => Q.what.StartsWith("i lupi");
        private bool Dead => Q.what.StartsWith("i morti");
        private bool Led => X.id >= 0;
        private string Voice => Wolves ? "lupo" : Dead ? "scheletro" : Led ? A : "bandito";
        public override string Title => Up(Q.what);
        protected override string Notice => $"Attaccano di notte, e ogni volta manca qualcosa: {Q.what}. {Tag(R)}, ha appeso il foglio a nome di tutti. Stanno {Where}.";
        protected override string Worse => "Hanno aggiunto la paga di tutto il consiglio del paese. Il consiglio non lo sa.";
        protected override string Late => $"Nessuno è andato a cercare {Q.what}. Adesso il paese conta le asce.";
        public override string Secret => Led ? $"Chi guida {Q.what} sogna ancora la strada di casa. La fa ogni notte, con una torcia in mano." : Dead ? "I morti non sognano, tesoro. Però stanotte uno di loro ha bussato, e ha chiesto il permesso." : $"Sognano la palizzata, tutti insieme. Sanno già dove si passa.";
        public override string Lure => $"«Chi viene di notte, caro. {Up(Q.what)}: voglio sapere a chi obbediscono. E se hanno posto.»";
        public override int Heart => 2;
        public override int Fear => 1;

        public override (string, string, string) Arriving => (O, "Sono qui. Non si nascondono nemmeno.", "È un brutto segno, o sono solo educati?");
        protected override Line[] Traces => new[]
        {
            L(Tale, Dead ? "La terra è aperta in quattro punti, da sotto. Le orme partono in fila, ordinate, come una ronda." : Wolves ? "La neve vecchia è piena di impronte, e sono tutte rivolte verso le luci del paese." : "C’è un fuoco acceso in pieno giorno, e una sedia. Una sedia vera, di quelle del paese."), L(F, "Ci stanno guardando?"), L(O, "Da un po’."), L(Tale, "Sotto un ramo c’è roba ammucchiata: mestoli, una coperta, la ruota di un carro.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Passate dal lato del vento.»", Note = "Li hai fatti arrivare da dove non guardavano", Then = new[] { L(F, "Come si riconosce, il lato del vento?"), L(O, "È quello dove non parli.") } },
            new Clue { Skill = Skill.Indagare, Text = "«Guarda cosa hanno preso, e cosa no.»", Note = "Gli hai fatto guardare il mucchio", Then = new[] { L(F, "Coperte. Cibo. La porta di una stalla."), L(O, "Non è bottino. Si stanno preparando all’inverno."), L(F, Dead ? "Anche loro hanno freddo?" : "Allora forse si può parlare. O forse no, e abbiamo freddo in due.") } },
            new Clue { Skill = Skill.Intimidire, Text = "«Bussate, cari. Forte. Con un’ascia.»", Note = "Li hai fatti presentare con l’ascia", Then = new[] { L(Tale, "Ottavia abbatte un palo. Il rumore fa il giro della valle, e torna indietro con compagnia.") } }
        };

        public override string Found => Voice;
        protected override Line[] Meeting(PhaseOneState s) => Wolves
            ? new[] { L(Tale, "Il più grosso ha un orecchio solo, e non ringhia. Aspetta, seduto, come se toccasse a loro parlare."), L(O, "Se dietro ci sono gli altri, siamo già in mezzo."), L(N, "Sono magri. Tutti."), L(F, "Anche noi, ma nessuno appende fogli.") }
            : Dead ? new[] { L(Tale, "Quello davanti ha un elmo troppo grande e una lancia tenuta bene. Fa il saluto."), L(Voice, "Chi va là."), L(F, "Noi. Siamo vivi. È un problema?"), L(Voice, "Il paese non ha pagato la guardia. La guardia riscuote."), L(N, "Da quanto?"), L(Voice, "Che anno è?") }
            : Led ? new[] { L(Tale, $"Sulla sedia c’è {X.name}. In paese ne parlano ancora abbassando la voce."), L(A, "Vi hanno raccontato perché mi hanno cacciato?".Replace("cacciato", "cacciat" + X.O)), L(O, "No."), L(A, "Strano. Di solito la raccontano. Ogni volta un po’ peggio."), L(F, "E com’è andata davvero?"), L(A, "Peggio.") }
            : new[] { L(Tale, "Quello sulla sedia ha i piedi sulla ruota del carro, e un tariffario appeso alle spalle."), L("bandito", "Andata o andata e ritorno?"), L(O, "Siamo qui per il paese."), L("bandito", "Il paese ha già uno sconto. Lo picchiamo solo di notte.") };
        protected override Line Question => L(O, "Sono pronti da prima di noi. Come la mettiamo?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Atletica, Text = "«Che il paese dorma. E che sappia a chi lo deve.»", Note = $"Hai fatto finire {Q.what}", Regard = 2, Nello = 1, Pay = 1.5f, Leaves = true,
                Vote = new[] { L(F, "Il foglio dice di farla finita. E c’è gente che non dorme da settimane."), L(O, "Finalmente un foglio scritto bene.") },
                Home = new[] { L(G, "Allora stanotte...?"), L(O, "Stanotte potete lasciare la porta aperta."), L(Tale, $"{R.name} non la lascia aperta. Però per la prima volta non ci mette davanti il tavolo.") },
                Outcome = $"{Up(Q.what)} non {(Led ? "dà" : "danno")} più fastidio a nessuno. In paese si dorme, e c’è chi russa apposta."
            },
            new Close
            {
                Skill = Skill.Persuasione, Text = "«Hanno un prezzo. Tutti hanno un prezzo, e questo è basso.»", Note = $"Hai fatto pagare il paese", Regard = -1, Bond = 1, Pay = 0.8f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(F, Wolves ? "Un quarto di bue, lasciato oltre il crinale. E loro restano oltre il crinale." : "Quanto volete per andarvene? Non per finta. Proprio via."), L(Tale, "Si guardano. Poi, uno alla volta, cominciano a raccogliere le coperte."), L(O, "Il paese ci amerà tantissimo.") },
                Home = new[] { L(G, "Avete dato loro i NOSTRI soldi?"), L(F, "Se ne sono andati."), L(G, "Con i nostri soldi!"), L(O, "E senza le vostre teste. Io lo segnerei tra gli affari buoni.") },
                Outcome = $"{Up(Q.what)} se n{(Led ? "’è andata" : "e sono andati")} a spese del paese. Il paese ne parla ancora, soprattutto delle spese."
            },
            Set(Tempt("«Digli dove dorme la guardia. E poi torna a casa, piccolo mio: hai solo guardato.»".Replace("Digli", Led && X.female ? "Dille" : "Digli"), "Hai aperto la porta del paese"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-1, -2, -1, 0.3f, true, true);
                c.Vote = new[] { L(Tale, "Fosco si avvicina da solo. Disegna qualcosa per terra con la punta della lama: una palizzata, una porta, una crocetta."), L(N, "Cosa gli ha fatto vedere?"), L(O, "Non lo so. Era di spalle."), L(F, "Niente. Ho disegnato casa mia.") };
                c.Home = new[] { L(G, "Allora?"), L(F, "Erano troppi."), L(O, "Erano troppi?"), L(F, "Mi sembravano troppi."), L(Tale, $"{R.name} ringrazia lo stesso, e va a rinforzare la porta. Quella sbagliata.") };
                c.Outcome = $"{Up(Q.what)} {(Led ? "sa" : "sanno")} da che parte si entra. In paese si chiedono come mai è tutto così tranquillo.";
            })
        };
        protected override int Own(PhaseOneState s) => 0;
        protected override List<Fighter> Foes() => Wolves ? Pack("Lupo della collina", "Lupa della collina") : Dead ? Bones() : Gang(Led ? "Uomo della banda" : "Brigante", Led ? "Altro uomo della banda" : "Brigante con la tariffa");
        protected override (string, string) FightWords => ("Il paese vi saluta! Cioè, no. Il paese vi odia!", "Stanotte dormono tutti. Anche io, spero.");
        protected override Line[] Trouble(PhaseOneState s) => new[] { L(Tale, "La trattativa dura quanto un respiro."), L(O, "Schiena contro schiena. Fosco, l’altra schiena.") };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "Dietro di loro qualcuno cancella il disegno con il piede, dopo averlo imparato."), L(O, "Hai le mani che tremano."), L(F, "È freddo. È solo freddo.") }
            : new[] { L(Tale, "Il posto adesso è silenzioso. È un silenzio normale, di quelli con gli uccelli."), L(F, "Riportiamo indietro i mestoli?"), L(O, "Riportiamo indietro i mestoli.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }
}
