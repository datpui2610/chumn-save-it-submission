using UnityEngine;

public abstract class ActiveSkill : MonoBehaviour
{
    protected float cooldownRemaining;
    protected float cooldownTotal;

    protected abstract ShopItemId ItemId { get; }

    public abstract bool IsActive { get; }

    public bool IsOwned => Level >= 1;
    public float CooldownRemaining => cooldownRemaining;
    public float CooldownTotal => cooldownTotal;

    public float CooldownProgress =>
        cooldownTotal <= 0f ? 1f : 1f - Mathf.Clamp01(cooldownRemaining / cooldownTotal);

    protected int Level =>
        ShopCatalog.Instance != null ? ShopCatalog.Instance.GetLevel(ItemId) : 0;
}
