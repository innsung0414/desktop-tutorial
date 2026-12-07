using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves the player with WASD and keeps the CharacterController on the ground.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonMovement : MonoBehaviour
{
    [SerializeField, Range(1f, 10f)] private float moveSpeed = 4f;
    [SerializeField] private float gravity = -9.81f;

    private CharacterController characterController;
    private FishingGameController fishingController;
    private DrowningController drowningController;
    private float verticalVelocity;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        drowningController = GetComponent<DrowningController>();
        fishingController = FindFirstObjectByType<FishingGameController>();
    }

    private void Update()
    {
        if (DeepBlueMenus.BlocksGameplay) return;
        if (Keyboard.current == null)
        {
            return;
        }

        Vector2 input = Vector2.zero;
        input.x = (Keyboard.current.dKey.isPressed ? 1f : 0f)
                - (Keyboard.current.aKey.isPressed ? 1f : 0f);
        input.y = (Keyboard.current.wKey.isPressed ? 1f : 0f)
                - (Keyboard.current.sKey.isPressed ? 1f : 0f);

        bool swimming = drowningController != null && drowningController.IsInWater;
        Vector3 moveDirection = !swimming && fishingController != null && fishingController.IsComboActive
            ? Vector3.zero : transform.right * input.x + transform.forward * input.y;
        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }

        if (swimming)
        {
            bool ascend = Keyboard.current.spaceKey.isPressed;
            verticalVelocity = Mathf.MoveTowards(Mathf.Max(verticalVelocity, -2.25f),
                ascend ? 3.8f : -2.25f, 18f * Time.deltaTime);
            Vector3 displacement = moveDirection * (moveSpeed * 0.65f * Time.deltaTime);
            float verticalStep = verticalVelocity * Time.deltaTime;
            if (verticalStep > 0f)
            {
                float headroom = drowningController.WaterZoneTop - 0.12f - characterController.bounds.min.y;
                verticalStep = Mathf.Min(verticalStep, Mathf.Max(0f, headroom));
            }
            displacement.y = verticalStep;
            characterController.Move(displacement);
            return;
        }

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = moveDirection * moveSpeed;
        velocity.y = verticalVelocity;
        characterController.Move(velocity * Time.deltaTime);
    }
}
