using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

public class UiGlyphTests
{
    private static readonly string[] UiFontFiles =
    {
        "Assets/Fonts/ChakraPetch-Bold.ttf",
        "Assets/Fonts/ChakraPetch-Regular.ttf"
    };

    private static string[] RuntimeTexts()
    {
        return new[]
        {
            PauseManager.FormatWave(3),
            BestWaveText.Format(12),
            ComboUI.Format(12, 2f),
            ComboUI.Format(5, 1.5f),
            CoinDoublerUI.Format(7f),
            AmmoUI.Format(30),
            ItemDropper.DoubleCoinText,
            ItemDropper.RepairText
        };
    }

    private static bool HasGlyph(char c)
    {
        return FontEngine.TryGetGlyphWithUnicodeValue(c, GlyphLoadFlags.LOAD_NO_BITMAP, out Glyph glyph) && glyph.index != 0;
    }

    [Test]
    public void RuntimeTexts_AllGlyphsInUiFont()
    {
        foreach (string path in UiFontFiles)
        {
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Path.GetFullPath(path)), "Không mở được " + path);

            foreach (string text in RuntimeTexts())
            {
                foreach (char c in text)
                {
                    if (char.IsWhiteSpace(c))
                        continue;

                    Assert.IsTrue(HasGlyph(c), Path.GetFileName(path) + " thiếu ký tự '" + c + "' (U+" + ((int)c).ToString("X4") + ") trong \"" + text + "\"");
                }
            }
        }
    }

    [Test]
    public void LocTable_BothColumns_AllGlyphsInUiFont()
    {
        LocTable table = LocTable.Parse(UnityEngine.Resources.Load<UnityEngine.TextAsset>(Loc.TablePath).text);
        foreach (string path in UiFontFiles)
        {
            Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Path.GetFullPath(path)), "Không mở được " + path);
            foreach (string key in table.Keys)
            {
                foreach (GameLanguage language in new[] { GameLanguage.Vietnamese, GameLanguage.English })
                {
                    if (!table.TryGet(key, language, out string text))
                        continue;
                    foreach (char c in text)
                    {
                        if (char.IsWhiteSpace(c))
                            continue;
                        Assert.IsTrue(HasGlyph(c), Path.GetFileName(path) + " thiếu ký tự '" + c + "' (U+" + ((int)c).ToString("X4") + ") trong " + key + "/" + language);
                    }
                }
            }
        }
    }

    [Test]
    public void GlyphCheck_DetectsMissingGlyph()
    {
        Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(Path.GetFullPath(UiFontFiles[0])));
        Assert.IsFalse(HasGlyph('漢'), "Chakra Petch không có chữ Hán");
        Assert.IsTrue(HasGlyph('ữ'), "Chakra Petch có dấu tiếng Việt");
        Assert.IsTrue(HasGlyph('Ạ'), "Chakra Petch có dấu tiếng Việt in hoa");
        Assert.IsTrue(HasGlyph('•'), "Chakra Petch có dấu •");
        Assert.IsTrue(HasGlyph('×'), "Chakra Petch có dấu ×");
    }

    [Test]
    public void TmpDefaultFont_IsUiFontBold()
    {
        Assert.IsNotNull(TMP_Settings.defaultFontAsset);
        Assert.AreEqual("ChakraPetch-Bold SDF", TMP_Settings.defaultFontAsset.name, "Chữ tạo bằng code (FloatingText) phải cùng font giao diện");
    }
}
