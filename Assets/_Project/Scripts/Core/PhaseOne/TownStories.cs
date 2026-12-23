using System.Collections.Generic;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Una scena che succede in paese a una certa ora: si guarda, o la sera se ne sente parlare.</summary>
    public sealed class TownScene
    {
        public string Id;
        public string Place;
        /// <summary>Le ore in cui il filo vibra.</summary>
        public float From, To;
        /// <summary>Chi ci va per conto suo.</summary>
        public string[] Cast;
        /// <summary>Con chi parlano, se è uno del paese.</summary>
        public string With;
        public string Title;
        public Line[] Lines;
        /// <summary>Come la raccontano la sera, se te la sei persa.</summary>
        public Line[] Gossip;
    }

    /// <summary>Tutte le battute del primo giorno a Gormash.</summary>
    public static class TownStories
    {
        public static readonly TownScene[] Scenes =
        {
            new TownScene
            {
                Id = "spada", Place = "fabbro", From = 9.1f, To = 10.9f, Cast = new[] { "ottavia" }, With = "fabbro", Title = "Ottavia e la spada storta",
                Lines = new Line[]
                {
                    new Line("ottavia", "Dodici monete? Questa spada è storta."),
                    new Line("fabbro", "È storta perché ha già vinto."),
                    new Line("ottavia", "E chi la portava?"),
                    new Line("fabbro", "Lui ha perso dopo."),
                    new Line("ottavia", "In battaglia?"),
                    new Line("fabbro", "No. A cena dal capo.")
                },
                Gossip = new Line[]
                {
                    new Line("ottavia", "Il fabbro mi ha implorata di comprare una spada. Implorata, ti dico."),
                    new Line("fosco", "Ho sentito che ti rideva dietro.")
                }
            },
            new TownScene
            {
                Id = "preghiera", Place = "santuario", From = 9.4f, To = 11.1f, Cast = new[] { "nello" }, With = null, Title = "Il ragazzo che prega",
                Lines = new Line[]
                {
                    new Line("", "Un ragazzo in armatura è inginocchiato tra le colonne. Non lo conosci. Lui non conosce te."),
                    new Line("nello", "C’è nessuno? Va bene anche un segno piccolo."),
                    new Line("", "Tra le colonne un filo trema. Il ragazzo alza la testa."),
                    new Line("nello", "Un ragno."),
                    new Line("nello", "Senti, è tutta la settimana che non mi risponde nessuno. Per oggi puoi fare tu?"),
                    new Line("", "Il ragno resta. Il ragazzo sorride come chi non lo faceva da giorni.")
                },
                Gossip = new Line[]
                {
                    new Line("ottavia", "Al santuario c’è un chierico che parla con i ragni."),
                    new Line("fosco", "E loro rispondono?"),
                    new Line("ottavia", "Lui dice di sì.")
                }
            },
            new TownScene
            {
                Id = "cane", Place = "mulino", From = 10.1f, To = 11.9f, Cast = new[] { "fosco" }, With = "mugnaio", Title = "Il cane del mugnaio",
                Lines = new Line[]
                {
                    new Line("mugnaio", "Hai visto una ragazza? Dagna. È mia figlia. È uscita tre giorni fa e non è tornata."),
                    new Line("fosco", "Sono arrivato stamattina. Mi dispiace."),
                    new Line("", "Dietro la porta un cane comincia a ringhiare."),
                    new Line("mugnaio", "Strano. Ringhia solo ai temporali."),
                    new Line("fosco", "Sarà il mio odore."),
                    new Line("mugnaio", "No, è quello il punto. Tu non odori di niente.")
                },
                Gossip = new Line[]
                {
                    new Line("fosco", "Al mulino tutto bene. Il cane mi adora."),
                    new Line("ottavia", "Ringhiava. Si sentiva dal fabbro.")
                }
            },
            new TownScene
            {
                Id = "radice", Place = "erborista", From = 12.6f, To = 14.1f, Cast = new[] { "fosco" }, With = "erborista", Title = "Chi non dorme a Gormash",
                Lines = new Line[]
                {
                    new Line("fosco", "Avete qualcosa per dormire senza sogni?"),
                    new Line("erborista", "Per te, o per quella che ti parla?"),
                    new Line("fosco", "La sentite anche voi?"),
                    new Line("erborista", "No. Ma tu ti giri ogni volta che dice qualcosa."),
                    new Line("fosco", "Allora, ce l’avete?"),
                    new Line("erborista", "Finito. Il capo del paese compra tutto. Lui mi paga per non sognare.")
                },
                Gossip = new Line[]
                {
                    new Line("fosco", "L’erborista ha finito le radici. Le compra tutte il capo."),
                    new Line("ottavia", "Per la zuppa?"),
                    new Line("fosco", "Per la zuppa. Certo.")
                }
            },
            new TownScene
            {
                Id = "conto", Place = "capo", From = 12.9f, To = 14.3f, Cast = new[] { "ottavia" }, With = "capo", Title = "Il capo conta fino a tre",
                Lines = new Line[]
                {
                    new Line("capo", "Siete arrivati in due. Eppure io ne conto sempre tre."),
                    new Line("ottavia", "Allora contate male."),
                    new Line("capo", "Può darsi. Cosa cercate a Gormash?"),
                    new Line("ottavia", "Lavoro. E un letto senza pulci."),
                    new Line("capo", "Il lavoro c’è. Le pulci sono una tradizione."),
                    new Line("", "Mentre Ottavia si allontana, il capo guarda in alto. Proprio verso di te.")
                },
                Gossip = new Line[]
                {
                    new Line("ottavia", "Il capo mi ha fatto i complimenti. A modo suo."),
                    new Line("fosco", "Cos’ha detto?"),
                    new Line("ottavia", "Che ci tiene d’occhio.")
                }
            },
            new TownScene
            {
                Id = "foglio", Place = "bacheca", From = 15.4f, To = 17, Cast = new[] { "ottavia" }, With = "mugnaio", Title = "Ottavia e il padre di Dagna",
                Lines = new Line[]
                {
                    new Line("ottavia", "Ragazza scomparsa nel bosco. Paga doppia. Facile, sarà scappata con un pastore."),
                    new Line("mugnaio", "È mia figlia."),
                    new Line("ottavia", "...Paga doppia di cosa?"),
                    new Line("mugnaio", "Di tutto quello che ho."),
                    new Line("ottavia", "Allora tenetevi metà. E smettete di piangere, che mi viene da farlo gratis.")
                },
                Gossip = new Line[]
                {
                    new Line("ottavia", "In bacheca c’è una ragazza scomparsa. Paga doppia."),
                    new Line("fosco", "Hai gli occhi rossi."),
                    new Line("ottavia", "È il fumo.")
                }
            },
            new TownScene
            {
                Id = "gia-visto", Place = "locanda", From = 15.7f, To = 17.3f, Cast = new[] { "fosco" }, With = "oste", Title = "L’oste che ricorda Fosco",
                Lines = new Line[]
                {
                    new Line("oste", "Io a te ti ho già visto."),
                    new Line("fosco", "Ho una faccia comune."),
                    new Line("oste", "No, no. Avevi un mantello buono e pagavi da bere a tutti."),
                    new Line("fosco", "Allora non ero io di sicuro."),
                    new Line("oste", "Sarà stato vent’anni fa. E non sei invecchiato di un giorno."),
                    new Line("fosco", "Dormo molto.")
                },
                Gossip = new Line[]
                {
                    new Line("fosco", "L’oste mi ha scambiato per un altro. Uno ricco, per giunta."),
                    new Line("ottavia", "Allora si è sbagliato davvero.")
                }
            },
        };

        /// <summary>Cosa succede quando entri con Fosco e non c'è una scena in corso: chi ti risponde e cosa vi dite.</summary>
        public static readonly IReadOnlyDictionary<string, (string with, Line[] lines)> Visits = new Dictionary<string, (string, Line[])>
        {
            ["fabbro"] = ("fabbro", new Line[]
            {
                new Line("fabbro", "Guarda pure. Se tocchi, compri. Se ti tagli, compri lo stesso."),
                new Line("fosco", "Guardo e basta. Da qui.")
            }),
            ["erborista"] = ("erborista", new Line[]
            {
                new Line("erborista", "Pozioni a destra. A sinistra le altre cose."),
                new Line("fosco", "Quali altre cose?"),
                new Line("erborista", "Se lo chiedi, non sono per te.")
            }),
            ["capo"] = ("capo", new Line[]
            {
                new Line("capo", "Lo straniero. Hai bisogno di qualcosa, o stai solo guardando la mia porta?"),
                new Line("fosco", "È una bella porta.")
            }),
            ["bacheca"] = (null, new Line[]
            {
                new Line("", "Due fogli: una ragazza scomparsa nel bosco e un carro di pentole da scortare."),
                new Line("fosco", "Le pentole. Le pentole mi piacciono.")
            }),
            ["mulino"] = ("mugnaio", new Line[]
            {
                new Line("mugnaio", "Se vai verso il bosco, chiamala. Dagna. Risponde sempre, se la chiami."),
                new Line("", "Dietro la porta un cane ringhia piano.")
            }),
            ["santuario"] = (null, new Line[]
            {
                new Line("", "Nessuno cura questo posto da anni. Eppure sull’altare non c’è polvere."),
                new Line("fosco", "Perché ho l’impressione che qui mi conoscano?")
            }),
        };

        /// <summary>Dentro la locanda: con chi puoi parlare e cosa puoi guardare.</summary>
        public static readonly IReadOnlyDictionary<string, Line[]> Inn = new Dictionary<string, Line[]>
        {
            ["oste"] = new Line[]
            {
                new Line("oste", "Letto due monete. Zuppa una. Zuppa senza chiedere cosa c’è dentro, gratis."),
                new Line("fosco", "Prendo il letto.")
            },
            ["mercante"] = new Line[]
            {
                new Line("mercante", "Giro con un carro di pentole. Indovina chi compra pentole in un paese di orchi."),
                new Line("fosco", "Nessuno?"),
                new Line("mercante", "Tutti. Le usano come elmi. Domani riparto e cerco una scorta, se ti interessa.")
            },
            ["viandante"] = new Line[]
            {
                new Line("viandante", "Quello vicino al fuoco è il tavolo del capo. Non si siede più nessuno."),
                new Line("fosco", "Perché?"),
                new Line("viandante", "Una sera ci si è addormentato. Si è svegliato urlando il nome di una donna che qui non conosce nessuno.")
            },
            ["camino"] = new Line[]
            {
                new Line("", "Sopra il camino c’è una ragnatela. L’oste spazza tutto, tranne quella."),
                new Line("fosco", "Strano. Mi viene voglia di salutarla.")
            },
            ["scale"] = new Line[]
            {
                new Line("", "Di sopra ci sono le stanze. Stanotte Fosco dormirà lì, e tu saprai dove trovarlo.")
            },
        };
    }
}
