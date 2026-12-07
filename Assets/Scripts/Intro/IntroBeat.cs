using UnityEngine;

public enum IntroAction
{
    ZoomFromBlack,
    PanWithStars,
    MeteorsPass,
    ZoomPunchSlash,
    BigMeteorExplosion
}

[System.Serializable]
public class IntroBeat
{
    [SerializeField, TextArea(2, 4)] private string text;
    [SerializeField] private IntroAction action;
    [SerializeField] private Sprite image;

    public string Text => text;
    public IntroAction Action => action;
    public Sprite Image => image;

    public IntroBeat()
    {
    }

    public IntroBeat(string text, IntroAction action)
    {
        this.text = text;
        this.action = action;
    }

    public IntroBeat WithText(string newText)
    {
        return new IntroBeat(newText, action) { image = image };
    }
}
