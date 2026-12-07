using System;
using System.Globalization;
using UnityEngine;

/// <summary>작은 일일 목표로 낚시와 장비 구매 루프를 이어 줍니다.</summary>
public static class DeepBlueFishingRequest
{
    private const string Prefix = "DeepBlue.v1.Request.";
    private const string DateKey = Prefix + "Date";
    private const string TypeKey = Prefix + "Type";
    private const string ProgressKey = Prefix + "Progress";
    private const string CompleteKey = Prefix + "Complete";

    public readonly struct Snapshot
    {
        public readonly string Date;
        public readonly string Description;
        public readonly int Progress;
        public readonly int Target;
        public readonly int RewardCredits;
        public readonly bool IsComplete;

        public float Normalized => Target > 0 ? Mathf.Clamp01(Progress / (float)Target) : 1f;
        public string Summary => IsComplete
            ? $"완료 · 보상 {RewardCredits} C 수령"
            : $"{Description}  {Progress}/{Target}";

        public Snapshot(string date, string description, int progress, int target, int rewardCredits, bool isComplete)
        {
            Date = date;
            Description = description;
            Progress = progress;
            Target = target;
            RewardCredits = rewardCredits;
            IsComplete = isComplete;
        }
    }

    public static Snapshot Read()
    {
        EnsureToday();
        int type = Mathf.Clamp(PlayerPrefs.GetInt(TypeKey, 0), 0, 2);
        int target = type == 0 ? 2 : 1;
        bool complete = PlayerPrefs.GetInt(CompleteKey, 0) == 1;
        int progress = Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 0), 0, target);
        if (complete) progress = target;

        return new Snapshot(
            PlayerPrefs.GetString(DateKey, Today()),
            DescriptionFor(type),
            progress,
            target,
            RewardFor(type),
            complete);
    }

    /// <returns>True only when this catch completes today's request.</returns>
    public static bool RegisterCatch(Sprite fish, float weightKg, bool perfectHook)
    {
        Snapshot request = Read();
        if (request.IsComplete || fish == null) return false;

        int type = Mathf.Clamp(PlayerPrefs.GetInt(TypeKey, 0), 0, 2);
        bool qualifies;
        switch (type)
        {
            case 0:
                qualifies = true;
                break;
            case 1:
                qualifies = perfectHook;
                break;
            default:
                Vector2 weightRange = DeepBlueFishDetails.WeightRange(fish.name);
                qualifies = weightKg >= Mathf.Lerp(weightRange.x, weightRange.y, 0.5f);
                break;
        }

        if (!qualifies) return false;

        int progress = Mathf.Min(request.Target, request.Progress + 1);
        bool completed = progress >= request.Target;
        PlayerPrefs.SetInt(ProgressKey, progress);
        if (completed)
        {
            PlayerPrefs.SetInt(CompleteKey, 1);
            DeepBlueProfile.GrantCredits(request.RewardCredits);
        }
        DeepBlueProfile.Save();
        return completed;
    }

    private static void EnsureToday()
    {
        string today = Today();
        if (PlayerPrefs.GetString(DateKey, string.Empty) == today) return;

        // The local calendar day rotates the request without an online service.
        int dayNumber = (int)(DateTime.Today.Ticks / TimeSpan.TicksPerDay);
        PlayerPrefs.SetString(DateKey, today);
        PlayerPrefs.SetInt(TypeKey, dayNumber % 3);
        PlayerPrefs.SetInt(ProgressKey, 0);
        PlayerPrefs.SetInt(CompleteKey, 0);
        DeepBlueProfile.Save();
    }

    private static string Today() => DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static string DescriptionFor(int type)
    {
        switch (type)
        {
            case 0: return "물고기 2마리 낚기";
            case 1: return "완벽한 챔질로 낚기";
            default: return "종별 평균 이상 개체 낚기";
        }
    }

    private static int RewardFor(int type)
    {
        switch (type)
        {
            case 0: return 65;
            case 1: return 100;
            default: return 80;
        }
    }
}
