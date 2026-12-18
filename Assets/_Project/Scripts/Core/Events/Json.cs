using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FreeWarlockPacts.Core.Events
{
    /// <summary>Serializzatore JSON minimo (niente dipendenze): basta per i pacchetti da dare all'LLM.</summary>
    public static class Json
    {
        public static string Serialize(object value, bool pretty = false)
        {
            var sb = new StringBuilder();
            Write(sb, value, pretty, 0);
            return sb.ToString();
        }

        private static void Write(StringBuilder sb, object value, bool pretty, int indent)
        {
            switch (value)
            {
                case null:
                    sb.Append("null");
                    return;
                case string s:
                    WriteString(sb, s);
                    return;
                case bool b:
                    sb.Append(b ? "true" : "false");
                    return;
                case int or long or short or byte:
                    sb.Append(System.Convert.ToInt64(value).ToString(CultureInfo.InvariantCulture));
                    return;
                case float or double:
                    sb.Append(System.Convert.ToDouble(value).ToString("0.###", CultureInfo.InvariantCulture));
                    return;
                case IDictionary dict:
                {
                    sb.Append('{');
                    var first = true;
                    foreach (DictionaryEntry e in dict)
                    {
                        if (!first) sb.Append(',');
                        first = false;
                        NewLine(sb, pretty, indent + 1);
                        WriteString(sb, e.Key.ToString());
                        sb.Append(pretty ? ": " : ":");
                        Write(sb, e.Value, pretty, indent + 1);
                    }
                    if (!first) NewLine(sb, pretty, indent);
                    sb.Append('}');
                    return;
                }
                case IEnumerable list:
                {
                    sb.Append('[');
                    var first = true;
                    foreach (var item in list)
                    {
                        if (!first) sb.Append(pretty ? ", " : ",");
                        first = false;
                        Write(sb, item, pretty, indent + 1);
                    }
                    sb.Append(']');
                    return;
                }
                default:
                    WriteString(sb, value.ToString());
                    return;
            }
        }

        private static void NewLine(StringBuilder sb, bool pretty, int indent)
        {
            if (!pretty) return;
            sb.Append('\n');
            sb.Append(' ', indent * 2);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        /// <summary>Estrae il valore stringa di una chiave da una risposta JSON piatta (es. Ollama "response").</summary>
        public static string ExtractString(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var marker = "\"" + key + "\"";
            var i = json.IndexOf(marker, System.StringComparison.Ordinal);
            if (i < 0) return null;
            i = json.IndexOf(':', i + marker.Length);
            if (i < 0) return null;
            i = json.IndexOf('"', i);
            if (i < 0) return null;
            var sb = new StringBuilder();
            for (var j = i + 1; j < json.Length; j++)
            {
                var c = json[j];
                if (c == '"') return sb.ToString();
                if (c == '\\' && j + 1 < json.Length)
                {
                    var n = json[++j];
                    switch (n)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case 'r': break;
                        case 'u' when j + 4 < json.Length:
                            sb.Append((char)int.Parse(json.Substring(j + 1, 4), NumberStyles.HexNumber));
                            j += 4;
                            break;
                        default: sb.Append(n); break;
                    }
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
