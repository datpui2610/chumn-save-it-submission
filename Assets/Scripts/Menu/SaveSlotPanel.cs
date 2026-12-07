using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum SaveSlotMode
{
    NewGame,
    LoadGame,
}

public class SaveSlotPanel : MonoBehaviour
{
    public const float DisabledAlpha = 0.45f;

    [Serializable]
    public class SlotView
    {
        public Button button;
        public CanvasGroup group;
        public TMP_Text numberText;
        public TMP_Text infoText;
        public TMP_Text currentText;
        public StarAmountLabel starLabel;
        public Button deleteButton;
    }

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private SlotView[] slots;
    [SerializeField] private GameObject confirmRoot;
    [SerializeField] private TMP_Text confirmText;
    [SerializeField] private TMP_Text confirmLabel;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private int chapterCount = 3;
    [SerializeField] private MainMenuManager menu;

    private SaveSlotMode mode;
    private int pendingSlot = -1;
    private bool pendingDelete;

    public bool IsConfirmOpen => confirmRoot.activeSelf;

    public static bool CanPick(SaveSlotMode mode, bool hasData)
    {
        return mode == SaveSlotMode.NewGame || hasData;
    }

    public static bool NeedsConfirm(SaveSlotMode mode, bool hasData)
    {
        return mode == SaveSlotMode.NewGame && hasData;
    }

    public void Open(SaveSlotMode openMode)
    {
        mode = openMode;
        CloseConfirm();
        UiPanelTransition.Show(gameObject);
        Refresh();
    }

    public bool CloseConfirm()
    {
        bool wasOpen = confirmRoot.activeSelf;
        confirmRoot.SetActive(false);
        pendingSlot = -1;
        return wasOpen;
    }

    private void Awake()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            slots[i].button.onClick.AddListener(() => Pick(slot));
            slots[i].deleteButton.onClick.AddListener(() => AskDelete(slot));
        }

        confirmButton.onClick.AddListener(Confirm);
        cancelButton.onClick.AddListener(() => CloseConfirm());
        closeButton.onClick.AddListener(() => menu.CloseSaveSlots());
    }

    public void Refresh()
    {
        titleText.text = Loc.Get(mode == SaveSlotMode.NewGame ? "slots.title.new" : "slots.title.load");

        for (int i = 0; i < slots.Length; i++)
        {
            SlotView view = slots[i];
            SaveSlotSummary summary = SaveSlotSummary.Load(i, chapterCount);
            bool canPick = CanPick(mode, summary.hasData);

            view.numberText.text = Loc.Format("slots.number", i + 1);
            view.infoText.text = summary.hasData
                ? Loc.Format("slots.info", summary.chapter, summary.bestWave)
                : Loc.Get("slots.empty");
            view.currentText.text = summary.hasData && i == GameSave.Slot ? Loc.Get("slots.current") : "";
            view.deleteButton.gameObject.SetActive(summary.hasData);
            view.starLabel.gameObject.SetActive(summary.hasData);
            view.starLabel.SetAmount(summary.stars.ToString(), UiPalette.Gold);
            view.button.interactable = canPick;
            view.group.alpha = canPick ? 1f : DisabledAlpha;
        }
    }

    private void Pick(int slot)
    {
        bool hasData = GameSave.HasData(slot);
        if (!CanPick(mode, hasData))
            return;

        if (NeedsConfirm(mode, hasData))
        {
            Ask(slot, false);
            return;
        }

        if (mode == SaveSlotMode.NewGame)
            menu.StartNewGame(slot);
        else
            menu.LoadSlot(slot);
    }

    private void AskDelete(int slot)
    {
        if (GameSave.HasData(slot))
            Ask(slot, true);
    }

    private void Ask(int slot, bool delete)
    {
        pendingSlot = slot;
        pendingDelete = delete;
        confirmText.text = Loc.Format(delete ? "slots.confirm.delete" : "slots.confirm", slot + 1);
        confirmLabel.text = Loc.Get(delete ? "slots.delete" : "slots.erase");
        confirmRoot.SetActive(true);
    }

    private void Confirm()
    {
        if (pendingSlot < 0)
            return;

        int slot = pendingSlot;
        CloseConfirm();

        if (!pendingDelete)
        {
            menu.StartNewGame(slot);
            return;
        }

        GameSave.DeleteSlot(slot);
        Refresh();
        menu.RefreshSaveState();
    }
}
