using System;
using System.Linq;

namespace FreeWarlockPacts.Core.PhaseOne
{
    /// <summary>
    /// Livelli ed esperienza. Un livello si raggiunge solo con l'esperienza, che viene dagli scontri vinti e dai lavori finiti; diventa vero la prima
    /// notte dopo, nel sogno in cui si scelgono i poteri nuovi. Nessuna missione dà un livello da sola: danno esperienza con <see cref="Learn"/>, e chi
    /// chiude una giornata passa da <see cref="Sleep"/>, che ci mette in mezzo il sogno giusto quando è il momento.
    /// </summary>
    public sealed partial class PhaseOneState
    {
        /// <summary>Oltre, nella Fase 1, non si va.</summary>
        public const int MaxLevel = 5;

        /// <summary>L'esperienza raccolta finora. Usa <see cref="Experience"/>: nelle partite di prima i livelli arrivavano dalle missioni.</summary>
        public int xp;
        /// <summary>Dove si va quando finisce il sogno del livello in corso.</summary>
        public string afterLevel = "";

        /// <summary>Quanta esperienza serve per ogni livello. I primi passi sono quelli di D&amp;D, poi la salita è più dolce: qui gli scontri sono pochi.</summary>
        private static readonly int[] Thresholds = { 0, 300, 900, 1800, 3000 };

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

        /// <summary>Stanotte sognerà un livello nuovo.</summary>
        public bool LevelReady => Taught < MaxLevel && (level > Taught || Experience >= Threshold(Taught + 1));

        /// <summary>Il sogno del prossimo livello da imparare: uno per notte, sempre in ordine.</summary>
        private string LevelNight => Taught == 1 ? Steps.Notte : Taught == 2 ? Steps.TerzaNotte : Taught == 3 ? Steps.QuartaNotte : Steps.SognoQuinto;

        /// <summary>La giornata è finita e si dorme: se è pronto un livello prima viene quel sogno, poi si va a <paramref name="next"/>.</summary>
        public void Sleep(string next)
        {
            if (LevelReady)
            {
                afterLevel = next;
                var night = LevelNight;
                level = Math.Max(level, Taught + 1);
                GoTo(night);
            }
            else EndNight(next);
        }

        /// <summary>Il sogno del livello è finito.</summary>
        public void AfterLevel()
        {
            // Le partite salvate prima non sanno dove andare: seguono il vecchio ordine.
            var next = afterLevel.Length > 0 ? afterLevel : step == Steps.DopoProva ? Steps.Mattina : step == Steps.DopoRamo ? Steps.MattinaLavori : step == Steps.DopoCrescita ? Steps.SognoFogli : Steps.Fine;
            afterLevel = "";
            EndNight(next);
        }

        private void EndNight(string next)
        {
            // Se dopo c'è un altro sogno la notte non è finita.
            if (!Clock.Dreams(next)) Clock.Sleep(this);
            GoTo(next);
        }

        /// <summary>L'esperienza in una riga, per l'inventario e per il bottino.</summary>
        public string LevelText => level >= MaxLevel && !LevelReady ? $"Livello {level} · {Experience} esperienza"
            : $"Livello {level} · {Experience} / {Threshold(Math.Min(MaxLevel, Taught + 1))} esperienza{(LevelReady ? " · stanotte, nel sogno, sale di livello" : "")}";
    }
}
