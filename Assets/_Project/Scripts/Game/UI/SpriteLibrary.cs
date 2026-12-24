using System;
using System.Collections.Generic;
using UnityEngine;

namespace FreeWarlockPacts.Game.UI
{
    /// <summary>
    /// Carica le strisce di sprite da Resources/Sprites (indice in sprites_index.json).
    /// Le classi e i mostri senza sprite usano quello più simile, colorato.
    /// </summary>
    public static class SpriteLibrary
    {
        [Serializable]
        private class Entry
        {
            public string file;
            public string anim;
            public int frames;
            public int w;
            public int h;
            public int fps;
            public bool loop;
            public int foot;
        }

        [Serializable]
        private class Index
        {
            public Entry[] items;
        }

        public sealed class Strip
        {
            public Texture2D Texture;
            public int Frames;
            public int Width;
            public int Height;
            public int Fps;
            public bool Loop;
            /// <summary>Righe vuote sotto i piedi (pixel della striscia): si abbassa lo sprite di tanto, così i piedi toccano l'ombra.</summary>
            public int Foot;
        }

        private static Dictionary<string, Strip> _strips;

        private static readonly Dictionary<string, string> HeroSprite = new Dictionary<string, string>
        {
            ["Guerriero"] = "guerriero", ["Paladina"] = "guerriero", ["Barbara"] = "guerriero",
            ["Ladra"] = "ladra", ["Ranger"] = "ladra", ["Bardo"] = "ladra",
            ["Maga"] = "maga", ["Chierico"] = "chierico"
        };

        /// <summary>Tinta per le classi che riusano lo sprite di un'altra (bianco = nessuna).</summary>
        public static Color TintFor(string className) => className switch
        {
            "Paladina" => new Color(1f, 0.92f, 0.65f),
            "Barbara" => new Color(1f, 0.72f, 0.6f),
            "Ranger" => new Color(0.7f, 1f, 0.7f),
            "Bardo" => new Color(1f, 0.7f, 0.9f),
            _ => Color.white
        };

        private static readonly Dictionary<string, string> MonsterSprite = new Dictionary<string, string>
        {
            ["Goblin"] = "goblin", ["Lupo"] = "lupo", ["Bandito"] = "bandito", ["Ghoul"] = "ghoul", ["Troll"] = "troll",
            ["Cavaliere decaduto"] = "bandito", ["Viverna"] = "lupo", ["Negromante"] = "ghoul", ["Lich"] = "ghoul", ["Drago antico"] = "troll"
        };

        public static Color MonsterTint(string monster) => monster switch
        {
            "Cavaliere decaduto" => new Color(0.6f, 0.6f, 0.75f),
            "Viverna" => new Color(1f, 0.55f, 0.5f),
            "Negromante" => new Color(0.7f, 0.55f, 0.9f),
            "Lich" => new Color(0.75f, 0.9f, 1f),
            "Drago antico" => new Color(1f, 0.45f, 0.4f),
            _ => Color.white
        };

        /// <summary>Il Lupo guarda a destra, gli altri a sinistra o di fronte. I mostri SRD generati sono frontali: non vanno specchiati.</summary>
        public static bool FacesRight(string spriteKey) => spriteKey == "lupo";

        private static readonly string[] FrontalPrefixes = { "srd-", "f1-", "avv-", "warlock-", "popolano-", "mercante-", "prete-", "signore-", "sovrano-", "lord-" };

        /// <summary>Sprite frontali (quelli generati con PixelLab): restano come sono da qualunque lato.</summary>
        public static bool IsFrontal(string spriteKey)
        {
            if (spriteKey == null) return false;
            foreach (var p in FrontalPrefixes)
                if (spriteKey.StartsWith(p, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Chiave dello sprite tutto suo di un mostro SRD, se è già stato disegnato (Nemici/Srd).</summary>
        private static string OwnKey(Core.Combat.MonsterTemplate t)
        {
            if (!t.IsSrd) return null;
            Load();
            var key = "srd-" + t.Id;
            return _strips.ContainsKey(key + "_idle") || _strips.ContainsKey(key + "_idle-lato") ? key : null;
        }

        private static readonly string[] CommonerLooks = { "guerriero", "ladra", "maga", "chierico" };

        // Personaggi PixelLab (tools/srd/sprite/personaggi.py): avv-<classe>-<razza>-<sesso>, warlock-<lord>-<razza>-<sesso>, popolano-<razza>-<sesso>.
        private static readonly Dictionary<string, string> ClassSlug = new Dictionary<string, string>
        {
            ["Guerriero"] = "guerriero", ["Paladina"] = "paladino", ["Barbara"] = "barbaro", ["Ranger"] = "ranger",
            ["Ladra"] = "ladro", ["Chierico"] = "chierico", ["Maga"] = "mago", ["Bardo"] = "bardo"
        };

        private static readonly Dictionary<string, string> LordSlug = new Dictionary<string, string>
        {
            [Core.Lords.LordCatalog.Divoratore] = "divoratore", [Core.Lords.LordCatalog.Tessitrice] = "tessitrice",
            [Core.Lords.LordCatalog.ReDiCenere] = "cenere", [Core.Lords.LordCatalog.Custode] = "custode"
        };

        public static readonly string[] Races = { "umani", "nani", "elfi", "halfling", "gnomi", "dragonidi", "tiefling", "orchi" };

        private static int Sum(string t)
        {
            var sum = 0;
            foreach (var ch in t ?? "") sum += ch;
            return sum;
        }

        /// <summary>"f" o "m": i nomi della lista degli eroi alternano donna/uomo; gli altri si decidono dall'id.</summary>
        public static string SexOf(Core.Heroes.Hero h)
        {
            var i = System.Array.IndexOf(Core.Heroes.HeroFactory.Names, h.FirstName);
            if (i >= 0) return i % 2 == 0 ? "f" : "m";
            return Sum(h.Id) % 2 == 0 ? "f" : "m";
        }

        /// <summary>La razza del regno dove è nato; chi viene dalle terre selvagge ne prende una dal suo id.</summary>
        public static string RaceOf(Core.Heroes.Hero h) =>
            System.Array.IndexOf(Races, h.Race) >= 0 ? h.Race : Races[Sum(h.Id) % Races.Length];

        /// <summary>
        /// Lo sprite PixelLab di un eroe: quello esatto se c'è, altrimenti lo stesso ruolo con l'altro sesso o un'altra razza
        /// (scelta fissa dal suo id). Null se di quel ruolo non c'è ancora nessuno sprite.
        /// </summary>
        public static string PixelLabKey(Core.Heroes.Hero h)
        {
            Load();
            if (!string.IsNullOrEmpty(h.Look)) return h.Look;
            string role;
            if (h.IsCommoner) role = "popolano";
            else if (h.Class == Core.Heroes.HeroClass.Warlock) role = "warlock-" + (h.Pact != null && LordSlug.TryGetValue(h.Pact.LordId ?? "", out var l) ? l : "divoratore");
            else if (ClassSlug.TryGetValue(h.Class.Name, out var c)) role = "avv-" + c;
            else return null;
            var race = RaceOf(h);
            var sex = SexOf(h);
            var other = sex == "f" ? "m" : "f";
            foreach (var k in new[] { $"{role}-{race}-{sex}", $"{role}-{race}-{other}" })
                if (_strips.ContainsKey(k + "_idle")) return k;
            var start = Sum(h.Id);
            for (var pass = 0; pass < 2; pass++)
                for (var i = 0; i < Races.Length; i++)
                {
                    var k = $"{role}-{Races[(start + i) % Races.Length]}-{(pass == 0 ? sex : other)}";
                    if (_strips.ContainsKey(k + "_idle")) return k;
                }
            // Un warlock di un Lord senza sprite usa quelli di un altro Lord, meglio del disegno vecchio.
            if (role.StartsWith("warlock-", StringComparison.Ordinal))
                foreach (var l2 in LordSlug.Values)
                    foreach (var r in Races)
                        foreach (var sx in new[] { sex, other })
                            if (_strips.ContainsKey($"warlock-{l2}-{r}-{sx}_idle")) return $"warlock-{l2}-{r}-{sx}";
            return null;
        }

        /// <summary>Sprite di un eroe: il suo personaggio PixelLab se c'è; se no il disegno vecchio della classe (i senza classe ne riusano uno scelto dal loro id).</summary>
        public static string KeyFor(Core.Heroes.Hero h)
        {
            var own = PixelLabKey(h);
            if (own != null) return own;
            if (h.Class != Core.Heroes.HeroClass.Warlock) return KeyForHero(h.Class.Name);
            return CommonerLooks[Sum(h.Id) % CommonerLooks.Length];
        }

        /// <summary>Tinta di un eroe: i warlock puri col disegno vecchio prendono un riflesso viola; gli sprite PixelLab nessuna.</summary>
        public static Color TintFor(Core.Heroes.Hero h) =>
            PixelLabKey(h) != null ? Color.white
            : h.Class == Core.Heroes.HeroClass.Warlock ? (h.IsWarlock ? new Color(0.85f, 0.72f, 1f) : Color.white) : TintFor(h.Class.Name);

        /// <summary>La camminata dei personaggi PixelLab è di lato verso destra (le altre animazioni sono frontali).</summary>
        public static bool WalkFacesRight(string spriteKey) => IsFrontal(spriteKey) && Has(spriteKey, "walk");

        /// <summary>Se specchiare la striscia: camminata PixelLab girata verso dove si va, il resto come prima.</summary>
        public static bool FlipFor(string spriteKey, string anim, bool goingLeft, bool defaultFlip) =>
            anim == "walk" && WalkFacesRight(spriteKey) ? goingLeft : defaultFlip;

        public static string KeyForHero(string className) => HeroSprite.TryGetValue(className, out var k) ? k : "guerriero";

        /// <summary>Sprite di un mostro: quelli SRD senza un disegno loro usano quello della loro famiglia.</summary>
        public static string KeyForMonster(Core.Combat.MonsterTemplate t) =>
            OwnKey(t) ?? (t.IsSrd && !MonsterSprite.ContainsKey(t.Name) ? t.Sprite : KeyForMonster(t.Name));

        /// <summary>Tinta di un mostro: i mostri SRD senza disegno proprio prendono il colore del loro tipo.</summary>
        public static Color MonsterTint(Core.Combat.MonsterTemplate t)
        {
            if (OwnKey(t) != null) return Color.white;
            if (!t.IsSrd || MonsterSprite.ContainsKey(t.Name)) return MonsterTint(t.Name);
            return ColorUtility.TryParseHtmlString(t.ColorHex, out var c) ? Color.Lerp(Color.white, c, 0.6f) : Color.white;
        }

        public static string KeyForMonster(string monster)
        {
            foreach (var kv in MonsterSprite)
                if (monster.StartsWith(kv.Key, StringComparison.Ordinal)) return kv.Value;
            return "goblin";
        }

        /// <summary>Vero se esiste proprio quella striscia (senza ripieghi).</summary>
        public static bool Has(string key, string anim)
        {
            Load();
            return _strips.ContainsKey(key + "_" + anim);
        }

        public static Strip Get(string key, string anim)
        {
            Load();
            if (_strips.TryGetValue(key + "_" + anim, out var s)) return s;
            // I mostri nuovi hanno solo le pose girate.
            if (!anim.EndsWith("-lato", StringComparison.Ordinal) && _strips.TryGetValue(key + "_" + anim + "-lato", out var turned)) return turned;
            // Ripieghi: i mostri non hanno "down", "sit", "cast".
            if (anim == "down" || anim == "sit") return Get(key, "idle");
            if (anim == "cast") return Get(key, "attack");
            return _strips.TryGetValue(key + "_idle", out var idle) ? idle : null;
        }

        private static void Load()
        {
            if (_strips != null) return;
            _strips = new Dictionary<string, Strip>();
            var json = Resources.Load<TextAsset>("Sprites/sprites_index");
            if (json == null)
            {
                Debug.LogWarning("[FWP] Resources/Sprites/sprites_index.json non trovato: niente sprite.");
                return;
            }
            var index = JsonUtility.FromJson<Index>("{\"items\":" + json.text + "}");
            foreach (var e in index.items)
            {
                var path = "Sprites/" + e.file.Substring(0, e.file.Length - 4); // senza .png
                var tex = Resources.Load<Texture2D>(path);
                if (tex == null) continue;
                tex.filterMode = FilterMode.Point;
                var name = System.IO.Path.GetFileNameWithoutExtension(e.file); // guerriero_idle_32x32
                var key = name.Substring(0, name.LastIndexOf('_')); // guerriero_idle
                _strips[key] = new Strip { Texture = tex, Frames = Mathf.Max(1, e.frames), Width = e.w, Height = e.h, Fps = Mathf.Max(1, e.fps), Loop = e.loop, Foot = Mathf.Clamp(e.foot, 0, e.h / 2) };
            }
        }
    }
}
