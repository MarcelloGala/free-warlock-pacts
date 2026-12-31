using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Chi combatte. Solo campi semplici e pubblici: così lo scontro si salva com'è, anche a metà turno.
    /// </summary>
    [Serializable]
    public sealed class Fighter
    {
        public string id;
        public string kind;
        public string name;
        /// <summary>Sta dalla parte del giocatore.</summary>
        public bool mine;
        /// <summary>Ha un patto: si può giocare a mano.</summary>
        public bool pacted;
        /// <summary>Un altro warlock, venuto ad aiutare: se cade lui lo scontro va avanti, e se la sbriga da solo.</summary>
        public bool guest;
        public int hp, maxHp, armor, initiative;
        public int toHit, damageDie, damageBonus;
        /// <summary>Con che cosa colpisce, già con l'articolo ("con la lama").</summary>
        public string weapon;
        /// <summary>Quanto è difficile spostarlo.</summary>
        public int weight;
        public float speed;
        public float x, d;
        /// <summary>Stato "Bloccato": perde il prossimo turno per liberarsi.</summary>
        public bool stuck;
        /// <summary>Ci è già cascato una volta: da lì in poi gira attorno a tutte le ragnatele.</summary>
        public bool wary;
        /// <summary>Una ragnatela di Fosco l'ha già preso in questo scontro: le sue tele non lo bloccano più.</summary>
        public bool snared;
        public bool reaction;
        public int potions;
        /// <summary>È finito in fondo a una fossa: da lì non lo rialza nessuno.</summary>
        public bool lost;

        /// <summary>Quanto è bravo a resistere alle magie.</summary>
        public int will;
        /// <summary>I poteri che conosce oltre alla Deflagrazione, per nome (<see cref="Act"/>), e quante magie può ancora lanciare.</summary>
        public List<string> spells = new List<string>();
        public int charges;
        /// <summary>Subisce 1d6 in più da ogni colpo di chi ha un patto.</summary>
        public bool marked;
        /// <summary>Resiste peggio alla prossima magia.</summary>
        public bool dazed;
        /// <summary>Per quanti dei suoi turni tira con -1d4.</summary>
        public int knots;
        /// <summary>Fino al suo prossimo turno chi lo attacca tira con -1d4.</summary>
        public bool silk;
        /// <summary>Punti vita del bozzolo di spine: si consumano prima dei suoi.</summary>
        public int shell;
        /// <summary>A chi è legato il suo Filo vivo (vuoto = nessuno), e se l'ha legato in questo turno.</summary>
        public string tied = "";
        public bool tiedNow;

        /// <summary>Una bestia: certe magie funzionano solo sulle persone.</summary>
        public bool beast;
        /// <summary>Il ramo di chi ha un patto (<see cref="Branch.Id"/>), e se il passivo della Vedova è già scattato in questo turno.</summary>
        public string branch = "";
        public bool fed;
        /// <summary>Le magie che in automatico non usa mai, e quelle che tiene per i nemici forti.</summary>
        public List<string> never = new List<string>(), strongOnly = new List<string>();

        // Gli stati dei rami. Dove c'è un numero, sono i turni che restano.
        /// <summary>Subisce 1d6 all'inizio del turno.</summary>
        public int poison;
        /// <summary>Non agisce finché non passa o finché non lo feriscono.</summary>
        public int asleep;
        /// <summary>Non si avvicina a chi ha un patto, e colpisce peggio.</summary>
        public int scared;
        /// <summary>Fa metà dei danni.</summary>
        public int weak;
        /// <summary>Vede un mostro: lo ferisce, e combatte contro quello.</summary>
        public int haunted;
        /// <summary>Immobile fino alla fine del prossimo turno.</summary>
        public bool posed;
        /// <summary>Attacca chi ha più vicino, anche un amico.</summary>
        public int turned;
        /// <summary>Non attacca finché nessuno lo ferisce.</summary>
        public bool charmed;
        /// <summary>Le copie di se stesso rimaste.</summary>
        public int copies;
        /// <summary>I nemici si sono dimenticati di lui, finché non colpisce o lancia una magia.</summary>
        public bool hidden;
        /// <summary>Sta appeso in alto.</summary>
        public int climbing;
        /// <summary>Chi morde resta avvelenato.</summary>
        public bool venom;

        /// <summary>Non reagisce a niente, anche se è lì accanto.</summary>
        public bool Absent => asleep > 0 || haunted > 0 || posed || charmed || still > 0;

        // Le classi dei compagni (vedi Classes). Vuoto = nessuna, come i mostri e chi ha un patto.
        public string cls = "", temper = "", style = "";
        public int level;
        /// <summary>La caratteristica con cui lancia le magie.</summary>
        public int knack;
        /// <summary>Tiene l'arma con due mani.</summary>
        public bool heavy;
        /// <summary>Quello che gli resta della giornata.</summary>
        public List<Usage> uses = new List<Usage>();
        /// <summary>Quello che ha già fatto in questo scontro (e che dura fino alla fine), e quello che vale fino al suo prossimo turno.</summary>
        public List<string> once = new List<string>(), now = new List<string>();
        /// <summary>Punti vita temporanei.</summary>
        public int temp;
        // Turni che restano, contati alla fine dei suoi.
        /// <summary>Benedizione; Scudo della fede; Eroismo; Luminescenza; Santuario; Guardiani spirituali; Arma spirituale; senza arma in mano.</summary>
        public int blessed, faith, hero, glow, haven, wards, spirit, unarmed;
        /// <summary>Fermo, per quanti turni, per colpa di quale magia, e quanto è difficile liberarsi.</summary>
        public int still, stillHard;
        public string stillBy = "";
        /// <summary>Il prossimo colpo contro di lui ha vantaggio; i rovi lo tengono e lo feriscono.</summary>
        public bool lit, briars;
        /// <summary>Chi ha marchiato il ranger.</summary>
        public string prey = "";
        /// <summary>Il dado di Ispirazione che ha in tasca. 0 = nessuno.</summary>
        public int inspired;

        public bool Did(Act act) => once.Contains(act.ToString());
        public bool DidNow(Act act) => now.Contains(act.ToString());
        public int Left(Act act) => uses.Find(u => u.what == act.ToString())?.count ?? 0;
        /// <summary>I colpi da vicino su chi è bloccato così sono critici.</summary>
        public bool Held => still > 0 && stillBy == nameof(Act.BloccaPersone);
        /// <summary>I nemici non lo prendono di mira.</summary>
        public bool Overlooked => hidden || haven > 0;

        /// <summary>Colpi in più, dopo il primo, nella stessa azione.</summary>
        public int extraBlows;
        /// <summary>A questi punti vita si arrende invece di morire, e lo scontro è vinto. 0 = combatte fino in fondo.</summary>
        public int yields;
        /// <summary>Quante preghiere può ancora dire per curare gli amici.</summary>
        public int prayers;
        /// <summary>Tira frecce da lontano, e si mette al riparo.</summary>
        public bool archer;
        /// <summary>Quanto è cresciuta la sua mano con le magie: più precise, più difficili da resistere, e la Deflagrazione fa più male.</summary>
        public int art;
        /// <summary>Quante Deflagrazioni lancia con una sola azione.</summary>
        public int blasts = 1;
        /// <summary>È fatto di ossa: niente veleno, niente sangue, e le mazze gli fanno più male.</summary>
        public bool bones;
        /// <summary>Quanti dei suoi può ancora richiamare in piedi.</summary>
        public int calls;
        /// <summary>L'arma è limata: al primo colpo che va a segno si spezza, e da lì in poi picchia con quello che resta.</summary>
        public bool brittle;
        /// <summary>Sotto questi punti vita cambia modo di combattere, e chiama chi sta fuori (<see cref="FightState.reserves"/>). 0 = non succede, o è già successo.</summary>
        public int rage;
        /// <summary>Quante volte può ancora alzare la pietra, e che pietra è (<see cref="Relic.Ending"/>).</summary>
        public int stone, stoneKind;
        /// <summary>Scappa invece di agire: turni che restano.</summary>
        public int fleeing;
        /// <summary>Un nemico caduto che combatte appeso ai fili, e per quanti dei suoi turni. Finiti quelli non lo rialza più nessuno.</summary>
        public bool hollow;
        public int strings;

        // L'equipaggiamento (vedi Wardrobe). Chi non ne ha, come i mostri, lascia tutto com'è.
        /// <summary>Quanti dadi tira l'arma.</summary>
        public int damageDice = 1;
        /// <summary>La maestria dell'arma (<see cref="Mastery"/>), vuota se non la sa usare.</summary>
        public string mastery = "";
        public List<string> perks = new List<string>();
        public int boltHit, setPieces;
        /// <summary>Porta un'armatura che non sa portare: niente magie, e colpisce peggio.</summary>
        public bool clumsy;
        /// <summary>In questo turno si muove da solo: il filo della patrona è molle.</summary>
        public bool loose;
        /// <summary>Svantaggio al prossimo attacco; tre metri in meno al prossimo turno; a terra fino al prossimo turno.</summary>
        public bool sapped, slowed, prone;
        /// <summary>Chi ha vantaggio nel prossimo attacco contro di lui.</summary>
        public string vexedBy = "";
        /// <summary>Può colpire ancora con l'azione bonus; la prossima Deflagrazione è più forte.</summary>
        public bool nimble, echo;
        /// <summary>Già usati in questo scontro: la caduta lieve e la carica ripresa.</summary>
        public bool floated, rewoven;

        // Gli oggetti (vedi Fight.Items).
        /// <summary>Quello che ha in tasca, quello che ha usato in questo scontro, e gli oggetti magici che possono ancora fare la loro parte.</summary>
        public List<string> supplies = new List<string>(), spent = new List<string>(), gadgets = new List<string>();
        /// <summary>Brucia; ha addosso dell'olio; quello che lo blocca non è una ragnatela.</summary>
        public bool burning, oiled, pinned;
        /// <summary>Quanto l'arma arriva più in là di un braccio.</summary>
        public float longer;

        // Gli oggetti magici (vedi Fight.Magic).
        /// <summary>Ha mancato l'ultimo colpo; ha già dato il primo; non si capisce bene dov'è; ha già avuto la sua seconda occasione.</summary>
        public bool missed, opened, blurred, endured;
        /// <summary>Quanto valgono i poteri che porta, per giudicare quanto è pericoloso uno scontro.</summary>
        public float magic;

        /// <summary>Fin dove colpisce da vicino.</summary>
        public float Arm => Fight.Reach + longer;

        /// <summary>L'oggetto che gli permette di fare una cosa, prima quelli che non si consumano; null se non ne ha.</summary>
        public string Holding(Act act)
        {
            foreach (var id in gadgets)
                if (Items.Find(id)?.Does == act) return id;
            foreach (var id in supplies)
                if (Items.Find(id)?.Does == act) return id;
            return null;
        }

        /// <summary>Consuma l'oggetto: quelli magici tornano al prossimo scontro.</summary>
        internal void UseUp(Act act)
        {
            var id = Holding(act);
            if (id == null || gadgets.Remove(id)) return;
            supplies.Remove(id);
            spent.Add(id);
        }

        /// <summary>Le magie che può lanciare grazie a un oggetto: solo chi ha un patto le sa leggere.</summary>
        public IEnumerable<Act> Scrolls => pacted ? gadgets.Concat(supplies).Select(i => Items.Find(i)?.Does).Where(x => x != null && Spells.Find(x.Value) != null).Select(x => x.Value).Distinct() : Enumerable.Empty<Act>();
        public bool Reads => Scrolls.Any();

        public bool Has(string perk) => perks.Contains(perk);
        public string DamageText => $"{Math.Max(1, damageDice)}d{damageDie}+{damageBonus}";

        public void TakeHabits(PhaseOneState s)
        {
            never = new List<string>(s.never);
            strongOnly = new List<string>(s.strongOnly);
        }

        public bool Knows(Act act) => spells.Contains(act.ToString()) || pacted && Holding(act) != null && Spells.Find(act) != null;

        public bool Alive => hp > 0;
        public Spot At => new Spot(x, d);

        public void MoveTo(Spot p)
        {
            x = p.X;
            d = p.D;
        }
    }

    /// <summary>
    /// Le schede dei primi personaggi (numeri della prova approvata, da ritoccare giocando). <c>kind</c> dice che aspetto hanno:
    /// ogni nemico con un nome suo ha anche un disegno suo.
    /// </summary>
    public static class Bestiary
    {
        public static Fighter Fosco(int hp, int maxHp, int potions) => new Fighter
        {
            id = "fosco", kind = "fosco", name = "Fosco", mine = true, pacted = true, hp = hp, maxHp = maxHp, armor = 13, speed = 6,
            toHit = 3, damageDie = 6, damageBonus = 1, weapon = "la lama", initiative = 2, potions = potions
        };

        public static Fighter Ottavia() => new Fighter
        {
            id = "ottavia", kind = "ottavia", name = "Ottavia", mine = true, hp = 16, maxHp = 16, armor = 16, speed = 6,
            toHit = 5, damageDie = 8, damageBonus = 3, weapon = "la spada", initiative = 1, weight = 1
        };

        public static Fighter Nello() => new Fighter
        {
            id = Cast.Nello, kind = Cast.Nello, name = "Nello", mine = true, hp = 18, maxHp = 18, armor = 15, speed = 6,
            toHit = 4, damageDie = 6, damageBonus = 2, weapon = "la mazza", initiative = 0, prayers = 3
        };

        public static Fighter Bear(int hp) => new Fighter
        {
            id = "orsa", kind = "orsa", name = "Orsa", hp = hp, maxHp = hp, armor = 12, speed = 8,
            toHit = 7, damageDie = 10, damageBonus = 7, weapon = "gli artigli", initiative = 2, weight = 4, will = 2, extraBlows = 1, beast = true
        };

        public static Fighter Poacher(int hp) => new Fighter
        {
            id = Cast.Poacher, kind = Cast.Poacher, name = "Bracconiere", hp = hp, maxHp = hp, armor = 14, speed = 6,
            toHit = 6, damageDie = 8, damageBonus = 3, weapon = "il coltellaccio", initiative = 2, will = 1, extraBlows = 1
        };

        public static Fighter Thug(string id, string name, int hp, string kind) => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 12, speed = 6,
            toHit = 5, damageDie = 8, damageBonus = 3, weapon = "la mazza", initiative = 1, weight = 1
        };

        public static Fighter Goblin(string id = "goblin", string name = "Goblin", int hp = 12, string kind = "goblin") => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 13, speed = 6,
            toHit = 5, damageDie = 6, damageBonus = 2, weapon = "la scimitarra", initiative = 2
        };

        public static Fighter Bandit(string id, string name, int hp, string kind = "bandito") => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 12, speed = 6,
            toHit = 4, damageDie = 6, damageBonus = 2, weapon = "la mazza", initiative = 1, weight = 1
        };

        /// <summary>Tira da lontano e si ripara: da vicino è poca cosa.</summary>
        public static Fighter Archer(string id, string name, int hp, string kind = "balestriere") => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 12, speed = 6,
            toHit = 5, damageDie = 6, damageBonus = 2, weapon = "il coltello", initiative = 3, archer = true
        };

        /// <summary>Chi riscuote i debiti a Gormash. Quando perde troppo, si ricorda di avere una famiglia.</summary>
        public static Fighter Collector(int hp) => new Fighter
        {
            id = Cast.Collector, kind = Cast.Collector, name = "Esattore", hp = hp, maxHp = hp, armor = 14, speed = 6,
            toHit = 6, damageDie = 10, damageBonus = 3, weapon = "la mazza chiodata", initiative = 1, weight = 2, will = 1, extraBlows = 1
        };

        /// <summary>Il disertore curato: è ancora debole, ma tira dalla vostra parte.</summary>
        public static Fighter Deserter() => new Fighter
        {
            id = Cast.Deserter, kind = Cast.Deserter, name = "Disertore", mine = true, hp = 14, maxHp = 14, armor = 13, speed = 5,
            toHit = 5, damageDie = 6, damageBonus = 2, weapon = "il pugnale", initiative = 1, archer = true
        };

        /// <summary>Le guardie morte della rovina: con il veleno non ci fai niente.</summary>
        public static Fighter Skeleton(string id, string name, int hp, string kind = "scheletro") => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 13, speed = 6,
            toHit = 5, damageDie = 6, damageBonus = 3, weapon = "la spada arrugginita", initiative = 2, bones = true
        };

        /// <summary>Il padrone della rovina. Finché sta in piedi rimette in piedi gli altri.</summary>
        public static Fighter Gorrok(int hp) => new Fighter
        {
            id = Cast.Gorrok, kind = Cast.Gorrok, name = "Gorrok", hp = hp, maxHp = hp, armor = 14, speed = 5,
            toHit = 6, damageDie = 10, damageBonus = 3, weapon = "l’ascia", initiative = 0, weight = 2, will = 2, extraBlows = 1, bones = true, calls = 2
        };

        public static Fighter Guard(string id, string name, int hp, string kind = "guardia") => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 14, speed = 6,
            toHit = 6, damageDie = 8, damageBonus = 3, weapon = "la lancia", initiative = 1, weight = 1, extraBlows = 1
        };

        /// <summary>Il capo di Gormash. Quando perde troppo si arrende: a nessuno serve morto.</summary>
        public static Fighter Chief(int hp) => new Fighter
        {
            id = "capo", kind = "capo", name = "Capo", hp = hp, maxHp = hp, armor = 16, speed = 5,
            toHit = 7, damageDie = 10, damageBonus = 4, weapon = "la mazza ferrata", initiative = 0, weight = 3, will = 2, extraBlows = 1, yields = 8, rage = hp / 2, stone = 2
        };

        public static Fighter Wolf(string id = "lupo", string name = "Lupo", int hp = 15, string kind = "lupo") => new Fighter
        {
            id = id, kind = kind, name = name, hp = hp, maxHp = hp, armor = 13, speed = 8,
            toHit = 5, damageDie = 8, damageBonus = 2, weapon = "i denti", initiative = 2, weight = 1, will = 1, beast = true
        };

        /// <summary>L'avversario della terza notte: Fosco come non è mai stato.</summary>
        public static Fighter Double(int hp) => new Fighter
        {
            id = Cast.Double, kind = Cast.Double, name = "Uno uguale a lui", hp = hp, maxHp = hp, armor = 13, speed = 6,
            toHit = 6, damageDie = 8, damageBonus = 3, weapon = "la lama giusta", initiative = 2, will = 1, extraBlows = 1
        };

        /// <summary>Quello che esce dalla Nidiata.</summary>
        public static Fighter Spider() => new Fighter
        {
            id = "nidiata", kind = "nidiata", name = "Nidiata", mine = true, hp = 12, maxHp = 12, armor = 11, speed = 7,
            toHit = 4, damageDie = 4, damageBonus = 1, weapon = "un morso", venom = true, beast = true, reaction = true
        };
    }

    /// <summary>Dadi che si salvano: basta un numero per riprendere la sequenza da dove era.</summary>
    [Serializable]
    public sealed class SavedDice : IRandom
    {
        public long state = 1;

        public SavedDice() { }
        public SavedDice(int seed) => state = seed == 0 ? 1 : seed;

        private uint Next()
        {
            // SplitMix64, in versione a 64 bit con segno perché JsonUtility salva i long.
            unchecked
            {
                state += (long)0x9E3779B97F4A7C15UL;
                var z = (ulong)state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return (uint)((z ^ (z >> 31)) >> 32);
            }
        }

        public int Range(int minInclusive, int maxExclusive) =>
            maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(Next() % (uint)(maxExclusive - minInclusive));

        public double NextDouble() => Next() / 4294967296.0;
        public int Die(int faces) => 1 + Range(0, faces);
    }
}
