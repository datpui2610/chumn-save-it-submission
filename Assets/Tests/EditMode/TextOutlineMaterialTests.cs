using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class TextOutlineMaterialTests
{
    private const string FontFolder = "Assets/Fonts";

    [Test]
    public void OutlineMaterials_EnableOutlineKeyword()
    {
        int checkedCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { FontFolder }))
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (material == null || !material.HasProperty("_OutlineWidth") || material.GetFloat("_OutlineWidth") <= 0f)
                continue;

            checkedCount++;
            Assert.IsTrue(material.IsKeywordEnabled("OUTLINE_ON"),
                material.name + ": có độ dày viền nhưng chưa bật OUTLINE_ON → viền không hiện. Chạy lại Tools > Chumn UI > Style HUD.");
        }

        Assert.GreaterOrEqual(checkedCount, 2, "Phải có material viền HUD + MainMenu trong " + FontFolder);
    }
}
