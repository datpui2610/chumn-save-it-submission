using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class RunAnimationAssetTests
{
    private const string ClipPath = "Assets/Art/Player/Sprites/Player_Run.anim";
    private const string SetupHint = " — chạy Tools > Chumn Player > Setup Run + Jump Animation rồi thử lại";

    private const float VisualScale = 2f;
    private const string IdleTexturePath = "Assets/Art/Player/Sprites/Player_Idle.png";

    private static AnimationClip Clip => AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);

    private static float IdleHeight() => MeasureIdle().height;

    private static float IdleFeetBelowPivot() => MeasureIdle().feet;

    private static (float height, float feet) MeasureIdle()
    {
        Sprite idle = AssetDatabase.LoadAllAssetsAtPath(IdleTexturePath).OfType<Sprite>().OrderBy(s => s.name).First();
        Texture2D texture = LoadPixels(idle);
        Color32[] pixels = texture.GetPixels32();
        RectInt rect = new RectInt((int)idle.rect.x, (int)idle.rect.y, (int)idle.rect.width, (int)idle.rect.height);
        int top = -1;
        int bottom = int.MaxValue;

        for (int y = rect.yMin; y < rect.yMax; y++)
        {
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                if (pixels[y * texture.width + x].a == 0)
                    continue;

                top = Mathf.Max(top, y);
                bottom = Mathf.Min(bottom, y);
            }
        }

        Object.DestroyImmediate(texture);
        Assert.GreaterOrEqual(top, bottom, "Hình đứng yên trống");
        float height = (top - bottom + 1) / idle.pixelsPerUnit * VisualScale;
        float feet = (idle.pivot.y - (bottom - rect.yMin)) / idle.pixelsPerUnit * VisualScale;
        return (height, feet);
    }

    private static Sprite[] ClipSprites()
    {
        Assert.IsNotNull(Clip, "Không tìm thấy " + ClipPath);

        EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(Clip)
            .Single(b => b.propertyName == "m_Sprite");

        return AnimationUtility.GetObjectReferenceCurve(Clip, binding).Select(k => (Sprite)k.value).ToArray();
    }

    private static Texture2D LoadPixels(Sprite sprite)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))), sprite.name);
        return texture;
    }

    [Test]
    public void Clip_HasFourDifferentFrames_AndLoops()
    {
        Sprite[] sprites = ClipSprites();

        Assert.AreEqual(4, sprites.Length, "4 khung" + SetupHint);
        Assert.AreEqual(4, sprites.Distinct().Count(), "4 khung phải khác nhau" + SetupHint);
        Assert.AreEqual(12f, Clip.frameRate, 0.01f, "12 khung mỗi giây" + SetupHint);
        Assert.IsTrue(AnimationUtility.GetAnimationClipSettings(Clip).loopTime, "Clip chạy phải lặp");
        Assert.AreEqual(4f / 12f, Clip.length, 0.01f, "Khung cuối cũng phải đủ thời gian" + SetupHint);
    }

    [Test]
    public void Frames_ShareCanvas_AndFeetLineUpWithIdle()
    {
        Sprite[] sprites = ClipSprites();
        Assert.AreEqual(4, sprites.Length, SetupHint);
        float idleFeet = IdleFeetBelowPivot();

        foreach (Sprite sprite in sprites)
        {
            Assert.AreEqual(sprites[0].rect.size, sprite.rect.size, sprite.name + ": khác khổ" + SetupHint);
            Assert.AreEqual(sprites[0].pixelsPerUnit, sprite.pixelsPerUnit, 0.001f, sprite.name + ": khác PPU" + SetupHint);

            float feetBelowPivot = -sprite.bounds.min.y * VisualScale;
            Assert.AreEqual(idleFeet, feetBelowPivot, 0.03f, sprite.name + ": chân lệch so với hình đứng yên (" + idleFeet.ToString("0.00") + ")" + SetupHint);
        }
    }

    [Test]
    public void Frames_FeetTouchCanvasBottom_AndCharacterMatchesIdleHeight()
    {
        Sprite[] sprites = ClipSprites();
        Assert.AreEqual(4, sprites.Length, SetupHint);
        float idleHeight = IdleHeight();

        foreach (Sprite sprite in sprites)
        {
            Texture2D texture = LoadPixels(sprite);
            Color32[] pixels = texture.GetPixels32();
            int top = -1;
            int bottom = int.MaxValue;

            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    if (pixels[y * texture.width + x].a == 0)
                        continue;

                    top = Mathf.Max(top, y);
                    bottom = Mathf.Min(bottom, y);
                }
            }

            Assert.AreEqual(0, bottom, sprite.name + ": chân phải sát đáy khung");
            Assert.AreEqual(idleHeight, (top + 1) / sprite.pixelsPerUnit * VisualScale, PixelWorld.CellSize,
                sprite.name + ": phải cao bằng hình đứng yên (" + idleHeight.ToString("0.00") + " unit)" + SetupHint);
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void Frames_StaySharpOnScreen()
    {
        Sprite[] sprites = ClipSprites();
        Assert.AreEqual(4, sprites.Length, SetupHint);

        foreach (Sprite sprite in sprites)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));

            Assert.IsFalse(importer.mipmapEnabled, sprite.name + ": tắt mipmap (ô pixel sắc cạnh)" + SetupHint);
            Assert.AreEqual(FilterMode.Point, importer.filterMode, sprite.name + ": phải Point (không làm mịn)" + SetupHint);
        }
    }

    [Test]
    public void Frames_HaveNoSoftGlow()
    {
        Sprite[] sprites = ClipSprites();
        Assert.AreEqual(4, sprites.Length, SetupHint);

        foreach (Sprite sprite in sprites)
        {
            Texture2D texture = LoadPixels(sprite);
            int soft = texture.GetPixels32().Count(p => p.a != 0 && p.a != 255);
            Object.DestroyImmediate(texture);

            Assert.AreEqual(0, soft, sprite.name + ": còn điểm bán trong suốt");
        }
    }

    [Test]
    public void Legs_ReallyChange_BetweenFrames()
    {
        const float minChanged = 0.15f;
        const int minBrightnessChange = 40;

        Sprite[] sprites = ClipSprites();
        Assert.AreEqual(4, sprites.Length, SetupHint);

        Texture2D[] textures = sprites.Select(LoadPixels).ToArray();

        for (int i = 0; i < textures.Length; i++)
        {
            Texture2D a = textures[i];
            Texture2D b = textures[(i + 1) % textures.Length];
            Color32[] pixelsA = a.GetPixels32();
            Color32[] pixelsB = b.GetPixels32();
            int legRows = a.height * 2 / 5;
            int changed = 0;
            int total = 0;

            for (int p = 0; p < a.width * legRows; p++)
            {
                bool solidA = pixelsA[p].a > 0;
                bool solidB = pixelsB[p].a > 0;

                if (!solidA && !solidB)
                    continue;

                total++;
                int brightnessA = pixelsA[p].r + pixelsA[p].g + pixelsA[p].b;
                int brightnessB = pixelsB[p].r + pixelsB[p].g + pixelsB[p].b;

                if (solidA != solidB || Mathf.Abs(brightnessA - brightnessB) > minBrightnessChange * 3)
                    changed++;
            }

            float ratio = (float)changed / Mathf.Max(total, 1);
            Assert.GreaterOrEqual(ratio, minChanged, "Khung " + i + " sang khung " + ((i + 1) % textures.Length) + ": chân gần như không đổi");
        }

        foreach (Texture2D texture in textures)
            Object.DestroyImmediate(texture);
    }
}
