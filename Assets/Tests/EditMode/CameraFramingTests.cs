using NUnit.Framework;

public class CameraFramingTests
{
    [Test]
    public void BottomEdge_StaysPut()
    {
        float y = CameraFraming.GetCameraY(23f, 18.8f, 0f);
        Assert.AreEqual(4.2f, y, 0.0001f);
        Assert.AreEqual(-18.8f, y - 23f, 0.0001f, "Mép dưới giữ nguyên");
        Assert.AreEqual(0f, CameraFraming.GetCameraY(18.8f, 18.8f, 0f), 0.0001f, "Chương 1 không đổi");
    }

    [Test]
    public void SpawnY_FiveBelowTop()
    {
        Assert.AreEqual(13.8f, CameraFraming.GetSpawnY(0f, 18.8f, 5f), 0.0001f, "Như chương 1 hiện tại");
        Assert.AreEqual(22.2f, CameraFraming.GetSpawnY(4.2f, 23f, 5f), 0.0001f, "Chương 3 rơi xa hơn 8,4 đơn vị");
    }

    [Test]
    public void LerpSize_SmoothEnds()
    {
        Assert.AreEqual(18.8f, CameraFraming.LerpSize(18.8f, 23f, 0f), 0.0001f);
        Assert.AreEqual(23f, CameraFraming.LerpSize(18.8f, 23f, 1f), 0.0001f);
        Assert.AreEqual(20.9f, CameraFraming.LerpSize(18.8f, 23f, 0.5f), 0.0001f);
        Assert.AreEqual(23f, CameraFraming.LerpSize(18.8f, 23f, 5f), 0.0001f);
    }

    [Test]
    public void ChapterDefaults_CameraSizes()
    {
        ChapterSettings[] chapters = ChapterSettings.CreateDefaults();
        Assert.AreEqual(18.8f, chapters[0].cameraSize, 0.0001f);
        Assert.AreEqual(21f, chapters[1].cameraSize, 0.0001f);
        Assert.AreEqual(23f, chapters[2].cameraSize, 0.0001f);
    }
}
