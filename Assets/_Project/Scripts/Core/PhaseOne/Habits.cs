using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>A cosa serve un edificio. Un'abitudine si può fare solo dove l'edificio ha almeno uno dei suoi segni (vedi <see cref="TownHabit.Uses"/>).</summary>
    [Flags]
    public enum Use
    {
        None = 0,
        Trade = 1,
        Arms = 2,
        Potions = 4,
        Board = 8,
        Table = 16,
        Games = 32,
        Prayer = 64,
        Bath = 128,
        Books = 256,
        Training = 512,
        Stage = 1024,
        Green = 2048
    }

    /// <summary>Una cosa che qualcuno fa in città.</summary>
    public sealed class TownHabit
    {
        public string Id;
        /// <summary>All'infinito, poi mentre la fa e dopo che l'ha fatta: "Leggere", "legge un libro", "ha letto un libro".</summary>
        public string Name, Now, Done;
        /// <summary>Gli edifici adatti: basta un segno in comune.</summary>
        public Use Uses;
        public float Hours = 1;
        /// <summary>Quanto costa, se se lo può permettere.</summary>
        public int Cost;
        /// <summary>Si torna con qualche moneta in più, o in meno.</summary>
        public bool Gamble;
        /// <summary>La fanno tutti, una volta per ogni città.</summary>
        public bool Must;
    }

    /// <summary>Le abitudini di una persona: quelle sue, e il giorno in cui le ha fatte l'ultima volta. Si salva.</summary>
    [Serializable]
    public sealed class Habits
    {
        public string who = "";
        public List<string> mine = new List<string>();
        public List<int> last = new List<int>();

        // ---------------------------------------------------------------- tutte quante

        /// <summary>Quante ne ha ognuno, comprese quelle che fanno tutti.</summary>
        public const int Each = 10;
        public const string Sell = "vendere", Buy = "comprare", Seek = "cercare-missioni";

        private static TownHabit Must(string id, string name, string now, string done, Use uses, float hours) => new TownHabit { Id = id, Name = name, Now = now, Done = done, Uses = uses, Hours = hours, Must = true };
        private static TownHabit One(string id, string name, string now, string done, Use uses, float hours = 1, int cost = 0) => new TownHabit { Id = id, Name = name, Now = now, Done = done, Uses = uses, Hours = hours, Cost = cost };
        private static TownHabit Bet(string id, string name, string now, string done, float hours = 1) => new TownHabit { Id = id, Name = name, Now = now, Done = done, Uses = Use.Games, Hours = hours, Gamble = true };

        public static readonly IReadOnlyList<TownHabit> All = new[]
        {
            Must(Sell, "Vendere quello che non serve", "vende quello che non serve più", "ha venduto quello che non serviva", Use.Trade, 0.75f),
            Must(Buy, "Comprare pozioni e roba migliore", "compra pozioni e guarda le armi nuove", "ha fatto acquisti", Use.Arms | Use.Potions, 0.75f),
            Must(Seek, "Cercare missioni", "legge i fogli in bacheca", "ha letto i fogli in bacheca", Use.Board, 0.6f),

            One("pregare", "Pregare", "prega, a occhi chiusi", "ha pregato", Use.Prayer),
            One("candela", "Accendere una candela", "accende una candela e resta a guardarla", "ha acceso una candela", Use.Prayer, 0.6f, 1),
            One("confessarsi", "Confessare qualcosa", "confessa qualcosa, a bassa voce", "ha confessato qualcosa", Use.Prayer, 0.8f),
            One("inni", "Cantare gli inni", "canta gli inni, in ritardo sugli altri", "ha cantato gli inni", Use.Prayer | Use.Stage),
            One("elemosina", "Fare l’elemosina", "lascia qualche moneta a chi ne ha meno", "ha fatto l’elemosina", Use.Prayer | Use.Trade, 0.5f, 2),

            One("bere", "Bere qualcosa", "beve, e il bicchiere non resta vuoto", "ha bevuto", Use.Table, 1.2f, 2),
            One("mangiare", "Mangiare bene", "mangia come se non ci fosse un domani", "ha mangiato per due", Use.Table, 1, 3),
            One("pisolino", "Fare un pisolino", "dorme su una sedia", "ha dormito su una sedia", Use.Table | Use.Green, 1.2f),
            One("ascoltare-storie", "Ascoltare le storie degli altri", "ascolta le storie di chi viene da lontano", "ha ascoltato le storie degli altri", Use.Table | Use.Stage),
            One("lettere", "Scrivere una lettera", "scrive una lettera, e poi la strappa", "ha scritto una lettera", Use.Table | Use.Books, 0.8f, 1),
            One("chiacchiere", "Chiacchierare con chi capita", "chiacchiera con chi capita", "ha chiacchierato con mezza città", Use.Table | Use.Trade | Use.Bath),

            Bet("dadi", "Giocare a dadi", "gioca a dadi", "ha giocato a dadi"),
            Bet("carte", "Giocare a carte", "gioca a carte, senza espressione", "ha giocato a carte", 1.2f),
            Bet("scommettere", "Scommettere", "scommette sulla corsa dei topi", "ha scommesso sulla corsa dei topi", 0.8f),
            One("scacchi", "Giocare a scacchi", "gioca a scacchi con qualcuno che bara", "ha giocato a scacchi", Use.Games | Use.Books, 1.2f),
            One("braccio-di-ferro", "Fare a braccio di ferro", "fa a braccio di ferro", "ha fatto a braccio di ferro", Use.Games | Use.Table | Use.Training, 0.6f),

            One("lavarsi", "Lavarsi", "si lava via la strada di dosso", "ha fatto il bagno", Use.Bath, 1, 2),
            One("acqua-fredda", "Fare un bagno freddo", "entra nell’acqua fredda, un dito alla volta", "ha fatto un bagno freddo", Use.Bath, 0.7f),
            One("barbiere", "Farsi sistemare i capelli", "si fa sistemare i capelli", "ha i capelli in ordine", Use.Bath | Use.Trade, 0.7f, 2),
            One("bucato", "Lavare i panni", "lava i panni, e l’acqua cambia colore", "ha lavato i panni", Use.Bath, 0.9f),

            One("leggere", "Leggere", "legge, e ogni tanto muove le labbra", "ha letto un libro fino a metà", Use.Books | Use.Green, 1.2f),
            One("mappe", "Studiare le mappe", "studia le mappe, girandole", "ha studiato le mappe", Use.Books),
            One("copiare", "Copiare una pagina", "copia una pagina che non capisce", "ha copiato una pagina", Use.Books, 0.9f, 1),
            One("diario", "Scrivere il diario", "scrive il diario, e copre la pagina con la mano", "ha scritto il diario", Use.Books | Use.Table | Use.Green, 0.7f),
            One("genealogie", "Cercare il proprio cognome", "cerca il suo cognome nei registri", "ha cercato il suo cognome nei registri", Use.Books | Use.Prayer),

            One("allenarsi", "Allenarsi", "si allena contro un palo, e il palo resiste", "ha preso a botte un palo", Use.Training, 1.2f),
            One("bersaglio", "Tirare al bersaglio", "tira al bersaglio", "ha tirato al bersaglio", Use.Training, 0.9f),
            One("correre", "Correre", "corre in tondo, senza essere in fuga", "ha corso in tondo", Use.Training | Use.Green, 0.6f),
            One("duello", "Duellare per gioco", "duella per gioco, quasi", "ha duellato per gioco", Use.Training, 0.8f),
            One("lucidare", "Lucidare l’arma", "lucida l’arma finché ci si specchia", "ha lucidato l’arma", Use.Training | Use.Arms, 0.7f),

            One("teatro", "Guardare uno spettacolo", "guarda uno spettacolo, e fa domande", "ha visto uno spettacolo", Use.Stage, 1.3f, 2),
            One("musica", "Ascoltare la musica", "ascolta la musica, battendo il tempo sbagliato", "ha ascoltato la musica", Use.Stage | Use.Table),
            One("ballare", "Ballare", "balla, e gli altri fanno spazio", "ha ballato", Use.Stage | Use.Table, 0.8f),
            One("raccontare", "Raccontare le proprie imprese", "racconta le sue imprese, un po’ allungate", "ha raccontato le sue imprese", Use.Stage | Use.Table, 0.9f),
            One("marionette", "Guardare le marionette", "guarda le marionette, soprattutto i fili", "ha guardato le marionette", Use.Stage, 0.7f, 1),

            One("passeggiare", "Passeggiare", "passeggia senza una meta", "ha passeggiato senza una meta", Use.Green, 0.8f),
            One("piccioni", "Dare da mangiare ai piccioni", "dà da mangiare ai piccioni, che ormai lo pretendono", "ha dato da mangiare ai piccioni", Use.Green, 0.6f),
            One("disegnare", "Disegnare", "disegna le facce di chi passa", "ha disegnato le facce di chi passava", Use.Green | Use.Books, 1),
            One("gatti", "Accarezzare i gatti", "accarezza un gatto che non ha chiesto niente", "ha trovato un gatto", Use.Green | Use.Bath, 0.5f),
            One("nuvole", "Guardare le nuvole", "guarda le nuvole, con la schiena sull’erba", "ha guardato le nuvole", Use.Green, 0.8f),

            One("pescare", "Pescare", "pesca, o almeno tiene in mano una canna", "ha pescato uno stivale", Use.Green | Use.Bath, 1.2f),
            One("fiori", "Comprare dei fiori", "compra dei fiori, e non sa a chi darli", "ha comprato dei fiori", Use.Green | Use.Trade, 0.5f, 1),

            One("cappelli", "Provare cappelli", "prova cappelli, uno più grande dell’altro", "ha provato tutti i cappelli", Use.Trade, 0.6f),
            One("contrattare", "Contrattare per sport", "contratta per una cosa che non vuole", "ha contrattato per una cosa che non voleva", Use.Trade, 0.6f),
            One("assaggiare", "Assaggiare i formaggi", "assaggia i formaggi, tutti", "ha assaggiato tutti i formaggi", Use.Trade | Use.Table, 0.6f, 1),
            One("erbe", "Annusare le erbe", "annusa le erbe e indovina i nomi", "ha annusato le erbe", Use.Potions | Use.Green, 0.6f),
            One("tisana", "Bere una tisana", "beve una tisana amara, che fa bene", "ha bevuto una tisana", Use.Potions | Use.Bath, 0.6f, 1)
        };

        public static TownHabit Find(string id) => All.FirstOrDefault(h => h.Id == id);
        public static readonly IReadOnlyList<TownHabit> Musts = All.Where(h => h.Must).ToList();

        /// <summary>
        /// Quelle di qualcuno. La prima volta si tirano a sorte, con dadi a parte: chi ha che abitudini non cambia il resto della storia.
        /// </summary>
        public static Habits Of(PhaseOneState s, string who, int day)
        {
            var h = s.habits.Find(x => x.who == who);
            if (h != null) return h;
            // Il codice di una stringa cambia da un avvio all'altro: questo no.
            var name = who.Aggregate(17L, (n, c) => n * 31 + c);
            var dice = new SavedDice { state = s.dice.state ^ 0x51ED270B4C5D1A3L ^ name * 7919 };
            h = new Habits { who = who };
            var free = All.Where(x => !x.Must).ToList();
            while (h.mine.Count < Each - Musts.Count)
            {
                var one = free[dice.Range(0, free.Count)];
                free.Remove(one);
                h.mine.Add(one.Id);
                h.last.Add(day);
            }
            s.habits.Add(h);
            return h;
        }

        /// <summary>Quelle solo sue, da quella che manca da più tempo.</summary>
        internal IEnumerable<TownHabit> Own => mine.Select((id, i) => (id, i)).OrderBy(x => last[x.i]).Select(x => Find(x.id));

        internal void Did(string id, int day)
        {
            var i = mine.IndexOf(id);
            if (i >= 0) last[i] = day;
        }

        /// <summary>Da quanti giorni non la fa.</summary>
        public int Since(string id, int day) => day - last[mine.IndexOf(id)];

        /// <summary>Le sue che non fa da almeno questi giorni.</summary>
        public List<TownHabit> Missed(int day, int days) => Own.Where(h => Since(h.Id, day) >= days).ToList();
    }
}
