using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class BestWaveText : MonoBehaviour
{
    [SerializeField] private GameObject pill;

    public static string Format(int best)
    {
        return best > 0 ? Loc.Format("menu.bestwave", best) : "";
    }

    private void OnEnable() { Loc.Changed += Refresh; GameSave.SlotChanged += Refresh; }
    private void OnDisable() { Loc.Changed -= Refresh; GameSave.SlotChanged -= Refresh; }

    private void Start()
    {
        Refresh();
    }

    private void Refresh()
    {
        int best = HighScore.BestWave;
        GetComponent<TMP_Text>().text = Format(best);

        if (pill != null)
            pill.SetActive(best > 0);
    }
}
