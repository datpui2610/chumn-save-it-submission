using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class ChumnPlaneVfxSetup
{
    private const string VfxFolder = "Assets/Art/VFX";
    private const string TexturePath = VfxFolder + "/VFX_SoftCircle.png";
    private const string MaterialPath = VfxFolder + "/M_VFX_Additive.mat";
    private const string VfxRootName = "PlaneVFX";

    private static readonly Vector3 NoseWorld = new Vector3(-28.35f, -11.87f, 0f);
    private static readonly Vector3[] EngineExhaustWorld =
    {
        new Vector3(-10.12f, -14.05f, 0f),
        new Vector3(-4.09f, -15.24f, 0f),
        new Vector3(13.29f, -15.42f, 0f),
        new Vector3(19.54f, -16.64f, 0f),
        new Vector3(26.99f, -10.32f, 0f),
    };

    private static readonly Quaternion EmitBackward = Quaternion.Euler(0f, 90f, 0f);

    private const int WindSortingOrder = 10;
    private const int FlameSortingOrder = 4;

    [MenuItem("Tools/Chumn VFX/Setup Plane VFX")]
    private static void SetupPlaneVfx()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn VFX] Thoát Play Mode trước rồi chạy lại.");
            return;
        }

        GameObject airplane = GameObject.Find("AirplaneVisual");
        if (airplane == null)
        {
            Debug.LogError("[Chumn VFX] Không tìm thấy AirplaneVisual trong scene đang mở.");
            return;
        }

        SpriteRenderer planeRenderer = airplane.GetComponent<SpriteRenderer>();
        Material material = GetOrCreateAdditiveMaterial(out Sprite softSprite);

        DisableOldEffects(airplane.transform);

        Transform oldRoot = airplane.transform.Find(VfxRootName);
        if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot.gameObject);

        GameObject root = new GameObject(VfxRootName);
        root.transform.SetParent(airplane.transform, false);
        Vector3 parentScale = airplane.transform.lossyScale;
        root.transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
        root.transform.localPosition = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(root, "Create Plane VFX");

        int sortingLayerId = planeRenderer != null ? planeRenderer.sortingLayerID : 0;

        GameObject wind = CreateChild(root.transform, "WindEffect_VFX", NoseWorld);
        ConfigureCurvedWindStreaks(CreateEmitter(wind.transform, "WindStreaks"), GetOrCreateStreakMaterial(material), sortingLayerId);
        ConfigureWind(CreateEmitter(wind.transform, "WindInner"), material, sortingLayerId, isInnerLayer: true);

        for (int i = 0; i < EngineExhaustWorld.Length; i++)
        {
            GameObject engine = CreateChild(root.transform, $"EngineFire_{i + 1}", EngineExhaustWorld[i]);
            ConfigureFlame(CreateEmitter(engine.transform, "Flame"), material, sortingLayerId);
            CreateGlow(engine.transform, softSprite, sortingLayerId);
        }

        EditorSceneManager.MarkSceneDirty(airplane.scene);
        EditorSceneManager.SaveScene(airplane.scene);
        Selection.activeGameObject = root;
        Debug.Log($"[Chumn VFX] Đã tạo PlaneVFX (gió + {EngineExhaustWorld.Length} ngọn lửa) và lưu scene.");
    }

    private static void DisableOldEffects(Transform airplane)
    {
        foreach (Transform child in airplane)
        {
            if (child.name.StartsWith("Particle System") && child.gameObject.activeSelf)
            {
                Undo.RecordObject(child.gameObject, "Disable old fire");
                child.gameObject.SetActive(false);
            }
        }

        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == "WindEffect" && t.gameObject.activeSelf)
            {
                Undo.RecordObject(t.gameObject, "Disable old wind");
                t.gameObject.SetActive(false);
            }
        }
    }

    private static void ConfigureWind(ParticleSystem ps, Material material, int sortingLayerId, bool isInnerLayer)
    {
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 500;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
        main.startSpeed = isInnerLayer
            ? new ParticleSystem.MinMaxCurve(20f, 30f)
            : new ParticleSystem.MinMaxCurve(40f, 60f);
        main.startSize = isInnerLayer
            ? new ParticleSystem.MinMaxCurve(1.6f, 2.4f)
            : new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
        main.startColor = new Color(0.75f, 0.95f, 1f, 1f);

        var emission = ps.emission;
        emission.rateOverTime = isInnerLayer ? 70f : 220f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = isInnerLayer ? 25f : 22f;
        shape.radius = isInnerLayer ? 0.9f : 1.3f;
        shape.radiusThickness = 1f;

        float peakAlpha = isInnerLayer ? 0.25f : 0.9f;
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(MakeGradient(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.55f, 0.85f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peakAlpha, 0.12f), new GradientAlphaKey(0f, 1f) }));

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = isInnerLayer
            ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f))
            : new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.6f)));

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = isInnerLayer ? 1.2f : 2f;
        renderer.velocityScale = isInnerLayer ? 0.02f : 0.08f;
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = sortingLayerId;
        renderer.sortingOrder = WindSortingOrder + (isInnerLayer ? 0 : 1);
    }

    private static void ConfigureCurvedWindStreaks(ParticleSystem ps, Material streakMaterial, int sortingLayerId)
    {
        ps.transform.localRotation = Quaternion.identity;
        ps.transform.localPosition = new Vector3(2.07f, 0f, 0f);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 300;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(16f, 24f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.7f);
        main.startColor = new Color(0.75f, 0.95f, 1f, 1f);

        var emission = ps.emission;
        emission.rateOverTime = 90f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.4f;
        shape.radiusThickness = 0f;
        shape.arc = 140f;
        shape.arcMode = ParticleSystemShapeMultiModeValue.Random;
        shape.rotation = new Vector3(0f, 0f, 110f);

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(40f, 55f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.radial = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, -14f));

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(MakeGradient(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.55f, 0.85f, 1f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) }));

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.7f)));

        var trails = ps.trails;
        trails.enabled = false;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 3f;
        renderer.velocityScale = 0.06f;
        renderer.sharedMaterial = streakMaterial;
        renderer.sortingLayerID = sortingLayerId;
        renderer.sortingOrder = WindSortingOrder + 1;
    }

    private static void ConfigureFlame(ParticleSystem ps, Material material, int sortingLayerId)
    {
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 200;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.3f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(20f, 28f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.5f);
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.rateOverTime = 120f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 5f;
        shape.radius = 0.25f;
        shape.radiusThickness = 1f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(MakeGradient(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0f),
                new GradientColorKey(new Color(1f, 0.8f, 0.35f), 0.3f),
                new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.6f),
                new GradientColorKey(new Color(0.95f, 0.25f, 0.05f), 0.8f),
                new GradientColorKey(new Color(0.5f, 0.08f, 0.02f), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) }));

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.6f;
        noise.frequency = 2f;
        noise.scrollSpeed = 1f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2f;
        renderer.velocityScale = 0.03f;
        renderer.sharedMaterial = material;
        renderer.sortingLayerID = sortingLayerId;
        renderer.sortingOrder = FlameSortingOrder;
    }

    private static void CreateGlow(Transform parent, Sprite softSprite, int sortingLayerId)
    {
        var glow = new GameObject("EngineGlow");
        glow.transform.SetParent(parent, false);
        glow.transform.localScale = Vector3.one * 2.5f;

        var spriteRenderer = glow.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = softSprite;
        spriteRenderer.color = new Color(1f, 0.55f, 0.15f, 0.85f);
        spriteRenderer.sortingLayerID = sortingLayerId;
        spriteRenderer.sortingOrder = FlameSortingOrder;

        glow.AddComponent<EngineGlowFlicker>();
    }

    private static GameObject CreateChild(Transform parent, string name, Vector3 worldPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPosition;
        return go;
    }

    private static ParticleSystem CreateEmitter(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = EmitBackward;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return ps;
    }

    private static Gradient MakeGradient(GradientColorKey[] colors, GradientAlphaKey[] alphas)
    {
        var gradient = new Gradient();
        gradient.SetKeys(colors, alphas);
        return gradient;
    }

    private static Material GetOrCreateAdditiveMaterial(out Sprite softSprite)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(VfxFolder)) AssetDatabase.CreateFolder("Assets/Art", "VFX");

        if (!File.Exists(TexturePath))
        {
            File.WriteAllBytes(TexturePath, CreateSoftCircleTexture().EncodeToPNG());
            AssetDatabase.ImportAsset(TexturePath);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        softSprite = AssetDatabase.LoadAssetAtPath<Sprite>(TexturePath);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);

        texture = ChumnPixelSetup.EnsurePixelSquare();

        var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (existing != null)
        {
            if (existing.HasProperty("_BaseMap")) existing.SetTexture("_BaseMap", texture);
            if (existing.HasProperty("_MainTex")) existing.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        Material material;
        Shader urpShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urpShader != null)
        {
            material = new Material(urpShader);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", texture);
        }
        else
        {
            Shader fallback = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default");
            material = new Material(fallback);
            material.SetTexture("_MainTex", texture);
        }

        AssetDatabase.CreateAsset(material, MaterialPath);
        AssetDatabase.SaveAssets();
        return material;
    }

    private const string CapsuleTexturePath = VfxFolder + "/VFX_Capsule.png";
    private const string StreakMaterialPath = VfxFolder + "/M_VFX_Streak.mat";

    private static Material GetOrCreateStreakMaterial(Material baseMaterial)
    {
        File.WriteAllBytes(CapsuleTexturePath, CreateCapsuleTexture().EncodeToPNG());
        AssetDatabase.ImportAsset(CapsuleTexturePath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(CapsuleTexturePath);
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CapsuleTexturePath);
        texture = ChumnPixelSetup.EnsurePixelSquare();

        var material = AssetDatabase.LoadAssetAtPath<Material>(StreakMaterialPath);
        if (material == null)
        {
            material = new Material(baseMaterial);
            AssetDatabase.CreateAsset(material, StreakMaterialPath);
        }

        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static Texture2D CreateCapsuleTexture()
    {
        const int width = 32;
        const int height = 256;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        float radius = width / 2f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float clampedY = Mathf.Clamp(py, radius, height - radius);
                float distance = Vector2.Distance(new Vector2(px, py), new Vector2(radius, clampedY)) / radius;
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - distance));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return texture;
    }

    private static Texture2D CreateSoftCircleTexture()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float radius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius)) / radius;
                float alpha = Mathf.Clamp01(1f - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        texture.Apply();
        return texture;
    }
}
