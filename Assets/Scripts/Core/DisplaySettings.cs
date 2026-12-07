using System.Collections.Generic;
using UnityEngine;

public static class DisplaySettings
{
    private const string WidthKey = "ResolutionWidth";
    private const string HeightKey = "ResolutionHeight";
    public const int MinHeight = 720;

    public static Vector2Int[] GetOptions(Vector2Int[] available)
    {
        return GetOptions(available, new Vector2Int(Screen.width, Screen.height));
    }

    public static Vector2Int[] GetOptions(Vector2Int[] available, Vector2Int current)
    {
        var options = new List<Vector2Int>();
        foreach (Vector2Int size in available)
        {
            if (size.y < MinHeight || options.Contains(size))
                continue;

            float aspect = (float)size.x / size.y;
            if (Mathf.Abs(aspect - 16f / 9f) < 0.01f || Mathf.Abs(aspect - 16f / 10f) < 0.01f)
                options.Add(size);
        }

        if (options.Count == 0)
            options.Add(current);

        options.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return options.ToArray();
    }

    public static string Format(Vector2Int size)
    {
        return size.x + " × " + size.y;
    }

    public static int IndexOf(Vector2Int[] options, Vector2Int size)
    {
        int best = 0;
        long bestDiff = long.MaxValue;
        long pixels = (long)size.x * size.y;
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] == size)
                return i;

            long diff = System.Math.Abs((long)options[i].x * options[i].y - pixels);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = i;
            }
        }
        return best;
    }

    public static int Step(int index, int direction, int count)
    {
        if (count <= 0) return 0;
        return ((index + direction) % count + count) % count;
    }

    public static Vector2Int[] GetAvailable()
    {
        Resolution[] resolutions = Screen.resolutions;
        var sizes = new Vector2Int[resolutions.Length];
        for (int i = 0; i < resolutions.Length; i++)
            sizes[i] = new Vector2Int(resolutions[i].width, resolutions[i].height);
        return GetOptions(sizes);
    }

    public static Vector2Int GetSaved()
    {
        return new Vector2Int(
            PlayerPrefs.GetInt(GameSave.Key(WidthKey), Screen.width),
            PlayerPrefs.GetInt(GameSave.Key(HeightKey), Screen.height));
    }

    public static void Apply(Vector2Int size)
    {
        PlayerPrefs.SetInt(GameSave.Key(WidthKey), size.x);
        PlayerPrefs.SetInt(GameSave.Key(HeightKey), size.y);
        PlayerPrefs.Save();

        if (!Application.isEditor)
            Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
    }

    public static void DeleteSaved()
    {
        PlayerPrefs.DeleteKey(GameSave.Key(WidthKey));
        PlayerPrefs.DeleteKey(GameSave.Key(HeightKey));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedOnStartup()
    {
        if (Application.isEditor || !PlayerPrefs.HasKey(GameSave.Key(WidthKey)))
            return;

        Vector2Int saved = GetSaved();
        if (saved.x != Screen.width || saved.y != Screen.height)
            Screen.SetResolution(saved.x, saved.y, Screen.fullScreenMode);
    }
}
