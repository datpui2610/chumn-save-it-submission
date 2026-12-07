using TMPro;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    private const int SortingOrder = 20;
    private const float LifeTime = 0.7f;
    private const float RiseSpeed = 3f;
    private const float PopScale = 1.4f;

    private const string OutlineMaterialPath = "Fonts & Materials/LiberationSans SDF - Outline";

    private static Material outlineMaterial;
    private static bool outlineLoaded = false;

    private TextMeshPro textMesh;
    private Color startColor;
    private float timer = 0f;

    public static void ApplyOutline(TextMeshPro tmp)
    {
        if (!outlineLoaded)
        {
            outlineMaterial = Resources.Load<Material>(OutlineMaterialPath);
            outlineLoaded = true;
        }

        if (outlineMaterial != null &&
            tmp.font != null &&
            outlineMaterial.GetTexture(ShaderUtilities.ID_MainTex) == tmp.font.atlasTexture)
        {
            tmp.fontSharedMaterial = outlineMaterial;
        }
    }

    public static void Spawn(
        string text,
        Vector3 position,
        Color color,
        float fontSize = 14f
    )
    {
        GameObject go =
            new GameObject("FloatingText");

        position.z = 0f;
        go.transform.position = position;

        TextMeshPro tmp =
            go.AddComponent<TextMeshPro>();

        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.sortingOrder = SortingOrder;
        tmp.rectTransform.sizeDelta = new Vector2(10f, 3f);

        ApplyOutline(tmp);

        FloatingText floating =
            go.AddComponent<FloatingText>();

        floating.textMesh = tmp;
        floating.startColor = color;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        float t =
            timer / LifeTime;

        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position +=
            Vector3.up *
            RiseSpeed *
            Time.deltaTime;

        float scale =
            t < 0.2f
                ? Mathf.Lerp(PopScale, 1f, t / 0.2f)
                : 1f;

        transform.localScale =
            Vector3.one * scale;

        Color c = startColor;
        c.a = t < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.5f) / 0.5f);
        textMesh.color = c;
    }
}
