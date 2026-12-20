using FreeWarlockPacts.Game.Narration;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Layout D: finestra principale a sinistra (mappa / focus / locanda / negozio) con la barra del negozio sotto,
    /// eventi in alto a destra, il tuo Lord in basso a destra.
    /// </summary>
    public sealed class MainLayout
    {
        private readonly VisualElement _root;
        private readonly VisualElement _main;
        private readonly VisualElement _shopbar;
        private readonly Label _clock;
        private readonly Label _pausedTag;
        private readonly Button _pauseBtn;
        private readonly Button _speedBtn;
        private readonly Button _narratorBtn;
        private readonly Label _toast;
        private float _toastUntil;

        private readonly MapView _map;
        private readonly FocusView _focus;
        private readonly InnView _inn;
        private readonly ShopView _shop;
        private readonly NewsPanel _news;
        private readonly LordPanel _lord;
        private readonly PrayerDialog _prayer;
        private readonly LevelCardsView _cards;
        private readonly JudgmentDialog _judgment;
        private readonly CampfireDialog _campfire;
        private readonly HeroCard _heroCard;
        private readonly AltarPanel _altar;

        private GameController _game;

        public bool ModalOpen => _prayer.IsOpen || _judgment.IsOpen || _cards.IsOpen || _campfire.IsOpen;

        public MainLayout(VisualElement root)
        {
            _root = Ui.El("root", root);
            _root.style.flexGrow = 1;

            var left = Ui.El("col-left", _root);
            var right = Ui.El("col-right", _root);

            // Barra in alto: tempo e controlli.
            var top = Ui.El("panel topbar", left);
            _clock = Ui.Text("", "clock", top);
            _pausedTag = Ui.Text("mondo fermo", "paused-tag", top);
            Ui.El("spacer", top);
            Ui.Btn("Il mio warlock", () => _game.FollowMyWarlock(), "btn--gold", top);
            Ui.Btn("Mappa", () => _game.ShowMap(), null, top);
            _pauseBtn = Ui.Btn("Pausa", () => { _game.ManualPause = !_game.ManualPause; _game.MarkDirty(); }, null, top);
            _speedBtn = Ui.Btn("1x", () => { _game.OptSpeed = _game.Speed == 1 ? 2 : _game.Speed == 2 ? 4 : 1; _game.MarkDirty(); }, null, top);
            _narratorBtn = Ui.Btn("Narratore: template", () => { _game.OptUseLlm = !_game.Narrator.UseLocal; _game.MarkDirty(); }, null, top);
            Ui.Btn("Salva ed esci", () => _game.QuitToTitle(), "btn--bad", top);

            // Finestra principale.
            _main = Ui.El("panel main", left);
            _map = new MapView();
            _focus = new FocusView();
            _inn = new InnView();
            _shop = new ShopView();
            foreach (var v in new[] { _map.Root, _focus.Root, _inn.Root, _shop.Root })
            {
                v.AddToClassList("view");
                _main.Add(v);
            }
            _altar = new AltarPanel();
            _main.Add(_altar.Root);
            _heroCard = new HeroCard();
            _main.Add(_heroCard.Root);
            // Le carte delle salite di livello compaiono sopra la mappa.
            _cards = new LevelCardsView();
            _main.Add(_cards.Root);

            // Barra del negozio.
            _shopbar = Ui.El("panel shopbar", left);

            _news = new NewsPanel();
            right.Add(_news.Root);
            _lord = new LordPanel();
            right.Add(_lord.Root);

            _prayer = new PrayerDialog();
            _root.Add(_prayer.Root);
            _judgment = new JudgmentDialog();
            _root.Add(_judgment.Root);
            _campfire = new CampfireDialog();
            _root.Add(_campfire.Root);

            _toast = Ui.Text("", "panel", _root);
            _toast.style.position = Position.Absolute;
            _toast.style.left = 20;
            _toast.style.bottom = 80;
            _toast.style.color = Ui.Blood;
            Ui.SetVisible(_toast, false);
        }

        public void Bind(GameController game)
        {
            _game = game;
            _map.Bind(game);
            _focus.Bind(game);
            _inn.Bind(game);
            _shop.Bind(game);
            _news.Bind(game);
            _lord.Bind(game);
            _prayer.Bind(game);
            _cards.Bind(game);
            _judgment.Bind(game);
            _campfire.Bind(game);
            _heroCard.Bind(game);
            _altar.Bind(game);
            BuildShopbar();
            ShowView(game.View);
            Refresh();
        }

        private void BuildShopbar()
        {
            _shopbar.Clear();
            foreach (var (tab, label) in new[] { ("patti", "Patti"), ("benedizioni", "Benedizioni"), ("missioni", "Missioni"), ("evocazioni", "Evocazioni"), ("sigilli", "Sigilli"), ("opere", "Opere") })
            {
                var b = Ui.Btn(label, () => _game.ShowShop(tab), "shop-ico", _shopbar);
                b.name = "shop-" + tab;
            }
            Ui.El("spacer", _shopbar);
            var power = Ui.Text("", "power", _shopbar);
            power.name = "power";
        }

        public void ShowView(MainView view)
        {
            Ui.SetVisible(_map.Root, view == MainView.Mappa);
            Ui.SetVisible(_focus.Root, view == MainView.Focus);
            Ui.SetVisible(_inn.Root, view == MainView.Locanda);
            Ui.SetVisible(_shop.Root, view == MainView.Negozio);
            if (view == MainView.Negozio) _shop.Rebuild();
            if (view == MainView.Focus) _focus.Enter();
            if (view == MainView.Locanda) _inn.Enter();
        }

        public void OpenPrayer(string prayerId)
        {
            var p = _game.S.Altar.Find(prayerId);
            if (p != null && p.Type == FreeWarlockPacts.Core.Prayers.PrayerType.Crescita) _cards.Open(prayerId);
            else _prayer.Open(prayerId);
        }

        /// <summary>Chiama <paramref name="action"/> una sola volta, alla prossima chiusura della preghiera.</summary>
        public void OnPrayerClosedOnce(System.Action action)
        {
            void Handler()
            {
                _prayer.Closed -= Handler;
                _cards.Closed -= Handler;
                action();
            }
            _prayer.Closed += Handler;
            _cards.Closed += Handler;
        }

        public void SetVisible(bool visible) => Ui.SetVisible(_root, visible);

        public void Toast(string message)
        {
            _toast.text = message;
            Ui.SetVisible(_toast, true);
            _toastUntil = Time.unscaledTime + 3f;
        }

        public void Refresh()
        {
            var s = _game.S;
            var frozen = s.WorldFrozen;
            _clock.text = $"Era {s.Era} · {s.Calendar}";
            Ui.SetVisible(_pausedTag, frozen);
            _pausedTag.text = _prayer.IsOpen ? "mondo fermo: preghiera aperta" :
                _cards.IsOpen ? "mondo fermo: scelta di livello" :
                _game.View == MainView.Negozio ? "mondo fermo: negozio" :
                _game.View == MainView.Locanda ? "mondo fermo: locanda" :
                s.FocusPartyId != null ? "mondo fermo: osservi una compagnia" : "mondo fermo";
            _pauseBtn.text = _game.ManualPause ? "Riprendi" : "Pausa";
            _speedBtn.text = _game.Speed + "x";
            var local = _game.Narrator.Local;
            _narratorBtn.text = !_game.Narrator.UseLocal ? "Narratore: template"
                : local.State == LocalNarrator.Status.Pronto ? (local.Pending > 0 ? $"Narratore: scrive… ({local.Pending})" : "Narratore: integrato")
                : local.State == LocalNarrator.Status.Caricamento ? "Narratore: si sveglia…"
                : "Narratore: template (" + local.StatusText + ")";

            foreach (var b in _shopbar.Query<Button>().ToList())
                b.EnableInClassList("btn--on", _game.View == MainView.Negozio && b.name == "shop-" + _game.ShopTab);
            _shopbar.Q<Label>("power").text = $"{s.Player.Power} Potere";
            var bless = _shopbar.Q<Button>("shop-benedizioni");
            var offers = s.BoonOffers.Count(o => o.LordId == s.Player.Id);
            if (bless != null)
            {
                bless.text = offers > 0 ? $"Benedizioni ({offers}!)" : "Benedizioni";
                bless.EnableInClassList("btn--gold", offers > 0);
            }

            switch (_game.View)
            {
                case MainView.Mappa: _map.Refresh(); break;
                case MainView.Focus: _focus.Refresh(); break;
                case MainView.Locanda: _inn.Refresh(); break;
                case MainView.Negozio: _shop.Refresh(); break;
            }
            _news.Refresh();
            _lord.Refresh();
            _prayer.Refresh();
            _cards.Refresh();
            _judgment.Refresh(_prayer.IsOpen);
            _campfire.Refresh(_prayer.IsOpen || _judgment.IsOpen || _cards.IsOpen);
            _heroCard.Refresh();
            _altar.Refresh(_game.View == MainView.Mappa || _game.View == MainView.Focus);

            if (_toast.style.display == DisplayStyle.Flex && Time.unscaledTime > _toastUntil) Ui.SetVisible(_toast, false);
        }

        public void Animate()
        {
            if (_game.View == MainView.Mappa) _map.Animate();
            if (_game.View == MainView.Focus) _focus.Animate();
            if (_game.View == MainView.Locanda) _inn.Animate();
            _lord.Animate();
            _altar.Animate();
        }
    }
}
