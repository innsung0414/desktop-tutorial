using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks a water volume that can start the player's drowning countdown.
/// </summary>
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class WaterDeathZone : MonoBehaviour
{
    private readonly HashSet<DrowningController> occupants = new HashSet<DrowningController>();
    private BoxCollider waterVolume;
    private MeshCollider shoreCollider;
    private Mesh originalShoreMesh;
    private Mesh submergedCollisionMesh;
    public float SurfaceBoundary => waterVolume.bounds.max.y;

    private void Reset()
    {
        ConfigureTrigger();
    }

    private void Awake()
    {
        ConfigureTrigger();
        DeepenSubmergedTerrain();
    }

    private void DeepenSubmergedTerrain()
    {
        GameObject shore = GameObject.Find("Sculpted shoreline and forest floor");
        if (shore == null || !shore.TryGetComponent(out shoreCollider)) return;

        originalShoreMesh = shoreCollider.sharedMesh;
        if (originalShoreMesh == null || !originalShoreMesh.isReadable) return;

        submergedCollisionMesh = Instantiate(originalShoreMesh);
        submergedCollisionMesh.name = "DeepBlue Submerged Terrain Collision";
        Vector3[] vertices = submergedCollisionMesh.vertices;
        Transform shoreTransform = shoreCollider.transform;
        Bounds waterBounds = waterVolume.bounds;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 point = shoreTransform.TransformPoint(vertices[i]);
            if (point.x < waterBounds.min.x || point.x > waterBounds.max.x ||
                point.z < waterBounds.min.z || point.z > waterBounds.max.z) continue;

            float submergedDepth = waterBounds.max.y - point.y;
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.23f, 0.51f, submergedDepth));
            point.y -= 27f * blend;
            vertices[i] = shoreTransform.InverseTransformPoint(point);
        }

        submergedCollisionMesh.vertices = vertices;
        submergedCollisionMesh.RecalculateBounds();
        shoreCollider.sharedMesh = submergedCollisionMesh;
    }

    private void OnDestroy()
    {
        if (submergedCollisionMesh == null) return;
        if (shoreCollider != null && shoreCollider.sharedMesh == submergedCollisionMesh)
            shoreCollider.sharedMesh = originalShoreMesh;
        Destroy(submergedCollisionMesh);
    }

    private void ConfigureTrigger()
    {
        waterVolume = GetComponent<BoxCollider>();
        waterVolume.isTrigger = true;
        // Keep the original surface boundary while covering the water below it.
        Vector3 size = waterVolume.size;
        float addedDepth = Mathf.Max(0f, 32f - size.y);
        waterVolume.center -= Vector3.up * (addedDepth * 0.5f);
        size.y += addedDepth;
        waterVolume.size = size;

        Rigidbody body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.constraints = RigidbodyConstraints.FreezeAll;
    }

    private void OnTriggerEnter(Collider other)
    {
        DrowningController player = other.GetComponentInParent<DrowningController>();
        if (player != null && occupants.Add(player))
        {
            player.EnterWater(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        DrowningController player = other.GetComponentInParent<DrowningController>();
        if (player != null && occupants.Remove(player))
        {
            player.ExitWater(this);
        }
    }

    private void OnDisable()
    {
        foreach (DrowningController player in occupants)
        {
            if (player != null)
            {
                player.ExitWater(this);
            }
        }

        occupants.Clear();
    }
}
