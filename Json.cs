using System;
using System.Collections;
using System.Globalization;
using System.Text;

namespace Discofi
{
    public sealed class JsonObject
    {
        private Hashtable values = new Hashtable();

        public void Put(string key, object value) { values[key] = value; }

        public bool Has(string key) { return values.ContainsKey(key); }

        public object Get(string key) { return values.ContainsKey(key) ? values[key] : null; }

        public string GetString(string key)
        {
            object value = Get(key);
            return value == null ? null : value.ToString();
        }

        public bool GetBool(string key, bool defaultValue)
        {
            object value = Get(key);
            if (value is bool) return (bool)value;
            if (value is string) return ((string)value).ToLower() == "true";
            return defaultValue;
        }

        public JsonObject GetObject(string key)
        {
            object value = Get(key);
            return value as JsonObject;
        }

        public JsonArray GetArray(string key)
        {
            object value = Get(key);
            return value as JsonArray;
        }
    }

    public sealed class JsonArray
    {
        private ArrayList values = new ArrayList();
        public int Count { get { return values.Count; } }
        public void Add(object value) { values.Add(value); }
        public object Get(int index) { return values[index]; }
        public JsonObject GetObject(int index) { return values[index] as JsonObject; }
    }

    public sealed class Json
    {
        private Json() { }

        public static object Parse(string text)
        {
            if (text == null) throw new ArgumentNullException("text");
            Parser parser = new Parser(text);
            object value = parser.ParseValue();
            parser.SkipWhitespace();
            if (parser.AtEnd == false) throw new FormatException("Unexpected JSON data");
            return value;
        }

        public static string Serialize(object value)
        {
            StringBuilder output = new StringBuilder();
            Write(output, value);
            return output.ToString();
        }

        private static void Write(StringBuilder output, object value)
        {
            if (value == null) output.Append("null");
            else if (value is string) { output.Append('"'); Escape(output, (string)value); output.Append('"'); }
            else if (value is bool) output.Append((bool)value ? "true" : "false");
            else if (value is JsonObject)
            {
                throw new NotSupportedException("Use JsonWriter with object keys");
            }
            else if (value is Hashtable)
            {
                output.Append('{');
                bool first = true;
                foreach (DictionaryEntry entry in (Hashtable)value)
                {
                    if (!first) output.Append(',');
                    first = false;
                    output.Append('"'); Escape(output, entry.Key.ToString()); output.Append('"');
                    output.Append(':');
                    Write(output, entry.Value);
                }
                output.Append('}');
            }
            else if (value is ArrayList)
            {
                output.Append('[');
                ArrayList list = (ArrayList)value;
                for (int i = 0; i < list.Count; i++)
                {
                    if (i != 0) output.Append(',');
                    Write(output, list[i]);
                }
                output.Append(']');
            }
            else output.Append(value.ToString());
        }

        private static void Escape(StringBuilder output, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '"': output.Append("\\\""); break;
                    case '\\': output.Append("\\\\"); break;
                    case '\b': output.Append("\\b"); break;
                    case '\f': output.Append("\\f"); break;
                    case '\n': output.Append("\\n"); break;
                    case '\r': output.Append("\\r"); break;
                    case '\t': output.Append("\\t"); break;
                    default:
                        if (c < 32) output.Append("\\u" + ((int)c).ToString("x4"));
                        else output.Append(c);
                        break;
                }
            }
        }

        private sealed class Parser
        {
            private string text;
            private int index;
            public bool AtEnd { get { return index >= text.Length; } }

            public Parser(string text) { this.text = text; }

            public object ParseValue()
            {
                SkipWhitespace();
                if (AtEnd) throw new FormatException("Unexpected end of JSON");
                char c = text[index];
                if (c == '{') return ParseObject();
                if (c == '[') return ParseArray();
                if (c == '"') return ParseString();
                if (c == '-' || char.IsDigit(c)) return ParseNumber();
                if (text.Substring(index).StartsWith("true")) { index += 4; return true; }
                if (text.Substring(index).StartsWith("false")) { index += 5; return false; }
                if (text.Substring(index).StartsWith("null")) { index += 4; return null; }
                throw new FormatException("Invalid JSON");
            }

            public void SkipWhitespace()
            {
                while (!AtEnd && char.IsWhiteSpace(text[index])) index++;
            }

            private JsonObject ParseObject()
            {
                index++;
                JsonObject obj = new JsonObject();
                SkipWhitespace();
                if (!AtEnd && text[index] == '}') { index++; return obj; }
                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || text[index] != '"') throw new FormatException("Invalid JSON object");
                    string key = (string)ParseString();
                    SkipWhitespace();
                    if (AtEnd || text[index] != ':') throw new FormatException("Invalid JSON object");
                    index++;
                    obj.Put(key, ParseValue());
                    SkipWhitespace();
                    if (AtEnd) throw new FormatException("Invalid JSON object");
                    if (text[index] == '}') { index++; return obj; }
                    if (text[index] != ',') throw new FormatException("Invalid JSON object");
                    index++;
                }
            }

            private JsonArray ParseArray()
            {
                index++;
                JsonArray arr = new JsonArray();
                SkipWhitespace();
                if (!AtEnd && text[index] == ']') { index++; return arr; }
                while (true)
                {
                    arr.Add(ParseValue());
                    SkipWhitespace();
                    if (AtEnd) throw new FormatException("Invalid JSON array");
                    if (text[index] == ']') { index++; return arr; }
                    if (text[index] != ',') throw new FormatException("Invalid JSON array");
                    index++;
                }
            }

            private string ParseString()
            {
                index++;
                StringBuilder outText = new StringBuilder();
                while (!AtEnd)
                {
                    char c = text[index++];
                    if (c == '"') return outText.ToString();
                    if (c != '\\') { outText.Append(c); continue; }
                    if (AtEnd) throw new FormatException("Invalid JSON string");
                    c = text[index++];
                    switch (c)
                    {
                        case '"': outText.Append('"'); break;
                        case '\\': outText.Append('\\'); break;
                        case '/': outText.Append('/'); break;
                        case 'b': outText.Append('\b'); break;
                        case 'f': outText.Append('\f'); break;
                        case 'n': outText.Append('\n'); break;
                        case 'r': outText.Append('\r'); break;
                        case 't': outText.Append('\t'); break;
                        case 'u':
                            if (index + 4 > text.Length) throw new FormatException("Invalid unicode");
                            outText.Append((char)Convert.ToInt32(text.Substring(index, 4), 16));
                            index += 4;
                            break;
                        default: throw new FormatException("Invalid JSON escape");
                    }
                }
                throw new FormatException("Unterminated JSON string");
            }

            private object ParseNumber()
            {
                int start = index;
                if (text[index] == '-') index++;
                while (!AtEnd && char.IsDigit(text[index])) index++;
                if (!AtEnd && text[index] == '.') { index++; while (!AtEnd && char.IsDigit(text[index])) index++; }
                if (!AtEnd && (text[index] == 'e' || text[index] == 'E'))
                {
                    index++;
                    if (!AtEnd && (text[index] == '+' || text[index] == '-')) index++;
                    while (!AtEnd && char.IsDigit(text[index])) index++;
                }
                string number = text.Substring(start, index - start);
                try { return Convert.ToDouble(number, CultureInfo.InvariantCulture); }
                catch { throw new FormatException("Invalid JSON number"); }
            }
        }
    }
}
