using System;
using System.Collections.Generic;
using FreeWarlockPacts.Game.UI;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Le altre due pagine della scheda di Gormash, il nido dei ragni e il rito, e la schermata in cui si sceglie a chi scrivere.</summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>Un ragno, o un uovo, come si legge nel nido.</summary>
        public sealed class ScoutRow
        {
            public string Name, Doing, Story;
            /// <summary>È pronto a partire, e si sta scegliendo dove mandarlo.</summary>
            public bool Ready, Picked;
        }

        /// <summary>Un nido, con chi ci abita e perché non ci si può deporre (null = si può).</summary>
        public sealed class NestRow
        {
            public string Id, Name, WhyNot;
            /// <summary>I soldati di qui, e perché non se ne può deporre un altro. Null finché non c'è il covo.</summary>
            public string Soldiers, SoldierWhyNot;
            public List<ScoutRow> Scouts = new List<ScoutRow>();
        }

        /// <summary>Uno a cui si può scrivere.</summary>
        public sealed class LetterCard
        {
            public string Id, Name, Trade, Where, Manners, Skill, Wish;
        }

        /// <summary>Le pagine della scheda di Gormash.</summary>
        public const string WorksPage = "opere", NestPage = "nido", RitePage = "rito";

        /// <summary>Scelta una pagina della scheda; toccato "Evocazioni" nella barra.</summary>
        public event Action<string> CityPageAsked;
        public event Action SummonsAsked;
        /// <summary>Deporre un uovo nel nido; scegliere un ragno; mandare quello scelto.</summary>
        public event Action<string> EggAsked, ScoutPicked, ScoutSent;
        public event Action RiteAsked, LetterAsked;
        /// <summary>Scritto il nome sulla lettera.</summary>
        public event Action<string> LetterSent;

        private readonly List<Button> _cityTabs = new List<Button>();
        private VisualElement _letters;

        private void BuildCityTabs(VisualElement parent)
        {
            var row = Ui.El("f1-row", parent);
            foreach (var (id, label) in new[] { (WorksPage, "Opere"), (NestPage, "Nido"), (RitePage, "Rito") })
            {
                var b = Ui.Btn(label, () => CityPageAsked?.Invoke(id), "btn--small", row);
                b.name = "pagina-" + id;
                b.focusable = false;
                _cityTabs.Add(b);
            }
        }

        /// <summary>Il titolo della scheda, la pagina accesa, e quello che c'è dentro.</summary>
        private void CityPage(string name, string summary, string page, Action<VisualElement> build)
        {
            PlaceCard(null, null);
            Ui.SetVisible(_cityCard, true);
            if (_cityName.text != name) _cityName.text = name;
            if (_citySummary.text != summary) _citySummary.text = summary;
            foreach (var b in _cityTabs) b.EnableInClassList("btn--on", b.name == "pagina-" + page);
            Ui.Rebuild(_cityPage.contentContainer, build);
        }

        private static void Small(string label, string name, Action go, VisualElement parent, string classes = "", bool on = true)
        {
            var b = Ui.Btn(label, go, "btn--small " + classes, parent);
            b.name = name;
            b.focusable = false;
            b.SetEnabled(on);
        }

        public void ShowNests(string name, string summary, int cost, IReadOnlyList<NestRow> nests, IReadOnlyList<(string id, string label)> goals, ArmyRow army) => CityPage(name, summary, NestPage, page =>
        {
            Ui.Text("Un ragno ricognitore ascolta per due giorni in una città o in un paesino, e racconta quello che sente.", "f1-card-text", page);
            foreach (var n in nests)
            {
                var row = Ui.El("f1-work", page);
                var head = Ui.El("f1-card-top", row);
                Ui.Text(n.Name, "f1-btn-name f1-gold", head);
                if (n.WhyNot == null) Small($"Deponi un uovo · {cost} Potere", "uovo-" + n.Id, () => EggAsked?.Invoke(n.Id), head, "btn--gold");
                else Ui.Text(n.WhyNot, "f1-small", head);
                foreach (var x in n.Scouts)
                {
                    var line = Ui.El("f1-card-top", row);
                    Portraits.Whole(new PixelCrop("f1-scout-face", line), "ragno");
                    Ui.Text($"<b>{x.Name}</b>  {x.Doing}", "f1-card-text f1-scout-doing", line);
                    if (x.Ready) Small(x.Picked ? "Lascialo stare" : "Mandalo", "ragno-" + x.Name, () => ScoutPicked?.Invoke(x.Name), line);
                    if (x.Picked)
                        {
                        var where = Ui.El("f1-row f1-goals", row);
                        foreach (var (id, label) in goals) Small(label, "ascolta-" + id, () => ScoutSent?.Invoke(id), where, "f1-city-goal");
                    }
                    else if (!string.IsNullOrEmpty(x.Story)) Ui.Text("Ha sentito: " + x.Story + ".", "f1-small f1-wrap", row);
                }
                if (army != null) ShowSoldiers(n, army.Cost, row);
            }
            if (army != null) ShowArmy(army, page);
        });

        /// <param name="whyNot">Perché non si può cominciare; null = si può.</param>
        /// <param name="choosing">Il rito è finito, e manca il nome.</param>
        public void ShowRite(string name, string summary, int cost, string status, string whyNot, bool choosing, IReadOnlyList<string> met) => CityPage(name, summary, RitePage, page =>
        {
            var row = Ui.El("f1-work", page);
            var head = Ui.El("f1-card-top", row);
            Ui.Text("Il rito del nuovo patto", "f1-btn-name f1-gold", head);
            if (choosing) Small("Scegli a chi scrivere", "scegli", () => LetterAsked?.Invoke(), head, "btn--gold");
            else if (whyNot == null) Small($"Comincia · {cost} Potere", "comincia", () => RiteAsked?.Invoke(), head, "btn--gold");
            Ui.Text(status, "f1-card-text", row);
            if (whyNot != null && whyNot != status && !choosing) Ui.Text(whyNot, "f1-small f1-wrap", row);
            if (met.Count == 0) return;
            Ui.Text("Chi hanno incontrato", "f1-btn-name f1-gold f1-city-caravan", page);
            foreach (var m in met) Ui.Text(m, "f1-card-text", page);
        });

        // ---------------------------------------------------------------- a chi scrivere

        private void BuildLetters() => _letters = Ui.El("f1-fill f1-veil f1-center", Root);

        public bool ChoosingLetter => _letters.style.display == DisplayStyle.Flex;

        /// <summary>Le persone incontrate, una accanto all'altra. Sotto il tempo va avanti: si può chiudere e riaprire dalla scheda di Gormash.</summary>
        public void ShowLetters(IReadOnlyList<LetterCard> cards)
        {
            _letters.Clear();
            var box = Ui.El("f1-panel f1-letters", _letters);
            Ui.Text("A chi scrivi?", "f1-title", box);
            Ui.Text("La lettera parte subito con una carovana. La notte in cui arriva, chi la legge si addormenta, e tu lo aspetti nel sogno.", "f1-always", box);
            var row = Ui.El("f1-letter-row", box);
            foreach (var c in cards)
            {
                var card = Ui.El("f1-letter", row);
                Portraits.Bust(new PixelCrop("f1-letter-face", card), c.Id, false, true);
                Ui.Text(c.Name, "f1-subtitle", card);
                Ui.Text(c.Trade, "f1-btn-name f1-gold", card);
                Ui.Text(c.Where, "f1-small f1-wrap", card);
                foreach (var text in new[] { c.Manners, c.Skill, c.Wish }) Ui.Text(text, "f1-card-text f1-letter-text", card);
                Ui.El("spacer", card);
                var send = Ui.Btn("Scrivi a " + c.Name, () => LetterSent?.Invoke(c.Id), "f1-btn f1-strong", card);
                send.name = "scrivi-" + c.Id;
                send.focusable = false;
            }
            Ui.Btn("Ci penso ancora", HideLetters, "f1-btn", box).focusable = false;
            Ui.SetVisible(_letters, true);
        }

        public void HideLetters() => Ui.SetVisible(_letters, false);
    }
}
