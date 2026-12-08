using UnityEngine;

/// <summary>Shows each pickup's icon inside a matching colored ice-bloom burst.</summary>
public static class DoubleJumpPickupBurst
{
    private const string SpriteResourcePath = "JumpDashUI/fx_doublejump_pickup";

    public static void Play(RunPowerupType type, Sprite icon, Vector3 position, SpriteRenderer source)
    {
        int sortingLayer = source != null ? source.sortingLayerID : 0;
        int sortingOrder = source != null ? source.sortingOrder + 12 : 20;
        float worldScale = source != null
            ? Mathf.Clamp(Mathf.Max(source.bounds.size.x, source.bounds.size.y) * 0.72f, 0.55f, 0.95f)
            : 0.7f;
        bool isCoin = type == RunPowerupType.Coin;
        if (isCoin) worldScale *= 0.55f;
        Color tint = GetTint(type);

        SpriteAssetBurst.SpawnResource(
            SpriteResourcePath,
            type + "PickupBurst",
            position,
            worldScale,
            sortingLayer,
            sortingOrder,
            isCoin ? 0.22f : 0.62f,
            0.28f,
            1.65f,
            18f,
            icon,
            tint);
    }

    private static Color GetTint(RunPowerupType type)
    {
        switch (type)
        {
            case RunPowerupType.Shield: return new Color(0.34f, 0.73f, 1f, 1f);
            case RunPowerupType.Boost: return new Color(1f, 0.58f, 0.2f, 1f);
            case RunPowerupType.Coin: return new Color(1f, 0.78f, 0.18f, 1f);
            default: return new Color(0.34f, 0.9f, 1f, 1f);
        }
    }
}