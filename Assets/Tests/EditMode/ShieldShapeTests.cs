using NUnit.Framework;
using UnityEngine;

public class ShieldShapeTests
{
    [Test]
    public void Rasterize_FillsCellsInsideTriangle()
    {
        Vector2[] vertices = { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(0f, 4f) };
        ushort[] triangles = { 0, 1, 2 };

        bool[] solid = ShieldShape.RasterizeTriangles(vertices, triangles, Vector2.zero, 1f, 5, 5);

        Assert.IsTrue(solid[0 * 5 + 0], "ô (0,0) nằm trong");
        Assert.IsTrue(solid[1 * 5 + 2], "ô (2,1) nằm trong");
        Assert.IsFalse(solid[3 * 5 + 3], "ô (3,3) nằm ngoài");
        Assert.IsFalse(solid[4 * 5 + 4], "ô (4,4) nằm ngoài");
    }

    [Test]
    public void DistanceField_FromSingleSolidCell()
    {
        var solid = new bool[5 * 5];
        solid[2 * 5 + 2] = true;

        float[] d = ShieldShape.DistanceField(solid, 5, 5);

        Assert.AreEqual(0f, d[2 * 5 + 2], 0.001f, "ô thân tàu");
        Assert.AreEqual(1f, d[2 * 5 + 3], 0.001f, "kề cạnh");
        Assert.AreEqual(Mathf.Sqrt(2f), d[3 * 5 + 3], 0.001f, "kề chéo");
        Assert.AreEqual(2f, d[2 * 5 + 4], 0.001f);
        Assert.AreEqual(2f * Mathf.Sqrt(2f), d[0], 0.001f, "góc lưới");
    }

    [TestCase(0f, 1f, 0f, true)]
    [TestCase(1f, 1f, 0f, true)]
    [TestCase(1.2f, 1f, 0f, false)]
    [TestCase(1.2f, 1f, 0.5f, true)]
    public void InsideShell(float distanceToHull, float thickness, float radius, bool expected)
    {
        Assert.AreEqual(expected, ShieldShape.IsInsideShell(distanceToHull, thickness, radius));
    }

    [Test]
    public void FromSprite_DistanceToSquareHull()
    {
        var texture = new Texture2D(100, 100);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 100f, 100f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

        try
        {
            ShieldShape shape = ShieldShape.FromSprite(sprite, 0.05f, 1f);

            Assert.AreEqual(0f, shape.DistanceToHull(Vector2.zero), 0.001f, "tâm sprite = thân tàu");
            Assert.AreEqual(0.3f, shape.DistanceToHull(new Vector2(0.8f, 0f)), 0.06f, "cách mép phải 0.3");
            Assert.IsTrue(float.IsPositiveInfinity(shape.DistanceToHull(new Vector2(5f, 5f))), "ngoài lưới = rất xa");
        }
        finally
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }
}
