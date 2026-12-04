#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using YamlDotNet.Serialization;
using Yggdrasil.Rules;

namespace Yggdrasil.Catalog
{
    /// <summary>
    /// Reads Unity YAML assets far enough for rules and the battle catalog:
    /// public fields, nested objects, enum integers, and references by guid.
    /// </summary>
    public static class CardAssetLoader
    {
        static readonly object Gate = new object();
        static Session? current;

        public static string ContentRoot
        {
            get
            {
                Ensure();
                return current!.Root;
            }
        }

        public static T? Load<T>(string assetPath) where T : class
        {
            Ensure();
            return current!.Load(assetPath, typeof(T)) as T;
        }

        public static BattleCardCatalog LoadCatalog()
        {
            BattleCardCatalog? catalog = Load<BattleCardCatalog>("Assets/Godwoven/Resources/Battle/BattleCardCatalog.asset");
            if (catalog == null)
                throw new InvalidOperationException("BattleCardCatalog.asset was not found under the Yggdrasil content root.");
            return catalog;
        }

        public static IEnumerable<string> CardAssetPaths()
        {
            Ensure();
            string cards = Path.Combine(ContentRoot, "Assets", "Godwoven", "Cards");
            if (!Directory.Exists(cards)) yield break;
            foreach (string file in Directory.EnumerateFiles(cards, "*.asset", SearchOption.AllDirectories))
                yield return file;
        }

        static void Ensure()
        {
            if (current != null) return;
            lock (Gate)
            {
                if (current == null) current = new Session(FindContentRoot());
            }
        }

        public static string FindContentRoot()
        {
            string[] relative =
            {
                Path.Combine("Yggdrasil", "Content~"),
                Path.Combine("external", "yggdrasil", "Yggdrasil", "Content~"),
                "Content~"
            };
            string[] seeds = { AppContext.BaseDirectory, Directory.GetCurrentDirectory() };
            foreach (string seed in seeds)
            {
                DirectoryInfo? dir = new DirectoryInfo(seed);
                while (dir != null)
                {
                    foreach (string candidate in relative)
                    {
                        string packaged = Path.Combine(dir.FullName, candidate);
                        if (Directory.Exists(Path.Combine(packaged, "Assets", "Godwoven")))
                            return packaged;
                    }
                    if (Directory.Exists(Path.Combine(dir.FullName, "Assets", "Godwoven")))
                        return dir.FullName;
                    dir = dir.Parent;
                }
            }
            throw new InvalidOperationException("Could not find Yggdrasil/Content~/Assets/Godwoven. Set the working directory inside the yggdrasil repo, or place the submodule at external/yggdrasil.");
        }

        sealed class Session
        {
            readonly Dictionary<string, string> guidToPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            readonly Dictionary<string, object> byPath = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            readonly IDeserializer yaml = new DeserializerBuilder().WithAttemptingUnquotedStringTypeDeserialization().Build();

            public Session(string root)
            {
                Root = root;
                string assets = Path.Combine(root, "Assets");
                if (!Directory.Exists(assets)) return;
                foreach (string meta in Directory.EnumerateFiles(assets, "*.meta", SearchOption.AllDirectories))
                {
                    foreach (string line in File.ReadLines(meta))
                    {
                        if (!line.StartsWith("guid:", StringComparison.Ordinal)) continue;
                        string asset = meta.Substring(0, meta.Length - 5);
                        if (File.Exists(asset)) guidToPath[line.Substring(5).Trim()] = asset;
                        break;
                    }
                }
            }

            public string Root { get; }

            public object? Load(string assetPath, Type requested)
            {
                string full = Path.GetFullPath(Path.Combine(Root, assetPath.Replace('/', Path.DirectorySeparatorChar)));
                if (!File.Exists(full)) return null;
                return LoadFile(full, requested);
            }

            object LoadFile(string fullPath, Type requested)
            {
                lock (Gate)
                {
                    object cached;
                    if (byPath.TryGetValue(fullPath, out cached)) return cached;
                    string text = Normalize(File.ReadAllText(fullPath));
                    object parsed = yaml.Deserialize<object>(text);
                    IDictionary? root = parsed as IDictionary;
                    if (root == null || !TryGet(root, "MonoBehaviour", out object? body) || !(body is IDictionary fields))
                        throw new InvalidOperationException("Not a Unity asset: " + fullPath);
                    Type type = requested;
                    if (TryGet(fields, "m_EditorClassIdentifier", out object? identifier) && identifier != null)
                    {
                        Type? declared = ResolveType(identifier.ToString() ?? "");
                        if (declared != null) type = declared;
                    }
                    object instance = Activator.CreateInstance(type)
                        ?? throw new InvalidOperationException("Could not construct " + type.FullName);
                    byPath[fullPath] = instance;
                    Apply(instance, fields);
                    return instance;
                }
            }

            object? LoadGuid(string? guid, Type requested)
            {
                if (string.IsNullOrEmpty(guid) || !guidToPath.TryGetValue(guid, out string path) || !File.Exists(path))
                    return null;
                if (!Path.GetExtension(path).Equals(".asset", StringComparison.OrdinalIgnoreCase))
                    return null;
                return LoadFile(path, requested);
            }

            void Apply(object target, IDictionary map)
            {
                foreach (DictionaryEntry entry in map)
                {
                    string key = entry.Key.ToString() ?? "";
                    if (key.StartsWith("m_", StringComparison.Ordinal) || key == "serializedVersion") continue;
                    FieldInfo? field = target.GetType().GetField(key, BindingFlags.Instance | BindingFlags.Public);
                    if (field == null) continue;
                    field.SetValue(target, ConvertValue(field.FieldType, entry.Value, field.GetValue(target)));
                }
            }

            object? ConvertValue(Type type, object? value, object? current)
            {
                if (value == null) return type.IsValueType ? Activator.CreateInstance(type) : null;
                if (value is IDictionary map)
                {
                    if (TryGet(map, "fileID", out object? fileId))
                        return ResolveReference(type, map, fileId);
                    object nested = current ?? Activator.CreateInstance(type)!;
                    if (type.IsValueType) nested = Activator.CreateInstance(type)!;
                    Apply(nested, map);
                    return nested;
                }
                if (value is IList list && type.IsArray)
                {
                    Type element = type.GetElementType()!;
                    Array array = Array.CreateInstance(element, list.Count);
                    for (int i = 0; i < list.Count; i++)
                        array.SetValue(ConvertValue(element, list[i], null), i);
                    return array;
                }
                if (type == typeof(string)) return Convert.ToString(value, CultureInfo.InvariantCulture);
                if (type == typeof(bool)) return ToBool(value);
                if (type.IsEnum) return Enum.ToObject(type, ToInt64(value));
                if (type == typeof(int)) return (int)ToInt64(value);
                if (type == typeof(long)) return ToInt64(value);
                if (type == typeof(float)) return Convert.ToSingle(value, CultureInfo.InvariantCulture);
                if (type == typeof(double)) return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (type.IsInstanceOfType(value)) return value;
                throw new InvalidOperationException("Cannot assign " + value.GetType().Name + " to " + type.Name);
            }

            object? ResolveReference(Type type, IDictionary map, object? fileId)
            {
                if (fileId == null || ToInt64(fileId) == 0) return null;
                if (type == typeof(CardArtwork)) return CardArtwork.Present;
                if (!type.IsClass || type == typeof(string)) return null;
                TryGet(map, "guid", out object? guid);
                object? loaded = LoadGuid(guid == null ? null : guid.ToString(), type);
                if (loaded != null) return loaded;
                if (type == typeof(CardBorderStyle) || type == typeof(CardMotionProfile))
                    return Activator.CreateInstance(type);
                return null;
            }

            static Type? ResolveType(string identifier)
            {
                int split = identifier.LastIndexOf("::", StringComparison.Ordinal);
                string name = split >= 0 ? identifier.Substring(split + 2) : identifier;
                name = MapName(name);
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type? type = assembly.GetType(name);
                    if (type != null) return type;
                }
                return null;
            }

            static string MapName(string name)
            {
                switch (name)
                {
                    case "Godwoven.CardDefinition": return "Yggdrasil.Rules.CardDefinition";
                    case "Godwoven.CardPracticeSession": return "Yggdrasil.Rules.CardPracticeSession";
                    case "Godwoven.UI.Battle.BattleCardCatalog": return "Yggdrasil.Rules.BattleCardCatalog";
                    case "Godwoven.CardBorderStyle": return "Yggdrasil.Rules.CardBorderStyle";
                    case "Godwoven.CardMotionProfile": return "Yggdrasil.Rules.CardMotionProfile";
                    default: return name;
                }
            }

            static string Normalize(string yaml)
            {
                string[] lines = yaml.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                var kept = new List<string>(lines.Length);
                foreach (string line in lines)
                {
                    if (line.StartsWith("%", StringComparison.Ordinal)) continue;
                    kept.Add(line.StartsWith("---", StringComparison.Ordinal) ? "---" : line);
                }
                return string.Join("\n", kept);
            }

            static bool TryGet(IDictionary map, string key, out object? value)
            {
                foreach (DictionaryEntry entry in map)
                {
                    if (string.Equals(entry.Key == null ? "" : entry.Key.ToString(), key, StringComparison.Ordinal))
                    {
                        value = entry.Value;
                        return true;
                    }
                }
                value = null;
                return false;
            }

            static long ToInt64(object value)
            {
                if (value is string text) return long.Parse(text, CultureInfo.InvariantCulture);
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }

            static bool ToBool(object value)
            {
                if (value is bool bit) return bit;
                if (value is string text) return text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase);
                return ToInt64(value) != 0;
            }
        }
    }
}
