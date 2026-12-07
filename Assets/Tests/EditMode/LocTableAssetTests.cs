using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class LocTableAssetTests
{
    private static LocTable RealTable()
    {
        TextAsset asset = Resources.Load<TextAsset>(Loc.TablePath);
        Assert.IsNotNull(asset, "Thiếu Resources/" + Loc.TablePath);
        return LocTable.Parse(asset.text);
    }

    private static void AssertBoth(LocTable table, string key)
    {
        Assert.IsTrue(table.TryGet(key, GameLanguage.Vietnamese, out _), "Bảng dịch thiếu bản Việt: " + key);
        Assert.IsTrue(table.TryGet(key, GameLanguage.English, out _), "Bảng dịch thiếu bản Anh: " + key);
    }

    [Test]
    public void RealTable_NoProblems_EveryKeyHasBothLanguages()
    {
        LocTable table = RealTable();
        CollectionAssert.IsEmpty(table.Problems, string.Join("\n", table.Problems));
        Assert.Greater(table.Keys.Count, 100, "Bảng dịch phải có đủ chữ của game (bản duyệt ~140 mã)");
        foreach (string key in table.Keys)
            AssertBoth(table, key);
    }

    [Test]
    public void Vietnamese_SaysMauNotHp_ExclamationMatchesEnglish()
    {
        LocTable table = RealTable();
        foreach (string key in table.Keys)
        {
            table.TryGet(key, GameLanguage.Vietnamese, out string vi);
            table.TryGet(key, GameLanguage.English, out string en);
            Assert.IsFalse(Regex.IsMatch(vi, @"\bHP\b"), key + ": bản Việt còn chữ HP: " + vi);
            if (key.StartsWith("wave.") || key.StartsWith("shop.") || key.StartsWith("float."))
                Assert.AreEqual(en.TrimEnd().EndsWith("!"), vi.TrimEnd().EndsWith("!"), key + ": dấu ! lệch: " + en + " / " + vi);
        }
    }

    [Test]
    public void CodeKeys_AllInTable()
    {
        LocTable table = RealTable();
        var pattern = new Regex("Loc\\.(?:Get|Format)\\(\\s*\"([^\"]+)\"");
        foreach (string file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
        {
            foreach (Match m in pattern.Matches(File.ReadAllText(file)))
                Assert.IsTrue(table.Keys.Contains(m.Groups[1].Value), Path.GetFileName(file) + " dùng mã không có trong bảng: " + m.Groups[1].Value);
        }
    }

    [Test]
    public void SceneKeys_AllInTable()
    {
        LocTable table = RealTable();
        string guid = AssetDatabase.AssetPathToGUID("Assets/Scripts/Localization/LocalizedText.cs");
        Assert.IsNotEmpty(guid);

        foreach (string path in new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Game.unity", "Assets/Scenes/Intro.unity", "Assets/Prefabs/UI/SettingsPanel.prefab" })
        {
            foreach (string block in File.ReadAllText(path).Split(new[] { "--- !u!" }, StringSplitOptions.None))
            {
                if (!block.Contains("guid: " + guid))
                    continue;

                Match key = Regex.Match(block, @"\n  key: ([^\r\n]*)");
                Assert.IsTrue(key.Success, path + ": LocalizedText không có mã");
                string value = key.Groups[1].Value.Trim();
                Assert.IsTrue(table.Keys.Contains(value), path + ": LocalizedText dùng mã không có trong bảng: " + value);
            }
        }
    }

    [Test]
    public void DataKeys_AllInTable()
    {
        LocTable table = RealTable();

        foreach (string guid in AssetDatabase.FindAssets("t:ChapterData"))
        {
            ChapterSettings chapter = AssetDatabase.LoadAssetAtPath<ChapterData>(AssetDatabase.GUIDToAssetPath(guid)).Settings;
            AssertBoth(table, "chapter." + chapter.chapterNumber + ".title");
            if (!string.IsNullOrEmpty(chapter.storyLine))
                AssertBoth(table, "chapter." + chapter.chapterNumber + ".story");
        }

        foreach (string guid in AssetDatabase.FindAssets("t:SkinData"))
            AssertBoth(table, "skin." + AssetDatabase.LoadAssetAtPath<SkinData>(AssetDatabase.GUIDToAssetPath(guid)).Settings.skinId + ".name");

        foreach (ShopItemId id in Enum.GetValues(typeof(ShopItemId)))
        {
            AssertBoth(table, "shop.item." + id.ToString().ToLowerInvariant() + ".name");
            AssertBoth(table, "shop.item." + id.ToString().ToLowerInvariant() + ".desc");
        }

        foreach (ShopUpgradeUI.UpgradeType type in Enum.GetValues(typeof(ShopUpgradeUI.UpgradeType)))
        {
            AssertBoth(table, "shop.upgrade." + type.ToString().ToLowerInvariant() + ".name");
            AssertBoth(table, "shop.upgrade." + type.ToString().ToLowerInvariant() + ".desc");
        }

        for (int i = 1; i <= IntroStory.CreateBeats().Length; i++)
            AssertBoth(table, "intro.beat" + i);
    }
}
