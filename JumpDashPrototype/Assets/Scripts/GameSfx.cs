using System.Collections.Generic;
using UnityEngine;

public static class GameSfx
{
    private const string ResourceFolder = "JumpDashAudio/Custom/";
    private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
    private static AudioSource source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        source = null;
        Clips.Clear();
    }

    public static void Play(string clipName, float volume = 1f)
    {
        if (string.IsNullOrEmpty(clipName))
            return;

        AudioClip clip;
        if (!Clips.TryGetValue(clipName, out clip))
        {
            clip = Resources.Load<AudioClip>(ResourceFolder + clipName);
            Clips[clipName] = clip;
        }

        if (clip == null)
            return;

        EnsureSource();
        source.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    private static void EnsureSource()
    {
        if (source != null)
            return;

        GameObject player = GameObject.Find("JumpDashSfxPlayer");
        if (player == null)
        {
            player = new GameObject("JumpDashSfxPlayer");
            Object.DontDestroyOnLoad(player);
        }

        source = player.GetComponent<AudioSource>();
        if (source == null)
            source = player.AddComponent<AudioSource>();

        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
    }
}
