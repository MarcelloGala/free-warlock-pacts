using System.Collections.Generic;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Events;

namespace FreeWarlockPacts.Core.Narration
{
    /// <summary>
    /// Trasforma fatti in prosa. Implementazioni: <see cref="TemplateNarrator"/> (offline, istantaneo)
    /// e il narratore integrato lato Unity (modello locale dentro il gioco), che parte dai template e li riscrive.
    /// </summary>
    public interface INarrator
    {
        /// <summary>
        /// True se il testo lo scrive un modello (lento): la simulazione mostra subito il template
        /// e lo sostituisce quando arriva la prosa del modello.
        /// </summary>
        bool Generative { get; }

        /// <summary>1-2 frasi sull'evento.</summary>
        Task<string> NarrateEventAsync(GameEvent gameEvent);

        /// <summary>Testo di una preghiera, nella voce del warlock. Riceve il pacchetto descritto in "La Preghiera".</summary>
        Task<string> NarratePrayerAsync(Dictionary<string, object> prayerPacket);

        /// <summary>Il "segno" con cui il warlock riceve la risposta (anche il silenzio va narrato).</summary>
        Task<string> NarrateSignAsync(Dictionary<string, object> answerPacket);

        /// <summary>
        /// Una riga di colore per qualcosa che si vede a schermo (carta, reliquia, missione, evocazione, scheda di un eroe).
        /// Ha la precedenza su tutto il resto. Null = niente da aggiungere (i template non scrivono nulla di nuovo).
        /// </summary>
        Task<string> DescribeAsync(Dictionary<string, object> packet);

        /// <summary>
        /// Due o tre battute per i fumetti, una per riga ("Nome: battuta"). Null = niente di nuovo, si usano quelle già scritte.
        /// </summary>
        Task<string> ChatAsync(Dictionary<string, object> packet);
    }

    public static class Prompts
    {
        public const string EventSystem =
            "Sei il narratore di Free Warlock Pacts, un mondo fantasy alla D&D. Un'entità antica concede patti ad " +
            "avventurieri stravaganti. Ricevi UN evento già deciso dal gioco, in JSON. Scrivi 1 o 2 frasi in italiano, " +
            "tono epico-ironico. Non cambiare gli esiti e non inventare nomi o numeri.";

        public const string PrayerSystem =
            "Sei la voce di un warlock che prega il suo Lord, un'entità antica. Ricevi in JSON chi è, cosa gli è " +
            "successo e cosa chiede. Scrivi la preghiera in prima persona, in italiano, al massimo {0} parole, col tono " +
            "indicato. Chiedi esattamente ciò che è indicato, senza inventare altri poteri.";

        public const string SignSystem =
            "Sei il narratore di Free Warlock Pacts. Un Lord ha risposto (o taciuto) alla preghiera di un warlock. " +
            "Ricevi in JSON la risposta. Scrivi in italiano 1 o 2 frasi sul segno con cui il warlock la riceve: " +
            "un sogno, una voce, un marchio che brucia. Se il Lord tace, narra il silenzio.";

        /// <summary>Per il modello integrato: poche righe fisse, il resto lo dice ogni richiesta.</summary>
        public const string LocalSystem =
            "Sei il narratore di un gioco fantasy. Scrivi sempre e solo in italiano, e rispondi solo con il testo richiesto, senza titoli né commenti. " +
            "Nei dati, i campi 'regole_fisse' sono fatti stabiliti dal gioco su quel personaggio (indole, obbedienza, fede nel Lord): " +
            "rispettali sempre e non contraddirli mai. Non inventare nomi di persone.";

        public const string DescribeSystem =
            "Scrivi in italiano UNA frase evocativa, al massimo 30 parole, su {0} di un gioco fantasy alla D&D. " +
            "Ricevi i fatti in JSON: non cambiare effetti, numeri o regole, non aggiungere poteri, non ripetere il nome all'inizio.";

        /// <summary>Il testo del template (se c'è) fa da bozza: il modello lo riscrive senza cambiare i fatti.</summary>
        public static string ForEvent(GameEvent e) => EventSystem + "\n\nEVENTO:\n" + e.ToJson(true)
            + (string.IsNullOrEmpty(e.Text) ? "" : "\n\nBOZZA DA RISCRIVERE (stessi fatti, parole tue):\n" + e.Text) + "\n\nNARRAZIONE:";

        public static string ForPrayer(Dictionary<string, object> packet)
        {
            var max = packet.TryGetValue("lunghezza_max", out var m) ? m : 80;
            return string.Format(PrayerSystem, max) + "\n\nPREGHIERA:\n" + Json.Serialize(packet, true) + "\n\nTESTO:";
        }

        public static string ForDescription(Dictionary<string, object> packet)
        {
            var what = packet.TryGetValue("cosa", out var w) ? w?.ToString() : "qualcosa";
            return string.Format(DescribeSystem, what) + "\n\nFATTI:\n" + Json.Serialize(packet, true) + "\n\nFRASE:";
        }

        public const string ChatSystem =
            "Scrivi una chiacchiera tra personaggi di un gioco fantasy, come quelle in 'esempi'. Parlano di cose pratiche e banali, con frasi di tutti i giorni: " +
            "uno dice una cosa normale, l'altro risponde sul serio con un fatto semplice, e per questo fa ridere. Ogni risposta c'entra con la frase prima. {1}" +
            "Italiano corretto e parlato. Niente poesia, niente paragoni, niente frasi profonde.\n" +
            "REGOLE: {0}. Ogni riga è 'Nome: battuta', al massimo 14 parole. Parla solo chi è in 'chi_parla'. Niente azioni, niente parentesi, niente asterischi. " +
            "Non succede niente di importante e non si decide niente. Non copiare gli esempi: parla di 'argomento'.";

        private const string ChatTogether =
            "La prima riga chiama l'altro per nome e dice subito di cosa si parla. Si chiamano spesso per nome, e dicono il nome della persona o della cosa di cui parlano invece di 'lui', 'lei' o 'quello'. " +
            "Ogni riga aggiunge qualcosa di nuovo e non ripete le parole di prima. L'ultima riga chiude il discorso. ";

        public static string ForChat(Dictionary<string, object> packet)
        {
            var alone = packet.TryGetValue("chi_parla", out var w) && w is string[] who && who.Length == 1;
            return string.Format(ChatSystem, alone ? "una riga sola: parla tra sé" : "da 8 a 10 righe, sempre sullo stesso argomento", alone ? "" : ChatTogether) + "\n\nDATI:\n" + Json.Serialize(packet, true) + "\n\nCHIACCHIERA:";
        }

        public static string ForSign(Dictionary<string, object> packet) =>
            SignSystem + "\n\nRISPOSTA:\n" + Json.Serialize(packet, true) + "\n\nSEGNO:";
    }
}
