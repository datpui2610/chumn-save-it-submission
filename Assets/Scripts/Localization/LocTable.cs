using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public sealed class LocTable
{
    private static readonly Regex PlaceholderPattern = new Regex(@"\{(\d+)\}");

    private readonly Dictionary<string, string[]> rows = new Dictionary<string, string[]>();
    private readonly List<string> problems = new List<string>();

    public IReadOnlyCollection<string> Keys => rows.Keys;
    public IReadOnlyList<string> Problems => problems;

    public static LocTable Parse(string text)
    {
        var table = new LocTable();
        if (string.IsNullOrEmpty(text))
            return table;

        foreach (string rawLine in text.TrimStart('﻿').Split('\n'))
        {
            string line = rawLine.TrimEnd('\r');
            if (line.Trim().Length == 0 || line.StartsWith("#"))
                continue;

            string[] cells = line.Split('\t');
            string key = cells[0].Trim();
            if (key == "key")
                continue;

            if (table.rows.ContainsKey(key))
            {
                table.problems.Add("mã trùng: " + key);
                continue;
            }

            if (cells.Length < 3)
                table.problems.Add("thiếu cột: " + key);

            string en = cells.Length > 1 ? Unescape(cells[1]) : "";
            string vi = cells.Length > 2 ? Unescape(cells[2]) : "";
            table.rows.Add(key, new[] { vi, en });

            if (cells.Length >= 3)
            {
                if (en.Length == 0) table.problems.Add("ô rỗng: " + key + "/en");
                if (vi.Length == 0) table.problems.Add("ô rỗng: " + key + "/vi");
            }

            if (en.Length > 0 && vi.Length > 0 && !GetPlaceholders(en).SequenceEqual(GetPlaceholders(vi)))
                table.problems.Add("chỗ thay số lệch: " + key);
        }

        return table;
    }

    public bool Has(string key)
    {
        return key != null && rows.ContainsKey(key);
    }

    public bool TryGet(string key, GameLanguage language, out string value)
    {
        value = null;
        if (key == null || !rows.TryGetValue(key, out string[] row))
            return false;

        int index = (int)language;
        if (index < 0 || index >= row.Length || string.IsNullOrEmpty(row[index]))
            return false;

        value = row[index];
        return true;
    }

    public static int[] GetPlaceholders(string s)
    {
        if (string.IsNullOrEmpty(s))
            return new int[0];

        return PlaceholderPattern.Matches(s).Cast<Match>()
            .Select(m => int.Parse(m.Groups[1].Value))
            .Distinct()
            .OrderBy(n => n)
            .ToArray();
    }

    private static string Unescape(string cell)
    {
        return cell.Replace("\\n", "\n");
    }
}
