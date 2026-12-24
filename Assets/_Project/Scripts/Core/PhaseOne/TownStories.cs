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

        /// <summary>Quello che succede a Gormash nei giorni dopo il primo. Le ultime sono di sera: le trova anche chi arriva tardi.</summary>
        public static readonly TownScene[] Later =
        {
            new TownScene
            {
                Id = "incudine", Place = "fabbro", From = 9, To = 10.8f, Cast = new[] { "ottavia" }, With = "fabbro", Title = "Ottavia e l’incudine",
                Lines = new Line[]
                {
                    new Line("fabbro", "Ancora tu."),
                    new Line("ottavia", "Ancora io. La spada l’hai raddrizzata?"),
                    new Line("fabbro", "Ho storto le altre. Adesso è dritta lei."),
                    new Line("ottavia", "È il ragionamento peggiore che abbia sentito qui."),
                    new Line("fabbro", "Sei arrivata da poco.")
                }
            },
            new TownScene
            {
                Id = "candela", Place = "santuario", From = 10.1f, To = 11.7f, Cast = new[] { "nello" }, With = null, Title = "Nello e la candela",
                Lines = new Line[]
                {
                    new Line("", "Nello accende una candela. Si spegne. La riaccende."),
                    new Line("chierico", "Va bene, ho capito. Sei occupato."),
                    new Line("", "La candela si riaccende da sola."),
                    new Line("chierico", "No, no, fai con calma.")
                }
            },
            new TownScene
            {
                Id = "farina", Place = "mulino", From = 11.6f, To = 13.1f, Cast = new[] { "fosco" }, With = "mugnaio", Title = "Il sacco che pesa giusto",
                Lines = new Line[]
                {
                    new Line("mugnaio", "Reggimi questo sacco. Pesa quaranta chili."),
                    new Line("fosco", "Fatto. Dove lo metto?"),
                    new Line("mugnaio", "Non lo senti?"),
                    new Line("fosco", "Cosa dovrei sentire?"),
                    new Line("mugnaio", "I quaranta chili.")
                }
            },
            new TownScene
            {
                Id = "tisana", Place = "erborista", From = 13.2f, To = 14.7f, Cast = new[] { "ottavia" }, With = "erborista", Title = "Una tisana per qualcun altro",
                Lines = new Line[]
                {
                    new Line("ottavia", "Mi serve qualcosa per uno che di notte parla."),
                    new Line("erborista", "E cosa dice?"),
                    new Line("ottavia", "Risponde."),
                    new Line("erborista", "A chi?"),
                    new Line("ottavia", "È quello che vorrei bere io.")
                }
            },
            new TownScene
            {
                Id = "tasse", Place = "capo", From = 14.8f, To = 16.2f, Cast = new[] { "fosco" }, With = "capo", Title = "Il capo e la tassa sui passi",
                Lines = new Line[]
                {
                    new Line("capo", "Tu cammini molto, in questo paese."),
                    new Line("fosco", "È pavimentato così bene."),
                    new Line("capo", "C’è una tassa, sul camminare."),
                    new Line("fosco", "Da quando?"),
                    new Line("capo", "Da quando ti ho visto camminare.")
                }
            },
            new TownScene
            {
                Id = "avviso", Place = "bacheca", From = 16.3f, To = 17.9f, Cast = new[] { "ottavia" }, With = "mercante", Title = "L’avviso senza firma",
                Lines = new Line[]
                {
                    new Line("mercante", "Leggi qui. «Cercasi qualcuno che abbia sognato un ragno.»"),
                    new Line("ottavia", "Chi l’ha appeso?"),
                    new Line("mercante", "Nessuno. C’era. E sotto ci sono già undici nomi."),
                    new Line("ottavia", "Il dodicesimo ha la tua calligrafia."),
                    new Line("mercante", "Lo so. È questo che mi disturba.")
                }
            },
            new TownScene
            {
                Id = "brindisi", Place = "locanda", From = 18.4f, To = 20, Cast = new[] { "fosco" }, With = "oste", Title = "Il brindisi ai presenti",
                Lines = new Line[]
                {
                    new Line("oste", "Offre la casa. Si brinda agli assenti."),
                    new Line("fosco", "A chi?"),
                    new Line("oste", "Non mi ricordo. Per questo si brinda."),
                    new Line("fosco", "Allora a lui."),
                    new Line("", "Fosco beve. Per un attimo, il tavolo vuoto gli sembra il suo.")
                }
            },
            new TownScene
            {
                Id = "lanterne", Place = "santuario", From = 19.2f, To = 20.7f, Cast = new[] { "ottavia", "nello" }, With = null, Title = "Le lanterne contate",
                Lines = new Line[]
                {
                    new Line("ottavia", "Perché ne accendi sette?"),
                    new Line("chierico", "Una per ogni casa in cui stanotte dormono bene."),
                    new Line("ottavia", "Le case sono dodici."),
                    new Line("chierico", "Lo so."),
                    new Line("", "Restano a guardare le finestre finché si spengono.")
                }
            },
            new TownScene
            {
                Id = "ultimo-giro", Place = "locanda", From = 20.6f, To = 22.2f, Cast = new[] { "fosco" }, With = "oste", Title = "L’ultimo giro",
                Lines = new Line[]
                {
                    new Line("oste", "Si chiude. Chi resta lava i bicchieri."),
                    new Line("fosco", "Resto. Tanto poi sogno."),
                    new Line("oste", "E ti dispiace?"),
                    new Line("fosco", "Dipende da chi c’è."),
                    new Line("oste", "Parli come mia moglie. Dormiva anche lei così, prima di partire.")
                }
            }
        };

        /// <summary>Cosa succede quando ci porti Fosco e non c'è una scena in corso, nei luoghi all'aperto (nelle case si entra: <see cref="Rooms"/>).</summary>
        public static readonly IReadOnlyDictionary<string, Line[]> Visits = new Dictionary<string, Line[]>
        {
            ["bacheca"] = new Line[]
            {
                new Line("", "Due fogli: una ragazza scomparsa nel bosco e un carro di pentole da scortare."),
                new Line("fosco", "Le pentole. Le pentole mi piacciono.")
            },
            ["santuario"] = new Line[]
            {
                new Line("", "Nessuno cura questo posto da anni. Eppure sull’altare non c’è polvere."),
                new Line("fosco", "Perché ho l’impressione che qui mi conoscano?")
            },
        };

        /// <summary>Dentro le case: con chi puoi parlare e cosa puoi guardare, per ogni <see cref="RoomSpot"/> tranne l'uscita.</summary>
        public static readonly IReadOnlyDictionary<string, Line[]> Rooms = new Dictionary<string, Line[]>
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

            // dal fabbro
            ["da-fabbro"] = new Line[]
            {
                new Line("fabbro", "Guarda pure. Se tocchi, compri. Se ti tagli, compri lo stesso."),
                new Line("fosco", "Guardo e basta. Da qui.")
            },
            ["armi"] = new Line[]
            {
                new Line("", "Sei spade in fila. Cinque sono storte. La sesta ha un cartellino: «quasi dritta»."),
                new Line("fosco", "Quella costerà di più."),
                new Line("fabbro", "Quella costa meno. Non ha ancora vinto niente.")
            },
            ["elmi"] = new Line[]
            {
                new Line("", "Gli elmi sono in ordine di misura. Uno ha ancora il manico."),
                new Line("fosco", "Non dico niente."),
                new Line("fabbro", "Bravo.")
            },
            ["forgia"] = new Line[]
            {
                new Line("", "Fosco tiene la mano sopra le braci. Aspetta di sentire caldo. Aspetta ancora."),
                new Line("fosco", "Dev’essere quasi spenta."),
                new Line("fabbro", "Togli quella mano, matto!")
            },

            // dall'erborista
            ["da-erborista"] = new Line[]
            {
                new Line("erborista", "Pozioni a destra. A sinistra le altre cose."),
                new Line("fosco", "Quali altre cose?"),
                new Line("erborista", "Se lo chiedi, non sono per te.")
            },
            ["pozioni"] = new Line[]
            {
                new Line("", "Le etichette sono in ordine: «ferite», «ferite gravi», «ferite che ti sei cercato»."),
                new Line("fosco", "Dell’ultima ne fate tanta?"),
                new Line("erborista", "Non sta mai sullo scaffale più di un giorno.")
            },
            ["barattoli"] = new Line[]
            {
                new Line("", "Dietro la tenda i barattoli non hanno etichetta. In uno, qualcosa si gira dall’altra parte."),
                new Line("fosco", "Scusate.")
            },
            ["calderone"] = new Line[]
            {
                new Line("", "Bolle piano. Sa di menta e di temporale."),
                new Line("erborista", "Non assaggiare."),
                new Line("fosco", "Non stavo assaggiando."),
                new Line("erborista", "Non ancora.")
            },

            // dal capo
            ["da-capo"] = new Line[]
            {
                new Line("capo", "Lo straniero. Hai bisogno di qualcosa, o sei entrato solo a guardare il mio trono?"),
                new Line("fosco", "È un bel trono.")
            },
            ["trono"] = new Line[]
            {
                new Line("", "Il trono è tutto zanne. Solo il cuscino è consumato, come se qualcuno ci passasse anche le notti."),
                new Line("fosco", "Comodo non è. Però si vede bene la porta.")
            },
            ["registro"] = new Line[]
            {
                new Line("", "È il registro di chi entra in paese. Oggi dice: «una donna con la spada», «un uomo pallido». Sotto c’è un numero tre, e la riga è vuota."),
                new Line("fosco", "Avrà perso il conto.")
            },
            ["radici"] = new Line[]
            {
                new Line("", "Sacchi di radici, uno sopra l’altro. Basterebbero a tutto il paese per anni."),
                new Line("fosco", "Nessuno mangia così tanta zuppa."),
                new Line("capo", "Non toccare quelle.")
            },

            // al mulino
            ["da-mugnaio"] = new Line[]
            {
                new Line("mugnaio", "Se vai verso il bosco, chiamala. Dagna. Risponde sempre, se la chiami."),
                new Line("", "Dietro i sacchi un cane ringhia piano.")
            },
            ["macina"] = new Line[]
            {
                new Line("", "La macina gira. La farina trabocca da tre giorni e nessuno la raccoglie."),
                new Line("mugnaio", "Era compito suo.")
            },
            ["letto"] = new Line[]
            {
                new Line("", "Un letto piccolo, rifatto bene. Sotto, nella farina, resta l’impronta di due stivali che non ci sono più."),
                new Line("fosco", "Si è messa gli stivali buoni.")
            },
            ["cane"] = new Line[]
            {
                new Line("", "Due occhi, dietro i sacchi. Il ringhio si sente fin nel pavimento."),
                new Line("fosco", "Ciao."),
                new Line("", "Il ringhio sale di un tono.")
            },

            // dall'ortolana
            ["da-ortolana"] = new Line[]
            {
                new Line("ortolana", "Chiudi, che entra il paese."),
                new Line("fosco", "Sono entrato solo io."),
                new Line("ortolana", "E ti pare poco? Siediti. Non sulle cipolle.")
            },
            ["zuppa"] = new Line[]
            {
                new Line("", "Zuppa di cavolo. La casa sa di cavolo, le coperte sanno di cavolo."),
                new Line("fosco", "Finalmente so di qualcosa anch’io.")
            },
            ["cavoli"] = new Line[]
            {
                new Line("", "Cavoli grossi come teste. A uno hanno disegnato una faccia."),
                new Line("fosco", "Somiglia all’oste."),
                new Line("ortolana", "È l’oste.")
            },
        };
    }
}
