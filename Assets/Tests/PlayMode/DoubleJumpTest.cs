using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class DoubleJumpTest
{
    private static string BestWaveKey => GameSave.Key("BestWave");
    private const string SetupHint = " — chạy Tools > Chumn Player > Setup Run + Jump Animation rồi thử lại";
    private const int RisePoseFrame = 3;
    private const int FallPoseFrame = 1;

    private bool hadBestWave;
    private int savedBestWave;
    private PlayerMovement movement;
    private SpriteRenderer visual;
    private int jumpEvents;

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

    private IEnumerator LoadGameOnGround()
    {
        SceneManager.LoadScene("Game");
        yield return null;
        yield return null;

        Object.FindFirstObjectByType<WaveManager>().StopWaves();

        movement = Object.FindFirstObjectByType<PlayerMovement>();
        visual = movement.playerVisual;
        jumpEvents = 0;
        movement.OnJumped += _ => jumpEvents++;

        yield return WaitUntilOr(() => movement.IsGrounded, 3f);
        Assert.IsTrue(movement.IsGrounded, "Chumn phải đứng trên tàu trước khi thử nhảy");
    }

    private static IEnumerator WaitUntilOr(System.Func<bool> condition, float seconds)
    {
        float timeout = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < timeout)
            yield return null;
    }

    private float VelocityY => movement.GetComponent<Rigidbody2D>().linearVelocityY;

    private float Tilt => Mathf.DeltaAngle(0f, visual.transform.localEulerAngles.z);

    private float firstTilt;

    private IEnumerator WaitForFlipToStart()
    {
        float timeout = Time.realtimeSinceStartup + 1f;
        while (Mathf.Abs(Tilt) < 1f && Time.realtimeSinceStartup < timeout)
            yield return null;

        firstTilt = Tilt;
    }

    private IEnumerator WaitForLanding()
    {
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        yield return WaitUntilOr(() => movement.IsGrounded && VelocityY <= 0.01f, 4f);
        Assert.IsTrue(movement.IsGrounded, "Phải chạm đất lại");
    }

    private void AssertPose(int frame, string when)
    {
        Assert.AreEqual("run_" + frame, visual.sprite.name, when + SetupHint);
    }

    [UnityTest]
    public IEnumerator Scene_AllowsTwoJumps()
    {
        yield return LoadGameOnGround();

        Assert.AreEqual(2, movement.maxJumps, "maxJumps trong scene" + SetupHint);
    }

    [UnityTest]
    public IEnumerator FastTaps_NeverGiveAThirdJump()
    {
        yield return LoadGameOnGround();

        for (int i = 0; i < 5; i++)
        {
            movement.TryJump();
            yield return null;
        }

        Assert.AreEqual(2, jumpEvents, "Bấm nhanh liên tục vẫn chỉ được 2 lần");

        yield return new WaitForSeconds(0.2f);
        movement.TryJump();
        Assert.AreEqual(2, jumpEvents, "Đang trên không, đã nhảy đủ 2 lần");
    }

    [UnityTest]
    public IEnumerator SecondJump_WorksInTheAir_AndGoesHigher()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        yield return new WaitForSeconds(0.2f);

        float speedBefore = VelocityY;
        movement.TryJump();

        Assert.AreEqual(2, jumpEvents, "Lần 2 trên không phải được nhận");
        Assert.Greater(VelocityY, speedBefore, "Lần 2 phải đẩy lên tiếp");
    }

    [UnityTest]
    public IEnumerator Landing_GivesJumpsBack()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();
        Assert.AreEqual(2, jumpEvents);

        yield return WaitForLanding();
        yield return null;

        movement.TryJump();
        Assert.AreEqual(3, jumpEvents, "Chạm đất rồi phải nhảy lại được");
    }

    [UnityTest]
    public IEnumerator FirstJump_StaysUpright()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return new WaitForSeconds(0.15f);

        Assert.AreEqual(0f, Tilt, 1f, "Lần 1 không lộn vòng");
    }

    [UnityTest]
    public IEnumerator SecondJump_Flips_ThenEndsUpright()
    {
        yield return LoadGameOnGround();
        Assert.IsFalse(visual.flipX, "Thử khi đang quay sang phải");

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();

        yield return WaitForFlipToStart();
        Assert.Less(firstTilt, -1f, "Quay phải thì lộn theo chiều kim đồng hồ (Z âm)");

        yield return new WaitForSeconds(0.6f);
        Assert.AreEqual(0f, Tilt, 1f, "Lộn xong phải về thẳng");
    }

    [UnityTest]
    public IEnumerator Flip_IsQuick()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();
        yield return WaitForFlipToStart();
        Assert.Greater(Mathf.Abs(firstTilt), 1f, "Phải có lộn");

        yield return new WaitForSeconds(0.32f);
        Assert.AreEqual(0f, Tilt, 1f, "Sau 0.3 giây phải lộn xong");
    }

    [UnityTest]
    public IEnumerator FacingLeft_FlipsTheOtherWay()
    {
        yield return LoadGameOnGround();
        visual.flipX = true;

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();

        yield return WaitForFlipToStart();
        Assert.Greater(firstTilt, 1f, "Quay trái thì lộn ngược chiều kim đồng hồ (Z dương)");
    }

    [UnityTest]
    public IEnumerator Attack_CancelsFlip()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();
        yield return WaitForFlipToStart();
        Assert.Greater(Mathf.Abs(firstTilt), 1f, "Đang lộn");

        movement.enabled = false;
        yield return null;
        yield return null;

        Assert.AreEqual(0f, Tilt, 1f, "Chém thì thôi lộn");
        movement.enabled = true;
    }

    [UnityTest]
    public IEnumerator Pause_FreezesFlip()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();
        yield return WaitForFlipToStart();

        Time.timeScale = 0f;
        yield return null;
        float frozen = Tilt;
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual(frozen, Tilt, 0.5f, "Dừng game thì đứng yên");

        Time.timeScale = 1f;
        yield return new WaitForSeconds(0.7f);
        Assert.AreEqual(0f, Tilt, 1f, "Chơi tiếp thì lộn nốt rồi về thẳng");
    }

    [UnityTest]
    public IEnumerator InAir_UsesJumpPoses_NotIdleOrRun()
    {
        yield return LoadGameOnGround();
        Assert.IsTrue(visual.sprite.name.StartsWith("Player_Idle"), "Đứng yên: " + visual.sprite.name);

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        yield return null;
        yield return null;
        yield return null;
        Assert.Greater(VelocityY, 0f, "Đang bay lên");
        AssertPose(RisePoseFrame, "Bay lên: gối nâng");

        yield return WaitUntilOr(() => VelocityY < -1f, 2f);
        yield return null;
        yield return null;
        AssertPose(FallPoseFrame, "Rơi xuống: chân co");

        yield return WaitForLanding();
        yield return null;
        yield return null;
        yield return null;
        Assert.IsTrue(visual.sprite.name.StartsWith("Player_Idle"), "Chạm đất phải về hình đứng yên: " + visual.sprite.name);
    }

    [UnityTest]
    public IEnumerator SecondJump_UsesTuckedPose_WhileGoingUp()
    {
        yield return LoadGameOnGround();

        movement.TryJump();
        yield return WaitUntilOr(() => !movement.IsGrounded, 1f);
        movement.TryJump();
        yield return null;
        yield return null;
        yield return null;

        Assert.Greater(VelocityY, 0f, "Đang bay lên");
        AssertPose(FallPoseFrame, "Lần 2: co chân để lộn vòng");
    }
}
