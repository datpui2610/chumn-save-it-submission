using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroDirector : MonoBehaviour
{
    private const string GameSceneName = "Game";

    [Header("Story")]
    [SerializeField] private IntroBeat[] beats;
    [SerializeField] private float charactersPerSecond = 30f;

    [Header("Text")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text nextLabel;

    [Header("Buttons")]
    [SerializeField] private Button prevButton;
    [SerializeField] private Button nextButton;

    [Header("Panel")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private Image illustration;
    [SerializeField] private RectTransform effectsLayer;
    [SerializeField] private Image panelFade;
    [SerializeField] private Image screenFade;

    [Header("Sprites")]
    [SerializeField] private Sprite[] meteorSprites;
    [SerializeField] private Sprite shipSprite;
    [SerializeField] private Sprite chumnSwordSprite;
    [SerializeField] private Sprite chumnReadySprite;

    private const float ShipWidth = 1100f;
    private const float SmallShipWidth = 500f;
    private const float SlashShipWidth = 1200f;
    private const float PrevLockedAlpha = 0.4f;
    private static readonly Vector2 SlashShipPosition = new Vector2(0f, -150f);
    private const float CloseShipWidth = 3800f;
    private static readonly Vector2 CloseChumnFeet = new Vector2(-380f, -290f);
    private const float CloseShipBackX = 0.03f;
    private const float ShipBobAmount = 4f;
    private const float ShipBobSpeed = 8f;

    private static readonly Vector2 ShieldCenter = new Vector2(0f, -100f);
    private static readonly Vector2 ShieldRadii = new Vector2(702f, 290f);
    private static readonly Vector2 ShieldSize = new Vector2(1428f, 604f);
    private const float ShieldMeteorSpeed = 1400f;
    private static readonly Color ShieldColor = new Color(0.75f, 0.95f, 1f, 0.6f);
    private static readonly Color BurstColor = new Color(1f, 0.85f, 0.5f, 1f);

    private const float GameShipScale = 2.66f;
    private const float GamePlayerScale = 2f;
    private const float GameSlashSize = 3f;

    private const float ShipBackX = 0.15f;
    private const float ShipBackY = 0.073f;

    private static readonly Color MissingImageColor = new Color(0.08f, 0.08f, 0.12f, 1f);
    private static readonly Color SlashColor = new Color(0.75f, 0.95f, 1f, 1f);
    private static readonly Color FlashColor = new Color(1f, 0.6f, 0.1f, 0f);
    private static readonly Color StarColor = new Color(1f, 1f, 1f, 0.8f);

    private IntroSequence sequence;
    private bool isLeaving;

    private AspectRatioFitter illustrationFitter;
    private Vector2 panelBasePosition;
    private float shakeTimer;
    private float shakeAmplitude;
    private float shieldGlow;

    private static Sprite shieldSprite;
    private static Sprite burstSprite;

    private readonly List<Coroutine> beatEffects = new List<Coroutine>();

    private void Start()
    {
        Time.timeScale = 1f;

        if (panel != null)
        {
            panelBasePosition = panel.anchoredPosition;
        }

        if (illustration != null)
        {
            illustrationFitter = illustration.GetComponent<AspectRatioFitter>();
        }

        if (titleText != null) titleText.text = IntroStory.LocalTitle;
        if (hintText != null) hintText.text = IntroStory.LocalHint;
        if (prevButton != null)
        {
            TMP_Text prevLabel = prevButton.GetComponentInChildren<TMP_Text>(true);
            if (prevLabel != null) prevLabel.text = IntroStory.LocalPrev;
        }

        if (prevButton != null) prevButton.onClick.AddListener(OnPrevClicked);
        if (nextButton != null) nextButton.onClick.AddListener(OnNextClicked);

        SetAlpha(screenFade, 0f);
        SetAlpha(panelFade, 1f);

        beats = IntroStory.Localize(beats);
        sequence = new IntroSequence(beats, charactersPerSecond);
        sequence.OnBeatStarted += HandleBeatStarted;
        sequence.OnFinished += HandleFinished;
        sequence.Begin();
    }

    private void Update()
    {
        if (sequence == null || isLeaving)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Skip();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.RightArrow))
        {
            sequence.Advance();
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            sequence.Back();
        }

        if (isLeaving)
            return;

        sequence.Tick(Time.deltaTime);

        if (captionText != null)
        {
            captionText.maxVisibleCharacters = sequence.VisibleCharacters;
        }

        UpdateButtons();
        UpdateShake(Time.deltaTime);
    }

    private void UpdateButtons()
    {
        if (prevButton != null)
        {
            prevButton.interactable = sequence.CanGoBack;

            CanvasGroup prevGroup = prevButton.GetComponent<CanvasGroup>();
            if (prevGroup != null) prevGroup.alpha = sequence.CanGoBack ? 1f : PrevLockedAlpha;
        }

        if (nextLabel != null)
        {
            nextLabel.text = sequence.IsLastBeat ? IntroStory.LocalStart : IntroStory.LocalNext;
        }
    }

    private void UpdateShake(float dt)
    {
        if (panel == null)
            return;

        if (shakeTimer > 0f)
        {
            shakeTimer -= dt;
            panel.anchoredPosition = panelBasePosition + Random.insideUnitCircle * shakeAmplitude;
        }
        else
        {
            panel.anchoredPosition = panelBasePosition;
        }
    }

    public void Skip()
    {
        if (sequence != null)
        {
            sequence.Skip();
        }
    }

    private void OnNextClicked()
    {
        ClearUISelection();
        sequence?.Advance();
    }

    private void OnPrevClicked()
    {
        ClearUISelection();
        sequence?.Back();
    }

    private static void ClearUISelection()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void HandleFinished()
    {
        if (isLeaving)
            return;

        isLeaving = true;
        IntroState.MarkSeen();

        if (hintText != null)
        {
            hintText.enabled = false;
        }

        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        float start = screenFade != null ? screenFade.color.a : 0f;
        yield return FadeImage(screenFade, start, 1f, 0.6f);

        SceneManager.LoadScene(GameSceneName);
    }

    private void HandleBeatStarted(int index)
    {
        StopBeatEffects();

        IntroBeat beat = beats[index];

        if (captionText != null)
        {
            captionText.text = beat.Text;
            captionText.maxVisibleCharacters = 0;
        }

        SetIllustration(beat.Image);

        RunEffect(FadeImage(panelFade, 1f, 0f, index == 0 ? 1.5f : 0.25f));

        switch (beat.Action)
        {
            case IntroAction.ZoomFromBlack:
                RunEffect(ScaleIllustration(1f, 1.08f, 6f));
                break;

            case IntroAction.PanWithStars:
                RunEffect(PanWithStars());
                break;

            case IntroAction.MeteorsPass:
                RunEffect(MeteorsPass());
                break;

            case IntroAction.ZoomPunchSlash:
                RunEffect(ZoomPunchSlash());
                break;

            case IntroAction.BigMeteorExplosion:
                RunEffect(BigMeteorExplosion());
                break;
        }
    }

    private void RunEffect(IEnumerator routine)
    {
        beatEffects.Add(StartCoroutine(routine));
    }

    private void StopBeatEffects()
    {
        foreach (Coroutine effect in beatEffects)
        {
            if (effect != null)
            {
                StopCoroutine(effect);
            }
        }
        beatEffects.Clear();

        if (effectsLayer != null)
        {
            for (int i = effectsLayer.childCount - 1; i >= 0; i--)
            {
                Destroy(effectsLayer.GetChild(i).gameObject);
            }
        }

        if (illustration != null)
        {
            illustration.rectTransform.localScale = Vector3.one;
            illustration.rectTransform.anchoredPosition = Vector2.zero;
        }

        shakeTimer = 0f;
    }

    private void SetIllustration(Sprite sprite)
    {
        if (illustration == null)
            return;

        illustration.sprite = sprite;
        illustration.color = sprite != null ? Color.white : MissingImageColor;

        if (illustrationFitter != null)
        {
            illustrationFitter.aspectRatio = sprite != null
                ? sprite.rect.width / sprite.rect.height
                : 16f / 9f;
        }
    }

    private IEnumerator PanWithStars()
    {
        RunEffect(ScaleIllustration(1.12f, 1.12f, 0.01f));
        RunEffect(MoveIllustration(new Vector2(60f, 0f), new Vector2(-60f, 0f), 6f));
        RunEffect(StarStreaks());

        RectTransform ship = CreateSpriteImage("Ship", shipSprite, ShipWidth);
        if (ship != null)
        {
            yield return MoveRect(ship, new Vector2(1300f, 0f), Vector2.zero, 2f, EaseOut);
            RunEffect(Bob(ship, Vector2.zero));
        }
    }

    private IEnumerator StarStreaks()
    {
        while (true)
        {
            RectTransform star = CreateImage("Star", null, new Vector2(80f, 4f), StarColor);
            star.anchoredPosition = new Vector2(-760f, Random.Range(-380f, 380f));
            RunEffect(FlyStar(star));

            yield return new WaitForSeconds(0.15f);
        }
    }

    private IEnumerator FlyStar(RectTransform star)
    {
        while (star != null && star.anchoredPosition.x < 760f)
        {
            star.anchoredPosition += new Vector2(2400f * Time.deltaTime, 0f);
            yield return null;
        }

        if (star != null)
        {
            Destroy(star.gameObject);
        }
    }

    private IEnumerator MeteorsPass()
    {
        if (illustration != null)
        {
            illustration.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }

        RectTransform ship = CreateSpriteImage("Ship", shipSprite, SmallShipWidth);
        if (ship != null)
        {
            Vector2 shipPosition = new Vector2(420f, -250f);
            ship.anchoredPosition = shipPosition;
            RunEffect(Bob(ship, shipPosition));
        }

        Shake(12f, 0.5f);

        for (int i = 0; i < 4; i++)
        {
            Sprite sprite = RandomMeteorSprite();
            if (sprite != null)
            {
                RectTransform meteor = CreateImage("Meteor", sprite, sprite.rect.size * 1.5f, Color.white);
                meteor.localScale = new Vector3(-1f, 1f, 1f);
                Vector2 from = new Vector2(-820f, Random.Range(300f, 460f));
                Vector2 to = new Vector2(820f, Random.Range(-240f, -100f));
                RunEffect(MoveRect(meteor, from, to, 1f, Linear));
            }

            yield return new WaitForSeconds(0.35f);
        }
    }

    private IEnumerator ShieldBlocksMeteors()
    {
        RectTransform shield = CreateImage("Shield", GetShieldSprite(), ShieldSize, ShieldColor);
        shield.GetComponent<Image>().preserveAspect = false;
        RunEffect(Bob(shield, ShieldCenter));
        RunEffect(ShieldPulse(shield));

        yield return new WaitForSeconds(0.3f);

        for (int i = 0; i < 4; i++)
        {
            Sprite sprite = RandomMeteorSprite();
            if (sprite != null)
            {
                RectTransform meteor = CreateImage("Meteor", sprite, sprite.rect.size * 1.5f, Color.white);
                Vector2 from = new Vector2(820f, Random.Range(300f, 460f));
                Vector2 target = new Vector2(Random.Range(-300f, 300f), SlashShipPosition.y);
                RunEffect(MeteorHitsShield(meteor, from, target));
            }

            yield return new WaitForSeconds(0.35f);
        }
    }

    private IEnumerator ShieldPulse(RectTransform shield)
    {
        Image image = shield.GetComponent<Image>();
        shieldGlow = 0f;

        for (float t = 0f; shield != null; t += Time.deltaTime)
        {
            float pop = EaseOut(Mathf.Clamp01(t / 0.3f));
            shield.localScale = Vector3.one * (pop + shieldGlow * 0.08f);
            SetAlpha(image, Mathf.Clamp01(ShieldColor.a + Mathf.Sin(t * 6f) * 0.15f + shieldGlow));

            shieldGlow = Mathf.Max(0f, shieldGlow - Time.deltaTime * 3f);
            yield return null;
        }
    }

    private IEnumerator MeteorHitsShield(RectTransform meteor, Vector2 from, Vector2 target)
    {
        Vector2 headOffset = new Vector2(-meteor.sizeDelta.x * 0.22f, -meteor.sizeDelta.y * 0.32f);
        Vector2 velocity = (target - from).normalized * ShieldMeteorSpeed;

        meteor.anchoredPosition = from;

        while (meteor != null)
        {
            Vector2 head = meteor.anchoredPosition + headOffset;

            if (EllipseShape.IsInside(head, ShieldCenter, ShieldRadii))
            {
                Destroy(meteor.gameObject);
                RunEffect(Burst(head));
                shieldGlow = 0.6f;
                Shake(10f, 0.25f);
                yield break;
            }

            if (meteor.anchoredPosition.x < -900f || meteor.anchoredPosition.y < -600f)
            {
                Destroy(meteor.gameObject);
                yield break;
            }

            meteor.anchoredPosition += velocity * Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator Burst(Vector2 position)
    {
        const float duration = 0.35f;

        RectTransform burst = CreateImage("Burst", GetBurstSprite(), new Vector2(60f, 60f), BurstColor);
        burst.anchoredPosition = position;
        Image image = burst.GetComponent<Image>();

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            burst.sizeDelta = Vector2.one * Mathf.Lerp(60f, 260f, EaseOut(k));
            SetAlpha(image, 1f - k);
            yield return null;
        }

        Destroy(burst.gameObject);
    }

    private IEnumerator ZoomPunchSlash()
    {
        Vector2 shipPosition = SlashShipPosition;
        RectTransform ship = CreateSpriteImage("Ship", shipSprite, SlashShipWidth);
        if (ship != null)
        {
            ship.anchoredPosition = shipPosition;
            RunEffect(Bob(ship, shipPosition));
        }

        RunEffect(ZoomPunch());

        Vector2 landing = shipPosition + ShipBackOffset(SlashShipWidth);
        float pixelsPerUnit = PixelsPerGameUnit(SlashShipWidth);
        float chumnHeight = GameCharacterHeight(chumnSwordSprite, pixelsPerUnit);
        RectTransform chumn = CreateStandingImage("Chumn", chumnSwordSprite, chumnHeight);
        if (chumn != null)
        {
            yield return MoveRect(chumn, landing + new Vector2(0f, 600f), landing, 0.6f, EaseIn);
            RunEffect(Bob(chumn, landing));
            yield return Squash(chumn, 0.15f);
        }

        yield return new WaitForSeconds(0.15f);

        float slashSize = GameSlashSize * pixelsPerUnit;
        RectTransform slash = CreateImage("Slash", SlashEffect.CrescentSprite, new Vector2(slashSize, slashSize), SlashColor);
        slash.anchoredPosition = landing + new Vector2(chumnHeight * 0.6f, chumnHeight * 0.55f);

        RunEffect(ShieldBlocksMeteors());
        yield return SweepSlash(slash, 0.25f);
    }

    private IEnumerator ZoomPunch()
    {
        yield return ScaleIllustration(1.25f, 1f, 0.25f, EaseOut);
        yield return ScaleIllustration(1f, 1.04f, 6f);
    }

    private IEnumerator BigMeteorExplosion()
    {
        RunEffect(ScaleIllustration(1f, 1.1f, 6f));

        RectTransform ship = CreateSpriteImage("Ship", shipSprite, CloseShipWidth);
        if (ship != null)
        {
            ship.anchoredPosition = CloseChumnFeet - ShipBackOffset(CloseShipWidth, CloseShipBackX);
        }

        float chumnHeight = GameCharacterHeight(chumnReadySprite, PixelsPerGameUnit(CloseShipWidth));
        RectTransform chumn = CreateStandingImage("Chumn", chumnReadySprite, chumnHeight);
        if (chumn != null)
        {
            RunEffect(MoveRect(chumn, CloseChumnFeet, CloseChumnFeet + new Vector2(-30f, 0f), 0.2f, EaseOut));
        }

        Shake(20f, 1.5f);
        yield return FlashPanel(3);
    }

    private IEnumerator FlashPanel(int times)
    {
        RectTransform flash = CreateImage("Flash", null, Vector2.zero, FlashColor);
        flash.anchorMin = Vector2.zero;
        flash.anchorMax = Vector2.one;
        flash.offsetMin = Vector2.zero;
        flash.offsetMax = Vector2.zero;
        Image image = flash.GetComponent<Image>();

        for (int i = 0; i < times; i++)
        {
            yield return FadeImage(image, 0f, 0.5f, 0.12f);
            yield return FadeImage(image, 0.5f, 0f, 0.18f);
        }
    }

    private static float Linear(float t) => t;
    private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    private static float EaseIn(float t) => t * t;

    private IEnumerator MoveRect(RectTransform rect, Vector2 from, Vector2 to, float duration, System.Func<float, float> ease)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (rect == null)
                yield break;

            rect.anchoredPosition = Vector2.LerpUnclamped(from, to, ease(t / duration));
            yield return null;
        }

        if (rect != null)
        {
            rect.anchoredPosition = to;
        }
    }

    private IEnumerator ScaleIllustration(float from, float to, float duration)
    {
        return ScaleIllustration(from, to, duration, Linear);
    }

    private IEnumerator ScaleIllustration(float from, float to, float duration, System.Func<float, float> ease)
    {
        if (illustration == null)
            yield break;

        RectTransform rect = illustration.rectTransform;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            rect.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, ease(t / duration));
            yield return null;
        }

        rect.localScale = Vector3.one * to;
    }

    private IEnumerator MoveIllustration(Vector2 from, Vector2 to, float duration)
    {
        if (illustration == null)
            yield break;

        yield return MoveRect(illustration.rectTransform, from, to, duration, Linear);
    }

    private IEnumerator Bob(RectTransform rect, Vector2 basePosition)
    {
        while (rect != null)
        {
            rect.anchoredPosition = basePosition + new Vector2(0f, Mathf.Sin(Time.time * ShipBobSpeed) * ShipBobAmount);
            yield return null;
        }
    }

    private IEnumerator Squash(RectTransform rect, float duration)
    {
        Vector3 squashed = new Vector3(1.25f, 0.8f, 1f);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (rect == null)
                yield break;

            rect.localScale = Vector3.Lerp(squashed, Vector3.one, t / duration);
            yield return null;
        }

        if (rect != null)
        {
            rect.localScale = Vector3.one;
        }
    }

    private IEnumerator SweepSlash(RectTransform slash, float duration)
    {
        Image image = slash.GetComponent<Image>();
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float k = t / duration;
            slash.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-40f, 40f, k));
            SetAlpha(image, 1f - k);
            yield return null;
        }

        Destroy(slash.gameObject);
    }

    private IEnumerator FadeImage(Image image, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetAlpha(image, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }

        SetAlpha(image, to);
    }

    private void Shake(float amplitude, float duration)
    {
        shakeAmplitude = amplitude;
        shakeTimer = duration;
    }

    private RectTransform CreateSpriteImage(string name, Sprite sprite, float width, float height = 0f)
    {
        if (sprite == null)
            return null;

        float aspect = sprite.rect.width / sprite.rect.height;
        Vector2 size = width > 0f
            ? new Vector2(width, width / aspect)
            : new Vector2(height * aspect, height);

        return CreateImage(name, sprite, size, Color.white);
    }

    private RectTransform CreateStandingImage(string name, Sprite sprite, float height)
    {
        RectTransform rect = CreateSpriteImage(name, sprite, 0f, height);
        if (rect != null)
        {
            rect.pivot = new Vector2(0.5f, 0f);
        }

        return rect;
    }

    private Vector2 ShipBackOffset(float shipWidth, float backX = ShipBackX)
    {
        if (shipSprite == null)
            return Vector2.zero;

        float shipHeight = shipWidth * shipSprite.rect.height / shipSprite.rect.width;
        return new Vector2(shipWidth * backX, shipHeight * ShipBackY);
    }

    private float PixelsPerGameUnit(float shipWidth)
    {
        if (shipSprite == null)
            return 0f;

        float shipUnits = shipSprite.rect.width / shipSprite.pixelsPerUnit * GameShipScale;
        return shipWidth / shipUnits;
    }

    private static float GameCharacterHeight(Sprite sprite, float pixelsPerUnit)
    {
        if (sprite == null)
            return 0f;

        return sprite.rect.height / sprite.pixelsPerUnit * GamePlayerScale * pixelsPerUnit;
    }

    private RectTransform CreateImage(string name, Sprite sprite, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(effectsLayer, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = sprite != null;
        image.raycastTarget = false;

        return rect;
    }

    private static Sprite GetShieldSprite()
    {
        if (shieldSprite == null)
        {
            shieldSprite = EllipseShape.CreateRingSprite(357, 151, 3f, 0.18f);
        }

        return shieldSprite;
    }

    private static Sprite GetBurstSprite()
    {
        if (burstSprite == null)
        {
            burstSprite = EllipseShape.CreateRingSprite(64, 64, 6f, 0.5f);
        }

        return burstSprite;
    }

    private Sprite RandomMeteorSprite()
    {
        if (meteorSprites == null || meteorSprites.Length == 0)
            return null;

        return meteorSprites[Random.Range(0, meteorSprites.Length)];
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null)
            return;

        Color c = graphic.color;
        c.a = alpha;
        graphic.color = c;
    }
}
