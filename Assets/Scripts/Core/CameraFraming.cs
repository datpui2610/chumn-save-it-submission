public static class CameraFraming
{
    public static float GetCameraY(float size, float baseSize, float baseY)
    {
        return baseY + (size - baseSize);
    }

    public static float GetSpawnY(float cameraY, float size, float topMargin)
    {
        return cameraY + size - topMargin;
    }

    public static float LerpSize(float from, float to, float t)
    {
        float s = t <= 0f ? 0f : t >= 1f ? 1f : t * t * (3f - 2f * t);
        return from + (to - from) * s;
    }
}
