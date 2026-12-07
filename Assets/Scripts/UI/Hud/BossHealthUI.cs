using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BossHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MeteorSpawner meteorSpawner;

    [Header("UI")]
    [SerializeField] private GameObject barRoot;
    [SerializeField] private Image hpFill;
    [SerializeField] private TMP_Text hpText;

    [Header("Style (tool Style HUD gán, để trống được)")]
    [SerializeField] private HealthBarTrail damageTrail;
    [SerializeField] private TMP_Text nameText;

    private MeteorHealth boss;
    private float introElapsed = HealthBarStyle.IntroDuration;

    private void Awake()
    {
        if (meteorSpawner == null)
        {
            meteorSpawner =
                FindAnyObjectByType<MeteorSpawner>();
        }
    }

    private void OnEnable()
    {
        if (meteorSpawner != null)
        {
            meteorSpawner.OnBossSpawned +=
                HandleBossSpawned;
        }
    }

    private void OnDisable()
    {
        if (meteorSpawner != null)
        {
            meteorSpawner.OnBossSpawned -=
                HandleBossSpawned;
        }
    }

    private void Start()
    {
        if (boss == null &&
            barRoot != null)
        {
            barRoot.SetActive(false);
        }
    }

    private void Update()
    {
        UpdateBar();
    }

    private void HandleBossSpawned(MeteorHealth newBoss)
    {
        boss =
            newBoss;

        if (barRoot != null)
        {
            barRoot.SetActive(true);
        }

        introElapsed = 0f;

        if (damageTrail != null)
        {
            damageTrail.Snap(1f);
        }

        UpdateBar();
    }

    private void UpdateBar()
    {
        if (boss == null)
        {
            boss = null;

            if (barRoot != null &&
                barRoot.activeSelf)
            {
                barRoot.SetActive(false);
            }

            return;
        }

        int currentHP =
            boss.CurrentHealth;

        int maxHP =
            Mathf.Max(
                boss.maxHealth,
                1
            );

        float ratio =
            Mathf.Clamp01(
                (float)currentHP / maxHP
            );

        if (hpFill != null)
        {
            hpFill.fillAmount =
                ratio;
        }

        if (damageTrail != null)
        {
            damageTrail.SetRatio(ratio);
        }

        if (hpText != null)
        {
            hpText.text =
                FormatHp(currentHP, maxHP, nameText != null);
        }

        if (barRoot != null &&
            introElapsed < HealthBarStyle.IntroDuration)
        {
            introElapsed += Time.unscaledDeltaTime;

            barRoot.transform.localScale =
                new Vector3(HealthBarStyle.GetIntroWidth(introElapsed, HealthBarStyle.IntroDuration), 1f, 1f);
        }
    }

    public static string FormatHp(int currentHP, int maxHP, bool hasNameLabel)
    {
        string numbers = currentHP + " / " + maxHP;
        return hasNameLabel ? numbers : Loc.Get("hud.boss") + "  " + numbers;
    }
}
