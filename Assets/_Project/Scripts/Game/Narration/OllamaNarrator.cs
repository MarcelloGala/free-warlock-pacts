using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Narration;
using UnityEngine;
using UnityEngine.Networking;

namespace FreeWarlockPacts.Game.Narration
{
    /// <summary>
    /// Narratore con LLM locale via Ollama (http://localhost:11434). Offline, nessuna API esterna.
    /// La simulazione decide i fatti; qui l'LLM scrive solo la prosa. Se Ollama non risponde, usa i template.
    /// Va chiamato dal thread principale di Unity (UnityWebRequest).
    /// </summary>
    public sealed class OllamaNarrator : INarrator
    {
        public string Url { get; set; } = "http://127.0.0.1:11434/api/generate";
        public string Model { get; set; } = "llama3.1:8b";
        public int TimeoutSeconds { get; set; } = 30;
        /// <summary>Oltre questo numero di richieste in coda si usano i template, per non restare indietro.</summary>
        public int MaxPending { get; set; } = 4;

        public bool LastCallFailed { get; private set; }
        public int Pending => _pending;

        private readonly TemplateNarrator _fallback;
        private int _pending;

        public OllamaNarrator(TemplateNarrator fallback) => _fallback = fallback;

        public async Task<string> NarrateEventAsync(GameEvent e)
        {
            var text = await Generate(Prompts.ForEvent(e), 90);
            return string.IsNullOrWhiteSpace(text) ? _fallback.NarrateEvent(e) : Clean(text);
        }

        public async Task<string> NarratePrayerAsync(Dictionary<string, object> packet)
        {
            var text = await Generate(Prompts.ForPrayer(packet), 160);
            return string.IsNullOrWhiteSpace(text) ? _fallback.NarratePrayer(packet) : Clean(text);
        }

        public async Task<string> NarrateSignAsync(Dictionary<string, object> packet)
        {
            var text = await Generate(Prompts.ForSign(packet), 90);
            return string.IsNullOrWhiteSpace(text) ? _fallback.NarrateSign(packet) : Clean(text);
        }

        private static string Clean(string text) => text.Trim().Trim('"', '«', '»').Trim();

        private async Task<string> Generate(string prompt, int maxTokens)
        {
            if (_pending >= MaxPending) return null;
            _pending++;
            try
            {
                var body = Json.Serialize(new Dictionary<string, object>
                {
                    ["model"] = Model,
                    ["prompt"] = prompt,
                    ["stream"] = false,
                    ["options"] = new Dictionary<string, object> { ["num_predict"] = maxTokens, ["temperature"] = 0.8 }
                });

                using (var request = new UnityWebRequest(Url, UnityWebRequest.kHttpVerbPOST))
                {
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.timeout = TimeoutSeconds;

                    var done = new TaskCompletionSource<bool>();
                    try
                    {
                        request.SendWebRequest().completed += _ => done.TrySetResult(true);
                    }
                    catch (System.InvalidOperationException ex)
                    {
                        // Es. "Insecure connection not allowed": vedi LEGGIMI, Player Settings > Allow downloads over HTTP.
                        if (!LastCallFailed) Debug.LogWarning("[FWP] Richiesta a Ollama bloccata: " + ex.Message);
                        LastCallFailed = true;
                        return null;
                    }
                    await done.Task;

                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        if (!LastCallFailed) Debug.LogWarning($"[FWP] Ollama non risponde ({request.error}): uso i template.");
                        LastCallFailed = true;
                        return null;
                    }
                    LastCallFailed = false;
                    return Json.ExtractString(request.downloadHandler.text, "response");
                }
            }
            finally
            {
                _pending--;
            }
        }
    }

    /// <summary>Sceglie a runtime tra template e LLM locale, così si può cambiare dal menu senza ricreare il mondo.</summary>
    public sealed class SwitchableNarrator : INarrator
    {
        public TemplateNarrator Template { get; }
        public OllamaNarrator Llm { get; }
        public bool UseLlm { get; set; }

        public SwitchableNarrator(TemplateNarrator template, OllamaNarrator llm)
        {
            Template = template;
            Llm = llm;
        }

        private INarrator Current => UseLlm ? Llm : (INarrator)Template;

        public Task<string> NarrateEventAsync(GameEvent e) => Current.NarrateEventAsync(e);
        public Task<string> NarratePrayerAsync(Dictionary<string, object> p) => Current.NarratePrayerAsync(p);
        public Task<string> NarrateSignAsync(Dictionary<string, object> p) => Current.NarrateSignAsync(p);
    }
}
