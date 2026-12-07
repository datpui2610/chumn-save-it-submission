using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class SaveSlotLabel : MonoBehaviour
{
    private void OnEnable()
    {
        Loc.Changed += Refresh;
        GameSave.SlotChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        Loc.Changed -= Refresh;
        GameSave.SlotChanged -= Refresh;
    }

    public void Refresh()
    {
        GetComponent<TMP_Text>().text = GameSave.HasData(GameSave.Slot) ? Loc.Format("slots.number", GameSave.Slot + 1) : "";
    }
}
