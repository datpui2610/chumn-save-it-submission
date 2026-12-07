using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CheatCodePanel : MonoBehaviour
{
    [SerializeField] private TMP_InputField input;
    [SerializeField] private TMP_Text slotText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button submitButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private ChapterData[] chapters;
    [SerializeField] private SkinData[] skins;
    [SerializeField] private MainMenuManager menu;

    public TMP_InputField Input => input;
    public string Result => resultText.text;

    private void Awake()
    {
        submitButton.onClick.AddListener(Submit);
        closeButton.onClick.AddListener(() => menu.CloseCodes());
        input.onSubmit.AddListener(_ => Submit());
    }

    private void OnEnable()
    {
        input.text = "";
        resultText.text = "";
        slotText.text = Loc.Format("code.slot", GameSave.Slot + 1);
        input.ActivateInputField();
    }

    public void Submit()
    {
        if (string.IsNullOrWhiteSpace(input.text))
            return;

        CheatReward reward = CheatCodes.Redeem(input.text, chapters.Length, skins.Select(s => s.Settings).ToArray());
        resultText.text = CheatCodes.GetMessage(reward);
        bool accepted = reward != CheatReward.None && reward != CheatReward.AlreadyUsed;
        resultText.color = !accepted ? UiPalette.Danger : UiPalette.Gold;

        if (accepted)
        {
            input.text = "";
            menu.RefreshSaveState();
        }

        input.ActivateInputField();
    }
}
