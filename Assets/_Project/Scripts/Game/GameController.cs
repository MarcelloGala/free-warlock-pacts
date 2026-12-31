using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Core.Prayers;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Game.Narration;
using FreeWarlockPacts.Game.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game
{
    /// <summary>Grafica delle scene di viaggio (Opzioni).</summary>
    public enum SceneQuality
    {
        Piatta,
        Bassa,
        Alta
    }

    public enum MainView
    {
        Mappa,
        Focus,
        Locanda,
        Negozio
    }

    /// <summary>
    /// Il ponte tra Unity e la simulazione: fa avanzare il mondo a ritmo lento (1 tick al secondo a 1x),
    /// mette in pausa quando serve e aggiorna la UI.
    /// </summary>
    /// <summary>In che schermata siamo: titolo, la Fase 1 (il gioco nuovo), oppure scelta del primo patto, introduzione e partita (il gioco vecchio).</summary>
    public enum Phase
    {
        Titolo,
        Scelta,
        Intro,
        Partita,
        Fase1
    }

    /// <summary>
    /// Il ponte tra Unity e la simulazione: schermata titolo e salvataggi, poi fa avanzare il mondo
    /// a ritmo lento (1 tick al secondo a 1x), mette in pausa quando serve e aggiorna la UI.
    /// </summary>
    public sealed class GameController : MonoBehaviour, IMapHost
    {
        [Tooltip("Seed del mondo per le nuove partite. 0 = casuale.")]
        [SerializeField] private int seed;
        [Tooltip("Aggiornamenti dei pannelli al secondo.")]
        [SerializeField] private float uiRefreshRate = 5f;

        public Session Session { get; private set; }
        public Simulation Sim => Session?.Sim;
        public GameState S => Sim?.State;
        public SwitchableNarrator Narrator { get; private set; }

        public Phase Phase { get; private set; } = Phase.Titolo;
        /// <summary>Slot di salvataggio della partita in corso (0..2).</summary>
        public int Slot { get; private set; } = -1;

        public int Speed { get; set; } = 1;
        public bool ManualPause { get; set; }
        public MainView View { get; private set; } = MainView.Mappa;
        public string ShopTab { get; private set; } = "patti";
        public string InnRegionId { get; private set; }
        /// <summary>Il mostro scelto nel selettore delle Evocazioni (indice in SummonKind.All).</summary>
        public int SummonChoice { get; set; }
        public string SelectedHeroId { get; set; }

        private MainLayout _layout;
        private Screens _screens;
        private PhaseOneGame _phaseOne;
        private float _tickAccumulator;
        private float _refreshAccumulator;
        private bool _dirty = true;
        private int _lastSavedDay;
        private string _autoFollowed;

        // ---------------------------------------------------------------- opzioni (PlayerPrefs)

        /// <summary>Narratore integrato acceso (di default sì: se il modello non c'è si resta sui template).</summary>
        public bool OptUseLlm
        {
            get => PlayerPrefs.GetInt("fwp.narratore", 1) == 1;
            set
            {
                PlayerPrefs.SetInt("fwp.narratore", value ? 1 : 0);
                Narrator.UseLocal = value;
                if (value) Narrator.Local.Start(OptModel);
                else Narrator.Local.Stop();
            }
        }

        /// <summary>Il file .gguf da usare, tra quelli in StreamingAssets.</summary>
        public string OptModel
        {
            get => PlayerPrefs.GetString("fwp.modello", LocalNarrator.DefaultModel);
            set
            {
                if (value == OptModel) return;
                PlayerPrefs.SetString("fwp.modello", value);
                if (!OptUseLlm) return;
                Narrator.Local.Stop();
                Narrator.Local.Start(value);
            }
        }

        /// <summary>Come disegnare le scene di viaggio: 3D con tutti gli effetti, 3D leggero o il disegno piatto di prima.</summary>
        public SceneQuality OptScenes
        {
            get => (SceneQuality)PlayerPrefs.GetInt("fwp.scene", (int)SceneQuality.Alta);
            set => PlayerPrefs.SetInt("fwp.scene", (int)value);
        }

        /// <summary>IN PROVA: di notte si vede chi dorme nei paesi, e si entra nei suoi sogni. Il resto del gioco non cambia.</summary>
        public bool OptDreams
        {
            get => PlayerPrefs.GetInt("fwp.sogni", 1) == 1;
            set => PlayerPrefs.SetInt("fwp.sogni", value ? 1 : 0);
        }

        public int OptSpeed
        {
            get => PlayerPrefs.GetInt("fwp.speed", 1);
            set { PlayerPrefs.SetInt("fwp.speed", value); Speed = value; }
        }

        private void Awake()
        {
            SmoothFrames();
            LoadBalance();
            var random = new SeededRandom(Random.Range(1, int.MaxValue));
            Narrator = new SwitchableNarrator(new TemplateNarrator(random), new LocalNarrator());
            Narrator.UseLocal = OptUseLlm;
            Speed = OptSpeed;
            BuildUi();
            ShowTitle();
        }

        /// <summary>Fotogrammi a ritmo regolare: uno per ogni aggiornamento dello schermo, e la memoria si ripulisce a pezzetti più corti.</summary>
        private static void SmoothFrames()
        {
            UnityEngine.Scripting.GarbageCollector.incrementalTimeSliceNanoseconds = 1_000_000;
#if UNITY_EDITOR
            // Nell'editor il sincronismo verticale lo decide la finestra Game (di base spento): senza un tetto si fanno centinaia di fotogrammi inutili
            // e la memoria si riempie prima.
            var hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            if (hz >= 30) Application.targetFrameRate = hz < 100 ? hz * 2 : hz;
#else
            QualitySettings.vSyncCount = 1;
#endif
        }

        // ---------------------------------------------------------------- titolo, slot, salvataggi

        public void ShowTitle()
        {
            Phase = Phase.Titolo;
            _screens.ShowTitle();
        }

        // ---------------------------------------------------------------- Fase 1

        /// <summary>Comincia la Fase 1 dal bozzolo. Non tocca gli slot: ci salva solo il giocatore.</summary>
        public bool NewPhaseOne() => NewOne(PhaseOneState.New(NewSeed));

        /// <summary>Una partita nuova che comincia dopo il primo voto (<see cref="Tutorial"/>).</summary>
        public bool NewPhaseOneAfterTutorial() => NewOne(Tutorial.After(NewSeed));

        private bool NewOne(PhaseOneState state)
        {
            state.world.speed = OptSpeed;
            return OpenPhaseOne(state);
        }

        private int NewSeed => seed != 0 ? seed : Random.Range(1, int.MaxValue);

        /// <summary>Falso se la scena 3D non si può mostrare. Il mondo vecchio non gira: niente simulazione, preghiere o rivali.</summary>
        private bool OpenPhaseOne(PhaseOneState state)
        {
            if (!_phaseOne.Open(state)) return false;
            Session = null;
            Slot = -1;
            WakeNarrator();
            _layout.SetVisible(false);
            _screens.Hide();
            Phase = Phase.Fase1;
            return true;
        }

        /// <summary>Scrive la Fase 1 in uno slot, o nel posto automatico.</summary>
        public bool SavePhaseOne(int slot = SaveSlots.Auto)
        {
            if (!_phaseOne.Playing) return false;
            try
            {
                SaveSlots.Save(slot, _phaseOne.Main);
                // Lo slot poteva essere del gioco vecchio: i suoi testi non servono più.
                if (slot != SaveSlots.Auto) TextCacheStore.Delete(slot);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FWP] Salvataggio non riuscito: " + e.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------- gioco vecchio

        private void WakeNarrator()
        {
            if (OptUseLlm) Narrator.Local.Start(OptModel);
        }

        /// <summary>Nuova partita del gioco vecchio nello slot (sovrascrive). Si passa alla scelta del primo patto.</summary>
        public void NewGame(int slot)
        {
            WakeNarrator();
            Slot = slot;
            var actualSeed = seed != 0 ? seed : Random.Range(1, int.MaxValue);
            // La mappa del mondo se c'è (Resources/Map/world.json), altrimenti quella di prova.
            var map = WorldAssets.CreateMap(WorldAssets.WorldId);
            var setup = new SessionSetup { seed = actualSeed, mode = SessionSetup.ModeStory, world = map != null ? WorldAssets.WorldId : "" };
            Session = Session.Create(setup, Narrator, map);
            AfterSessionLoaded();
            Save();
            Debug.Log($"[FWP] Nuova partita nello slot {slot + 1}, seed {actualSeed}. Rivali: {string.Join(", ", S.Rivals.Select(l => l.Name))}.");
            Phase = Phase.Scelta;
            _screens.ShowSelect();
        }

        /// <summary>Riprende lo slot: rigioca il registro dei comandi (con il narratore a template, per non intasare il modello).</summary>
        public bool Continue(int slot)
        {
            var data = SaveSlots.Load(slot);
            if (data == null || !data.Playable) return false;
            if (data.IsPhaseOne) return OpenPhaseOne(data.phaseOne);
            var map = WorldAssets.CreateMap(data.setup.world);
            if (!string.IsNullOrEmpty(data.setup.world) && map == null)
            {
                Debug.LogWarning($"[FWP] Lo slot {slot + 1} usa la mappa '{data.setup.world}', che non è nel progetto.");
                return false;
            }
            WakeNarrator();
            Slot = slot;
            var started = System.Diagnostics.Stopwatch.StartNew();
            Session = Session.Restore(data.setup, data.log, data.steps, new TemplateNarrator(new SeededRandom(data.setup.seed)), map);
            Sim.Narrator = Narrator;
            AfterSessionLoaded();
            Debug.Log($"[FWP] Slot {slot + 1} caricato: {data.log.Count} comandi, {data.steps} tick rigiocati in {started.ElapsedMilliseconds} ms.");
            if (!Session.Started)
            {
                Phase = Phase.Scelta;
                _screens.ShowSelect();
                return true;
            }
            StartPlaying();
            return true;
        }

        public void Save()
        {
            if (Phase == Phase.Fase1)
            {
                SavePhaseOne();
                return;
            }
            if (Session == null || Slot < 0) return;
            try
            {
                SaveSlots.Save(Slot, Session);
                TextCacheStore.Save(Slot, Sim.Texts);
                _lastSavedDay = S.Day;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[FWP] Salvataggio non riuscito: " + e.Message);
                _layout?.Toast("Salvataggio non riuscito: " + e.Message);
            }
        }

        private bool _leaveUnsaved;

        /// <summary>Salva prima di uscire. Falso se non ci riesce: la Fase 1 resta aperta e lo dice; chi riprova esce lo stesso.</summary>
        private bool SaveToLeave()
        {
            if (Phase != Phase.Fase1)
            {
                Save();
                return true;
            }
            var leave = SavePhaseOne() || _leaveUnsaved;
            _leaveUnsaved = !leave;
            if (!leave) _phaseOne.Warn("Salvataggio non riuscito. Premi di nuovo per uscire senza salvare.");
            return leave;
        }

        /// <summary>Salva e torna alla schermata titolo.</summary>
        public void QuitToTitle()
        {
            if (!SaveToLeave()) return;
            ManualPause = false;
            Session = null;
            _phaseOne.Close();
            _layout.SetVisible(false);
            ShowTitle();
        }

        /// <summary>Salva e chiude il gioco (nell'editor di Unity ferma Play).</summary>
        public void QuitGame()
        {
            if (!SaveToLeave()) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnApplicationQuit() => Save();

        /// <summary>L'ultima scelta di livello già mostrata: se la chiudi con "Più tardi" non si riapre da sola.</summary>
        private string _dismissedChoice;
        private int _lastTextRevision;

        private void AfterSessionLoaded()
        {
            Sim.PrayerAdded += _ => _dirty = true;
            TextCacheStore.Load(Slot, Sim.Texts);
            View = MainView.Mappa;
            SelectedHeroId = null;
            InnRegionId = null;
            ManualPause = false;
            _lastSavedDay = S.Day;
            _layout.Bind(this);
        }

        // ---------------------------------------------------------------- Racconto: primo patto e introduzione

        public void ChooseCandidate(int index)
        {
            if (Session == null || Session.Started) return;
            Session.ChooseCandidate(index);
            Save();
            Phase = Phase.Intro;
            _layout.SetVisible(true);
            _screens.ShowIntro();
        }

        /// <summary>Ultimo passo dell'introduzione: la prima preghiera. Quando si chiude, si segue il tuo warlock.</summary>
        public void OpenFirstPrayer()
        {
            _screens.Hide();
            var prayer = Session.FirstPrayer;
            if (prayer == null || S.Altar.Find(prayer.Id) == null)
            {
                StartPlaying();
                return;
            }
            _layout.OnPrayerClosedOnce(StartPlaying);
            _layout.OpenPrayer(prayer.Id);
        }

        /// <summary>I numeri del bilanciamento: Resources/balance.json, se c'è (si cambia senza toccare il codice).</summary>
        private static void LoadBalance()
        {
            var file = Resources.Load<TextAsset>("balance");
            if (file == null) return;
            try
            {
                var b = new Balance();
                JsonUtility.FromJsonOverwrite(file.text, b);
                Balance.Current = b;
            }
            catch (System.Exception e) { Debug.LogWarning("[FWP] balance.json illeggibile, uso i valori di partenza: " + e.Message); }
        }

        private void StartPlaying()
        {
            Phase = Phase.Partita;
            _autoFollowed = Sim.PlayerWarlock?.PartyId;
            _screens.Hide();
            _layout.SetVisible(true);
            Save();
            FollowMyWarlock();
        }

        /// <summary>Salta dal tuo warlock principale (quello di livello più alto).</summary>
        public void FollowMyWarlock()
        {
            var hero = Sim.PlayerWarlock;
            if (hero == null)
            {
                ShowShop("patti");
                _layout.Toast("Non hai più un warlock: offri un nuovo patto.");
                return;
            }
            GoToHero(hero.Id);
        }

        private void BuildUi()
        {
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.clearColor = true;
            panel.colorClearValue = new Color(0.08f, 0.07f, 0.11f);

            // Tema di default di Unity (scrollbar, campi di testo); i nostri stili vanno sopra.
            var theme = Resources.Load<ThemeStyleSheet>("UI/FwpTheme");
            if (theme != null) panel.themeStyleSheet = theme;

            var doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = panel;

            var root = doc.rootVisualElement;
            var sheet = Resources.Load<StyleSheet>("UI/FwpStyles");
            if (sheet != null) root.styleSheets.Add(sheet);
            else Debug.LogWarning("[FWP] Foglio di stile UI/FwpStyles non trovato in Resources.");
            // Sfondi pixel art (PixelLab) sopra gli stili piatti: generati da tools/ui/costruisci_uss.py.
            var pixel = Resources.Load<StyleSheet>("UI/FwpPixel");
            if (pixel != null) root.styleSheets.Add(pixel);

            // Caratteri del gioco (Cinzel per i titoli, Crimson Pro per i testi): generati da tools/ui/costruisci_font.py.
            var fonts = Resources.Load<StyleSheet>("UI/FwpFonts");
            if (fonts != null) root.styleSheets.Add(fonts);
            var menus = Resources.Load<StyleSheet>("UI/FwpMenu");
            if (menus != null) root.styleSheets.Add(menus);

            // Testo normale in Crimson Pro; se manca, il font di sistema così il testo si vede comunque.
            var font = Resources.Load<Font>("Fonts/CrimsonPro-Regular");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                root.style.unityFont = font;
                root.style.unityFontDefinition = FontDefinition.FromFont(font);
            }

            _layout = new MainLayout(root);
            _layout.SetVisible(false);
            _phaseOne = gameObject.AddComponent<PhaseOneGame>();
            _phaseOne.Bind(this, root);
            _screens = new Screens(root, this);
        }

        private void Update()
        {
            if (_layout == null) return;
            _screens.Animate();
            if (Sim == null || (Phase != Phase.Partita && Phase != Phase.Intro)) return;

            // Durante l'introduzione il mondo aspetta.
            S.Paused = Phase == Phase.Intro || ManualPause || View == MainView.Negozio || View == MainView.Locanda || _layout.ModalOpen;

            // La battaglia osservata in automatico va un po' più piano, così si seguono le mosse.
            var focused = S.FocusPartyId != null ? S.Party(S.FocusPartyId) : null;
            var rate = focused != null && focused.State == PartyState.Battaglia && S.AutoBattle ? 0.65f : 1f;
            _tickAccumulator += Time.deltaTime * Speed * rate;
            var ticks = 0;
            while (_tickAccumulator >= 1f && ticks < 8)
            {
                _tickAccumulator -= 1f;
                Sim.Tick();
                ticks++;
                _dirty = true;
            }
            if (_tickAccumulator > 4f) _tickAccumulator = 0f;

            if (S.Day != _lastSavedDay) Save(); // salvataggio automatico ogni giorno

            // La compagnia osservata si è sciolta: torna alla mappa.
            if (View == MainView.Focus && S.FocusPartyId == null) ShowMap();

            // Salita di livello del tuo warlock: le 3 carte compaiono sulla mappa (dopo l'eventuale battaglia).
            if (Phase == Phase.Partita && !_layout.ModalOpen && (View == MainView.Mappa || View == MainView.Focus))
            {
                var choice = S.Altar.Open.FirstOrDefault(p => p.Type == FreeWarlockPacts.Core.Prayers.PrayerType.Crescita
                                                              && S.Hero(p.HeroId)?.Pact?.LordId == S.Player.Id
                                                              && S.Party(S.Hero(p.HeroId)?.PartyId)?.State != PartyState.Battaglia
                                                              && p.Id != _dismissedChoice);
                if (choice != null)
                {
                    _dismissedChoice = choice.Id;
                    if (View != MainView.Mappa) ShowMap();
                    _layout.OpenPrayer(choice.Id);
                }
            }

            // Racconto: quando il tuo warlock riparte con una nuova compagnia, la segui.
            var mine = Phase == Phase.Partita && S.Story ? Sim.PlayerWarlock : null;
            if (mine?.PartyId != null && mine.PartyId != _autoFollowed && View == MainView.Mappa && !_layout.ModalOpen)
            {
                _autoFollowed = mine.PartyId;
                FocusParty(mine.PartyId);
            }

            // Il narratore ha riscritto o aggiunto testi: la UI si aggiorna.
            if (Sim.TextRevision != _lastTextRevision)
            {
                _lastTextRevision = Sim.TextRevision;
                _dirty = true;
            }

            _refreshAccumulator += Time.unscaledDeltaTime;
            if (_dirty && _refreshAccumulator >= 1f / uiRefreshRate)
            {
                _refreshAccumulator = 0f;
                _dirty = false;
                _layout.Refresh();
            }
            _layout.Animate();
        }

        public void MarkDirty() => _dirty = true;

        // ---------------------------------------------------------------- navigazione

        public void ShowMap()
        {
            Do(Command.Unfocus());
            View = MainView.Mappa;
            InnRegionId = null;
            _layout.ShowView(View);
            MarkDirty();
        }

        public void FocusParty(string partyId)
        {
            if (S.Party(partyId) == null) return;
            Do(Command.Focus(partyId));
            View = MainView.Focus;
            _layout.ShowView(View);
            MarkDirty();
        }

        public IEnumerable<string> Owned => S.Map.Regions.Where(r => r.OwnerLordId == S.Player.Id).Select(r => r.Id);
        public Color? ThreadOf(string partyId) => null;
        public string DangerText(Core.World.Region r) => $"pericolo {r.Threat}";

        public void ShowInn(string regionId)
        {
            Do(Command.Unfocus());
            InnRegionId = regionId;
            View = MainView.Locanda;
            _layout.ShowView(View);
            MarkDirty();
        }

        public void ShowShop(string tab)
        {
            Do(Command.Unfocus());
            ShopTab = tab;
            View = MainView.Negozio;
            _layout.ShowView(View);
            MarkDirty();
        }

        /// <summary>Salta dal personaggio: segue la sua compagnia se è in missione, altrimenti apre la locanda dove si trova.</summary>
        public void GoToHero(string heroId)
        {
            var h = S.Hero(heroId);
            if (h == null || !h.Alive) return;
            if (h.PartyId != null && S.Party(h.PartyId) != null) FocusParty(h.PartyId);
            else if (h.RegionId != null) ShowInn(h.RegionId);
            SelectHero(heroId);
        }

        public void OpenPrayer(string prayerId) => _layout.OpenPrayer(prayerId);

        public void SelectHero(string heroId)
        {
            SelectedHeroId = heroId;
            MarkDirty();
        }

        /// <summary>Esegue un comando del giocatore (registrato nel salvataggio). Ritorna l'errore, o null.</summary>
        public string Do(Command command)
        {
            if (Session == null) return "Nessuna partita.";
            // Lo sfocus a vuoto non serve registrarlo.
            if (command.kind == "unfocus" && S.FocusPartyId == null) return null;
            var error = Session.Do(command);
            MarkDirty();
            return error;
        }

        public void Toast(string message) => _layout.Toast(message);

        /// <summary>Come <see cref="Do"/>, ma mostra l'errore. Ritorna true se è andato a buon fine.</summary>
        public bool Act(Command command)
        {
            var error = Do(command);
            if (!string.IsNullOrEmpty(error)) _layout.Toast(error);
            return string.IsNullOrEmpty(error);
        }

        public int OpenCrossingsForPlayer => S.Crossings.Count(c => !c.Resolved && !c.Opened && c.Involves(S.Player.Id));
    }
}
