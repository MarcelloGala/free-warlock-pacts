using System;
using System.Text;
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

        /// <summary>
        /// Ricostruisce un contenitore, ma tocca quello a schermo solo se è cambiato qualcosa: rimettere in fila e ridisegnare la UI costa molto
        /// più che crearla, e a ogni tick si perderebbe un frame. Quello che i pulsanti usano e non si legge (gli id) va messo in un <c>name</c>.
        /// </summary>
        public static void Rebuild(VisualElement container, Action<VisualElement> build)
        {
            var fresh = new VisualElement();
            build(fresh);
            _sign.Clear();
            for (var i = 0; i < fresh.childCount; i++) Sign(fresh[i]);
            if (container.userData is string old && Same(old, _sign)) return;
            Forget(container);
            container.userData = _sign.ToString();
            while (fresh.childCount > 0) container.Add(fresh[0]);
        }

        /// <summary>Svuota un contenitore di <see cref="Rebuild"/>, che la prossima volta lo rifarà da capo.</summary>
        public static void Forget(VisualElement container)
        {
            container.userData = null;
            container.Clear();
        }

        private static readonly StringBuilder _sign = new StringBuilder(16384);

        private static bool Same(string a, StringBuilder b)
        {
            if (a.Length != b.Length) return false;
            for (var i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Tutto quello che questa classe e i pannelli impostano su un elemento: tipo, nome, classi, testo, colori, larghezza.</summary>
        private static void Sign(VisualElement e)
        {
            _sign.Append('<').Append(e.GetType().Name).Append('#').Append(e.name);
            foreach (var c in e.GetClasses()) _sign.Append('.').Append(c);
            if (e is TextElement t) _sign.Append('|').Append(t.text);
            _sign.Append('|').Append(e.tooltip).Append('|').Append(e.enabledSelf ? '1' : '0');
            Sign(e.style.color);
            Sign(e.style.backgroundColor);
            Sign(e.style.borderLeftColor);
            if (e.style.width.keyword == StyleKeyword.Undefined) _sign.Append('w').Append(e.style.width.value.value);
            if (e.style.display == DisplayStyle.None) _sign.Append('-');
            for (var i = 0; i < e.childCount; i++) Sign(e[i]);
            _sign.Append('>');
        }

        private static void Sign(StyleColor c)
        {
            _sign.Append(';');
            if (c.keyword != StyleKeyword.Undefined) return;
            Color32 k = c.value;
            _sign.Append(k.r << 24 | k.g << 16 | k.b << 8 | k.a);
        }
    }
}
