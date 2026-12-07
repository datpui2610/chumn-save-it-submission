using NUnit.Framework;
using UnityEngine;

public class SlashEffectTests
{
    private GameObject slash;

    [TearDown]
    public void TearDown()
    {
        if (slash != null) Object.DestroyImmediate(slash);
    }

    private SpriteRenderer SpawnSlash()
    {
        slash = SlashEffect.Spawn(Vector3.zero, Vector2.right, Color.white, 3f, 0.15f);
        Assert.IsNotNull(slash, "Spawn phải trả về object vừa tạo");

        SpriteRenderer sr = slash.GetComponent<SpriteRenderer>();
        Assert.IsNotNull(sr, "Thiếu SpriteRenderer");
        Assert.IsNotNull(sr.sprite, "Thiếu sprite");
        return sr;
    }

    [Test]
    public void Spawn_DrawsAbovePlayerAndWind()
    {
        SpriteRenderer sr = SpawnSlash();

        Assert.AreEqual(12, sr.sortingOrder, "Phải nằm trên nhân vật (10), hiệu ứng gió (11) và dưới chữ nổi (20)");
    }

    [Test]
    public void Sprite_IsCrescentNotSquare()
    {
        Texture2D tex = SpawnSlash().sprite.texture;

        Assert.AreEqual(0f, tex.GetPixel(0, 0).a, 0.01f, "Góc dưới trái phải trong suốt");
        Assert.AreEqual(0f, tex.GetPixel(tex.width - 1, tex.height - 1).a, 0.01f, "Góc trên phải phải trong suốt");
        Assert.AreEqual(0f, tex.GetPixel(tex.width / 2, tex.height / 2).a, 0.01f, "Tâm phải trong suốt (lưỡi liềm rỗng ruột)");

        float maxAlpha = 0f;
        for (int y = 0; y < tex.height; y++)
        {
            for (int x = 0; x < tex.width; x++)
            {
                maxAlpha = Mathf.Max(maxAlpha, tex.GetPixel(x, y).a);
            }
        }

        Assert.Greater(maxAlpha, 0.5f, "Thân vệt chém phải sáng rõ");
    }
}
