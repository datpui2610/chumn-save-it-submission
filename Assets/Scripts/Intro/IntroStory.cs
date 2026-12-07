using System.Text;

public static class IntroStory
{
    public const string Title = "Vành Đai Thiên Thạch";
    public const string PrevText = "Trước";
    public const string NextText = "Tiếp";
    public const string StartText = "BẮT ĐẦU";
    public const string HintText = "Esc: bỏ qua";

    public static IntroBeat[] CreateBeats()
    {
        return new[]
        {
            new IntroBeat(
                "Trái Đất không còn an toàn. Con người buộc phải rời bỏ quê hương.",
                IntroAction.ZoomFromBlack),

            new IntroBeat(
                "Chuyến tàu sơ tán cuối cùng cất cánh, mang theo những người còn sống sót.",
                IntroAction.PanWithStars),

            new IntroBeat(
                "Phía trước là vành đai thiên thạch… và chúng đang lao thẳng về phía con tàu.",
                IntroAction.MeteorsPass),

            new IntroBeat(
                "\"Không một hòn đá nào được chạm vào con tàu này!\"",
                IntroAction.ZoomPunchSlash),

            new IntroBeat(
                "\"Cái gì…?! Viên này to quá!\"",
                IntroAction.BigMeteorExplosion)
        };
    }

    public static string LocalTitle => Loc.GetOr("intro.title", Title);
    public static string LocalPrev => Loc.GetOr("intro.prev", PrevText);
    public static string LocalNext => Loc.GetOr("intro.next", NextText);
    public static string LocalStart => Loc.GetOr("intro.start", StartText);
    public static string LocalHint => Loc.GetOr("intro.hint", HintText);

    public static IntroBeat[] Localize(IntroBeat[] beats)
    {
        if (beats == null)
            return null;

        var result = new IntroBeat[beats.Length];
        for (int i = 0; i < beats.Length; i++)
            result[i] = beats[i] == null ? null : beats[i].WithText(Loc.GetOr("intro.beat" + (i + 1), beats[i].Text));

        return result;
    }

    public static string AllText
    {
        get
        {
            var all = new StringBuilder(Title);
            foreach (string key in Loc.Table.Keys)
            {
                if (key.StartsWith("intro."))
                    all.Append(Loc.Resolve(Loc.Table, key, GameLanguage.English)).Append(Loc.Resolve(Loc.Table, key, GameLanguage.Vietnamese));
            }

            foreach (IntroBeat beat in CreateBeats())
            {
                all.Append(beat.Text);
            }

            all.Append(PrevText);
            all.Append(NextText);
            all.Append(StartText);
            all.Append(HintText);
            return all.ToString();
        }
    }
}
