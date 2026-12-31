using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Il pozzo da cui beve il Divoratore (vedi <see cref="Devourer"/>). Chi ci arriva scopre chi è: è l'unico posto del gioco in cui qualcuno lo dice.
    /// Chiuderlo salva la città, una sorgente buona le dà tempo, e la patrona può anche lasciarlo bere.
    /// </summary>
    internal sealed class LifeWell : LifeStory
    {
        /// <summary>La warlock del Divoratore: il disegno c'era già.</summary>
        internal const string W = Residents.Prefix + "warlock-divoratore-nani-f:La portatrice";
        internal const string Him = "Divoratore";
        /// <summary>L'hanno già fermato qui una volta (<see cref="Quest.what"/>): la Portatrice li aspettava.</summary>
        internal const string Again = "ancora";
        private bool Back => Q.what == Again;

        public override string Truth => Life.Trouble.Well;
        public override Fact Fact => Fact.Thirst;
        public override string[] Places => new[] { "bosco", "pascoli", "santuario" };
        public override string Title => "Il pozzo che ha sete";
        protected override string Notice => Back ? $"È tornata la sete, e l’acqua ha di nuovo quel colore. {Tag(R)}, chiede se qualcuno può andare a sedersi sulla pietra, stavolta per sempre. L’erba secca porta {Where}." : $"Dai pozzi non beve più nessuno: l’acqua ha un colore che non si sa dire, e scende invece di salire. {Tag(R)}, ha seguito l’erba secca. Porta tutta {Where}.";
        protected override string Worse => "Sotto hanno aggiunto: «Offriamo anche il pane». Poi l’hanno cancellato.";
        protected override string Late => $"{R.name} ha smesso di guardare l’erba secca. Adesso guarda la strada, e aspetta chi porta il pane.";
        public override string Secret => $"{R.name} sogna di bere, e più beve più il bicchiere è pieno. In fondo al bicchiere c’è una bocca, e non è la sua.";
        public override string Lure => "«Il pozzo, caro. Qualcuno beve da un piatto che volevo io.»";
        public override int Heart => 2;
        public override int Fear => 2;

        public override (string, string, string) Arriving => (O, "Qui l’erba è grigia. Non secca. Grigia.", "Fa rumore di cenere. L’ho sentita calpestare, una volta. Ero io.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "Le strisce d’erba morta vengono da tutte le parti, e finiscono qui, come le strade in una città."), L(N, "Il mio dio non parla mai. Oggi però sta zitto in un altro modo."), L(O, "C’è una pietra spostata. Sotto c’è un pozzo che nessuno ha scavato."),
            L(Tale, "Dal fondo sale un rumore regolare. Qualcosa deglutisce, senza fretta.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Sopravvivenza, Text = "«Camminate sull’erba morta. Quella viva fa la spia.»", Note = "Li hai fatti arrivare sull’erba morta", Then = new[] { L(F, "E se la calpesto e si offende?"), L(O, "È morta."), L(F, "Appunto. Io mi offenderei.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Butta un sasso, caro. E conta.»", Note = "Gli hai fatto ascoltare il pozzo", Then = new[] { L(F, "Uno. Due. Tre. Quattro."), L(Tale, "Il sasso non tocca il fondo. Torna su, bagnato e più piccolo."), L(O, "L’ha assaggiato."), L(F, "Allora non è un buco. È una gola. E una gola si può chiudere.") } },
            new Clue { Skill = Skill.Persuasione, Text = "«Chiama. Chi mangia da solo si annoia sempre.»", Note = "Gli hai fatto chiamare dentro il pozzo", Then = new[] { L(F, "C’è nessuno?"), L(Tale, "Il pozzo ripete la domanda. Poi ripete il nome di Fosco, che nessuno aveva detto.") } }
        };

        public override string Found => W;
        protected override Line[] Meeting(PhaseOneState s) => Back ? new[]
        {
            L(Tale, "Accanto al pozzo c’è la nana con il cesto. Stavolta ha portato quattro sgabelli."), L(W, "Vi aspettavo. La pietra l’avevate messa bene: ci ho messo un mese."), L(O, "Ce la rimettiamo."),
            L(W, "Gli ho parlato di voi. Non gli capita spesso di alzarsi da tavola con la fame."), L(F, "E cosa ha detto?"), L(W, "Che una città la può perdere. Due volte la stessa, no: si vergogna.")
        } : new[]
        {
            L(Tale, "Accanto al pozzo c’è una nana con un cesto di pane caldo. Ne butta dentro una pagnotta alla volta, e ogni volta si inchina."), L(W, "Non è per voi. È per la città, tra qualche giorno. Prima devono avere abbastanza fame."), Knows(s) ? L(F, "Quella è una gola. Di chi è?") : L(F, "Chi c’è, là sotto?"),
            L(W, $"Il {Him}. Ha mangiato il posto da cui vengo, e poi mi ha chiesto se avevo ancora appetito. Nessuno me l’aveva mai chiesto."), L(O, "Quindi la fame la fate voi. E poi portate il pane."), L(W, "E loro dicono grazie. Voi, con la vostra Signora, come fate?"), L(Tale, "Fosco non risponde. Il filo che ha sulla nuca, per un momento, tira.")
        };
        protected override Line Question => L(O, "Il pozzo è qui, e la pietra anche. Allora?");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Atletica, Text = "«Chiudetelo. Quella città ha già un’altra a cui pensare la notte.»", Note = $"Hai fatto chiudere il pozzo da cui beve il {Him}", Regard = 3, Nello = 1, Bond = 1, Pay = 1.5f, Power = 2, Leaves = true,
                Vote = new[] { L(F, "Rimettiamo la pietra. E poi ci sediamo sopra."), L(W, "Avrà sete da un’altra parte."), L(O, "Allora andrai da un’altra parte anche tu.") },
                Home = new[] { L(Tale, $"{R.name} tira su un secchio. L’acqua è trasparente, e fredda, e non ha niente da dire."), L(G, "Chi era?"), L(F, $"Uno che si chiama {Him}. Credo sia un titolo."), L(M, "Lo conosco, piccolo mio. A tavola non ha mai imparato a lasciare l’ultimo pezzo.") },
                Outcome = Back ? $"Il pozzo è chiuso per la seconda volta. Il {Him} da qui non passa più: ha il suo orgoglio, e un’altra tavola." : $"Il pozzo è chiuso, e la città ha ripreso a bere. Adesso sanno che sotto c’era il {Him}."
            },
            new Close
            {
                Skill = Skill.Sopravvivenza, Text = "«C’è una sorgente buona, dietro la collina. Portate l’acqua, e lasciate stare quello che dorme.»", Note = "Hai fatto portare acqua buona in città, e il pozzo è rimasto aperto", Regard = 2, Nello = 2, Pay = 0.9f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(N, "La gente ha sete adesso. Al pozzo pensiamo dopo."), L(O, "Dopo è una parola che di solito dice Fosco."), L(F, "È una bella parola. Lascia spazio."), L(W, "Aspetterà. È bravissimo ad aspettare, tra un pasto e l’altro.") },
                Home = new[] { L(Tale, "Quattro muli, ventidue botti, e una fila che gira attorno alla piazza."), L(G, "E il pozzo?"), L(O, "È ancora là. Ci beve uno che si chiama " + Him + "."), L(G, "E tornerà?"), L(F, "Non se n’è mai andato.") },
                Outcome = $"La città ha acqua buona per un po’. Il {Him} beve ancora, più piano."
            },
            Set(Tempt("«Lasciatelo bere. E legate un filo al secchio, tesoro: chi beve di là, un poco beve anche per me.»", $"Hai lasciato bere il {Him}, e hai messo un filo nel suo pozzo"), c =>
            {
                (c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (-2, -3, -1, 0.4f, true, true);
                c.Vote = new[] { L(Tale, "Fosco si strappa un filo dalla manica, lo annoda al secchio e lo cala giù. Non si sente toccare niente."), L(W, "Ah. Allora siamo colleghi."), L(N, "Fosco, lì sotto c’è l’acqua di una città intera."), L(F, "Lo so. Me lo ripeto anch’io, da dentro.") };
                c.Home = new[] { L(G, "Allora? Cosa c’era?"), L(F, "Niente. Un pozzo."), L(Tale, $"{R.name} lo guarda, e per un attimo sembra che stia per crederci."), L(O, "Io fuori non lo dico, chi c’era. Ma il nome lo so. E adesso so anche il tuo prezzo.") };
                c.Outcome = $"Il {Him} beve ancora, e un po’ di quello che beve torna su per un filo. In città hanno sempre più fame.";
            })
        };
        protected override int Own(PhaseOneState s) => 0;
        // Disegni di animali normali: quello che hanno di sbagliato è nel nome, finché non ne avranno uno loro.
        protected override List<Fighter> Foes() => Pack("Lupo che non smette di masticare", "Lupa gonfia d’acqua");
        protected override (string, string) FightWords => ("Hanno bevuto! Hanno bevuto tutti da lì!", "Dentro erano vuoti. Come se qualcuno li avesse già mangiati, con calma.");
        protected override Line[] Trouble(PhaseOneState s) => Back ? new[]
        {
            L(W, "L’altra volta avevo portato solo il pane."), L(Tale, "Fischia. L’erba grigia si alza tutta insieme, e sotto ci sono dei lupi che hanno già mangiato."), L(O, "Ci conosce. Allora niente trucchi: davanti io.")
        } : new[]
        {
            L(W, "Non dovevate avvicinarvi alla pietra. Loro ci bevono da piccoli."), L(Tale, "Dall’erba grigia si alzano dei lupi. Si muovono bene, ma nell’ordine sbagliato."), L(O, "Dietro di me. Tutti. Anche tu con il pane.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "La nana se ne va senza cesto. Il pozzo deglutisce ancora, e il filo trema ogni volta."), L(O, $"Il {Him}. Almeno adesso so come si chiama quello che lasciamo fare."), L(F, "E io so com’è il sapore. Vorrei non saperlo.") }
            : End(s) == 0 ? new[] { L(Tale, "La pietra torna al suo posto con un rumore di denti. Poi, per la prima volta da settimane, si sente un grillo."), L(N, "La nana è sparita. Ha lasciato il pane."), L(O, "Nessuno tocchi quel pane."), L(F, "Io l’ho solo guardato.") }
            : new[] { L(Tale, "La sorgente è piccola, e sa di sasso. È l’acqua più buona che abbiano mai bevuto."), L(O, "Reggerà due settimane. Forse."), L(F, $"E il {Him}?"), L(O, "Quello regge di più.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }
}
