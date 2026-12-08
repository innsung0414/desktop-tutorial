using UnityEngine;

/// <summary>Fills any uncovered camera area with a responsive winter-sky gradient.</summary>
public sealed class ParallaxSkyFill : MonoBehaviour
{
    private Camera targetCamera;
    private SpriteRenderer skyRenderer;

    public void Initialize(Camera cameraToFollow, SpriteRenderer renderer)
    {
        targetCamera = cameraToFollow;
        skyRenderer = renderer;
        FitToCamera();
    }

    private void LateUpdate()
    {
        FitToCamera();
    }

    private void FitToCamera()
    {
        if (targetCamera == null || skyRenderer == null || skyRenderer.sprite == null || !targetCamera.orthographic)
            return;

        transform.position = new Vector3(targetCamera.transform.position.x, targetCamera.transform.position.y, targetCamera.transform.position.z + 5f);
        float height = targetCamera.orthographicSize * 2.12f;
        float width = height * targetCamera.aspect;
        Vector2 spriteSize = skyRenderer.sprite.bounds.size;
        transform.localScale = new Vector3(width / Mathf.Max(0.01f, spriteSize.x), height / Mathf.Max(0.01f, spriteSize.y), 1f);
    }
}
