using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace SilentHill.Framework.Tools.Editor
{
    public static class CsvToXlsxTool
    {
        private const string CsvRoot = "Assets/Data/CSV";
        private const string XlsxRoot = "Assets/Data/EXCEL";
        private const string ByteRoot = "Assets/Data/Byte";

        [MenuItem("SilentHill/Data/CSV -> XLSX (to Assets/Data/EXCEL)")]
        public static void ConvertAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
            {
                EditorUtility.DisplayDialog("CSV -> XLSX", "未找到 Assets/Data 目录。", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(CsvRoot))
            {
                EditorUtility.DisplayDialog("CSV -> XLSX", $"未找到 {CsvRoot} 目录。", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(XlsxRoot))
            {
                AssetDatabase.CreateFolder("Assets/Data", "EXCEL");
            }

            var csvPaths = Directory.GetFiles(CsvRoot, "*.csv", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .ToList();
            if (csvPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("CSV -> XLSX", "CSV 文件为空。", "OK");
                return;
            }

            // 反射尝试加载 EPPlus（OfficeOpenXml.ExcelPackage）
            var excelPackageType = Type.GetType("OfficeOpenXml.ExcelPackage, EPPlus");

            // EPPlus 需要设置 LicenseContext
            if (excelPackageType != null)
            {
                try
                {
                    var licenseCtxType = Type.GetType("OfficeOpenXml.LicenseContext, EPPlus");
                    var excelPackageStatic = excelPackageType;
                    var prop = excelPackageStatic.GetProperty("LicenseContext", BindingFlags.Public | BindingFlags.Static);
                    if (prop != null && licenseCtxType != null)
                    {
                        var nonCommercial = Enum.Parse(licenseCtxType, "NonCommercial");
                        prop.SetValue(null, nonCommercial);
                    }
                }
                catch { /* 忽略设置失败 */ }
            }

            int success = 0, failed = 0;
            foreach (var csvPath in csvPaths)
            {
                try
                {
                    var rows = ReadCsv(csvPath);
                    var rel = csvPath.Substring(CsvRoot.Length).TrimStart('/');
                    var nameNoExt = Path.GetFileNameWithoutExtension(rel);
                    var dstDir = Path.GetDirectoryName(rel)?.Replace("\\", "/") ?? string.Empty;
                    var outDir = XlsxRoot + (string.IsNullOrEmpty(dstDir) ? string.Empty : "/" + dstDir);
                    EnsureDir(outDir);
                    var outPath = Path.Combine(outDir, nameNoExt + ".xlsx").Replace('\\', '/');

                    // 在第一行表头下方插入一行类型提示（int/float/bool/string），便于查看与后续处理
                    var rowsWithTypes = InsertTypeRow(rows);

                    if (excelPackageType != null)
                    {
                        WriteXlsxWithEpplus(excelPackageType, rowsWithTypes, outPath);
                    }
                    else
                    {
                        WriteXlsxWithoutLib(rowsWithTypes, outPath, Path.GetFileNameWithoutExtension(nameNoExt));
                    }
                    success++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"CSV->XLSX 失败: {csvPath}\n{ex}");
                    failed++;
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("CSV -> XLSX", $"完成。成功 {success} 个，失败 {failed} 个。", "OK");
        }

        [MenuItem("SilentHill/Data/CSV -> BYTES (to Assets/Data/Byte)")]
        public static void ConvertCsvToBytesAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
            {
                EditorUtility.DisplayDialog("CSV -> BYTES", "未找到 Assets/Data 目录。", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(CsvRoot))
            {
                EditorUtility.DisplayDialog("CSV -> BYTES", $"未找到 {CsvRoot} 目录。", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(ByteRoot))
            {
                AssetDatabase.CreateFolder("Assets/Data", "Byte");
            }

            var csvPaths = Directory.GetFiles(CsvRoot, "*.csv", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .ToList();
            if (csvPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("CSV -> BYTES", "CSV 文件为空。", "OK");
                return;
            }

            int success = 0, failed = 0;
            foreach (var csvPath in csvPaths)
            {
                try
                {
                    var rel = csvPath.Substring(CsvRoot.Length).TrimStart('/');
                    var nameNoExt = Path.GetFileNameWithoutExtension(rel);
                    var dstDir = Path.GetDirectoryName(rel)?.Replace("\\", "/") ?? string.Empty;
                    var outDir = ByteRoot + (string.IsNullOrEmpty(dstDir) ? string.Empty : "/" + dstDir);
                    EnsureDir(outDir);
                    var outPath = Path.Combine(outDir, nameNoExt + ".bytes").Replace('\\', '/');

                    var text = File.ReadAllText(csvPath, new UTF8Encoding(false));
                    var bytes = new UTF8Encoding(false).GetBytes(text);
                    var sysPath = Path.GetFullPath(outPath);
                    var dir = Path.GetDirectoryName(sysPath);
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllBytes(sysPath, bytes);
                    success++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"CSV->BYTES 失败: {csvPath}\n{ex}");
                    failed++;
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("CSV -> BYTES", $"完成。成功 {success} 个，失败 {failed} 个。", "OK");
        }

        [MenuItem("SilentHill/Data/EXCEL -> CSV (to Assets/Data/CSV)")]
        public static void ConvertExcelToCsvAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
            {
                EditorUtility.DisplayDialog("XLSX -> CSV", "未找到 Assets/Data 目录。", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(XlsxRoot))
            {
                EditorUtility.DisplayDialog("XLSX -> CSV", $"未找到 {XlsxRoot} 目录。", "OK");
                return;
            }
            if (!AssetDatabase.IsValidFolder(CsvRoot))
            {
                AssetDatabase.CreateFolder("Assets/Data", "CSV");
            }

            var xlsxPaths = Directory.GetFiles(XlsxRoot, "*.xlsx", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .ToList();
            if (xlsxPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("XLSX -> CSV", "未找到 .xlsx 文件。", "OK");
                return;
            }

            var excelPackageType = Type.GetType("OfficeOpenXml.ExcelPackage, EPPlus");
            int success = 0, failed = 0;
            foreach (var xlsx in xlsxPaths)
            {
                try
                {
                    var rel = xlsx.Substring(XlsxRoot.Length).TrimStart('/');
                    var nameNoExt = Path.GetFileNameWithoutExtension(rel);
                    var dstDir = Path.GetDirectoryName(rel)?.Replace("\\", "/") ?? string.Empty;
                    var outDir = CsvRoot + (string.IsNullOrEmpty(dstDir) ? string.Empty : "/" + dstDir);
                    EnsureDir(outDir);
                    var outPath = Path.Combine(outDir, nameNoExt + ".csv").Replace('\\', '/');

                    List<List<string>> rows;
                    if (excelPackageType != null)
                    {
                        rows = ReadXlsxWithEpplus(excelPackageType, xlsx);
                    }
                    else
                    {
                        rows = ReadXlsxWithoutLib(xlsx);
                    }
                    WriteCsv(outPath, rows);
                    success++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"XLSX->CSV 失败: {xlsx}\n{ex}");
                    failed++;
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("XLSX -> CSV", $"完成。成功 {success} 个，失败 {failed} 个。", "OK");
        }

        [MenuItem("SilentHill/Data/Annotate XLSX Type Row (in Assets/Data/EXCEL)")]
        public static void AnnotateXlsxTypeRow()
        {
            if (!AssetDatabase.IsValidFolder(XlsxRoot))
            {
                EditorUtility.DisplayDialog("Annotate XLSX", $"未找到 {XlsxRoot} 目录。", "OK");
                return;
            }
            var xlsxPaths = Directory.GetFiles(XlsxRoot, "*.xlsx", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .ToList();
            if (xlsxPaths.Count == 0)
            {
                EditorUtility.DisplayDialog("Annotate XLSX", "未找到 .xlsx 文件。", "OK");
                return;
            }

            var excelPackageType = Type.GetType("OfficeOpenXml.ExcelPackage, EPPlus");
            int success = 0, failed = 0;
            foreach (var xlsx in xlsxPaths)
            {
                try
                {
                    // 读取
                    var rows = excelPackageType != null ? ReadXlsxWithEpplus(excelPackageType, xlsx) : ReadXlsxWithoutLib(xlsx);
                    if (rows.Count == 0)
                    {
                        continue;
                    }
                    // 若已存在类型行（第2行全部为基本类型关键字），跳过
                    if (rows.Count >= 2 && IsTypeRow(rows[1]))
                    {
                        success++;
                        continue;
                    }
                    var rowsWithTypes = InsertTypeRow(rows);
                    // 写回覆盖原文件
                    if (excelPackageType != null)
                    {
                        WriteXlsxWithEpplus(excelPackageType, rowsWithTypes, xlsx);
                    }
                    else
                    {
                        WriteXlsxWithoutLib(rowsWithTypes, xlsx, "Sheet1");
                    }
                    success++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Annotate XLSX 失败: {xlsx}\n{ex}");
                    failed++;
                }
            }
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Annotate XLSX", $"完成。成功 {success} 个，失败 {failed} 个。", "OK");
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

        private static List<List<string>> InsertTypeRow(List<List<string>> rows)
        {
            if (rows == null || rows.Count == 0) return rows;
            var headers = rows[0];
            var data = rows.Count > 1 ? rows.GetRange(1, rows.Count - 1) : new List<List<string>>();
            var types = new List<string>(headers.Count);
            for (int c = 0; c < headers.Count; c++)
            {
                types.Add(InferColumnTypeToken(c, data));
            }
            var result = new List<List<string>>(rows.Count + 1);
            result.Add(headers);
            result.Add(types);
            result.AddRange(data);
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

        [MenuItem("SilentHill/Data/EXCEL -> Make hero.xlsx Use List Types")]
        public static void MakeHeroUseListTypes()
        {
            var hero = "Assets/Data/EXCEL/hero.xlsx";
            if (!File.Exists(hero))
            {
                EditorUtility.DisplayDialog("hero.xlsx", "未找到 Assets/Data/EXCEL/hero.xlsx", "OK");
                return;
            }
            var excelPackageType = Type.GetType("OfficeOpenXml.ExcelPackage, EPPlus");
            var rows = excelPackageType != null ? ReadXlsxWithEpplus(excelPackageType, hero) : ReadXlsxWithoutLib(hero);
            if (rows.Count == 0)
            {
                EditorUtility.DisplayDialog("hero.xlsx", "Sheet1 内容为空。", "OK");
                return;
            }
            // 确保第二行为类型行
            if (rows.Count == 1) rows.Add(new List<string>(rows[0].Count));
            var headers = rows[0];
            var types = rows.Count >= 2 ? rows[1] : new List<string>(headers.Count);
            while (types.Count < headers.Count) types.Add("string");

            int idxAttack = headers.FindIndex(h => string.Equals(h, "Attack", StringComparison.OrdinalIgnoreCase));
            int idxDesc = headers.FindIndex(h => string.Equals(h, "Desc", StringComparison.OrdinalIgnoreCase));
            if (idxAttack >= 0) types[idxAttack] = "list<int>";
            if (idxDesc >= 0) types[idxDesc] = "list<string>";
            if (rows.Count == 1) rows.Add(types); else rows[1] = types;

            // 调整数据行：
            for (int r = 2; r < rows.Count; r++)
            {
                var line = rows[r];
                while (line.Count < headers.Count) line.Add(string.Empty);
                if (idxAttack >= 0)
                {
                    var raw = line[idxAttack];
                    if (int.TryParse(raw, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var v))
                    {
                        line[idxAttack] = v.ToString() + "|" + (v + 10).ToString();
                    }
                }
                if (idxDesc >= 0)
                {
                    var raw = line[idxDesc] ?? string.Empty;
                    var tokens = raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    line[idxDesc] = string.Join("|", tokens);
                }
            }

            if (excelPackageType != null)
                WriteXlsxWithEpplus(excelPackageType, rows, hero);
            else
                WriteXlsxWithoutLib(rows, hero, "Sheet1");

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("hero.xlsx", "已将 Attack 改为 list<int>，Desc 改为 list<string>，并写入示例数据。", "OK");
        }

        private static string InferColumnTypeToken(int col, List<List<string>> data)
        {
            bool allInt = true, anyFloat = false, allBool = true;
            foreach (var row in data)
            {
                if (col >= row.Count) continue;
                var s = row[col];
                if (string.IsNullOrEmpty(s)) continue;
                var sl = s.Trim().ToLowerInvariant();
                if (!(sl == "true" || sl == "false" || sl == "0" || sl == "1")) allBool = false;
                if (int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _))
                {
                    continue;
                }
                allInt = false;
                if (float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
                {
                    anyFloat = true;
                }
                else
                {
                    return "string";
                }
            }
            if (allBool) return "bool";
            if (anyFloat) return "float";
            if (allInt) return "int";
            return "string";
        }

        // 简易 CSV 解析：支持逗号与双引号转义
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

        private static void EnsureDir(string assetPathDir)
        {
            // assetPathDir 类似 Assets/Data/EXCEL/sub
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

        private static void WriteXlsxWithEpplus(Type excelPackageType, List<List<string>> rows, string outAssetPath)
        {
            var sysPath = Path.GetFullPath(outAssetPath);
            var fileInfo = new FileInfo(sysPath);
            if (!Directory.Exists(fileInfo.DirectoryName)) Directory.CreateDirectory(fileInfo.DirectoryName);

            // using (var package = new ExcelPackage(fileInfo)) { ... }
            var package = Activator.CreateInstance(excelPackageType, fileInfo);
            try
            {
                var workbookProp = excelPackageType.GetProperty("Workbook");
                var workbook = workbookProp.GetValue(package);
                var workbookType = workbook.GetType();
                var worksheetsProp = workbookType.GetProperty("Worksheets");
                var worksheets = worksheetsProp.GetValue(workbook);
                var worksheetsType = worksheets.GetType();
                var addMethod = worksheetsType.GetMethod("Add", new[] { typeof(string) });
                var sheet = addMethod.Invoke(worksheets, new object[] { "Sheet1" });

                var cellsProp = sheet.GetType().GetProperty("Cells");
                var cells = cellsProp.GetValue(sheet);
                var cellsType = cells.GetType();
                var getItemMethod = cellsType.GetMethod("get_Item", new[] { typeof(int), typeof(int) });
                var valProp = getItemMethod.ReturnType.GetProperty("Value");

                for (int r = 0; r < rows.Count; r++)
                {
                    var row = rows[r];
                    for (int c = 0; c < row.Count; c++)
                    {
                        var cell = getItemMethod.Invoke(cells, new object[] { r + 1, c + 1 });
                        valProp.SetValue(cell, row[c]);
                    }
                }

                var saveMethod = excelPackageType.GetMethod("Save");
                saveMethod.Invoke(package, null);
            }
            finally
            {
                (package as IDisposable)?.Dispose();
            }
        }

        // 纯净实现：不依赖第三方库，写入最小可用的 XLSX(OpenXML) 包
        private static void WriteXlsxWithoutLib(List<List<string>> rows, string outAssetPath, string sheetName)
        {
            var sysPath = Path.GetFullPath(outAssetPath);
            var dir = Path.GetDirectoryName(sysPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(sysPath)) File.Delete(sysPath);

            using (var fs = new FileStream(sysPath, FileMode.CreateNew))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                // [Content_Types].xml
                AddText(zip, "[Content_Types].xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                    "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                    "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                    "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                    "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                    "<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/>" +
                    "<Override PartName=\"/docProps/app.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.extended-properties+xml\"/>" +
                    "</Types>");

                // _rels/.rels
                AddText(zip, "_rels/.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"/xl/workbook.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"/docProps/core.xml\"/>" +
                    "<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties\" Target=\"/docProps/app.xml\"/>" +
                    "</Relationships>");

                // docProps
                AddText(zip, "docProps/core.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" xmlns:dcmitype=\"http://purl.org/dc/dcmitype/\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\">" +
                    "<dc:title>Generated</dc:title><dc:creator>SilentHill Tool</dc:creator>" +
                    "<cp:lastModifiedBy>SilentHill Tool</cp:lastModifiedBy>" +
                    "</cp:coreProperties>");
                AddText(zip, "docProps/app.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<Properties xmlns=\"http://schemas.openxmlformats.org/officeDocument/2006/extended-properties\" xmlns:vt=\"http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes\">" +
                    "<Application>SilentHill Tool</Application>" +
                    "</Properties>");

                // xl/_rels/workbook.xml.rels
                AddText(zip, "xl/_rels/workbook.xml.rels",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "</Relationships>");

                // xl/workbook.xml
                AddText(zip, "xl/workbook.xml",
                    "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                    "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
                    "<sheets><sheet name=\"Sheet1\" sheetId=\"1\" r:id=\"rId1\"/></sheets>" +
                    "</workbook>");

                // xl/worksheets/sheet1.xml
                AddText(zip, "xl/worksheets/sheet1.xml", BuildSheetXml(rows));
            }
        }

        private static string BuildSheetXml(List<List<string>> rows)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb.Append("<sheetData>");
            for (int r = 0; r < rows.Count; r++)
            {
                sb.Append("<row r=\"").Append(r + 1).Append("\">");
                var row = rows[r];
                for (int c = 0; c < row.Count; c++)
                {
                    var val = row[c] ?? string.Empty;
                    if (double.TryParse(val, out var num))
                    {
                        sb.Append("<c r=\"").Append(CellRef(r, c)).Append("\"><v>").Append(num.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("</v></c>");
                    }
                    else
                    {
                        sb.Append("<c r=\"").Append(CellRef(r, c)).Append("\" t=\"inlineStr\"><is><t>")
                          .Append(XmlEscape(val)).Append("</t></is></c>");
                    }
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData></worksheet>");
            return sb.ToString();
        }

        private static string CellRef(int r, int c)
        {
            // A1 样式，仅用于标识，Excel 可自动映射
            return ColName(c) + (r + 1).ToString();
        }

        private static string ColName(int index)
        {
            var name = string.Empty;
            index++;
            while (index > 0)
            {
                int rem = (index - 1) % 26;
                name = (char)('A' + rem) + name;
                index = (index - 1) / 26;
            }
            return name;
        }

        private static string XmlEscape(string s)
        {
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        private static void AddText(ZipArchive zip, string entryPath, string content)
        {
            var e = zip.CreateEntry(entryPath, System.IO.Compression.CompressionLevel.Optimal);
            using (var es = e.Open())
            using (var sw = new StreamWriter(es, new UTF8Encoding(false)))
            {
                sw.Write(content);
            }
        }

        private static List<List<string>> ReadXlsxWithEpplus(Type excelPackageType, string xlsxAssetPath)
        {
            var sysPath = Path.GetFullPath(xlsxAssetPath);
            var fileInfo = new FileInfo(sysPath);
            var rows = new List<List<string>>();

            var package = Activator.CreateInstance(excelPackageType, fileInfo);
            try
            {
                var workbook = excelPackageType.GetProperty("Workbook").GetValue(package);
                var worksheets = workbook.GetType().GetProperty("Worksheets").GetValue(workbook);
                var idxer = worksheets.GetType().GetMethod("get_Item", new[] { typeof(int) });
                var sheet = idxer.Invoke(worksheets, new object[] { 1 });

                var dim = sheet.GetType().GetProperty("Dimension")?.GetValue(sheet);
                if (dim == null) return rows;
                var dimType = dim.GetType();
                int rowsCount = 0, colsCount = 0;
                var rowsProp = dimType.GetProperty("Rows");
                var colsProp = dimType.GetProperty("Columns");
                if (rowsProp != null && colsProp != null)
                {
                    rowsCount = (int)rowsProp.GetValue(dim);
                    colsCount = (int)colsProp.GetValue(dim);
                }
                else
                {
                    var end = dimType.GetProperty("End")?.GetValue(dim);
                    if (end != null)
                    {
                        rowsCount = (int)end.GetType().GetProperty("Row").GetValue(end);
                        colsCount = (int)end.GetType().GetProperty("Column").GetValue(end);
                    }
                }
                if (rowsCount <= 0 || colsCount <= 0) return rows;

                var cells = sheet.GetType().GetProperty("Cells").GetValue(sheet);
                var getItem = cells.GetType().GetMethod("get_Item", new[] { typeof(int), typeof(int) });
                var valProp = getItem.ReturnType.GetProperty("Value");

                for (int r = 1; r <= rowsCount; r++)
                {
                    var line = new List<string>(colsCount);
                    for (int c = 1; c <= colsCount; c++)
                    {
                        var cell = getItem.Invoke(cells, new object[] { r, c });
                        var v = cell != null ? valProp.GetValue(cell) : null;
                        line.Add(v != null ? v.ToString() : string.Empty);
                    }
                    rows.Add(line);
                }
            }
            finally
            {
                (package as IDisposable)?.Dispose();
            }

            return rows;
        }

        private static List<List<string>> ReadXlsxWithoutLib(string xlsxAssetPath)
        {
            var sysPath = Path.GetFullPath(xlsxAssetPath);
            var rows = new List<List<string>>();
            using (var fs = new FileStream(sysPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                // 读取 sharedStrings（若存在）
                var shared = new List<string>();
                var sst = zip.GetEntry("xl/sharedStrings.xml");
                if (sst != null)
                {
                    using (var s = sst.Open())
                    using (var sr = new StreamReader(s, Encoding.UTF8))
                    {
                        var xml = sr.ReadToEnd();
                        System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
                        doc.LoadXml(xml);
                        var ns = new System.Xml.XmlNamespaceManager(doc.NameTable);
                        ns.AddNamespace("a", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                        var siNodes = doc.SelectNodes("//a:si", ns);
                        foreach (System.Xml.XmlNode si in siNodes)
                        {
                            var t = si.SelectSingleNode(".//a:t", ns);
                            shared.Add(t != null ? t.InnerText : string.Empty);
                        }
                    }
                }

                // 读取 sheet1
                var sheet = zip.GetEntry("xl/worksheets/sheet1.xml");
                if (sheet == null) return rows;
                using (var s = sheet.Open())
                using (var sr = new StreamReader(s, Encoding.UTF8))
                {
                    var xml = sr.ReadToEnd();
                    System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
                    doc.LoadXml(xml);
                    var ns = new System.Xml.XmlNamespaceManager(doc.NameTable);
                    ns.AddNamespace("a", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                    var rowNodes = doc.SelectNodes("//a:sheetData/a:row", ns);
                    foreach (System.Xml.XmlNode row in rowNodes)
                    {
                        var line = new List<string>();
                        var cellNodes = row.SelectNodes("a:c", ns);
                        // 简化：按节点顺序输出
                        foreach (System.Xml.XmlNode c in cellNodes)
                        {
                            var tAttr = c.Attributes["t"]?.Value;
                            if (tAttr == "s")
                            {
                                var v = c.SelectSingleNode("a:v", ns)?.InnerText;
                                if (int.TryParse(v, out var idx) && idx >= 0 && idx < shared.Count)
                                    line.Add(shared[idx]);
                                else line.Add(string.Empty);
                            }
                            else if (tAttr == "inlineStr")
                            {
                                var tnode = c.SelectSingleNode("a:is/a:t", ns);
                                line.Add(tnode != null ? tnode.InnerText : string.Empty);
                            }
                            else
                            {
                                var v = c.SelectSingleNode("a:v", ns)?.InnerText ?? string.Empty;
                                line.Add(v);
                            }
                        }
                        rows.Add(line);
                    }
                }
            }
            return rows;
        }

        private static void WriteCsv(string outAssetPath, List<List<string>> rows)
        {
            var sysPath = Path.GetFullPath(outAssetPath);
            var dir = Path.GetDirectoryName(sysPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (var fs = new FileStream(sysPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                foreach (var row in rows)
                {
                    for (int i = 0; i < row.Count; i++)
                    {
                        if (i > 0) sw.Write(',');
                        sw.Write(EscapeCsvField(row[i] ?? string.Empty));
                    }
                    sw.Write('\n');
                }
            }
        }

        private static string EscapeCsvField(string s)
        {
            bool needQuote = s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r");
            if (!needQuote) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}


