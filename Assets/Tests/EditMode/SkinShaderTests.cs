using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SkinShaderTests
{
    private SkinSettings Skin(string id) { return SkinSettings.CreateDefaults().First(s => s.skinId == id); }

    [Test]
    public void Shader_Exists_AndIsSupported()
    {
        Shader shader = Shader.Find(SkinMaterials.ShaderName);

        Assert.IsNotNull(shader, "Thiếu shader " + SkinMaterials.ShaderName);
        Assert.IsTrue(shader.isSupported, "Shader không chạy được (lỗi compile shader — xem Console)");
    }

    [Test]
    public void DefaultSkin_ReturnsNullMaterial()
    {
        Assert.IsNull(SkinMaterials.GetMaterial(Skin("chumn_default")));
        Assert.IsNull(SkinMaterials.GetMaterial(null));
    }

    [Test]
    public void NonDefaultSkin_SetsShaderParams_AndCaches()
    {
        SkinSettings ember = Skin("chumn_ember");

        Material material = SkinMaterials.GetMaterial(ember);

        Assert.IsNotNull(material);
        Assert.AreEqual(SkinMaterials.ShaderName, material.shader.name);
        Assert.AreEqual(ember.hueShift, material.GetFloat("_Hue"), 0.0001f);
        Assert.AreEqual(ember.saturation, material.GetFloat("_Saturation"), 0.0001f);
        Assert.AreEqual(ember.brightness, material.GetFloat("_Brightness"), 0.0001f);
        Assert.AreSame(material, SkinMaterials.GetMaterial(ember), "Cùng skin dùng lại 1 material");

        ember.hueShift = 0.2f;
        Assert.AreEqual(0.2f, SkinMaterials.GetMaterial(ember).GetFloat("_Hue"), 0.0001f);
    }
}
