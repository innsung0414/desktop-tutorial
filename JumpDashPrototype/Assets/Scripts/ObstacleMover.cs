using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ground hazards stay fixed in world space. As the player and camera advance,
/// they cross the screen at the same apparent speed as the terrain.
/// </summary>
public class ObstacleMover : MonoBehaviour
{
    public static readonly HashSet<ObstacleMover> Active = new HashSet<ObstacleMover>();
    public bool AllowsCoinTrail { get; set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    public float destroyDistanceBehindPlayer = 15f;
    [Min(0f)] public float nearMissClearance = 0.28f;

    private Transform player;
    private Collider2D playerCollider;
    private Collider2D obstacleCollider;
    private GameManager gameManager;
    private bool nearMissAwarded;
    private float searchDistance = 3f;

    private void Start()
    {
        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            playerCollider = playerObject.GetComponent<Collider2D>();
        }

        obstacleCollider = GetComponent<Collider2D>();
        if (obstacleCollider == null)
            obstacleCollider = GetComponentInChildren<Collider2D>();
        if (obstacleCollider != null)
            searchDistance = obstacleCollider.bounds.extents.x + 2f;
        gameManager = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        // No world-space movement: camera motion scrolls hazards with the terrain.
        TryRegisterNearMiss();
        if (player != null && transform.position.x < player.position.x - destroyDistanceBehindPlayer)
            Destroy(gameObject);
    }

    private void TryRegisterNearMiss()
    {
        if (nearMissAwarded ||
            playerCollider == null ||
            obstacleCollider == null ||
            gameManager == null ||
            gameManager.IsGameOver ||
            TitleManager.IsAttractMode ||
            Time.timeScale <= 0f)
            return;

        if (Mathf.Abs(transform.position.x - player.position.x) > searchDistance)
            return;

        Bounds playerBounds = playerCollider.bounds;
        Bounds obstacleBounds = obstacleCollider.bounds;
        bool overlapsHorizontally =
            playerBounds.max.x > obstacleBounds.min.x &&
            playerBounds.min.x < obstacleBounds.max.x;
        if (!overlapsHorizontally)
            return;

        float verticalGap;
        if (playerBounds.max.y <= obstacleBounds.min.y)
            verticalGap = obstacleBounds.min.y - playerBounds.max.y;
        else if (obstacleBounds.max.y <= playerBounds.min.y)
            verticalGap = playerBounds.min.y - obstacleBounds.max.y;
        else
            return;

        if (verticalGap <= 0f || verticalGap > nearMissClearance)
            return;
        nearMissAwarded = true;
        gameManager.RegisterNearMiss();
    }
}
