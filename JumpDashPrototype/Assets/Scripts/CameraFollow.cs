using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;
    public float offsetX = 5f;

    private float baseX;
    private float baseY;
    private float baseZ;

    private void Awake()
    {
        baseX = transform.position.x;
        baseY = transform.position.y;
        baseZ = transform.position.z;
    }

    public Vector3 GetFollowPosition()
    {
        if (player == null)
            return new Vector3(baseX, baseY, baseZ);

        return new Vector3(player.position.x + offsetX, baseY, baseZ);
    }

    private void Update()
    {
        transform.position = GetFollowPosition();
    }
}
