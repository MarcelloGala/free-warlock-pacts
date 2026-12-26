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
        private Label _cityName, _citySummary, _peekTitle, _peekClock, _peekText;
        private Button _peekAct;
        private Action _onPeekAct;

        /// <summary>Toccato "Opere" nella barra della mappa.</summary>
        public event Action WorksAsked;
        /// <summary>Ordinata un'opera.</summary>
        public event Action<string> WorkOrdered;
        /// <summary>Scelta la prossima città della carovana.</summary>
        public event Action<string> CaravanSent;
        /// <summary>Entrare a guardare la città.</summary>
        public event Action PeekAsked;
        public event Action CityClosed;

        private void BuildCity(VisualElement parent)
        {
            _cityCard = Ui.El("f1-place-card f1-city", parent);
            _cityName = Ui.Text("", "f1-subtitle", _cityCard);
            _citySummary = Ui.Text("", "f1-card-text", _cityCard);
            BuildCityTabs(_cityCard);
            _cityPage = new ScrollView();
            _cityPage.AddToClassList("f1-city-page");
            _cityCard.Add(_cityPage);
            var row = Ui.El("f1-row", _cityCard);
            Ui.Btn("Guarda il paese", () => PeekAsked?.Invoke(), "btn--small", row);
            Ui.Btn("Chiudi", () => CityClosed?.Invoke(), "btn--small", row);
            HideCity();
        }

        private void BuildPeek()
        {
            _peek = Ignored(Ui.El("f1-fill", Root));
            var title = Ignored(Ui.El("f1-town-title", _peek));
            _peekTitle = Ui.Text("", "f1-title", title);
            _peekClock = Ui.Text("", "f1-clock", title);
            var bottom = Ignored(Ui.El("f1-bottom", _peek));
            _peekText = Ignored(Ui.Text("", "f1-voice", bottom));
        }

        private void BuildPeekCorner(VisualElement corner) => _peekAct = Ui.Btn("", () => _onPeekAct?.Invoke(), "f1-btn", corner);

        /// <summary>Toglie la mappa e lascia vedere il luogo in cui si entra, o la rimette com'era.</summary>
        /// <param name="act">Il bottone per quello che ci si può ordinare, se c'è.</param>
        public void Peek(bool on, string act = null, Action go = null)
        {
            Ui.SetVisible(_peek, on);
            _onPeekAct = go;
            _peekAct.text = act ?? "";
            Ui.SetVisible(_peekAct, on && act != null);
            Ui.SetVisible(_world, !on);
            Ui.SetVisible(_sceneSpeed, on);
            Ui.SetVisible(_signs, on);
            _power.EnableInClassList("f1-power--town", on);
            _onWorld = !on;
            PlaceWatch(!on);
        }

        /// <summary>Il nome del luogo, l'ora, e cosa stanno facendo. Un titolo null = lo dice già il paese (<see cref="ShowTown"/>).</summary>
        public void PeekText(string title, string clock, string text)
        {
            _peekTitle.parent.style.visibility = title == null ? Visibility.Hidden : Visibility.Visible;
            SetText(_peekTitle, title);
            SetText(_peekClock, clock);
            SetText(_peekText, text);
        }

        public void HideCity() => Ui.SetVisible(_cityCard, false);

        public void ShowCity(string name, string summary, IReadOnlyList<WorkRow> works, string caravan, IReadOnlyList<(string id, string label, bool on)> cities)
        {
            CityPage(name, summary, WorksPage, page =>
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
