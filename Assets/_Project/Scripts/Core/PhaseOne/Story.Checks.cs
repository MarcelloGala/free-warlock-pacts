using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le due prove di ogni missione generata. La prima è sulle tracce: se riesce si arriva piano, si capisce la verità (e chi la sa può evitare lo scontro) o se ne fa
    /// scappare uno; se va benissimo trovano anche una scorciatoia per tornare. La seconda è al bivio, e decide la missione: riuscita, va come volevano; fallita di poco
    /// si combatte, e se perdono è fallito tutto; fallita di tanto è finita lì. Quello che la patrona impone con il Potere riesce sempre, senza tirare.
    /// </summary>
    public abstract partial class Story
    {
        private Check Trail => Q.checks.Find(c => c.what == Checks.Traces);
        private Check Hunch => Q.checks.Find(c => c.what == Checks.Extra);
        private Check Turn => Q.checks.Find(c => c.what == Checks.Turning);

        private bool Slipped => Turn is { } t && t.Margin <= -Checks.Wide;
        private bool Botched => Turn is { Passed: false };

        /// <summary>La missione è andata male: niente paga, e il guaio resta dov'era.</summary>
        public bool Failed(PhaseOneState s) => Q.done ? Q.failed : Slipped || Botched && s.Has(Lost) && !Plea.Spared(s, Lost);

        /// <summary>Hanno scelto come seguire le tracce: si tira, una volta sola.</summary>
        internal void Track(PhaseOneState s, int way)
        {
            if (Trail != null) return;
            var facts = new[] { Quiet, Truly, Noise };
            var c = Checks.Roll(s, Q, Checks.Traces, Clues[way].Skill, false);
            if (c.Passed) s.Remember(facts[way]);
            else if (way != Second) s.Remember(Alarm);
            var known = c.Passed && way == Second;
            if (!known && Checks.Sharp(s, Q) is { } who) known = Checks.Roll(s, Q, Checks.Extra, Skill.Indagare, false, who).Passed;
            if (known) s.Remember(Truly);
            Q.shortcut = c.Margin >= Checks.Wide;
        }

        /// <summary>Il secondo modo di seguire le tracce: capire.</summary>
        private const int Second = 1;
        /// <summary>Li hanno sentiti arrivare.</summary>
        private string Alarm => Id + "-sentiti";

        /// <summary>Il finale è scelto: se non l'ha imposto la patrona, bisogna riuscirci. Chi sa la verità ha vantaggio.</summary>
        private void Turned(PhaseOneState s, int end)
        {
            if (!s.Has(Forced(end)) && Turn == null) Checks.Roll(s, Q, Checks.Turning, Closes(s)[end].Skill, Knows(s));
        }

        // ---------------------------------------------------------------- a parole

        /// <summary>«Sussurro · Furtività, 65%».</summary>
        private string Odds(PhaseOneState s, string kind, Skill skill, bool edge) => $"{kind} · {Checks.Name(skill)}, {Checks.Chance(s, Q, skill, edge)}%";

        /// <summary>Una delle frasi, sempre la stessa per questa missione.</summary>
        private T One<T>(params T[] all) => all[(Q.id.Sum(c => c) + Q.born) % all.Length];

        /// <summary>Com'è andata con le tracce.</summary>
        private IEnumerable<Line> Tracked(int way)
        {
            if (Trail is not { } c) return Clues[way].Then;
            var l = new List<Line> { Checks.Told(c) };
            if (c.Passed) l.AddRange(way == Second ? Understood : Clues[way].Then);
            else l.AddRange(way == 0 ? Creaked : way == Second ? Puzzled : Ridiculed);
            if (Hunch is { } h)
            {
                l.Add(new Line(Tale, $"Intanto {Cast.True(h.who)} guarda dove gli altri non hanno guardato.").Exactly());
                l.Add(Checks.Told(h));
                if (h.Passed) l.AddRange(Understood);
                else l.Add(new Line(Tale, "Era solo un sasso. Un bel sasso, però."));
            }
            if (Q.shortcut) l.Add(new Line(Tale, One("Guardando così bene per terra trovano anche un sentiero più corto. Per tornare ci metteranno meno.", "Tra due siepi c’è un passaggio che non è su nessuna mappa. Al ritorno è mezz’ora di fango in meno.", "Le tracce tagliano per una strada che nessuno aveva nominato. Al ritorno faranno quella.")));
            return l;
        }

        /// <summary>La verità, e la cosa che la dice.</summary>
        private IEnumerable<Line> Understood => Clues[Second].Then.Append(Keepsakes.Clue(Q));

        private Line[] Creaked => One(
            new[] { new Line(Tale, "Nel raggio di un miglio c’è un solo ramo secco. Fosco lo trova con il piede."), new Line(O, "Ormai lo sanno."), new Line(F, "Magari pensano che sia un cervo."), new Line(O, "Un cervo non chiede scusa al ramo.") },
            new[] { new Line(F, "Sono silenziosissimo."), new Line(O, "Lo stai dicendo ad alta voce."), new Line(Tale, "Più avanti qualcuno smette di parlare.") },
            new[] { new Line(Tale, "Avanzano piano, in fila, senza respirare. Poi a Fosco viene da starnutire."), new Line(O, "Tienilo."), new Line(Tale, "Non lo tiene.") });

        private Line[] Puzzled => One(
            new[] { new Line(F, "Ho capito tutto."), new Line(O, "Cosa?"), new Line(F, "Che ci sono delle tracce."), new Line(Tale, "Guardano ancora un po’. Le tracce non aggiungono altro.") },
            new[] { new Line(Tale, "Fosco guarda da vicino, poi da lontano, poi con un occhio solo."), new Line(F, "Per me è come dice il foglio."), new Line(O, "Il foglio l’ha scritto uno che non c’era."), new Line(F, "Allora siamo pari.") },
            new[] { new Line(O, "Qui c’è qualcosa che non torna."), new Line(F, "Cosa?"), new Line(O, "Se lo sapessi tornerebbe."), new Line(Tale, "Ci passano sopra, e con gli stivali cancellano la parte che contava.") });

        private Line[] Ridiculed => One(
            new[] { new Line(Tale, "Lo fanno, con convinzione. Dall’altra parte c’è un silenzio lungo, e poi qualcuno ride."), new Line(O, "Non se l’è bevuta nessuno."), new Line(F, "Uno ha riso. È già qualcosa.") },
            new[] { new Line(Tale, "La voce di Fosco parte bene e finisce due toni più in alto."), new Line(O, "Adesso sanno dove siamo, quanti siamo, e che hai paura."), new Line(F, "Quanti siamo no.") },
            new[] { new Line(Tale, "Non scappa nessuno. Anzi, si sente che si mettono comodi ad aspettare."), new Line(F, "Nella mia testa funzionava."), new Line(O, "Nella tua testa vive un sacco di gente.") });

        /// <summary>Com'è andata al bivio, dopo che hanno deciso.</summary>
        private IEnumerable<Line> Turned(PhaseOneState s)
        {
            if (Turn is not { } c) yield break;
            yield return Checks.Told(c);
            if (Slipped) yield return new Line(O, One("Ecco. Lo sapevo mentre lo dicevi.", "Era un buon piano. L’hai spiegato troppo.", "Dimmi che c’era una seconda parte."));
            else if (Botched) yield return new Line(Tale, One("Per un momento sembra fatta. Poi qualcuno dice una parola di troppo, e non è l’unico ad averla sentita.", "Ci vanno vicinissimo. Vicinissimo, però, è ancora fuori.", "Quasi. Il rumore del quasi arriva parecchio lontano."));
            else if (!Peaceful(s)) yield return new Line(Tale, One("Va come volevano. Quelli che stanno arrivando, però, non erano nel piano.", "Funziona. Hanno anche il tempo di mettersi al posto giusto, prima che arrivi il resto.", "È fatta, e senza rumore. Il rumore arriva adesso, dalla strada."));
        }

        /// <summary>Cosa vedono quando è andata male: chi cercavano non c'è più.</summary>
        protected virtual Line[] Gone() => Fact switch
        {
            Fact.Missing => new[] { new Line(Tale, "Quando si voltano non c’è più nessuno. Restano due orme, e vanno dalla parte sbagliata."), new Line(F, "Era qui. Ci stavamo parlando."), new Line(O, "Tu, ci stavi parlando.") },
            Fact.Beast => new[] { new Line(Tale, "Un fruscio, un ramo che si muove, e poi solo il ramo. La bestia è già lontana, e adesso sa che faccia hanno."), new Line(O, "Tornerà."), new Line(F, "Anche noi, no? Magari a orari diversi.") },
            Fact.Stolen => new[] { new Line(Tale, "Quello che cercavano è sparito un’altra volta, con chi lo portava. Stavolta l’hanno visto succedere."), new Line(O, "Rubato due volte. La seconda davanti a noi."), new Line(F, "Almeno adesso siamo testimoni.") },
            Fact.Haunted => new[] { new Line(Tale, "La porta si chiude dall’interno, piano, con molta educazione. Poi non si apre più."), new Line(F, "Bussiamo?"), new Line(O, "Hanno appena finito di dirci di no.") },
            Fact.Blood => new[] { new Line(Tale, "Chi doveva restare ad ascoltare se n’è andato mentre ascoltava. Per terra manca anche il coltello."), new Line(O, "Il coltello c’era."), new Line(F, "C’era, sì.") },
            Fact.Owed => new[] { new Line(Tale, "Di chi cercavano resta una sedia ancora calda. I conti se li è portati via."), new Line(F, "Magari è andato a prendere i soldi."), new Line(O, "Dalla finestra?") },
            _ => new[] { new Line(Tale, "Nel pozzo qualcosa ride, o è l’acqua. Poi torna a bere, con calma."), new Line(O, "Non l’abbiamo nemmeno disturbato."), new Line(F, "Io un po’ mi sono disturbato.") }
        };

        /// <summary>Cosa si dice a chi li ha mandati.</summary>
        private Line[] Emptyhanded() => One(
            new[] { new Line(G, "Allora?"), new Line(F, "Abbiamo delle novità."), new Line(G, "Buone?"), new Line(O, "Novità."), new Line(Tale, $"{Up(Who.The)} riprende il foglio, lo liscia con la mano, e lo riappende da un’altra parte.") },
            new[] { new Line(F, "Ci siamo andati molto vicino."), new Line(G, "Quanto vicino?"), new Line(O, "Abbastanza da vedere che andava male."), new Line(Tale, $"{Up(Who.The)} non si arrabbia. Li ringrazia, che è peggio.") },
            new[] { new Line(Tale, $"{Up(Who.The)} guarda dietro di loro, per vedere se manca qualcosa. Manca tutto."), new Line(G, "Siete tornati da soli."), new Line(F, "Però siamo tornati."), new Line(O, "Non aiutare.") });

        private string Shame => $"È andata male. {One($"{Up(Who.The)} ha ancora lo stesso problema, e adesso lo sa tutto il paese.", $"Sono tornati a mani vuote, e {Who.The} ha chiesto a qualcun altro.", $"Il lavoro è rimasto a metà. L’altra metà ce l’ha ancora {Who.The}.")}";
    }
}
