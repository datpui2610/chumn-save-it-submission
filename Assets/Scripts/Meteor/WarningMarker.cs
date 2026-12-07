using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class WarningMarker : MonoBehaviour
{
    private const int SortingOrder = 20;
    private const float BlinkSpeed = 12f;
    private const float FontSize = 30f;

    private static readonly Color WarningColor = new Color(1f, 0.25f, 0.2f, 1f);

    private TextMeshPro textMesh;
    private float duration;
    private float timer = 0f;
    private float baseScale = 1f;
    private Color baseColor = WarningColor;

    private static readonly List<WarningMarker> active = new List<WarningMarker>();

    public static IReadOnlyList<WarningMarker> Active => active;

    private void OnEnable() { active.Add(this); }

    private void OnDisable() { active.Remove(this); }

    public Rect GetScreenRect(Camera cam)
    {
        if (cam == null || textMesh == null)
            return Rect.zero;

        Bounds b = textMesh.textBounds;
        Vector3 min = cam.WorldToScreenPoint(transform.TransformPoint(b.min));
        Vector3 max = cam.WorldToScreenPoint(transform.TransformPoint(b.max));
        return Rect.MinMaxRect(Mathf.Min(min.x, max.x), Mathf.Min(min.y, max.y), Mathf.Max(min.x, max.x), Mathf.Max(min.y, max.y));
    }

    public static void Spawn(
        Vector3 position,
        float warningDuration,
        float scale = 1f,
        Color? color = null
    )
    {
        GameObject go =
            new GameObject("WarningMarker");

        position.z = 0f;
        go.transform.position = position;

        TextMeshPro tmp =
            go.AddComponent<TextMeshPro>();

        tmp.text = "!";
        tmp.fontSize = FontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color ?? WarningColor;
        tmp.sortingOrder = SortingOrder;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 4f);

        FloatingText.ApplyOutline(tmp);

        WarningMarker marker =
            go.AddComponent<WarningMarker>();

        marker.textMesh = tmp;
        marker.duration = Mathf.Max(warningDuration, 0.05f);
        marker.baseScale = scale;
        marker.baseColor = color ?? WarningColor;
        go.transform.localScale = Vector3.one * GetScale(0f, scale);
    }

    public static float GetScale(float progress, float baseScale)
    {
        return baseScale * Mathf.Lerp(0.8f, 1.2f, progress);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer >= duration)
        {
            Destroy(gameObject);
            return;
        }

        float t =
            timer / duration;

        float blink =
            Mathf.Sin(timer * BlinkSpeed * Mathf.PI) > 0f
                ? 1f
                : 0.3f;

        Color c = baseColor;
        c.a = blink;
        textMesh.color = c;

        transform.localScale =
            Vector3.one *
            GetScale(t, baseScale);
    }
}
