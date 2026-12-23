using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Le tappe della Fase 1, in ordine. Si salvano come testo (<see cref="PhaseOneState.step"/>), così aggiungerne in mezzo
    /// non rompe i salvataggi.
    /// </summary>
    public static class Steps
    {
        public const string Buio = "buio";
        public const string Risveglio = "risveglio";
        public const string Soglia = "soglia";
        public const string Scontro = "scontro";
        public const string Vittoria = "vittoria";
        public const string Fine = "fine";
    }

    /// <summary>
    /// Tutta la partita della Fase 1: una fotografia, non un registro da rigiocare. Cambiando le regole i salvataggi restano buoni.
    /// Solo campi pubblici e semplici: li scrive JsonUtility, e un campo nuovo parte dal valore che ha qui.
    /// </summary>
    [Serializable]
    public sealed class PhaseOneState
    {
        /// <summary>Cambia solo se una fotografia vecchia non si può proprio più leggere.</summary>
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public string step = Steps.Buio;
        /// <summary>A che battuta è il dialogo in corso.</summary>
        public int line;
        public SavedDice dice = new SavedDice();
        public int day = 1;

        public int level = 1;
        public int hp = 14, maxHp = 14;
        public int potions = 1;
        /// <summary>Verso la patrona: da -10 (Obbligato) a +10 (Devoto).</summary>
        public int devotion;
        /// <summary>Quante volte si è disfatto ed è rinato dal bozzolo.</summary>
        public int deaths;
        public bool knowsPact;

        /// <summary>JsonUtility non sa salvare un campo nullo: questo dice se <see cref="fight"/> vale.</summary>
        public bool fighting;
        public FightState fight = new FightState();

        /// <summary>Il filo è teso: Fosco lo gioca il giocatore.</summary>
        public bool taut = true;
        public bool doubleSpeed;

        public static PhaseOneState New(int seed) => new PhaseOneState { dice = new SavedDice(seed) };

        public string DevotionText => devotion >= 6 ? "Devoto" : devotion >= 2 ? "Si fida" : devotion <= -6 ? "Obbligato" : devotion <= -2 ? "Ha paura" : "Incerto";

        public void Lean(int by) => devotion = Math.Max(-10, Math.Min(10, devotion + by));

        /// <summary>Lo scontro in corso, o quello nuovo col goblin alla porta.</summary>
        public Fight OpenFight()
        {
            if (fighting) return new Fight(fight, Arena.Crypt, dice);
            var fosco = Bestiary.Fosco(hp, maxHp, potions);
            fosco.MoveTo(FirstFight.FoscoAt);
            var goblin = Bestiary.Goblin();
            goblin.MoveTo(FirstFight.GoblinAt);
            var f = Fight.Start(Arena.Crypt, dice, new[] { fosco, goblin }, "fosco");
            fight = f.S;
            fighting = true;
            step = Steps.Scontro;
            return f;
        }

        /// <summary>Chiude lo scontro. Se Fosco è caduto si disfa in fili e rinasce nel bozzolo: tiene tutto quello che ha imparato.</summary>
        public void CloseFight()
        {
            if (!fighting) return;
            var fosco = fight.fighters.First(f => f.id == "fosco");
            var won = fight.won;
            fighting = false;
            fight = new FightState();
            line = 0;
            if (won)
            {
                hp = fosco.hp;
                potions = fosco.potions;
                step = Steps.Vittoria;
                return;
            }
            hp = maxHp;
            deaths++;
            step = Steps.Risveglio;
        }
    }

    /// <summary>Dove stanno i due del primo scontro.</summary>
    public static class FirstFight
    {
        public static readonly Spot CocoonAt = new Spot(-6.4f, -3f);
        public static readonly Spot FoscoAt = new Spot(-3.2f, 1.2f);
        public static readonly Spot GoblinAt = new Spot(5.9f, 1f);
    }
}
