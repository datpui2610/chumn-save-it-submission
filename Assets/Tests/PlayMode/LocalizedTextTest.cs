using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

public class LocalizedTextTest
{
    private GameObject go;

    [TearDown]
    public void TearDown()
    {
        if (go != null) Object.Destroy(go);
        PlayerPrefs.DeleteKey(GameSave.Key(Loc.LanguageKeyName));
    }

    [UnityTest]
    public IEnumerator Text_FollowsLanguage_AndStopsListeningWhenDisabled()
    {
        go = new GameObject("LocText", typeof(RectTransform));
        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        LocalizedText localized = go.AddComponent<LocalizedText>();
        yield return null;

        Loc.SetLanguage(GameLanguage.Vietnamese);
        localized.SetKey("settings.lang.en");
        Assert.AreEqual("ENGLISH", text.text);

        string key = "settings.language";
        localized.SetKey(key);
        Assert.AreEqual(Loc.Resolve(Loc.Table, key, GameLanguage.Vietnamese), text.text);
        Assert.AreNotEqual(Loc.Resolve(Loc.Table, key, GameLanguage.Vietnamese), Loc.Resolve(Loc.Table, key, GameLanguage.English), "Mã mẫu phải có 2 bản khác nhau");

        Loc.SetLanguage(GameLanguage.English);
        Assert.AreEqual(Loc.Resolve(Loc.Table, key, GameLanguage.English), text.text, "Đổi ngôn ngữ → chữ đổi ngay");

        go.SetActive(false);
        text.text = "cũ";
        Loc.SetLanguage(GameLanguage.Vietnamese);
        Assert.AreEqual("cũ", text.text);

        go.SetActive(true);
        Assert.AreEqual(Loc.Resolve(Loc.Table, key, GameLanguage.Vietnamese), text.text, "Bật lại → chữ đúng ngôn ngữ hiện tại");
    }
}
