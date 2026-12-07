using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class ChumnTestBridge
{
    private const string BridgeDir = "Temp/ChumnTestBridge";
    private const string RequestFile = BridgeDir + "/request.txt";

    private const double TickInterval = 0.5;
    private const float RunTimeout = 20f * 60f;
    private const int StableTicksNeeded = 2;
    private const int MaxMessageLength = 400;

    private const string KeyPhase = "ChumnTestBridge.Phase";
    private const string KeyRunId = "ChumnTestBridge.RunId";
    private const string KeyMode = "ChumnTestBridge.Mode";
    private const string KeyStart = "ChumnTestBridge.Start";
    private const string KeyStableTicks = "ChumnTestBridge.StableTicks";

    private const string PhaseIdle = "Idle";
    private const string PhaseWaitingCompile = "WaitingCompile";
    private const string PhaseRunning = "Running";

    private static readonly Regex RunIdPattern = new Regex("^[A-Za-z0-9_-]+$");

    private static double nextTick;

    static ChumnTestBridge()
    {
        TestRunnerApi.RegisterTestCallback(new Callbacks());
        EditorApplication.update += Tick;
    }

    private static string Phase
    {
        get => SessionState.GetString(KeyPhase, PhaseIdle);
        set => SessionState.SetString(KeyPhase, value);
    }

    private static string RunId => SessionState.GetString(KeyRunId, "");
    private static string Mode => SessionState.GetString(KeyMode, "");

    private static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < nextTick)
            return;

        nextTick = now + TickInterval;

        switch (Phase)
        {
            case PhaseIdle:
                CheckRequest();
                break;

            case PhaseWaitingCompile:
                StartWhenCompiled();
                break;

            case PhaseRunning:
                if (now - SessionState.GetFloat(KeyStart, (float)now) > RunTimeout)
                {
                    Finish("ERROR", "Test chạy quá 20 phút (timeout).");
                }
                break;
        }
    }

    private static void CheckRequest()
    {
        if (!File.Exists(RequestFile))
            return;

        string text;
        try
        {
            text = File.ReadAllText(RequestFile).Trim();
            File.Delete(RequestFile);
        }
        catch (IOException)
        {
            return;
        }

        string[] parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2 || !RunIdPattern.IsMatch(parts[0]))
        {
            Debug.LogWarning("[Chumn Tests] Bỏ qua lệnh sai định dạng: " + text);
            return;
        }

        SessionState.SetString(KeyRunId, parts[0]);
        SessionState.SetString(KeyMode, parts[1]);

        if (Mode != "EditMode" && Mode != "PlayMode")
        {
            Finish("ERROR", "Mode không hợp lệ: " + Mode);
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Finish("SKIPPED", "Unity đang Play.");
            return;
        }

        string dirtyScenes = GetDirtySceneNames();
        if (dirtyScenes.Length > 0)
        {
            Finish("SKIPPED", "Scene chưa lưu: " + dirtyScenes + " (bấm Ctrl+S trong Unity).");
            return;
        }

        Debug.Log("[Chumn Tests] ▶ Nạp code mới rồi chạy " + Mode + "...");

        Phase = PhaseWaitingCompile;
        SessionState.SetInt(KeyStableTicks, 0);
        SessionState.SetFloat(KeyStart, (float)EditorApplication.timeSinceStartup);

        AssetDatabase.Refresh();
    }

    private static string GetDirtySceneNames()
    {
        var names = new List<string>();

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isDirty)
            {
                names.Add(string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name);
            }
        }

        return string.Join(", ", names);
    }

    private static void StartWhenCompiled()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            SessionState.SetInt(KeyStableTicks, 0);
            return;
        }

        int stable = SessionState.GetInt(KeyStableTicks, 0) + 1;
        SessionState.SetInt(KeyStableTicks, stable);
        if (stable < StableTicksNeeded)
            return;

        if (EditorUtility.scriptCompilationFailed)
        {
            Finish("COMPILE_ERROR", "Code có lỗi compile — xem Console của Unity.");
            return;
        }

        Phase = PhaseRunning;
        SessionState.SetFloat(KeyStart, (float)EditorApplication.timeSinceStartup);

        try
        {
            var filter = new Filter
            {
                testMode = Mode == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode,
                assemblyNames = new[] { "Chumn.Tests." + Mode }
            };

            ScriptableObject.CreateInstance<TestRunnerApi>()
                .Execute(new ExecutionSettings(filter));
        }
        catch (Exception e)
        {
            Finish("ERROR", "Không chạy được test: " + e.Message);
        }
    }

    private static void OnRunFinished(ITestResultAdaptor result)
    {
        if (Phase != PhaseRunning)
            return;

        int passed = result.PassCount;
        int failed = result.FailCount;
        int skipped = result.SkipCount + result.InconclusiveCount;

        var failedTests = new List<string>();
        CollectFailedTests(result, failedTests);

        string status = failed > 0 ? "FAILED" : "PASSED";
        string reason = null;
        if (passed + failed + skipped == 0)
        {
            status = "ERROR";
            reason = "Không tìm thấy test trong Chumn.Tests." + Mode + ".";
        }

        try
        {
            TestRunnerApi.SaveResultToFile(result, Path.GetFullPath(BridgeDir + "/result-" + RunId + ".xml"));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Chumn Tests] Không lưu được file XML: " + e.Message);
        }

        Finish(status, reason, passed, failed, skipped, result.Duration, failedTests);
    }

    private static void CollectFailedTests(ITestResultAdaptor node, List<string> output)
    {
        if (node.HasChildren)
        {
            foreach (ITestResultAdaptor child in node.Children)
            {
                CollectFailedTests(child, output);
            }
            return;
        }

        if (node.TestStatus == TestStatus.Failed)
        {
            var lines = new List<string>();
            foreach (string line in (node.Message ?? "").Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length > 0)
                {
                    lines.Add(trimmed);
                }
            }

            string message = string.Join(" | ", lines);
            if (message.Length > MaxMessageLength)
            {
                message = message.Substring(0, MaxMessageLength) + "...";
            }

            output.Add(node.FullName + ": " + message);
        }
    }

    private static void Finish(
        string status,
        string reason,
        int passed = 0,
        int failed = 0,
        int skipped = 0,
        double duration = 0,
        List<string> failedTests = null)
    {
        Phase = PhaseIdle;

        var text = new StringBuilder();
        text.AppendLine("STATUS: " + status);
        text.AppendLine("MODE: " + Mode);
        text.AppendLine("PASSED: " + passed + "  FAILED: " + failed + "  SKIPPED: " + skipped);
        text.AppendLine("DURATION: " + duration.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s");

        if (!string.IsNullOrEmpty(reason))
        {
            text.AppendLine("REASON: " + reason);
        }

        if (failedTests != null && failedTests.Count > 0)
        {
            text.AppendLine("FAILED TESTS:");
            foreach (string line in failedTests)
            {
                text.AppendLine("- " + line);
            }
        }

        try
        {
            Directory.CreateDirectory(BridgeDir);

            string path = BridgeDir + "/result-" + RunId + ".txt";
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text.ToString(), new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
        catch (Exception e)
        {
            Debug.LogError("[Chumn Tests] Không ghi được file kết quả: " + e.Message);
        }

        string icon = status == "PASSED" ? "✅" : "❌";
        string summary = "[Chumn Tests] " + icon + " " + Mode + ": " + passed + "/" + (passed + failed + skipped) + " — " + status;
        if (!string.IsNullOrEmpty(reason))
        {
            summary += " (" + reason + ")";
        }
        Debug.Log(summary);
    }

    private class Callbacks : ICallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun) { }

        public void RunFinished(ITestResultAdaptor result) => OnRunFinished(result);

        public void TestStarted(ITestAdaptor test) { }

        public void TestFinished(ITestResultAdaptor result) { }
    }
}
