using System.Collections.Generic;
using UnityEngine;

public static class EffectCleanup
{
    public const float DefaultLifetime = 2f;
    public const float EndMargin = 0.1f;

    public static float GetLifetime(IReadOnlyList<float> clipLengths)
    {
        if (clipLengths == null || clipLengths.Count == 0)
            return DefaultLifetime;

        float longest = 0f;
        foreach (float length in clipLengths)
            longest = Mathf.Max(longest, length);

        return longest + EndMargin;
    }

    public static void DestroyWhenFinished(GameObject effect)
    {
        Object.Destroy(effect, GetLifetime(GetClipLengths(effect)));
    }

    private static float[] GetClipLengths(GameObject effect)
    {
        Animator animator = effect.GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null)
            return null;

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;
        var lengths = new float[clips.Length];
        for (int i = 0; i < clips.Length; i++)
            lengths[i] = clips[i].length;

        return lengths;
    }
}
