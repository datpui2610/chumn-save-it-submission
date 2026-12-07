using UnityEngine;

public static class MenuButtonLayout
{
    public const float LabelHalfHeight = 0.30f;

    public const float IconRowMargin = 0.04f;

    public static readonly Vector2 ButtonSize = new Vector2(250f, 50f);
    public const float PlayScale = 1.25f;
    private static readonly float[] ColumnY = { 30f, -39f, -102f, -165f, -228f, -291f };
    public const float LogoBottomY = 84f;
    public const float ShipTopY = -344f;
    public const float LabelFontSize = 28f;
    public const float LabelFaceDilate = 0.15f;

    public static Rect GetSharedLabelArea()
    {
        return Rect.MinMaxRect(0.1f, 0.1f, 0.9f, 0.9f);
    }

    public static float GetY(string buttonName)
    {
        return ColumnY[System.Array.IndexOf(Buttons, buttonName)];
    }

    public static string GetFramePiece(string buttonName)
    {
        return buttonName == "PlayButton" ? "btn_cyan" : "btn_dark";
    }

    private struct Area
    {
        public readonly string button;
        public readonly float textXMin;
        public readonly Rect erase;
        public readonly float oldCapHeight;
        public readonly float frameCenter;

        public Area(string button, float sourceColumn, float textXMin, float xMax, float yMin, float yMax, float oldCapHeight, float frameCenter)
        {
            this.button = button;
            this.textXMin = textXMin;
            erase = Rect.MinMaxRect(sourceColumn, yMin, xMax, yMax);
            this.oldCapHeight = oldCapHeight;
            this.frameCenter = frameCenter;
        }
    }

    public static readonly string[] Buttons = { "PlayButton", "LoadGameButton", "SkinButton", "HowToPlayButton", "SettingsButton", "QuitButton" };

    private static readonly Area[] Areas =
    {
        new Area("PlayButton", 0.3543f, 0.3829f, 0.8000f, 0.32f, 0.65f, 0.1902f, 0.4977f),
        new Area("LoadGameButton", 0.4105f, 0.4328f, 0.8301f, 0.38f, 0.78f, 0.2305f, 0.5147f),
        new Area("SkinButton", 0.4065f, 0.4216f, 0.8150f, 0.375f, 0.77f, 0.2373f, 0.5147f),
        new Area("HowToPlayButton", 0.3191f, 0.3197f, 0.8500f, 0.26f, 0.66f, 0.2317f, 0.5053f),
        new Area("SettingsButton", 0.3161f, 0.3194f, 0.8500f, 0.22f, 0.58f, 0.1987f, 0.5000f),
        new Area("QuitButton", 0.4105f, 0.4328f, 0.8301f, 0.38f, 0.78f, 0.2305f, 0.5147f)
    };

    public static bool Has(string buttonName)
    {
        return System.Array.Exists(Areas, a => a.button == buttonName);
    }

    public static Rect GetEraseArea(string buttonName)
    {
        return Find(buttonName).erase;
    }

    public static float GetSourceColumn(string buttonName)
    {
        return Find(buttonName).erase.xMin;
    }

    public static Rect GetLabelArea(string buttonName)
    {
        Area area = Find(buttonName);
        float middle = area.erase.center.y;
        return Rect.MinMaxRect(2f * area.frameCenter - area.erase.xMax, Mathf.Max(0f, middle - LabelHalfHeight), area.erase.xMax, Mathf.Min(1f, middle + LabelHalfHeight));
    }

    public static float GetFrameCenter(string buttonName)
    {
        return Find(buttonName).frameCenter;
    }

    public static void MakeTextOnlyArt(Color32[] crop, int width, string buttonName)
    {
        int height = crop.Length / width;
        Rect area = GetEraseArea(buttonName);
        int sourceX = Mathf.RoundToInt(GetSourceColumn(buttonName) * width);
        ButtonArt.EraseWithColumn(crop, width,
            sourceX, Mathf.RoundToInt(area.xMax * width) - 1,
            Mathf.RoundToInt(area.yMin * height), Mathf.RoundToInt(area.yMax * height) - 1,
            sourceX);

        (int left, int right) = ButtonArt.GetOpaqueSpanX(crop, width, 128);
        ButtonArt.MirrorRightOntoLeft(crop, width, sourceX - 1, left + right,
            Mathf.RoundToInt((area.yMin - IconRowMargin) * height), Mathf.RoundToInt((area.yMax + IconRowMargin) * height));
    }

    public static float GetOldCapHeight(string buttonName)
    {
        return Find(buttonName).oldCapHeight;
    }

    public static (string path, string sprite) GetSourceArt(string buttonName)
    {
        switch (buttonName)
        {
            case "PlayButton": return ("Assets/Art/UI/PlayButton.png", "ChatGPT Image 14_33_28 16 thg 9, 2026_0");
            case "SkinButton": return ("Assets/Art/UI/btn_shop_menu.png", null);
            case "HowToPlayButton": return ("Assets/Art/UI/Button.png", "ChatGPT Image 14_36_22 16 thg 9, 2026_0");
            case "SettingsButton": return ("Assets/Art/UI/Button.png", "ChatGPT Image 14_36_22 16 thg 9, 2026_1");
            default: return ("Assets/Art/UI/Button.png", "ChatGPT Image 14_36_22 16 thg 9, 2026_2");
        }
    }

    public static string GetKey(string buttonName)
    {
        switch (buttonName)
        {
            case "PlayButton": return "menu.newgame";
            case "LoadGameButton": return "menu.loadgame";
            case "SkinButton": return "menu.shop";
            case "HowToPlayButton": return "menu.howtoplay";
            case "SettingsButton": return "menu.settings";
            default: return "menu.quit";
        }
    }

    private static Area Find(string buttonName)
    {
        return System.Array.Find(Areas, a => a.button == buttonName);
    }
}
