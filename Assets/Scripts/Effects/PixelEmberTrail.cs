using System.Collections.Generic;
using UnityEngine;

public class PixelEmberTrail : MonoBehaviour
{
    public const int MaxEmberCells = 3;
    public const int MaxEmbersPerDrop = 4;

    [SerializeField] private Color head = new Color(1f, 0.6f, 0.2f, 0.8f);
    [SerializeField] private Color tail = new Color(1f, 0.2f, 0.1f, 0f);
    [SerializeField] private float lifetime = 0.35f;
    [SerializeField] private float widthWorld = 1f;
    [SerializeField] private int sortingOrder = -1;

    private struct Ember
    {
        public SpriteRenderer renderer;
        public float age;
    }

    private readonly List<Ember> embers = new List<Ember>();
    private Transform container;
    private Vector2 lastDrop;
    private bool hasDrop;

    public int LiveEmbers => embers.Count;
    public Transform Container => container;

    public static int GetEmberCells(float widthWorld)
    {
        return Mathf.Min(PixelFx.CellsFor(widthWorld), MaxEmberCells);
    }

    public static int GetEmbersPerDrop(float widthWorld)
    {
        return Mathf.Clamp(Mathf.RoundToInt(PixelFx.CellsFor(widthWorld) / (float)MaxEmberCells), 1, MaxEmbersPerDrop);
    }

    public void Configure(Color headColor, Color tailColor, float width, float life, int order)
    {
        head = headColor;
        tail = tailColor;
        widthWorld = width;
        lifetime = Mathf.Max(0.05f, life);
        sortingOrder = order;
    }

    private void OnEnable()
    {
        if (container == null)
            container = new GameObject(name + "_Embers").transform;
    }

    private void OnDestroy()
    {
        if (container != null)
            Destroy(container.gameObject);
    }

    private void LateUpdate()
    {
        int emberCells = GetEmberCells(widthWorld);
        Vector2 position = transform.position;

        if (!hasDrop || Vector2.Distance(position, lastDrop) >= PixelWorld.CellSize * emberCells)
        {
            Drop(position, emberCells);
            lastDrop = position;
            hasDrop = true;
        }

        float dt = Time.deltaTime;
        for (int i = embers.Count - 1; i >= 0; i--)
        {
            Ember ember = embers[i];
            ember.age += dt;

            if (ember.age >= lifetime || ember.renderer == null)
            {
                if (ember.renderer != null)
                    Destroy(ember.renderer.gameObject);
                embers.RemoveAt(i);
                continue;
            }

            float k = PixelFx.StepTime(ember.age, PixelFx.StepFps) / lifetime;
            Color c = Color.Lerp(head, tail, k);
            c.a = PixelFx.QuantizeAlpha(c.a, 4);
            ember.renderer.color = c;

            int cells = Mathf.Max(1, Mathf.RoundToInt(emberCells * (1f - k)));
            ember.renderer.transform.localScale = new Vector3(cells, cells, 1f);
            embers[i] = ember;
        }
    }

    private void Drop(Vector2 position, int emberCells)
    {
        if (container == null)
            return;

        int count = GetEmbersPerDrop(widthWorld);
        float spread = Mathf.Max(0f, widthWorld - emberCells * PixelWorld.CellSize) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float offset = count > 1 ? Random.Range(-spread, spread) : 0f;

            var go = new GameObject("Ember");
            go.transform.SetParent(container, false);
            go.transform.position = PixelFx.SnapToCell(position + Vector2.right * offset);
            go.transform.localScale = new Vector3(emberCells, emberCells, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = PixelFx.Square(Color.white);
            renderer.color = head;
            renderer.sortingOrder = sortingOrder;

            embers.Add(new Ember { renderer = renderer, age = 0f });
        }
    }
}
