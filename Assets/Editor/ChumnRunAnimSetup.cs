using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ChumnRunAnimSetup
{
    private const string SheetPath = "Assets/Art/Player/Sprites/run_cycle.png";
    private const string ClipPath = "Assets/Art/Player/Sprites/Player_Run.anim";
    private const string FrameFolder = "Assets/Art/Player/Sprites/Run";

    private const string ControllerPath = "Assets/Art/Player/Sprites/PlayerVisual.controller";
    private const string RiseClipPath = "Assets/Art/Player/Sprites/Player_JumpRise.anim";
    private const string FallClipPath = "Assets/Art/Player/Sprites/Player_JumpFall.anim";
    private const string GameScenePath = "Assets/Scenes/Game.unity";

    private const string IdleState = "Player_Idle";
    private const string RunState = "Player_Run";
    private const string RiseState = "Player_JumpRise";
    private const string FallState = "Player_JumpFall";
    private const string SpeedParam = "Speed";
    private const string GroundedParam = "Grounded";
    private const string RisingParam = "Rising";
    private const float SpeedThreshold = 0.01f;

    private const int MaxJumps = 2;
    private const int RisePoseFrame = 3;
    private const int FallPoseFrame = 1;

    private const int SheetColumns = 3;
    private const int SheetRows = 2;
    private const byte AlphaThreshold = 128;
    private const int MinComponentSize = 64;
    private const float HelmetTopFraction = 0.25f;
    private const int SidePadding = 2;

    private const float VisualScale = 2f;
    private const float WorldHeight = 2f;
    private const float FeetBelowPivot = 1f;
    private const float FrameRate = 12f;

    private static readonly int[] UsedFrames = { 0, 1, 3, 5 };

    [MenuItem("Tools/Chumn Player/Setup Run + Jump Animation")]
    private static void SetupMenu()
    {
        Run();
    }

    public static bool Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[Chumn Run] Thoát Play Mode trước rồi chạy lại.");
            return false;
        }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            Debug.LogError("[Chumn Run] Không tìm thấy " + ClipPath + ".");
            return false;
        }

        EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).FirstOrDefault(b => b.propertyName == "m_Sprite");
        if (binding.propertyName != "m_Sprite")
        {
            Debug.LogError("[Chumn Run] " + ClipPath + " không có đường đổi hình (m_Sprite).");
            return false;
        }

        string[] paths = WriteFrames(out float pixelsPerUnit);
        if (paths == null)
            return false;

        var keys = new ObjectReferenceKeyframe[paths.Length];
        for (int i = 0; i < paths.Length; i++)
        {
            Sprite sprite = ImportFrame(paths[i], pixelsPerUnit);
            if (sprite == null)
            {
                Debug.LogError("[Chumn Run] Không nạp được " + paths[i] + " thành Sprite.");
                return false;
            }

            keys[i] = new ObjectReferenceKeyframe { time = i / FrameRate, value = sprite };
        }

        clip.frameRate = FrameRate;
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.stopTime = keys.Length / FrameRate;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        AssetDatabase.SaveAssets();

        if (!SetupJumpStates(binding, (Sprite)keys[RisePoseFrame].value, (Sprite)keys[FallPoseFrame].value) || !SetSceneMaxJumps())
            return false;

        Debug.Log("[Chumn Run] ✅ Xong! " + keys.Length + " khung chạy, " + FrameRate + " khung/giây, hình trên không, nhảy tối đa " + MaxJumps + " lần. Bấm Play để xem.");
        return true;
    }

    private static bool SetupJumpStates(EditorCurveBinding binding, Sprite riseSprite, Sprite fallSprite)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError("[Chumn Run] Không tìm thấy " + ControllerPath + ".");
            return false;
        }

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = FindState(machine, IdleState);
        AnimatorState run = FindState(machine, RunState);
        if (idle == null || run == null)
        {
            Debug.LogError("[Chumn Run] " + ControllerPath + " thiếu state " + IdleState + " / " + RunState + ".");
            return false;
        }

        AddBoolIfMissing(controller, GroundedParam, true);
        AddBoolIfMissing(controller, RisingParam, false);
        RemoveState(machine, RiseState);
        RemoveState(machine, FallState);

        AnimatorState rise = machine.AddState(RiseState);
        rise.motion = GetOrCreatePoseClip(RiseClipPath, binding, riseSprite);
        AnimatorState fall = machine.AddState(FallState);
        fall.motion = GetOrCreatePoseClip(FallClipPath, binding, fallSprite);

        foreach (AnimatorState ground in new[] { idle, run })
        {
            int before = ground.transitions.Length;
            AddTransition(ground, rise, Condition(AnimatorConditionMode.IfNot, GroundedParam), Condition(AnimatorConditionMode.If, RisingParam));
            AddTransition(ground, fall, Condition(AnimatorConditionMode.IfNot, GroundedParam), Condition(AnimatorConditionMode.IfNot, RisingParam));
            MoveNewTransitionsToFront(ground, before);
        }

        AddTransition(rise, fall, Condition(AnimatorConditionMode.IfNot, RisingParam));
        AddTransition(fall, rise, Condition(AnimatorConditionMode.If, RisingParam));

        foreach (AnimatorState air in new[] { rise, fall })
        {
            AddTransition(air, idle, Condition(AnimatorConditionMode.If, GroundedParam), (AnimatorConditionMode.Less, SpeedThreshold, SpeedParam));
            AddTransition(air, run, Condition(AnimatorConditionMode.If, GroundedParam), (AnimatorConditionMode.Greater, SpeedThreshold, SpeedParam));
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return true;
    }

    private static (AnimatorConditionMode mode, float threshold, string parameter) Condition(AnimatorConditionMode mode, string parameter)
    {
        return (mode, 0f, parameter);
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string name)
    {
        return machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
    }

    private static void AddBoolIfMissing(AnimatorController controller, string name, bool defaultValue)
    {
        if (controller.parameters.Any(p => p.name == name))
            return;

        controller.AddParameter(new AnimatorControllerParameter
        {
            name = name,
            type = AnimatorControllerParameterType.Bool,
            defaultBool = defaultValue
        });
    }

    private static void RemoveState(AnimatorStateMachine machine, string name)
    {
        AnimatorState target = FindState(machine, name);
        if (target == null)
            return;

        foreach (AnimatorState state in machine.states.Select(s => s.state))
        {
            foreach (AnimatorStateTransition transition in state.transitions.Where(t => t.destinationState == target).ToArray())
                state.RemoveTransition(transition);
        }

        machine.RemoveState(target);
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, params (AnimatorConditionMode mode, float threshold, string parameter)[] conditions)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.exitTime = 0f;
        transition.duration = 0f;

        foreach ((AnimatorConditionMode mode, float threshold, string parameter) in conditions)
            transition.AddCondition(mode, threshold, parameter);
    }

    private static void MoveNewTransitionsToFront(AnimatorState state, int oldCount)
    {
        AnimatorStateTransition[] all = state.transitions;
        state.transitions = all.Skip(oldCount).Concat(all.Take(oldCount)).ToArray();
    }

    private static AnimationClip GetOrCreatePoseClip(string path, EditorCurveBinding binding, Sprite sprite)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = FrameRate;
        AnimationUtility.SetObjectReferenceCurve(clip, binding, new[] { new ObjectReferenceKeyframe { time = 0f, value = sprite } });

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static bool SetSceneMaxJumps()
    {
        Scene scene = SceneManager.GetSceneByPath(GameScenePath);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen)
        {
            scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);
        }

        PlayerMovement player = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<PlayerMovement>(true))
            .FirstOrDefault();

        if (player == null)
        {
            Debug.LogError("[Chumn Run] Không tìm thấy PlayerMovement trong " + GameScenePath + ".");
        }
        else
        {
            var so = new SerializedObject(player);
            so.FindProperty("maxJumps").intValue = MaxJumps;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        if (!wasOpen)
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        return player != null;
    }

    private static string[] WriteFrames(out float pixelsPerUnit)
    {
        pixelsPerUnit = 0f;

        if (!File.Exists(SheetPath))
        {
            Debug.LogError("[Chumn Run] Chưa có " + SheetPath + ". Tạo ảnh theo WORKING/run-animation-prompt_v01.md rồi chạy lại.");
            return null;
        }

        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!sheet.LoadImage(File.ReadAllBytes(SheetPath)))
            {
                Debug.LogError("[Chumn Run] Không đọc được " + SheetPath + ".");
                return null;
            }

            Color32[] raw = sheet.GetPixels32();
            if (!IconSheetSlicer.HasTransparency(raw, 0))
            {
                Debug.LogError("[Chumn Run] Ảnh không có nền trong suốt. Bảo ChatGPT làm lại với transparent background.");
                return null;
            }

            Color32[] pixels = RunFrameSheet.RemoveSoftGlow(raw, AlphaThreshold);
            RectInt[] cells = IconSheetSlicer.SliceGrid(pixels, sheet.width, sheet.height, SheetColumns, SheetRows, AlphaThreshold, MinComponentSize);

            if (cells.Any(c => c.width == 0))
            {
                Debug.LogError("[Chumn Run] Không tìm đủ " + cells.Length + " hình trong " + SheetPath + " (" + SheetColumns + " cột × " + SheetRows + " hàng).");
                return null;
            }

            int contentHeight = 0;
            int halfWidth = 0;
            var helmetX = new int[UsedFrames.Length];

            for (int i = 0; i < UsedFrames.Length; i++)
            {
                RectInt bounds = cells[UsedFrames[i]];
                helmetX[i] = RunFrameSheet.GetHelmetCenterX(pixels, sheet.width, bounds, HelmetTopFraction, AlphaThreshold);
                contentHeight = Mathf.Max(contentHeight, bounds.height);
                halfWidth = Mathf.Max(halfWidth, helmetX[i] - bounds.xMin + 1, bounds.xMax - helmetX[i]);
            }

            pixelsPerUnit = RunFrameSheet.GetPixelsPerUnit(contentHeight, WorldHeight, VisualScale);
            int canvasHeight = RunFrameSheet.GetCanvasHeight(pixelsPerUnit, FeetBelowPivot, VisualScale);
            int canvasWidth = RunFrameSheet.RoundUpToMultipleOfFour((halfWidth + SidePadding) * 2);

            if (contentHeight > canvasHeight)
            {
                Debug.LogError("[Chumn Run] Hình cao " + contentHeight + " px, không vừa khung " + canvasHeight + " px.");
                return null;
            }

            Directory.CreateDirectory(FrameFolder);
            var paths = new string[UsedFrames.Length];

            for (int i = 0; i < UsedFrames.Length; i++)
            {
                Color32[] canvas = RunFrameSheet.CopyAligned(pixels, sheet.width, cells[UsedFrames[i]], helmetX[i], canvasWidth, canvasHeight);

                var frame = new Texture2D(canvasWidth, canvasHeight, TextureFormat.RGBA32, false);
                frame.SetPixels32(canvas);
                frame.Apply();

                paths[i] = FrameFolder + "/run_" + i + ".png";
                File.WriteAllBytes(paths[i], frame.EncodeToPNG());
                Object.DestroyImmediate(frame);
            }

            return paths;
        }
        finally
        {
            Object.DestroyImmediate(sheet);
        }
    }

    private static Sprite ImportFrame(string path, float pixelsPerUnit)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
