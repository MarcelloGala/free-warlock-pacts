using System;
using System.Collections.Generic;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>La mappa del mondo a tutto schermo: dove sono, di quali mete si parla, e la strada vista da vicino.</summary>
    public sealed partial class PhaseOneView
    {
        private VisualElement _world, _worldNear, _ideas, _worldButtons;
        private Label _worldTitle, _worldInfo, _worldVoice;
        private RenderTexture _nearShown;

        public MapView WorldMap { get; private set; }

        private void BuildWorld()
        {
            _world = Ui.El("f1-fill f1-clip", Root);
            WorldMap = new MapView("Trascina per spostarti, rotella per lo zoom.");
            WorldMap.Root.AddToClassList("f1-fill");
            _world.Add(WorldMap.Root);
            _worldNear = Ignored(Ui.El("f1-fill", _world));
            var title = Ignored(Ui.El("f1-town-title", _world));
            _worldTitle = Ignored(Ui.Text("", "f1-title", title));
            _worldInfo = Ignored(Ui.Text("", "f1-clock", title));
            _ideas = Ui.El("f1-ideas", _world);
            var bottom = Ignored(Ui.El("f1-bottom", _world));
            _worldVoice = Ignored(Ui.Text("", "f1-voice", bottom));
            _worldButtons = Ignored(Ui.El("f1-row f1-world-buttons", bottom));
        }

        public void ShowWorld(bool on)
        {
            Ui.SetVisible(_world, on);
            WorldNear(null);
            WorldVoice(null);
            _power.EnableInClassList("f1-power--town", on);
        }

        public void WorldTitle(string place, string info)
        {
            if (_worldTitle.text != place) _worldTitle.text = place;
            if (_worldInfo.text != info) _worldInfo.text = info;
        }

        public void WorldVoice(string text) => SetText(_worldVoice, text);

        /// <summary>Le mete di cui si parla. Toccandone una la si sente descrivere: a scegliere sono loro.</summary>
        public void WorldIdeas(string title, IReadOnlyList<(string name, string info)> ideas)
        {
            _ideas.Clear();
            Ui.SetVisible(_ideas, ideas.Count > 0);
            if (ideas.Count == 0) return;
            Ui.Text(title, "f1-subtitle", _ideas);
            foreach (var (name, info) in ideas)
            {
                var row = Ui.El("f1-idea", _ideas);
                Ui.Text(name, "f1-btn-name", row);
                Ui.Text(info, "f1-small", row);
            }
        }

        public void WorldButtons(params (string label, bool strong, Action go)[] buttons)
        {
            _worldButtons.Clear();
            foreach (var (label, strong, go) in buttons) Ui.Btn(label, go, strong ? "f1-btn f1-strong" : "f1-btn", _worldButtons).focusable = false;
        }

        /// <summary>La strada in 3D sopra la mappa; null torna alla mappa.</summary>
        public void WorldNear(RenderTexture image)
        {
            Ui.SetVisible(_worldNear, image != null);
            if (_nearShown == image) return;
            _nearShown = image;
            _worldNear.style.backgroundImage = image != null ? new StyleBackground(Background.FromRenderTexture(image)) : new StyleBackground(StyleKeyword.None);
        }
    }
}
