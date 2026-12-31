using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Le parole degli eroi (vedi <see cref="Hunt"/>): quando trovano Fosco, e quando è finita.</summary>
    public static class HuntTales
    {
        private const string F = Cast.Fosco, O = Cast.Ottavia, Tale = "";

        /// <summary>L'ultimo scontro con loro è andato male (vedi <see cref="Plea.Fell"/>).</summary>
        public const string Fell = "eroi-perso";

        /// <summary>Si trovano davanti, sulla strada.</summary>
        public static List<Line> Meet(PhaseOneState s)
        {
            var here = Hunt.Here(s);
            var back = s.hunt.returns > 0;
            // Chi torna parla per primo.
            var l = new List<Line>
            {
                new Line(Tale, back ? "Sulla strada ci sono delle persone armate. Una Fosco se la ricorda, e si vede che anche lei si ricorda di lui." : $"Sulla strada ci sono {(here.Count == 4 ? "quattro" : "tre")} persone. Le armature sono lucide, e non stanno aspettando un carro.")
            };
            l.AddRange(here.Take(2).Select((x, i) => new Line(x.Voice, back && i == 0 ? x.Again : x.Hello)));
            l.Add(new Line(F, back ? "Di nuovo voi. Speravo in un’altra strada, o in un altro me." : "C’è un errore. Il ritratto è bello, ma quello ha l’aria di sapere cosa fa."));
            if (Hunt.Arrived(s) > 0) l.Add(new Line(Tale, "Dietro la siepe qualcosa si alza su due zampe, e si aggiusta il cappello."));
            if (Hunt.Ally(s) is { } p) l.Add(new Line(O, $"Non siamo soli. {Cast.Name(p.who)} è arrivat{(BandTales.Voice(p.who).Female ? "a" : "o")}, e non ha portato da bere."));
            else l.Add(new Line(O, "Questi sono bravi. Lo dico adesso, così dopo non sembra una scusa."));
            return l;
        }

        public static (string opening, string ending) Words(PhaseOneState s) => s.hunt.returns > 0 ? ("L’altra volta abbiamo vinto noi. Contava, vero?", "Contava. Conta anche questa?") : ("Eroi veri. Non mi avevano mai dato tanta importanza.", "Abbiamo battuto gli eroi. Allora noi cosa siamo?");

        /// <summary>È finita: chi è a terra aspetta, e Fosco lo chiede alla patrona. Se ha perso lui, si rialzano.</summary>
        public static List<Line> After(PhaseOneState s)
        {
            var h = s.hunt;
            if (!h.won)
                return Dialogues.Chain(s, Plea.Spared(s, Fell) ? Plea.Told(s, "un fosso, molto lontano da lì") : new[]
                {
                    new Line(Tale, "Gli eroi hanno scritto al paese che il lavoro è fatto. Il paese ha risposto con una torta."), new Line(O, "Ti ho visto cadere. Ho anche detto due parole. Adesso me le riprendo."),
                    new Line(F, "Erano belle?"), new Line(O, "Erano corte.")
                }, new[] { new Line(Tale, "Per il mondo Fosco è morto. È la prima volta che gli fa comodo.") });
            var x = Hunt.Find(h.last);
            if (x == null) return new List<Line> { new Line(Tale, "Sulla strada restano delle armature lucide, e nessuno dentro.") };
            var gone = h.ran.Select(id => Hunt.Find(id).Name).ToList();
            return Dialogues.Chain(s, new[]
            {
                new Line(Tale, $"{(gone.Count == 0 ? "Gli altri non si muovono più." : $"{string.Join(" e ", gone)} {(gone.Count == 1 ? "scappa" : "scappano")} nel bosco, senza voltarsi.")} {x.Name} resta a terra, e respira."),
                new Line(x.Voice, x.Beaten),
                new Line(F, "È ancora viv" + x.O + ". Mi guarda. Cosa devo farne?",
                    new Choice { Text = "«Che vada, tesoro. Che lo racconti.»", Kind = "Lascia che scappi", Devotion = 1, Note = $"Hai lasciato andare {x.Name}", Then = new[] { new Line(F, "Puoi andare. Se torni, magari scrivi prima."), new Line(Tale, $"{x.Name} se ne va zoppicando. Conta i passi, e si ricorda la strada.") } },
                    new Choice { Text = "«Finisci il lavoro, caro.»", Kind = "Uccidi", Devotion = -1, Then = new[] { new Line(Tale, "Fosco ci mette un po’. Poi non ci mette più niente."), new Line(O, "Era già a terra. Lo dico e basta.") } },
                    new Choice { Text = "«Chiedi se vuole vivere. Poi chiedi per chi.»", Kind = "Offri un patto", Cost = Hunt.Pact, Then = new[] { new Line(Tale, "Un filo scende dal nulla, e aspetta. Non ha fretta."), new Line(x.Voice, x.Signs) } },
                    new Choice { Text = "Resta in silenzio.", Kind = "Silenzio", Then = new[] { new Line(F, "Non risponde. Allora decido io. Vai, prima che impari a farlo bene."), new Line(Tale, $"{x.Name} se ne va zoppicando, e si ricorda la strada.") } })
            });
        }
    }
}
