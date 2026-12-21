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

        private static readonly string[] FrontalPrefixes = { "srd-", "avv-", "warlock-", "popolano-", "mercante-", "prete-", "signore-", "sovrano-", "lord-" };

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
            return _strips.ContainsKey(key + "_idle") ? key : null;
        }

        private static readonly string[] CommonerLooks = { "guerriero", "ladra", "maga", "chierico" };

        /// <summary>Sprite di un eroe. Chi è senza classe (o warlock puro) riusa un aspetto scelto dal suo id, così i quattro candidati non sono uguali.</summary>
        public static string KeyFor(Core.Heroes.Hero h)
        {
            if (h.Class != Core.Heroes.HeroClass.Warlock) return KeyForHero(h.Class.Name);
            var sum = 0;
            foreach (var ch in h.Id) sum += ch;
            return CommonerLooks[sum % CommonerLooks.Length];
        }

        /// <summary>Tinta di un eroe: i warlock puri prendono un riflesso viola, i popolani nessuno.</summary>
        public static Color TintFor(Core.Heroes.Hero h) =>
            h.Class == Core.Heroes.HeroClass.Warlock ? (h.IsWarlock ? new Color(0.85f, 0.72f, 1f) : Color.white) : TintFor(h.Class.Name);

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
                _strips[key] = new Strip { Texture = tex, Frames = Mathf.Max(1, e.frames), Width = e.w, Height = e.h, Fps = Mathf.Max(1, e.fps), Loop = e.loop };
            }
        }
    }
}
