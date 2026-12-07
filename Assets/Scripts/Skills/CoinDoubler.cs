using UnityEngine;

public class CoinDoubler : MonoBehaviour
{
    public const float Duration = 10f;

    public static CoinDoubler Instance { get; private set; }

    public float Remaining { get; private set; }
    public bool IsActive => Remaining > 0f;
    public float Factor => IsActive ? 2f : 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (Remaining > 0f)
        {
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
        }
    }

    public void Activate()
    {
        Remaining = Duration;
    }
}
