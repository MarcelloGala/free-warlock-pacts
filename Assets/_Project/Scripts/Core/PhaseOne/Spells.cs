using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>Un trucchetto (gratis) o una magia (costa una carica) della Tessitrice: come si chiama e cosa fa, per le scritte.</summary>
    public sealed class Spell
    {
        public Act Act;
        public string Name;
        /// <summary>Gratis, si usa quanto si vuole.</summary>
        public bool Cantrip;
        public bool Bonus;
        /// <summary>Scatta da sola quando serve.</summary>
        public bool Reaction;
        /// <summary>Due parole per il bottone dello scontro, e la spiegazione per quando si sceglie.</summary>
        public string Info, Text;

        public string Cost => (Reaction ? "Reazione" : Bonus ? "Azione bonus" : "Azione") + (Cantrip ? ", gratis" : ", 1 carica");
    }

    /// <summary>Quando Fosco lancia una magia se nessuno lo guida.</summary>
    public enum Habit { Always, StrongOnly, Never }

    /// <summary>La strada che Fosco prende al livello 3: un passivo, una prima magia sicura e altre tra cui scegliere.</summary>
    public sealed class Branch
    {
        public string Id, Name, Motto, Passive;
        public Spell First;
        public Spell[] Others;
        /// <summary>Quelle che si aprono dal livello 5.</summary>
        public Spell[] Strongest;
        public IEnumerable<Spell> Spells => Others.Prepend(First).Concat(Strongest);
    }

    /// <summary>
    /// I poteri che Fosco può imparare fino al livello 5, dalla lista approvata ("Ricompense per livello"). La Deflagrazione ce l'ha sempre
    /// e non sta qui; la Ragnatela arriva al livello 2 per tutti, il resto si sceglie di notte, nel sogno.
    /// </summary>
    public static class Spells
    {
        public static readonly Spell Web = new Spell
        {
            Act = Act.Ragnatela, Name = "Ragnatela", Info = "blocca chi c’è dentro",
            Text = "Copre un pezzo di terreno e blocca chi c’è dentro, amici compresi: ognuno una volta sola per scontro. Resta a terra. Fosco ci cammina."
        };

        public static readonly Spell[] Cantrips =
        {
            new Spell { Act = Act.FiloCheTira, Name = "Filo che tira", Cantrip = true, Info = "1d6 e trascina qui", Text = "1d6 da lontano, e trascina il nemico di 3 metri verso Fosco. Se in mezzo c’è una fossa, peggio per lui." },
            new Spell { Act = Act.MorsoAffamato, Name = "Morso affamato", Cantrip = true, Info = "1d8, 1d12 se è ferito", Text = "1d8 da vicino, che diventa 1d12 se il nemico è già ferito." },
            new Spell { Act = Act.Ronzio, Name = "Ronzio in testa", Cantrip = true, Info = "1d6 e lo confonde", Text = "1d6 da lontano, se non resiste. E resisterà peggio alla prossima magia." },
            new Spell { Act = Act.Seta, Name = "Seta addosso", Cantrip = true, Bonus = true, Info = "ti colpiscono meno", Text = "Fino al prossimo turno chi attacca Fosco tira con -1d4." },
            new Spell { Act = Act.Voce, Name = "Voce alle spalle", Cantrip = true, Bonus = true, Info = "gli toglie la reazione", Text = "Un nemico si volta a guardare, se non resiste. Fosco può allontanarsi da lui senza prendere un colpo." }
        };

        public static readonly Spell[] Common =
        {
            new Spell { Act = Act.Marchio, Name = "Marchio della preda", Bonus = true, Info = "+1d6 a ogni tuo colpo", Text = "Il nemico marchiato subisce 1d6 in più da ogni colpo di Fosco. Se muore, il marchio passa a un altro." },
            new Spell { Act = Act.Bozzolo, Name = "Bozzolo di spine", Bonus = true, Info = "+5 vita, e punge", Text = "5 punti vita in più. Finché durano, chi colpisce Fosco da vicino subisce 5 danni." },
            new Spell { Act = Act.OttoZampe, Name = "Otto zampe", Info = "2d6 a chi hai addosso", Text = "2d6 a tutti i nemici addosso (la metà se resistono), e perdono la reazione. Poi si può scappare." },
            new Spell { Act = Act.TreNodi, Name = "Tre nodi", Info = "ne indebolisce 3", Text = "I 3 nemici più vicini, se non resistono, tirano con -1d4 per colpire e per resistere. Dura 3 turni." },
            new Spell { Act = Act.FiloVivo, Name = "Filo vivo", Info = "2d8, poi 1d8 a turno", Text = "2d8 da lontano, e un filo resta legato al nemico: dal turno dopo, 1d8 sicuro con l’azione bonus. Si spezza oltre i 9 metri." }
        };

        /// <summary>Quelle comuni che si aprono dal livello 3.</summary>
        public static readonly Spell[] Deeper =
        {
            new Spell { Act = Act.PassoSogno, Name = "Passo nel sogno", Bonus = true, Info = "ricompare a 9 metri", Text = "Sparisce e ricompare fino a 9 metri più in là. Nessuno fa in tempo a colpirlo." },
            new Spell { Act = Act.ZampeRagno, Name = "Zampe di ragno", Bonus = true, Info = "3 turni appeso in alto", Text = "Per 3 turni sta appeso in alto: tira dall’alto, e da sotto lo prendono a fatica." },
            new Spell { Act = Act.TelaOmbra, Name = "Tela d’ombra", Info = "buio per 3 turni", Text = "Un’area buia per 3 turni. Chi è fuori non può mirare a chi è dentro, e chi entra colpisce peggio. Fosco e i compagni, da lì, colpiscono a sorpresa." }
        };

        /// <summary>Quella comune che si apre dal livello 5.</summary>
        public static readonly Spell[] Fifth =
        {
            new Spell { Act = Act.TagliaFilo, Name = "Taglia il filo", Reaction = true, Info = "spezza una magia", Text = "Quando un nemico lancia una magia entro 15 metri, Fosco la spezza prima che arrivi. Scatta da solo, una volta per turno." }
        };

        public const string Puppeteer = "burattinaio", Widow = "vedova", Nightmare = "incubo";

        public static readonly Branch[] Branches =
        {
            new Branch
            {
                Id = Puppeteer, Name = "Burattinaio", Motto = "Sposta i nemici e li fa colpire tra loro.",
                Passive = "Se una sua magia manda un nemico contro un muro o contro un altro, chi sbatte subisce 1d6.",
                First = new Spell { Act = Act.Strattone, Name = "Strattone", Info = "sposta di 6 metri", Text = "Sposta un nemico fino a 6 metri, dove vuoi tu, se non resiste. Se lo mandi in una fossa ha un’altra occasione per aggrapparsi." },
                Others = new[]
                {
                    new Spell { Act = Act.ColpisciLui, Name = "Colpisci lui", Info = "attacca un amico", Text = "Se non resiste, per 2 turni il nemico attacca chi ha più vicino. Anche un amico." },
                    new Spell { Act = Act.CambioPosto, Name = "Cambio di posto", Bonus = true, Info = "vi scambiate", Text = "Fosco si scambia di posto con un compagno, o con un nemico che non resiste, entro 9 metri." },
                    new Spell { Act = Act.NodoDoppio, Name = "Nodo doppio", Info = "ne lega due", Text = "Lega due nemici per 3 turni: metà dei danni fatti a uno arriva anche all’altro." },
                    new Spell { Act = Act.InPosa, Name = "In posa", Info = "ferma una persona", Text = "Una persona resta immobile per un turno, se non resiste, e i colpi da vicino sono critici. Le bestie non sanno posare." }
                },
                Strongest = new[]
                {
                    new Spell { Act = Act.Teatrino, Name = "Teatrino", Info = "ne sposta 3", Text = "Tocca un punto: i 3 nemici più vicini a lì ci vengono trascinati per 3 metri, se non resistono. Se si scontrano, si fanno male." },
                    new Spell { Act = Act.BurattinoVuoto, Name = "Burattino vuoto", Info = "rialza un nemico caduto", Text = "Un nemico caduto si rialza appeso ai fili, con metà della vita, e combatte per voi per 3 turni." }
                }
            },
            new Branch
            {
                Id = Widow, Name = "Vedova", Motto = "Veleno, e più danni a chi non può scappare.",
                Passive = "Una volta per turno fa 1d6 in più a un nemico bloccato o avvelenato.",
                First = new Spell { Act = Act.MorsoVedova, Name = "Morso della vedova", Info = "2d8 e avvelena", Text = "2d8 da vicino, e avvelena: 1d6 all’inizio di ogni suo turno, per 3 turni." },
                Others = new[]
                {
                    new Spell { Act = Act.VelenoRitorno, Name = "Veleno di ritorno", Reaction = true, Info = "a chi lo ferisce", Text = "Chi gli dà un colpo forte da vicino subisce 2d10, la metà se resiste. Scatta da solo, una volta per turno." },
                    new Spell { Act = Act.LameSeta, Name = "Lame di seta", Info = "4d4 a chi ci resta", Text = "Per 3 turni, 4d4 a chi inizia il turno in uno spazio stretto. Compagni compresi." },
                    new Spell { Act = Act.UltimaGoccia, Name = "Ultima goccia", Bonus = true, Info = "tutto il veleno ora", Text = "Il veleno rimasto su un nemico fa tutti i danni insieme, e avvelena chi gli sta vicino." },
                    new Spell { Act = Act.Nidiata, Name = "Nidiata", Info = "chiama un ragno", Text = "Qualcosa con molte zampe combatte al suo fianco fino alla fine: 12 punti vita, e il morso avvelena." },
                    new Spell { Act = Act.SanguePesante, Name = "Sangue pesante", Info = "fa metà dei danni", Text = "Per 3 turni un nemico fa metà dei danni, se non resiste. Se è avvelenato non può resistere." }
                },
                Strongest = new[]
                {
                    new Spell { Act = Act.BacioAmaro, Name = "Bacio amaro", Info = "3d6, e si cura", Text = "3d6 da vicino, e Fosco si cura della metà. Se il nemico è avvelenato si cura di tutto." }
                }
            },
            new Branch
            {
                Id = Nightmare, Name = "Incubo", Motto = "Sonno e paura.",
                Passive = "Chi si sveglia da un suo sonno resta spaventato per un turno: non gli si avvicina e colpisce peggio.",
                First = new Spell { Act = Act.NinnaNanna, Name = "Ninna nanna", Info = "ne addormenta uno", Text = "Addormenta un nemico, meglio se è ancora intero. Dura 3 turni, o finché qualcuno lo ferisce: da vicino il primo colpo è critico." },
                Others = new[]
                {
                    new Spell { Act = Act.GuardaDietro, Name = "Guarda dietro di te", Bonus = true, Info = "lo spaventa", Text = "Se non resiste, per 2 turni un nemico non si avvicina a Fosco e colpisce peggio." },
                    new Spell { Act = Act.Doppi, Name = "Doppi nel buio", Bonus = true, Info = "tre copie", Text = "Tre copie di Fosco: ogni colpo può finire su una copia, e la rompe." },
                    new Spell { Act = Act.CosaStriscia, Name = "La cosa che striscia", Info = "vede un mostro", Text = "Fino a 3 turni il nemico vede un mostro: subisce 2d6 a turno e combatte contro quello. A ogni turno prova a capire che non c’è." },
                    new Spell { Act = Act.FacciaAmica, Name = "Faccia amica", Info = "una persona smette", Text = "Una persona non vi attacca finché nessuno la ferisce. Se è ancora in forze resiste meglio. In automatico la usa solo se lo permetti." },
                    new Spell { Act = Act.NessunoRicorda, Name = "Nessuno si ricorda di te", Bonus = true, Info = "lo dimenticano", Text = "I nemici non attaccano Fosco finché non colpisce o lancia una magia. Quel colpo è più preciso." }
                },
                Strongest = new[]
                {
                    new Spell { Act = Act.StessoIncubo, Name = "Lo stesso incubo", Info = "scappano tutti", Text = "Tutti i nemici entro 9 metri, se non resistono, scappano per un turno e poi restano spaventati." }
                }
            }
        };

        public static IEnumerable<Spell> All => Cantrips.Concat(Common).Concat(Deeper).Concat(Fifth).Concat(Branches.SelectMany(b => b.Spells)).Prepend(Web);
        public static Branch BranchOf(string id) => Array.Find(Branches, b => b.Id == id);
        public static Spell Find(Act act) => All.FirstOrDefault(s => s.Act == act);
        public static Spell Find(string id) => All.FirstOrDefault(s => s.Act.ToString() == id);

        /// <summary>Cariche per scontro a un dato livello.</summary>
        public static int Charges(int level) => level < 2 ? 0 : level < 3 ? 2 : level < 5 ? 3 : 4;

        /// <summary>Insegna a Fosco i poteri del livello 2 al posto di quelli che aveva.</summary>
        public static void Learn(PhaseOneState s, Act cantrip, Act spell)
        {
            if (!Cantrips.Any(c => c.Act == cantrip) || !Common.Any(c => c.Act == spell)) throw new ArgumentException($"{cantrip} e {spell} non si possono imparare insieme");
            s.spells.Clear();
            s.spells.AddRange(new[] { Web.Act, cantrip, spell }.Select(a => a.ToString()));
        }

        /// <summary>Al livello 3 ha due magie a scelta, oltre alla Ragnatela e alla prima del ramo: una può essere quella di prima, o un'altra al suo posto.</summary>
        public const int Chosen = 2;

        /// <summary>Le magie tra cui scegliere al livello 3, prese quelle di un ramo.</summary>
        public static IEnumerable<Spell> Choices(Branch branch) => Common.Concat(Deeper).Concat(branch.Others);

        /// <summary>Il trucchetto che conosce già.</summary>
        public static Spell CantripOf(PhaseOneState s) => Array.Find(Cantrips, c => s.spells.Contains(c.Act.ToString()));

        /// <summary>Mette Fosco su un ramo: tiene Ragnatela e trucchetto, riceve la prima magia e le due scelte.</summary>
        public static void Specialize(PhaseOneState s, string branch, params Act[] chosen)
        {
            var b = BranchOf(branch) ?? throw new ArgumentException("Ramo sconosciuto: " + branch);
            if (chosen.Distinct().Count() != Chosen || chosen.Any(a => Choices(b).All(c => c.Act != a))) throw new ArgumentException($"{string.Join(" e ", chosen)} non si possono imparare insieme");
            // Le partite già sulla mappa del mondo possono arrivare qui senza trucchetti.
            var cantrip = CantripOf(s) ?? Cantrips[0];
            s.branch = b.Id;
            s.spells.Clear();
            s.spells.AddRange(new[] { Web.Act, cantrip.Act, b.First.Act }.Concat(chosen).Select(a => a.ToString()));
            // Può cambiare come va a finire: in automatico solo se il giocatore lo dice.
            if (chosen.Contains(Act.FacciaAmica) && !s.strongOnly.Contains(Act.FacciaAmica.ToString())) SetHabit(s, Act.FacciaAmica, Habit.Never);
        }

        /// <summary>Al livello 4 le magie a scelta sono tre, e i trucchetti due.</summary>
        public const int ChosenLater = 3;

        /// <summary>I trucchetti che conosce già.</summary>
        public static List<Spell> CantripsOf(PhaseOneState s) => Cantrips.Where(c => s.spells.Contains(c.Act.ToString())).ToList();

        /// <summary>Il livello 4: un dono, un secondo trucchetto accanto a quello di prima, tre magie a scelta.</summary>
        public static void Grow(PhaseOneState s, string gift, Act cantrip, params Act[] chosen)
        {
            var b = BranchOf(s.branch) ?? throw new InvalidOperationException("Fosco non ha ancora un ramo");
            var first = CantripOf(s) ?? Cantrips[0];
            if (Gifts.Find(gift) == null || first.Act == cantrip || Cantrips.All(c => c.Act != cantrip) || chosen.Distinct().Count() != ChosenLater || chosen.Any(a => Choices(b).All(c => c.Act != a)))
                throw new ArgumentException($"{gift}, {cantrip}, {string.Join(", ", chosen)} non si possono imparare insieme");
            var knewFriend = s.spells.Contains(Act.FacciaAmica.ToString());
            s.gift = gift;
            s.spells.Clear();
            s.spells.AddRange(new[] { Web.Act, first.Act, cantrip, b.First.Act }.Concat(chosen).Select(a => a.ToString()));
            if (!knewFriend && chosen.Contains(Act.FacciaAmica) && !s.strongOnly.Contains(Act.FacciaAmica.ToString())) SetHabit(s, Act.FacciaAmica, Habit.Never);
        }

        /// <summary>Al livello 5 le magie a scelta sono quattro.</summary>
        public const int ChosenLast = 4;
        /// <summary>Quanti poteri ha in tutto al livello 5: Ragnatela, due trucchetti, la prima del ramo e le quattro scelte.</summary>
        public const int Known5 = 4 + ChosenLast;

        /// <summary>Le magie tra cui scegliere al livello 5: prima le nuove.</summary>
        public static IEnumerable<Spell> LastChoices(Branch branch) => branch.Strongest.Concat(Fifth).Concat(Choices(branch));

        /// <summary>Il livello 5: tiene tutto quello che non si sceglie, e quattro magie a scelta.</summary>
        public static void Crown(PhaseOneState s, params Act[] chosen)
        {
            var b = BranchOf(s.branch) ?? throw new InvalidOperationException("Fosco non ha ancora un ramo");
            if (chosen.Distinct().Count() != ChosenLast || chosen.Any(a => LastChoices(b).All(c => c.Act != a))) throw new ArgumentException($"{string.Join(", ", chosen)} non si possono imparare insieme");
            var knewFriend = s.spells.Contains(Act.FacciaAmica.ToString());
            var cantrips = CantripsOf(s).Select(c => c.Act).ToList();
            s.spells.Clear();
            s.spells.AddRange(cantrips.Prepend(Web.Act).Append(b.First.Act).Concat(chosen).Select(a => a.ToString()));
            if (!knewFriend && chosen.Contains(Act.FacciaAmica) && !s.strongOnly.Contains(Act.FacciaAmica.ToString())) SetHabit(s, Act.FacciaAmica, Habit.Never);
        }

        /// <summary>Quando la usa in automatico. I trucchetti sono gratis: quelli li usa sempre.</summary>
        public static Habit HabitOf(PhaseOneState s, Act act) => s.never.Contains(act.ToString()) ? Habit.Never : s.strongOnly.Contains(act.ToString()) ? Habit.StrongOnly : Habit.Always;

        public static void SetHabit(PhaseOneState s, Act act, Habit habit)
        {
            var id = act.ToString();
            s.never.Remove(id);
            s.strongOnly.Remove(id);
            if (habit == Habit.Never) s.never.Add(id);
            else if (habit == Habit.StrongOnly) s.strongOnly.Add(id);
            // Vale subito, anche a scontro cominciato.
            foreach (var f in s.fight.fighters.Where(f => f.pacted)) f.TakeHabits(s);
        }
    }
}
