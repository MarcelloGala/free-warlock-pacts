using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un sussurro tra cui scegliere: come risponde Fosco e quanto lo sposta sulla scala Devoto-Obbligato.</summary>
    public sealed class Whisper
    {
        public string Text;
        public string Reply;
        public int Lean;
    }

    /// <summary>Una battuta. Se ha dei sussurri, dopo averla letta sceglie il giocatore.</summary>
    public sealed class Line
    {
        public string Who;
        public string Text;
        public IReadOnlyList<Whisper> Whispers;
    }

    /// <summary>I testi della cripta. Sono bozze: si cambiano qui senza toccare altro.</summary>
    public static class Dialogues
    {
        public const string Fosco = "Fosco";
        public const string Tessitrice = "La Tessitrice";

        /// <summary>Sullo schermo nero, prima di tutto.</summary>
        public static readonly IReadOnlyList<string> Dark = new[]
        {
            "Di quell'uomo, nella rovina, è rimasto solo lo zaino.",
            "I tuoi fili si intrecciano attorno al suo ricordo, finché ne prendono la forma.",
            "Non è lui. Ma questo lo sai soltanto tu."
        };

        private static readonly Line[] First =
        {
            new Line { Who = Tessitrice, Text = "Ben svegliato, tesoro. Hai dormito così bene che ho quasi deciso di mangiarti." },
            new Line
            {
                Who = Fosco, Text = "Chi c'è? Dove sono... perché ho del filo in bocca?", Whispers = new[]
                {
                    new Whisper { Text = "Sono quella che ti ha tenuto in vita.", Reply = "Allora... grazie? Credo. Grazie.", Lean = 2 },
                    new Whisper { Text = "Sono il sogno da cui non ti sei svegliato.", Reply = "No. No, no. Io adesso mi sveglio. Adesso.", Lean = -2 },
                    new Whisper { Text = "(Resta in silenzio.)", Reply = "...C'è qualcuno? Preferivo quando parlavi. Credo.", Lean = 0 }
                }
            },
            new Line { Who = Fosco, Text = "Ricordo un sogno. C'era un ragno grande come una chiesa, e mi chiamava per nome." },
            new Line { Who = Tessitrice, Text = "Ti ho tenuto al caldo per anni, piccolo mio. Fuori ti hanno dimenticato tutti, e se urli non verrà nessuno." },
            new Line
            {
                Who = Fosco, Text = "E cosa vuoi da me?", Whispers = new[]
                {
                    new Whisper { Text = "Niente, per ora. Te lo chiederò al momento giusto.", Reply = "\"Al momento giusto\" non mi piace. Però non hai detto \"mangiarti\".", Lean = 1 },
                    new Whisper { Text = "Tutto. Ma con calma.", Reply = "Con calma. Va bene. Con calma va benissimo.", Lean = -1 }
                }
            },
            new Line { Who = Fosco, Text = "E io cosa ci guadagno?" },
            new Line { Who = Tessitrice, Text = "Un dono, caro: un filo del mio potere. Esci da qui e dimostrami che lo meriti, o lo riprendo insieme alla mano." },
            new Line { Who = Fosco, Text = "Le mie dita... fanno luce. È normale che facciano luce?" }
        };

        private static readonly Line[] FirstReturn =
        {
            new Line { Who = Fosco, Text = "Ero morto. Il goblin, il coltello... io ero morto!" },
            new Line
            {
                Who = Tessitrice, Text = "Lo eri, tesoro. Poi ti ho ricucito. Prova a farmi sprecare altro filo.", Whispers = new[]
                {
                    new Whisper { Text = "Finché sei mio, non ti lascio andare.", Reply = "È la cosa più gentile e più brutta che mi abbiano mai detto.", Lean = 1 },
                    new Whisper { Text = "Sei fatto di fili, Fosco. I fili non muoiono.", Reply = "Io sono una persona. Sono una persona. Vero?", Lean = -2 }
                }
            }
        };

        private static readonly Line[] LaterReturn =
        {
            new Line { Who = Fosco, Text = "Di nuovo qui. Di nuovo il filo in bocca." },
            new Line { Who = Tessitrice, Text = "Riprova, caro. Ho tutta l'eternità, e tu hai molte ossa." }
        };

        public static readonly IReadOnlyList<Line> Victory = new[]
        {
            new Line { Who = Fosco, Text = "Ho vinto. O hai vinto tu? Non mi piace questa domanda." },
            new Line { Who = Tessitrice, Text = "Bravo, tesoro. La porta è aperta. Cammina, prima che cambi idea." }
        };

        /// <summary>Il dialogo accanto al bozzolo: la prima volta è il patto, poi è il ritorno di chi si è disfatto.</summary>
        public static IReadOnlyList<Line> AtCocoon(int deaths) => deaths == 0 ? First : deaths == 1 ? FirstReturn : LaterReturn;
    }
}
