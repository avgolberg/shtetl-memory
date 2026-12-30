using System.Collections.Generic;
using System.Text;
using UnityEngine;

//Localization by source text: every shown string goes through Loc.T("English text").
//A language is one file, Resources/Loc/<code>.csv with the columns "English","Translation"; a missing row shows English.
//Shtetl → Export Strings writes the template with all texts of the game.
public static class Loc
{
    static Dictionary<string, string> table;

    public static string Language
    {
        get => PlayerPrefs.GetString("language", "en");
        set { PlayerPrefs.SetString("language", value); table = null; }
    }

    public static string T(string source)
    {
        if (string.IsNullOrEmpty(source)) return source;
        table ??= Load(Language);
        return table.TryGetValue(source, out string text) && text.Length > 0 ? text : source;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => table = null;

    static Dictionary<string, string> Load(string code)
    {
        var result = new Dictionary<string, string>();
        TextAsset file = code == "en" ? null : Resources.Load<TextAsset>("Loc/" + code);
        if (file == null) return result;
        foreach (List<string> row in Parse(file.text))
            if (row.Count >= 2) result[row[0]] = row[1];
        return result;
    }

    //CSV with quoted fields ("" is a quote, line breaks allowed inside quotes)
    public static List<List<string>> Parse(string csv)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < csv.Length; i++)
        {
            char c = csv[i];
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (c == '\n') { row.Add(field.ToString()); field.Clear(); rows.Add(row); row = new List<string>(); }
            else if (c != '\r') field.Append(c);
        }
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }
}
