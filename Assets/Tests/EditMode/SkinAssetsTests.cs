using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SkinAssetsTests
{
    private const string SetupHint = " — chạy Tools > Chumn Chapter > Setup Menu Panels";

    private static SkinData[] LoadAll()
    {
        return AssetDatabase.FindAssets("t:SkinData", new[] { "Assets/Data/Skins" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<SkinData>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();
    }

    [Test]
    public void SkinFiles_ExistWithOneDefaultPerTarget()
    {
        SkinData[] all = LoadAll();
        Assert.AreEqual(SkinSettings.CreateDefaults().Length, all.Length, "Thiếu / thừa file skin" + SetupHint);

        foreach (SkinTarget target in new[] { SkinTarget.Chumn, SkinTarget.Ship })
        {
            SkinSettings[] mine = all.Select(s => s.Settings).Where(s => s.target == target).ToArray();
            Assert.AreEqual(1, mine.Count(s => s.isDefault), target + ": đúng 1 skin mặc định");
            Assert.IsTrue(mine.All(s => s.price >= 0), "Giá không âm");
            Assert.IsTrue(mine.All(s => s.previewSprite != null), target + ": thiếu hình xem trước" + SetupHint);
        }

        Assert.AreEqual(all.Length, all.Select(s => s.Settings.skinId).Distinct().Count(), "skinId không được trùng");
    }

    [Test]
    public void SkinFiles_PricesMatchDefaults()
    {
        foreach (SkinSettings expected in SkinSettings.CreateDefaults())
        {
            SkinData file = LoadAll().FirstOrDefault(s => s.Settings.skinId == expected.skinId);
            Assert.IsNotNull(file, expected.skinId + SetupHint);
            Assert.AreEqual(expected.price, file.Settings.price, expected.skinId + ": giá trong file khác CreateDefaults");
        }
    }

    [Test]
    public void SkinMaterial_ExistsInResources_AndUsesSkinShader()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SkinHueShift.mat");

        Assert.IsNotNull(material, "Thiếu Assets/Resources/SkinHueShift.mat (shader skin sẽ không có trong bản build)" + SetupHint);
        Assert.AreEqual(SkinMaterials.ShaderName, material.shader.name);
    }
}
