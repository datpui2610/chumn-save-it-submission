using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ChapterCardState
{
    Locked,
    Open,
    Completed,
}

public class ChapterSelectPanel : MonoBehaviour
{
    [Serializable]
    public class ChapterCardView
    {
        public Button button;
        public TMP_Text titleText;
        public TMP_Text statusText;
        public GameObject lockIcon;
        public GameObject checkIcon;
        public TMP_Text numberText;
    }

    [SerializeField] private ChapterData[] chapters;
    [SerializeField] private ChapterCardView[] cards;
    [SerializeField] private TMP_Text starText;
    [SerializeField] private StarAmountLabel starLabel;
    [SerializeField] private MainMenuManager menu;
    [SerializeField] private Button endlessButton;
    [SerializeField] private TMP_Text endlessLabel;

    public static bool IsEndlessUnlocked(int finalChapterIndex)
    {
        return finalChapterIndex >= 0 && ChapterProgress.IsCompleted(finalChapterIndex);
    }

    public static string GetEndlessLabel(int wave)
    {
        return Loc.Format("chapters.endless", wave);
    }

    public static ChapterCardState GetCardState(int index)
    {
        if (!ChapterProgress.IsUnlocked(index))
            return ChapterCardState.Locked;

        return ChapterProgress.IsCompleted(index) ? ChapterCardState.Completed : ChapterCardState.Open;
    }

    public static string GetStatusText(ChapterCardState state, int index)
    {
        switch (state)
        {
            case ChapterCardState.Locked: return Loc.Format("chapters.status.unlock", index);
            case ChapterCardState.Completed: return Loc.Get("chapters.status.done");
            default: return Loc.Get("chapters.status.play");
        }
    }

    public void Configure(ChapterData[] chapterList, ChapterCardView[] cardViews, TMP_Text stars, MainMenuManager mainMenu)
    {
        chapters = chapterList;
        cards = cardViews;
        starText = stars;
        menu = mainMenu;
        WireButtons();
    }

    private void Awake()
    {
        WireButtons();
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void WireButtons()
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null || cards[i].button == null)
                continue;

            int index = i;
            cards[i].button.onClick.RemoveAllListeners();
            cards[i].button.onClick.AddListener(() => OnCardClicked(index));
        }

        if (endlessButton != null)
        {
            endlessButton.onClick.RemoveListener(OnEndlessClicked);
            endlessButton.onClick.AddListener(OnEndlessClicked);
        }
    }

    private int FinalChapterIndex => chapters != null ? chapters.Length - 1 : -1;

    public void OnEndlessClicked()
    {
        int final = FinalChapterIndex;
        if (!IsEndlessUnlocked(final))
            return;

        if (menu != null)
            menu.StartEndless(final);
    }

    private void RefreshEndless()
    {
        if (endlessButton == null)
            return;

        int final = FinalChapterIndex;
        bool unlocked = final >= 0 && chapters[final] != null && IsEndlessUnlocked(final);
        endlessButton.gameObject.SetActive(unlocked);
        if (unlocked && endlessLabel != null)
            endlessLabel.text = GetEndlessLabel(EndlessSave.GetResumeWave(chapters[final].Settings.lastWave));
    }

    public void Refresh()
    {
        if (cards != null)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                ChapterCardView card = cards[i];
                if (card == null)
                    continue;

                bool exists = chapters != null && i < chapters.Length && chapters[i] != null;
                if (card.button != null) card.button.gameObject.SetActive(exists);
                if (!exists)
                    continue;

                ChapterCardState state = GetCardState(i);
                ChapterSettings settings = chapters[i].Settings;

                if (card.numberText != null) card.numberText.text = Loc.Format("chapter.number", settings.chapterNumber);
                if (card.titleText != null) card.titleText.text = Loc.GetOr("chapter." + settings.chapterNumber + ".title", settings.title);
                if (card.statusText != null) card.statusText.text = GetStatusText(state, i);
                if (card.lockIcon != null) card.lockIcon.SetActive(state == ChapterCardState.Locked);
                if (card.checkIcon != null) card.checkIcon.SetActive(state == ChapterCardState.Completed);
                if (card.button != null) card.button.interactable = state != ChapterCardState.Locked;
            }
        }

        RefreshEndless();

        if (starLabel != null)
            starLabel.SetAmount(StarWallet.Balance.ToString(), UiPalette.Gold);
        else if (starText != null)
            starText.text = StarWallet.FormatBalance(StarWallet.Balance);
    }

    public void OnCardClicked(int index)
    {
        if (GetCardState(index) == ChapterCardState.Locked)
            return;

        if (menu != null)
            menu.StartChapter(index);
    }
}
