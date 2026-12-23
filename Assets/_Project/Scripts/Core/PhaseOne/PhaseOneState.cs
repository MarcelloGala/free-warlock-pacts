using System;
using System.Collections.Generic;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le tappe della Fase 1, in ordine. Si salvano come testo (<see cref="PhaseOneState.step"/>), così aggiungerne in mezzo
    /// non rompe i salvataggi.
    /// </summary>
    public static class Steps
    {
        public const string Buio = "buio", Risveglio = "risveglio", Patto = "patto", Soglia = "soglia", Scontro = "scontro", Rinascita = "rinascita", Vittoria = "vittoria";
        public const string Partenza = "partenza", Strada = "strada", ScontroStrada = "scontro-strada", Fuoco = "fuoco";
        public const string VersoGormash = "verso-gormash", Arrivo = "arrivo", Gormash = "gormash", Sera = "sera";
        public const string Sogno = "sogno", Colazione = "colazione", Fine = "fine";
    }

    /// <summary>
    /// Tutta la partita della Fase 1: una fotografia, non un registro da rigiocare. Cambiando le regole i salvataggi restano buoni.
    /// Solo campi pubblici e semplici: li scrive JsonUtility, e un campo nuovo parte dal valore che ha qui.
    /// </summary>
    [Serializable]
    public sealed class PhaseOneState
    {
        /// <summary>Cambia solo se una fotografia vecchia non si può proprio più leggere.</summary>
        public const int CurrentVersion = 2;
        public const int MaxHp = 14;

        public int version = CurrentVersion;
        public string step = Steps.Buio;
        /// <summary>A che battuta è il dialogo in corso, e cosa ha scelto finora il giocatore in quel dialogo.</summary>
        public int line;
        public List<int> picks = new List<int>();
        public SavedDice dice = new SavedDice();
        public int day = 1;

        public int level = 1;
        public int power;
        /// <summary>Verso la patrona: da -10 (Obbligato) a +10 (Devoto).</summary>
        public int devotion;
        /// <summary>Tra Fosco e Ottavia.</summary>
        public int bond;
        /// <summary>Quante volte si è disfatto ed è rinato dal bozzolo.</summary>
        public int deaths;
        /// <summary>Le scelte fatte, da rileggere alla fine.</summary>
        public List<string> notes = new List<string>();
        /// <summary>Vita del goblin della cripta, se Fosco è morto lasciandolo ferito. 0 = intero.</summary>
        public int goblinHp;
        public bool roadWon, ottaviaFell;

        public TownState town = new TownState();
        // Cosa è successo nel sogno, da far vedere a colazione.
        public string forest = "";
        public bool upset;
        public int nightBond;

        /// <summary>JsonUtility non sa salvare un campo nullo: questo dice se <see cref="fight"/> vale.</summary>
        public bool fighting;
        public FightState fight = new FightState();

        /// <summary>Il filo è teso: Fosco lo gioca il giocatore.</summary>
        public bool taut = true;
        public bool doubleSpeed;

        public static PhaseOneState New(int seed) => new PhaseOneState { dice = new SavedDice(seed) };

        public string DevotionText => devotion >= 4 ? "Pende verso Devoto" : devotion <= -2 ? "Pende verso Obbligato" : "A metà tra Devoto e Obbligato";
        public string BondText => bond >= 3 ? "Amicizia" : bond <= -3 ? "Rancore" : "Compagni";

        /// <summary>Passa alla tappa dopo, con il dialogo da capo.</summary>
        public void GoTo(string next)
        {
            step = next;
            line = 0;
            picks.Clear();
        }

        /// <summary>Il giocatore ha scelto: gli effetti contano subito. Falso se non ha abbastanza Potere.</summary>
        public bool Pick(Line from, int index)
        {
            var c = from.Choices[index];
            if (c.Cost > power) return false;
            power -= c.Cost;
            devotion = Math.Max(-10, Math.Min(10, devotion + c.Devotion));
            bond += c.Bond;
            if (step == Steps.Sogno)
            {
                nightBond += c.Bond;
                upset |= c.Upset;
                if (!string.IsNullOrEmpty(c.Forest)) forest = c.Forest;
            }
            if (!string.IsNullOrEmpty(c.Note)) notes.Add(c.Note);
            picks.Add(index);
            line++;
            return true;
        }

        // ---------------------------------------------------------------- scontri

        /// <summary>Lo scontro in corso, o quello nuovo della tappa: il goblin alla porta, oppure la strada con Ottavia.</summary>
        /// <param name="foscoAt">Da dove parte Fosco nella cripta (dove l'ha portato il giocatore).</param>
        public Fight OpenFight(Spot? foscoAt = null)
        {
            var road = step == Steps.Strada || step == Steps.ScontroStrada;
            var arena = road ? Arena.Road : Arena.Crypt;
            if (fighting) return new Fight(fight, arena, dice);
            // In questi due scontri i nemici hanno meno vita del normale: da solo Fosco deve vincere circa sette volte su dieci.
            var fighters = road
                ? new List<Fighter>
                {
                    Put(Bestiary.Fosco(MaxHp, MaxHp, 1), RoadFight.FoscoAt), Put(Bestiary.Ottavia(), RoadFight.OttaviaAt), Put(Bestiary.Goblin("goblin1", "Goblin", 7), RoadFight.GoblinAt),
                    Put(Bestiary.Goblin("goblin2", "Goblin storto", 7), RoadFight.OtherGoblinAt), Put(Bestiary.Wolf("lupo", "Lupo", 11), RoadFight.WolfAt)
                }
                : new List<Fighter> { Put(Bestiary.Fosco(MaxHp, MaxHp, 1), foscoAt ?? FirstFight.FoscoAt), Put(Bestiary.Goblin("goblin", "Goblin", 7), FirstFight.GoblinAt) };
            if (!road && goblinHp > 0) fighters[1].hp = goblinHp;
            var f = Fight.Start(arena, dice, fighters, Cast.Fosco);
            f.S.lessons = !road && deaths == 0;
            fight = f.S;
            fighting = true;
            GoTo(road ? Steps.ScontroStrada : Steps.Scontro);
            return f;
        }

        private static Fighter Put(Fighter f, Spot at)
        {
            f.MoveTo(at);
            return f;
        }

        /// <summary>
        /// Chiude lo scontro. Nella cripta, se Fosco cade, rinasce nel bozzolo e il goblin resta ferito; sulla strada non si ripete:
        /// si riforma, rifà il cammino, e Ottavia lo ha visto morire.
        /// </summary>
        public void CloseFight()
        {
            if (!fighting) return;
            var road = step == Steps.ScontroStrada;
            var won = fight.won;
            if (road)
            {
                roadWon = won;
                ottaviaFell = !fight.fighters.First(f => f.id == Cast.Ottavia).Alive;
                if (won) bond++;
                else notes.Add("Fosco è morto davanti a Ottavia, ed è tornato");
            }
            else if (!won) goblinHp = Math.Max(3, fight.fighters.First(f => !f.mine).hp);
            if (won) power++;
            else deaths++;
            fighting = false;
            fight = new FightState();
            GoTo(road ? Steps.Fuoco : won ? Steps.Vittoria : Steps.Rinascita);
        }
    }

    /// <summary>Dove stanno i due del primo scontro.</summary>
    public static class FirstFight
    {
        public static readonly Spot CocoonAt = new Spot(-6.5f, -3.2f);
        /// <summary>La porta: quando Fosco arriva a meno di <see cref="DoorReach"/> da qui spunta il goblin.</summary>
        public static readonly Spot DoorAt = new Spot(-1.4f, 1.2f);
        public const float DoorReach = 3.6f;
        public static readonly Spot FoscoAt = new Spot(-3.2f, 1.2f);
        public static readonly Spot GoblinFrom = new Spot(8.2f, 2.2f), GoblinAt = new Spot(5.9f, 1f);
    }

    /// <summary>Dove stanno i cinque dello scontro sulla strada.</summary>
    public static class RoadFight
    {
        public static readonly Spot FoscoAt = new Spot(-6.2f, 1.1f), OttaviaAt = new Spot(-1.6f, 1.7f);
        public static readonly Spot GoblinAt = new Spot(4, 0.2f), OtherGoblinAt = new Spot(5.7f, -2.9f), WolfAt = new Spot(7.6f, 0.6f);
        public static readonly Spot CampAt = new Spot(20, 0.6f);
    }
}
