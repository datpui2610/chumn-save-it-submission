using UnityEngine;

public class SkinApplier : MonoBehaviour
{
    private const string AirplaneName = "AirplaneVisual";

    [SerializeField] private SkinData[] skins;

    public Material LastChumnMaterial { get; private set; }
    public Material LastShipMaterial { get; private set; }
    public RuntimeAnimatorController LastChumnController { get; private set; }
    public Sprite LastShipSprite { get; private set; }

    public static bool UsesArt(SkinSettings skin)
    {
        if (skin == null || skin.isDefault)
            return false;

        return skin.target == SkinTarget.Chumn ? skin.chumnController != null : skin.shipSprite != null;
    }

    private void Start()
    {
        Apply();
    }

    public void Configure(SkinData[] list)
    {
        skins = list;
    }

    public void Apply()
    {
        SkinSettings[] all = GetSettings();

        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
        SkinSettings chumnSkin = SkinManager.GetEquipped(SkinTarget.Chumn, all);
        LastChumnController = null;
        LastChumnMaterial = null;
        if (UsesArt(chumnSkin))
        {
            if (player != null && player.playerAnimator != null)
            {
                player.playerAnimator.runtimeAnimatorController = chumnSkin.chumnController;
                LastChumnController = chumnSkin.chumnController;
            }
        }
        else
        {
            LastChumnMaterial = SkinMaterials.GetMaterial(chumnSkin);
            if (player != null && player.playerVisual != null && LastChumnMaterial != null)
                player.playerVisual.sharedMaterial = LastChumnMaterial;
        }

        GameObject airplane = GameObject.Find(AirplaneName);
        SpriteRenderer ship = airplane != null ? airplane.GetComponent<SpriteRenderer>() : null;
        SkinSettings shipSkin = SkinManager.GetEquipped(SkinTarget.Ship, all);
        LastShipSprite = null;
        LastShipMaterial = null;
        if (UsesArt(shipSkin))
        {
            if (ship != null)
            {
                ship.sprite = shipSkin.shipSprite;
                LastShipSprite = shipSkin.shipSprite;
            }
        }
        else
        {
            LastShipMaterial = SkinMaterials.GetMaterial(shipSkin);
            if (ship != null && LastShipMaterial != null)
                ship.sharedMaterial = LastShipMaterial;
        }

        if (airplane != null)
        {
            SkinPerkRunner perks = GetComponent<SkinPerkRunner>();
            if (perks == null)
                perks = gameObject.AddComponent<SkinPerkRunner>();
            perks.Configure(chumnSkin, shipSkin);
        }
    }

    private SkinSettings[] GetSettings()
    {
        if (skins == null)
            return new SkinSettings[0];

        var result = new System.Collections.Generic.List<SkinSettings>();
        foreach (SkinData skin in skins)
        {
            if (skin != null)
                result.Add(skin.Settings);
        }

        return result.ToArray();
    }
}
