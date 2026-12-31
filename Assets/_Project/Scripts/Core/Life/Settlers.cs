using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Heroes;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Life
{
    /// <summary>Uno che in un paese c'è di sicuro: scritto a mano, gli altri si generano attorno.</summary>
    public sealed class Known
    {
        public string Name, Job, Race, Class, Past;
        public bool Female;
        public int Age, Level, Money;
        public Trait[] Traits;
        public Desire Desire;
        /// <summary>Di chi è figlio, per nome.</summary>
        public string ChildOf;
    }

    /// <summary>Riempie una città di gente: famiglie, mestieri, classi, caratteri e legami, tutto dal seme.</summary>
    public static partial class Settlers
    {
        private const string Orc = "orchi";

        /// <summary>
        /// Gormash: chi si incontra già nel gioco (fabbro, erborista, oste, capo...) più altri fino a trenta. I nomi sono proposte.
        /// </summary>
        public static readonly IReadOnlyList<Known> Gormash = new[]
        {
            new Known { Name = "Ulmak", Past = "Ha guidato una banda di mercenari per vent’anni. Il posto di capo era la paga arretrata.", Job = "capo del paese", Race = Orc, Class = "guerriero", Age = 41, Level = 5, Money = 160, Traits = new[] { Trait.Orgoglioso, Trait.Bugiardo }, Desire = Desire.Pace },
            new Known { Name = "Brogh", Past = "Faceva il soldato e riparava le spade degli altri. Un giorno ha tenuto solo la seconda parte.", Job = "fabbro", Race = Orc, Class = "guerriero", Age = 35, Level = 3, Money = 60, Traits = new[] { Trait.Orgoglioso, Trait.Allegro }, Desire = Desire.Gloria },
            new Known { Name = "Sorgo", Past = "Curava un gruppo di avventurieri. Li ha seppelliti tutti lui, uno alla volta, di vecchiaia.", Job = "erborista", Race = Orc, Class = "chierico", Age = 46, Level = 4, Money = 45, Traits = new[] { Trait.Curioso, Trait.Cinico }, Desire = Desire.Sapere },
            new Known { Name = "Tarsk", Past = "Faceva la guida nei boschi. Ha smesso quando è nata Dagna.", Job = "mugnaio", Race = Orc, Class = "ranger", Age = 38, Level = 2, Money = 40, Traits = new[] { Trait.Leale, Trait.Pauroso }, Desire = Desire.Famiglia },
            new Known { Name = "Dagna", Past = "Non è mai uscita dalla valle. Sa aprire tutte le porte che ci sono dentro.", Job = "aiuto al mulino", Race = Orc, Class = "ladro", Female = true, Age = 16, Level = 1, Money = 4, Traits = new[] { Trait.Curioso, Trait.Coraggioso }, Desire = Desire.Partire, ChildOf = "Tarsk" },
            new Known { Name = "Ghorro", Past = "Cantava nelle locande degli altri, finché ne ha vinta una a dadi.", Job = "oste", Race = Orc, Class = "bardo", Age = 40, Level = 2, Money = 90, Traits = new[] { Trait.Avido, Trait.Curioso }, Desire = Desire.Ricchezza },
            new Known { Name = "Murna", Past = "Combatteva nell’arena di Zuggul. Adesso se la prende con le erbacce.", Job = "ortolana", Race = Orc, Class = "barbaro", Female = true, Age = 33, Level = 2, Money = 25, Traits = new[] { Trait.Iracondo, Trait.Generoso }, Desire = Desire.Amore },
            new Known { Name = "Baldrin", Past = "Apriva tombe. Vende ancora un po’ di quella roba, e non dice da dove viene.", Job = "mercante", Race = "nani", Class = "ladro", Age = 142, Level = 3, Money = 130, Traits = new[] { Trait.Avido, Trait.Allegro }, Desire = Desire.Ricchezza },
            new Known { Name = "Vorka", Past = "Ha scortato carovane per tre inverni. Qui almeno la porta sta ferma.", Job = "guardia", Race = Orc, Class = "guerriero", Female = true, Age = 24, Level = 3, Money = 20, Traits = new[] { Trait.Leale, Trait.Cinico }, Desire = Desire.Comando }
        };

        private static readonly Dictionary<string, (string men, string women)> Names = new Dictionary<string, (string, string)>
        {
            [Orc] = ("Urgo Karg Ruk Skarn Krum Ogrim Durn Zorak Harg Mazzok Grumash Rolgo Tugh Azgar Borgo Narok Ushk Vargo", "Ghinda Marza Rugga Zelka Vrunda Shara Grela Brakka Ilga Nurka Yazga Dresha Kogla Ulda Hurda Sgrina Orsha Varna"),
            ["umani"] = ("Lapo Tancredi Anselmo Ermes Cosimo Gualtiero Teodoro Arduino Nevio Bertoldo Ugo Saverio", "Mirta Nives Ginevra Elvira Violante Zelinda Aurelia Clotilde Rosmunda Livia Berta Ilaria"),
            ["nani"] = ("Durgan Thorek Balgrim Orsik Rurik Kildrak Fargrim Brottor Morgran Eberk", "Helja Dagnal Kathra Torbera Vistra Artin Gunnloda Riswynn Mardred Ilde"),
            ["elfi"] = ("Aelar Erevan Soveliss Theren Laucian Ivellios Riardon Mindartis Varis Quarion", "Naivara Shava Keyleth Lia Silaqui Bethrynna Adrie Caelynn Thia Enna"),
            ["halfling"] = ("Osborn Milo Corrin Eldon Garret Lindal Roscoe Wellby Finnan Merric", "Callie Portia Seraphina Verna Lidda Nedda Paela Kithri Jillian Cora"),
            ["gnomi"] = ("Alston Boddynock Dimble Eldin Fonkin Gimble Namfoodle Zook Warryn Jebeddo", "Bimpnottin Ellywick Loopmottin Nissa Roywyn Shamil Tana Waywocket Zanna Orla"),
            ["dragonidi"] = ("Arjhan Balasar Donaar Ghesh Heskan Kriv Medrash Nadarr Rhogar Torinn", "Akra Biri Daar Harann Jheri Kava Korinn Mishann Perra Sora"),
            ["tiefling"] = ("Akmenos Amnon Barakas Damakos Iados Kairon Leucis Melech Mordai Skamos", "Bryseis Criella Damaia Kallista Lerissa Makaria Nemeia Orianna Phelaia Rieta")
        };

        /// <summary>Maschile, femminile, quanto rende a settimana, e chi lo fa: le classi per cui ha senso (vuoto = chiunque non abbia mai viaggiato).</summary>
        private static readonly (string him, string her, int pay, string cls)[] Jobs =
        {
            ("contadino", "contadina", 2, ""), ("lavandaio", "lavandaia", 2, ""), ("fornaio", "fornaia", 4, ""), ("vasaio", "vasaia", 3, ""), ("garzone", "garzona", 1, ""),
            ("guardia", "guardia", 4, "guerriero paladino barbaro"), ("maestro d’armi", "maestra d’armi", 4, "guerriero paladino"), ("carrettiere", "carrettiera", 3, "guerriero ranger"), ("conciatore", "conciatrice", 3, "guerriero ranger barbaro"),
            ("boscaiolo", "boscaiola", 3, "barbaro ranger"), ("minatore", "minatrice", 3, "barbaro"), ("macellaio", "macellaia", 4, "barbaro"),
            ("cacciatore", "cacciatrice", 3, "ranger"), ("pastore", "pastora", 2, "ranger"),
            ("rigattiere", "rigattiera", 3, "ladro"), ("serraturaio", "serraturaia", 4, "ladro"), ("sfaccendato", "sfaccendata", 0, "ladro bardo"),
            ("scrivano", "scrivana", 3, "mago"), ("candelaio", "candelaia", 3, "mago"), ("maestro di scuola", "maestra di scuola", 2, "mago bardo"),
            ("sacerdote", "sacerdotessa", 2, "chierico paladino"), ("becchino", "becchina", 3, "chierico paladino"), ("guaritore", "guaritrice", 3, "chierico"),
            ("musicante", "musicante", 1, "bardo"), ("barbiere", "barbiera", 3, "bardo"), ("banditore", "banditrice", 2, "bardo")
        };

        /// <summary>Perché uno che ha girato il mondo adesso fa questo. {o} è la finale del genere.</summary>
        private static readonly Dictionary<string, string[]> Pasts = new Dictionary<string, string[]>
        {
            ["guerriero"] = new[] { "Ha combattuto in due guerre, una per parte.", "Era in un gruppo di sei. Si è fermat{o} qui quando sono rimasti in due.", "Ha difeso un ponte per tre giorni. Poi ha scoperto che era il ponte sbagliato." },
            ["barbaro"] = new[] { "È venut{o} giù dalle montagne per una rissa, e la rissa è finita qui.", "Ha ucciso un orso a mani nude. Racconta sempre che l’orso era triste.", "Combatteva per soldi. Ha smesso quando ha cominciato a piacer{gli}." },
            ["paladino"] = new[] { "Aveva fatto un giuramento. Non dice quale, ma lo mantiene ancora per metà.", "Ha servito un ordine che non esiste più. L’armatura è sotto il letto.", "Cercava una reliquia. Ha trovato questo paese, e per ora va bene." },
            ["ranger"] = new[] { "Ha guidato tre spedizioni. Ne sono tornate due e mezza.", "Conosce tutti i sentieri fino al mare, e ha giurato di non rifarli.", "Dava la caccia ai mostri a pagamento. I mostri pagavano meglio, dice." },
            ["ladro"] = new[] { "In una grande città c’è ancora una taglia con la sua faccia. Il disegno è brutto.", "Apriva porte per un gruppo di avventurieri. Un giorno l’hanno chius{o} dentro.", "Ha rubato abbastanza da smettere. Quasi." },
            ["mago"] = new[] { "Ha studiato in una torre. La torre non c’è più, e non ne vuole parlare.", "Ha viaggiato con un gruppo che chiedeva sempre la stessa magia.", "È qui per consultare un libro solo. Sono passati sei anni." },
            ["chierico"] = new[] { "Ha curato un gruppo di avventurieri finché ne è rimasto qualcuno da curare.", "Il suo dio {gli} ha detto di fermarsi qui. O di non fermarsi, c’era vento.", "Ha portato la parola in dodici paesi. In questo {gli} hanno offerto la cena." },
            ["bardo"] = new[] { "Ha cantato davanti a un re. Il re dormiva.", "Raccontava le imprese di un gruppo famoso. Le imprese le faceva {lui}, dice, ma nella canzone stava male.", "Doveva fermarsi una notte sola. Era una bella notte." }
        };

        /// <summary>Chi è nato qui e di strada ne ha fatta poca.</summary>
        private static readonly string[] Locals =
        {
            "Non è mai uscit{o} dalla valle. Conosce tutti, e tutti lo sanno.",
            "È partit{o} una volta all’avventura. È tornat{o} per cena.",
            "Sogna di partire da quando ha trovato una spada nel pozzo.",
            "Ha imparato da uno di passaggio, che poi è passato.",
            "La sua famiglia fa la stessa cosa da quattro generazioni. Nessuna si è divertita.",
            "Una volta ha visto un drago. Era lontano, e forse era una nuvola.",
            "Aspetta una lettera da sette anni. Il postino cambia strada, quando può."
        };

        /// <summary>I primi passi di una classe, fatti in paese.</summary>
        private static readonly Dictionary<string, string[]> Novices = new Dictionary<string, string[]>
        {
            ["guerriero"] = new[] { "Si allena nel fienile contro un sacco. Il sacco è in vantaggio.", "Ha ereditato una spada e nessuna istruzione.", "Fa la ronda anche quando non è il suo turno. Quasi sempre non è il suo turno." },
            ["barbaro"] = new[] { "Da piccol{o} ha rotto il portone del mulino. A testate.", "Solleva la pecora più grossa del paese ogni mattina. La pecora ormai si mette in posa.", "Si arrabbia due volte l’anno. Il paese se le ricorda tutte." },
            ["paladino"] = new[] { "Ha giurato di proteggere il paese. Il paese non l’aveva chiesto.", "Ha trovato un’armatura in una grotta. È di due misure più grande, e la porta lo stesso.", "Dice sempre la verità. Per questo cena quasi sempre da sol{o}." },
            ["ranger"] = new[] { "Si è pers{o} nel bosco a otto anni. È tornat{o} dopo un mese, più grass{o}.", "Parla più con il cane che con la famiglia. Il cane consiglia meglio.", "Sa dire chi è passato da un’impronta. In paese non è un complimento." },
            ["ladro"] = new[] { "Ha aperto la cassa del capo a dodici anni. Ha rimesso tutto a posto, in ordine migliore.", "Cammina senza far rumore. La gente ormai tossisce prima di dire qualcosa.", "Bara ai dadi e perde lo stesso." },
            ["mago"] = new[] { "Ha un libro solo, e mancano le pagine in cui si spegne il fuoco.", "Ha fatto volare una gallina. Tecnicamente volava già.", "Ha letto tutti i libri del paese. Erano tre." },
            ["chierico"] = new[] { "Il suo dio {gli} ha risposto una volta sola. Aveva sbagliato persona.", "Ha guarito un vitello con una preghiera. Da allora c’è la fila di vitelli.", "Tiene pulito il tempio. È l’unic{o} che ci entra." },
            ["bardo"] = new[] { "Sa sei canzoni. Il paese ne sopporta due.", "Ha scritto una ballata sul paese. Dura quattro strofe, tre sono sulla nebbia.", "Suona ai matrimoni e ai funerali. È lo stesso repertorio, cambia la velocità." }
        };

        /// <summary>Chi è arrivato da fuori, senza essere nessuno.</summary>
        private static readonly string[] Newcomers =
        {
            "È arrivat{o} con un carro e una versione dei fatti.",
            "Dice che viene da lontano. Quando chiedono quanto, indica una direzione.",
            "Ha lasciato una città dove adesso è meglio non tornare per un po’.",
            "Cercava un altro paese, con un nome simile. Ormai ha disfatto le valigie.",
            "Il suo villaggio non c’è più. Ne parla al presente.",
            "Ha venduto tutto per ricominciare. Il tutto erano due capre.",
            "Ha seguito qualcuno fin qui. Quel qualcuno ha proseguito.",
            "Ha scelto il paese puntando il dito su una mappa. La mappa era vecchia."
        };

        /// <summary>Chi è ancora per strada e si ferma qualche giorno.</summary>
        private static readonly string[] OnTheRoad =
        {
            "Doveva essere una missione sola. Era quattro anni fa.",
            "Divide sempre il bottino in parti uguali. Poi rifà i conti da sol{o}.",
            "Manda metà della sua paga a casa. A casa non sanno che lavoro fa.",
            "Ha un piano per quando smetterà. Il piano è di smettere."
        };

        private static readonly Dictionary<string, string[]> Roads = new Dictionary<string, string[]>
        {
            ["guerriero"] = new[] { "Sta davanti. Nessuno {gli} ha mai chiesto se {gli} va.", "Ha una cicatrice per ogni piano intelligente dei suoi compagni." },
            ["barbaro"] = new[] { "Entra dalle porte senza aprirle.", "Ha promesso al gruppo di contare fino a dieci. È arrivat{o} a quattro." },
            ["paladino"] = new[] { "Ha convinto un bandito a costituirsi. Ci sono voluti tre giorni, e il bandito ha pianto.", "Il suo giuramento vieta di mentire. Il gruppo non {gli} dice più niente." },
            ["ranger"] = new[] { "Non si è mai pers{o}. Una volta il posto non era dove doveva essere.", "Dorme fuori anche quando c’è la locanda." },
            ["ladro"] = new[] { "Controlla se ci sono trappole. Le trova quasi sempre con il piede di un altro.", "Tiene la cassa del gruppo. Il gruppo sta cominciando a pensarci." },
            ["mago"] = new[] { "Sa undici lingue, otto delle quali morte. Come chi le parlava, dice.", "Il gruppo {gli} chiede sempre la stessa magia. È una palla di fuoco." },
            ["chierico"] = new[] { "Ha rimesso in piedi ogni compagno almeno due volte. Tiene il conto.", "Prega prima di ogni scontro. A volte finisce dopo lo scontro." },
            ["bardo"] = new[] { "Scrive la ballata del gruppo. I compagni hanno chiesto di vederla, e non {gli} conviene.", "Ha sedotto un drago. Dice. Il gruppo non commenta." }
        };

        /// <summary>Lo stesso mestiere, detto per un altro.</summary>
        public static string JobFor(string job, Person p) => Array.Find(Jobs, j => j.him == job || j.her == job) is { him: { } } j ? p.E(j.him, j.her) : job == "ortolana" ? p.E("ortolano", "ortolana") : job == "mugnaio" ? p.E("mugnaio", "mugnaia") : job.StartsWith("avventurier") ? p.job : job;

        /// <summary>Un mestiere e un passato che stanno insieme alla sua classe e al suo livello.</summary>
        public static void Settle(Town t, Person p, Fate f)
        {
            var home = p.level < 3 && f.Chance(0.4);
            var j = f.Pick(Jobs.Where(x => home ? x.cls.Length == 0 : x.cls.Contains(p.cls)).ToList());
            p.job = p.E(j.him, j.her);
            if (p.past.Length > 0) return;
            // Chi passa soltanto, chi ha girato il mondo e si è fermato, chi viene da fuori, chi è nato qui: quattro passati diversi.
            var from = p.guest ? OnTheRoad.Concat(Roads[p.cls]) : p.Veteran ? Pasts[p.cls] : p.since > 0 && p.bonds.All(b => b.kin != Kin.Parent) ? Newcomers : Locals.Concat(Novices[p.cls]);
            var fresh = from.Where(x => t.people.All(q => q == p || q.past != In(x, q))).ToList();
            p.past = In(f.Pick(fresh.Count > 0 ? fresh : from.ToList()), p);
        }

        private static string In(string past, Person p) => past.Replace("{o}", p.O).Replace("{gli}", p.E("gli", "le")).Replace("{lui}", p.Lui);

        public static readonly IReadOnlyList<string> Classes = new[] { "guerriero", "barbaro", "paladino", "ranger", "ladro", "mago", "chierico", "bardo" };

        public static int Pay(Person p) => p.job.Length == 0 ? 0 : Array.Find(Jobs, j => j.him == p.job || j.her == p.job) is { him: { } } j ? j.pay : p.job.StartsWith("aiuto") ? 1 : 5;

        /// <summary>Una città nuova.</summary>
        public static Town Found(string name, string race, int size, int seed, IReadOnlyList<Known> known = null)
        {
            var t = new Town { name = name, race = race, seed = seed, size = size, threat = new Threat() };
            var f = new Fate(seed, 0, -1, 1);
            foreach (var k in known ?? new Known[0])
            {
                var p = Blank(t, f, k.Race, k.Female, k.Age);
                (p.name, p.job, p.cls, p.level, p.money, p.traits, p.desire, p.past) = (k.Name, k.Job, k.Class, k.Level, k.Money, k.Traits.ToList(), k.Desire, k.Past);
                t.people.Add(p);
                if (k.ChildOf != null) Family(t, p, t.people.First(x => x.name == k.ChildOf), Kin.Parent);
            }
            while (t.people.Count < size) House(t, f, size);
            if (t.chief < 0) t.chief = (t.people.FirstOrDefault(p => p.job == "capo del paese") ?? t.people.Where(p => p.Adult).OrderByDescending(p => p.level).First()).id;
            t.Chief.job = "capo del paese";
            // Chi vive nello stesso posto da anni ha già le sue simpatie.
            foreach (var a in t.people)
                for (var i = 0; i < 5; i++)
                {
                    var b = f.Pick(t.people);
                    if (a != b && a.With(b.id) == null) t.Warm(a, b, f.Range(-5, 7) + Fit(a, b));
                }
            return t;
        }

        /// <summary>Una casa: qualcuno, forse con chi sta, forse dei figli o un fratello.</summary>
        private static void House(Town t, Fate f, int size)
        {
            var race = f.Chance(0.78) ? t.race : f.Pick(Races.All);
            var a = Make(t, f, race, f.Chance(0.5), Grown(f, race));
            var room = size - t.people.Count;
            if (room > 0 && f.Chance(0.5))
            {
                var b = Make(t, f, race, a.female ? !a.likesWomen : a.likesMen ? false : true, a.age + f.Range(-3, 4));
                if (b.female) b.likesWomen |= a.female; else b.likesMen |= !a.female;
                if (a.female) b.likesWomen = true; else b.likesMen = true;
                Family(t, a, b, Kin.Spouse);
                room--;
                for (var kids = f.Range(0, 3); kids > 0 && room > 0 && a.female != b.female; kids--, room--)
                {
                    var age = Math.Max(1, Math.Min(a.age, b.age) - Races.Adult(race) - f.Range(0, 6));
                    var c = Make(t, f, race, f.Chance(0.5), Math.Max(1, age - f.Range(0, Races.Adult(race) / 2)));
                    foreach (var parent in new[] { a, b }) Family(t, c, parent, Kin.Parent);
                    foreach (var sibling in t.people.Where(x => x != c && x.KinOf(a) == Kin.Parent).ToList()) Family(t, c, sibling, Kin.Sibling);
                }
            }
            else if (room > 0 && f.Chance(0.35)) Family(t, a, Make(t, f, race, f.Chance(0.5), a.age + f.Range(-4, 5)), Kin.Sibling);
        }

        private static int Grown(Fate f, string race) => Races.Adult(race) + (int)((Races.Span(race) * 0.85 - Races.Adult(race)) * Math.Pow(f.NextDouble(), 1.3));

        private static void Family(Town t, Person a, Person b, Kin kin)
        {
            t.Tie(a, b, kin);
            t.Warm(a, b, 6 - a.Feels(b));
        }

        private static Person Blank(Town t, Fate f, string race, bool female, int age)
        {
            var p = new Person { id = t.people.Count, race = race, female = female, age = Math.Max(0, age), birthday = f.Range(1, 366), since = t.day, line = t.day };
            var taste = f.D(20);
            p.likesMen = female ? taste > 2 : taste <= 3;
            p.likesWomen = female ? taste <= 3 : taste > 2;
            return p;
        }

        /// <summary>Uno generato, già in paese. I bambini non hanno ancora classe né mestiere.</summary>
        public static Person Make(Town t, Fate f, string race, bool female, int age)
        {
            var p = Blank(t, f, race, female, age);
            var free = (female ? Names[race].women : Names[race].men).Split(' ').Where(n => t.people.All(x => x.name != n)).ToList();
            p.name = free.Count > 0 ? f.Pick(free) : Fresh(t, f, race, female);
            var all = (Trait[])Enum.GetValues(typeof(Trait));
            while (p.traits.Count < 2)
            {
                var trait = f.Pick(all);
                if (!p.Is(trait) && !p.traits.Any(x => Clash(x, trait))) p.traits.Add(trait);
            }
            p.desire = (Desire)f.Range(0, 8);
            if (p.Adult) GrowUp(t, p, f);
            t.people.Add(p);
            return p;
        }

        private static string Fresh(Town t, Fate f, string race, bool female)
        {
            for (var i = 0; ; i++)
            {
                var name = f.Pick((female ? Names[race].women : Names[race].men).Split(' ')) + " " + f.Pick(HeroFactory.Epithets) + (i > 200 ? " " + (i - 199) : "");
                if (t.people.All(x => x.name != name)) return name;
            }
        }

        /// <summary>Diventa adulto: prende una classe e un mestiere.</summary>
        public static void GrowUp(Town t, Person p, Fate f)
        {
            p.cls = f.Pick(Classes);
            // Chi è di livello alto ha girato il mondo e poi si è fermato: qualcuno c'è in ogni paese.
            p.level = p.age < Races.Adult(p.race) + 3 ? 1 : f.Pick(new[] { 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 4, 4, 5, 7 });
            Settle(t, p, f);
            p.money = f.Range(3, 30) + 4 * Pay(p) * Math.Min(5, p.level);
        }

        private static bool Clash(Trait a, Trait b)
        {
            bool Pair(Trait x, Trait y) => a == x && b == y || a == y && b == x;
            return Pair(Trait.Avido, Trait.Generoso) || Pair(Trait.Iracondo, Trait.Mite) || Pair(Trait.Devoto, Trait.Cinico) || Pair(Trait.Leale, Trait.Bugiardo) || Pair(Trait.Coraggioso, Trait.Pauroso) || Pair(Trait.Vendicativo, Trait.Mite);
        }

        /// <summary>Quanto si trovano bene, a pelle: da circa -3 a +3.</summary>
        public static int Fit(Person a, Person b)
        {
            var fit = a.traits.Count(b.Is);
            foreach (var (x, y) in new[] { (a, b), (b, a) })
            {
                if (x.Is(Trait.Allegro) || x.Is(Trait.Generoso)) fit++;
                if (x.Is(Trait.Iracondo) && !y.Is(Trait.Mite)) fit--;
                if (x.Is(Trait.Bugiardo) && y.Is(Trait.Leale) || x.Is(Trait.Devoto) && y.Is(Trait.Cinico) || x.Is(Trait.Avido) && y.Is(Trait.Generoso)) fit -= 2;
                if (x.Is(Trait.Orgoglioso) && y.Is(Trait.Orgoglioso)) fit--;
            }
            return Dice.Clamp(fit, -3, 3);
        }

        /// <summary>Possono innamorarsi: adulti, non parenti, e si piacciono.</summary>
        public static bool Suits(Person a, Person b) =>
            a != b && a.Adult && b.Adult && a.KinOf(b) == Kin.None && (b.female ? a.likesWomen : a.likesMen) && (a.female ? b.likesWomen : b.likesMen)
            && Math.Abs((double)a.age / Races.Span(a.race) - (double)b.age / Races.Span(b.race)) < 0.28;
    }
}
