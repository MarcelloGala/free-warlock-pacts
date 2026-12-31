using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.Life;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Una città che si è già arresa al Divoratore (vedi <see cref="Devourer"/>), e l'unica persona che quel pane non l'ha mangiato. Prima si ferma la
    /// carovana, poi si chiude il pozzo; oppure si cambiano le ceste e basta; oppure il pane lo porta la patrona, e la città cambia padrona.
    /// </summary>
    internal sealed class LifeBread : LifeStory
    {
        private const string W = LifeWell.W, Him = LifeWell.Him;

        public override string Truth => Life.Trouble.Bread;
        public override Fact Fact => Fact.Thirst;
        public override string[] Places => new[] { "strada", "pascoli" };
        public override string Title => "Il pane dei muli bianchi";
        protected override string Notice => $"In città mangiano tutti, e nessuno ricorda da quando. {Tag(R)}, il pane non l’ha toccato, e ha appeso il foglio di notte. La carovana con i muli bianchi passa {Where}.";
        protected override string Worse => "Sotto c’è un’impronta di farina. Qualcuno ha provato a staccare il foglio, e poi si è distratto per mangiare.";
        protected override string Late => $"{R.name} ha tolto il foglio. Ha ancora fame, e guarda il forno un po’ più a lungo di prima.";
        public override string Secret => $"In tutta la città sogna solo {R.name}. Gli altri dormono a bocca aperta, in fila, come pagnotte.";
        public override string Lure => "«Il pane, tesoro. Una città intera che ubbidisce a chi le riempie il piatto. E il piatto si può cambiare.»";
        public override int Heart => 2;
        public override int Fear => 1;

        public override (string, string, string) Arriving => (O, "Zoccoli. Dodici muli, e nessuno raglia.", "Magari sono educati. Io a tavola non raglio mai.");
        protected override Line[] Traces => new[]
        {
            L(Tale, "La strada è bianca di farina. Le formiche ci girano attorno, tutte, senza prenderne un granello."), L(O, "Non fidarti di quello che le formiche lasciano lì."), L(N, "E il profumo? Io ho mangiato un’ora fa, e ho fame da piangere."),
            L(Tale, "Dietro la curva i muli camminano al passo, dodici ceste per parte. Il vapore esce dai coperchi, e non si raffredda.")
        };
        protected override Clue[] Clues => new[]
        {
            new Clue { Skill = Skill.Furtivita, Text = "«Camminate dietro all’ultimo mulo. Nessuno conta mai i muli.»", Note = "Li hai fatti mettere in fila con la carovana", Then = new[] { L(F, "E se si gira?"), L(O, "Fai la faccia di chi porta il pane."), L(F, "Che faccia è?"), L(O, "Quella. Non muoverla.") } },
            new Clue { Skill = Skill.Percezione, Text = "«Spezzane uno, caro. Non mangiarlo: ascoltalo.»", Note = "Gli hai fatto spezzare una pagnotta", Then = new[] { L(Tale, "Dentro la pagnotta è vuota. Dal vuoto esce un sospiro, e sa di terra bagnata."), L(F, "Non è pane. È quello che lui ha bevuto dai campi, con la crosta sopra."), L(O, "Quindi gli rivende la loro farina.") } },
            new Clue { Skill = Skill.Inganno, Text = "«Dite che avete fame. È la parola che aspettano.»", Note = "Gli hai fatto dire che avevano fame", Then = new[] { L(F, "Abbiamo fame!"), L(Tale, "I dodici muli si fermano nello stesso momento. Poi si girano, tutti dalla stessa parte.") } }
        };

        public override string Found => W;
        protected override Line[] Meeting(PhaseOneState s) => new[]
        {
            L(Tale, "In testa alla carovana c’è una nana con un cesto in braccio, l’unico che non fuma. È il suo pranzo."), s.Has(Devourer.Known) ? L(W, "Ah, i colleghi. Arrivate tardi: qui hanno già detto di sì.") : L(W, $"Porto il pane del {Him}. Il nome potete saperlo: ormai qui hanno già detto di sì."),
            L(O, "Hanno detto di sì perché avevano fame. E la fame gliel’avete fatta voi."), Knows(s) ? L(F, "Il pane è vuoto. L’ho sentito.") : L(F, "E se smettete di portarlo?"),
            L(W, Knows(s) ? "Anche loro. Così non litigano mai." : "Si svegliano. Hanno più fame di prima, e si ricordano tutto. Io non lo farei, a della gente."), L(N, "C’è chi il tuo pane non l’ha mangiato."), L(W, $"{R.name}. Sì. Ogni volta ne avanza una, di pagnotta. La porto a casa io.")
        };
        protected override Line Question => L(O, "La carovana è ferma, e la città aspetta il pranzo. Decidiamo prima che si accorga che è tardi.");
        protected override Close[] Closes(PhaseOneState s) => new[]
        {
            new Close
            {
                Skill = Skill.Atletica, Text = "«Rovesciate le ceste, e poi andate a chiudere il pozzo. Avranno fame: è la prova che sono svegli.»", Note = $"Hai fatto fermare il pane del {Him}, e chiudere il pozzo", Regard = 3, Nello = 1, Bond = 1, Pay = 1.4f, Power = 3, Leaves = true,
                Vote = new[] { L(O, "Giù le ceste. Tutte."), L(W, "Vi malediranno, stasera."), L(F, "Succede spesso. Di solito prima di cena.") },
                Home = new[] { L(Tale, "In piazza sono seduti tutti per terra. Qualcuno piange, qualcuno cerca una gallina, e tutti parlano insieme."), L(G, "Hanno fame."), L(F, "Lo so. Mi dispiace."), L(G, "No. Hanno FAME. Ieri non avevano niente.") },
                Outcome = "La città si è svegliata, e per qualche giorno si mangerà poco. Il pozzo è chiuso."
            },
            new Close
            {
                Skill = Skill.Furtivita, Text = "«Scambiate le ceste con del pane vero. Si sveglieranno a metà boccone, senza farsi male.»", Note = "Hai fatto cambiare il pane, e il pozzo è rimasto aperto", Regard = 2, Nello = 2, Pay = 0.8f, Leaves = true, PeaceIfKnown = true,
                Vote = new[] { L(N, "Al mulino dopo il ponte fanno il pane. Brutto, ma vero."), L(O, "E il pozzo?"), L(N, "Il pozzo non ha sette anni e non piange."), L(W, "Fate pure. Io dico che le ceste le ho perse. Lui, tanto, ha un altro invito.") },
                Home = new[] { L(Tale, "Un bambino morde, si ferma, e fa una smorfia. Poi la fanno tutti. È pane cotto malissimo."), L(G, "Che giorno è?"), L(O, "Tardi. Il pozzo però è ancora aperto, là fuori."), L(G, "E quello torna?"), L(F, "Quando avrà appetito.") },
                Outcome = $"La città si è svegliata senza saltare un pasto. Il pozzo è aperto, e il {Him} sa la strada."
            },
            Set(Tempt("«Il pane portatelo voi, tesoro. Uno sottile, con un mio filo dentro. Hanno già imparato a dire di sì: basta che lo dicano a me.»", $"Hai preso la città al {Him}: adesso il pane lo porti tu"), c =>
            {
                (c.Skill, c.Bond, c.Nello, c.Regard, c.Pay, c.Leaves, c.Peace) = (Skill.Inganno, -2, -3, -1, 0.4f, true, true);
                c.Vote = new[] { L(Tale, "Fosco prende le redini del primo mulo. Il mulo non fa differenza."), L(W, "È un furto."), L(F, "È un cambio di fornaio."), L(N, "Fosco. Dovevamo svegliarli."), L(F, "Lo so. Dormono così bene, però.") };
                c.Home = new[] { L(Tale, "La città fa la fila in silenzio. Le fette sono grigie, e così sottili che ci si vede attraverso."), L(G, "È lo stesso pane."), L(F, "No. Questo è il nostro."), L(Tale, $"{R.name} guarda la fetta, poi la fila, poi Fosco. Ha molta fame. Alla fine morde.") };
                c.Outcome = $"La città mangia dalla tua mano, poco, e dice sempre di sì. Il {Him} ha perso una tavola, e tu hai un filo in più.";
            })
        };
        protected override int Own(PhaseOneState s) => s.WithNello && s.nello >= 3 ? 1 : 0;
        protected override List<Fighter> Foes() => Gang("Mulattiere sazio", "Altro mulattiere sazio");
        protected override (string, string) FightWords => ("Lasciate il pane! No, aspettate, lasciatelo a terra!", "Non hanno mai smesso di masticare. Nemmeno adesso.");
        protected override Line[] Trouble(PhaseOneState s) => new[]
        {
            L(W, "Il pranzo non può fare tardi. Mi spiace."), L(Tale, "I mulattieri posano le briglie. Hanno la bocca piena, le mani libere, e lo sguardo di chi non ha più domande."), L(O, "Gente che mangia mentre picchia. Che maleducazione.")
        };
        protected override Line[] Afterwards(PhaseOneState s) => End(s) == Dark
            ? new[] { L(Tale, "La nana se ne va a piedi, con il suo pranzo freddo sotto il braccio."), L(W, "Glielo dirò, chi siede al suo posto."), L(O, "Fosco, tu stasera non cucini.") }
            : End(s) == 0 ? new[] { L(Tale, "Le orme dei muli riportano al pozzo. La pietra pesa, e dal fondo qualcuno chiede il conto. Poi la pietra va a posto, e non chiede più niente."), L(O, "Adesso la parte difficile: dirlo a gente che ha saltato il pranzo."), L(F, "Il pane rovesciato si è sciolto. Sembra acqua. Era acqua.") }
            : new[] { L(Tale, "Il pane vero pesa il triplo, e un mulo si offende."), L(N, "È la prima volta che rubo per mettere dentro."), L(O, "E il pozzo resta aperto. Che lo sappiamo tutti, quando torna.") };

        protected override Line[] Gone() => new[] { L(Tale, "I muli ripartono senza una frusta e senza un verso. In città suona già la campana del pranzo."), L(O, "Ci hanno girato attorno. Come se fossimo una buca."), L(F, "Mi hanno anche lasciato una pagnotta. Non la mangio. La tengo e basta.") };

        private static Close Set(Close c, Action<Close> set) { set(c); return c; }
    }
}
