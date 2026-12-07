using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class MenuButtonLayoutTests
{
    [Test]
    public void LabelArea_CenteredOnFrame_TallerCenteredInsideButton()
    {
        foreach (string name in MenuButtonLayout.Buttons)
        {
            Assert.IsTrue(MenuButtonLayout.Has(name), name);
            Rect erase = MenuButtonLayout.GetEraseArea(name);
            Rect label = MenuButtonLayout.GetLabelArea(name);

            Assert.AreEqual(erase.xMax, label.xMax, 1e-5f, name);
            Assert.AreEqual(MenuButtonLayout.GetFrameCenter(name), label.center.x, 1e-4f, name + ": chữ phải nằm giữa khung");
            Assert.Less(label.xMin, erase.xMin, name + ": ô chữ lấn sang chỗ icon cũ");
            Assert.AreEqual(erase.center.y, label.center.y, 1e-5f, name + ": giữa ô chữ = giữa vùng xóa");
            Assert.Greater(label.height, erase.height, name + ": ô chữ cao hơn vùng xóa");
            Assert.GreaterOrEqual(label.yMin, 0f, name);
            Assert.LessOrEqual(label.yMax, 1f, name);

            Assert.AreEqual(MenuButtonLayout.GetSourceColumn(name), erase.xMin, 1e-5f, name);

            float cap = MenuButtonLayout.GetOldCapHeight(name);
            Assert.Greater(cap, 0f, name);
            Assert.Less(cap, erase.height, name + ": chữ cũ phải nằm trong vùng xóa");
        }
    }

    [Test]
    public void SharedLabelArea_IsCenteredOnButton()
    {
        Rect area = MenuButtonLayout.GetSharedLabelArea();
        Assert.AreEqual(0.5f, area.center.x, 1e-4f);
        Assert.AreEqual(0.5f, area.center.y, 1e-4f);
    }

    [Test]
    public void Column_FitsBetweenLogoAndShip()
    {
        float half = MenuButtonLayout.ButtonSize.y * 0.5f;
        Assert.LessOrEqual(MenuButtonLayout.GetY("PlayButton") + half * MenuButtonLayout.PlayScale, MenuButtonLayout.LogoBottomY - 20f, "PLAY không chạm chữ SAVE IT trong ảnh");
        Assert.GreaterOrEqual(MenuButtonLayout.GetY("QuitButton") - half, MenuButtonLayout.ShipTopY + 20f, "QUIT không chạm thân tàu trong ảnh");
    }

    [Test]
    public void FramePiece_PlayIsBright_OthersDark()
    {
        foreach (string name in MenuButtonLayout.Buttons)
            Assert.AreEqual(name == "PlayButton" ? "btn_cyan" : "btn_dark", MenuButtonLayout.GetFramePiece(name), name);
    }

    [Test]
    public void EraseArea_CoversAllDrawnText_OnOriginalArt()
    {
        foreach (string name in MenuButtonLayout.Buttons)
        {
            (string path, string spriteName) = MenuButtonLayout.GetSourceArt(name);
            Sprite sprite = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .FirstOrDefault(s => spriteName == null || s.name == spriteName);
            Assert.IsNotNull(sprite, name + ": thiếu ảnh gốc " + path + " / " + spriteName);

            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                sheet.LoadImage(System.IO.File.ReadAllBytes(path));
                Rect r = sprite.rect;
                Rect e = MenuButtonLayout.GetEraseArea(name);
                int Px(float n) => Mathf.RoundToInt(r.x + n * r.width);
                int Py(float n) => Mathf.RoundToInt(r.y + n * r.height);
                float bandX = 0.01f, bandY = 0.005f * r.width / r.height;

                AssertNoBrightInk(sheet, Px(e.xMin), Px(e.xMax), Px(e.xMax + bandX), Py(e.yMin), Py(e.yMax), name + ": còn chữ cũ bên PHẢI vùng xóa");
                AssertNoBrightInk(sheet, Px(e.xMin), Px(e.xMin - bandX), Px(e.xMin), Py(e.yMin), Py(e.yMax), name + ": còn chữ cũ bên TRÁI vùng xóa");
                AssertNoBrightInk(sheet, Px(e.xMin), Px(e.xMin), Px(e.xMax), Py(e.yMax), Py(e.yMax + bandY), name + ": còn chữ cũ PHÍA TRÊN vùng xóa");
                AssertNoBrightInk(sheet, Px(e.xMin), Px(e.xMin), Px(e.xMax), Py(e.yMin - bandY), Py(e.yMin), name + ": còn chữ cũ PHÍA DƯỚI vùng xóa");
            }
            finally
            {
                Object.DestroyImmediate(sheet);
            }
        }
    }

    [Test]
    public void FrameCenter_MatchesOpaqueSpanOfOriginalArt()
    {
        foreach (string name in MenuButtonLayout.Buttons)
        {
            Color32[] crop = LoadCrop(name, out int width, out _);
            (int left, int right) = ButtonArt.GetOpaqueSpanX(crop, width, 128);
            Assert.AreEqual((left + right + 1) * 0.5f / width, MenuButtonLayout.GetFrameCenter(name), 0.003f, name);
        }
    }

    [Test]
    public void TextOnlyArt_IconErased_FrameKept()
    {
        foreach (string name in MenuButtonLayout.Buttons)
        {
            Color32[] crop = LoadCrop(name, out int width, out int height);
            (int left, int right) = ButtonArt.GetOpaqueSpanX(crop, width, 128);
            MenuButtonLayout.MakeTextOnlyArt(crop, width, name);

            var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                sheet.SetPixels32(crop);
                sheet.Apply();
                Rect e = MenuButtonLayout.GetEraseArea(name);
                int sourceX = Mathf.RoundToInt(MenuButtonLayout.GetSourceColumn(name) * width);
                int innerLeft = left + right - Mathf.RoundToInt(e.xMax * width);
                int y0 = Mathf.RoundToInt((e.yMin - 0.02f) * height), y1 = Mathf.RoundToInt((e.yMax + 0.02f) * height);
                AssertNoBrightInk(sheet, sourceX, innerLeft, sourceX, y0, y1, name + ": còn icon");

                Assert.Greater(crop[(height / 2) * width + left + 2].a, 200, name + ": mất khung trái");
                Assert.Greater(crop[(height / 2) * width + right - 2].a, 200, name + ": mất khung phải");
            }
            finally
            {
                Object.DestroyImmediate(sheet);
            }
        }
    }

    private static Color32[] LoadCrop(string name, out int width, out int height)
    {
        (string path, string spriteName) = MenuButtonLayout.GetSourceArt(name);
        Sprite sprite = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .FirstOrDefault(s => spriteName == null || s.name == spriteName);
        Assert.IsNotNull(sprite, name + ": thiếu ảnh gốc " + path);

        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            sheet.LoadImage(System.IO.File.ReadAllBytes(path));
            var r = new RectInt(Mathf.RoundToInt(sprite.rect.x), Mathf.RoundToInt(sprite.rect.y), Mathf.RoundToInt(sprite.rect.width), Mathf.RoundToInt(sprite.rect.height));
            width = r.width;
            height = r.height;
            return CropOf(sheet.GetPixels32(), sheet.width, r);
        }
        finally
        {
            Object.DestroyImmediate(sheet);
        }
    }

    private static Color32[] CropOf(Color32[] all, int sheetWidth, RectInt r)
    {
        var crop = new Color32[r.width * r.height];
        for (int y = 0; y < r.height; y++)
            for (int x = 0; x < r.width; x++)
                crop[y * r.width + x] = all[(r.y + y) * sheetWidth + r.x + x];
        return crop;
    }

    [Test]
    public void MirrorRightOntoLeft_CopiesAcrossAxis_OnlyLeftOfLimit()
    {
        Color32 A = new Color32(1, 0, 0, 255), B = new Color32(2, 0, 0, 255), C = new Color32(3, 0, 0, 255);
        Color32 D = new Color32(4, 0, 0, 255), E = new Color32(5, 0, 0, 255), F = new Color32(6, 0, 0, 255);
        var rows = new[] { A, B, C, D, E, F, A, B, C, D, E, F };
        ButtonArt.MirrorRightOntoLeft(rows, 6, 1, 5, 1, 1);
        CollectionAssert.AreEqual(new[] { A, B, C, D, E, F, F, E, C, D, E, F }, rows);
    }

    private static void AssertNoBrightInk(Texture2D sheet, int sourceX, int x0, int x1, int y0, int y1, string message)
    {
        int bright = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Color32 c = sheet.GetPixel(x, y);
                Color32 s = sheet.GetPixel(sourceX, y);
                int difference = Mathf.Abs(c.r - s.r) + Mathf.Abs(c.g - s.g) + Mathf.Abs(c.b - s.b);
                if (0.3f * c.r + 0.59f * c.g + 0.11f * c.b > 170f && difference > 120)
                    bright++;
            }

        Assert.AreEqual(0, bright, message + " (" + bright + " điểm sáng, x " + x0 + "–" + x1 + ", y " + y0 + "–" + y1 + ")");
    }

    [Test]
    public void Keys_AreMenuEntries()
    {
        CollectionAssert.AreEqual(new[] { "menu.newgame", "menu.loadgame", "menu.shop", "menu.howtoplay", "menu.settings", "menu.quit" },
            System.Array.ConvertAll(MenuButtonLayout.Buttons, MenuButtonLayout.GetKey));
        Assert.IsFalse(MenuButtonLayout.Has("BackButton"));
    }
}
