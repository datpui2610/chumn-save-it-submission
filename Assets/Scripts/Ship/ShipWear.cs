using System.Collections.Generic;
using UnityEngine;

public class ShipWear : MonoBehaviour
{
    public const float StartRatio = 0.3f;
    public const int Levels = 8;
    public const int CellPixels = 4;
    public const string OverlayName = "ShipWearOverlay";

    public const int MarksPerLevel = 2;

    private static readonly Color32 SootColor = new Color32(0x0A, 0x0C, 0x12, 0xFF);
    private static readonly byte[] SootAlphas = { 0x58, 0x90, 0xC8, 0xF0 };
    private const float NoMark = 2f;
    private const int MaxSmokeSources = 3;

    private PlanetHealth health;
    private SpriteRenderer ship;
    private SpriteRenderer overlay;
    private Texture2D overlayTexture;
    private Sprite builtFor;
    private bool[] hull;
    private float[] appearAt;
    private byte[] shade;
    private int cellsX, cellsY;
    private Vector2 pivotCells;
    private float cellsPerUnit;
    private int shownLevel = -1;
    private readonly List<Vector2> markCells = new List<Vector2>();
    private readonly List<Vector2Int> markHeads = new List<Vector2Int>();
    private readonly List<Vector2> smokeSources = new List<Vector2>();
    private ParticleSystem smoke;
    private ParticleSystem sparks;
    private float smokeDebt;
    private static Material particleMaterial;

    public int ShownLevel => Mathf.Max(shownLevel, 0);
    public int MarkCellCount => markCells.Count;
    public int HullCellCount { get; private set; }
    public SpriteRenderer Overlay => overlay;

    public static float GetWear(int hp, int maxHp)
    {
        float ratio = maxHp <= 0 ? 0f : (float)hp / maxHp;
        if (ratio >= StartRatio)
            return 0f;
        return Mathf.Clamp01((StartRatio - ratio) / StartRatio);
    }

    public static bool IsMarkShown(float markAppearAt, float wear)
    {
        return wear > 0f && markAppearAt <= wear + 0.0001f;
    }

    public static float GetMarkAppearAt(int markIndex)
    {
        return (markIndex / MarksPerLevel + 1) / (float)Levels;
    }

    public static float GetStreakHalfWidth(float along, float headHalfWidth)
    {
        if (along < 0f || along > 1f)
            return 0f;
        return along < 0.15f
            ? headHalfWidth * Mathf.Lerp(0.5f, 1f, along / 0.15f)
            : headHalfWidth * (1f - (along - 0.15f) / 0.85f);
    }

    public static float GetSmokeRate(float wear)
    {
        return wear <= 0f ? 0f : 3f + 6f * wear;
    }

    public static int GetLevel(float wear)
    {
        return Mathf.Clamp(Mathf.CeilToInt(wear * Levels - 0.0001f), 0, Levels);
    }

    public void Init(PlanetHealth planetHealth, SpriteRenderer shipRenderer)
    {
        health = planetHealth;
        ship = shipRenderer;
    }

    private void Update()
    {
        if (health == null || ship == null)
            return;

        float wear = GetWear(health.CurrentHealth, health.MaxHealth);
        int level = GetLevel(wear);

        if (level != shownLevel || (level > 0 && ship.sprite != builtFor))
            Redraw(level);

        if (overlay != null)
            overlay.flipX = ship.flipX;

        EmitEffects(level / (float)Levels);
    }

    private void Redraw(int level)
    {
        shownLevel = level;
        markCells.Clear();
        smokeSources.Clear();

        if (level == 0)
        {
            if (overlay != null) overlay.enabled = false;
            return;
        }

        if (ship.sprite != builtFor && !BuildMask(ship.sprite))
            return;

        float wear = level / (float)Levels;
        var pixels = new Color32[cellsX * cellsY];
        for (int y = 0; y < cellsY; y++)
        {
            for (int x = 0; x < cellsX; x++)
            {
                int i = y * cellsX + x;
                if (!hull[i] || !IsMarkShown(appearAt[i], wear))
                    continue;

                Color32 color = SootColor;
                color.a = SootAlphas[shade[i]];
                pixels[i] = color;
                markCells.Add(ToLocal(x, y));
            }
        }

        int sourceCount = Mathf.Clamp(1 + level * MaxSmokeSources / (Levels + 1), 1, MaxSmokeSources);
        for (int i = 0; i < markHeads.Count && i < sourceCount; i++)
            smokeSources.Add(ToLocal(markHeads[i].x, markHeads[i].y));

        overlayTexture.SetPixels32(pixels);
        overlayTexture.Apply(false);
        overlay.enabled = true;
    }

    private bool BuildMask(Sprite sprite)
    {
        if (sprite == null)
            return false;

        Rect rect = sprite.textureRect;
        int width = Mathf.RoundToInt(rect.width);
        int height = Mathf.RoundToInt(rect.height);
        cellsX = Mathf.Max(1, width / CellPixels);
        cellsY = Mathf.Max(1, height / CellPixels);

        Texture2D source = sprite.texture;
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        var read = new Texture2D(width, height, TextureFormat.RGBA32, false);
        read.ReadPixels(new Rect(rect.x, rect.y, width, height), 0, 0);
        read.Apply(false);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        Color32[] src = read.GetPixels32();
        Destroy(read);

        hull = new bool[cellsX * cellsY];
        appearAt = new float[cellsX * cellsY];
        shade = new byte[cellsX * cellsY];
        HullCellCount = 0;
        for (int y = 0; y < cellsY; y++)
        {
            for (int x = 0; x < cellsX; x++)
            {
                int px = x * CellPixels + CellPixels / 2;
                int py = y * CellPixels + CellPixels / 2;
                int i = y * cellsX + x;
                hull[i] = src[py * width + px].a > 128;
                if (hull[i]) HullCellCount++;
                appearAt[i] = NoMark;
            }
        }

        PaintMarks();

        if (overlayTexture != null) Destroy(overlayTexture);
        overlayTexture = new Texture2D(cellsX, cellsY, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            name = "ShipWear"
        };

        pivotCells = sprite.pivot / CellPixels;
        cellsPerUnit = sprite.pixelsPerUnit / CellPixels;
        Sprite overlaySprite = Sprite.Create(overlayTexture, new Rect(0, 0, cellsX, cellsY),
            new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height), cellsPerUnit, 0, SpriteMeshType.FullRect);

        EnsureObjects();
        overlay.sprite = overlaySprite;
        builtFor = sprite;
        return true;
    }

    private void PaintMarks()
    {
        markHeads.Clear();
        for (int k = 0; k < Levels * MarksPerLevel; k++)
        {
            int x = Mathf.RoundToInt(Mathf.Lerp(0.1f, 0.86f, Mathf.Repeat(0.37f + k * 0.618f, 1f)) * cellsX);
            int y = PickHullRow(x, Hash(k * 31 + 5, 17));
            if (y < 0)
                continue;

            markHeads.Add(new Vector2Int(x, y));
            PaintStreak(k, x, y, Mathf.Lerp(26f, 62f, Hash(k, 71)), Mathf.Lerp(2.4f, 4.6f, Hash(k, 29)), Mathf.Lerp(-0.12f, 0.12f, Hash(k, 43)));
        }
    }

    private int PickHullRow(int x, float pick)
    {
        int count = 0;
        for (int y = 0; y < cellsY; y++)
            if (hull[y * cellsX + x]) count++;

        int target = Mathf.FloorToInt(Mathf.Lerp(0.2f, 0.8f, pick) * count);
        for (int y = 0; y < cellsY; y++)
            if (hull[y * cellsX + x] && target-- == 0) return y;
        return -1;
    }

    private void PaintStreak(int mark, int headX, int headY, float length, float headHalfWidth, float slope)
    {
        float shownFrom = GetMarkAppearAt(mark);
        for (int dx = 0; dx <= length; dx++)
        {
            float along = dx / length;
            float half = GetStreakHalfWidth(along, headHalfWidth) + (Hash(headX + dx, mark) - 0.5f) * 0.9f;
            float middle = headY + dx * slope;
            for (int y = Mathf.CeilToInt(middle - half); y <= Mathf.FloorToInt(middle + half); y++)
            {
                int x = headX + dx;
                if (x >= cellsX || y < 0 || y >= cellsY)
                    continue;

                int i = y * cellsX + x;
                bool edge = Mathf.Abs(y - middle) > half - 1f;
                int tone = along < 0.35f ? 3 : along < 0.65f ? 2 : 1;
                if (edge) tone--;
                if (appearAt[i] < NoMark && shade[i] >= tone)
                    continue;

                appearAt[i] = Mathf.Min(appearAt[i], shownFrom);
                shade[i] = (byte)tone;
            }
        }
    }

    private Vector2 ToLocal(int x, int y)
    {
        return new Vector2((x + 0.5f - pivotCells.x) / cellsPerUnit, (y + 0.5f - pivotCells.y) / cellsPerUnit);
    }

    private static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }

    private void EnsureObjects()
    {
        if (overlay != null)
            return;

        var go = new GameObject(OverlayName);
        go.transform.SetParent(ship.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        overlay = go.AddComponent<SpriteRenderer>();
        overlay.sortingLayerID = ship.sortingLayerID;
        overlay.sortingOrder = ship.sortingOrder;

        smoke = CreateParticles("ShipSmoke", ship.sortingOrder + 1);
        var main = smoke.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(PixelWorld.CellSize * 3f, PixelWorld.CellSize * 5f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.17f, 0.18f, 0.21f, 0.8f), new Color(0.32f, 0.33f, 0.37f, 0.7f));
        main.gravityModifier = -0.15f;
        var size = smoke.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 2.5f));
        var fade = smoke.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        sparks = CreateParticles("ShipSparks", ship.sortingOrder + 1);
        var sparkMain = sparks.main;
        sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
        sparkMain.startSize = PixelWorld.CellSize * 1.5f;
        sparkMain.gravityModifier = 2.5f;
        sparkMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.45f, 0.1f));
        var shape = sparks.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.radius = 0.01f;
    }

    private ParticleSystem CreateParticles(string name, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ship.transform, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;
        main.maxParticles = 300;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = GetParticleMaterial();
        renderer.sortingLayerID = ship.sortingLayerID;
        renderer.sortingOrder = sortingOrder;
        system.Play();
        return system;
    }

    private static Material GetParticleMaterial()
    {
        if (particleMaterial != null)
            return particleMaterial;

        var square = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "ShipWearSquare" };
        var white = new Color32[16];
        for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
        square.SetPixels32(white);
        square.Apply(false);
        particleMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = square, name = "ShipWearParticles" };
        return particleMaterial;
    }

    private void EmitEffects(float wear)
    {
        if (smoke == null || markCells.Count == 0 || wear <= 0f || Time.deltaTime <= 0f)
        {
            smokeDebt = 0f;
            return;
        }

        smokeDebt += GetSmokeRate(wear) * Time.deltaTime;
        while (smokeDebt >= 1f)
        {
            smokeDebt -= 1f;
            smoke.Emit(new ParticleSystem.EmitParams
            {
                position = RandomSmokePoint(),
                velocity = new Vector3(Random.Range(0.6f, 1.6f), Random.Range(1.6f, 2.6f), 0f),
                applyShapeToPosition = false
            }, 1);
        }

        if (Random.value < (0.6f + 1.4f * wear) * Time.deltaTime)
        {
            sparks.transform.position = RandomMarkPoint();
            sparks.Emit(Random.Range(4, 8));
        }
    }

    private Vector3 RandomSmokePoint()
    {
        if (smokeSources.Count == 0)
            return RandomMarkPoint();
        Vector2 local = smokeSources[Random.Range(0, smokeSources.Count)] + Random.insideUnitCircle * 0.15f;
        return ToWorld(local);
    }

    private Vector3 RandomMarkPoint()
    {
        return ToWorld(markCells[Random.Range(0, markCells.Count)]);
    }

    private Vector3 ToWorld(Vector2 local)
    {
        if (ship.flipX) local.x = -local.x;
        return ship.transform.TransformPoint(new Vector3(local.x, local.y, -0.02f));
    }

    private void OnDestroy()
    {
        if (overlayTexture != null) Destroy(overlayTexture);
    }
}
