using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Qualcuno si è fermato (vedi <see cref="Still"/>), e chi gli vuole bene chiede aiuto. La statua si può rompere, facendo rumore; si può portare via
    /// la persona e basta; oppure la patrona la rimette in piedi lei, con un filo.
    /// </summary>
    internal sealed class LifeStone : LifeStory
    {
        internal const string W = Residents.Prefix + "warlock-custode-nani-m:Lo spolverino";
        private const string Him = "Custode Immoto";

        public override string Truth => Life.Trouble.Stone;
        public override Fact Fact => Fact.Stone;
        public override string[] Places => new[] { "strada", "santuario" };
        public override string Title => "La statua di troppo";
        protected override string Notice => $"{X.name} non si muove più. Respira, ma non si muove. {Tag(R)}, ha provato con l’acqua fredda e con le brutte notizie. Dice che c’entra la statua, e che chi la spolvera sta {Where}.";
        protected override string Worse => $"Il foglio è appeso dritto, adesso. Prima era storto. {R.name} giura di non averlo toccato.";
        protected override string Late => $"{R.name} ha smesso di chiedere. Si siede vicino {X.Ad}, e ogni giorno si alza un po’ più tardi.";
        public override string Secret => $"{X.name} non sogna. Dove prima c’era il sogno c’è una stanza in ordine, con la luce spenta.";
        public override string Lure => "«La statua, tesoro. Qualcuno sta mettendo in fila la gente come soldatini. E io i soldatini li preferisco con i fili.»";
        public override int Heart => 2;
        public override int Fear => 1;

        public override (string, string, string) Arriving => (O, "Non sento niente. Nemmeno gli uccelli.", "Magari dormono. Magari sono educati.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Per terra ci sono orme larghe e tonde, una ogni sei passi. Affondano parecchio, e in mezzo c’è polvere spazzata."), L(O, "Una statua non cammina."), L(F, "Questa cammina quando non la guardi. Come me con i piatti da lavare."),
            L(Tale, "Più avanti ce ne sono altre nove, in cerchio. Un nano con il piumino passa dall’una all’altra, e canticchia sempre la stessa nota.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«State fermi quando si gira. Lì in mezzo dieci o dodici fa lo stesso.»", Note = "Li hai fatti fingere statue", Then = new[] { L(F, "Mi prude il naso."), L(O, "Le statue non hanno prurito."), L(F, "Allora sono una statua molto infelice.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Guarda le crepe, caro. E chiediti chi le ha fatte.»", Note = "Gli hai fatto guardare le crepe", Then = new[] { L(F, "Questa è crepata qui. E qui sotto c’è un piatto rotto."), L(O, "Anche quell’altra. Qualcuno deve aver litigato, vicino."), L(F, "Quindi il rumore le rompe. Finalmente una cosa che so fare.") } },
            new Clue { Skill = Skill.Intrattenere, Text = "«Canta, piccolo mio. Male, come sai tu.»", Note = "Lo hai fatto cantare", Then = new[] { L(Tale, "Fosco canta. Il nano fa cadere il piumino, e una delle statue si tappa un orecchio.") } }
        };

        public override string Found => W;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, "Il nano finisce di spolverare un gomito, poi si volta. Ci mette un po’."), L(W, "Piano con quei passi. Ho appena pulito."), s.Has(Warden.Known) ? L(F, $"Tu lavori per il {Him}. Di nuovo.") : L(F, "Di chi sono, le statue?"),
            L(W, $"Del {Him}. Io tolgo la polvere. È un bel lavoro: nessuno risponde male."), L(O, $"{X.name} è ferm{X.O} da giorni."), L(W, "E ha mai avuto un giorno brutto, da allora?"), Knows(s) ? L(F, "Le statue si rompono, con il rumore. L’ho visto.") : L(F, "Non ha avuto nemmeno un giorno bello."),
            L(W, "Avevo una famiglia molto rumorosa. Adesso sono tutti lì, terza fila. Li vedo ogni giorno, e andiamo d’accordo.")
        };
        protected override Line Question => L(O, "Quella in fondo prima era più in fondo. Decidiamo.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Atletica, Text = "«Un martello, e molta allegria. Fatevi sentire fino in città.»", Note = $"Hai fatto rompere la statua del {Him}", Regard = 3, Nello = 1, Bond = 1, Pay = 1.4f, Power = 2, Leaves = true,
                Vote = new[] { L(O, "Passami il martello. Quello grosso."), L(W, "Per favore. Almeno non la polvere."), L(F, "Io faccio il rumore. Lei fa il resto.") },
                Home = new[] { L(Tale, $"{X.name} finisce il passo che aveva cominciato, e inciampa."), L(G, "Sei stat{0} ferm{0} per giorni!".Replace("{0}", X.O)), L(X.voice, "Ecco perché ho fame."), L(F, "Si sente ancora il martello, nelle orecchie. È normale?"), L(O, "È il cuore, Fosco.") },
                Outcome = $"La statua è a pezzi, e il colpo l’hanno sentito tutti. {X.name} si muove di nuovo."
            },
            new Close
            {
                Skill = Skill.Furtivita, Text = $"«Coprite gli occhi alla statua, e portate via chi vi serve. Una persona sola. Il resto non è nel foglio.»", Note = $"Hai fatto portare via {X.name}, e la statua è rimasta", Regard = 2, Nello = 1, Pay = 0.9f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(N, "Ho una tovaglia benedetta. Cioè, è una tovaglia, e io la benedico."), L(W, "Con le frange? Va bene. Le frange le piacciono."), L(O, "Ti ha detto che le piacciono?"), L(W, "Non ha detto di no.") },
                Home = new[] { L(Tale, $"{X.name} arriva a braccia, dritt{X.O} come un’asse, e davanti alla porta di casa starnutisce."), L(G, "E la statua?"), L(O, "È ancora lì. Ha una tovaglia in testa."), L(F, "Le sta bene, purtroppo.") },
                Outcome = $"{X.name} è tornat{X.O} a casa. La statua ha una tovaglia sugli occhi, e ogni mattina è un po’ più vicina."
            },
            Set(Tempt($"«Lasciate la statua dov’è, tesoro. {X.name} lo faccio muovere io. Mi serve un paio di gambe, in quella città.»".Replace("lo faccio", X.Lo + " faccio"), $"Hai rimesso in piedi {X.name}, con un filo tuo"), c =>
            {
                (c.Skill, c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (Skill.Inganno, -2, -3, 1, 0.6f, true, true);
                c.Vote = new[] { L(Tale, $"Fosco appoggia un dito sulla nuca {X.Di}. Quando lo toglie c’è un filo, e il filo va verso l’alto."), L(W, "Quello non è fermo. Quello è appeso."), L(F, "Da vicino la differenza si nota poco."), L(N, "Io la noto.") };
                c.Home = new[] { L(Tale, $"{X.name} entra, si siede, beve. Ogni gesto comincia un attimo prima dalla nuca."), L(G, "È guarit{0}!".Replace("{0}", X.O)), L(O, "Si muove."), L(G, "È quello che ho detto."), L(F, "Quasi.") };
                c.Outcome = $"{X.name} cammina, parla, e quando non c’è nessuno aspetta. Se la città si ferma, resterà in piedi per te.";
            })
        };
        protected override int Own(PhaseOneState s) => s.WithNello && s.nello >= 4 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Statua paziente", "Altra statua paziente");
        protected override (string, string) FightWords => ("Non guardatele! No, guardatele! Una per uno!", "Sono tornate ferme. Stavolta sono ferme per davvero.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(W, "Avete alzato la voce."), L(Tale, "Le statue in cerchio hanno tutte la testa girata. Un attimo fa guardavano da un’altra parte."), L(O, "Schiena contro schiena. E tenete gli occhi aperti.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "Il nano riprende a spolverare. Quando arriva al posto vuoto spolvera anche quello."), L(W, "Lui non si arrabbia. Aspetta. È peggio."), L(O, $"Il {Him} e quella che ti parla. E noi in mezzo, a portare pesi.") }
            : End(s) == 0 ? new[] { L(Tale, "Al terzo colpo la pietra suona vuota. Al quarto non suona più."), L(N, "Il nano è andato via. Si è portato una scheggia, avvolta nel piumino."), L(F, "Lo sapevo che un giorno la confusione sarebbe servita a qualcosa.") }
            : new[] { L(Tale, "La statua sotto la tovaglia non protesta."), L(F, $"Il {Him} si offenderà?"), L(O, "Fra cent’anni, forse.") };
        protected override Line[] Gone() => new[] { L(Tale, "Quando si voltano il cerchio è vuoto. Le orme sono dieci, tutte uguali, e vanno verso la città."), L(O, "Non abbiamo sentito niente."), L(F, "È proprio quello il problema.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }
}
