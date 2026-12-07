#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Yggdrasil.Meta
{
    public sealed class MetaState
    {
        public string DisplayName;
        public int AccountLevel;
        public int AccountXp;
        public int XpToNext;
        public string RankTier;
        public int RankStars;
        public bool TutorialCompleted;
        public int Gold;
        public int Ichor;
        public int Essence;
        public int ChestsSinceEpic;
        public int ChestsSinceLegendary;
        public ulong RngState;
        public int FreeCharges;
        public DateTime? NextFreeAtUtc;
        public DateTime CreatedAtUtc;
        public Dictionary<string, int> Owned = new Dictionary<string, int>(StringComparer.Ordinal);

        public int GetCurrency(CurrencyType currency)
        {
            if (currency == CurrencyType.Gold) return Gold;
            if (currency == CurrencyType.Ichor) return Ichor;
            return Essence;
        }

        public void SetCurrency(CurrencyType currency, int amount)
        {
            if (currency == CurrencyType.Gold) Gold = amount;
            else if (currency == CurrencyType.Ichor) Ichor = amount;
            else Essence = amount;
        }
    }

    public interface IMetaStateStore
    {
        string Load();
        void Save(string json);
    }

    public sealed class MemoryMetaStateStore : IMetaStateStore
    {
        string json;

        public string Load()
        {
            return json;
        }

        public void Save(string value)
        {
            json = value;
        }
    }

    public static class MetaStateJson
    {
        public static string Write(MetaState state)
        {
            var builder = new StringBuilder(512);
            builder.Append('{');
            var writer = new JsonWriter(builder);
            writer.String("displayName", state.DisplayName);
            writer.Int("accountLevel", state.AccountLevel);
            writer.Int("accountXp", state.AccountXp);
            writer.Int("xpToNext", state.XpToNext);
            writer.String("rankTier", state.RankTier);
            writer.Int("rankStars", state.RankStars);
            writer.Bool("tutorialCompleted", state.TutorialCompleted);
            writer.Int("gold", state.Gold);
            writer.Int("ichor", state.Ichor);
            writer.Int("essence", state.Essence);
            writer.Int("chestsSinceEpic", state.ChestsSinceEpic);
            writer.Int("chestsSinceLegendary", state.ChestsSinceLegendary);
            writer.String("rngState", state.RngState.ToString(CultureInfo.InvariantCulture));
            writer.Int("freeCharges", state.FreeCharges);
            if (state.NextFreeAtUtc.HasValue) writer.String("nextFreeAtUtc", FormatTime(state.NextFreeAtUtc.Value));
            else writer.Null("nextFreeAtUtc");
            writer.String("createdAtUtc", FormatTime(state.CreatedAtUtc));
            writer.Owned(state.Owned);
            builder.Append('}');
            return builder.ToString();
        }

        public static MetaState Read(string json)
        {
            JsonValue root = new JsonParser(json).Parse();
            if (root.Kind != JsonKind.Object)
                throw new InvalidOperationException("Meta state must be a JSON object.");

            Dictionary<string, JsonValue> fields = root.Object;
            var state = new MetaState();
            state.DisplayName = RequiredString(fields, "displayName");
            state.AccountLevel = RequiredInt(fields, "accountLevel");
            state.AccountXp = RequiredInt(fields, "accountXp");
            state.XpToNext = RequiredInt(fields, "xpToNext");
            state.RankTier = RequiredString(fields, "rankTier");
            state.RankStars = RequiredInt(fields, "rankStars");
            state.TutorialCompleted = RequiredBool(fields, "tutorialCompleted");
            state.Gold = RequiredInt(fields, "gold");
            state.Ichor = RequiredInt(fields, "ichor");
            state.Essence = RequiredInt(fields, "essence");
            state.ChestsSinceEpic = RequiredInt(fields, "chestsSinceEpic");
            state.ChestsSinceLegendary = RequiredInt(fields, "chestsSinceLegendary");
            state.RngState = ulong.Parse(RequiredString(fields, "rngState"), CultureInfo.InvariantCulture);
            state.FreeCharges = RequiredInt(fields, "freeCharges");
            state.NextFreeAtUtc = OptionalTime(fields, "nextFreeAtUtc");
            state.CreatedAtUtc = RequiredTime(fields, "createdAtUtc");
            state.Owned = ReadOwned(fields);
            return state;
        }

        public static string FormatTime(DateTime time)
        {
            return time.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        }

        static Dictionary<string, int> ReadOwned(Dictionary<string, JsonValue> fields)
        {
            var owned = new Dictionary<string, int>(StringComparer.Ordinal);
            JsonValue value;
            if (!fields.TryGetValue("owned", out value) || value.Kind == JsonKind.Null) return owned;
            if (value.Kind != JsonKind.Array)
                throw new InvalidOperationException("Meta state field 'owned' must be an array.");

            for (int i = 0; i < value.Array.Count; i++)
            {
                JsonValue item = value.Array[i];
                if (item.Kind != JsonKind.Object)
                    throw new InvalidOperationException("Owned card entries must be objects.");
                string id = RequiredString(item.Object, "id");
                int count = RequiredInt(item.Object, "count");
                owned[id] = count;
            }

            return owned;
        }

        static string RequiredString(Dictionary<string, JsonValue> fields, string name)
        {
            JsonValue value = Required(fields, name);
            if (value.Kind != JsonKind.String)
                throw new InvalidOperationException("Meta state field '" + name + "' must be a string.");
            return value.String;
        }

        static int RequiredInt(Dictionary<string, JsonValue> fields, string name)
        {
            JsonValue value = Required(fields, name);
            if (value.Kind != JsonKind.Number)
                throw new InvalidOperationException("Meta state field '" + name + "' must be a number.");
            return (int)value.Number;
        }

        static bool RequiredBool(Dictionary<string, JsonValue> fields, string name)
        {
            JsonValue value = Required(fields, name);
            if (value.Kind != JsonKind.Bool)
                throw new InvalidOperationException("Meta state field '" + name + "' must be a bool.");
            return value.Bool;
        }

        static DateTime RequiredTime(Dictionary<string, JsonValue> fields, string name)
        {
            return ParseTime(RequiredString(fields, name));
        }

        static DateTime? OptionalTime(Dictionary<string, JsonValue> fields, string name)
        {
            JsonValue value;
            if (!fields.TryGetValue(name, out value) || value.Kind == JsonKind.Null) return null;
            if (value.Kind != JsonKind.String)
                throw new InvalidOperationException("Meta state field '" + name + "' must be a string or null.");
            return ParseTime(value.String);
        }

        static DateTime ParseTime(string text)
        {
            DateTime time = DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            if (time.Kind == DateTimeKind.Utc) return time;
            if (time.Kind == DateTimeKind.Local) return time.ToUniversalTime();
            return DateTime.SpecifyKind(time, DateTimeKind.Utc);
        }

        static JsonValue Required(Dictionary<string, JsonValue> fields, string name)
        {
            JsonValue value;
            if (!fields.TryGetValue(name, out value))
                throw new InvalidOperationException("Meta state is missing '" + name + "'.");
            return value;
        }
    }

    enum JsonKind { Null, Bool, Number, String, Object, Array }

    sealed class JsonValue
    {
        public JsonKind Kind;
        public bool Bool;
        public long Number;
        public string String;
        public Dictionary<string, JsonValue> Object;
        public List<JsonValue> Array;
    }

    sealed class JsonWriter
    {
        readonly StringBuilder builder;
        bool first = true;

        public JsonWriter(StringBuilder builder)
        {
            this.builder = builder;
        }

        public void String(string name, string value)
        {
            Key(name);
            AppendEscaped(builder, value);
        }

        public void Int(string name, int value)
        {
            Key(name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public void Bool(string name, bool value)
        {
            Key(name);
            builder.Append(value ? "true" : "false");
        }

        public void Null(string name)
        {
            Key(name);
            builder.Append("null");
        }

        public void Owned(Dictionary<string, int> owned)
        {
            Key("owned");
            builder.Append('[');
            bool firstItem = true;
            var ids = new List<string>(owned.Keys);
            ids.Sort(StringComparer.Ordinal);
            for (int i = 0; i < ids.Count; i++)
            {
                if (!firstItem) builder.Append(',');
                firstItem = false;
                builder.Append("{\"id\":");
                AppendEscaped(builder, ids[i]);
                builder.Append(",\"count\":");
                builder.Append(owned[ids[i]].ToString(CultureInfo.InvariantCulture));
                builder.Append('}');
            }
            builder.Append(']');
        }

        void Key(string name)
        {
            if (!first) builder.Append(',');
            first = false;
            AppendEscaped(builder, name);
            builder.Append(':');
        }

        public static void AppendEscaped(StringBuilder builder, string value)
        {
            builder.Append('"');
            if (value != null)
            {
                for (int i = 0; i < value.Length; i++)
                {
                    char c = value[i];
                    if (c == '"') builder.Append("\\\"");
                    else if (c == '\\') builder.Append("\\\\");
                    else if (c == '\n') builder.Append("\\n");
                    else if (c == '\r') builder.Append("\\r");
                    else if (c == '\t') builder.Append("\\t");
                    else if (c < 32) builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else builder.Append(c);
                }
            }
            builder.Append('"');
        }
    }

    sealed class JsonParser
    {
        readonly string text;
        int index;

        public JsonParser(string text)
        {
            this.text = text ?? "";
        }

        public JsonValue Parse()
        {
            JsonValue value = Read();
            Skip();
            if (index != text.Length)
                throw new InvalidOperationException("Unexpected trailing data in meta state JSON.");
            return value;
        }

        JsonValue Read()
        {
            Skip();
            if (index >= text.Length)
                throw new InvalidOperationException("Unexpected end of meta state JSON.");

            char c = text[index];
            if (c == '{') return ReadObject();
            if (c == '[') return ReadArray();
            if (c == '"') return new JsonValue { Kind = JsonKind.String, String = ReadString() };
            if (c == 't' || c == 'f') return ReadBool();
            if (c == 'n') return ReadNull();
            return ReadNumber();
        }

        JsonValue ReadObject()
        {
            index++;
            var map = new Dictionary<string, JsonValue>(StringComparer.Ordinal);
            Skip();
            if (Consume('}')) return new JsonValue { Kind = JsonKind.Object, Object = map };
            while (true)
            {
                Skip();
                if (index >= text.Length || text[index] != '"')
                    throw new InvalidOperationException("Expected a JSON object key.");
                string key = ReadString();
                Skip();
                Expect(':');
                map[key] = Read();
                Skip();
                if (Consume('}')) return new JsonValue { Kind = JsonKind.Object, Object = map };
                Expect(',');
            }
        }

        JsonValue ReadArray()
        {
            index++;
            var list = new List<JsonValue>();
            Skip();
            if (Consume(']')) return new JsonValue { Kind = JsonKind.Array, Array = list };
            while (true)
            {
                list.Add(Read());
                Skip();
                if (Consume(']')) return new JsonValue { Kind = JsonKind.Array, Array = list };
                Expect(',');
            }
        }

        string ReadString()
        {
            index++;
            var builder = new StringBuilder();
            while (index < text.Length)
            {
                char c = text[index++];
                if (c == '"') return builder.ToString();
                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }

                if (index >= text.Length)
                    throw new InvalidOperationException("Unterminated escape in meta state JSON.");
                char escaped = text[index++];
                if (escaped == '"' || escaped == '\\' || escaped == '/') builder.Append(escaped);
                else if (escaped == 'b') builder.Append('\b');
                else if (escaped == 'f') builder.Append('\f');
                else if (escaped == 'n') builder.Append('\n');
                else if (escaped == 'r') builder.Append('\r');
                else if (escaped == 't') builder.Append('\t');
                else if (escaped == 'u')
                {
                    if (index + 4 > text.Length)
                        throw new InvalidOperationException("Short unicode escape in meta state JSON.");
                    int code = int.Parse(text.Substring(index, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    builder.Append((char)code);
                    index += 4;
                }
                else throw new InvalidOperationException("Unknown escape in meta state JSON.");
            }

            throw new InvalidOperationException("Unterminated string in meta state JSON.");
        }

        JsonValue ReadBool()
        {
            if (Match("true")) return new JsonValue { Kind = JsonKind.Bool, Bool = true };
            if (Match("false")) return new JsonValue { Kind = JsonKind.Bool, Bool = false };
            throw new InvalidOperationException("Expected a JSON bool.");
        }

        JsonValue ReadNull()
        {
            if (!Match("null")) throw new InvalidOperationException("Expected JSON null.");
            return new JsonValue { Kind = JsonKind.Null };
        }

        JsonValue ReadNumber()
        {
            int start = index;
            if (text[index] == '-') index++;
            if (index >= text.Length || !char.IsDigit(text[index]))
                throw new InvalidOperationException("Expected a JSON number.");
            while (index < text.Length && char.IsDigit(text[index])) index++;
            long number = long.Parse(text.Substring(start, index - start), CultureInfo.InvariantCulture);
            return new JsonValue { Kind = JsonKind.Number, Number = number };
        }

        bool Match(string literal)
        {
            if (index + literal.Length > text.Length) return false;
            if (string.CompareOrdinal(text, index, literal, 0, literal.Length) != 0) return false;
            index += literal.Length;
            return true;
        }

        void Expect(char expected)
        {
            if (!Consume(expected))
                throw new InvalidOperationException("Expected '" + expected + "' in meta state JSON.");
        }

        bool Consume(char expected)
        {
            if (index < text.Length && text[index] == expected)
            {
                index++;
                return true;
            }
            return false;
        }

        void Skip()
        {
            while (index < text.Length && char.IsWhiteSpace(text[index])) index++;
        }
    }
}
