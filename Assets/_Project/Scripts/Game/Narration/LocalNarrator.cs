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
        private bool _running;
        private long _seq;
        private readonly List<Request> _waiting = new List<Request>();

        /// <summary>Precedenze: prima ciò che hai a schermo, poi le preghiere, poi cronaca e segni.</summary>
        private const int PriorityScreen = 0, PriorityPrayer = 1, PriorityChronicle = 2;
        /// <summary>Righe di colore in attesa oltre le quali si rinuncia (si richiedono quando tornano a schermo).</summary>
        private const int MaxWaitingDescriptions = 6;

        private sealed class Request
        {
            public int Priority;
            public long Seq;
            public string Prompt;
            public int Tokens;
            public float Temperature;
            public TaskCompletionSource<string> Done;
        }

#if FWP_LLMUNITY
        private GameObject _host;
        private LLM _llm;
        private LLMAgent _agent;
        /// <summary>Secondi di attesa massima per il collegamento dell'agente, a modello già caricato.</summary>
        private const float AgentTimeout = 30f;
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
            GameObject host = null;
            try
            {
                host = _host = new GameObject("Narratore integrato");
                host.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(host);
                var llm = _llm = host.AddComponent<LLM>();
                // Non toccare llm.reasoning qui: il suo setter usa il servizio, che nasce solo all'avvio,
                // e darebbe una NullReferenceException. I "pensieri" sono già spenti di default.
                llm.model = ModelFile;
                llm.contextSize = 4096;    // basta e avanza, e tiene bassa la memoria
                llm.numGPULayers = 99;     // usa la scheda video se c'è, altrimenti la CPU
                llm.parallelPrompts = 1;
                llm.dontDestroyOnLoad = true;

                var agent = _agent = host.AddComponent<LLMAgent>();
                agent.llm = llm;
                agent.systemPrompt = Prompts.LocalSystem;
                agent.temperature = Temperature;
                agent.numPredict = 160;
                host.SetActive(true);

                while (!llm.started && !llm.failed)
                {
                    await Task.Yield();
                    if (_host != host) return;    // spento (o cambiato modello) durante il caricamento
                }
                if (llm.failed) throw new Exception("il modello non si è caricato (vedi gli errori sopra)");

                // L'agente si collega al modello qualche frame dopo: prima di allora non può rispondere.
                var limit = Time.realtimeSinceStartup + AgentTimeout;
                while (agent.llmAgent == null)
                {
                    if (Time.realtimeSinceStartup > limit) throw new Exception("l'agente non si è collegato al modello");
                    await Task.Yield();
                    if (_host != host) return;
                }
                State = Status.Pronto;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FWP] Il narratore integrato non parte: " + ex);
                if (_host != host) return;
                if (host != null) UnityEngine.Object.Destroy(host);
                _host = null;
                _llm = null;
                _agent = null;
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
            foreach (var r in _waiting) r.Done.TrySetResult(null);
            _pending -= _waiting.Count;
            _waiting.Clear();
            State = Status.Spento;
        }

        private int Waiting(int priority) => _waiting.Count(r => r.Priority == priority);

        public Task<string> NarrateEventAsync(GameEvent e) =>
            Waiting(PriorityChronicle) >= MaxPendingEvents ? Task.FromResult<string>(null) : Ask(Prompts.ForEvent(e), 90, PriorityChronicle);

        public Task<string> NarratePrayerAsync(Dictionary<string, object> packet) => Ask(Prompts.ForPrayer(packet), 160, PriorityPrayer);

        public Task<string> NarrateSignAsync(Dictionary<string, object> packet) =>
            Waiting(PriorityChronicle) >= MaxPendingEvents ? Task.FromResult<string>(null) : Ask(Prompts.ForSign(packet), 90, PriorityChronicle);

        public Task<string> DescribeAsync(Dictionary<string, object> packet) =>
            Waiting(PriorityScreen) >= MaxWaitingDescriptions ? Task.FromResult<string>(null) : Ask(Prompts.ForDescription(packet), 70, PriorityScreen);

        /// <summary>Quanto improvvisa il modello. Nelle chiacchiere meno: provato con Qwen 3.5 4B, sopra diventa poetico e perde il filo.</summary>
        private const float Temperature = 0.8f, ChatTemperature = 0.6f;

        /// <summary>Una chiacchiera per volta: se la precedente non è finita, si resta su quelle già scritte.</summary>
        public Task<string> ChatAsync(Dictionary<string, object> packet) =>
            Waiting(PriorityChronicle) >= MaxPendingEvents ? Task.FromResult<string>(null) : Ask(Prompts.ForChat(packet), 320, PriorityChronicle, ChatTemperature);

        /// <summary>Un testo alla volta; tra quelli in attesa passa prima quello con la precedenza più alta.</summary>
        private Task<string> Ask(string prompt, int maxTokens, int priority, float temperature = Temperature)
        {
            if (!Generative) return Task.FromResult<string>(null);
            _pending++;
            var request = new Request { Priority = priority, Seq = _seq++, Prompt = prompt, Tokens = maxTokens, Temperature = temperature, Done = new TaskCompletionSource<string>() };
            _waiting.Add(request);
            if (!_running) RunQueue();
            return request.Done.Task;
        }

        private async void RunQueue()
        {
            _running = true;
            try
            {
                while (_waiting.Count > 0 && Generative)
                {
                    var next = _waiting.OrderBy(r => r.Priority).ThenBy(r => r.Seq).First();
                    _waiting.Remove(next);
                    try { next.Done.TrySetResult(Clean(await Generate(next.Prompt, next.Tokens, next.Temperature))); }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[FWP] Narratore integrato: " + ex.Message);
                        next.Done.TrySetResult(null);
                    }
                    finally { _pending--; }
                }
            }
            finally { _running = false; }
        }

        private async Task<string> Generate(string prompt, int maxTokens, float temperature)
        {
#if FWP_LLMUNITY
            if (_agent == null) return null;
            _agent.numPredict = maxTokens;
            _agent.temperature = temperature;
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
        public Task<string> DescribeAsync(Dictionary<string, object> p) => Current.DescribeAsync(p);
        public Task<string> ChatAsync(Dictionary<string, object> p) => Current.ChatAsync(p);

        /// <summary>Cosa scrivere sul bottone che lo accende e lo spegne.</summary>
        public string Label => !UseLocal ? "Narratore: template"
            : Local.State == LocalNarrator.Status.Pronto ? (Local.Pending > 0 ? "Narratore: scrive…" : "Narratore: integrato")
            : Local.State == LocalNarrator.Status.Caricamento ? "Narratore: si sveglia…"
            : "Narratore: template (" + Local.StatusText + ")";
    }
}
