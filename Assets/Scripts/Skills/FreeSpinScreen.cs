using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FreeSpinScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform strip;
    [SerializeField] private GameObject cardTemplate;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Button continueButton;
    [SerializeField] private Image flash;
    [SerializeField] private Sprite[] icons;
    [SerializeField] private float cardStep = 220f;
    [SerializeField] private Color commonColor = UiPalette.Neon;
    [SerializeField] private Color rareColor = new Color(0.72f, 0.42f, 1f);

    [Header("Cảm giác quay (2026-11-28)")]
    [SerializeField] private RectTransform frame;
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform markerTop;
    [SerializeField] private RectTransform markerBottom;
    [SerializeField] private Image rays;
    [SerializeField] private RectTransform confettiRoot;
    [SerializeField] private TMP_Text rareText;

    public static bool IsAnyShowing { get; private set; }

    public bool IsShowing { get; private set; }
    public bool IsStopped { get; private set; }
    public ShopItemId WinnerId { get; private set; }
    public ShopItemId[] Candidates { get; private set; } = new ShopItemId[0];
    public TMP_Text ResultText => resultText;
    public Button ContinueButton => continueButton;

    private const int ConfettiCount = 26;
    private const float ConfettiLife = 1.3f;
    private const float ConfettiGravity = 1100f;
    private const float ShakePixels = 9f;
    private const float RaysSpin = 40f;
    private const float MarkerBounceTime = 0.12f;
    private const float WinnerScale = 1.1f;
    private const float WinnerPunch = 0.35f;

    private class Confetti
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float age;
    }

    private readonly List<GameObject> cards = new List<GameObject>();
    private readonly List<CanvasGroup> cardGroups = new List<CanvasGroup>();
    private readonly List<Confetti> confetti = new List<Confetti>();
    private float sinceShow;
    private float stoppedFor;
    private float landing;
    private int lastTickCard;
    private float sinceTick = 10f;
    private float previousTimeScale = 1f;
    private Vector2 frameRest;
    private static AudioClip tickClip;
    private static AudioClip dingClip;
    private static Sprite raysSprite;

    private void Awake()
    {
        if (continueButton != null)
            continueButton.onClick.AddListener(Close);
        if (panel != null)
            panel.SetActive(false);
        if (frame != null)
            frameRest = frame.anchoredPosition;
    }

    private void OnDisable()
    {
        if (IsShowing)
            IsAnyShowing = false;
        IsShowing = false;
    }

    public void Show(ShopItemId[] candidates, int winner)
    {
        if (panel == null || strip == null || cardTemplate == null || candidates == null || candidates.Length == 0)
            return;

        Candidates = candidates;
        WinnerId = candidates[Mathf.Clamp(winner, 0, candidates.Length - 1)];
        var random = new System.Random(Environment.TickCount);
        BuildCards(FreeSpinMath.BuildStrip(candidates.Length, winner, FreeSpinMath.StripLength, FreeSpinMath.WinIndex, random));
        landing = ((float)random.NextDouble() * 2f - 1f) * FreeSpinMath.MaxLanding;

        sinceShow = 0f;
        stoppedFor = 0f;
        lastTickCard = 0;
        sinceTick = 10f;
        IsStopped = false;
        IsShowing = true;
        IsAnyShowing = true;
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        ClearConfetti();
        if (resultText != null) { resultText.text = ""; resultText.transform.localScale = Vector3.one; }
        if (rareText != null) rareText.gameObject.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);
        if (flash != null) flash.color = new Color(1f, 1f, 1f, 0f);
        if (rays != null) { rays.sprite = GetRaysSprite(); rays.color = new Color(1f, 1f, 1f, 0f); }
        if (frame != null) frame.anchoredPosition = frameRest;

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        UpdateReel();
    }

    public void Skip()
    {
        if (!IsShowing || IsStopped)
            return;
        sinceShow = FreeSpinMath.TotalSpinTime;
        UpdateReel();
    }

    public void Close()
    {
        if (!IsShowing)
            return;

        IsShowing = false;
        IsAnyShowing = false;
        ClearConfetti();
        if (frame != null) { frame.anchoredPosition = frameRest; frame.localScale = Vector3.one; }
        if (panel != null)
            panel.SetActive(false);
        Time.timeScale = previousTimeScale;
    }

    private void Update()
    {
        if (!IsShowing)
            return;

        float dt = Time.unscaledDeltaTime;
        sinceTick += dt;
        UpdateMarkers();

        if (!IsStopped)
        {
            sinceShow += dt;
            UpdateReel();
            return;
        }

        stoppedFor += dt;
        UpdateReveal(dt);
        if (stoppedFor >= FreeSpinMath.AutoCloseDelay)
            Close();
    }

    private void UpdateReel()
    {
        if (sinceShow < FreeSpinMath.IntroDuration)
        {
            float t = sinceShow / FreeSpinMath.IntroDuration;
            if (frame != null) frame.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, 1f - (1f - t) * (1f - t));
            SetReel(0f, FreeSpinMath.GetIntroSlide(sinceShow));
            return;
        }

        if (frame != null) frame.localScale = Vector3.one;
        float elapsed = sinceShow - FreeSpinMath.IntroDuration;
        float position = FreeSpinMath.GetReelPosition(elapsed, FreeSpinMath.SpinDuration, FreeSpinMath.WinIndex, landing);
        SetReel(position, 0f);

        int under = FreeSpinMath.GetCardUnderMarker(position);
        if (under != lastTickCard)
        {
            lastTickCard = under;
            sinceTick = 0f;
            PlaySound(ref tickClip, SfxSynth.CreateTick, "SpinTick");
        }

        if (elapsed >= FreeSpinMath.SpinDuration)
            Stop();
    }

    private void SetReel(float position, float slide)
    {
        strip.anchoredPosition = new Vector2(-position * cardStep + slide, strip.anchoredPosition.y);
        float half = viewport != null ? viewport.rect.width * 0.5f : 600f;

        for (int i = 0; i < cards.Count; i++)
        {
            float x = (i - position) * cardStep + slide;
            cards[i].transform.localScale = Vector3.one * FreeSpinMath.GetFocusScale(i - position);
            if (i < cardGroups.Count && cardGroups[i] != null)
                cardGroups[i].alpha = FreeSpinMath.GetEdgeAlpha(half > 0f ? x / half : 0f);
        }
    }

    private void UpdateMarkers()
    {
        float bounce = 1f + 0.35f * (1f - Mathf.Clamp01(sinceTick / MarkerBounceTime));
        if (markerTop != null) markerTop.localScale = Vector3.one * bounce;
        if (markerBottom != null) markerBottom.localScale = Vector3.one * bounce;
    }

    private void Stop()
    {
        IsStopped = true;
        stoppedFor = 0f;
        PlaySound(ref dingClip, SfxSynth.CreateDing, "SpinDing");

        bool rare = FreeSpinMath.IsRare(WinnerId);
        if (resultText != null)
            resultText.text = Loc.Format("freespin.won", ItemName(WinnerId));
        if (rareText != null)
        {
            rareText.text = Loc.Get("freespin.rare");
            rareText.gameObject.SetActive(rare);
        }
        if (rays != null)
            rays.color = rare ? new Color(rareColor.r, rareColor.g, rareColor.b, 0f) : new Color(1f, 0.92f, 0.5f, 0f);

        SpawnConfetti(rare);
    }

    private void UpdateReveal(float dt)
    {
        bool rare = FreeSpinMath.IsRare(WinnerId);
        float punch = FreeSpinMath.GetPunchScale(stoppedFor);

        if (FreeSpinMath.WinIndex < cards.Count)
        {
            GameObject winnerCard = cards[FreeSpinMath.WinIndex];
            winnerCard.transform.localScale = Vector3.one * (WinnerScale * (1f + (punch - 1f) * WinnerPunch));
            winnerCard.transform.SetAsLastSibling();
            Image border = winnerCard.transform.Find("Border")?.GetComponent<Image>();
            if (border != null)
            {
                Color baseColor = rare ? rareColor : commonColor;
                float glow = 0.5f + 0.5f * Mathf.Sin(stoppedFor * 14f);
                border.color = Color.Lerp(baseColor, Color.white, glow * 0.6f);
            }
        }

        if (resultText != null) resultText.transform.localScale = Vector3.one * punch;
        if (rareText != null && rare) rareText.transform.localScale = Vector3.one * FreeSpinMath.GetPunchScale(stoppedFor - 0.1f);

        if (rays != null)
        {
            rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -stoppedFor * RaysSpin);
            Color c = rays.color;
            c.a = Mathf.Clamp01(stoppedFor * 4f) * 0.55f;
            rays.color = c;
        }

        if (frame != null)
        {
            float shake = Mathf.Clamp01(1f - stoppedFor / 0.3f) * ShakePixels;
            frame.anchoredPosition = frameRest + new Vector2(UnityEngine.Random.Range(-shake, shake), UnityEngine.Random.Range(-shake, shake));
        }

        if (flash != null)
            flash.color = new Color(rare ? rareColor.r : 1f, rare ? rareColor.g : 1f, rare ? rareColor.b : 1f,
                Mathf.Clamp01(0.5f - stoppedFor * 1.6f) * (rare ? 0.6f : 0.3f));

        if (continueButton != null && !continueButton.gameObject.activeSelf && stoppedFor >= FreeSpinMath.ContinueDelay)
            continueButton.gameObject.SetActive(true);

        UpdateConfetti(dt);
    }

    private void SpawnConfetti(bool rare)
    {
        if (confettiRoot == null)
            return;

        Color[] palette = rare
            ? new[] { rareColor, Color.white, new Color(1f, 0.6f, 1f) }
            : new[] { new Color(1f, 0.85f, 0.3f), commonColor, Color.white };

        for (int i = 0; i < ConfettiCount; i++)
        {
            var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(confettiRoot, false);
            var rect = (RectTransform)go.transform;
            float size = UnityEngine.Random.Range(8f, 16f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = Vector2.zero;
            Image image = go.GetComponent<Image>();
            image.color = palette[i % palette.Length];
            image.raycastTarget = false;

            float angle = UnityEngine.Random.Range(20f, 160f) * Mathf.Deg2Rad;
            float speed = UnityEngine.Random.Range(380f, 820f);
            confetti.Add(new Confetti
            {
                rect = rect,
                image = image,
                velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
            });
        }
    }

    private void UpdateConfetti(float dt)
    {
        for (int i = confetti.Count - 1; i >= 0; i--)
        {
            Confetti c = confetti[i];
            c.age += dt;
            if (c.age >= ConfettiLife || c.rect == null)
            {
                if (c.rect != null) Destroy(c.rect.gameObject);
                confetti.RemoveAt(i);
                continue;
            }

            c.velocity.y -= ConfettiGravity * dt;
            c.rect.anchoredPosition += c.velocity * dt;
            Color color = c.image.color;
            color.a = 1f - c.age / ConfettiLife;
            c.image.color = color;
        }
    }

    private void ClearConfetti()
    {
        foreach (Confetti c in confetti)
            if (c.rect != null) Destroy(c.rect.gameObject);
        confetti.Clear();
    }

    private static Sprite GetRaysSprite()
    {
        if (raysSprite != null)
            return raysSprite;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "SpinRays" };
        var pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x - center, dy = y - center;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / center;
                float angle = Mathf.Atan2(dy, dx) + Mathf.PI;
                bool spoke = Mathf.FloorToInt(angle / (Mathf.PI * 2f / 24f)) % 2 == 0;
                float a = spoke && r <= 1f ? (1f - r) : 0f;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Round(a * 4f) / 4f * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false);
        raysSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return raysSprite;
    }

    private void BuildCards(int[] layout)
    {
        foreach (GameObject old in cards)
            if (old != null) Destroy(old);
        cards.Clear();
        cardGroups.Clear();

        cardTemplate.SetActive(false);
        for (int i = 0; i < layout.Length; i++)
        {
            ShopItemId id = Candidates[layout[i]];
            GameObject card = Instantiate(cardTemplate, strip);
            card.name = "SpinCard" + i;
            card.SetActive(true);
            card.transform.localScale = Vector3.one;
            ((RectTransform)card.transform).anchoredPosition = new Vector2(i * cardStep, 0f);

            Image border = card.transform.Find("Border")?.GetComponent<Image>();
            if (border != null) border.color = FreeSpinMath.IsRare(id) ? rareColor : commonColor;
            Image icon = card.transform.Find("Icon")?.GetComponent<Image>();
            if (icon != null) icon.sprite = IconFor(id);
            TMP_Text label = card.transform.Find("Name")?.GetComponent<TMP_Text>();
            if (label != null) label.text = ItemName(id);

            CanvasGroup group = card.GetComponent<CanvasGroup>();
            if (group == null) group = card.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            cards.Add(card);
            cardGroups.Add(group);
        }
    }

    private Sprite IconFor(ShopItemId id)
    {
        int i = (int)id;
        return icons != null && i < icons.Length ? icons[i] : null;
    }

    private static string ItemName(ShopItemId id)
    {
        string key = "shop.item." + id.ToString().ToLowerInvariant() + ".name";
        return Loc.Get(key);
    }

    private static void PlaySound(ref AudioClip clip, Func<float[]> synth, string clipName)
    {
        if (AudioManager.Instance == null)
            return;

        if (clip == null)
        {
            float[] samples = synth();
            clip = AudioClip.Create(clipName, samples.Length, 1, SfxSynth.SampleRate, false);
            clip.SetData(samples, 0);
        }
        AudioManager.Instance.PlaySFX(clip);
    }

    public void Configure(GameObject spinPanel, RectTransform spinStrip, GameObject template, TMP_Text result, Button next, Image flashImage, Sprite[] itemIcons, float step)
    {
        panel = spinPanel;
        strip = spinStrip;
        cardTemplate = template;
        resultText = result;
        continueButton = next;
        flash = flashImage;
        icons = itemIcons;
        cardStep = step;
    }

    public void ConfigureFeel(RectTransform spinFrame, RectTransform spinViewport, RectTransform top, RectTransform bottom, Image rayImage, RectTransform confettiParent, TMP_Text rare)
    {
        frame = spinFrame;
        viewport = spinViewport;
        markerTop = top;
        markerBottom = bottom;
        rays = rayImage;
        confettiRoot = confettiParent;
        rareText = rare;
        frameRest = frame != null ? frame.anchoredPosition : Vector2.zero;
    }
}
