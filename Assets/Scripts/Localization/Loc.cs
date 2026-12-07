using System;
using System.Collections.Generic;
using UnityEngine;

public static class Loc
{
    public const string TablePath = "Localization/strings";
    public const string LanguageKeyName = "Language";
    public const GameLanguage DefaultLanguage = GameLanguage.Vietnamese;

    public static event Action Changed;

    private static LocTable table;
    private static readonly HashSet<string> warned = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        table = null;
        warned.Clear();
    }

    public static GameLanguage Current
    {
        get
        {
            int value = PlayerPrefs.GetInt(GameSave.Key(LanguageKeyName), (int)DefaultLanguage);
            return Enum.IsDefined(typeof(GameLanguage), value) ? (GameLanguage)value : DefaultLanguage;
        }
    }

    public static LocTable Table
    {
        get
        {
            if (table == null)
            {
                TextAsset asset = Resources.Load<TextAsset>(TablePath);
                if (asset == null)
                    Debug.LogWarning("[Loc] Không thấy bảng dịch Resources/" + TablePath + " → hiện mã thay chữ.");
                table = LocTable.Parse(asset != null ? asset.text : "");
            }

            return table;
        }
    }

    public static void SetLanguage(GameLanguage language)
    {
        bool changed = Current != language;
        PlayerPrefs.SetInt(GameSave.Key(LanguageKeyName), (int)language);
        PlayerPrefs.Save();

        if (changed)
            Changed?.Invoke();
    }

    public static string Get(string key)
    {
        GameLanguage language = Current;
        if (!Table.TryGet(key, language, out string value) && warned.Add(key + "/" + language))
            Debug.LogWarning("[Loc] Bảng dịch thiếu \"" + key + "\" (" + language + ")");

        return value ?? Resolve(Table, key, language);
    }

    public static string GetOr(string key, string fallback)
    {
        return Table.Has(key) ? Get(key) : fallback;
    }

    public static string Format(string key, params object[] args)
    {
        string template = Get(key);
        try
        {
            return string.Format(template, args);
        }
        catch (FormatException)
        {
            Debug.LogWarning("[Loc] Chỗ thay số sai ở \"" + key + "\": " + template);
            return template;
        }
    }

    public static string Resolve(LocTable source, string key, GameLanguage language)
    {
        if (source != null)
        {
            if (source.TryGet(key, language, out string value))
                return value;
            if (source.TryGet(key, GameLanguage.English, out string english))
                return english;
        }

        return key;
    }
}
