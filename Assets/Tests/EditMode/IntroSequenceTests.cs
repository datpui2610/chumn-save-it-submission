using NUnit.Framework;

public class IntroSequenceTests
{
    private const float Cps = 30f;
    private static readonly string Line = new string('a', 100);

    private IntroSequence CreateSequence()
    {
        var beats = new[]
        {
            new IntroBeat(Line, IntroAction.ZoomFromBlack),
            new IntroBeat(Line, IntroAction.PanWithStars),
            new IntroBeat(Line, IntroAction.MeteorsPass)
        };

        return new IntroSequence(beats, Cps);
    }

    [TestCase(0f, 30f, 100, 0)]
    [TestCase(0.5f, 30f, 100, 15)]
    [TestCase(10f, 30f, 20, 20)]
    public void VisibleCharacters_GrowWithTime(float elapsed, float cps, int length, int expected)
    {
        Assert.AreEqual(expected, IntroSequence.GetVisibleCharacters(elapsed, cps, length));
    }

    [Test]
    public void Begin_StartsFirstBeat()
    {
        IntroSequence sequence = CreateSequence();
        int started = -1;
        sequence.OnBeatStarted += index => started = index;

        sequence.Begin();

        Assert.AreEqual(0, started);
        Assert.AreEqual(0, sequence.VisibleCharacters);
    }

    [Test]
    public void Tick_RevealsCharacters()
    {
        IntroSequence sequence = CreateSequence();
        sequence.Begin();

        sequence.Tick(0.5f);

        Assert.AreEqual(15, sequence.VisibleCharacters);
    }

    [Test]
    public void Advance_WhileTyping_CompletesLine()
    {
        IntroSequence sequence = CreateSequence();
        sequence.Begin();

        sequence.Advance();

        Assert.AreEqual(100, sequence.VisibleCharacters);
        Assert.AreEqual(0, sequence.CurrentIndex);
        Assert.IsTrue(sequence.IsLineComplete);
    }

    [Test]
    public void Advance_WhenLineComplete_StartsNextBeat()
    {
        IntroSequence sequence = CreateSequence();
        sequence.Begin();

        sequence.Advance();
        sequence.Advance();

        Assert.AreEqual(1, sequence.CurrentIndex);
        Assert.AreEqual(0, sequence.VisibleCharacters);
    }

    [Test]
    public void Tick_DoesNotAutoAdvance()
    {
        IntroSequence sequence = CreateSequence();
        sequence.Begin();

        sequence.Advance();
        sequence.Tick(100f);

        Assert.AreEqual(0, sequence.CurrentIndex);
    }

    [Test]
    public void Back_GoesToPreviousBeat()
    {
        IntroSequence sequence = CreateSequence();
        int lastStarted = -1;
        sequence.OnBeatStarted += index => lastStarted = index;
        sequence.Begin();

        sequence.Advance();
        sequence.Advance();
        sequence.Back();

        Assert.AreEqual(0, sequence.CurrentIndex);
        Assert.AreEqual(0, sequence.VisibleCharacters, "Quay lại thì chữ chạy lại từ đầu");
        Assert.AreEqual(0, lastStarted, "Quay lại phải báo khung bắt đầu để vẽ lại khung");
    }

    [Test]
    public void Back_OnFirstBeat_DoesNothing()
    {
        IntroSequence sequence = CreateSequence();
        sequence.Begin();

        sequence.Back();

        Assert.AreEqual(0, sequence.CurrentIndex);
        Assert.IsFalse(sequence.CanGoBack, "Khung đầu thì nút Trước bị mờ");
    }

    [Test]
    public void IsLastBeat_OnlyOnFinalBeat()
    {
        IntroSequence sequence = CreateSequence();
        sequence.Begin();

        Assert.IsFalse(sequence.IsLastBeat, "Khung 0 chưa phải khung cuối");

        for (int i = 0; i < 4; i++)
        {
            sequence.Advance();
        }

        Assert.AreEqual(2, sequence.CurrentIndex);
        Assert.IsTrue(sequence.IsLastBeat, "Khung cuối → nút Tiếp thành BẮT ĐẦU");
    }

    [Test]
    public void Advance_OnLastBeat_FinishesOnce()
    {
        IntroSequence sequence = CreateSequence();
        int finished = 0;
        sequence.OnFinished += () => finished++;
        sequence.Begin();

        for (int i = 0; i < 6; i++)
        {
            sequence.Advance();
        }
        sequence.Advance();

        Assert.IsTrue(sequence.IsFinished);
        Assert.AreEqual(1, finished);
    }

    [Test]
    public void Skip_FinishesOnce()
    {
        IntroSequence sequence = CreateSequence();
        int finished = 0;
        sequence.OnFinished += () => finished++;
        sequence.Begin();

        sequence.Skip();
        sequence.Skip();

        Assert.IsTrue(sequence.IsFinished);
        Assert.AreEqual(1, finished);
    }

    [Test]
    public void IntroStory_MatchesFinalScript()
    {
        IntroBeat[] beats = IntroStory.CreateBeats();

        Assert.AreEqual(5, beats.Length);

        Assert.AreEqual(IntroAction.ZoomFromBlack, beats[0].Action);
        Assert.AreEqual(IntroAction.PanWithStars, beats[1].Action);
        Assert.AreEqual(IntroAction.MeteorsPass, beats[2].Action);
        Assert.AreEqual(IntroAction.ZoomPunchSlash, beats[3].Action);
        Assert.AreEqual(IntroAction.BigMeteorExplosion, beats[4].Action);

        Assert.AreEqual("Trái Đất không còn an toàn. Con người buộc phải rời bỏ quê hương.", beats[0].Text);
        Assert.AreEqual("Chuyến tàu sơ tán cuối cùng cất cánh, mang theo những người còn sống sót.", beats[1].Text);
        Assert.AreEqual("Phía trước là vành đai thiên thạch… và chúng đang lao thẳng về phía con tàu.", beats[2].Text);
        Assert.AreEqual("\"Không một hòn đá nào được chạm vào con tàu này!\"", beats[3].Text);
        Assert.AreEqual("\"Cái gì…?! Viên này to quá!\"", beats[4].Text);

        Assert.AreEqual("Vành Đai Thiên Thạch", IntroStory.Title);
        Assert.AreEqual("Trước", IntroStory.PrevText);
        Assert.AreEqual("Tiếp", IntroStory.NextText);
        Assert.AreEqual("BẮT ĐẦU", IntroStory.StartText);
        Assert.AreEqual("Esc: bỏ qua", IntroStory.HintText);
    }
}
