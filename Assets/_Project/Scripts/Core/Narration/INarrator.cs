using System.Collections.Generic;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Events;

namespace FreeWarlockPacts.Core.Narration
{
    /// <summary>
    /// Trasforma fatti in prosa. Implementazioni: <see cref="TemplateNarrator"/> (offline, istantaneo)
    /// e un narratore LLM locale lato Unity (Ollama) che ricade sui template se non risponde.
    /// </summary>
    public interface INarrator
    {
        /// <summary>1-2 frasi sull'evento.</summary>
        Task<string> NarrateEventAsync(GameEvent gameEvent);

        /// <summary>Testo di una preghiera, nella voce del warlock. Riceve il pacchetto descritto in "La Preghiera".</summary>
        Task<string> NarratePrayerAsync(Dictionary<string, object> prayerPacket);

        /// <summary>Il "segno" con cui il warlock riceve la risposta (anche il silenzio va narrato).</summary>
        Task<string> NarrateSignAsync(Dictionary<string, object> answerPacket);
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

        public static string ForEvent(GameEvent e) => EventSystem + "\n\nEVENTO:\n" + e.ToJson(true) + "\n\nNARRAZIONE:";

        public static string ForPrayer(Dictionary<string, object> packet)
        {
            var max = packet.TryGetValue("lunghezza_max", out var m) ? m : 80;
            return string.Format(PrayerSystem, max) + "\n\nPREGHIERA:\n" + Json.Serialize(packet, true) + "\n\nTESTO:";
        }

        public static string ForSign(Dictionary<string, object> packet) =>
            SignSystem + "\n\nRISPOSTA:\n" + Json.Serialize(packet, true) + "\n\nSEGNO:";
    }
}
