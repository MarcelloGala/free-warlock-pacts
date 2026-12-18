using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Narration;
using UnityEngine;
#if FWP_LLMUNITY
using LLMUnity;
#endif

namespace FreeWarlockPacts.Game.Narration
{
    /// <summary>
    /// Narratore integrato: un modello linguistico piccolo che gira dentro il gioco (llama.cpp tramite
    /// il pacchetto "LLM for Unity"). Il file del modello (.gguf) sta in Assets/StreamingAssets e finisce
    /// nella build, quindi il giocatore non installa niente. Offline, nessuna API esterna.
    /// La simulazione decide i fatti; il modello scrive solo la prosa, partendo dal testo dei template.
    /// </summary>
    public sealed class LocalNarrator : INarrator
    {
        /// <summary>Il modello consigliato (Qwen 3.5 4B, licenza Apache 2.0). Il 2B è più leggero.</summary>
        public const string DefaultModel = "Qwen3.5-4B-Q4_K_M.gguf";
        /// <summary>Oltre questo numero di richieste in attesa gli eventi restano col template (le preghiere aspettano comunque).</summary>
        public const int MaxPendingEvents = 2;

        public enum Status { Spento, LibreriaMancante, ModelloMancante, Caricamento, Pronto, Errore }

        public Status State { get; private set; } = Status.Spento;
        public string ModelFile { get; private set; }
        public bool Generative => State == Status.Pronto;
        public int Pending => _pending;

        private int _pending;
        private Task _queue = Task.CompletedTask;

#if FWP_LLMUNITY
        private GameObject _host;
        private LLM _llm;
        private LLMAgent _agent;
#endif

        public string StatusText => State switch
        {
            Status.Spento => "spento",
            Status.LibreriaMancante => "manca il pacchetto LLM for Unity",
            Status.ModelloMancante => "manca il file del modello in StreamingAssets",
            Status.Caricamento => $"caricamento di {ModelFile}…",
            Status.Pronto => $"pronto ({ModelFile})",
            _ => "non è partito (vedi la Console)"
        };

        /// <summary>I modelli presenti nel gioco (file .gguf in StreamingAssets).</summary>
        public static List<string> AvailableModels()
        {
            var dir = Application.streamingAssetsPath;
            if (!Directory.Exists(dir)) return new List<string>();
            return Directory.GetFiles(dir, "*.gguf", SearchOption.TopDirectoryOnly).Select(Path.GetFileName).OrderBy(n => n).ToList();
        }

        /// <summary>Avvia il modello. Se il file preferito non c'è usa il primo .gguf trovato.</summary>
        public async void Start(string preferredModel)
        {
#if FWP_LLMUNITY
            if (State == Status.Caricamento || State == Status.Pronto) return;
            var models = AvailableModels();
            ModelFile = models.Contains(preferredModel) ? preferredModel : models.FirstOrDefault();
            if (ModelFile == null)
            {
                State = Status.ModelloMancante;
                return;
            }
            State = Status.Caricamento;
            try
            {
                _host = new GameObject("Narratore integrato");
                _host.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(_host);
                _llm = _host.AddComponent<LLM>();
                _llm.model = ModelFile;
                _llm.reasoning = false;     // niente "pensieri": solo la prosa
                _llm.contextSize = 4096;    // basta e avanza, e tiene bassa la memoria
                _llm.numGPULayers = 99;     // usa la scheda video se c'è, altrimenti la CPU
                _llm.parallelPrompts = 1;
                _llm.dontDestroyOnLoad = true;

                _agent = _host.AddComponent<LLMAgent>();
                _agent.llm = _llm;
                _agent.systemPrompt = Prompts.LocalSystem;
                _agent.temperature = 0.8f;
                _agent.numPredict = 160;
                _host.SetActive(true);

                await _llm.WaitUntilReady();
                State = _llm.failed ? Status.Errore : Status.Pronto;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FWP] Il narratore integrato non parte: " + ex.Message);
                State = Status.Errore;
            }
#else
            State = Status.LibreriaMancante;
            await Task.CompletedTask;
#endif
        }

        public void Stop()
        {
#if FWP_LLMUNITY
            if (_host != null) UnityEngine.Object.Destroy(_host);
            _host = null;
            _llm = null;
            _agent = null;
#endif
            State = Status.Spento;
        }

        public Task<string> NarrateEventAsync(GameEvent e) =>
            _pending >= MaxPendingEvents ? Task.FromResult<string>(null) : Ask(Prompts.ForEvent(e), 90);

        public Task<string> NarratePrayerAsync(Dictionary<string, object> packet) => Ask(Prompts.ForPrayer(packet), 160);

        public Task<string> NarrateSignAsync(Dictionary<string, object> packet) =>
            _pending >= MaxPendingEvents ? Task.FromResult<string>(null) : Ask(Prompts.ForSign(packet), 90);

        /// <summary>Una richiesta alla volta, in coda: il modello lavora su un testo per volta.</summary>
        private Task<string> Ask(string prompt, int maxTokens)
        {
            if (!Generative) return Task.FromResult<string>(null);
            _pending++;
            var tcs = new TaskCompletionSource<string>();
            _queue = _queue.ContinueWith(async _ =>
            {
                try { tcs.TrySetResult(Clean(await Generate(prompt, maxTokens))); }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FWP] Narratore integrato: " + ex.Message);
                    tcs.TrySetResult(null);
                }
                finally { _pending--; }
            }, TaskScheduler.FromCurrentSynchronizationContext()).Unwrap();
            return tcs.Task;
        }

        private async Task<string> Generate(string prompt, int maxTokens)
        {
#if FWP_LLMUNITY
            if (_agent == null) return null;
            _agent.numPredict = maxTokens;
            // Ogni testo è a sé: niente cronologia, così il modello non si confonde e non rallenta.
            return await _agent.Chat(prompt, null, null, false);
#else
            await Task.CompletedTask;
            return null;
#endif
        }

        private static readonly Regex Thinking = new Regex(@"<think>.*?</think>", RegexOptions.Singleline);

        private static string Clean(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = Thinking.Replace(text, "");
            text = text.Trim().Trim('"', '«', '»').Trim();
            return text.Length == 0 ? null : text;
        }
    }

    /// <summary>Sceglie a runtime tra template e narratore integrato, così si può cambiare dalle opzioni senza ricreare il mondo.</summary>
    public sealed class SwitchableNarrator : INarrator
    {
        public TemplateNarrator Template { get; }
        public LocalNarrator Local { get; }
        public bool UseLocal { get; set; }

        public SwitchableNarrator(TemplateNarrator template, LocalNarrator local)
        {
            Template = template;
            Local = local;
        }

        private bool LocalOn => UseLocal && Local.Generative;
        private INarrator Current => LocalOn ? Local : (INarrator)Template;

        public bool Generative => LocalOn;
        public Task<string> NarrateEventAsync(GameEvent e) => Current.NarrateEventAsync(e);
        public Task<string> NarratePrayerAsync(Dictionary<string, object> p) => Current.NarratePrayerAsync(p);
        public Task<string> NarrateSignAsync(Dictionary<string, object> p) => Current.NarrateSignAsync(p);
    }
}
