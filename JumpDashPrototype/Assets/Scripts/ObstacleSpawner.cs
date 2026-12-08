using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Obstacle Prefabs (Small, Tall, Wide)")]
    public GameObject[] obstaclePrefabs;

    private ObstacleVariant[] smallObstacleVariants;
    private ObstacleVariant[] tallObstacleVariants;
    private ObstacleVariant[] wideObstacleVariants;

    private static Material silhouette;
    private readonly List<Vector2> blockedOrigins = new List<Vector2>();
    private PlayerController rider;
    private float patternSpeed = 8f;
    private float gateWidth = 6f;
    private int lastPattern = -1;
    private int patternsSinceGate;

    private const int DashGate = 16;
    private const float DashGateHeight = .64f;
    private const int SmallPair = 29;
    private const int WideThenSmall = 30;
    private const int SmallThenWide = 31;
    private const float JoinedGap = 0.04f;

    private static bool IsJoinedPair(int pattern) =>
        pattern == SmallPair || pattern == WideThenSmall || pattern == SmallThenWide;

    private static float GateWidthAtSpeed(float speed) => speed * .70f + .42f;

    private readonly struct ObstacleVariant
    {
        public readonly Sprite sprite;
        public readonly float groundInset;

        public ObstacleVariant(Sprite sprite, float groundInset)
        {
            this.sprite = sprite;
            this.groundInset = groundInset;
        }
    }

    private void Awake()
    {
        smallObstacleVariants = new[]
        {
            LoadObstacleVariant("obstacle_snow_rockfall", smallVisualGroundInset),
            LoadObstacleVariant("obstacle_frost_stump", .01f)
        };
        tallObstacleVariants = new[]
        {
            LoadObstacleVariant("obstacle_glacier_spires", 0f),
            LoadObstacleVariant("obstacle_slate_pinnacle", .01f)
        };
        wideObstacleVariants = new[]
        {
            LoadObstacleVariant("obstacle_fallen_pine", wideVisualGroundInset),
            LoadObstacleVariant("obstacle_avalanche_ice", .01f)
        };
        silhouette = Resources.Load<Material>("JumpDashUI/obstacle_outline");
    }

    private static ObstacleVariant LoadObstacleVariant(string assetName, float inset)
    {
        string path = "JumpDashUI/ObstacleVariants/" + assetName;
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite == null)
        {
            Sprite[] slices = Resources.LoadAll<Sprite>(path);
            if (slices.Length > 0)
                sprite = slices[0];
        }
        return new ObstacleVariant(sprite, inset);
    }

    [Header("Player Reference")]
    public Transform player;

    [Header("Spawn Position")]
    public float spawnDistanceAhead = 20f;
    public float groundY = -2f;

    [Header("Transparent Sprite Ground Compensation")]
    [Tooltip("Small's artwork has transparent pixels beneath its visible edge; overlap it slightly into the snow.")]
    public float smallVisualGroundInset = 0.17f;
    [Tooltip("Wide's artwork has transparent pixels beneath its visible edge; overlap it slightly into the snow.")]
    public float wideVisualGroundInset = 0.17f;

    [Header("Spawn Timing")]
    public float minSpawnDelay = 2.4f;
    public float maxSpawnDelay = 3.2f;
    [Tooltip("Delay before the first obstacle appears after the title transition.")]
    public float introSpawnDelay = 0.7f;

    [Header("Difficulty Scaling")]
    public float spawnAcceleration = 0.025f;
    public float minimumSpawnDelayFloor = 1.35f;
    public float maximumSpawnDelayFloor = 1.9f;
    public float minimumPatternGap = 11f;

    private float startingMinSpawnDelay;
    private float startingMaxSpawnDelay;
    private float spawnStartTime;
    private float furthestSpawnedObstacleX;
    private bool hasSpawnedPattern;
    private int spawnedPatternCount;
    private bool warnedMissingReferences;
    private float cachedGroundSurfaceY;
    private bool hasGroundSurfaceY;

    private System.Collections.IEnumerator Start()
    {
        while (TitleManager.IsAttractMode)
            yield return null;

        rider = player != null ? player.GetComponent<PlayerController>() : null;
        startingMinSpawnDelay = minSpawnDelay;
        startingMaxSpawnDelay = maxSpawnDelay;
        spawnStartTime = Time.timeSinceLevelLoad;
        Invoke(nameof(SpawnPattern), Mathf.Max(0f, introSpawnDelay));
    }

    private void SpawnPattern()
    {
        if (player == null || obstaclePrefabs == null || obstaclePrefabs.Length == 0)
        {
            if (!warnedMissingReferences)
            {
                Debug.LogWarning("ObstacleSpawner needs a player and at least one obstacle prefab.", this);
                warnedMissingReferences = true;
            }
            return;
        }

        float previewDistance = Mathf.Max(spawnDistanceAhead, SpeedAt(player.position.x + spawnDistanceAhead) * 1.25f);
        float spawnX = player.position.x + previewDistance;
        patternSpeed = SpeedAt(spawnX);
        float elapsedTime = Time.timeSinceLevelLoad - spawnStartTime;
        if (hasSpawnedPattern)
            spawnX = Mathf.Max(spawnX, furthestSpawnedObstacleX +
                Mathf.Max(minimumPatternGap, patternSpeed * PatternRecoverySeconds(elapsedTime)));
        float difficultyReduction = Mathf.Max(0f, spawnAcceleration) * elapsedTime;
        minSpawnDelay = Mathf.Max(minimumSpawnDelayFloor, startingMinSpawnDelay - difficultyReduction);
        maxSpawnDelay = Mathf.Max(maximumSpawnDelayFloor, startingMaxSpawnDelay - difficultyReduction);
        maxSpawnDelay = Mathf.Max(maxSpawnDelay, minSpawnDelay);

        int pattern = SelectPattern(elapsedTime);
        if (pattern == DashGate)
        {
            // The full segment is too wide for one normal jump. An air dash supplies the extra distance.
            gateWidth = GateWidthAtSpeed(SpeedAt(spawnX));
            spawnX += gateWidth * .5f;
        }
        for (int pass = 0; pass < 3; pass++)
        {
            spawnX = AvoidPickupLocations(pattern, spawnX);
            if (pattern != DashGate)
                break;
            gateWidth = GateWidthAtSpeed(SpeedAt(spawnX));
        }
        spawnX = AvoidPickupLocations(pattern, spawnX);
        SpawnPatternByIndex(pattern, spawnX);
        spawnedPatternCount++;
        lastPattern = pattern;
        patternsSinceGate = pattern == DashGate ? 0 : patternsSinceGate + 1;

        float queued = Mathf.Max(0f, furthestSpawnedObstacleX - player.position.x - previewDistance);
        float delay = Mathf.Max(Random.Range(minSpawnDelay, maxSpawnDelay), queued / patternSpeed);
        Invoke(nameof(SpawnPattern), delay);
    }

    private float SpeedAt(float x)
    {
        if (rider == null)
            return patternSpeed;
        float ahead = Mathf.Max(0f, x - player.position.x);
        return Mathf.Min(rider.maxMoveSpeed,
            Mathf.Sqrt(rider.moveSpeed * rider.moveSpeed + 2f * rider.speedIncreaseRate * ahead));
    }

    private static float PatternRecoverySeconds(float elapsed) =>
        Mathf.Lerp(1.05f, .96f, Mathf.InverseLerp(20f, 70f, elapsed));

    private static readonly int[] EarlyPatterns = { 0, 1, 2, 3, 4, 5, SmallPair };
    private static readonly int[] MidPatterns = { 3, 4, 5, 6, 7, 8, 9, 10, 11, 17, 18, 19, 20, 25, 26,
        SmallPair, WideThenSmall, SmallThenWide };
    private static readonly int[] LatePatterns =
    {
        6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28,
        SmallPair, WideThenSmall, SmallThenWide
    };

    private int SelectPattern(float elapsed)
    {
        if (spawnedPatternCount < 4)
            return spawnedPatternCount == 3 ? SmallPair : spawnedPatternCount;
        if (elapsed >= 24f && patternsSinceGate >= (elapsed < 60f ? 4 : 3))
            return DashGate;

        int[] pool = elapsed < 15f ? EarlyPatterns : elapsed < 35f ? MidPatterns : LatePatterns;
        int previousIndex = System.Array.IndexOf(pool, lastPattern);
        if (previousIndex < 0)
            return pool[Random.Range(0, pool.Length)];

        int index = Random.Range(0, pool.Length - 1);
        return pool[index < previousIndex ? index : index + 1];
    }

    // Distances are relative to arrival speed, so the gaps stay readable as the ride accelerates.
    private static readonly (int prefab, float seconds)[][] Patterns =
    {
        new[] { (0, 0f) }, new[] { (1, 0f) }, new[] { (2, 0f) },
        new[] { (0, 0f), (0, 1.26f) },
        new[] { (0, 0f), (1, 1.03f) },
        new[] { (1, 0f), (0, 1.48f) },
        new[] { (0, 0f), (0, 1.01f), (0, 2.31f) },
        new[] { (1, 0f), (0, 1.34f), (1, 2.35f) },
        new[] { (2, 0f), (0, 1.04f) },
        new[] { (0, 0f), (2, 1.37f) },
        new[] { (2, 0f), (2, 1.17f) },
        new[] { (0, 0f), (1, 1.09f), (0, 2.49f) },
        new[] { (1, 0f), (1, 1.06f) },
        new[] { (2, 0f), (1, 1.19f) },
        new[] { (0, 0f), (2, 1.39f), (1, 2.47f) },
        new[] { (1, 0f), (2, 1.12f), (0, 2.47f) },
        new[] { (2, 0f) }, // Dash gate uses the wide prefab.
        new[] { (0, 0f), (2, 1.05f), (0, 2.63f) },
        new[] { (1, 0f), (2, 1.26f) },
        new[] { (2, 0f), (1, 1.08f), (2, 2.48f) },
        new[] { (0, 0f), (0, 1.56f), (1, 2.63f) },
        new[] { (2, 0f), (0, 1f), (1, 2.36f), (0, 3.43f) },
        new[] { (1, 0f), (1, 1.06f), (0, 2.12f), (2, 3.66f) },
        new[] { (2, 0f), (1, 1.4f), (0, 2.43f), (2, 3.54f) },
        new[] { (0, 0f), (2, 1.07f), (2, 2.30f), (1, 3.51f) },
        new[] { (1, 0f), (2, 1.51f), (1, 2.55f) },
        new[] { (2, 0f), (0, 1.49f), (2, 2.50f) },
        new[] { (0, 0f), (1, 1.03f), (1, 2.40f), (0, 3.51f) },
        new[] { (2, 0f), (2, 1.04f), (0, 2.52f), (1, 3.58f) }
    };

    private void SpawnPatternByIndex(int pattern, float x)
    {
        if (IsJoinedPair(pattern))
        {
            SpawnJoinedPair(pattern, x);
            return;
        }
        if (pattern == DashGate)
        {
            SpawnDashGate(x);
            return;
        }
        foreach (var obstacle in Patterns[pattern])
            SpawnAt(obstacle.prefab, x + obstacle.seconds * patternSpeed);
    }

    private float AvoidPickupLocations(int pattern, float spawnX)
    {
        blockedOrigins.Clear();
        if (IsJoinedPair(pattern))
        {
            float radius = JoinedDimensions(pattern, out _, out _).x * 0.5f;
            BlockPickupOrigins(0f, radius);
        }
        else
        {
            foreach (var obstacle in Patterns[pattern])
            {
                GameObject prefab = GetObstaclePrefab(obstacle.prefab);
                if (prefab == null)
                    continue;
                var box = prefab.GetComponent<BoxCollider2D>();
                float scale = prefab.transform.localScale.x;
                float offset = obstacle.seconds * patternSpeed + (box != null ? box.offset.x * scale : 0f);
                float radius = pattern == DashGate ? gateWidth * .5f + patternSpeed * .4f
                    : box != null ? Mathf.Abs(scale) * box.size.x * .5f : 1.25f;
                BlockPickupOrigins(offset, radius);
            }
        }
        blockedOrigins.Sort((a, b) => a.x.CompareTo(b.x));
        foreach (Vector2 interval in blockedOrigins)
        {
            if (spawnX <= interval.x)
                break;
            spawnX = Mathf.Max(spawnX, interval.y);
        }
        return spawnX;
    }

    private void BlockPickupOrigins(float offset, float radius)
    {
        foreach (DoubleJumpItem item in DoubleJumpItem.Active)
            blockedOrigins.Add(new Vector2(item.ReservedMinX - offset - radius, item.ReservedMaxX - offset + radius));
    }

    private Vector2 PrefabDimensions(int index)
    {
        GameObject prefab = GetObstaclePrefab(index);
        if (prefab == null || !prefab.TryGetComponent(out BoxCollider2D box))
            return Vector2.zero;
        Vector2 size = Vector2.Scale(box.size, prefab.transform.localScale);
        return new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
    }

    private Vector2 JoinedDimensions(int pattern, out Vector2 left, out Vector2 right)
    {
        left = PrefabDimensions(pattern == WideThenSmall ? 2 : 0);
        right = PrefabDimensions(pattern == SmallThenWide ? 2 : 0);
        return new Vector2(left.x + JoinedGap + right.x, Mathf.Max(left.y, right.y));
    }

    private void SpawnJoinedPair(int pattern, float x)
    {
        Vector2 size = JoinedDimensions(pattern, out Vector2 left, out Vector2 right);
        if (left.x <= 0f || right.x <= 0f)
            return;
        int leftType = pattern == WideThenSmall ? 2 : 0;
        int rightType = pattern == SmallThenWide ? 2 : 0;
        float ground = ResolveGroundSurfaceY();
        var center = new Vector3(x, ground + size.y * 0.5f, 0f);
        GameObject group = Instantiate(GetObstaclePrefab(leftType), center, Quaternion.identity);
        group.name = "Obstacle_JoinedPair";
        // A shield clears the whole cluster, and a close jump earns one near miss.
        var box = group.GetComponent<BoxCollider2D>();
        box.offset = Vector2.zero;
        box.size = new Vector2(size.x / Mathf.Abs(group.transform.localScale.x), size.y / Mathf.Abs(group.transform.localScale.y));
        float leftEdge = x - size.x * 0.5f;
        var leftBounds = new Bounds(new Vector3(leftEdge + left.x * 0.5f, ground + left.y * 0.5f), left);
        AlignToBounds(group, leftBounds, ApplyObstacleVariant(group, leftType, true));

        var piece = new GameObject("RightPiece");
        piece.transform.SetParent(group.transform, false);
        var renderer = piece.AddComponent<SpriteRenderer>();
        CopyRendererSettings(GetObstaclePrefab(rightType).GetComponent<SpriteRenderer>(), renderer);
        var rightBounds = new Bounds(new Vector3(x + size.x * 0.5f - right.x * 0.5f, ground + right.y * 0.5f), right);
        AlignToBounds(piece, rightBounds, ApplyObstacleVariant(piece, rightType, true));
        RegisterObstacleEnd(x + size.x * 0.5f);
    }

    private void SpawnDashGate(float x)
    {
        GameObject prefab = GetObstaclePrefab(2);
        if (prefab == null)
            return;

        var gate = Instantiate(prefab, new Vector3(x, groundY, 0f), Quaternion.identity);
        gate.name = "Obstacle_DashGate";
        if (gate.TryGetComponent(out ObstacleMover mover))
            mover.AllowsCoinTrail = false;
        if (gate.TryGetComponent(out BoxCollider2D hitbox))
            hitbox.size = new Vector2(gateWidth / Mathf.Abs(gate.transform.localScale.x),
                DashGateHeight / Mathf.Abs(gate.transform.localScale.y));
        float inset = ApplyObstacleVariant(gate, 2, false);
        PlaceObstacleOnGround(gate, inset);
        RegisterObstacleEnd(x + gateWidth * .5f);

        // Use several proportional log sprites to show the full width of the obstacle.
        Transform art = gate.transform.Find("GroundAlignedVisual");
        if (art != null)
        {
            int tiles = Mathf.Clamp(Mathf.RoundToInt(gateWidth / 2.25f), 2, 8);
            Vector3 origin = art.localPosition;
            float step = gateWidth / (tiles * Mathf.Abs(gate.transform.localScale.x));
            Vector3 scale = art.localScale;
            scale.x /= tiles;
            art.localScale = scale;
            for (int i = 1; i < tiles; i++)
                Instantiate(art, art.parent).localPosition = origin + Vector3.right * ((i - (tiles-1)*.5f) * step);
            art.localPosition = origin - Vector3.right * ((tiles-1)*.5f * step);
        }

        var signObject = new GameObject("DashGateHint");
        signObject.transform.SetParent(gate.transform, false);
        signObject.transform.position = new Vector3(x - gateWidth * .5f - 2.2f, ResolveGroundSurfaceY() + 1.52f, 0f);
        var sign = signObject.AddComponent<TextMeshPro>();
        sign.font = SnowUIFactory.BoldFont;
        sign.fontSize = 5.2f;
        sign.alignment = TextAlignmentOptions.Center;
        sign.color = new Color(1f, .81f, .38f);
        sign.text = "<mark=#101B32EF>  SPACE + TAB  </mark>";
        sign.GetComponent<MeshRenderer>().sortingOrder = 35;
    }

    private float ApplyObstacleVariant(GameObject obstacle, int prefabIndex, bool allowAlternate)
    {
        ObstacleVariant[] variants = prefabIndex == 0
            ? smallObstacleVariants
            : prefabIndex == 1 ? tallObstacleVariants : wideObstacleVariants;
        ObstacleVariant selected = allowAlternate ? variants[Random.Range(0, variants.Length)] : variants[0];
        if (selected.sprite == null)
            selected = variants[0];
        if (selected.sprite != null && obstacle.TryGetComponent(out SpriteRenderer renderer))
            renderer.sprite = selected.sprite;
        return selected.groundInset;
    }

    private void SpawnAt(int prefabIndex, float x)
    {
        GameObject prefab = GetObstaclePrefab(prefabIndex);
        if (prefab == null)
            return;

        GameObject obstacle = Instantiate(prefab, new Vector3(x, groundY, 0f), Quaternion.identity);
        float inset = ApplyObstacleVariant(obstacle, prefabIndex, true);
        RegisterObstacleEnd(PlaceObstacleOnGround(obstacle, inset));
    }

    private void RegisterObstacleEnd(float right)
    {
        furthestSpawnedObstacleX = hasSpawnedPattern ? Mathf.Max(furthestSpawnedObstacleX, right) : right;
        hasSpawnedPattern = true;
    }

    private float PlaceObstacleOnGround(GameObject obstacle, float inset)
    {
        Collider2D collider = obstacle.GetComponentInChildren<Collider2D>();
        if (collider == null)
            return obstacle.transform.position.x;

        Bounds bounds;
        if (collider is BoxCollider2D box)
        {
            bounds = new Bounds(box.transform.TransformPoint(box.offset),
                box.transform.TransformVector(box.size));
        }
        else
        {
            Physics2D.SyncTransforms();
            bounds = collider.bounds;
        }

        float shift = ResolveGroundSurfaceY() - bounds.min.y;
        obstacle.transform.position += Vector3.up * shift;
        bounds.center += Vector3.up * shift;
        AlignToBounds(obstacle, bounds, inset);
        return bounds.max.x;
    }

    private float ResolveGroundSurfaceY()
    {
        if (hasGroundSurfaceY)
            return cachedGroundSurfaceY;

        GameObject ground = GameObject.Find("GroundCollisionSurface");
        CompositeCollider2D surface = ground != null ? ground.GetComponent<CompositeCollider2D>() : null;
        if (surface != null)
        {
            Physics2D.SyncTransforms();
            cachedGroundSurfaceY = surface.bounds.max.y;
        }
        else
        {
            // MainScene's ground is one unit deep and its current root spawn height is -2.
            cachedGroundSurfaceY = groundY - 0.5f;
        }

        hasGroundSurfaceY = true;
        return cachedGroundSurfaceY;
    }

    private static void AlignObstacleVisual(GameObject obstacle, Collider2D obstacleCollider, float visualGroundInset)
    {
        AlignToBounds(obstacle, obstacleCollider.bounds, visualGroundInset);
    }

    private static void AlignToBounds(GameObject obstacle, Bounds bounds, float visualGroundInset)
    {
        SpriteRenderer source = obstacle.GetComponent<SpriteRenderer>();
        if (source == null || source.sprite == null ||
            source.sprite.bounds.size.x <= 0f || source.sprite.bounds.size.y <= 0f)
            return;

        Transform art = obstacle.transform.Find("GroundAlignedVisual");
        if (art == null)
        {
            GameObject artObject = new GameObject("GroundAlignedVisual");
            art = artObject.transform;
            art.SetParent(obstacle.transform, false);
        }

        Vector3 parentScale = obstacle.transform.lossyScale;
        float parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(parentScale.x));
        float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(parentScale.y));
        float visualScaleX = bounds.size.x / (source.sprite.bounds.size.x * parentScaleX);
        float visualScaleY = bounds.size.y / (source.sprite.bounds.size.y * parentScaleY);
        Vector3 colliderCenterLocal = obstacle.transform.InverseTransformPoint(bounds.center);
        Vector3 spriteOriginLocal = new Vector3(
            colliderCenterLocal.x - source.sprite.bounds.center.x * visualScaleX,
            colliderCenterLocal.y - source.sprite.bounds.center.y * visualScaleY - visualGroundInset / parentScaleY,
            0f);
        art.localPosition = spriteOriginLocal;
        art.localScale = new Vector3(visualScaleX, visualScaleY, 1f);

        // Older prefabs keep an outline at the obstacle root. Disable it so it
        // does not appear offset or double up with the aligned high-contrast outline.
        Transform legacyOutline = obstacle.transform.Find("VisibilityOutline");
        if (legacyOutline != null)
            legacyOutline.gameObject.SetActive(false);

        SpriteRenderer alignedRenderer = art.GetComponent<SpriteRenderer>();
        if (alignedRenderer == null)
            alignedRenderer = art.gameObject.AddComponent<SpriteRenderer>();
        CopyRendererSettings(source, alignedRenderer);
        source.enabled = false;

        Transform outline = art.Find("VisibilityOutline");
        if (outline == null)
        {
            GameObject outlineObject = new GameObject("VisibilityOutline");
            outline = outlineObject.transform;
            outline.SetParent(art, false);
        }
        outline.localPosition = Vector3.zero;
        outline.localScale = new Vector3(1.104f, 1.104f, 1f);

        SpriteRenderer outlineRenderer = outline.GetComponent<SpriteRenderer>();
        if (outlineRenderer == null)
            outlineRenderer = outline.gameObject.AddComponent<SpriteRenderer>();
        CopyRendererSettings(source, outlineRenderer);
        outlineRenderer.enabled = true;
        outlineRenderer.color = new Color(1f, 0.19f, 0.08f, 1f);
        outlineRenderer.sortingOrder = alignedRenderer.sortingOrder - 1;

        Transform underlay = art.Find("VisibilityUnderlay");
        if (underlay == null)
        {
            GameObject underlayObject = new GameObject("VisibilityUnderlay");
            underlay = underlayObject.transform;
            underlay.SetParent(art, false);
        }
        underlay.localPosition = Vector3.zero;
        underlay.localScale = new Vector3(1.14f, 1.14f, 1f);

        SpriteRenderer underlayRenderer = underlay.GetComponent<SpriteRenderer>();
        if (underlayRenderer == null)
            underlayRenderer = underlay.gameObject.AddComponent<SpriteRenderer>();
        CopyRendererSettings(source, underlayRenderer);
        underlayRenderer.enabled = true;
        underlayRenderer.color = new Color(0.012f, 0.035f, 0.09f, 1f);
        underlayRenderer.sortingOrder = alignedRenderer.sortingOrder - 2;

        if (silhouette == null)
            silhouette = Resources.Load<Material>("JumpDashUI/obstacle_outline");
        if (silhouette != null)
        {
            outlineRenderer.sharedMaterial = silhouette;
            underlayRenderer.sharedMaterial = silhouette;
        }
    }
    private static void CopyRendererSettings(SpriteRenderer source, SpriteRenderer destination)
    {
        destination.sprite = source.sprite;
        destination.color = source.color;
        destination.sharedMaterial = source.sharedMaterial;
        destination.sortingLayerID = source.sortingLayerID;
        destination.sortingOrder = source.sortingOrder;
        destination.maskInteraction = source.maskInteraction;
        destination.flipX = source.flipX;
        destination.flipY = source.flipY;
        destination.drawMode = source.drawMode;
        destination.size = source.size;
        destination.spriteSortPoint = source.spriteSortPoint;
        destination.renderingLayerMask = source.renderingLayerMask;
    }

    private GameObject GetObstaclePrefab(int index)
    {
        if (obstaclePrefabs == null || obstaclePrefabs.Length == 0)
            return null;

        if (index < obstaclePrefabs.Length && obstaclePrefabs[index] != null)
            return obstaclePrefabs[index];

        for (int i = 0; i < obstaclePrefabs.Length; i++)
        {
            if (obstaclePrefabs[i] != null)
                return obstaclePrefabs[i];
        }

        return null;
    }
}
