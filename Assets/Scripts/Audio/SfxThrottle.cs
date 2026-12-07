using System.Collections.Generic;
using UnityEngine;

public class SfxThrottle
{
    private readonly Dictionary<AudioClip, int> lastFrames = new Dictionary<AudioClip, int>();

    public bool ShouldPlay(AudioClip clip, int frame)
    {
        if (lastFrames.TryGetValue(clip, out int last) && last == frame)
            return false;

        lastFrames[clip] = frame;
        return true;
    }
}
