using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;

public class IntroFontTests
{
    private const string FontPath = "Assets/Fonts/ChakraPetch-Bold SDF.asset";

    [Test]
    public void DynamicFont_HasAllStoryCharacters()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        Assert.IsNotNull(font, "Chưa có font Dynamic — chạy Tools > Chumn UI > Import UI Kit");
        Assert.AreEqual(AtlasPopulationMode.Dynamic, font.atlasPopulationMode, "Font phải ở chế độ Dynamic");

        bool hasAll = font.HasCharacters(IntroStory.AllText, out uint[] missing, false, true);

        string missingText = missing == null
            ? ""
            : string.Join(" ", missing.Select(code => char.ConvertFromUtf32((int)code)));

        Assert.IsTrue(hasAll, "Font thiếu ký tự: " + missingText);
    }
}
