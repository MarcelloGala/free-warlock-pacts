using System.Linq;
using FreeWarlockPacts.Core.Narration;
using FreeWarlockPacts.Core.Simulation;
using FreeWarlockPacts.Core.Util;
using FreeWarlockPacts.Game.Narration;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game
{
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
    public sealed class GameController : MonoBehaviour
    {
        [Tooltip("Seed del mondo. 0 = casuale.")]
        [SerializeField] private int seed;
        [Tooltip("Aggiornamenti dei pannelli al secondo.")]
        [SerializeField] private float uiRefreshRate = 5f;
        [SerializeField] private string ollamaModel = "llama3.1:8b";

        public Simulation Sim { get; private set; }
        public GameState S => Sim.State;
        public SwitchableNarrator Narrator { get; private set; }

        public int Speed { get; set; } = 1;
        public bool ManualPause { get; set; }
        public MainView View { get; private set; } = MainView.Mappa;
        public string ShopTab { get; private set; } = "patti";
        public string InnRegionId { get; private set; }
        public string SelectedHeroId { get; set; }

        private MainLayout _layout;
        private float _tickAccumulator;
        private float _refreshAccumulator;
        private bool _dirty = true;

        private void Awake()
        {
            NewGame(seed);
            BuildUi();
        }

        public void NewGame(int worldSeed)
        {
            var actualSeed = worldSeed != 0 ? worldSeed : Random.Range(1, int.MaxValue);
            var random = new SeededRandom(actualSeed);
            Narrator = new SwitchableNarrator(new TemplateNarrator(random), new OllamaNarrator(new TemplateNarrator(random)) { Model = ollamaModel });
            Sim = Simulation.NewGame(actualSeed, Narrator);
            Sim.PrayerAdded += _ => _dirty = true;
            View = MainView.Mappa;
            SelectedHeroId = null;
            Debug.Log($"[FWP] Nuovo mondo, seed {actualSeed}. Il tuo Lord: {S.Player.Name}.");
            if (_layout != null) _layout.Bind(this);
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

            // Font di sistema: così il testo si vede anche senza tema UI Toolkit nel progetto.
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                root.style.unityFont = font;
                root.style.unityFontDefinition = FontDefinition.FromFont(font);
            }

            _layout = new MainLayout(root);
            _layout.Bind(this);
        }

        private void Update()
        {
            if (Sim == null || _layout == null) return;

            S.Paused = ManualPause || View == MainView.Negozio || View == MainView.Locanda || _layout.ModalOpen;

            _tickAccumulator += Time.deltaTime * Speed;
            var ticks = 0;
            while (_tickAccumulator >= 1f && ticks < 8)
            {
                _tickAccumulator -= 1f;
                Sim.Tick();
                ticks++;
                _dirty = true;
            }
            if (_tickAccumulator > 4f) _tickAccumulator = 0f;

            // La compagnia osservata si è sciolta: torna alla mappa.
            if (View == MainView.Focus && S.FocusPartyId == null) ShowMap();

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
            Sim.Unfocus();
            View = MainView.Mappa;
            InnRegionId = null;
            _layout.ShowView(View);
            MarkDirty();
        }

        public void FocusParty(string partyId)
        {
            if (S.Party(partyId) == null) return;
            Sim.Focus(partyId);
            View = MainView.Focus;
            _layout.ShowView(View);
            MarkDirty();
        }

        public void ShowInn(string regionId)
        {
            Sim.Unfocus();
            InnRegionId = regionId;
            View = MainView.Locanda;
            _layout.ShowView(View);
            MarkDirty();
        }

        public void ShowShop(string tab)
        {
            Sim.Unfocus();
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

        /// <summary>Esegue un'azione del Lord e mostra l'eventuale errore.</summary>
        public void Act(System.Func<string> action)
        {
            var error = action();
            if (!string.IsNullOrEmpty(error)) _layout.Toast(error);
            MarkDirty();
        }

        public int OpenCrossingsForPlayer => S.Crossings.Count(c => !c.Resolved && !c.Opened && c.Involves(S.Player.Id));
    }
}
