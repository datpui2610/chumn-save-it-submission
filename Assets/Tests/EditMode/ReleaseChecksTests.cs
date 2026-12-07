using System.IO;
using NUnit.Framework;
using UnityEngine;

public class ReleaseChecksTests
{
    [Test]
    public void LogFilter_ReleaseKeepsOnlyWarningsAndErrors()
    {
        Assert.AreEqual(LogType.Warning, ReleaseLogFilter.GetFilter(false));
        Assert.AreEqual(LogType.Log, ReleaseLogFilter.GetFilter(true));
    }

    [TestCase(false, false, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    public void PauseOnFocusLost_OnlyInBuilds(bool hasFocus, bool isEditor, bool expected)
    {
        Assert.AreEqual(expected, PauseManager.ShouldPauseOnFocusLost(hasFocus, isEditor));
    }

    [TestCase("OFL-ChakraPetch.txt", "The Chakra Petch Project Authors")]
    [TestCase("OFL-LiberationSans.txt", "Red Hat")]
    public void FontLicenses_ShipInStreamingAssets(string file, string copyrightHolder)
    {
        string path = Path.Combine(Application.streamingAssetsPath, "Licenses", file);
        Assert.IsTrue(File.Exists(path), "Thiếu " + path);

        string text = File.ReadAllText(path);
        StringAssert.Contains(copyrightHolder, text);
        StringAssert.Contains("SIL OPEN FONT LICENSE Version 1.1", text);
    }

    [TestCase("FindFirstObjectByType")]
    [TestCase("FindObjectsSortMode")]
    public void GameCode_DoesNotUseDeprecatedFindApis(string deprecated)
    {
        var offenders = new System.Collections.Generic.List<string>();
        foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "Scripts"), "*.cs"))
        {
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(deprecated) && !lines[i].TrimStart().StartsWith("//"))
                    offenders.Add(Path.GetFileName(file) + ":" + (i + 1));
            }
        }

        Assert.IsEmpty(offenders, "Còn dùng " + deprecated + " ở: " + string.Join(", ", offenders));
    }
}
