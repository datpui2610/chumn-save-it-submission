using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    public const float FadeDuration = 0.3f;

    private const int SortingOrder = 1000;

    public static bool IsBusy { get; private set; }

    public static float GetFadeOutAlpha(float elapsed)
    {
        return Mathf.Clamp01(elapsed / FadeDuration);
    }

    public static float GetFadeInAlpha(float elapsed)
    {
        return 1f - Mathf.Clamp01(elapsed / FadeDuration);
    }

    public static void LoadScene(string sceneName)
    {
        if (IsBusy)
            return;

        IsBusy = true;

        var go = new GameObject("SceneFader", typeof(RectTransform));
        DontDestroyOnLoad(go);

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        go.AddComponent<GraphicRaycaster>();

        Image image = go.AddComponent<Image>();
        image.color = Color.black;

        CanvasGroup group = go.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = true;

        SceneFader fader = go.AddComponent<SceneFader>();
        fader.StartCoroutine(fader.Run(sceneName, group));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsBusy = false;
    }

    private IEnumerator Run(string sceneName, CanvasGroup group)
    {
        for (float elapsed = 0f; elapsed < FadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            group.alpha = GetFadeOutAlpha(elapsed);
            yield return null;
        }

        group.alpha = 1f;

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
        yield return null;

        for (float elapsed = 0f; elapsed < FadeDuration; elapsed += Time.unscaledDeltaTime)
        {
            group.alpha = GetFadeInAlpha(elapsed);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        IsBusy = false;
    }
}
