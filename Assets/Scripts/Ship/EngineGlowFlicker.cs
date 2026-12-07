using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class EngineGlowFlicker : MonoBehaviour
{
    [SerializeField] private float flickerSpeed = 12f;
    [SerializeField] private float scaleAmount = 0.15f;
    [SerializeField] private float alphaMin = 0.6f;
    [SerializeField] private float alphaMax = 1f;

    private SpriteRenderer spriteRenderer;
    private Vector3 baseScale;
    private float noiseOffset;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        noiseOffset = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(noiseOffset, Time.time * flickerSpeed);

        transform.localScale = baseScale * (1f + (noise - 0.5f) * 2f * scaleAmount);

        Color color = spriteRenderer.color;
        color.a = Mathf.Lerp(alphaMin, alphaMax, noise);
        spriteRenderer.color = color;
    }
}
