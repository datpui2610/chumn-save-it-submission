using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;

public static class LocTextScan
{
    private static readonly HashSet<Type> ColorOnlyOwners = new HashSet<Type> { typeof(ShopTabs) };

    private static readonly string[] ExplicitOnlyPrefixes = { "htp.", "intro." };

    private const int MaxDepth = 4;

    public static HashSet<TMP_Text> FindCodeDrivenTexts(IEnumerable<MonoBehaviour> behaviours)
    {
        var result = new HashSet<TMP_Text>();
        Assembly gameplay = typeof(LocTextScan).Assembly;

        foreach (MonoBehaviour behaviour in behaviours)
        {
            if (behaviour == null || behaviour is LocalizedText)
                continue;

            Type type = behaviour.GetType();
            if (type.Assembly != gameplay || ColorOnlyOwners.Contains(type))
                continue;

            CollectFields(behaviour, type, result, 0);
        }

        return result;
    }

    public static string FindKey(LocTable table, string text)
    {
        if (table == null || string.IsNullOrWhiteSpace(text))
            return null;

        string trimmed = text.Trim();
        string found = null;
        string foundVietnamese = null;

        foreach (string key in table.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if (ExplicitOnlyPrefixes.Any(p => key.StartsWith(p, StringComparison.Ordinal)))
                continue;
            if (!table.TryGet(key, GameLanguage.English, out string english) || english.Trim() != trimmed)
                continue;

            table.TryGet(key, GameLanguage.Vietnamese, out string vietnamese);
            if (found == null)
            {
                found = key;
                foundVietnamese = vietnamese;
            }
            else if (vietnamese != foundVietnamese)
            {
                return null;
            }
        }

        return found;
    }

    public static bool IsUntranslatedEnglish(LocTable table, string text)
    {
        if (table == null || string.IsNullOrWhiteSpace(text))
            return false;

        string trimmed = text.Trim();
        foreach (string key in table.Keys)
        {
            if (table.TryGet(key, GameLanguage.English, out string english) && english.Trim() == trimmed
                && table.TryGet(key, GameLanguage.Vietnamese, out string vietnamese) && vietnamese.Trim() != trimmed)
                return true;
        }

        return false;
    }

    private static void CollectFields(object owner, Type type, HashSet<TMP_Text> result, int depth)
    {
        if (owner == null || depth > MaxDepth)
            return;

        for (Type t = type; t != null && t != typeof(MonoBehaviour) && t != typeof(object); t = t.BaseType)
        {
            foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!field.IsPublic && field.GetCustomAttribute<SerializeField>() == null)
                    continue;

                CollectValue(field.GetValue(owner), result, depth);
            }
        }
    }

    private static void CollectValue(object value, HashSet<TMP_Text> result, int depth)
    {
        switch (value)
        {
            case null:
                return;
            case TMP_Text text:
                if (text != null) result.Add(text);
                return;
            case UnityEngine.Object _:
            case string _:
                return;
            case IEnumerable items:
                foreach (object item in items)
                    CollectValue(item, result, depth + 1);
                return;
        }

        Type valueType = value.GetType();
        if (!valueType.IsPrimitive && !valueType.IsEnum && valueType.IsDefined(typeof(SerializableAttribute), false))
            CollectFields(value, valueType, result, depth + 1);
    }
}
