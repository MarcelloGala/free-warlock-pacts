using System.Collections.Generic;

namespace FreeWarlockPacts.Core.Util
{
    /// <summary>
    /// Crediti e licenze di quello che il gioco usa da altri. Le due note SRD sono il testo
    /// che la licenza CC-BY-4.0 di Wizards of the Coast chiede di riportare: vanno lasciate in inglese.
    /// </summary>
    public static class Credits
    {
        public sealed class Entry
        {
            public string Title { get; }
            public string What { get; }
            public string Notice { get; }

            public Entry(string title, string what, string notice)
            {
                Title = title;
                What = what;
                Notice = notice;
            }
        }

        public const string Srd51Notice =
            "This work includes material taken from the System Reference Document 5.1 (\"SRD 5.1\") by Wizards of the Coast LLC " +
            "and available at https://dnd.wizards.com/resources/systems-reference-document. The SRD 5.1 is licensed under the " +
            "Creative Commons Attribution 4.0 International License available at https://creativecommons.org/licenses/by/4.0/legalcode.";

        public const string Srd52Notice =
            "This work includes material from the System Reference Document 5.2 (\"SRD 5.2\") by Wizards of the Coast LLC, " +
            "available at https://www.dndbeyond.com/srd. The SRD 5.2 is licensed under the Creative Commons Attribution 4.0 " +
            "International License, available at https://creativecommons.org/licenses/by/4.0/legalcode.";

        public const string Srd521Notice =
            "This work includes material from the System Reference Document 5.2.1 (\"SRD 5.2.1\") by Wizards of the Coast LLC, " +
            "available at https://www.dndbeyond.com/srd. The SRD 5.2.1 is licensed under the Creative Commons Attribution 4.0 " +
            "International License, available at https://creativecommons.org/licenses/by/4.0/legalcode.";

        public static readonly IReadOnlyList<Entry> All = new[]
        {
            new Entry("System Reference Document 5.1",
                "Statistiche dei 325 mostri (nomi tradotti in italiano e adattati da noi).",
                Srd51Notice),
            new Entry("System Reference Document 5.2",
                "Regole di combattimento, budget degli scontri e scelte del warlock (tradotte e adattate da noi).",
                Srd52Notice),
            new Entry("System Reference Document 5.2.1",
                "Azioni e magie delle otto classi dei compagni (semplificate da noi).",
                Srd521Notice),
            new Entry("Azgaar's Fantasy Map Generator",
                "Dati di partenza della mappa del mondo, ridisegnata in pixel art.",
                "https://azgaar.github.io/Fantasy-Map-Generator/ (MIT License)"),
            new Entry("LLM for Unity (undream.ai)",
                "Motore del narratore integrato (llama.cpp).",
                "https://github.com/undreamai/LLMUnity (Apache License 2.0)"),
            new Entry("Cinzel (The Cinzel Project Authors)",
                "Carattere dei titoli.",
                "https://github.com/NDISCOVER/Cinzel (SIL Open Font License 1.1)"),
            new Entry("Crimson Pro (The Crimson Pro Project Authors)",
                "Carattere dei testi.",
                "https://github.com/Fonthausen/CrimsonPro (SIL Open Font License 1.1)"),
            new Entry("Qwen 3.5 (Alibaba Cloud)",
                "Modello linguistico del narratore integrato, se scaricato.",
                "Apache License 2.0"),
        };

        /// <summary>Non è un'opera ufficiale: lo diciamo chiaro.</summary>
        public const string Disclaimer =
            "Free Warlock Pacts non è un prodotto ufficiale di Wizards of the Coast né è approvato da loro. " +
            "Dungeons & Dragons è un marchio di Wizards of the Coast LLC.";
    }
}
