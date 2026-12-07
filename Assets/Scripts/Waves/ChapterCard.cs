using System.Collections;
using TMPro;
using UnityEngine;

public class ChapterCard : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text storyText;

    public const float FadeIn = 0.4f;
    public const float Hold = 2.2f;
    public const float FadeOut = 0.4f;
    public const float Duration = FadeIn + Hold + FadeOut;

    public bool IsPlaying { get; private set; }

    public static float GetCardAlpha(float t)
    {
        if (t <= 0f || t >= Duration)
            return 0f;

        if (t < FadeIn)
            return t / FadeIn;

        if (t <= FadeIn + Hold)
            return 1f;

        return (Duration - t) / FadeOut;
    }

    public static string FormatNumber(int chapterNumber)
    {
        return Loc.Format("chapter.number", chapterNumber);
    }

    public void Configure(CanvasGroup canvasGroup, TMP_Text number, TMP_Text title, TMP_Text story)
    {
        group = canvasGroup;
        numberText = number;
        titleText = title;
        storyText = story;
        Hide();
    }

    private void Awake()
    {
        if (group == null)
            group = GetComponent<CanvasGroup>();

        Hide();
    }

    private void Hide()
    {
        if (group == null)
            return;

        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    private ChapterSettings shownChapter;
    private void OnEnable() { Loc.Changed += ApplyTexts; }
    private void OnDisable() { Loc.Changed -= ApplyTexts; }

    private void ApplyTexts()
    {
        if (shownChapter == null)
            return;

        ChapterSettings chapter = shownChapter;
        if (numberText != null) numberText.text = FormatNumber(chapter.chapterNumber);
        if (titleText != null) titleText.text = Loc.GetOr("chapter." + chapter.chapterNumber + ".title", chapter.title);
        if (storyText != null) storyText.text = string.IsNullOrEmpty(chapter.storyLine) ? "" : Loc.GetOr("chapter." + chapter.chapterNumber + ".story", chapter.storyLine);
    }

    public IEnumerator Play(ChapterSettings chapter)
    {
        shownChapter = chapter;
        ApplyTexts();

        IsPlaying = true;
        Hide();

        for (float t = 0f; t < Duration; t += Time.deltaTime)
        {
            if (group != null)
                group.alpha = GetCardAlpha(t);

            yield return null;
        }

        Hide();
        IsPlaying = false;
    }
}
