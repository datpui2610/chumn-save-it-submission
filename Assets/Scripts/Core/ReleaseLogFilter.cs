using UnityEngine;

public static class ReleaseLogFilter
{
    public static LogType GetFilter(bool isDebugBuild)
    {
        return isDebugBuild ? LogType.Log : LogType.Warning;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        Debug.unityLogger.filterLogType = GetFilter(Debug.isDebugBuild);
    }
}
