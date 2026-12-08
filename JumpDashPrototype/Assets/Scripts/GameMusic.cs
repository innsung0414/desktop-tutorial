using UnityEngine;

/// <summary>Shares one looping title/ride mix across the attract screen, run and retries.</summary>
public sealed class GameMusic : MonoBehaviour
{
    private const float FadeSeconds = 1.6f;
    private const float TitleVolume = 0.48f;
    private const float RideVolume = 0.65f;
    private static GameMusic instance;

    private AudioSource title;
    private AudioSource ride;
    private AudioSource lift;
    private double rideStart;
    private float tension;
    private bool wantsRide;
    private bool started;
    private float mix;
    private float entrance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => instance = null;

    public static void PlayTitle() => Select(false);
    public static void PlayRide() => Select(true);

    public static void SetRunTime(float seconds)
    {
        if (instance != null)
            instance.tension = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 90f, seconds));
    }

    private static void Select(bool playRide)
    {
        if (instance == null)
        {
            instance = FindFirstObjectByType<GameMusic>();
            if (instance == null)
            {
                var player = new GameObject("JumpDashMusicPlayer");
                DontDestroyOnLoad(player);
                instance = player.AddComponent<GameMusic>();
            }
        }
        instance.wantsRide = playRide;
        instance.tension = 0f;
    }

    private void Awake()
    {
        AudioListener.volume = PauseMenu.SavedMasterVolume;
        title = CreateSource("music_ridgeline_title");
        ride = CreateSource("music_ridgeline_ride");
        lift = CreateSource("music_ridgeline_lift");
    }

    private AudioSource CreateSource(string resource)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        source.volume = 0f;
        source.clip = Resources.Load<AudioClip>("JumpDashAudio/Custom/" + resource);
        if (source.clip == null)
            Debug.LogError("Missing JumpDash music clip: " + resource, this);
        else if (source.clip.loadState == AudioDataLoadState.Unloaded)
            source.clip.LoadAudioData();
        return source;
    }

    private void Update()
    {
        AudioSource incoming = wantsRide ? ride : title;
        if (incoming.clip == null || incoming.clip.loadState != AudioDataLoadState.Loaded)
            return;

        if (wantsRide && !ride.isPlaying && rideStart == 0)
        {
            if (lift.clip != null && lift.clip.loadState == AudioDataLoadState.Loading)
                return;

            rideStart = AudioSettings.dspTime + 0.075;
            ride.PlayScheduled(rideStart);
            if (lift.clip != null && lift.clip.loadState == AudioDataLoadState.Loaded)
                lift.PlayScheduled(rideStart);
        }
        else if (!wantsRide && !title.isPlaying)
            title.Play();

        if (wantsRide && AudioSettings.dspTime < rideStart)
            return;

        float target = wantsRide ? 1f : 0f;
        if (!started)
        {
            mix = target;
            started = true;
        }
        // A long scene-load frame should not skip the audible part of either fade.
        float step = Mathf.Min(Time.unscaledDeltaTime, .08f);
        mix = Mathf.MoveTowards(mix, target, step / FadeSeconds);
        entrance = Mathf.MoveTowards(entrance, 1f, step / 0.45f);
        float angle = mix * Mathf.PI * 0.5f;
        title.volume = mix == 1f ? 0f : Mathf.Cos(angle) * TitleVolume * entrance;
        ride.volume = Mathf.Sin(angle) * RideVolume * entrance;
        lift.volume = ride.volume * .7f * tension;
        if (mix == 1f && title.isPlaying)
            title.Stop();
        else if (!wantsRide && mix == 0f && rideStart != 0)
        {
            ride.Stop();
            lift.Stop();
            rideStart = 0;
        }
    }
}
