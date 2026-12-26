using System;
using System.Collections.Generic;
using System.Linq;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>I ritratti dei warlock, sempre a schermo da quando sono due: uno si guarda, l'altro trema quando ha bisogno.</summary>
    public sealed partial class PhaseOneView
    {
        public sealed class WatchChip
        {
            /// <summary>Che faccia ha, e come lo si chiama per guardarlo (vuoto = Fosco).</summary>
            public string Who, Follow;
            public string Name, Doing;
            public bool On, Calls;
            /// <summary>Quanto resta per andare a vedere, da 1 a 0; negativo = nessuna fretta.</summary>
            public float Left = -1;
            /// <summary>Il bottone della supplica, e perché non si può; null = non c'è.</summary>
            public string Save, WhyNot;
        }

        private sealed class ChipParts
        {
            public VisualElement Time;
            public Button Face, Save;
            public Label Name, Doing;
        }

        private VisualElement _watch;
        private string _watched;
        private readonly List<ChipParts> _chips = new List<ChipParts>();

        /// <summary>Chiesto di guardare questo warlock (vuoto = Fosco), o di pagare la sua supplica.</summary>
        public event Action<string> FollowAsked, SaveAsked;

        private void BuildWatch() => _watch = Ignored(Ui.El("f1-watch", Root));

        /// <summary>Sulla mappa stanno in un angolo della mappa, nelle altre scene sotto i bottoni in alto a destra.</summary>
        private void PlaceWatch(bool map)
        {
            if (map) WorldMap.Root.parent.Add(_watch);
            else Root.Insert(Root.IndexOf(_menuCorner) + 1, _watch);
            _watch.EnableInClassList("f1-watch--map", map);
        }

        /// <summary>A ogni frame, come stanno i warlock; null = ce n'è uno solo, e i ritratti non servono.</summary>
        public void Watching(IReadOnlyList<WatchChip> chips)
        {
            Ui.SetVisible(_watch, chips != null);
            // La lista delle tappe fa posto ai ritratti.
            _trail.EnableInClassList("f1-trail--aside", chips != null);
            if (chips == null) return;
            var who = string.Join(" ", chips.Select(c => c.Who));
            if (_watched != who)
            {
                _watched = who;
                _watch.Clear();
                _chips.Clear();
                foreach (var c in chips) _chips.Add(MakeChip(c.Who, c.Follow));
            }
            for (var i = 0; i < chips.Count; i++)
            {
                var (c, e) = (chips[i], _chips[i]);
                if (e.Name.text != c.Name) e.Name.text = c.Name;
                if (e.Doing.text != c.Doing) e.Doing.text = c.Doing;
                e.Face.EnableInClassList("f1-btn--on", c.On);
                e.Face.EnableInClassList("f1-watch-chip--calls", c.Calls);
                // Trema a scatti: un poco sì, un poco no.
                var shaking = c.Calls && Time.unscaledTime % 1.4f < 0.5f;
                e.Face.style.translate = new Translate(shaking ? Mathf.Sin(Time.unscaledTime * 55) * 3 : 0, 0);
                e.Time.style.visibility = c.Left >= 0 ? Visibility.Visible : Visibility.Hidden;
                e.Time[0].style.width = Length.Percent(Mathf.Clamp01(c.Left) * 100);
                e.Time.EnableInClassList("f1-time--last", c.Left < 0.25f);
                Ui.SetVisible(e.Save, c.Save != null);
                if (c.Save == null) continue;
                var text = c.WhyNot == null ? c.Save : $"{c.Save}. {c.WhyNot}";
                if (e.Save.text != text) e.Save.text = text;
                e.Save.SetEnabled(c.WhyNot == null);
            }
        }

        private ChipParts MakeChip(string who, string follow)
        {
            var e = new ChipParts { Face = Ui.Btn("", () => FollowAsked?.Invoke(follow), "f1-btn f1-watch-chip", _watch) };
            Portraits.Face(new PixelCrop("f1-chip-face", e.Face), who);
            var says = Ignored(Ui.El("f1-watch-says", e.Face));
            e.Name = Ignored(Ui.Text("", "f1-btn-name", says));
            e.Doing = Ignored(Ui.Text("", "f1-small", says));
            e.Time = Ignored(Ui.El("f1-time f1-watch-time", says));
            Ignored(Ui.El("f1-time-fill", e.Time));
            e.Save = Ui.Btn("", () => SaveAsked?.Invoke(follow), "f1-btn f1-strong f1-watch-save", _watch);
            e.Face.focusable = e.Save.focusable = false;
            return e;
        }
    }
}
