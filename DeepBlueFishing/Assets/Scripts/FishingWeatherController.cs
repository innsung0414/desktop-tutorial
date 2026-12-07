using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 현재 낚시 지역의 분위기에 맞춰 조명, 안개, 비를 전환합니다.
/// 지역은 씬 이름으로 기본 판별하고, 이후 낚시터 이동 시스템에서 SetArea를 호출할 수 있습니다.
/// </summary>
[DisallowMultipleComponent]
public sealed class FishingWeatherController : MonoBehaviour
{
    private enum FishingRegion { ForestLake, Coast, MountainLake }
    private enum WeatherKind { Clear, Mist, LightRain, CoastalWind }

    private struct WeatherSnapshot
    {
        public float ridgeHeight;
        public float skyRotation;
        public Color skyTint;
        public float sunIntensity;
        public float exposure;
        public float fogDensity;
        public float rainRate;
        public float windStrength;
        public float waterWindStrength;
        public float waterWaveSpeed;
        public Color sunColor;
        public Color fogColor;
        public Color ambientSkyColor;
    }

    [Header("날씨 전환")]
    [SerializeField, Min(5f)] private float firstChangeDelaySeconds = 34f;
    [SerializeField] private Vector2 weatherHoldSeconds = new Vector2(38f, 54f);
    [SerializeField, Min(0.5f)] private float transitionSeconds = 7f;
    [SerializeField, Range(0f, 200f)] private float rainParticleRate = 92f;

    [SerializeField, Min(15f)] private float landscapeDuration = 90f;
    private float nextLandscapeTime;
    private Material originalSky;
    private Material runtimeSky;
    private Transform distantRidges;
    private Vector3 baseRidgeScale;
    private FishingRegion region;
    private string activeSceneName;
    private int weatherStep;
    private float nextWeatherChangeTime;
    private float transitionStartedAt;
    private bool isTransitioning;
    private WeatherSnapshot currentWeather;
    private WeatherSnapshot transitionFrom;
    private WeatherSnapshot transitionTo;

    private Light sun;
    private float baseSunIntensity;
    private Color baseSunColor;
    private bool baseFogEnabled;
    private float baseFogDensity;
    private Color baseFogColor;
    private Color baseAmbientSkyColor;
    private Volume sceneVolume;
    private VolumeProfile originalProfile;
    private VolumeProfile runtimeProfile;
    private ColorAdjustments colorAdjustments;
    private float baseExposure;
    private Renderer waterRenderer;
    private Material originalWaterMaterial;
    private Material runtimeWaterMaterial;
    private float baseWaterWindStrength = 0.2f;
    private float baseWaterWaveSpeed = 1f;
    private ParticleSystem rainSystem;
    private ParticleSystem.VelocityOverLifetimeModule rainWind;
    private Material rainMaterial;

    public string CurrentAreaName => RegionName(region);
    public string CurrentWeatherName { get; private set; } = "맑음";

    private void Awake()
    {
        activeSceneName = SceneManager.GetActiveScene().name;
        region = ResolveRegion(activeSceneName);
        nextLandscapeTime = Time.time + landscapeDuration;
        originalSky = RenderSettings.skybox;
        if (originalSky != null && originalSky.HasProperty("_Tint") && originalSky.HasProperty("_Rotation"))
        {
            runtimeSky = new Material(originalSky);
            RenderSettings.skybox = runtimeSky;
        }
        distantRidges = GameObject.Find("Distant mountain ridges")?.transform;
        if (distantRidges != null) baseRidgeScale = distantRidges.localScale;
        CaptureSceneLighting();
        rainSystem = CreateRainSystem();

        currentWeather = SnapshotFor(WeatherKind.Clear);
        ApplyWeather(currentWeather);
        nextWeatherChangeTime = Time.time + firstChangeDelaySeconds;
    }

    private void OnEnable()
    {
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
    }

    private void Update()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != activeSceneName)
        {
            activeSceneName = sceneName;
            SetArea(sceneName);
        }

        if (Time.time >= nextLandscapeTime)
        {
            FishingRegion next = region == FishingRegion.ForestLake ? FishingRegion.Coast
                : region == FishingRegion.Coast ? FishingRegion.MountainLake : FishingRegion.ForestLake;
            ChangeRegion(next);
        }
        if (!isTransitioning && Time.time >= nextWeatherChangeTime)
        {
            BeginTransition(NextWeatherKind());
            nextWeatherChangeTime = Time.time + Random.Range(weatherHoldSeconds.x, weatherHoldSeconds.y);
        }

        if (isTransitioning)
        {
            float progress = Mathf.Clamp01((Time.time - transitionStartedAt) / transitionSeconds);
            currentWeather = Lerp(transitionFrom, transitionTo, Mathf.SmoothStep(0f, 1f, progress));
            ApplyWeather(currentWeather);
            if (progress >= 1f)
            {
                isTransitioning = false;
                currentWeather = transitionTo;
                ApplyWeather(currentWeather);
            }
        }
    }

    /// <summary>다른 낚시터 씬으로 이동할 때 지역 이름 또는 씬 이름을 넘겨 날씨 프리셋을 바꿉니다.</summary>
    public void SetArea(string areaOrSceneName)
    {
        ChangeRegion(ResolveRegion(areaOrSceneName));
    }

    private void ChangeRegion(FishingRegion nextRegion)
    {
        nextLandscapeTime = Time.time + landscapeDuration;
        if (nextRegion == region) return;

        region = nextRegion;
        weatherStep = 0;
        CurrentWeatherName = "맑음";
        BeginTransition(WeatherKind.Clear);
        nextWeatherChangeTime = Time.time + firstChangeDelaySeconds;
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        activeSceneName = next.name;
        SetArea(next.name);
    }

    private void CaptureSceneLighting()
    {
        sun = RenderSettings.sun;
        if (sun == null) sun = FindFirstObjectByType<Light>();
        baseSunIntensity = sun != null ? sun.intensity : 1.45f;
        baseSunColor = sun != null ? sun.color : Color.white;

        baseFogEnabled = RenderSettings.fog;
        baseFogDensity = RenderSettings.fogDensity > 0f ? RenderSettings.fogDensity : 0.0036f;
        baseFogColor = RenderSettings.fogColor;
        baseAmbientSkyColor = RenderSettings.ambientSkyColor;

        GameObject waterObject = GameObject.Find("Lake Water");
        waterRenderer = waterObject != null ? waterObject.GetComponent<Renderer>() : null;
        originalWaterMaterial = waterRenderer != null ? waterRenderer.sharedMaterial : null;
        if (originalWaterMaterial != null
            && (originalWaterMaterial.HasProperty("_WindStrength") || originalWaterMaterial.HasProperty("_WaveSpeed")))
        {
            runtimeWaterMaterial = new Material(originalWaterMaterial)
            {
                name = originalWaterMaterial.name + " (Runtime Weather)",
                hideFlags = HideFlags.DontSave
            };
            waterRenderer.sharedMaterial = runtimeWaterMaterial;
            if (runtimeWaterMaterial.HasProperty("_WindStrength"))
                baseWaterWindStrength = runtimeWaterMaterial.GetFloat("_WindStrength");
            if (runtimeWaterMaterial.HasProperty("_WaveSpeed"))
                baseWaterWaveSpeed = runtimeWaterMaterial.GetFloat("_WaveSpeed");
        }

        sceneVolume = FindFirstObjectByType<Volume>();
        if (sceneVolume == null || sceneVolume.sharedProfile == null) return;

        originalProfile = sceneVolume.sharedProfile;
        runtimeProfile = Instantiate(originalProfile);
        runtimeProfile.name = originalProfile.name + " (Runtime Weather)";
        runtimeProfile.hideFlags = HideFlags.DontSave;
        sceneVolume.sharedProfile = runtimeProfile;
        if (!runtimeProfile.TryGet(out colorAdjustments))
            colorAdjustments = runtimeProfile.Add<ColorAdjustments>(true);
        colorAdjustments.postExposure.overrideState = true;
        baseExposure = colorAdjustments.postExposure.value;
    }

    private ParticleSystem CreateRainSystem()
    {
        Camera camera = Camera.main;
        if (camera == null) camera = FindFirstObjectByType<Camera>();
        if (camera == null) return null;

        GameObject rainObject = new GameObject("Weather Rain - " + RegionName(region));
        rainObject.transform.SetParent(camera.transform, false);
        rainObject.transform.localPosition = new Vector3(0f, 3.6f, 0f);

        ParticleSystem system = rainObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
        main.startColor = new Color(0.68f, 0.84f, 1f, 0.5f);
        main.maxParticles = 560;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 0.5f, 24f);

        rainWind = system.velocityOverLifetime;
        rainWind.enabled = true;
        rainWind.space = ParticleSystemSimulationSpace.Local;
        rainWind.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        rainWind.y = new ParticleSystem.MinMaxCurve(-12f, -9f);

        ParticleSystemRenderer particleRenderer = rainObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.velocityScale = 0.035f;
        particleRenderer.lengthScale = 1.8f;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        Shader shader = Resources.Load<Shader>("DeepBlueVFX/WaterParticle");

        if (shader != null && shader.isSupported)
        {
            rainMaterial = new Material(shader) { name = "Runtime VFX - Rain" };

            if (rainMaterial.HasProperty("_BaseMap")) rainMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (rainMaterial.HasProperty("_BaseColor")) rainMaterial.SetColor("_BaseColor", Color.white);
            rainMaterial.renderQueue = (int)RenderQueue.Transparent;
            particleRenderer.material = rainMaterial;
        }

        system.Play();
        return system;
    }

    private void BeginTransition(WeatherKind next)
    {
        transitionFrom = currentWeather;
        transitionTo = SnapshotFor(next);
        transitionStartedAt = Time.time;
        isTransitioning = true;
        CurrentWeatherName = WeatherName(next);
    }

    private WeatherKind NextWeatherKind()
    {
        WeatherKind next;
        if (region == FishingRegion.Coast)
        {
            next = weatherStep % 3 == 0 ? WeatherKind.CoastalWind
                : weatherStep % 3 == 1 ? WeatherKind.LightRain : WeatherKind.Clear;
        }
        else
        {
            next = weatherStep % 4 == 0 ? WeatherKind.Mist
                : weatherStep % 4 == 1 ? WeatherKind.LightRain
                : weatherStep % 4 == 2 ? WeatherKind.CoastalWind : WeatherKind.Clear;
        }
        weatherStep++;
        return next;
    }

    private WeatherSnapshot SnapshotFor(WeatherKind kind)
    {
        WeatherSnapshot snapshot = WeatherForRegion(kind);
        bool coast = region == FishingRegion.Coast;
        bool alpine = region == FishingRegion.MountainLake;
        snapshot.ridgeHeight = coast ? 0.27f : alpine ? 1.48f : 1f;
        snapshot.skyRotation = (originalSky != null && runtimeSky != null ? originalSky.GetFloat("_Rotation") : 0f)
            + (coast ? 55f : alpine ? -35f : 0f);
        Color tint = runtimeSky != null ? originalSky.GetColor("_Tint") : Color.gray;
        snapshot.skyTint = tint * (coast ? new Color(1.35f, 0.78f, 0.62f)
            : alpine ? new Color(0.75f, 0.95f, 1.24f) : Color.white);
        snapshot.fogColor = Color.Lerp(snapshot.fogColor, RegionSunTint(region), coast || alpine ? 0.28f : 0f);
        return snapshot;
    }

    private WeatherSnapshot WeatherForRegion(WeatherKind kind)
    {
        Color regionTint = RegionFogTint(region);
        switch (kind)
        {
            case WeatherKind.Mist:
                return new WeatherSnapshot
                {
                    sunIntensity = baseSunIntensity * 1.01f,
                    sunColor = Color.Lerp(baseSunColor, RegionSunTint(region), 0.2f),
                    exposure = baseExposure + 0.02f,
                    fogDensity = Mathf.Max(0.0048f, baseFogDensity * 1.38f),
                    fogColor = Color.Lerp(baseFogColor, regionTint, 0.28f),
                    ambientSkyColor = Color.Lerp(baseAmbientSkyColor, regionTint, 0.2f),
                    windStrength = 0.4f,
                    waterWindStrength = Mathf.Clamp(baseWaterWindStrength * 0.9f + 0.05f, 0f, 1.5f),
                    waterWaveSpeed = baseWaterWaveSpeed * 0.9f
                };
            case WeatherKind.LightRain:
                return new WeatherSnapshot
                {
                    sunIntensity = baseSunIntensity * 0.93f,
                    sunColor = Color.Lerp(RegionSunTint(region), new Color(0.62f, 0.74f, 0.86f), 0.42f),
                    exposure = baseExposure - 0.05f,
                    fogDensity = Mathf.Max(0.0044f, baseFogDensity * 1.24f),
                    fogColor = Color.Lerp(baseFogColor, new Color(0.43f, 0.61f, 0.7f), 0.26f),
                    ambientSkyColor = Color.Lerp(baseAmbientSkyColor, regionTint, 0.1f),
                    rainRate = rainParticleRate,
                    windStrength = region == FishingRegion.Coast ? 2.3f : 1.1f,
                    waterWindStrength = Mathf.Clamp(baseWaterWindStrength
                        * (region == FishingRegion.Coast ? 2.5f : 1.6f) + 0.2f, 0f, 1.5f),
                    waterWaveSpeed = baseWaterWaveSpeed * 1.25f
                };
            case WeatherKind.CoastalWind:
                return new WeatherSnapshot
                {
                    sunIntensity = baseSunIntensity * 1.02f,
                    sunColor = Color.Lerp(RegionSunTint(region), Color.white, 0.12f),
                    exposure = baseExposure + 0.01f,
                    fogDensity = baseFogDensity * 0.92f,
                    fogColor = Color.Lerp(baseFogColor, regionTint, 0.16f),
                    ambientSkyColor = Color.Lerp(baseAmbientSkyColor, regionTint, 0.12f),
                    windStrength = 2.8f,
                    waterWindStrength = Mathf.Clamp(baseWaterWindStrength * 3.4f + 0.4f, 0f, 1.5f),
                    waterWaveSpeed = baseWaterWaveSpeed * 1.55f
                };
            default:
                return new WeatherSnapshot
                {
                    sunIntensity = baseSunIntensity * 1.04f,
                    sunColor = RegionSunTint(region),
                    exposure = baseExposure + 0.04f,
                    fogDensity = Mathf.Max(0.0003f, baseFogDensity * 0.48f),
                    fogColor = baseFogColor,
                    ambientSkyColor = Color.Lerp(baseAmbientSkyColor, regionTint, 0.08f),
                    waterWindStrength = baseWaterWindStrength * 0.55f,
                    waterWaveSpeed = baseWaterWaveSpeed * 0.78f
                };
        }
    }

    private void ApplyWeather(WeatherSnapshot snapshot)
    {
        if (distantRidges != null)
            distantRidges.localScale = Vector3.Scale(baseRidgeScale, new Vector3(1f, snapshot.ridgeHeight, 1f));
        if (runtimeSky != null)
        {
            runtimeSky.SetColor("_Tint", snapshot.skyTint);
            runtimeSky.SetFloat("_Rotation", snapshot.skyRotation);
        }
        RenderSettings.fog = true;
        RenderSettings.fogColor = snapshot.fogColor;
        RenderSettings.fogDensity = snapshot.fogDensity;
        RenderSettings.ambientSkyColor = snapshot.ambientSkyColor;
        if (sun != null)
        {
            sun.intensity = snapshot.sunIntensity;
            sun.color = snapshot.sunColor;
        }
        if (colorAdjustments != null) colorAdjustments.postExposure.value = snapshot.exposure;

        if (runtimeWaterMaterial != null)
        {
            if (runtimeWaterMaterial.HasProperty("_WindStrength"))
                runtimeWaterMaterial.SetFloat("_WindStrength", snapshot.waterWindStrength);
            if (runtimeWaterMaterial.HasProperty("_WaveSpeed"))
                runtimeWaterMaterial.SetFloat("_WaveSpeed", snapshot.waterWaveSpeed);
        }

        if (rainSystem != null)
        {
            ParticleSystem.EmissionModule emission = rainSystem.emission;
            emission.rateOverTime = snapshot.rainRate;
            rainWind.x = new ParticleSystem.MinMaxCurve(-snapshot.windStrength * 0.35f, snapshot.windStrength * 0.35f);
        }
    }

    private static WeatherSnapshot Lerp(WeatherSnapshot from, WeatherSnapshot to, float t)
    {
        return new WeatherSnapshot
        {
            ridgeHeight = Mathf.Lerp(from.ridgeHeight, to.ridgeHeight, t),
            skyTint = Color.Lerp(from.skyTint, to.skyTint, t),
            skyRotation = Mathf.LerpAngle(from.skyRotation, to.skyRotation, t),
            sunIntensity = Mathf.Lerp(from.sunIntensity, to.sunIntensity, t),
            exposure = Mathf.Lerp(from.exposure, to.exposure, t),
            fogDensity = Mathf.Lerp(from.fogDensity, to.fogDensity, t),
            rainRate = Mathf.Lerp(from.rainRate, to.rainRate, t),
            windStrength = Mathf.Lerp(from.windStrength, to.windStrength, t),
            waterWindStrength = Mathf.Lerp(from.waterWindStrength, to.waterWindStrength, t),
            waterWaveSpeed = Mathf.Lerp(from.waterWaveSpeed, to.waterWaveSpeed, t),
            sunColor = Color.Lerp(from.sunColor, to.sunColor, t),
            fogColor = Color.Lerp(from.fogColor, to.fogColor, t),
            ambientSkyColor = Color.Lerp(from.ambientSkyColor, to.ambientSkyColor, t)
        };
    }

    private static FishingRegion ResolveRegion(string source)
    {
        string value = (source ?? string.Empty).ToLowerInvariant();
        if (value.Contains("coast") || value.Contains("sea") || value.Contains("ocean") || value.Contains("바다"))
            return FishingRegion.Coast;
        if (value.Contains("mountain") || value.Contains("alpine") || value.Contains("산"))
            return FishingRegion.MountainLake;
        return FishingRegion.ForestLake;
    }

    private static string RegionName(FishingRegion value)
    {
        switch (value)
        {
            case FishingRegion.Coast: return "노을빛 해안";
            case FishingRegion.MountainLake: return "푸른 산악 호수";
            default: return "숲속 호수";
        }
    }

    private string WeatherName(WeatherKind value)
    {
        switch (value)
        {
            case WeatherKind.Mist: return "물안개";
            case WeatherKind.LightRain: return "약한 비";
            case WeatherKind.CoastalWind: return region == FishingRegion.Coast ? "해풍" : "강한 바람";
            default: return "맑음";
        }
    }

    private static Color RegionFogTint(FishingRegion value)
    {
        switch (value)
        {
            case FishingRegion.Coast: return new Color(0.48f, 0.69f, 0.75f);
            case FishingRegion.MountainLake: return new Color(0.59f, 0.7f, 0.84f);
            default: return new Color(0.55f, 0.68f, 0.72f);
        }
    }

    private static Color RegionSunTint(FishingRegion value)
    {
        switch (value)
        {
            case FishingRegion.Coast: return new Color(1f, 0.78f, 0.61f);
            case FishingRegion.MountainLake: return new Color(0.86f, 0.93f, 1f);
            default: return new Color(1f, 0.9f, 0.77f);
        }
    }

    private void OnDestroy()
    {
        if (distantRidges != null) distantRidges.localScale = baseRidgeScale;
        if (runtimeSky != null)
        {
            if (RenderSettings.skybox == runtimeSky) RenderSettings.skybox = originalSky;
            Destroy(runtimeSky);
        }
        RenderSettings.fog = baseFogEnabled;
        RenderSettings.fogColor = baseFogColor;
        RenderSettings.fogDensity = baseFogDensity;
        RenderSettings.ambientSkyColor = baseAmbientSkyColor;
        if (sun != null)
        {
            sun.intensity = baseSunIntensity;
            sun.color = baseSunColor;
        }

        if (sceneVolume != null && originalProfile != null && sceneVolume.sharedProfile == runtimeProfile)
            sceneVolume.sharedProfile = originalProfile;
        if (waterRenderer != null && originalWaterMaterial != null
            && waterRenderer.sharedMaterial == runtimeWaterMaterial)
            waterRenderer.sharedMaterial = originalWaterMaterial;
        if (runtimeProfile != null) Destroy(runtimeProfile);
        if (runtimeWaterMaterial != null) Destroy(runtimeWaterMaterial);
        if (rainMaterial != null) Destroy(rainMaterial);
    }

}
