using UnityEngine;

public static class StarArt
{
    public const int Size = 9;

    private static readonly string[] Rows =
    {
        "....K....",
        "...KYK...",
        "KKKYLYKKK",
        "KYYYLYYYK",
        ".KYYYYYK.",
        "..KYYYK..",
        ".KYYKYYK.",
        ".KYK.KYK.",
        ".KK...KK.",
    };

    private static readonly Color32 Outline = new Color32(110, 60, 10, 255);
    private static readonly Color32 Gold = new Color32(255, 196, 40, 255);
    private static readonly Color32 Light = new Color32(255, 240, 150, 255);

    public static Color32[] Paint()
    {
        var pixels = new Color32[Size * Size];
        for (int row = 0; row < Size; row++)
        {
            string line = Rows[row];
            int y = Size - 1 - row;
            for (int x = 0; x < Size; x++)
            {
                switch (line[x])
                {
                    case 'K': pixels[y * Size + x] = Outline; break;
                    case 'Y': pixels[y * Size + x] = Gold; break;
                    case 'L': pixels[y * Size + x] = Light; break;
                    default: pixels[y * Size + x] = new Color32(0, 0, 0, 0); break;
                }
            }
        }
        return pixels;
    }
}
