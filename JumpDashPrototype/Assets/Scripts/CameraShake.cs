using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public float shakeDuration = 0.2f;
    public float shakeMagnitude = 0.15f;

    private float currentShakeTime;
    private float currentShakeDuration;
    private float currentShakeMagnitude;
    private float shakeElapsed;
    private float phaseOffset;
    private Vector3 lastAppliedOffset;
    private CameraFollow cameraFollow;
    private bool isShaking;

    private void Awake()
    {
        cameraFollow = GetComponent<CameraFollow>();
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    private void LateUpdate()
    {
        Vector3 basePosition = cameraFollow != null
            ? cameraFollow.GetFollowPosition()
            : transform.position - lastAppliedOffset;

        if (!isShaking)
        {
            transform.position = basePosition;
            lastAppliedOffset = Vector3.zero;
            return;
        }

        float deltaTime = Time.unscaledDeltaTime;
        currentShakeTime = Mathf.Max(0f, currentShakeTime - deltaTime);
        shakeElapsed += deltaTime;
        if (currentShakeTime <= 0f)
        {
            transform.position = basePosition;
            lastAppliedOffset = Vector3.zero;
            isShaking = false;
            return;
        }

        float fade = currentShakeTime / Mathf.Max(0.0001f, currentShakeDuration);
        float attack = Mathf.SmoothStep(0f, 1f, shakeElapsed / 0.035f);
        float phase = shakeElapsed * 48f + phaseOffset;
        Vector3 offset = new Vector3(
            Mathf.Sin(phase) * 0.32f,
            Mathf.Sin(phase * 1.17f) * 0.72f,
            0f) * currentShakeMagnitude * fade * attack;

        lastAppliedOffset = offset;
        transform.position = basePosition + offset;
    }

    public void Shake()
    {
        Shake(shakeDuration, shakeMagnitude);
    }

    public void Shake(float duration, float magnitude)
    {
        duration = Mathf.Max(0f, duration);
        magnitude = Mathf.Max(0f, magnitude);
        if (duration <= 0f || magnitude <= 0f)
            return;

        if (!isShaking)
        {
            currentShakeTime = duration;
            currentShakeDuration = duration;
            currentShakeMagnitude = magnitude;
            shakeElapsed = 0f;
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            isShaking = true;
            return;
        }

        currentShakeTime = Mathf.Max(currentShakeTime, duration);
        currentShakeDuration = Mathf.Max(currentShakeDuration, currentShakeTime);
        currentShakeMagnitude = Mathf.Max(currentShakeMagnitude, magnitude);
    }
}