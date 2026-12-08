using System.Collections.Generic;
using UnityEngine;

// The game's three languages: Kazakh, Russian, English.
// All texts are in one table: Assets/Resources/Lang.txt
//   key <TAB> en <TAB> ru <TAB> kk
// Code asks Lang.T("quit") and gets the text in the current language.
// The choice is saved in save.json (SaveManager), so it stays after a restart.
public static class Lang
{
    public static readonly string[] Codes = { "kk", "ru", "en" };

    // Fired when the player picks another language: texts on screen update
    public static event System.Action Changed;

    static Dictionary<string, string[]> table;   // key -> one text per column
    static List<string> columns;                  // "en", "ru", "kk" from the first line
    static string current;

    public static string Current
    {
        get
        {
            if (current == null) current = StartLanguage();
            return current;
        }
    }

    // Text for a key, e.g. T("quit") -> "ШЫҒУ"
    public static string T(string key)
    {
        if (table == null) Load();
        if (!table.TryGetValue(key, out string[] row))
        {
            Debug.LogWarning("Lang: no key '" + key + "' in Lang.txt");
            return key;   // the key on screen is easy to notice and fix
        }

        string text = Cell(row, Current);
        if (string.IsNullOrEmpty(text)) text = Cell(row, "en");   // missing translation
        return text;
    }

    // Text with numbers, e.g. T("coins", 2, 3) -> "Тиындар: 2/3"
    public static string T(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    public static void Set(string code)
    {
        if (System.Array.IndexOf(Codes, code) < 0) return;
        current = code;
        if (SaveManager.Instance != null) SaveManager.Instance.SetLanguage(code);
        Changed?.Invoke();
    }

    // First launch: the phone's language (Russian or English), otherwise Kazakh.
    // Later launches: the language from save.json.
    static string StartLanguage()
    {
        if (SaveManager.Instance != null)
        {
            string saved = SaveManager.Instance.Data.language;
            if (System.Array.IndexOf(Codes, saved) >= 0) return saved;
        }
        if (Application.systemLanguage == SystemLanguage.Russian) return "ru";
        if (Application.systemLanguage == SystemLanguage.English) return "en";
        return "kk";
    }

    static string Cell(string[] row, string code)
    {
        int i = columns.IndexOf(code);
        return i >= 0 && i < row.Length ? row[i] : null;
    }

    static void Load()
    {
        table = new Dictionary<string, string[]>();
        columns = new List<string>();

        TextAsset file = Resources.Load<TextAsset>("Lang");
        if (file == null)
        {
            Debug.LogError("Assets/Resources/Lang.txt is missing");
            return;
        }

        string[] lines = file.text.Replace("\r", "").Split('\n');
        string[] header = lines[0].Split('\t');
        for (int i = 1; i < header.Length; i++) columns.Add(header[i].Trim());

        for (int l = 1; l < lines.Length; l++)
        {
            if (lines[l].Trim().Length == 0) continue;
            string[] parts = lines[l].Split('\t');
            string[] row = new string[columns.Count];
            for (int i = 0; i < row.Length && i + 1 < parts.Length; i++) row[i] = parts[i + 1];
            table[parts[0].Trim()] = row;
        }
    }
}
