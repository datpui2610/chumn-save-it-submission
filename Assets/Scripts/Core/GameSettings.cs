using UnityEngine;

public static class GameSettings
{
    public const string CameraShakeKey = "CameraShake";

    public static bool CameraShakeEnabled
    {
        get => PlayerPrefs.GetInt(CameraShakeKey, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(CameraShakeKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
