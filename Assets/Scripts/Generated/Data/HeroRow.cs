using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SilentHill.Data
{
	public sealed class HeroRow
	{
		public string ID;
		public string Name;
		public string HP;
		public string Attack;
		public string Defense;
		public string Speed;
		public string CritRate;
		public string CritDamage;
		public string Desc;

		public static bool TryParse(string[] cells, out HeroRow row)
		{
			row = new HeroRow();
			if (cells.Length > 0)
				row.ID = cells[0];
			if (cells.Length > 1)
				row.Name = cells[1];
			if (cells.Length > 2)
				row.HP = cells[2];
			if (cells.Length > 3)
				row.Attack = cells[3];
			if (cells.Length > 4)
				row.Defense = cells[4];
			if (cells.Length > 5)
				row.Speed = cells[5];
			if (cells.Length > 6)
				row.CritRate = cells[6];
			if (cells.Length > 7)
				row.CritDamage = cells[7];
			if (cells.Length > 8)
				row.Desc = cells[8];
			return true;
		}

		public static List<HeroRow> LoadFromCsv(TextAsset csv)
		{
			var list = new List<HeroRow>();
			if (csv == null || string.IsNullOrEmpty(csv.text)) return list;
			var lines = csv.text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 1; i < lines.Length; i++) // skip header
			{
				var cells = ParseLine(lines[i]);
				if (TryParse(cells, out var row)) list.Add(row);
			}
			return list;
		}
		private static string[] ParseLine(string line)
		{
			var tmp = new List<string>();
			bool inQ = false; var sb = new System.Text.StringBuilder();
			for (int i=0;i<line.Length;i++){char c=line[i]; if(c=='"'){ if(inQ && i+1<line.Length && line[i+1]=='"'){sb.Append('"'); i++;} else inQ=!inQ;} else if(c==',' && !inQ){ tmp.Add(sb.ToString()); sb.Length=0;} else { sb.Append(c);} } tmp.Add(sb.ToString()); return tmp.ToArray();
		}
	}
}
