using System;
using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Il banco di una bottega mentre qualcuno compra: si guarda soltanto, le monete sono sue. Il tempo intanto va avanti.</summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>Una cosa sul banco: la casella, il prezzo e cosa ne pensa chi compra.</summary>
        public sealed class Ware
        {
            public Cell Cell;
            public string Name, Price, Why;
            /// <summary>Più di zero = bene, meno = male, zero = né l'uno né l'altro.</summary>
            public int Sign;
            public bool Dear, Eyed;
        }

        public sealed class ShopPage
        {
            public string Who, Mood, Coins, Aside, Also;
            /// <summary>Quello che si consuma: una riga l'uno, e sotto <see cref="Also"/>.</summary>
            public List<(string Icon, string Text, string Status, int Sign)> Supplies = new List<(string, string, string, int)>();
            public List<Ware> Wares = new List<Ware>();
            public Pair Pair;
        }

        private const int WaresInRow = 3;
        private const float ShopCell = 145;

        private VisualElement _shop;
        private Button _shopButton;

        /// <summary>Toccata una cosa sul banco, per posto; chiuso o riaperto il banco.</summary>
        public event Action<int> WareTapped;
        public event Action ShopToggled;

        private void BuildShop()
        {
            _shopButton = Ui.Btn("Guarda il banco", () => ShopToggled?.Invoke(), "f1-btn f1-shop-open", Root);
            _shop = new PixelFrame("finestra", 2, "f1-shop", Root);
            Ui.SetVisible(_shop, false);
            Ui.SetVisible(_shopButton, false);
        }

        /// <summary>Mostra il banco; con null resta solo il bottone per riaprirlo, se c'è qualcuno che compra.</summary>
        public void Shop(ShopPage p, bool someone = false)
        {
            Ui.SetVisible(_shop, p != null);
            Ui.SetVisible(_shopButton, p == null && someone);
            // Il consiglio in basso finirebbe sotto il banco.
            _townVoice.style.visibility = p != null ? Visibility.Hidden : Visibility.Visible;
            if (p == null) return;
            _shop.Clear();
            var head = Ui.El("f1-row f1-shop-head", _shop);
            Portraits.Face(new PixelCrop("f1-shop-face", head), p.Who);
            var names = Ui.El("f1-shop-names", head);
            Ui.Text(Cast.Name(p.Who), "f1-title", names);
            Ui.Text(p.Mood, "f1-small", names);
            var purse = Ui.El("f1-shop-purse", head);
            var coins = Ui.El("f1-row f1-shop-coins", purse);
            new PixelIcon(IconPixels, IconPixels, "f1-bag-coin", coins).With("icone/monete-oro");
            Ui.Text(p.Coins, "f1-bag-coins f1-shop-sum", coins);
            Ui.Text(p.Aside, "f1-small", purse);

            foreach (var (icon, text, status, sign) in p.Supplies)
            {
                var row = Ui.El("f1-row f1-shop-supply", _shop);
                new PixelIcon(IconPixels, IconPixels, "f1-shop-supply-icon", row).With("icone/" + icon);
                var texts = Ui.El("f1-shop-texts", row);
                Ui.Text(text, "f1-item f1-shop-line", texts);
                if (p.Also != null) Ui.Text(p.Also, "f1-small f1-shop-line", texts);
                Ui.El("spacer", row);
                Ui.Text(status, "f1-item f1-shop-status " + Tone(sign), row);
            }

            var side = PixelIcon.Snap(Root, CellPixels, ShopCell);
            var grid = Ui.El("f1-shop-grid", _shop);
            for (var i = 0; i < p.Wares.Count; i++)
            {
                var (w, at) = (p.Wares[i], i);
                var one = Ui.El("f1-shop-ware" + (w.Eyed ? " f1-shop-ware--eyed" : ""), grid);
                one.style.width = Length.Percent(100f / WaresInRow);
                one.RegisterCallback<PointerUpEvent>(_ => WareTapped?.Invoke(at));
                var cell = AddCell(w.Cell, side, one);
                if (w.Price != null) Ignored(Ui.Text(w.Price, "f1-shop-price" + (w.Dear ? " f1-bag-bad" : ""), cell));
                Ui.Text(w.Name, "f1-shop-name", one);
                Ui.Text(w.Why, "f1-shop-why " + (w.Eyed && w.Sign >= 0 ? "f1-gold" : Tone(w.Sign)), one);
            }

            var card = new PixelFrame("scheda", 2, "f1-shop-card", _shop);
            if (p.Pair != null)
            {
                AddPair(p.Pair, Ui.El("f1-row f1-shop-pair", card));
                Ui.Text(p.Pair.Foot, "f1-item f1-shop-foot", card);
            }
            Ui.Btn("Torna a guardare la bottega", () => ShopToggled?.Invoke(), "f1-btn f1-shop-close", _shop).focusable = false;

            static string Tone(int sign) => sign > 0 ? "f1-bag-good" : sign < 0 ? "f1-bag-bad" : "f1-dim";
        }
    }
}
