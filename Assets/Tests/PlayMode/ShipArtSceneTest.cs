using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class ShipArtSceneTest
{
    private const string ShipPath = "Assets/Art/Ship/SpaceShip.png";
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const int ImageWidth = 2172;
    private const int ImageHeight = 724;
    private const int SpriteHeight = 687;
    private const int BodyTopFromBottom = 400;
    private const int MaxNozzleDepth = 45;
    private const float MaxStandingGap = 0.3f;

    private bool hadBestWave;
    private int savedBestWave;
    private Color32[] shipPixels;
    private Bounds shipBounds;

    [SetUp]
    public void SetUp()
    {
        hadBestWave = PlayerPrefs.HasKey(BestWaveKey);
        savedBestWave = PlayerPrefs.GetInt(BestWaveKey, 0);
    }

    [TearDown]
    public void TearDown()
    {
        if (hadBestWave)
            PlayerPrefs.SetInt(BestWaveKey, savedBestWave);
        else
            PlayerPrefs.DeleteKey(BestWaveKey);

        PlayerPrefs.Save();
        Time.timeScale = 1f;
    }

    private IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        Object.FindFirstObjectByType<WaveManager>().StopWaves();
        shipBounds = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>().bounds;

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(ShipPath)));
        shipPixels = texture.GetPixels32();
        Object.Destroy(texture);
    }

    private Vector2Int ToImage(Vector3 world)
    {
        int x = Mathf.RoundToInt((world.x - shipBounds.min.x) / shipBounds.size.x * ImageWidth);
        int y = Mathf.RoundToInt((world.y - shipBounds.min.y) / shipBounds.size.y * SpriteHeight);
        return new Vector2Int(x, y);
    }

    private bool IsSolid(int x, int y)
    {
        return x >= 0 && y >= 0 && x < ImageWidth && y < ImageHeight && shipPixels[y * ImageWidth + x].a > 0;
    }

    [UnityTest]
    public IEnumerator Flames_AllStartInsideTheShip()
    {
        yield return LoadGame();

        for (int i = 1; i <= 5; i++)
        {
            GameObject fire = GameObject.Find("EngineFire_" + i);
            Assert.IsNotNull(fire, "Thiếu EngineFire_" + i + " — chạy Tools > Chumn VFX > Setup Plane VFX");

            Vector2Int point = ToImage(fire.transform.position);
            Assert.IsTrue(IsSolid(point.x, point.y), $"EngineFire_{i} ở điểm ảnh {point} đang nổi ngoài thân tàu");
        }
    }

    [UnityTest]
    public IEnumerator VisibleFlames_ComeOutRightAtTheNozzle()
    {
        yield return LoadGame();

        foreach (int i in new[] { 2, 4, 5 })
        {
            Vector2Int point = ToImage(GameObject.Find("EngineFire_" + i).transform.position);

            int depth = 0;
            while (depth <= MaxNozzleDepth && IsSolid(point.x + depth, point.y))
                depth++;

            Assert.LessOrEqual(depth, MaxNozzleDepth, $"Lửa EngineFire_{i} sinh quá sâu trong thân tàu, sẽ bị che mất");
        }
    }

    [UnityTest]
    public IEnumerator WindEffect_SitsOnTheNose()
    {
        yield return LoadGame();

        Vector2Int point = ToImage(GameObject.Find("WindEffect_VFX").transform.position);

        Assert.IsTrue(IsSolid(point.x, point.y), $"Gió phải sinh từ trong mũi tàu, đang ở điểm ảnh {point}");

        int depth = 0;
        while (depth <= MaxNozzleDepth && IsSolid(point.x - depth, point.y))
            depth++;

        Assert.LessOrEqual(depth, MaxNozzleDepth, "Gió sinh quá xa đầu mũi tàu");
    }

    [UnityTest]
    public IEnumerator Chumn_StandsOnTheFuselageTop()
    {
        yield return LoadGame();

        float bodyTop = shipBounds.min.y + (float)BodyTopFromBottom / SpriteHeight * shipBounds.size.y;
        float groundTop = GameObject.Find("Ground").GetComponent<BoxCollider2D>().bounds.max.y;

        Assert.AreEqual(groundTop, bodyTop, MaxStandingGap, "Mặt trên thân tàu phải trùng mặt đất vật lý Chumn đang đứng");
    }

    [UnityTest]
    public IEnumerator WholeShip_FitsCameraView_AndMeteorsAppearNearTop()
    {
        yield return LoadGame();
        Camera view = Camera.main;
        SpriteRenderer ship = GameObject.Find("AirplaneVisual").GetComponent<SpriteRenderer>();

        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (Vector2 vertex in ship.sprite.vertices)
        {
            Vector3 world = ship.transform.TransformPoint(vertex);
            minX = Mathf.Min(minX, world.x);
            maxX = Mathf.Max(maxX, world.x);
            minY = Mathf.Min(minY, world.y);
            maxY = Mathf.Max(maxY, world.y);
        }

        Vector3 center = view.transform.position;
        float halfHeight = view.orthographicSize;
        Assert.GreaterOrEqual(minY, center.y - halfHeight, "Đáy động cơ lọt khỏi mép dưới màn hình");
        Assert.LessOrEqual(maxY, center.y + halfHeight, "Đuôi tàu lọt khỏi mép trên màn hình");

        foreach (float aspect in new[] { 16f / 9f, 16f / 10f })
        {
            float halfWidth = halfHeight * aspect;
            Assert.GreaterOrEqual(minX, center.x - halfWidth, "Mũi tàu lọt khỏi mép trái ở màn " + aspect.ToString("0.00"));
            Assert.LessOrEqual(maxX, center.x + halfWidth, "Đuôi tàu lọt khỏi mép phải ở màn " + aspect.ToString("0.00"));
        }

        MeteorSpawner spawner = Object.FindAnyObjectByType<MeteorSpawner>();
        float top = center.y + halfHeight;
        Assert.Less(spawner.spawnY, top, "Thiên thạch phải hiện trong màn (sau dấu !)");
        Assert.GreaterOrEqual(spawner.spawnY, top - 5f, "Thiên thạch hiện cách mép trên tối đa 5 unit như trước");
    }
}
