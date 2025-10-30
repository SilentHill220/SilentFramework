using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace SilentHill.Framework.Tools.Editor
{
    public static class CsvClassGenerator
    {
        private const string CsvRoot = "Assets/Data/CSV";
        private const string GenRoot = "Assets/Scripts/Generated/Data";

        [MenuItem("SilentHill/Data/Generate C# Classes from CSV")]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
            {
                AssetDatabase.CreateFolder("Assets", "Scripts");
            }
            EnsureDir(GenRoot);

            if (!AssetDatabase.IsValidFolder(CsvRoot))
            {
                EditorUtility.DisplayDialog("CSV -> C#", $"未找到 {CsvRoot} 目录。", "OK");
                return;
            }

            var csvPaths = Directory.GetFiles(CsvRoot, "*.csv", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .ToList();
            if (csvPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("CSV -> C#", "未找到 CSV 文件。", "OK");
                return;
            }

            int success = 0, failed = 0;
            foreach (var csv in csvPaths)
            {
                try
                {
                    var rows = ReadCsv(csv);
                    if (rows.Count == 0) continue;
                    var headers = rows[0];
                    var data = rows.Skip(1).ToList();

                    var className = ToPascal(Path.GetFileNameWithoutExtension(csv)) + "Row";
                    var fields = InferFields(headers, data);

                    var code = GenerateClassCode(className, fields);

                    var rel = csv.Substring(CsvRoot.Length).TrimStart('/');
                    var dstDir = Path.GetDirectoryName(rel)?.Replace("\\", "/") ?? string.Empty;
                    var outDir = string.IsNullOrEmpty(dstDir) ? GenRoot : (GenRoot + "/" + dstDir);
                    EnsureDir(outDir);
                    var outPath = Path.Combine(outDir, className + ".cs").Replace('\\', '/');
                    File.WriteAllText(Path.GetFullPath(outPath), code, new UTF8Encoding(false));
                    success++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"CSV->C# 失败: {csv}\n{ex}");
                    failed++;
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("CSV -> C#", $"完成。成功 {success} 个，失败 {failed} 个。", "OK");
        }

        private static void EnsureDir(string assetPathDir)
        {
            var parts = assetPathDir.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                var next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(cur, parts[i]);
                }
                cur = next;
            }
        }

        private static List<List<string>> ReadCsv(string path)
        {
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            var data = new List<List<string>>(lines.Length);
            foreach (var line in lines)
            {
                data.Add(ParseCsvLine(line));
            }
            return data;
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
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    result.Add(sb.ToString());
                    sb.Length = 0;
                }
                else
                {
                    sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result;
        }

        private struct FieldDef { public string Name; public string Type; }

        private static List<FieldDef> InferFields(List<string> headers, List<List<string>> data)
        {
            var fields = new List<FieldDef>(headers.Count);
            for (int col = 0; col < headers.Count; col++)
            {
                string name = ToPascal(Sanitize(headers[col] ?? $"Col{col}"));
                string type = InferTypeForColumn(col, data);
                fields.Add(new FieldDef { Name = name, Type = type });
            }
            return fields;
        }

        private static string InferTypeForColumn(int col, List<List<string>> data)
        {
            bool allInt = true, anyFloat = false, allBool = true;
            foreach (var row in data)
            {
                if (col >= row.Count) continue;
                var s = row[col];
                if (string.IsNullOrEmpty(s)) continue;

                // bool
                var sl = s.Trim().ToLowerInvariant();
                if (!(sl == "true" || sl == "false" || sl == "0" || sl == "1"))
                {
                    allBool = false;
                }

                // int/float
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                {
                    // ok
                }
                else
                {
                    allInt = false;
                    if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                    {
                        anyFloat = true;
                    }
                    else
                    {
                        // string
                        return "string";
                    }
                }
            }

            if (allBool) return "bool";
            if (anyFloat) return "float";
            if (allInt) return "int";
            return "string";
        }

        private static string GenerateClassCode(string className, List<FieldDef> fields)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using System;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.Globalization;");
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine();
            sb.AppendLine("namespace SilentHill.Data");
            sb.AppendLine("{");
            sb.AppendLine($"	public sealed class {className}");
            sb.AppendLine("\t{");
            foreach (var f in fields)
            {
                sb.AppendLine($"\t\tpublic {f.Type} {f.Name};");
            }
            sb.AppendLine();
            // TryParse
            sb.AppendLine($"\t\tpublic static bool TryParse(string[] cells, out {className} row)");
            sb.AppendLine("\t\t{");
            sb.AppendLine($"\t\t\trow = new {className}();");
            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                sb.AppendLine($"\t\t\tif (cells.Length > {i})");
                if (f.Type == "int")
                {
                    sb.AppendLine($"\t\t\t\tint.TryParse(cells[{i}], NumberStyles.Integer, CultureInfo.InvariantCulture, out row.{f.Name});");
                }
                else if (f.Type == "float")
                {
                    sb.AppendLine($"\t\t\t\tfloat.TryParse(cells[{i}], NumberStyles.Float, CultureInfo.InvariantCulture, out row.{f.Name});");
                }
                else if (f.Type == "bool")
                {
                    sb.AppendLine($"\t\t\t\tvar _b = cells[{i}]?.Trim().ToLowerInvariant();");
                    sb.AppendLine($"\t\t\t\trow.{f.Name} = (_b == \"true\" || _b == \"1\");");
                }
                else
                {
                    sb.AppendLine($"\t\t\t\trow.{f.Name} = cells[{i}];");
                }
            }
            sb.AppendLine("\t\t\treturn true;");
            sb.AppendLine("\t\t}");
            sb.AppendLine();
            // LoadFromCsv
            sb.AppendLine($"\t\tpublic static List<{className}> LoadFromCsv(TextAsset csv)");
            sb.AppendLine("\t\t{");
            sb.AppendLine($"\t\t\tvar list = new List<{className}>();");
            sb.AppendLine("\t\t\tif (csv == null || string.IsNullOrEmpty(csv.text)) return list;");
            sb.AppendLine("\t\t\tvar lines = csv.text.Split(new[] { '\\n', '\\r' }, StringSplitOptions.RemoveEmptyEntries);");
            sb.AppendLine("\t\t\tfor (int i = 1; i < lines.Length; i++) // skip header");
            sb.AppendLine("\t\t\t{\n\t\t\t\tvar cells = ParseLine(lines[i]);\n\t\t\t\tif (TryParse(cells, out var row)) list.Add(row);\n\t\t\t}");
            sb.AppendLine($"\t\t\treturn list;");
            sb.AppendLine("\t\t}");
            // helper parse
            sb.AppendLine("\t\tprivate static string[] ParseLine(string line)");
            sb.AppendLine("\t\t{\n\t\t\tvar tmp = new List<string>();\n\t\t\tbool inQ = false; var sb = new System.Text.StringBuilder();\n\t\t\tfor (int i=0;i<line.Length;i++){char c=line[i]; if(c=='\"'){ if(inQ && i+1<line.Length && line[i+1]=='\"'){sb.Append('\"'); i++;} else inQ=!inQ;} else if(c==',' && !inQ){ tmp.Add(sb.ToString()); sb.Length=0;} else { sb.Append(c);} } tmp.Add(sb.ToString()); return tmp.ToArray();\n\t\t}");
            sb.AppendLine("\t}");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string ToPascal(string name)
        {
            var parts = Regex.Split(name, "[^A-Za-z0-9]+").Where(p => p.Length > 0).ToArray();
            if (parts.Length == 0) return "Class";
            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                sb.Append(char.ToUpperInvariant(p[0]));
                if (p.Length > 1) sb.Append(p.Substring(1));
            }
            return sb.ToString();
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "Field";
            s = s.Trim();
            // 首字符不能为数字
            if (char.IsDigit(s[0])) s = "F" + s;
            return s;
        }
    }
}


