using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using SilentHill.Framework.Assets;
using SilentHill.Framework.Core;
using UnityEngine;
using ILogger = SilentHill.Framework.Core.ILogger;
using System.Linq;

namespace SilentHill.Framework.Data
{
    public sealed class DataTableManager
    {
        private readonly IAssetLoader _loader;
        private readonly ILogger _logger;
        private readonly Dictionary<Type, object> _typedCache = new Dictionary<Type, object>();

        public DataTableManager(IAssetLoader loader, ILogger logger)
        {
            _loader = loader;
            _logger = logger;
        }

        public async Task<List<Dictionary<string, string>>> LoadCsvAsDicts(string address)
        {
            var ta = await _loader.LoadAsync<TextAsset>(address);
            if (ta == null || string.IsNullOrEmpty(ta.text)) return new List<Dictionary<string, string>>();
            var lines = ta.text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return new List<Dictionary<string, string>>();
            var headers = ParseCsvLine(lines[0]);
            int dataStart = 1;
            // 如果第二行是类型行（全为基本类型关键字），跳过
            if (lines.Length >= 2)
            {
                var typeRow = ParseCsvLine(lines[1]);
                if (IsTypeRow(typeRow)) dataStart = 2;
            }

            var list = new List<Dictionary<string, string>>(lines.Length - dataStart);
            for (int i = dataStart; i < lines.Length; i++)
            {
                var cells = ParseCsvLine(lines[i]);
                var dict = new Dictionary<string, string>(headers.Count);
                for (int c = 0; c < headers.Count; c++)
                {
                    var key = headers[c];
                    var val = c < cells.Count ? cells[c] : string.Empty;
                    dict[key] = val;
                }
                list.Add(dict);
            }
            return list;
        }

        public async Task<List<T>> GetTableAsync<T>(string address) where T : class, new()
        {
            // 缓存命中
            if (_typedCache.TryGetValue(typeof(T), out var cached) && cached is List<T> typed)
            {
                return typed;
            }

            // 加载并解析
            var ta = await _loader.LoadAsync<TextAsset>(address);
            if (ta == null || string.IsNullOrEmpty(ta.text))
            {
                return new List<T>();
            }

            var lines = ta.text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return new List<T>();

            var headers = ParseCsvLine(lines[0]);
            int dataStart = 1;
            if (lines.Length >= 2)
            {
                var typeRow = ParseCsvLine(lines[1]);
                if (IsTypeRow(typeRow)) dataStart = 2;
            }

            var list = new List<T>(Mathf.Max(0, lines.Length - dataStart));
            var binder = BuildBinder<T>(headers);
            for (int i = dataStart; i < lines.Length; i++)
            {
                var cells = ParseCsvLine(lines[i]);
                var inst = new T();
                binder(inst, cells);
                list.Add(inst);
            }

            _typedCache[typeof(T)] = list;
            return list;
        }

        // 生成字段绑定委托：将 cells 写入到实例字段
        private Action<T, List<string>> BuildBinder<T>(List<string> headers) where T : class
        {
            var type = typeof(T);
            var fields = type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var map = new List<Action<T, List<string>>>();

            for (int col = 0; col < headers.Count; col++)
            {
                var name = (headers[col] ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(name))
                {
                    map.Add(null);
                    continue;
                }
                var field = fields.FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
                if (field == null)
                {
                    map.Add(null);
                    continue;
                }
                // 针对基础类型生成解析
                if (field.FieldType == typeof(int))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count && int.TryParse(cells[col], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v))
                            field.SetValue(obj, v);
                    });
                }
                else if (field.FieldType == typeof(float))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count && float.TryParse(cells[col], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v))
                            field.SetValue(obj, v);
                    });
                }
                else if (field.FieldType == typeof(bool))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count)
                        {
                            var s = cells[col]?.Trim().ToLowerInvariant();
                            field.SetValue(obj, s == "true" || s == "1");
                        }
                    });
                }
                else if (field.FieldType == typeof(string))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count) field.SetValue(obj, cells[col]);
                    });
                }
                else if (field.FieldType == typeof(List<int>))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count)
                        {
                            var list = ParseIntList(cells[col]);
                            field.SetValue(obj, list);
                        }
                    });
                }
                else if (field.FieldType == typeof(List<float>))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count)
                        {
                            var list = ParseFloatList(cells[col]);
                            field.SetValue(obj, list);
                        }
                    });
                }
                else if (field.FieldType == typeof(List<string>))
                {
                    map.Add((obj, cells) =>
                    {
                        if (col < cells.Count)
                        {
                            var list = ParseStringList(cells[col]);
                            field.SetValue(obj, list);
                        }
                    });
                }
                else
                {
                    // 不支持的类型跳过
                    map.Add(null);
                }
            }

            return (obj, cells) =>
            {
                for (int i = 0; i < map.Count; i++)
                {
                    map[i]?.Invoke(obj, cells);
                }
            };
        }

        private static List<string> ParseStringList(string cell)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(cell)) return result;
            var sb = new StringBuilder();
            bool escape = false;
            for (int i = 0; i < cell.Length; i++)
            {
                char c = cell[i];
                if (escape)
                {
                    sb.Append(c);
                    escape = false;
                }
                else if (c == '\\')
                {
                    escape = true;
                }
                else if (c == '|')
                {
                    result.Add(sb.ToString().Trim());
                    sb.Length = 0;
                }
                else
                {
                    sb.Append(c);
                }
            }
            result.Add(sb.ToString().Trim());
            return result;
        }

        private static List<int> ParseIntList(string cell)
        {
            var list = new List<int>();
            foreach (var s in ParseStringList(cell))
            {
                if (int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    list.Add(v);
            }
            return list;
        }

        private static List<float> ParseFloatList(string cell)
        {
            var list = new List<float>();
            foreach (var s in ParseStringList(cell))
            {
                if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    list.Add(v);
            }
            return list;
        }

        public void LogRows(List<Dictionary<string, string>> rows, int max = 20)
        {
            int count = Mathf.Min(max, rows.Count);
            for (int i = 0; i < count; i++)
            {
                var sb = new StringBuilder();
                sb.Append("Row ").Append(i).Append(": ");
                bool first = true;
                foreach (var kv in rows[i])
                {
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(kv.Key).Append("=").Append(kv.Value);
                }
                _logger.Info(sb.ToString());
            }
            if (rows.Count > max)
            {
                _logger.Info($"... total {rows.Count} rows");
            }
        }

        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(line)) { result.Add(string.Empty); return result; }
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else { inQuotes = !inQuotes; }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(sb.ToString()); sb.Length = 0;
                }
                else sb.Append(c);
            }
            result.Add(sb.ToString());
            return result;
        }

        private static bool IsTypeRow(List<string> row)
        {
            if (row == null || row.Count == 0) return false;
            for (int i = 0; i < row.Count; i++)
            {
                var s = (row[i] ?? string.Empty).Trim().ToLowerInvariant();
                if (s != "int" && s != "float" && s != "bool" && s != "string"
                    && s != "list<int>" && s != "list<float>" && s != "list<string>") return false;
            }
            return true;
        }
    }
}


