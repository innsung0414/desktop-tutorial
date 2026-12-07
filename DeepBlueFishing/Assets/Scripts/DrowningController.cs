using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Counts how long the player stays in water and ends the run if the timer expires.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class DrowningController : MonoBehaviour
{
    [SerializeField, Min(1f)] private float secondsToDrown = 10f;

    private readonly HashSet<WaterDeathZone> waterZones = new HashSet<WaterDeathZone>();
    private CharacterController characterController;
    private Camera playerCamera;
    private float originalFarClip;
    private CameraClearFlags originalClearFlags;
    private Color originalBackground;
    private bool underwaterCameraActive;
    private readonly Renderer[] underwaterTerrain = new Renderer[2];
    private readonly bool[] originalTerrainVisibility = new bool[2];
    private float secondsInWater;
    private bool isDead;

    public bool IsDead => isDead;
    public bool IsInWater => waterZones.Count > 0;
    public float WaterZoneTop
    {
        get
        {
            float top = float.NegativeInfinity;
            foreach (WaterDeathZone zone in waterZones)
                top = Mathf.Max(top, zone.SurfaceBoundary);
            return top;
        }
    }
    public float SecondsRemaining => Mathf.Max(0f, secondsToDrown - secondsInWater);
    private float CameraDepth => IsInWater && playerCamera != null
        ? Mathf.Max(0f, WaterZoneTop - playerCamera.transform.position.y) : 0f;

    public float UnderwaterDarkness
    {
        get
        {
            float depth = CameraDepth;
            if (depth <= 0f) return 0f;

            float eyeHeight = Mathf.Max(0.5f, playerCamera.transform.position.y - characterController.bounds.min.y);
            float entryDarkness = Mathf.SmoothStep(0f, 0.78f, Mathf.Clamp01(depth / 0.25f));
            float deepDarkness = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(depth / (eyeHeight * 2f)));
            return Mathf.Lerp(entryDarkness, 1f, deepDarkness);
        }
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();
        underwaterTerrain[0] = GameObject.Find("Sculpted shoreline and forest floor")?.GetComponent<Renderer>();
        underwaterTerrain[1] = GameObject.Find("Shore Ground")?.GetComponent<Renderer>();
    }

    private void LateUpdate()
    {
        if (playerCamera == null) return;

        float depth = CameraDepth;
        if (depth <= 0f)
        {
            RestoreCamera();
            return;
        }

        if (!underwaterCameraActive)
        {
            originalFarClip = playerCamera.farClipPlane;
            originalClearFlags = playerCamera.clearFlags;
            originalBackground = playerCamera.backgroundColor;
            for (int i = 0; i < underwaterTerrain.Length; i++)
            {
                Renderer terrain = underwaterTerrain[i];
                if (terrain == null) continue;
                originalTerrainVisibility[i] = terrain.forceRenderingOff;
                terrain.forceRenderingOff = true;
            }
            underwaterCameraActive = true;
        }

        float visibility = Mathf.Lerp(12f, 5f, Mathf.Clamp01(depth / 3f));
        playerCamera.farClipPlane = Mathf.Clamp(visibility, playerCamera.nearClipPlane + 0.01f, originalFarClip);
        playerCamera.clearFlags = CameraClearFlags.SolidColor;
        playerCamera.backgroundColor = new Color(0.008f, 0.036f, 0.05f);
    }

    private void OnDisable() => RestoreCamera();

    private void RestoreCamera()
    {
        if (!underwaterCameraActive) return;

        if (playerCamera != null)
        {
            playerCamera.farClipPlane = originalFarClip;
            playerCamera.clearFlags = originalClearFlags;
            playerCamera.backgroundColor = originalBackground;
        }
        for (int i = 0; i < underwaterTerrain.Length; i++)
        {
            Renderer terrain = underwaterTerrain[i];
            if (terrain != null) terrain.forceRenderingOff = originalTerrainVisibility[i];
        }
        underwaterCameraActive = false;
    }

    private void Update()
    {
        if (isDead || waterZones.Count == 0)
        {
            return;
        }

        secondsInWater += Time.deltaTime;
        if (secondsInWater >= secondsToDrown)
        {
            Die();
        }
    }

    public void EnterWater(WaterDeathZone zone)
    {
        if (!isDead && zone != null)
        {
            waterZones.Add(zone);
        }
    }

    public void ExitWater(WaterDeathZone zone)
    {
        if (zone == null)
        {
            return;
        }

        waterZones.Remove(zone);
        if (!isDead && waterZones.Count == 0)
        {
            secondsInWater = 0f;
        }
    }

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        waterZones.Clear();

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        DisablePlayerControl<FirstPersonLook>();
        DisablePlayerControl<FirstPersonMovement>();

        // FishingGameController lives on the separate "Fishing Systems" object,
        // so find it in the scene instead of looking for it on the Player.
        FishingGameController fishingController = FindFirstObjectByType<FishingGameController>();
        if (fishingController != null)
        {
            fishingController.StopAllCoroutines();
            fishingController.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Debug.Log("The player drowned.", this);
    }

    private void DisablePlayerControl<T>() where T : Behaviour
    {
        T control = GetComponent<T>();
        if (control != null)
        {
            control.enabled = false;
        }
    }

}
