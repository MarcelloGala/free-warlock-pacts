using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>Scorciatoie per costruire la UI da codice (niente UXML: tutto è qui e nel foglio di stile).</summary>
    public static class Ui
    {
        public static VisualElement El(string classes = null, VisualElement parent = null)
        {
            var e = new VisualElement();
            AddClasses(e, classes);
            parent?.Add(e);
            return e;
        }

        public static Label Text(string text, string classes = null, VisualElement parent = null)
        {
            var l = new Label(text);
            AddClasses(l, classes);
            parent?.Add(l);
            return l;
        }

        public static Button Btn(string text, Action onClick, string classes = null, VisualElement parent = null)
        {
            var b = new Button(onClick) { text = text };
            AddClasses(b, "btn " + (classes ?? ""));
            parent?.Add(b);
            return b;
        }

        public static void AddClasses(VisualElement e, string classes)
        {
            if (string.IsNullOrWhiteSpace(classes)) return;
            foreach (var c in classes.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) e.AddToClassList(c);
        }

        /// <summary>Barra orizzontale (PF, Devozione, candela...).</summary>
        public static VisualElement Bar(float fraction, Color color, string classes = null, VisualElement parent = null)
        {
            var bar = El("bar " + (classes ?? ""), parent);
            var fill = El("bar-fill", bar);
            fill.style.width = Length.Percent(Mathf.Clamp01(fraction) * 100f);
            fill.style.backgroundColor = color;
            return bar;
        }

        public static Color Hex(string hex, Color fallback = default)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
        }

        public static readonly Color Accent = Hex("#5ad1b0");
        public static readonly Color Gold = Hex("#e9c46a");
        public static readonly Color Blood = Hex("#ec5b73");
        public static readonly Color Dim = Hex("#8b8fa3");
        public static readonly Color Devotion = Hex("#e9c46a");
        public static readonly Color Distrust = Hex("#8e6bd1");
        public static readonly Color Hp = Hex("#5ad17a");

        public static void SetVisible(VisualElement e, bool visible) => e.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        /// <summary>Svuota un contenitore e lo ricostruisce: semplice, e a 5 aggiornamenti al secondo basta.</summary>
        public static void Rebuild(VisualElement container, Action<VisualElement> build)
        {
            container.Clear();
            build(container);
        }
    }
}
