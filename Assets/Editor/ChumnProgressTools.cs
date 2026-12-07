using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ChumnProgressTools
{
    [MenuItem("Tools/Chumn Chapter/Unlock All Chapters")]
    private static void UnlockAll()
    {
        int count = new[] { ChumnChapterSetup.Chapter1Path, ChumnChapterSetup.Chapter2Path, ChumnChapterSetup.Chapter3Path }
            .Count(path => AssetDatabase.LoadAssetAtPath<ChapterData>(path) != null);

        string saved = GameSave.Prefix;
        GameSave.Prefix = "";
        ChapterProgress.UnlockAll(count);
        GameSave.Prefix = saved;

        Debug.Log("[Chumn Chapter] Đã mở hết " + count + " chương (chương cuối chưa đánh dấu hoàn thành).");
    }

    [MenuItem("Tools/Chumn Chapter/Reset Progress")]
    private static void ResetProgress()
    {
        string saved = GameSave.Prefix;
        GameSave.Prefix = "";
        GameSave.ClearAll();
        GameSave.Prefix = saved;

        Debug.Log("[Chumn Chapter] Đã xóa tiến độ chương, STAR, skin (giữ BestWave, IntroSeen, âm lượng).");
    }

    [MenuItem("Tools/Chumn Skin/Unlock All Skins")]
    private static void UnlockAllSkins()
    {
        SkinSettings[] all = AssetDatabase.FindAssets("t:SkinData", new[] { "Assets/Data/Skins" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<SkinData>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(skin => skin != null)
            .Select(skin => skin.Settings)
            .ToArray();

        string saved = GameSave.Prefix;
        GameSave.Prefix = "";
        int unlocked = SkinManager.UnlockAll(all);
        GameSave.Prefix = saved;

        Debug.Log("[Chumn Skin] Đã mở " + unlocked + " skin (không trừ STAR). Vào MainMenu > SHOP để trang bị. Muốn khóa lại: Tools > Chumn Chapter > Reset Progress.");
    }

    [MenuItem("Tools/Chumn Skin/Add 1000 STAR")]
    private static void AddStars()
    {
        string saved = GameSave.Prefix;
        GameSave.Prefix = "";
        StarWallet.Add(1000);
        int balance = StarWallet.Balance;
        GameSave.Prefix = saved;

        Debug.Log("[Chumn Skin] +1000 STAR → " + StarWallet.FormatBalance(balance) + ".");
    }
}
