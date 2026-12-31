using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Chi ha sognato un altro finale ha tre maschere sotto casa (vedi <see cref="Play"/>). Si possono mandare via, lo si può nascondere, oppure la
    /// patrona può lasciare che torni in scena, con una battuta sola cambiata: il nome del re.
    /// </summary>
    internal sealed class LifeLines : LifeStory
    {
        internal const string W = Residents.Prefix + "warlock-cenere-elfi-m:Il suggeritore";
        private const string Him = "Re di Cenere";

        public override string Truth => Life.Trouble.Lines;
        public override Fact Fact => Fact.Stage;
        public override string[] Places => new[] { "strada", "santuario" };
        public override string Title => "La battuta sbagliata";
        protected override string Notice => $"{Tag(R)}, ha tre persone mascherate sotto casa, da quando racconta la storia a modo suo. Non bussano. Provano la parte {Where}, e poi tornano. Chiede che qualcuno vada a dire che lo spettacolo è finito.";
        protected override string Worse => "Sotto, con un’altra scrittura, c’è una battuta. È quella che viene dopo.";
        protected override string Late => $"{R.name} ha staccato il foglio, e non ha detto perché. Non ha detto niente.";
        public override string Secret => $"{R.name} sogna un palco, e tre maschere in prima fila. Applaudono piano, senza mani, e aspettano che sbagli.";
        public override string Lure => "«La recita, tesoro. Qualcuno scrive storie per gente che dorme. Quello è il mio mestiere.»";
        public override int Heart => 2;
        public override int Fear => 1;

        public override (string, string, string) Arriving => (O, "Voci. Tre, e dicono tutte la stessa cosa.", "Prove generali. Siamo in anticipo, che vergogna.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Per terra qualcuno ha segnato con la cenere dove mettere i piedi. Le orme partono da lì, vanno a casa del cliente, e tornano al loro posto."), L(O, "Fanno sempre la stessa strada."), L(N, "Con lo stesso passo. Anche quello che zoppica."),
            L(Tale, "Più avanti c’è un cerchio di candele, e un uomo seduto che legge a bassa voce. Le maschere ripetono.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Entrate quando tocca al coro. Il coro non lo guarda nessuno.»", Note = "Li hai fatti entrare con il coro", Then = new[] { L(F, "E cosa dice il coro?"), L(O, "Niente. Per questo lo fai tu."), L(F, "È la parte più difficile che mi hanno mai dato.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Ascolta chi parla per primo, caro. Gli altri sono solo l’eco.»", Note = "Gli hai fatto ascoltare il suggeritore", Then = new[] { L(F, "Quello seduto dice la battuta un attimo prima. Poi la dicono loro."), L(O, "Quindi non recitano. Ripetono."), L(F, "Se lui sbaglia, sbagliano tutti. Basta fargli perdere il segno.") } },
            new Clue { Skill = Skill.Intrattenere, Text = "«Applaudi, piccolo mio. Forte.»", Note = "Lo hai fatto applaudire", Then = new[] { L(Tale, "Fosco applaude. Le maschere si girano, si inchinano, e non tornano più su con la stessa faccia.") } }
        };

        public override string Found => W;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, "L’uomo seduto ha un copione sulle ginocchia. Le pagine sono bianche, e lui gira quella giusta."), L(W, "Siete in anticipo. La gente con la spada entra al quarto atto."), Knows(s) ? L(F, "Senza di te non sanno la parte.") : L(F, "Chi la scrive, questa storia?"),
            L(W, $"Il {Him}. Io suggerisco e basta. Una volta avevo un teatro: è bruciato alla fine del terzo atto, e lui è venuto a farmi i complimenti."), L(O, $"E che c’entra {R.name}?"), L(W, $"Ha cambiato il finale. Lo racconta in giro, e la gente ride. Capite che così non brucia più niente."),
            L(F, "Chi glielo ha detto, il finale nuovo?"), L(W, "Una voce, di notte. Voi ne conoscete, di voci?"), L(Tale, "Fosco si guarda le scarpe con molto interesse.")
        };
        protected override Line Question => L(O, "Le maschere si sono alzate. O decidiamo adesso, o ci danno una parte.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Intimidire, Text = "«Togliete la maschera a tutti e tre. Senza trucco la gente torna a casa da sola.»", Note = $"Hai fatto cacciare le maschere del {Him}", Regard = 3, Nello = 1, Bond = 1, Pay = 1.4f, Power = 2, Leaves = true,
                Vote = new[] { L(O, "Lo spettacolo è finito. Uscite dal fondo."), L(W, "Non potete fermarlo voi. Non siete nemmeno in scena."), L(F, "Mi capita spesso. Poi inciampo, e ci finisco dentro.") },
                Home = new[] { L(G, "Se ne sono andati?"), L(O, "Avevano le vesciche ai piedi. Uno ha chiesto che giorno era."), L(G, "E io posso raccontarla, adesso?"), L(F, "Sì. A me piace, il finale. È corto.") },
                Outcome = $"Le maschere sono tornate a casa con la loro faccia. {R.name} racconta il finale nuovo, e per un po’ non brucia niente."
            },
            new Close
            {
                Skill = Skill.Furtivita, Text = "«Portate via chi ha cambiato la storia, una settimana o due. Il finale è già in giro, e quello non si nasconde.»", Note = $"Hai fatto nascondere {R.name}", Regard = 2, Nello = 1, Pay = 0.8f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(N, "Ho un cugino con una stalla. Non fa domande, è sordo."), L(W, "E io cosa dico alle maschere?"), L(O, "Che la scena è saltata."), L(W, "Una scena vuota. È quasi peggio. Lui odia i vuoti.") },
                Home = new[] { L(G, "Devo proprio stare sotto la coperta?"), L(O, "Fino al ponte."), L(G, "E poi?"), L(F, "Poi c’è la stalla. Porta un’altra coperta.") },
                Outcome = $"{R.name} sta in campagna, sotto falso nome. Il finale nuovo lo raccontano i vicini, e lo raccontano meglio."
            },
            Set(Tempt("«Lasciate che torni in scena, tesoro. Una battuta sola è diversa: quando chiedono il nome del re, dice il suo.»", $"Hai rimesso {R.name} nella storia del {Him}, con un nome scelto da te"), c =>
            {
                (c.Skill, c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (Skill.Inganno, -2, -3, -1, 0.4f, true, true);
                c.Vote = new[] { L(Tale, "Fosco prende la penna del suggeritore, e scrive una parola su una pagina bianca. L’inchiostro è un filo."), L(W, "Questo non c’era."), L(F, "Adesso c’è sempre stato."), L(N, $"Fosco. {R.name} ci ha chiesto aiuto."), L(F, "Lo so. Avrà una corona.") };
                c.Home = new[] { L(Tale, $"{R.name} apre la porta. La maschera gli va bene, come se l’avessero misurata di notte.".Replace("gli va", R.E("gli va", "le va"))), L(G, "Mi ricordo la battuta, adesso. Quella vecchia."), L(O, "Tutta?"), L(G, "Tutta. Solo che alla fine c’è il mio nome.") };
                c.Outcome = $"{R.name} recita di nuovo. La città brucerà lo stesso, ma il re avrà un nome che hai scelto tu.";
            })
        };
        protected override int Own(PhaseOneState s) => s.WithNello && s.nello >= 4 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Maschera del messaggero", "Maschera del boia");
        protected override (string, string) FightWords => ("Fuori dalla scena! No, io! Cioè, voi!", "Sono caduti tutti con un inchino. Uno ha aspettato l’applauso.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(W, "Atto quarto, allora. In anticipo."), L(Tale, "Le maschere tirano fuori le spade di scena. Sono affilate."), L(O, "Non rispondete alle battute. Qualunque cosa dicano.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "Il suggeritore rilegge la pagina, e muove le labbra sulla parola nuova."), L(W, "Lui se ne accorgerà. Gli piacerà, temo."), L(O, $"Il {Him}. E noi, adesso, siamo in cartellone.") }
            : End(s) == 0 ? new[] { L(Tale, "Sotto le maschere ci sono un fornaio, una sarta e uno che passava. Si guardano le mani, e poi le spade."), L(N, "Il suggeritore non c’è più. Ha lasciato il copione."), L(F, "È tutto bianco. Lo tengo, la carta costa.") }
            : new[] { L(Tale, "Le maschere restano al loro posto, ad aspettare qualcuno che non arriva."), L(O, "Il palco vuoto li tiene fermi un po’."), L(F, $"E il {Him}?"), L(O, "Quello scriverà un altro atto.") };

        protected override Line[] Gone() => new[] { L(Tale, "Le maschere fanno un inchino, tutte insieme, e le candele si spengono. Quando Fosco ne riaccende una, il cerchio è vuoto."), L(O, "Sono già sotto quella casa."), L(F, "Ci hanno lasciato un biglietto. Per la prossima replica.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }
}
