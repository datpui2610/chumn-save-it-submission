using UnityEngine;

public static class GunArt
{
    public const int Width = 10;
    public const int Height = 6;

    public static readonly Vector2Int GripCell = new Vector2Int(2, 3);
    public static readonly Vector2Int MuzzleCell = new Vector2Int(9, 1);

    private static readonly string[] Rows =
    {
        ".KKKKKKKK.",
        "KWWWWWBBBK",
        "KWGGWKKKK.",
        ".KWK......",
        ".KWK......",
        "..K.......",
    };

    private static readonly Color32 Outline = new Color32(20, 18, 26, 255);
    private static readonly Color32 Body = new Color32(232, 230, 240, 255);
    private static readonly Color32 Shade = new Color32(118, 116, 140, 255);
    private static readonly Color32 Energy = new Color32(40, 170, 255, 255);
    private static readonly Color32 Ammo = new Color32(240, 180, 64, 255);

    public static Vector2 PivotNormalized =>
        new Vector2((GripCell.x + 0.5f) / Width, (Height - GripCell.y - 0.5f) / Height);

    public static Vector2 MuzzleOffsetCells =>
        new Vector2(MuzzleCell.x + 1f - (GripCell.x + 0.5f), GripCell.y - MuzzleCell.y);

    public static Color32[] Paint()
    {
        var pixels = new Color32[Width * Height];
        for (int row = 0; row < Height; row++)
        {
            for (int x = 0; x < Width; x++)
                pixels[(Height - 1 - row) * Width + x] = ColorOf(Rows[row][x]);
        }

        return pixels;
    }

    public const int RifleWidth = 16;
    public const int RifleHeight = 6;
    public static readonly Vector2Int RifleGripCell = new Vector2Int(5, 3);
    public static readonly Vector2Int RifleMuzzleCell = new Vector2Int(15, 1);

    private static readonly string[] RifleRows =
    {
        "....KKKKKKKKK...",
        "KKKKWWWWWWWBBBBK",
        "KGGKWGGWKKKKKKK.",
        "KGK.KWK..KWK....",
        ".K..KWK..KWK....",
        ".....K....K.....",
    };

    public static Vector2 RiflePivotNormalized =>
        new Vector2((RifleGripCell.x + 0.5f) / RifleWidth, (RifleHeight - RifleGripCell.y - 0.5f) / RifleHeight);

    public static Vector2 RifleMuzzleOffsetCells =>
        new Vector2(RifleMuzzleCell.x + 1f - (RifleGripCell.x + 0.5f), RifleGripCell.y - RifleMuzzleCell.y);

    public static Color32[] PaintRifle()
    {
        var pixels = new Color32[RifleWidth * RifleHeight];
        for (int row = 0; row < RifleHeight; row++)
        {
            for (int x = 0; x < RifleWidth; x++)
                pixels[(RifleHeight - 1 - row) * RifleWidth + x] = ColorOf(RifleRows[row][x]);
        }

        return pixels;
    }

    public const int MachineGunWidth = 20;
    public const int MachineGunHeight = 8;
    public static readonly Vector2Int MachineGunGripCell = new Vector2Int(5, 5);
    public static readonly Vector2Int MachineGunMuzzleCell = new Vector2Int(19, 2);

    private static readonly string[] MachineGunRows =
    {
        ".....KKKKKKKKK......",
        "KKKK.KWWWWWWWKKKKKKK",
        "KGGKKWWWWWWWWBBBBBBK",
        "KGGGGWGGGGWWGKKKKKK.",
        "KKKKKWKKKGGGKK.KWK..",
        "....KWKKYYYYK..KWK..",
        "....KWK.KYYYK.KK.KK.",
        ".....K..KKKKK.......",
    };

    public static Vector2 MachineGunPivotNormalized =>
        new Vector2((MachineGunGripCell.x + 0.5f) / MachineGunWidth, (MachineGunHeight - MachineGunGripCell.y - 0.5f) / MachineGunHeight);

    public static Vector2 MachineGunMuzzleOffsetCells =>
        new Vector2(MachineGunMuzzleCell.x + 1f - (MachineGunGripCell.x + 0.5f), MachineGunGripCell.y - MachineGunMuzzleCell.y);

    public static Color32[] PaintMachineGun()
    {
        var pixels = new Color32[MachineGunWidth * MachineGunHeight];
        for (int row = 0; row < MachineGunHeight; row++)
        {
            for (int x = 0; x < MachineGunWidth; x++)
                pixels[(MachineGunHeight - 1 - row) * MachineGunWidth + x] = ColorOf(MachineGunRows[row][x]);
        }

        return pixels;
    }

    private static Color32 ColorOf(char c)
    {
        switch (c)
        {
            case 'K': return Outline;
            case 'W': return Body;
            case 'G': return Shade;
            case 'B': return Energy;
            case 'Y': return Ammo;
            default: return new Color32(0, 0, 0, 0);
        }
    }
}
