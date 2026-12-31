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
            ["capo"] = new Body("f1-capo", 23, 13, 64, 68),
            ["mugnaio"] = new Body("avv-ladro-orchi-m", 14, 10, 49, 54),
            ["mercante"] = new Body("popolano-nani-m", 17, 11, 49, 57),
            ["viandante"] = new Body("popolano-tiefling-f", 18, 11, 46, 57),
            ["ortolana"] = new Body("popolano-orchi-f", 16, 11, 52, 57),
            // Come gli altri di Gormash, un disegno preso in prestito finché non ha il suo.
            [Cast.Dagna] = new Body("avv-ranger-orchi-f", 17, 11, 57, 56),
            [Cast.Nello] = new Body("avv-chierico-umani-m", 19, 11, 55, 57),
            [Cast.Shepherd] = new Body("popolano-orchi-m", 16, 11, 50, 57),
            [Cast.Poacher] = new Body("f1-bracconiere", 17, 11, 51, 57),
            [Cast.Trader] = new Body("popolano-nani-f", 17, 11, 50, 57), [Cast.Carter] = new Body("popolano-gnomi-m", 14, 9, 39, 47), [Cast.Boy] = new Body("popolano-halfling-m", 19, 11, 49, 56),
            [Cast.Deserter] = new Body("f1-disertore", 17, 11, 55, 57), [Cast.Collector] = new Body("f1-esattore", 21, 12, 59, 65),
            [Cast.Double] = new Body("popolano-umani-m", 19, 11, 49, 57),
            // Il disegno è già suo: grande nei dialoghi, a terra è alto come un gufo vero.
            [Cast.Bolas] = new Body("bolas", 10, 11, 66, 68), ["albero-morto"] = new Body("albero-morto"),
            ["goblin"] = new Body("srd-goblin", 11, 6, 32, 34),
            ["lupo"] = new Body("srd-wolf", 10, 14, 57, 56),
            // Chi si incontra nelle missioni generate: disegni presi in prestito.
            ["ragazzo"] = new Body("popolano-umani-m", 19, 11, 49, 57), ["ragazza"] = new Body("popolano-umani-f"), ["affamata"] = new Body("popolano-halfling-f"), ["ladro"] = new Body("avv-ladro-umani-m"),
            ["complice"] = new Body("popolano-dragonidi-m"), ["rivale"] = new Body("popolano-nani-m", 17, 11, 49, 57), ["fuggiasca"] = new Body("popolano-elfi-f"), ["contrabbandiere"] = new Body("avv-ladro-nani-m"),
            ["sonnambulo"] = new Body("popolano-gnomi-m", 14, 9, 39, 47), ["domatore"] = new Body("popolano-tiefling-m"),
            // Chi comanda nei paesini, preso in prestito anche lui.
            [Cast.Ringer] = new Body("avv-barbaro-orchi-m", 13, 11, 54, 57), [Cast.TurnChief] = new Body("avv-ranger-orchi-m"), [Cast.Protector] = new Body("f1-guardaspalle", 20, 11, 48, 57),
            // I candidati per il secondo patto: disegni del gioco vecchio, finché non hanno il loro.
            [Candidates.Isotta] = new Body("avv-mago-umani-f", 15, 11, 52, 57), [Candidates.Grumo] = new Body("avv-paladino-orchi-m", 12, 12, 55, 57), [Candidates.Pepita] = new Body("avv-bardo-halfling-f", 17, 11, 51, 56), [Candidates.Corvino] = new Body("avv-ladro-tiefling-m", 15, 11, 50, 57),
            // Gli avventurieri della gilda, anche loro dal gioco vecchio.
            ["brunilde"] = new Body("avv-guerriero-nani-f", 14, 10, 50, 54), ["teofilo"] = new Body("avv-chierico-gnomi-m", 12, 11, 56, 56), ["zanna"] = new Body("avv-barbaro-orchi-f", 11, 12, 56, 57), ["silvano"] = new Body("avv-ranger-elfi-m", 19, 11, 53, 57),
            ["ardesia"] = new Body("avv-chierico-dragonidi-f", 12, 11, 57, 57), ["baldo"] = new Body("avv-guerriero-halfling-m", 14, 10, 49, 53), ["ombretta"] = new Body("avv-ranger-tiefling-f", 15, 11, 55, 57),
            ["costanza"] = new Body("avv-paladino-nani-f", 11, 11, 57, 56), ["ermete"] = new Body("avv-mago-gnomi-m", 11, 10, 57, 57), ["fiorello"] = new Body("avv-bardo-elfi-m", 17, 11, 56, 57),
            // Le evocazioni: disegni loro.
            ["ragno"] = new Body("f1-ragno-ricognitore", 9, 12, 39, 38),
            // L'assedio di Altamura: tutti disegni in prestito, tinti e ingranditi in Look.
            [SiegeFight.Soldier] = new Body("srd-swarm-of-insects", 13, 10, 50, 54), [SiegeFight.Ram] = new Body("f1-nidiata", 8, 11, 40, 38),
            [Cast.King] = new Body("avv-paladino-umani-m", 11, 11, 57, 57), [SiegeFight.Captain] = new Body("avv-paladino-umani-f", 14, 12, 51, 57), [SiegeFight.Guard] = new Body("avv-guerriero-umani-m", 12, 11, 54, 56),
            [SiegeFight.Archer] = new Body("avv-ranger-umani-f", 11, 11, 49, 57), [Cast.Citizen] = new Body("popolano-umani-f", 22, 11, 46, 57), [Cast.OldCitizen] = new Body("popolano-umani-m", 19, 11, 49, 57),
            // I nemici con un disegno tutto loro (tools/srd/sprite/prompt_fase1.csv).
            ["orsa"] = new Body("f1-orsa", 17, 19, 96, 92),
            ["cucciolo"] = new Body("f1-cucciolo", 8, 9, 38, 39),
            ["nidiata"] = new Body("f1-nidiata", 8, 11, 40, 38),
            ["lupa"] = new Body("f1-lupa", 11, 13, 58, 56),
            ["goblin-elmo"] = new Body("f1-goblin-elmo", 11, 6, 28, 33),
            ["goblin-storto"] = new Body("f1-goblin-storto", 11, 7, 34, 37),
            ["bandito"] = new Body("f1-bandito", 17, 10, 45, 54),
            ["bandita"] = new Body("f1-bandita", 18, 11, 49, 57),
            ["compare"] = new Body("f1-compare", 16, 10, 41, 51),
            ["compare-zitto"] = new Body("f1-compare-zitto", 20, 11, 45, 57),
            ["compratore"] = new Body("f1-compratore", 21, 11, 51, 57),
            ["compratore-zitto"] = new Body("f1-compratore-zitto", 24, 11, 57, 57),
            ["sgherro"] = new Body("f1-sgherro", 13, 11, 52, 57),
            ["sgherro-2"] = new Body("f1-sgherro-2", 19, 12, 53, 57),
            ["guardaspalle"] = new Body("f1-guardaspalle", 20, 11, 48, 57),
            ["balestriere"] = new Body("f1-balestriere", 16, 11, 52, 54),
            ["balestriera"] = new Body("f1-balestriera", 15, 11, 52, 57),
            ["scheletro"] = new Body("f1-scheletro", 11, 12, 51, 57),
            ["scheletro-arciere"] = new Body("f1-scheletro-arciere", 20, 10, 52, 58),
            [Cast.Gorrok] = new Body("f1-gorrok", 19, 13, 72, 74),
            ["guardia-2"] = new Body("f1-guardia-2", 9, 10, 49, 51),
            ["guardia-balestriera"] = new Body("f1-guardia-balestriera", 16, 12, 57, 57),
            // Così si chiamavano i balestrieri nei salvataggi di prima.
            ["arciere"] = new Body("f1-balestriere", 16, 11, 52, 54),
            // Questi si vedono in paese ma non parlano.
            ["guardia"] = new Body("f1-guardia", 18, 12, 53, 57), ["musica"] = new Body("avv-bardo-orchi-f"), ["cacciatore"] = new Body("avv-ranger-orchi-m"),
            ["p1"] = new Body("popolano-orchi-m"), ["p2"] = new Body("popolano-orchi-f"), ["p3"] = new Body("popolano-orchi-f")
        };

        /// <summary>Chi non ha una riga qui sopra si chiama come il suo disegno: la gente delle città.</summary>
        public static string Sprite(string who) => Bodies.TryGetValue(Cast.Seated(who), out var b) ? b.Sprite : Residents.SpriteOf(who) ?? who;

        /// <summary>Chi non ha un ritaglio misurato, come gli abitanti che nascono da soli, prende quello che va bene a tutte le figure da 68 pixel.</summary>
        private static Body Of(string who) => Bodies.TryGetValue(Cast.Seated(who), out var b) && b.X1 > 0 ? b : new Body(Sprite(who), 11, 10, 56, 57);

        /// <summary>Tinta e misura di chi usa il disegno di un altro.</summary>
        public static (Color tint, float size) Look(string who) => who switch
        {
            Cast.Double => (new Color(0.6f, 0.68f, 0.85f), 1f),
            Cast.Bolas => (Color.white, 0.34f),
            SiegeFight.Soldier => (new Color(0.85f, 0.62f, 1f), 1f),
            SiegeFight.Ram => (new Color(0.5f, 0.42f, 0.62f), 2.6f),
            Cast.King => (new Color(1f, 0.85f, 0.5f), 1.12f),
            Cast.OldCitizen => (new Color(0.8f, 0.82f, 0.95f), 1f),
            "albero-morto" => (new Color(0.62f, 0.55f, 0.55f), 1.6f),
            _ => (Color.white, 1f)
        };

        /// <summary>La Tessitrice nei sogni: un ragno enorme, che della donna ha solo i colori. Parla appesa al suo filo.</summary>
        private const string HangingWeaver = "lord-tessitrice-appesa";

        /// <summary>La Tessitrice come si mostra nel mondo: una donna con le zampe di ragno.</summary>
        private const string WomanWeaver = "lord-tessitrice";

        /// <summary>Dalla corona ai fianchi, zampe comprese; e solo il viso con la corona.</summary>
        private static readonly Rect WomanBust = new Rect(3, 2, 153, 128), WomanFace = new Rect(52, 4, 60, 60);

        /// <summary>Mezzo busto per i dialoghi: dalla testa alle ginocchia, come nella demo.</summary>
        /// <param name="dream">Se si sta sognando: lì la Tessitrice è un ragno enorme, altrove è una donna.</param>
        public static void Bust(PixelCrop e, string who, bool flip, bool lit, bool dream = false)
        {
            var tint = lit ? Color.white : new Color(0.36f, 0.36f, 0.38f);
            if (who == Cast.Tessitrice)
            {
                // Il disegno appeso guarda già a sinistra, gli altri a destra.
                if (dream) e.Hang(SpriteLibrary.Get(HangingWeaver, "idle"), !flip, tint);
                else e.Set(SpriteLibrary.Get(WomanWeaver, "idle")?.Texture, WomanBust, flip, tint);
                return;
            }
            var b = Of(who);
            Show(e, b, new Rect(b.X0 - 1, b.Y0 - 1, b.X1 - b.X0 + 2, Mathf.Round((b.Y1 - b.Y0 - 1) * 0.8f) + 1), flip, tint * Look(who).tint);
        }

        /// <summary>Tutto intero, zampe comprese.</summary>
        public static void Whole(PixelCrop e, string who)
        {
            var b = Of(who);
            Show(e, b, new Rect(b.X0 - 1, b.Y0 - 1, b.X1 - b.X0 + 2, b.Y1 - b.Y0 + 2), false, Look(who).tint);
        }

        /// <summary>Solo la faccia, per i quadratini.</summary>
        public static void Face(PixelCrop e, string who)
        {
            if (who == Cast.Tessitrice)
            {
                e.Set(SpriteLibrary.Get(WomanWeaver, "idle")?.Texture, WomanFace, false, Color.white);
                return;
            }
            var b = Of(who);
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
            [Items.Padded] = new[] { "tunica", "cintura" }, ["cuoio-borchiato"] = new[] { "cuoio" }, ["corazza"] = new[] { "corazza" }, ["cuoio"] = new[] { "cuoio" }, ["pelle"] = new[] { "cuoio" }, [Items.Apron] = new[] { "tunica", "cintura" }, ["scaglie"] = new[] { "corazza" }, ["mezza-armatura"] = new[] { "corazza" },
            ["anelli"] = new[] { "gambali", "maglia" }, ["strisce"] = new[] { "gambali", "corazza" }, ["armatura-completa"] = new[] { "gambali", "corazza" }, [Items.ChainShirt] = new[] { "maglia" },
            [Items.ChainMail] = new[] { "gambali", "maglia" }, ["tunica-seta"] = new[] { "seta" }, [Items.Boots] = new[] { "stivali" }, ["bracciali"] = new[] { "bracciali" }, ["guanti"] = new[] { "bracciali" },
            ["zaino"] = new[] { "zaino" }, ["mantello"] = new[] { "mantello" }, ["mantello-elfico"] = new[] { "mantello" }, ["mantello-protezione"] = new[] { "mantello" }, [Items.BearCloak] = new[] { "mantello" },
            ["elmo-comprensione"] = new[] { "elmo" }, ["stivali-molleggiati"] = new[] { "stivali" }, ["guanti-orco"] = new[] { "bracciali" }, ["mantello-tela"] = new[] { "mantello" }, ["elmo"] = new[] { "elmo" }, ["cappuccio-velato"] = new[] { "cappuccio" }
        };

        /// <summary>Dallo strato più vicino alla pelle a quello più esterno.</summary>
        private static readonly Slot[] Dressing = { Slot.Piedi, Slot.Corpo, Slot.Mani, Slot.Schiena, Slot.Testa };

        /// <summary>Chi si sta guardando nell'inventario, con addosso i suoi vestiti. Chi non li ha ancora disegnati si vede com'è sempre.</summary>
        public static void Doll(PixelIcon e, string who, IEnumerable<Item> worn)
        {
            if (!Dolls.TryGetValue(Cast.Seated(who), out var doll))
            {
                var b = Of(who);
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
        private SpriteLibrary.Strip _hanging;
        private float _since, _drop;

        /// <summary>Dove passa il filo nel disegno di chi è appeso, da sinistra, su quanto è largo.</summary>
        private const float ThreadAt = 122.5f / 240;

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
            if (_hanging == null && _texture == texture && _crop == crop && _flip == flip && _tint == tint) return;
            _hanging = null;
            (_texture, _crop, _flip, _tint) = (texture, crop, flip, tint);
            MarkDirtyRepaint();
        }

        /// <summary>Una figura appesa a un filo che viene da fuori schermo: la prima volta si cala, poi resta lì a dondolare.</summary>
        public void Hang(SpriteLibrary.Strip strip, bool flip, Color tint)
        {
            if (strip == null) return;
            if (_hanging == null) _since = Time.unscaledTime;
            _hanging = strip;
            (_texture, _flip, _tint) = (strip.Texture, flip, tint);
            Tick();
        }

        /// <summary>Se ne va: la prossima volta si calerà di nuovo.</summary>
        public void Unhang() => _hanging = null;

        /// <summary>Muove chi è appeso; gli altri stanno fermi.</summary>
        public void Tick()
        {
            if (_hanging == null) return;
            var t = Time.unscaledTime - _since;
            _crop = new Rect((int)(t * _hanging.Fps) % _hanging.Frames * _hanging.Width, 0, _hanging.Width, _hanging.Height);
            // Scende in fretta, passa appena il punto e ci torna.
            _drop = -Mathf.Exp(-3.4f * t) * Mathf.Cos(3.4f * t) + Mathf.Sin(t * 1.1f) * 0.008f;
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
            var at = new Rect((r.width - w) / 2, r.height - h, w, h);
            if (_hanging != null)
            {
                at.y += _drop * h * 1.3f;
                var x = at.x + w * (_flip ? 1 - ThreadAt : ThreadAt);
                SpriteElement.Quad(mgc, new Rect(x - scale / 2, at.y - h * 2, scale, h * 2 + 1), new Color(0.78f, 0.74f, 0.7f) * _tint, Texture2D.whiteTexture, new Rect(0, 0, 1, 1));
            }
            SpriteElement.Quad(mgc, at, _tint, _texture, uv);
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
