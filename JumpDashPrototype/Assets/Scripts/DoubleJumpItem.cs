using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class DoubleJumpItem : MonoBehaviour
{
    public static readonly HashSet<DoubleJumpItem> Active = new HashSet<DoubleJumpItem>();

    private const float CoinScale = 0.62f;
    private const float PowerupScale = 1.4f;
    private const float IconScale = 0.94f;
    private CircleCollider2D pickupTrigger;
    private SpriteRenderer itemRenderer;
    private Transform artwork;
    private LineRenderer radiusMarker;
    private RunPowerupType pickupType = RunPowerupType.DoubleJump;
    private Vector3 originalScale;
    private Transform rider;
    private PlayerController controller;
    private Rigidbody2D riderBody;
    private Vector2 riderCenterOffset;
    private float riderRadius;
    private Vector2 lastRiderCenter;
    private bool collected;
    private bool configured;

    public float ReservedMinX { get; private set; }
    public float ReservedMaxX { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => Active.Clear();

    private void OnEnable() => Active.Add(this);
    private void OnDisable() => Active.Remove(this);

    private void Awake()
    {
        originalScale = transform.localScale;
        pickupTrigger = GetComponent<CircleCollider2D>();
        pickupTrigger.isTrigger = true;
        itemRenderer = GetComponent<SpriteRenderer>();
        artwork = new GameObject("ItemArtwork").transform;
        artwork.SetParent(transform, false);
        SpriteRenderer icon = artwork.gameObject.AddComponent<SpriteRenderer>();
        icon.sprite = itemRenderer.sprite;
        icon.sharedMaterial = itemRenderer.sharedMaterial;
        icon.sortingLayerID = itemRenderer.sortingLayerID;
        icon.sortingOrder = Mathf.Max(24, itemRenderer.sortingOrder);
        itemRenderer.enabled = false;
        itemRenderer = icon;
        ReserveCourse(transform.position.x - 4.25f, transform.position.x + 4.25f);
    }

    private void Start()
    {
        if (!configured)
            Configure(RunPowerupType.DoubleJump);
    }

    public void ReserveCourse(float minX, float maxX, Transform player = null)
    {
        ReservedMinX = minX;
        ReservedMaxX = maxX;
        rider = player;
        if (rider == null)
            return;

        controller = rider.GetComponent<PlayerController>();
        riderBody = rider.GetComponent<Rigidbody2D>();
        Collider2D hitbox = rider.GetComponent<Collider2D>();
        if (riderBody != null && hitbox != null)
        {
            Bounds bounds = hitbox.bounds;
            riderCenterOffset = (Vector2)bounds.center - (Vector2)rider.position;
            riderRadius = Mathf.Min(bounds.extents.x, bounds.extents.y);
            lastRiderCenter = riderBody.position + riderCenterOffset;
        }
    }

    public void Configure(RunPowerupType type)
    {
        configured = true;
        pickupType = type;
        bool coin = type == RunPowerupType.Coin;
        transform.localScale = originalScale * (PowerupScale * (coin ? CoinScale : 1f));
        pickupTrigger.radius = coin ? .70f : .84f;
        artwork.localScale = Vector3.one * IconScale;
        itemRenderer.sprite = PowerupIconFactory.Get(type);

        if (!coin && radiusMarker == null)
        {
            var marker = new GameObject("DoubleJumpVisibilityMarker");
            marker.transform.SetParent(transform, false);
            radiusMarker = marker.AddComponent<LineRenderer>();
            radiusMarker.useWorldSpace = false;
            radiusMarker.loop = true;
            radiusMarker.positionCount = 40;
            radiusMarker.sharedMaterial = itemRenderer.sharedMaterial;
            radiusMarker.sortingLayerID = itemRenderer.sortingLayerID;
            radiusMarker.sortingOrder = itemRenderer.sortingOrder - 1;
            radiusMarker.widthMultiplier = .054f;
            radiusMarker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            radiusMarker.receiveShadows = false;
        }
        if (radiusMarker != null)
        {
            radiusMarker.gameObject.SetActive(!coin);
            Color tint = GetAccentColor(type);
            radiusMarker.startColor = radiusMarker.endColor = tint;
            for (int i = 0; i < radiusMarker.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / radiusMarker.positionCount;
                radiusMarker.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (pickupTrigger.radius - .025f));
            }
        }
    }

    private static Color GetAccentColor(RunPowerupType type)
    {
        switch (type)
        {
            case RunPowerupType.Shield: return new Color(.42f, .79f, 1f, 1f);
            case RunPowerupType.Boost: return new Color(1f, .61f, .23f, 1f);
            default: return new Color(.20f, .95f, 1f, 1f);
        }
    }

    private void Update()
    {
        if (rider != null && transform.position.x < rider.position.x - 16f)
        {
            Destroy(gameObject);
            return;
        }
        float time = Time.time;
        bool coin = pickupType == RunPowerupType.Coin;
        artwork.localPosition = Vector3.up * (Mathf.Sin(time * 2.7f) * (coin ? .055f : .095f));
        if (coin)
            artwork.localScale = new Vector3(IconScale * (.75f + .25f * Mathf.Abs(Mathf.Cos(time * 3.8f))), IconScale, IconScale);
    }

    private void FixedUpdate()
    {
        if (collected || riderBody == null || controller == null)
            return;

        // Sweep the disk inside the rider capsule so a fast dash cannot tunnel through a trigger.
        Vector2 current = riderBody.position + riderCenterOffset;
        Vector2 travel = current - lastRiderCenter;
        Vector2 center = transform.TransformPoint(pickupTrigger.offset);
        float lengthSquared = travel.sqrMagnitude;
        float fraction = lengthSquared > 0f
            ? Mathf.Clamp01(Vector2.Dot(center - lastRiderCenter, travel) / lengthSquared) : 0f;
        float reach = pickupTrigger.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)) + riderRadius;
        Vector2 closest = lastRiderCenter + travel * fraction;
        lastRiderCenter = current;
        if ((closest - center).sqrMagnitude <= reach * reach)
            Collect(controller);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collected)
            return;
        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player != null)
            Collect(player);
    }

    private void Collect(PlayerController player)
    {
        if (collected || !player.CollectPickup(pickupType))
            return;
        collected = true;
        pickupTrigger.enabled = false;
        bool coin = pickupType == RunPowerupType.Coin;
        GameSfx.Play(coin ? "sfx_coin" : "sfx_itempickup", coin ? .42f : .82f);
        DoubleJumpPickupBurst.Play(pickupType, itemRenderer.sprite, transform.position, itemRenderer);
        Destroy(gameObject);
    }
}
