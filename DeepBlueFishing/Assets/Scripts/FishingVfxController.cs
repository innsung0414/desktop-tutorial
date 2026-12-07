using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Visual feedback for the Deep Blue fishing loop.</summary>
[DisallowMultipleComponent]
public sealed class FishingVfxController : MonoBehaviour
{
    private static readonly Color WaterColor = new Color(0.28f, 0.86f, 0.95f, 0.9f);
    private static readonly Color WhiteWaterColor = new Color(0.82f, 0.98f, 1f, 1f);
    private static readonly Color GoldColor = new Color(1f, 0.76f, 0.32f, 0.95f);
    private static readonly Color DangerColor = new Color(1f, 0.28f, 0.2f, 0.95f);

    private ParticleSystem rippleSystem;
    private ParticleSystem glowSystem;
    private ParticleSystem dropletSystem;
    private ParticleSystem starSystem;
    private ParticleSystem flareSystem;
    private float nextTensionCueTime;
    private float waterSurfaceY;

    private void Awake()
    {
        Texture2D ring = Resources.Load<Texture2D>("DeepBlueVFX/circle_03");
        Texture2D glow = Resources.Load<Texture2D>("DeepBlueVFX/circle_05");
        Texture2D droplets = Resources.Load<Texture2D>("DeepBlueVFX/light_03");
        Texture2D stars = Resources.Load<Texture2D>("DeepBlueVFX/star_07");
        Texture2D flare = Resources.Load<Texture2D>("DeepBlueVFX/flare_01");

        if (ring == null || glow == null || droplets == null || stars == null || flare == null)
        {
            Debug.LogWarning("FishingVfxController: DeepBlueVFX textures are missing from Resources.", this);
            return;
        }

        rippleSystem = CreateEmitter("Water Ripple", ring, true, 0f,
            new AnimationCurve(new Keyframe(0f, 0.18f), new Keyframe(1f, 2.8f)));
        glowSystem = CreateEmitter("Water Glow", glow, true, 0f,
            new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));
        dropletSystem = CreateEmitter("Water Droplets", droplets, false, 0.9f,
            new AnimationCurve(new Keyframe(0f, 0.85f), new Keyframe(1f, 0.05f)));
        starSystem = CreateEmitter("Catch Glints", stars, false, 0.15f,
            new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(0.22f, 1f), new Keyframe(1f, 0f)));
        flareSystem = CreateEmitter("Catch Flare", flare, false, 0f,
            new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
    }

    public void PlayCastSplash(Vector3 position)
    {
        EmitRipple(position, 0.72f, WaterColor, 0.75f);
        EmitGlow(position + Vector3.up * 0.08f, 0.42f, WhiteWaterColor, 0.38f);
        EmitDroplets(position, 6, 1.8f, WaterColor, 0.58f);
    }

    public void SetWaterSurfaceHeight(float height)
    {
        waterSurfaceY = height;
    }

    public void PlayBite(Vector3 position)
    {
        EmitRipple(position, 0.78f, WhiteWaterColor, 0.65f);
        EmitGlow(position + Vector3.up * 0.12f, 0.5f, WaterColor, 0.42f);
        EmitDroplets(position, 5, 1.35f, WhiteWaterColor, 0.5f);
    }

    public void PlayHookSet(Vector3 position, bool perfect)
    {
        float scale = perfect ? 1.28f : 1.02f;
        EmitRipple(position, scale, WhiteWaterColor, 0.78f);
        EmitGlow(position + Vector3.up * 0.15f, perfect ? 0.92f : 0.62f, WaterColor, 0.46f);
        EmitDroplets(position, perfect ? 10 : 7, 2.4f, WhiteWaterColor, 0.66f);
        EmitStars(position + Vector3.up * 0.18f, perfect ? 6 : 3, perfect ? GoldColor : WhiteWaterColor);
        if (perfect) EmitFlare(position + Vector3.up * 0.35f, 0.72f, GoldColor);
    }

    public void PlayReelCombo(Vector3 position)
    {
        EmitRipple(position, 0.58f, WhiteWaterColor, 0.5f);
        EmitGlow(position + Vector3.up * 0.14f, 0.48f, WaterColor, 0.32f);
        EmitDroplets(position, 4, 1.65f, WhiteWaterColor, 0.48f);
        EmitStars(position + Vector3.up * 0.16f, 5, WaterColor);
    }

    public void PlayComboInput(Vector3 position, Transform view, int direction, bool correct, float progress)
    {
        float strength = Mathf.Clamp01(progress);
        Color color = !correct ? DangerColor : strength >= 0.99f ? GoldColor : WaterColor;
        Vector3 screenDirection = DirectionVector(view, direction);
        EmitGlow(position + Vector3.up * 0.18f, correct ? 0.34f + strength * 0.2f : 0.52f,
            color, correct ? 0.28f : 0.36f);

        if (correct)
        {
            bool completed = strength >= 0.99f;
            EmitRipple(position, completed ? 1.45f : 0.70f, WhiteWaterColor, completed ? 0.82f : 0.52f);
            EmitDroplets(position, completed ? 15 : 7, completed ? 3.15f : 1.95f, WhiteWaterColor, 0.68f, 1.35f);
            EmitDirectionalGlints(position + Vector3.up * 0.24f, screenDirection, completed ? 9 : 4, color);
            if (completed)
            {
                EmitRipple(position, 0.85f, GoldColor, 0.56f);
                EmitFlare(position + Vector3.up * 0.50f, 1.35f, GoldColor);
            }
        }
        else
        {
            EmitStars(position + Vector3.up * 0.18f, 3, DangerColor);
            EmitDirectionalGlints(position + Vector3.up * 0.18f, -screenDirection, 3, DangerColor);
        }
    }

    public void PlayWaterStruggle(Vector3 position, float intensity)
    {
        float strength = Mathf.Clamp01(intensity);
        EmitRipple(position, Mathf.Lerp(0.95f, 1.55f, strength), WhiteWaterColor, 0.75f);
        EmitGlow(position + Vector3.up * 0.1f, Mathf.Lerp(0.24f, 0.48f, strength), WaterColor, 0.3f);
        EmitDroplets(position, Mathf.RoundToInt(Mathf.Lerp(6f, 12f, strength)),
            Mathf.Lerp(2.1f, 3.4f, strength), WhiteWaterColor, 0.72f, 1.45f);
    }

    public void PlayFishSurge(Vector3 position)
    {
        EmitRipple(position, 1.55f, WhiteWaterColor, 0.78f);
        EmitRipple(position, 0.85f, WaterColor, 0.48f);
        EmitDroplets(position, 14, 3.5f, WhiteWaterColor, 0.75f, 1.5f);
    }

    public void PlayTensionCue(Vector3 position, bool danger)
    {
        if (Time.time < nextTensionCueTime) return;
        nextTensionCueTime = Time.time + 0.75f;
        Color color = danger ? DangerColor : GoldColor;
        EmitGlow(position + Vector3.up * 0.18f, danger ? 0.66f : 0.42f, color, 0.38f);
        EmitStars(position + Vector3.up * 0.2f, danger ? 3 : 2, color);
    }

    public void PlayCatch(Vector3 position)
    {
        EmitRipple(position, 1.45f, WhiteWaterColor, 0.95f);
        EmitGlow(position + Vector3.up * 0.2f, 1.12f, WaterColor, 0.6f);
        EmitDroplets(position, 12, 2.8f, WhiteWaterColor, 0.78f);
        EmitStars(position + Vector3.up * 0.22f, 8, GoldColor);
        EmitFlare(position + Vector3.up * 0.45f, 1f, WhiteWaterColor);
    }

    public void PlayLineSnap(Vector3 position)
    {
        EmitRipple(position, 1.05f, DangerColor, 0.72f);
        EmitGlow(position + Vector3.up * 0.14f, 0.58f, DangerColor, 0.4f);
        EmitDroplets(position, 6, 2f, WhiteWaterColor, 0.55f);
        EmitStars(position + Vector3.up * 0.16f, 3, DangerColor);
    }

    public void PlayFishEscape(Vector3 position)
    {
        EmitRipple(position, 0.62f, WaterColor, 0.55f);
        EmitDroplets(position, 4, 1.35f, WaterColor, 0.45f);
    }

    private ParticleSystem CreateEmitter(string emitterName, Texture2D texture, bool horizontal,
        float gravity, AnimationCurve sizeCurve)
    {
        GameObject emitterObject = new GameObject("FX - " + emitterName);
        emitterObject.transform.SetParent(transform, false);
        ParticleSystem system = emitterObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = 1f;
        main.startSpeed = 0f;
        main.startSize = 1f;
        main.startColor = Color.white;
        main.gravityModifier = gravity;
        main.maxParticles = 96;
        main.stopAction = ParticleSystemStopAction.None;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        color.color = new ParticleSystem.MinMaxGradient(fade);

        ParticleSystemRenderer particleRenderer = emitterObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = horizontal
            ? ParticleSystemRenderMode.HorizontalBillboard
            : ParticleSystemRenderMode.Billboard;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;
        particleRenderer.material = CreateParticleMaterial(texture, emitterName);
        return system;
    }

    private static Material CreateParticleMaterial(Texture2D texture, string materialName)
    {
        Shader shader = Resources.Load<Shader>("DeepBlueVFX/WaterParticle");
        if (shader == null || !shader.isSupported)
        {
            Debug.LogError("Deep Blue water particle shader is missing or unsupported.");
            return null;
        }

        Material material = new Material(shader) { name = "Runtime VFX - " + materialName };
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        material.renderQueue = (int)RenderQueue.Transparent;
        return material;
    }

    private void EmitRipple(Vector3 position, float scale, Color color, float lifetime)
    {
        if (rippleSystem == null) return;
        var particle = new ParticleSystem.EmitParams
        {
            position = new Vector3(position.x, waterSurfaceY + 0.025f, position.z),
            startSize = 0.38f * scale,
            startColor = color,
            startLifetime = lifetime
        };
        rippleSystem.Emit(particle, 1);
    }

    private void EmitGlow(Vector3 position, float scale, Color color, float lifetime)
    {
        if (glowSystem == null) return;
        var particle = new ParticleSystem.EmitParams
        {
            position = position,
            startSize = 0.32f * scale,
            startColor = color,
            startLifetime = lifetime
        };
        glowSystem.Emit(particle, 1);
    }

    private void EmitDroplets(Vector3 position, int count, float speed, Color color, float lifetime, float sizeMultiplier = 1f)
    {
        if (dropletSystem == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = new Vector3(Random.Range(-1f, 1f), Random.Range(0.55f, 1.45f),
                Random.Range(-1f, 1f)).normalized;
            var particle = new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, waterSurfaceY + 0.07f, position.z),
                velocity = direction * Random.Range(speed * 0.55f, speed),
                startSize = Random.Range(0.11f, 0.2f) * sizeMultiplier,
                startColor = color,
                startLifetime = Random.Range(lifetime * 0.75f, lifetime)
            };
            dropletSystem.Emit(particle, 1);
        }
    }

    private void EmitStars(Vector3 position, int count, Color color)
    {
        if (starSystem == null) return;
        for (int i = 0; i < count; i++)
        {
            Vector3 direction = new Vector3(Random.Range(-1f, 1f), Random.Range(0.1f, 1f),
                Random.Range(-1f, 1f)).normalized;
            var particle = new ParticleSystem.EmitParams
            {
                position = position + Random.insideUnitSphere * 0.22f,
                velocity = direction * Random.Range(0.25f, 0.8f),
                startSize = Random.Range(0.11f, 0.2f),
                startColor = color,
                startLifetime = Random.Range(0.32f, 0.62f)
            };
            starSystem.Emit(particle, 1);
        }
    }

    private void EmitFlare(Vector3 position, float scale, Color color)
    {
        if (flareSystem == null) return;
        var particle = new ParticleSystem.EmitParams
        {
            position = position,
            startSize = 0.38f * scale,
            startColor = color,
            startLifetime = 0.32f
        };
        flareSystem.Emit(particle, 1);
    }

    private static Vector3 DirectionVector(Transform view, int direction)
    {
        if (view == null) return Vector3.up;
        switch (direction)
        {
            case 0: return view.up;
            case 1: return view.right;
            case 2: return -view.up;
            case 3: return -view.right;
            default: return view.up;
        }
    }

    private void EmitDirectionalGlints(Vector3 position, Vector3 direction, int count, Color color)
    {
        if (starSystem == null) return;
        Vector3 travel = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.up;
        for (int i = 0; i < count; i++)
        {
            Vector3 spread = Random.insideUnitSphere * 0.18f;
            var particle = new ParticleSystem.EmitParams
            {
                position = position + spread,
                velocity = (travel + Random.insideUnitSphere * 0.26f).normalized * Random.Range(0.55f, 1.15f),
                startSize = Random.Range(0.12f, 0.22f),
                startColor = color,
                startLifetime = Random.Range(0.3f, 0.55f)
            };
            starSystem.Emit(particle, 1);
        }
    }
}
