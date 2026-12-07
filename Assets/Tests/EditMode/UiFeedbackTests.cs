using NUnit.Framework;
using UnityEngine;

public class UiFeedbackTests
{
    private const float Tolerance = 0.001f;

    [TestCase(false, false, true, 1f)]
    [TestCase(true, false, true, 1.04f)]
    [TestCase(true, true, true, 0.94f)]
    [TestCase(false, true, true, 0.94f)]
    [TestCase(true, true, false, 1f)]
    public void TargetScale_ByState(bool hovered, bool pressed, bool interactable, float expected)
    {
        Assert.AreEqual(expected, UiButtonFeedback.GetTargetScale(hovered, pressed, interactable), Tolerance);
    }

    [Test]
    public void Tint_Disabled_HalvesRgb_KeepsAlpha()
    {
        AssertColor(new Color(0.4f, 0.2f, 0.1f, 0.5f), UiButtonFeedback.GetTint(new Color(0.8f, 0.4f, 0.2f, 0.5f), false, false, false));
    }

    [Test]
    public void Tint_Hover_Brightens_ClampedToOne()
    {
        AssertColor(new Color(1f, 0.575f, 0.115f, 1f), UiButtonFeedback.GetTint(new Color(0.9f, 0.5f, 0.1f, 1f), true, false, true));
    }

    [Test]
    public void Tint_Normal_Unchanged()
    {
        Color c = new Color(0.3f, 0.6f, 0.9f, 0.8f);
        AssertColor(c, UiButtonFeedback.GetTint(c, false, false, true));
    }

    [Test]
    public void Tint_Pressed_Darkens_KeepsAlpha()
    {
        AssertColor(new Color(0.7f, 0.35f, 0.14f, 0.5f), UiButtonFeedback.GetTint(new Color(1f, 0.5f, 0.2f, 0.5f), false, true, true));
    }

    [Test]
    public void Tint_Pressed_WinsOverHover()
    {
        Color c = new Color(0.8f, 0.8f, 0.8f, 1f);
        AssertColor(UiButtonFeedback.GetTint(c, false, true, true), UiButtonFeedback.GetTint(c, true, true, true));
    }

    [Test]
    public void Tint_Disabled_WinsOverPressed()
    {
        Color c = new Color(0.8f, 0.8f, 0.8f, 1f);
        AssertColor(UiButtonFeedback.GetTint(c, false, false, false), UiButtonFeedback.GetTint(c, false, true, false));
    }

    [Test]
    public void PressedColor_IsDarkerHoverColor()
    {
        AssertColor(new Color(0.7f, 0.595f, 0.28f, 1f), UiButtonFeedback.GetPressedColor(new Color(1f, 0.85f, 0.4f, 1f)));
    }

    [Test]
    public void Breathe_StartsAtOne_PeaksAtHalfPeriod()
    {
        Assert.AreEqual(1f, UiPulse.GetValue(UiPulse.Mode.Breathe, 0f, 1.6f), Tolerance);
        Assert.AreEqual(1.03f, UiPulse.GetValue(UiPulse.Mode.Breathe, 0.8f, 1.6f), Tolerance);
    }

    [Test]
    public void Breathe_StaysWithinRange()
    {
        for (int i = 0; i < 50; i++)
        {
            float v = UiPulse.GetValue(UiPulse.Mode.Breathe, i * 0.1f, 1.6f);
            Assert.That(v, Is.InRange(1f - Tolerance, 1.03f + Tolerance), "t = " + i * 0.1f);
        }
    }

    [Test]
    public void Blink_StartsVisible_DimsAtHalfPeriod()
    {
        Assert.AreEqual(1f, UiPulse.GetValue(UiPulse.Mode.Blink, 0f, 0.5f), Tolerance);
        Assert.AreEqual(0.4f, UiPulse.GetValue(UiPulse.Mode.Blink, 0.25f, 0.5f), Tolerance);
    }

    [Test]
    public void Blink_StaysWithinRange()
    {
        for (int i = 0; i < 50; i++)
        {
            float v = UiPulse.GetValue(UiPulse.Mode.Blink, i * 0.1f, 0.5f);
            Assert.That(v, Is.InRange(0.4f - Tolerance, 1f + Tolerance), "t = " + i * 0.1f);
        }
    }

    private static void AssertColor(Color expected, Color actual)
    {
        Assert.AreEqual(expected.r, actual.r, Tolerance, "r");
        Assert.AreEqual(expected.g, actual.g, Tolerance, "g");
        Assert.AreEqual(expected.b, actual.b, Tolerance, "b");
        Assert.AreEqual(expected.a, actual.a, Tolerance, "a");
    }
}
