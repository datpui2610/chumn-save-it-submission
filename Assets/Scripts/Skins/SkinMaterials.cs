using System.Collections.Generic;
using UnityEngine;

public static class SkinMaterials
{
    public const string ShaderName = "Chumn/SpriteHueShift";
    public const string ResourcePath = "SkinHueShift";

    private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

    public static Material GetMaterial(SkinSettings skin)
    {
        if (skin == null || skin.isDefault)
            return null;

        if (Cache.TryGetValue(skin.skinId, out Material cached) && cached != null)
        {
            Apply(cached, skin);
            return cached;
        }

        Material material = CreateMaterial();
        if (material == null)
        {
            Debug.LogWarning("[Skin] Không nạp được shader " + ShaderName + " → skin " + skin.skinId + " giữ màu gốc.");
            return null;
        }

        material.name = "Skin_" + skin.skinId;
        Apply(material, skin);
        Cache[skin.skinId] = material;
        return material;
    }

    private static Material CreateMaterial()
    {
        Material template = Resources.Load<Material>(ResourcePath);
        if (template != null)
            return new Material(template);

        Shader shader = Shader.Find(ShaderName);
        return shader != null ? new Material(shader) : null;
    }

    private static void Apply(Material material, SkinSettings skin)
    {
        material.SetFloat("_Hue", skin.hueShift);
        material.SetFloat("_Saturation", skin.saturation);
        material.SetFloat("_Brightness", skin.brightness);
    }
}
