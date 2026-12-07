using UnityEngine;

public class IntroSequence
{
    private readonly IntroBeat[] beats;
    private readonly float charactersPerSecond;

    private float typingTime;
    private bool lineForcedComplete;

    public System.Action<int> OnBeatStarted;
    public System.Action OnFinished;

    public int CurrentIndex { get; private set; } = -1;
    public bool IsFinished { get; private set; }

    public IntroBeat CurrentBeat =>
        CurrentIndex >= 0 && CurrentIndex < beats.Length
            ? beats[CurrentIndex]
            : null;

    private int LineLength =>
        CurrentBeat != null && CurrentBeat.Text != null
            ? CurrentBeat.Text.Length
            : 0;

    public int VisibleCharacters =>
        lineForcedComplete
            ? LineLength
            : GetVisibleCharacters(typingTime, charactersPerSecond, LineLength);

    public bool IsLineComplete =>
        CurrentBeat != null &&
        VisibleCharacters >= LineLength;

    public bool IsLastBeat =>
        !IsFinished &&
        CurrentIndex == beats.Length - 1;

    public bool CanGoBack =>
        !IsFinished &&
        CurrentIndex > 0;

    public IntroSequence(IntroBeat[] beats, float charactersPerSecond)
    {
        this.beats = beats ?? new IntroBeat[0];
        this.charactersPerSecond = Mathf.Max(charactersPerSecond, 1f);
    }

    public static int GetVisibleCharacters(float elapsed, float charactersPerSecond, int totalLength)
    {
        return Mathf.Clamp(
            Mathf.FloorToInt(elapsed * charactersPerSecond),
            0,
            totalLength
        );
    }

    public void Begin()
    {
        if (beats.Length == 0)
        {
            Finish();
            return;
        }

        StartBeat(0);
    }

    public void Tick(float deltaTime)
    {
        if (IsFinished || CurrentBeat == null)
            return;

        if (!IsLineComplete)
        {
            typingTime += deltaTime;
        }
    }

    public void Back()
    {
        if (!CanGoBack)
            return;

        StartBeat(CurrentIndex - 1);
    }

    public void Advance()
    {
        if (IsFinished || CurrentBeat == null)
            return;

        if (!IsLineComplete)
        {
            lineForcedComplete = true;
            return;
        }

        NextBeat();
    }

    public void Skip()
    {
        Finish();
    }

    private void NextBeat()
    {
        if (CurrentIndex + 1 >= beats.Length)
        {
            Finish();
            return;
        }

        StartBeat(CurrentIndex + 1);
    }

    private void StartBeat(int index)
    {
        CurrentIndex = index;
        typingTime = 0f;
        lineForcedComplete = false;

        OnBeatStarted?.Invoke(index);
    }

    private void Finish()
    {
        if (IsFinished)
            return;

        IsFinished = true;
        OnFinished?.Invoke();
    }
}
