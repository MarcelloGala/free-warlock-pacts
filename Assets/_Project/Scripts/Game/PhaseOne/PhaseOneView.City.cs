using System;
using System.Collections.Generic;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La città da governare: una scheda sulla mappa, con le opere e la carovana, e il paese visto dall'alto. Il tempo intanto va avanti.</summary>
    public sealed partial class PhaseOneView
    {
        /// <summary>Un'opera, come si legge nella scheda.</summary>
        public sealed class WorkRow
        {
            public string Id, Name, Effect;
            /// <summary>Lo stato, o perché non si può ordinare; null = si può, e c'è il bottone.</summary>
            public string Status;
            public int Cost;
            public bool Done;
            /// <summary>Da 0 a 1 mentre ci lavorano; meno di zero = non è in corso.</summary>
            public float Progress = -1;
        }

        private VisualElement _cityCard, _peek;
        private ScrollView _cityPage;
        private Label _cityName, _citySummary, _peekTitle, _peekText;

        /// <summary>Toccato "Opere" nella barra della mappa.</summary>
        public event Action WorksAsked;
        /// <summary>Ordinata un'opera.</summary>
        public event Action<string> WorkOrdered;
        /// <summary>Scelta la prossima città della carovana.</summary>
        public event Action<string> CaravanSent;
        /// <summary>Guardare il paese dall'alto, o tornare alla mappa.</summary>
        public event Action<bool> PeekAsked;
        public event Action CityClosed;

        private void BuildCity(VisualElement parent)
        {
            _cityCard = Ui.El("f1-place-card f1-city", parent);
            _cityName = Ui.Text("", "f1-subtitle", _cityCard);
            _citySummary = Ui.Text("", "f1-card-text", _cityCard);
            _cityPage = new ScrollView();
            _cityPage.AddToClassList("f1-city-page");
            _cityCard.Add(_cityPage);
            var row = Ui.El("f1-row", _cityCard);
            Ui.Btn("Guarda il paese", () => PeekAsked?.Invoke(true), "btn--small", row);
            Ui.Btn("Chiudi", () => CityClosed?.Invoke(), "btn--small", row);
            HideCity();
        }

        private void BuildPeek()
        {
            _peek = Ignored(Ui.El("f1-fill", Root));
            var title = Ignored(Ui.El("f1-town-title", _peek));
            _peekTitle = Ui.Text("Gormash", "f1-title", title);
            var bottom = Ignored(Ui.El("f1-bottom", _peek));
            _peekText = Ignored(Ui.Text("", "f1-voice", bottom));
            var row = Ignored(Ui.El("f1-row f1-world-buttons", bottom));
            Ui.Btn("Torna alla mappa", () => PeekAsked?.Invoke(false), "f1-btn f1-strong", row);
        }

        /// <summary>Toglie la mappa e lascia vedere il paese, o la rimette com'era.</summary>
        public void Peek(bool on)
        {
            Ui.SetVisible(_peek, on);
            Ui.SetVisible(_world, !on);
            _power.EnableInClassList("f1-power--town", on);
            _onWorld = !on;
        }

        public void PeekText(string title, string text)
        {
            if (_peekTitle.text != title) _peekTitle.text = title;
            if (_peekText.text != text) _peekText.text = text;
        }

        public void HideCity() => Ui.SetVisible(_cityCard, false);

        public void ShowCity(string name, string summary, IReadOnlyList<WorkRow> works, string caravan, IReadOnlyList<(string id, string label, bool on)> cities)
        {
            PlaceCard(null, null);
            Ui.SetVisible(_cityCard, true);
            if (_cityName.text != name) _cityName.text = name;
            if (_citySummary.text != summary) _citySummary.text = summary;
            Ui.Rebuild(_cityPage.contentContainer, page =>
            {
                foreach (var w in works) Work(w, page);
                Ui.Text("Carovana", "f1-btn-name f1-gold f1-city-caravan", page);
                Ui.Text(caravan, "f1-card-text", page);
                if (cities.Count == 0) return;
                Ui.Text("Dove mandarla la prossima volta:", "f1-small", page);
                foreach (var (id, label, on) in cities)
                {
                    var b = Ui.Btn(label, () => CaravanSent?.Invoke(id), "btn--small f1-city-goal" + (on ? " btn--on" : ""), page);
                    b.name = "verso-" + id;
                    b.focusable = false;
                }
            });
        }

        private void Work(WorkRow w, VisualElement page)
        {
            var row = Ui.El("f1-work" + (w.Done ? " f1-work--done" : ""), page);
            var head = Ui.El("f1-card-top", row);
            Ui.Text(w.Name, "f1-btn-name f1-gold", head);
            if (w.Status == null)
            {
                var b = Ui.Btn($"Costruisci · {w.Cost} Potere", () => WorkOrdered?.Invoke(w.Id), "btn--small btn--gold", head);
                b.name = "opera-" + w.Id;
                b.focusable = false;
            }
            else if (!w.Done && w.Progress < 0) Ui.Text($"{w.Cost} Potere", "f1-small", head);
            Ui.Text(w.Effect, "f1-card-text", row);
            // A scatti, o la scheda si rifarebbe di continuo.
            if (w.Progress >= 0) Ui.Bar(Mathf.Floor(w.Progress * 20) / 20, Ui.Gold, "f1-work-bar", row);
            if (w.Status != null) Ui.Text(w.Status, "f1-small", row);
        }
    }
}
