using System.Collections.Generic;
using UnityEngine;

public enum RunPowerupType
{
    DoubleJump,
    Shield,
    Boost,
    Coin
}

/// <summary>Builds crisp, high-contrast pickup icons at runtime without external art dependencies.</summary>
public static class PowerupIconFactory
{
    private const int Size = 64;
    private static readonly Dictionary<RunPowerupType, Sprite> Icons = new Dictionary<RunPowerupType, Sprite>();
    private static readonly Color32 DarkEdge = new Color32(12, 29, 55, 255);
    private static readonly Color32 White = new Color32(244, 252, 255, 255);

    public static Sprite Get(RunPowerupType type)
    {
        Sprite cached;
        if (Icons.TryGetValue(type, out cached))
            return cached;

        Color32[] pixels = new Color32[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(0, 0, 0, 0);

        switch (type)
        {
            case RunPowerupType.DoubleJump:
                // A clear upward jump arrow with two short takeoff trails.
                DrawPolygon(pixels,
                    new[] { new Vector2(32, 60), new Vector2(11, 36), new Vector2(24, 36), new Vector2(24, 8), new Vector2(40, 8), new Vector2(40, 36), new Vector2(53, 36) },
                    new Color32(31, 208, 235, 255), White, 3f);
                DrawLine(pixels, new Vector2(8, 17), new Vector2(17, 22), White, 3f);
                DrawLine(pixels, new Vector2(56, 17), new Vector2(47, 22), White, 3f);
                break;

            case RunPowerupType.Shield:
                DrawPolygon(pixels,
                    new[] { new Vector2(32, 60), new Vector2(55, 49), new Vector2(51, 23), new Vector2(32, 7), new Vector2(13, 23), new Vector2(9, 49) },
                    new Color32(44, 132, 235, 255), White, 4f);
                DrawLine(pixels, new Vector2(20, 33), new Vector2(29, 24), White, 5f);
                DrawLine(pixels, new Vector2(29, 24), new Vector2(44, 41), White, 5f);
                break;

            case RunPowerupType.Boost:
                // Orange flame with a bright inner core, distinct from the lightning dash effect.
                DrawPolygon(pixels,
                    new[] { new Vector2(32, 61), new Vector2(20, 54), new Vector2(13, 44), new Vector2(14, 36), new Vector2(20, 28), new Vector2(22, 17), new Vector2(29, 25), new Vector2(32, 7), new Vector2(40, 20), new Vector2(44, 31), new Vector2(51, 39), new Vector2(50, 47), new Vector2(43, 56) },
                    new Color32(246, 104, 28, 255), White, 3f);
                DrawPolygon(pixels,
                    new[] { new Vector2(32, 49), new Vector2(25, 43), new Vector2(26, 36), new Vector2(31, 31), new Vector2(33, 25), new Vector2(39, 36), new Vector2(40, 42) },
                    new Color32(255, 221, 92, 255), new Color32(255, 221, 92, 255), 1f);
                break;

            case RunPowerupType.Coin:
                DrawCircle(pixels, 32, 32, 29, DarkEdge);
                DrawCircle(pixels, 32, 32, 23, new Color32(255, 183, 28, 255));
                DrawCircle(pixels, 32, 32, 17, new Color32(255, 211, 73, 255));
                DrawLine(pixels, new Vector2(32, 18), new Vector2(32, 46), White, 4f);
                DrawLine(pixels, new Vector2(25, 23), new Vector2(39, 23), White, 3f);
                DrawLine(pixels, new Vector2(25, 41), new Vector2(39, 41), White, 3f);
                break;
        }

        if (type != RunPowerupType.Coin)
            AddDarkEdge(pixels);

        Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.name = "JumpDash " + type + " Pickup Icon";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.hideFlags = HideFlags.DontSave;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        sprite.name = "JumpDash " + type + " Pickup Icon";
        sprite.hideFlags = HideFlags.DontSave;
        Icons[type] = sprite;
        return sprite;
    }

    private static void AddDarkEdge(Color32[] pixels)
    {
        // Bake a two-pixel keyline once so items remain readable against snow and sky.
        var original = (Color32[])pixels.Clone();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int index = y * Size + x;
            if (original[index].a == 0 && HasNearbyColor(original, x, y))
                pixels[index] = DarkEdge;
        }
    }

    private static bool HasNearbyColor(Color32[] original, int x, int y)
    {
        for (int dy = -2; dy <= 2; dy++)
        for (int dx = -2; dx <= 2; dx++)
        {
            int sx = x + dx;
            int sy = y + dy;
            if (dx * dx + dy * dy <= 4 && (uint)sx < Size && (uint)sy < Size &&
                original[sy * Size + sx].a > 0)
                return true;
        }
        return false;
    }

    private static void DrawCircle(Color32[] pixels, int centerX, int centerY, int radius, Color32 fill)
    {
        int radiusSquared = radius * radius;
        for (int y = Mathf.Max(0, centerY - radius); y <= Mathf.Min(Size - 1, centerY + radius); y++)
        {
            for (int x = Mathf.Max(0, centerX - radius); x <= Mathf.Min(Size - 1, centerX + radius); x++)
            {
                int dx = x - centerX;
                int dy = y - centerY;
                if (dx * dx + dy * dy <= radiusSquared)
                    pixels[y * Size + x] = fill;
            }
        }
    }

    private static void DrawPolygon(Color32[] pixels, Vector2[] points, Color32 fill, Color32 outline, float outlineWidth)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (InsidePolygon(new Vector2(x + 0.5f, y + 0.5f), points))
                    pixels[y * Size + x] = fill;
            }
        }

        for (int i = 0; i < points.Length; i++)
            DrawLine(pixels, points[i], points[(i + 1) % points.Length], outline, outlineWidth);
    }

    private static bool InsidePolygon(Vector2 point, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[j];
            bool crosses = ((a.y > point.y) != (b.y > point.y)) &&
                (point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x);
            if (crosses)
                inside = !inside;
        }
        return inside;
    }

    private static void DrawLine(Color32[] pixels, Vector2 from, Vector2 to, Color32 color, float width)
    {
        float radius = width * 0.5f;
        int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - radius));
        int maxX = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + radius));
        int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - radius));
        int maxY = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + radius));
        Vector2 segment = to - from;
        float lengthSquared = segment.sqrMagnitude;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
                float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, segment) / lengthSquared) : 0f;
                if ((point - (from + segment * t)).sqrMagnitude <= radius * radius)
                    pixels[y * Size + x] = color;
            }
        }
    }
}
