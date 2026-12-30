using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;

//Writes every text of the game to docs/strings_template.csv ("English","Translation"). To add a language, fill in the second
//column and save the file as Assets/Resources/Loc/<code>.csv (see Loc). Code texts are found by a simple rule, so the file
//may hold a few technical words: leave those empty.
public static class StringExport
{
    static readonly HashSet<string> Fields = new() { "npcName", "dialogueLines", "choices", "questName", "description", "title", "flagOnlyTitle",
        "line", "lines", "text", "imageText", "notice", "altNotice", "symbolTitle", "Name", "actionLabel", "wrong", "found", "m_text", "caption", "note" };
    static readonly HashSet<string> Codes = new() { "GameFlow", "MainMenu", "Hud", "Evidence", "EvidenceBoard", "DocumentDesk", "TownMap", "PaperTheatre", "Prefs", "MemoryObject", "InteractiveGrave" };

    [MenuItem("Shtetl/Export Strings")]
    public static void Export()
    {
        var found = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Scripts/Scriptable Objects" }))
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid))) Collect(asset, found);
        foreach (MonoBehaviour b in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)) Collect(b, found);
        foreach (string file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories).Where(f => Codes.Contains(Path.GetFileNameWithoutExtension(f))).OrderBy(f => f))
            foreach (string line in File.ReadAllLines(file).Select(l => Regex.Replace(l, @"(^|\s)//.*$", "")))
                foreach (Match m in Regex.Matches(line, "\"((?:[^\"\\\\]|\\\\.)*)\""))
                {
                    string s = Regex.Unescape(m.Groups[1].Value);
                    if (Regex.IsMatch(s, "^[A-Z\"].*[a-z]") && !s.Contains('/') || s.Contains(' ') && Regex.IsMatch(s, "[a-z]{2}")) found.Add(s);
                }
        //The credits are one long text, joined from several lines of code
        found.Add((string)typeof(MainMenu).GetField("CreditsText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetRawConstantValue());
        var csv = new StringBuilder("\"English\",\"Translation\"\n");
        List<string> all = found.Select(s => s.Trim()).Where(s => Regex.IsMatch(s, "[A-Za-z]{2}")).Distinct().ToList();
        foreach (string s in all) csv.Append('"').Append(s.Replace("\"", "\"\"")).Append("\",\"\"\n");
        File.WriteAllText("docs/strings_template.csv", csv.ToString(), new UTF8Encoding(true));
        Debug.Log($"[strings] {all.Count} texts written to docs/strings_template.csv");
    }

    public static void ExportBatch()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        Export();
        EditorApplication.Exit(0);
    }

    static void Collect(Object target, List<string> found)
    {
        if (target == null) return;
        SerializedProperty p = new SerializedObject(target).GetIterator();
        while (p.Next(true))
        {
            if (p.propertyType != SerializedPropertyType.String) continue;
            string field = p.propertyPath.Split('.').Last(part => part != "Array" && !part.StartsWith("data["));
            if (Fields.Contains(field) && !string.IsNullOrWhiteSpace(p.stringValue)) found.Add(p.stringValue);
        }
    }
}
