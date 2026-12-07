using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        Playing,
        GameOver
    }

    [Header("Game State")]
    public GameState currentState =
        GameState.Playing;

    [Header("References")]
    public WaveManager waveManager;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;

    [Header("Game Over SFX")]
    public AudioClip gameOverSFX;

    public bool IsGameOver =>
        currentState ==
        GameState.GameOver;

    private void Awake()
    {
        if (waveManager == null)
        {
            waveManager =
                FindAnyObjectByType<WaveManager>();
        }

        HighScore.BeginRun();

        if (waveManager != null)
        {
            waveManager.OnWaveStarted +=
                ReportWave;

            waveManager.OnWaveCleared +=
                AwardWaveStars;
        }
    }

    private void OnDestroy()
    {
        if (waveManager != null)
        {
            waveManager.OnWaveStarted -= ReportWave;
            waveManager.OnWaveCleared -= AwardWaveStars;
        }
    }

    private void AwardWaveStars(int wave)
    {
        if (waveManager == null || !waveManager.CountsForRecord)
            return;

        StarWallet.Add(StarWallet.GetWaveReward(WaveManager.IsBossWaveNumber(wave, waveManager.BossWaveInterval)));
    }

    private void ReportWave(
        int wave
    )
    {
        if (waveManager != null &&
            !waveManager.CountsForRecord)
        {
            return;
        }

        HighScore.ReportWave(
            wave
        );

        StarWallet.AwardMilestones(
            wave
        );
    }

    private void Start()
    {
        StartGame();
    }

    private void StartGame()
    {
        Time.timeScale = 1f;

        currentState =
            GameState.Playing;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(
                false
            );
        }
    }

    public void GameOver()
    {
        if (IsGameOver)
            return;

        currentState =
            GameState.GameOver;

        if (waveManager != null)
        {
            waveManager.ForgetEndlessCheckpoint();
            waveManager.StopWaves();
        }

        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.StopShake();
        }

        if (gameOverSFX != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(
                    gameOverSFX
                );
            }
            else
            {
                Debug.LogWarning(
                    "⚠️ Không tìm thấy AudioManager!"
                );
            }
        }

        ShopManager shop = FindAnyObjectByType<ShopManager>();
        if (shop != null && shop.IsShopOpen)
        {
            shop.CloseShop();
        }

        PauseManager pause = GetComponent<PauseManager>();
        if (pause == null)
            pause = FindAnyObjectByType<PauseManager>();
        if (pause != null && pause.IsPaused)
        {
            pause.Resume();
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(
                true
            );
        }

        Time.timeScale = 0f;
    }

    public int AdRevivesUsed { get; private set; }

    public int StarRevivesUsed { get; private set; }

    public int StarReviveCost => ReviveRules.GetStarCost(StarRevivesUsed);

    public bool CanReviveWithAd => IsGameOver && ReviveRules.CanReviveWithAd(AdRevivesUsed);

    public bool CanReviveWithStar => IsGameOver && ReviveRules.CanReviveWithStar(StarRevivesUsed, StarWallet.Balance);

    public bool ReviveWithStar()
    {
        if (!CanReviveWithStar || !StarWallet.TrySpend(StarReviveCost))
            return false;

        StarRevivesUsed++;
        Revive();
        return true;
    }

    public bool ReviveAfterAd()
    {
        if (!CanReviveWithAd)
            return false;

        AdRevivesUsed++;
        Revive();
        return true;
    }

    private void Revive()
    {
        foreach (MeteorHealth meteor in FindObjectsByType<MeteorHealth>())
            Destroy(meteor.gameObject);

        PlanetHealth planet = FindAnyObjectByType<PlanetHealth>();
        if (planet != null)
            planet.Revive(ReviveRules.GetReviveHealth(planet.MaxHealth), ReviveRules.InvulnerableSeconds);

        currentState = GameState.Playing;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        Time.timeScale = 1f;

        if (waveManager != null)
            waveManager.ResumeCurrentWave();
    }

    public void RestartGame()
    {
        SceneFader.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    public void QuitToMainMenu()
    {
        SceneFader.LoadScene(
            "MainMenu"
        );
    }

    public bool IsPlaying()
    {
        return currentState ==
               GameState.Playing;
    }
}
