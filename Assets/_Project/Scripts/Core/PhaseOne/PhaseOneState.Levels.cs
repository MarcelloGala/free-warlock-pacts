using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Livelli ed esperienza. Un livello si raggiunge solo con l'esperienza, che viene dagli scontri vinti e dai lavori finiti; diventa vero nel
    /// primo riposo lungo dopo, nel sogno in cui si scelgono i poteri nuovi. Nessuna missione dà un livello da sola: danno esperienza con <see cref="Learn"/>, e chi
    /// chiude una giornata passa da <see cref="Rest.Stop"/>: il sogno arriva nel primo riposo lungo.
    /// </summary>
    public sealed partial class PhaseOneState
    {
        /// <summary>Oltre, nella Fase 1, non si va.</summary>
        public const int MaxLevel = 5;

        /// <summary>L'esperienza raccolta finora. Usa <see cref="Experience"/>: nelle partite di prima i livelli arrivavano dalle missioni.</summary>
        public int xp;
        /// <summary>Dove si va quando finisce il sogno del livello in corso.</summary>
        public string afterLevel = "";

        /// <summary>Quanta esperienza serve per ogni livello. Il ritmo è lungo apposta: chi ha fretta ha il 2x e il 4x.</summary>
        private static readonly int[] Thresholds = { 0, 600, 1800, 3600, 6000 };

        /// <summary>L'esperienza di un giorno passato ad allenarsi.</summary>
        public const int Practice = 200;

        /// <summary>Torna a un livello di prima, con l'esperienza giusta per ricominciare da lì.</summary>
        internal void Unlearn(int to)
        {
            level = to;
            xp = Threshold(to);
        }

        private static int Threshold(int level) => Thresholds[Math.Max(1, Math.Min(MaxLevel, level)) - 1];

        /// <summary>L'esperienza che si vede: un livello già preso vale almeno la sua soglia.</summary>
        public int Experience => Math.Max(xp, Threshold(level));
        public int NextLevelAt => Threshold(level + 1);
        public float LevelProgress => level >= MaxLevel ? 1 : Math.Min(1f, (Experience - Threshold(level)) / (float)(NextLevelAt - Threshold(level)));

        /// <summary>Guadagna esperienza. Il livello non cambia finché non dorme.</summary>
        public int Learn(int amount)
        {
            xp = Experience + Math.Max(0, amount);
            return amount;
        }

        /// <summary>L'ultimo livello di cui ha già scelto i poteri.</summary>
        private int Taught => spells.Count >= Spells.Known5 ? 5 : gift.Length > 0 ? 4 : branch.Length > 0 ? 3 : spells.Count > 0 ? 2 : 1;

        /// <summary>Al prossimo riposo lungo sognerà un livello nuovo.</summary>
        public bool LevelReady => Taught < MaxLevel && (level > Taught || Experience >= Threshold(Taught + 1));

        /// <summary>Il sogno del prossimo livello da imparare: uno per notte, sempre in ordine.</summary>
        private string LevelNight => Taught == 1 ? Steps.Notte : Taught == 2 ? Steps.TerzaNotte : Taught == 3 ? Steps.QuartaNotte : Steps.SognoQuinto;

        /// <summary>
        /// La giornata è finita e si dorme: se è pronto un livello prima viene quel sogno, poi si va a <paramref name="next"/>.
        /// </summary>
        public void Sleep(string next)
        {
            var step = Asleep(next);
            if (step != next || Clock.Dreams(next)) GoTo(step);
            else EndNight(next);
        }

        /// <summary>Si addormentano. Rende il sogno del livello, se è pronto (e dopo si va a <paramref name="next"/>); se no proprio <paramref name="next"/>.</summary>
        internal string Asleep(string next)
        {
            if (!LevelReady) return next;
            afterLevel = next;
            var night = LevelNight;
            level = Math.Max(level, Taught + 1);
            return night;
        }

        /// <summary>Il sogno del livello è finito.</summary>
        public void AfterLevel()
        {
            // Le partite salvate prima non sanno dove andare: seguono il vecchio ordine.
            var next = afterLevel.Length > 0 ? afterLevel : step == Steps.DopoProva ? Steps.Mattina : step == Steps.DopoRamo ? Steps.MattinaLavori : step == Steps.DopoCrescita ? Steps.SognoFogli : Steps.Consiglio;
            afterLevel = "";
            EndNight(next);
        }

        private void EndNight(string next)
        {
            // Se dopo c'è un altro sogno la notte non è finita.
            if (!Clock.Dreams(next)) Rest.WakeUp(this);
            if (next != Steps.Consiglio) GoTo(next);
            else if (Taught == MaxLevel) Conquest.Begin(this);
            else
            {
                // Gormash si prende al livello 5: se manca esperienza si allenano lontano dal paese, finché basta per il prossimo sogno.
                var days = Math.Max(0, (Threshold(Taught + 1) - Experience + Practice - 1) / Practice);
                day += days;
                Learn(days * Practice);
                if (days > 0) notes.Add(days == 1 ? "Un giorno ad allenarsi, prima di Gormash" : $"{days} giorni ad allenarsi, prima di Gormash");
                Sleep(next);
            }
        }

        /// <summary>L'esperienza in una riga, per l'inventario e per il bottino.</summary>
        public string LevelText => level >= MaxLevel && !LevelReady ? $"Livello {level} · {Experience} esperienza"
            : $"Livello {level} · {Experience} / {Threshold(Math.Min(MaxLevel, Taught + 1))} {(LevelReady ? "· sale al riposo lungo" : "esperienza")}";
    }
}
