using System.Globalization;
using System.Text;
using UnityEngine;

public enum CheatReward
{
    None,
    Stars,
    Chapters,
    Skins,
    Coins,
    AlreadyUsed,
}

public static class CheatCodes
{
    public const string UsedKeyName = "CodesUsed";
    public const int StarAmount = 1000;
    public const int CoinAmount = 5000;

    private const string ToneLetters = "sfrxjw";

    private static readonly (string code, CheatReward reward)[] Codes =
    {
        ("hackgame", CheatReward.Stars),
        ("mochuong", CheatReward.Chapters),
        ("moskin", CheatReward.Skins),
        ("hackxu", CheatReward.Coins),
    };

    public static string Normalize(string input)
    {
        var result = new StringBuilder();
        foreach (char c in (input ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;

            char letter = c == 'đ' ? 'd' : c;
            if (char.IsLetterOrDigit(letter) && ToneLetters.IndexOf(letter) < 0)
                result.Append(letter);
        }

        return result.ToString();
    }

    public static CheatReward Find(string input)
    {
        string typed = Normalize(input);
        foreach ((string code, CheatReward reward) in Codes)
        {
            if (typed == Normalize(code))
                return reward;
        }

        return CheatReward.None;
    }

    public static CheatReward Redeem(string input, int chapterCount, SkinSettings[] skins)
    {
        CheatReward reward = Find(input);
        if (reward == CheatReward.None)
            return reward;

        string key = GameSave.SlotKey(UsedKeyName);
        int used = PlayerPrefs.GetInt(key, 0);
        int bit = 1 << (int)reward;
        if ((used & bit) != 0)
            return CheatReward.AlreadyUsed;

        PlayerPrefs.SetInt(key, used | bit);
        PlayerPrefs.Save();

        switch (reward)
        {
            case CheatReward.Stars: StarWallet.Add(StarAmount); break;
            case CheatReward.Chapters: ChapterProgress.UnlockAll(chapterCount); break;
            case CheatReward.Skins: SkinManager.UnlockAll(skins); break;
            case CheatReward.Coins: RunCarryOver.AddBonusCoins(CoinAmount); break;
        }

        return reward;
    }

    public static string GetMessage(CheatReward reward)
    {
        switch (reward)
        {
            case CheatReward.Stars: return Loc.Format("code.ok.stars", StarAmount);
            case CheatReward.Chapters: return Loc.Get("code.ok.chapters");
            case CheatReward.Skins: return Loc.Get("code.ok.skins");
            case CheatReward.Coins: return Loc.Format("code.ok.coins", CoinAmount);
            case CheatReward.AlreadyUsed: return Loc.Get("code.used");
            default: return Loc.Get("code.wrong");
        }
    }
}
