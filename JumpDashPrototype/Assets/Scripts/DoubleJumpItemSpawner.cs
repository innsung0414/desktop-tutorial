using System.Collections.Generic;
using UnityEngine;

public class DoubleJumpItemSpawner : MonoBehaviour
{
    public GameObject itemPrefab;
    public Transform player;
    public float spawnDistanceAhead = 25f;
    public float minSpawnTime = 8f;
    public float maxSpawnTime = 15f;
    [Min(0f)] public float obstacleClearance = 4.25f;
    [Range(3, 9)] public int minCoinsPerTrail = 5;
    [Range(3, 9)] public int maxCoinsPerTrail = 7;
    [Min(0.5f)] public float coinSpacing = 1.05f;
    private const float PowerupHeight = .88f;
    private int spawnedItemCount;
    private readonly List<Bounds> hazards = new List<Bounds>();
    private readonly HashSet<Bounds> dashHazards = new HashSet<Bounds>();
    private CompositeCollider2D surface;

    private struct JumpPath
    {
        public float centerX, halfFlight, gravity, speed, riderHalfHeight;
        public float HalfWidth => speed * halfFlight;
        public float HeightAt(float x)
        {
            float timeFromApex = (x - centerX) / speed;
            return Mathf.Max(0f, 0.5f * gravity * (halfFlight * halfFlight - timeFromApex * timeFromApex));
        }
    }

    private System.Collections.IEnumerator Start()
    {
        while (TitleManager.IsAttractMode)
            yield return null;
        SpawnItem();
    }

    private void SpawnItem()
    {
        if (player == null || itemPrefab == null)
            return;
        RunPowerupType type = spawnedItemCount == 0 ? RunPowerupType.DoubleJump : ChoosePowerup();
        bool coins = type == RunPowerupType.Coin;
        int minimumCount = Mathf.Clamp(minCoinsPerTrail, 3, 9);
        int maximumCount = Mathf.Clamp(maxCoinsPerTrail, minimumCount, 9);
        int count = coins ? Random.Range(minimumCount, maximumCount + 1) : 1;
        float spacing = Mathf.Max(0.5f, coinSpacing);
        float span = (count - 1) * spacing;
        float x = player.position.x + spawnDistanceAhead;
        Physics2D.SyncTransforms();
        float groundY = ResolveGroundSurfaceY();
        ReadHazards();
        float clearance = Mathf.Max(0f, obstacleClearance);
        var path = new JumpPath();
        bool bridge = coins && TryPlanJump(hazards, groundY, span, ref x, ref path, ref clearance);
        float approachClearance = clearance;
        float exitClearance = clearance;
        if (!coins)
        {
            float speed = PowerupApproachSpeed(x);
            approachClearance = Mathf.Max(clearance, speed * .46f + .4f);
            exitClearance = Mathf.Max(clearance, speed * .40f + .65f);
        }
        if (!bridge)
        {
            // Sorted intervals let us move a whole group into a gap in one pass.
            foreach (Bounds hazard in hazards)
            {
                if (x + span <= hazard.min.x - exitClearance)
                    break;
                x = Mathf.Max(x, hazard.max.x + approachClearance);
            }
        }

        float reserveMin = x - approachClearance;
        float reserveMax = x + span + exitClearance;
        if (bridge)
        {
            float protectedHalfWidth = Mathf.Max(span * .5f, path.HalfWidth) + clearance;
            reserveMin = path.centerX - protectedHalfWidth;
            reserveMax = path.centerX + protectedHalfWidth;
        }
        bool lowArc = coins && !bridge && Random.value > 0.5f;
        for (int i = 0; i < count; i++)
        {
            float coinX = x + i * spacing;
            float height = PowerupHeight;
            if (bridge)
                height = Mathf.Max(0.55f, path.riderHalfHeight + path.HeightAt(coinX));
            else if (coins)
                height = 0.6f + (lowArc ? Mathf.Sin(i * Mathf.PI / (count - 1)) * 0.06f : 0f);

            GameObject obj = Instantiate(itemPrefab, new Vector3(coinX, groundY + height, 0f), Quaternion.identity);
            if (obj.TryGetComponent(out DoubleJumpItem item))
            {
                item.Configure(type);
                item.ReserveCourse(reserveMin, reserveMax, player);
            }
        }
        spawnedItemCount++;
        Invoke(nameof(SpawnItem), Random.Range(minSpawnTime, maxSpawnTime));
    }

    private float PowerupApproachSpeed(float spawnX)
    {
        if (!player.TryGetComponent(out PlayerController rider))
            return 0f;

        // Allow for the speed at the end of the queue if every nearby gap is occupied.
        float furthestX = spawnX;
        foreach (Bounds hazard in hazards)
            furthestX = Mathf.Max(furthestX, hazard.max.x);
        float ahead = Mathf.Max(0f, furthestX - player.position.x);
        float acceleration = Mathf.Max(0f, rider.speedIncreaseRate);
        return Mathf.Min(rider.maxMoveSpeed,
            Mathf.Sqrt(rider.moveSpeed * rider.moveSpeed + 2f * acceleration * ahead));
    }

    private void ReadHazards()
    {
        hazards.Clear();
        dashHazards.Clear();
        foreach (ObstacleMover obstacle in ObstacleMover.Active)
            if (obstacle.TryGetComponent(out Collider2D hazard) && hazard.enabled)
            {
                Bounds bounds = hazard.bounds;
                hazards.Add(bounds);
                if (!obstacle.AllowsCoinTrail)
                    dashHazards.Add(bounds);
            }
        hazards.Sort((a, b) => a.min.x.CompareTo(b.min.x));
    }

    // Center the apex of one ordinary jump on the obstacle. Unity integrates gravity
    // before position each physics tick, shortening the flight by one fixed step.
    private bool TryPlanJump(List<Bounds> hazards, float groundY, float span, ref float startX,
        ref JumpPath path, ref float clearance)
    {
        if (!player.TryGetComponent(out PlayerController rider) ||
            !player.TryGetComponent(out Rigidbody2D body) || !player.TryGetComponent(out Collider2D hitbox))
            return false;

        path.gravity = -Physics2D.gravity.y * body.gravityScale;
        if (path.gravity <= 0f || rider.moveSpeed <= 0f)
            return false;
        path.halfFlight = rider.jumpForce / path.gravity - Time.fixedDeltaTime * .5f;
        if (path.halfFlight <= 0f)
            return false;
        path.riderHalfHeight = hitbox.bounds.extents.y;
        float riderHalfWidth = hitbox.bounds.extents.x;
        float acceleration = Mathf.Max(0f, rider.speedIncreaseRate);
        // Leave enough recovery distance for flat trails even at late-run speeds.
        float approachSpeed = Mathf.Sqrt(rider.moveSpeed * rider.moveSpeed + 2f * acceleration * spawnDistanceAhead);
        clearance = Mathf.Max(clearance, approachSpeed * path.halfFlight + riderHalfWidth + 1f);
        foreach (Bounds target in hazards)
        {
            float peak = target.center.x;
            if (dashHazards.Contains(target))
                continue;
            if (peak < startX - 4f || peak > startX + span + 4f)
                continue;
            path.centerX = peak;
            path.speed = Mathf.Sqrt(rider.moveSpeed * rider.moveSpeed + 2f * acceleration * Mathf.Max(0f, peak - player.position.x));
            // Account for the entire rider box at both obstacle edges, plus a timing margin.
            float edge = target.extents.x + riderHalfWidth + path.speed * .045f;
            if (groundY + path.HeightAt(peak + edge) < target.max.y + .10f)
                continue;
            float protectedRadius = Mathf.Max(span * .5f, path.HalfWidth) + riderHalfWidth + 1f;
            if (peak - protectedRadius < player.position.x + path.speed * .45f)
                continue;
            bool clear = true;
            foreach (Bounds neighbor in hazards)
                if (!neighbor.Equals(target) && neighbor.max.x > peak - protectedRadius &&
                    neighbor.min.x < peak + protectedRadius)
                {
                    clear = false;
                    break;
                }
            if (!clear)
                continue;
            clearance = riderHalfWidth + 1f;
            startX = peak - span * .5f;
            return true;
        }
        return false;
    }

    private static RunPowerupType ChoosePowerup()
    {
        int roll = Random.Range(0, 100);
        if (roll < 38) return RunPowerupType.Coin;
        if (roll < 60) return RunPowerupType.DoubleJump;
        if (roll < 80) return RunPowerupType.Shield;
        return RunPowerupType.Boost;
    }

    private float ResolveGroundSurfaceY()
    {
        if (surface == null)
            surface = GameObject.Find("GroundCollisionSurface")?.GetComponent<CompositeCollider2D>();
        if (surface != null)
            return surface.bounds.max.y;
        Collider2D playerCollider = player != null ? player.GetComponent<Collider2D>() : null;
        return playerCollider != null ? playerCollider.bounds.min.y : player.position.y - 0.25f;
    }
}
