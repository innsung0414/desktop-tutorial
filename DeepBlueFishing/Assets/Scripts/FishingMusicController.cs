using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(FishingGameController))]
public sealed class FishingMusicController : MonoBehaviour
{
    private FishingGameController fishing;
    private AudioSource lakeside;
    private AudioSource rhythm;
    private AudioSource result;
    private AudioClip catchMusic;
    private AudioClip recordMusic;
    private bool showedCatch;

    private void Awake()
    {
        fishing = GetComponent<FishingGameController>();
        lakeside = CreateSource("Lakeside", true);
        rhythm = CreateSource("Reeling", true);
        result = CreateSource(null, false);
        catchMusic = Resources.Load<AudioClip>("DeepBlueMusic/Catch");
        recordMusic = Resources.Load<AudioClip>("DeepBlueMusic/Record");
    }

    private void OnEnable()
    {
        double start = AudioSettings.dspTime + 0.15;
        if (lakeside.clip != null) lakeside.PlayScheduled(start);
        if (rhythm.clip != null) rhythm.PlayScheduled(start);
    }

    private void Update()
    {
        bool menuOpen = DeepBlueMenus.BlocksGameplay;
        bool active = fishing.isActiveAndEnabled && !menuOpen;
        bool caught = fishing.IsResultVisible && fishing.DidCatchFish;
        if (active && caught && !showedCatch)
        {
            AudioClip cue = fishing.IsNewWeightRecord && !fishing.IsFirstDiscovery && recordMusic != null
                ? recordMusic : catchMusic;
            if (cue != null) result.PlayOneShot(cue, 0.32f);
        }
        showedCatch = caught;

        float baseVolume = 0.32f;
        if (!active) baseVolume = 0.13f;
        else if (fishing.IsBiteActive || result.isPlaying) baseVolume = 0.16f;
        else if (fishing.IsReeling) baseVolume = 0.25f;

        float rhythmVolume = active && fishing.IsReeling && !fishing.IsFishSurging ? 0.38f : 0f;
        lakeside.volume = Mathf.MoveTowards(lakeside.volume, baseVolume, Time.unscaledDeltaTime * 0.65f);
        rhythm.volume = Mathf.MoveTowards(rhythm.volume, rhythmVolume, Time.unscaledDeltaTime * 2.5f);
    }

    private void OnDisable()
    {
        lakeside.Stop();
        rhythm.Stop();
        result.Stop();
        lakeside.volume = 0f;
        rhythm.volume = 0f;
    }

    private AudioSource CreateSource(string clipName, bool loop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        source.volume = loop ? 0f : 1f;
        if (clipName != null) source.clip = Resources.Load<AudioClip>("DeepBlueMusic/" + clipName);
        return source;
    }
}
