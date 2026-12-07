using System;
using UnityEngine;

public enum SkinTarget
{
    Chumn = 0,
    Ship = 1,
}

[Serializable]
public class SkinSettings
{
    public string skinId = "";
    public string displayName = "";
    public SkinTarget target;
    public int price;
    public bool isDefault;
    public float hueShift;
    public float saturation = 1f;
    public float brightness = 1f;
    public Sprite previewSprite;
    public RuntimeAnimatorController chumnController;
    public Sprite shipSprite;

    public static SkinSettings[] CreateDefaults()
    {
        return new[]
        {
            New("chumn_default", "CLASSIC", SkinTarget.Chumn, 0, true, 0f, 1f),
            New("chumn_ember", "NINJA", SkinTarget.Chumn, 100, false, 0.05f, 1.1f),
            New("chumn_mint", "KNIGHT", SkinTarget.Chumn, 150, false, -0.25f, 1f),
            New("chumn_violet", "ROBOT", SkinTarget.Chumn, 250, false, 0.30f, 1f),
            New("ship_default", "CLASSIC", SkinTarget.Ship, 0, true, 0f, 1f),
            New("ship_ember", "MILITARY", SkinTarget.Ship, 100, false, 0.45f, 1.1f),
            New("ship_ocean", "FUTURE", SkinTarget.Ship, 150, false, -0.15f, 1f),
            New("ship_gold", "ROYAL", SkinTarget.Ship, 250, false, 0.20f, 1.2f),
        };
    }

    private static SkinSettings New(string id, string name, SkinTarget target, int price, bool isDefault, float hue, float saturation)
    {
        return new SkinSettings
        {
            skinId = id,
            displayName = name,
            target = target,
            price = price,
            isDefault = isDefault,
            hueShift = hue,
            saturation = saturation,
        };
    }
}

[CreateAssetMenu(menuName = "Chumn/Skin Data")]
public class SkinData : ScriptableObject
{
    [SerializeField] private SkinSettings settings = new SkinSettings();

    public SkinSettings Settings => settings;

    public static SkinData Create(SkinSettings settings)
    {
        SkinData data = CreateInstance<SkinData>();
        data.settings = settings;
        data.name = settings.skinId;
        return data;
    }
}
