using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// I tempi del gioco, tutti qui per poterli ritoccare. Da svegli il tempo non aspetta mai: le battute vanno avanti da sole, e se il giocatore non
    /// sceglie in tempo decidono loro (<see cref="Silence"/>). La linea che si accorcia c'è solo se ha aperto la conversazione: altrimenti decidono subito. Solo nei sogni è tutto fermo finché non sceglie lui.
    /// </summary>
    public static class Timing
    {
        /// <summary>Quanto resta una battuta, in secondi: un minimo, più un tanto a lettera.</summary>
        private const float Line = 1.7f, Letter = 0.06f;
        /// <summary>Quanto c'è per decidere una frase da sussurrare, oltre al tempo per leggere le scelte.</summary>
        private const float Choice = 4, ChoiceLetter = 0.0225f;
        /// <summary>Quanto c'è per ogni mossa in uno scontro, e per quelle con un consiglio da leggere.</summary>
        public const float Move = 15, MoveWithAdvice = 30;
        /// <summary>Quanto resta a schermo il bottino, e quanto aspetta il bozzolo prima di aprirsi da solo.</summary>
        public const float Spoils = 9, Cocoon = 12;
        /// <summary>Quanto dura la sera insieme prima che vadano a dormire, in un riposo lungo; e quanto dura un riposo breve oltre alle parole.</summary>
        public const float Evening = 60, Nap = 12;
        /// <summary>
        /// Secondi veri per un'ora di gioco, a 1x: l'orologio è uno solo, in paese, fermi sulla mappa e per strada, così niente corre più del resto.
        /// </summary>
        public const float TownHour = 26, IdleHour = TownHour;

        /// <summary>In questa tappa il tempo sta fermo e aspetta il giocatore.</summary>
        public static bool Waits(string step) => Clock.Dreams(step);

        public static float Reading(string text) => Line + text.Length * Letter;

        /// <summary>Le scelte che il giocatore vede. Vuoto = decidono loro.</summary>
        public static int[] Offered(PhaseOneState s, Line line)
        {
            var all = Enumerable.Range(0, line.Choices.Length);
            return Waits(s.step) ? all.ToArray() : line.Theirs ? Array.Empty<int>() : all.Where(i => !line.Choices[i].SaysNothing).ToArray();
        }

        public static float Choosing(Line line) => Reading(line.Text) / 2 + Choice + line.Choices.Where(c => !c.SaysNothing).Sum(c => c.Text.Length + (c.Kind?.Length ?? 0)) * ChoiceLetter;

        /// <summary>Cosa succede se il giocatore non dice niente: decidono loro, o nessuno dice niente; se no una frase gratis, di quelle che pesano meno.</summary>
        public static int Silence(Line line, SavedDice dice)
        {
            var c = line.Choices;
            var own = Array.FindIndex(c, x => x.SaysNothing);
            if (own >= 0) return own;
            int Weight(Choice x) => x.Cost * 100 + Math.Abs(x.Devotion);
            var least = c.Min(Weight);
            var same = Enumerable.Range(0, c.Length).Where(i => Weight(c[i]) == least).ToList();
            return same[dice.Range(0, same.Count)];
        }
    }
}
