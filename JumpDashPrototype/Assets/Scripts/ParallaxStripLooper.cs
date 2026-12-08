using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Keeps a viewport-sized pool of continuous, optionally mirrored background tiles.</summary>
public sealed class ParallaxStripLooper : MonoBehaviour
{
    private Camera targetCamera;
    private readonly List<Transform> tiles = new List<Transform>();
    private float tileWidth;
    private float parallax;
    private float y;
    private float z;
    private bool mirrorAlternate;
    private double scrollDistance;
    private float lastCameraX;
    private Vector3 tileScale;

    public void Initialize(Camera cameraToFollow, Transform[] tileTransforms, float width,
        float parallaxFactor, float verticalPosition, float depth, bool alternateMirroring = false)
    {
        targetCamera = cameraToFollow;
        tiles.Clear();
        if (tileTransforms != null)
        {
            foreach (Transform tile in tileTransforms)
                if (tile != null)
                    tiles.Add(tile);
        }

        tileWidth = Mathf.Max(0.01f, width);
        parallax = Mathf.Clamp01(parallaxFactor);
        y = verticalPosition;
        z = depth;
        mirrorAlternate = alternateMirroring;
        scrollDistance = 0d;
        lastCameraX = targetCamera != null ? targetCamera.transform.position.x : 0f;
        if (tiles.Count > 0)
        {
            tileScale = tiles[0].localScale;
            tileScale.x = Mathf.Abs(tileScale.x);
        }
        PlaceTiles();
    }

    private void LateUpdate()
    {
        if (targetCamera == null || tiles.Count == 0)
            return;

        float cameraX = targetCamera.transform.position.x;
        scrollDistance += ((double)cameraX - lastCameraX) * parallax;
        lastCameraX = cameraX;
        PlaceTiles();
    }

    private void PlaceTiles()
    {
        if (targetCamera == null || tiles.Count == 0)
            return;

        // Keep tiles on BOTH sides of the viewport at every phase, including after
        // moving backwards or changing the window's aspect ratio.
        float viewWidth = targetCamera.orthographic
            ? targetCamera.orthographicSize * 2f * targetCamera.aspect
            : tileWidth;
        int requiredCount = Mathf.Max(3, Mathf.CeilToInt(viewWidth / tileWidth) + 3);
        while (tiles.Count < requiredCount)
        {
            Transform copy = Instantiate(tiles[0], transform);
            copy.name = tiles[0].name + "_Pool_" + tiles.Count;
            tiles.Add(copy);
        }

        // Index tiles around the camera instead of shifting a fixed three-tile
        // strip through a two-tile wrap. The global index also keeps mirror parity
        // unchanged when a visible tile moves to another slot in the pool.
        long centerIndex = (long)Math.Floor(scrollDistance / tileWidth + 0.5d);
        double localOffset = scrollDistance - centerIndex * (double)tileWidth;
        long firstIndex = centerIndex - tiles.Count / 2;
        for (int i = 0; i < tiles.Count; i++)
        {
            long index = firstIndex + i;
            Transform tile = tiles[i];
            float relativeX = (float)((index - centerIndex) * (double)tileWidth - localOffset);
            tile.position = new Vector3(targetCamera.transform.position.x + relativeX, y, z);
            Vector3 scale = tileScale;
            if (mirrorAlternate && (index & 1L) != 0L)
                scale.x = -scale.x;
            tile.localScale = scale;
        }
    }
}
