public static class ChapterRun
{
    public static int Selected { get; private set; } = -1;

    public static bool IsSelected => Selected >= 0;

    public static bool IsEndless { get; private set; }

    public static void Select(int index)
    {
        Selected = index;
        IsEndless = false;
    }

    public static void SelectEndless(int finalChapterIndex)
    {
        Selected = finalChapterIndex;
        IsEndless = finalChapterIndex >= 0;
    }

    public static void Clear()
    {
        Selected = -1;
        IsEndless = false;
    }
}
