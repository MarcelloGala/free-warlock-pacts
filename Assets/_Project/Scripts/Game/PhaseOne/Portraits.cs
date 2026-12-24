using System.Collections.Generic;
using FreeWarlockPacts.Core.PhaseOne;
using FreeWarlockPacts.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace FreeWarlockPacts.Game.PhaseOne
{
    /// <summary>Che sprite usa ogni personaggio della Fase 1, e quanto spazio occupa la figura nel suo primo frame.</summary>
    public static class Portraits
    {
        /// <summary>Il corpo dentro il frame, in pixel dall'alto a sinistra.</summary>
        private readonly struct Body
        {
            public readonly string Sprite;
            public readonly int X0, Y0, X1, Y1;

            public Body(string sprite, int x0 = 0, int y0 = 0, int x1 = 0, int y1 = 0)
            {
                Sprite = sprite;
                X0 = x0;
                Y0 = y0;
                X1 = x1;
                Y1 = y1;
            }
        }

        private static readonly Dictionary<string, Body> Bodies = new Dictionary<string, Body>
        {
            [Cast.Fosco] = new Body("popolano-umani-m", 19, 11, 49, 57),
            [Cast.Ottavia] = new Body("avv-guerriero-umani-f", 19, 10, 49, 54),
            ["nello"] = new Body("avv-chierico-umani-m", 19, 11, 55, 57),
            ["oste"] = new Body("popolano-orchi-m", 16, 11, 50, 57),
            ["fabbro"] = new Body("avv-barbaro-orchi-m", 13, 11, 54, 57),
            ["erborista"] = new Body("warlock-custode-orchi-m", 11, 11, 50, 56),
            ["capo"] = new Body("avv-guerriero-orchi-m", 11, 11, 57, 57),
            ["mugnaio"] = new Body("avv-ladro-orchi-m", 14, 10, 49, 54),
            ["mercante"] = new Body("popolano-nani-m", 17, 11, 49, 57),
            ["viandante"] = new Body("popolano-tiefling-f", 18, 11, 46, 57),
            ["ortolana"] = new Body("popolano-orchi-f", 16, 11, 52, 57),
            // Come gli altri di Gormash, un disegno preso in prestito finché non ha il suo.
            [Cast.Dagna] = new Body("avv-ranger-orchi-f", 17, 11, 57, 56),
            [Cast.Nello] = new Body("avv-chierico-umani-m", 19, 11, 55, 57),
            [Cast.Shepherd] = new Body("popolano-orchi-m", 16, 11, 50, 57),
            [Cast.Poacher] = new Body("avv-ranger-umani-m", 12, 11, 56, 57),
            [Cast.Trader] = new Body("popolano-nani-f", 17, 11, 50, 57), [Cast.Carter] = new Body("popolano-gnomi-m", 14, 9, 39, 47), [Cast.Boy] = new Body("popolano-halfling-m", 19, 11, 49, 56),
            [Cast.Deserter] = new Body("avv-paladino-orchi-m", 12, 12, 55, 57), [Cast.Collector] = new Body("avv-barbaro-umani-m", 12, 11, 55, 57), ["arciere"] = new Body("avv-ranger-umani-f", 11, 11, 49, 57),
            // Finché l'orsa non ha il suo disegno: il lupo, più grosso e marrone.
            ["orsa"] = new Body("srd-wolf", 10, 14, 57, 56), ["cucciolo"] = new Body("srd-wolf", 10, 14, 57, 56),
            // La Nidiata non ha ancora un disegno: per ora è uno sciame, più piccolo e viola.
            ["nidiata"] = new Body("srd-swarm-of-insects", 12, 10, 52, 54),
            [Cast.Double] = new Body("popolano-umani-m", 19, 11, 49, 57),
            // Le guardie morte della rovina non hanno ancora un disegno: per ora sono un ghoul color osso, più grosso.
            ["scheletro"] = new Body("ghoul", 9, 4, 23, 31), ["scheletro-arciere"] = new Body("ghoul", 9, 4, 23, 31), [Cast.Gorrok] = new Body("ghoul", 9, 4, 23, 31),
            // Il disegno è già suo: grande nei dialoghi, a terra è alto come un gufo vero.
            [Cast.Bolas] = new Body("bolas", 10, 11, 66, 68), ["albero-morto"] = new Body("albero-morto"),
            ["goblin"] = new Body("srd-goblin", 11, 6, 32, 34),
            ["lupo"] = new Body("srd-wolf", 10, 14, 57, 56),
            ["bandito"] = new Body("srd-thug", 13, 11, 55, 56),
            ["guardia-2"] = new Body("avv-guerriero-orchi-m", 11, 11, 57, 57), ["guardia-balestriera"] = new Body("avv-ranger-orchi-f", 17, 11, 57, 56),
            // Questi si vedono in paese ma non parlano.
            ["guardia"] = new Body("avv-guerriero-orchi-f", 13, 10, 49, 54), ["musica"] = new Body("avv-bardo-orchi-f"), ["cacciatore"] = new Body("avv-ranger-orchi-m"),
            ["p1"] = new Body("popolano-orchi-m"), ["p2"] = new Body("popolano-orchi-f"), ["p3"] = new Body("popolano-orchi-f")
        };

        public static string Sprite(string who) => Bodies[who].Sprite;

        private static readonly Color Brown = new Color(0.62f, 0.4f, 0.26f), Bone = new Color(1f, 0.95f, 0.82f);

        /// <summary>Tinta e misura di chi usa il disegno di un altro.</summary>
        public static (Color tint, float size) Look(string who) => who switch
        {
            "orsa" => (Brown, 1.6f),
            "cucciolo" => (Brown, 0.6f),
            "nidiata" => (new Color(0.72f, 0.45f, 0.95f), 0.7f),
            "scheletro" or "scheletro-arciere" => (Bone, 1.5f),
            Cast.Gorrok => (new Color(0.75f, 0.85f, 1f), 2.1f),
            Cast.Double => (new Color(0.6f, 0.68f, 0.85f), 1f),
            Cast.Bolas => (Color.white, 0.34f),
            "albero-morto" => (new Color(0.62f, 0.55f, 0.55f), 1.6f),
            _ => (Color.white, 1f)
        };

        private static Texture2D _spider;

        /// <summary>La Tessitrice, che non ha uno sprite: è un'ombra di ragno.</summary>
        private static Texture2D Spider => _spider != null ? _spider : _spider = PixelCrop.LoadPng("tessitrice");

        /// <summary>Mezzo busto per i dialoghi: dalla testa alle ginocchia, come nella demo.</summary>
        public static void Bust(PixelCrop e, string who, bool flip, bool lit)
        {
            var tint = lit ? Color.white : new Color(0.36f, 0.36f, 0.38f);
            if (who == Cast.Tessitrice)
            {
                e.Set(Spider, new Rect(0, 0, Spider.width, Spider.height), flip, tint);
                return;
            }
            var b = Bodies[who];
            Show(e, b, new Rect(b.X0 - 1, b.Y0 - 1, b.X1 - b.X0 + 2, Mathf.Round((b.Y1 - b.Y0 - 1) * 0.8f) + 1), flip, tint * Look(who).tint);
        }

        /// <summary>Solo la faccia, per i quadratini.</summary>
        public static void Face(PixelCrop e, string who)
        {
            var b = Bodies[who];
            var strip = Strip(b);
            if (strip == null) return;
            var side = Mathf.Round(strip.Width * 0.51f);
            Show(e, b, new Rect((strip.Width - side) / 2, b.Y0 - 1, side, side), false, Look(who).tint);
        }

        // ---------------------------------------------------------------- il personaggio vestito

        private const int DollWide = 76;

        /// <summary>Gli strati di vestiti disegnati per ogni corpo, nell'ordine in cui stanno nell'immagine.</summary>
        private static readonly Dictionary<string, (string Image, string[] Rows)> Dolls = new Dictionary<string, (string, string[])>
        {
            [Cast.Fosco] = ("vestiti-fosco", new[] { "nudo", "tunica", "cuoio", "corazza", "seta", "maglia", "pantaloni", "stivali", "bracciali", "cintura", "capelli", "zaino", "mantello", "elmo", "cappuccio" }),
            [Cast.Ottavia] = ("vestiti-ottavia", new[] { "nudo", "tunica", "cuoio", "corazza", "seta", "maglia", "pantaloni", "gambali", "stivali", "cintura", "capelli", "mantello", "elmo", "cappuccio" })
        };

        private static readonly Dictionary<string, string[]> Clothes = new Dictionary<string, string[]>
        {
            [Items.Padded] = new[] { "tunica", "cintura" }, ["cuoio-borchiato"] = new[] { "cuoio" }, ["corazza"] = new[] { "corazza" }, [Items.ChainShirt] = new[] { "maglia" },
            [Items.ChainMail] = new[] { "gambali", "maglia" }, ["tunica-seta"] = new[] { "seta" }, [Items.Boots] = new[] { "stivali" }, ["bracciali"] = new[] { "bracciali" }, ["guanti"] = new[] { "bracciali" },
            ["zaino"] = new[] { "zaino" }, ["mantello"] = new[] { "mantello" }, ["mantello-tela"] = new[] { "mantello" }, ["elmo"] = new[] { "elmo" }, ["cappuccio-velato"] = new[] { "cappuccio" }
        };

        /// <summary>Dallo strato più vicino alla pelle a quello più esterno.</summary>
        private static readonly Slot[] Dressing = { Slot.Piedi, Slot.Corpo, Slot.Mani, Slot.Schiena, Slot.Testa };

        /// <summary>Chi si sta guardando nell'inventario, con addosso i suoi vestiti. Chi non li ha ancora disegnati si vede com'è sempre.</summary>
        public static void Doll(PixelIcon e, string who, IEnumerable<Item> worn)
        {
            if (!Dolls.TryGetValue(who, out var doll))
            {
                var b = Bodies[who];
                var strip = Strip(b);
                if (strip != null) e.With(strip.Texture, new Rect(b.X0 - 1, b.Y0 - 1, b.X1 - b.X0 + 2, b.Y1 - b.Y0 + 2), Look(who).tint);
                return;
            }
            var texture = PixelIcon.Load("inventario/" + doll.Image);
            void Put(string row, Color tint)
            {
                var at = System.Array.IndexOf(doll.Rows, row);
                if (at >= 0) e.With(texture, new Rect(13, at * DollWide + 2, 50, 62), tint);
            }
            Put("nudo", Color.white);
            Put("pantaloni", Color.white);
            var hat = false;
            foreach (var slot in Dressing)
            foreach (var item in worn)
            {
                if (item.Slot != slot || !Clothes.TryGetValue(item.Id, out var rows)) continue;
                hat |= slot == Slot.Testa;
                var tint = item.Id == "mantello" ? new Color(0.9f, 1f, 0.35f) : item.Id == "guanti" ? new Color(0.45f, 0.45f, 0.5f) : Color.white;
                foreach (var row in rows) Put(row, tint);
            }
            if (!hat) Put("capelli", Color.white);
        }

        private static SpriteLibrary.Strip Strip(Body b) => SpriteLibrary.Get(b.Sprite, SpriteLibrary.Has(b.Sprite, "idle-lato") ? "idle-lato" : "idle");

        private static void Show(PixelCrop e, Body b, Rect crop, bool flip, Color tint)
        {
            var strip = Strip(b);
            if (strip == null) return;
            // Il primo frame sta a sinistra nella striscia, quindi il ritaglio vale così com'è.
            e.Set(strip.Texture, crop, flip, tint);
        }
    }

    /// <summary>Un pezzo di immagine a pixel, ingrandito finché ci sta e appoggiato al fondo.</summary>
    public sealed class PixelCrop : VisualElement
    {
        private Texture2D _texture;
        private Rect _crop;
        private bool _flip;
        private Color _tint = Color.white;

        public PixelCrop(string classes = null, VisualElement parent = null)
        {
            Ui.AddClasses(this, classes);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            parent?.Add(this);
        }

        /// <param name="crop">In pixel della texture, dall'alto a sinistra.</param>
        public void Set(Texture2D texture, Rect crop, bool flip, Color tint)
        {
            if (_texture == texture && _crop == crop && _flip == flip && _tint == tint) return;
            (_texture, _crop, _flip, _tint) = (texture, crop, flip, tint);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            if (_texture == null || r.width <= 0 || r.height <= 0) return;
            var scale = Mathf.Min(r.width / _crop.width, r.height / _crop.height);
            float w = _crop.width * scale, h = _crop.height * scale;
            var uv = new Rect(_crop.x / _texture.width, 1 - _crop.yMax / _texture.height, _crop.width / _texture.width, _crop.height / _texture.height);
            if (_flip) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            SpriteElement.Quad(mgc, new Rect((r.width - w) / 2, r.height - h, w, h), _tint, _texture, uv);
        }

        /// <summary>Un PNG salvato come .bytes in Resources/Luoghi, a pixel netti.</summary>
        public static Texture2D LoadPng(string name)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.LoadImage(Resources.Load<TextAsset>("Luoghi/" + name).bytes);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }
}
