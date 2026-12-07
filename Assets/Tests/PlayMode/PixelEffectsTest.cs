using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PixelEffectsTest
{
    [SetUp]
    public void SetUp() { GameSave.ClearAll(); }

    [TearDown]
    public void TearDown()
    {
        GameSave.ClearAll();
        Time.timeScale = 1f;
    }

    private static IEnumerator LoadGame()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<WaveManager>().StopWaves();
    }

    [UnityTest]
    public IEnumerator Slash_IsPixelSprite_NotRotatedOrScaled()
    {
        yield return LoadGame();

        GameObject slash = SlashEffect.Spawn(Vector3.zero, new Vector2(1f, 1f), Color.white, 3f, 0.3f);
        yield return null;

        SpriteRenderer renderer = slash.GetComponent<SpriteRenderer>();
        Assert.AreEqual(FilterMode.Point, renderer.sprite.texture.filterMode);
        Assert.AreEqual(1f / PixelWorld.CellSize, renderer.sprite.pixelsPerUnit, 0.01f);
        Assert.AreEqual(Quaternion.identity, slash.transform.rotation, "Ảnh không xoay (ô thẳng màn hình)");
        Assert.AreEqual(Vector3.one, slash.transform.localScale, "Ảnh không co giãn (ô giữ cỡ chuẩn)");
    }

    [UnityTest]
    public IEnumerator Flash_IsPixelDisc_AlphaInSteps()
    {
        yield return LoadGame();

        FlashEffect.Spawn(Vector3.zero, Color.white, 2f, 0.5f);
        yield return new WaitForSeconds(0.1f);

        SpriteRenderer renderer = GameObject.Find("FlashEffect").GetComponent<SpriteRenderer>();
        Assert.AreEqual(FilterMode.Point, renderer.sprite.texture.filterMode);
        Assert.AreEqual(Vector3.one, renderer.transform.localScale);
        float steps = renderer.color.a * 4f;
        Assert.AreEqual(Mathf.Round(steps), steps, 0.01f, "Độ đậm theo bậc 1/4");
    }

    [UnityTest]
    public IEnumerator Shield_DomeTextureIsPoint()
    {
        yield return LoadGame();

        Assert.IsNotNull(ShopCatalog.Instance, "Thiếu ShopCatalog");
        CoinManager.Instance.AddCoins(1000);
        Assert.IsTrue(ShopCatalog.Instance.TryBuy(ShopItemId.Shield));
        ShieldSkill shield = Object.FindAnyObjectByType<ShieldSkill>();
        Assert.IsTrue(shield.TryActivate(), "Bật Khiên");
        yield return null;

        SpriteRenderer dome = GameObject.Find("ShieldDome").GetComponent<SpriteRenderer>();
        Assert.AreEqual(FilterMode.Point, dome.sprite.texture.filterMode, "Khiên vẽ theo ô");
    }

    [UnityTest]
    public IEnumerator Overlay_AlphaInSixSteps()
    {
        yield return LoadGame();

        ScreenOverlay.Flash("TestFlash", Color.white, 0.5f);
        yield return new WaitForSecondsRealtime(0.05f);

        SpriteRenderer renderer = GameObject.Find("TestFlash").GetComponent<SpriteRenderer>();
        float steps = renderer.color.a * 6f;
        Assert.AreEqual(Mathf.Round(steps), steps, 0.01f, "Lớp phủ đổi theo bậc 1/6");
    }
}
