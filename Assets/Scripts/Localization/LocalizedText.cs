using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text text;

    public string Key => key;

    public void SetKey(string newKey)
    {
        key = newKey;
        Apply();
    }

    private void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Loc.Changed -= Apply;
    }

    private void Apply()
    {
        if (string.IsNullOrEmpty(key))
            return;

        if (text == null)
            text = GetComponent<TMP_Text>();

        text.text = Loc.Get(key);
    }
}
