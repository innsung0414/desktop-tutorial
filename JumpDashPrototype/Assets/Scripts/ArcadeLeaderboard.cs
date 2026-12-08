using System;
using System.Collections.Generic;
using UnityEngine;

public static class ArcadeLeaderboard
{
    public const int MaxEntries = 5;
    public const int NicknameLimit = 12;
    public const int PointsPerSecond = 100;

    private const string LeaderboardKey = "ArcadeLeaderboardTopFiveV2";
    private const string PreviousLeaderboardKey = "ArcadeLeaderboardTopFiveV1";
    private const string LegacyBestScoreKey = "BestScore";

    [Serializable]
    public sealed class ScoreEntry
    {
        public string nickname;
        public int scorePoints;
        public int survivalSeconds;

        public ScoreEntry()
        {
        }

        public ScoreEntry(string nickname, int scorePoints, int survivalSeconds)
        {
            this.nickname = nickname;
            this.scorePoints = scorePoints;
            this.survivalSeconds = survivalSeconds;
        }
    }

    [Serializable]
    private sealed class SaveData
    {
        public ScoreEntry[] entries;
    }

    [Serializable]
    private sealed class LegacyScoreEntry
    {
        public string nickname = string.Empty;
        public int scoreSeconds = -1;
    }

    [Serializable]
    private sealed class LegacySaveData
    {
        public LegacyScoreEntry[] entries = new LegacyScoreEntry[0];
    }

    public static List<ScoreEntry> Load()
    {
        if (PlayerPrefs.HasKey(LeaderboardKey))
            return LoadCurrent();

        List<ScoreEntry> migrated = MigratePreviousScores();
        if (migrated.Count == 0)
        {
            int legacyBest = Mathf.FloorToInt(PlayerPrefs.GetFloat(LegacyBestScoreKey, 0f));
            if (legacyBest > 0)
                migrated.Add(new ScoreEntry("PLAYER", legacyBest * PointsPerSecond, legacyBest));
        }

        if (migrated.Count > 0)
            Save(migrated);
        return migrated;
    }

    public static int GetQualifyingRank(int scorePoints, IList<ScoreEntry> currentScores)
    {
        if (currentScores == null)
            return 1;

        int insertionIndex = 0;
        while (insertionIndex < currentScores.Count &&
               currentScores[insertionIndex].scorePoints >= scorePoints)
        {
            insertionIndex++;
        }

        return insertionIndex < MaxEntries ? insertionIndex + 1 : -1;
    }

    public static bool Submit(string nickname, int scorePoints, int survivalSeconds, out int rank)
    {
        List<ScoreEntry> scores = Load();
        rank = GetQualifyingRank(scorePoints, scores);
        string cleanNickname = CleanNickname(nickname);
        if (rank < 1 || cleanNickname.Length == 0)
            return false;

        scores.Insert(rank - 1, new ScoreEntry(
            cleanNickname,
            Mathf.Max(0, scorePoints),
            Mathf.Max(0, survivalSeconds)));
        if (scores.Count > MaxEntries)
            scores.RemoveRange(MaxEntries, scores.Count - MaxEntries);

        Save(scores);
        return true;
    }

    public static int BestScorePoints(IList<ScoreEntry> scores)
    {
        return scores != null && scores.Count > 0 ? scores[0].scorePoints : 0;
    }

    private static List<ScoreEntry> LoadCurrent()
    {
        string json = PlayerPrefs.GetString(LeaderboardKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return new List<ScoreEntry>();

        SaveData data = JsonUtility.FromJson<SaveData>(json);
        List<ScoreEntry> scores = new List<ScoreEntry>();
        if (data == null || data.entries == null)
            return scores;

        for (int i = 0; i < data.entries.Length; i++)
        {
            ScoreEntry entry = data.entries[i];
            if (entry == null || entry.scorePoints < 0 || entry.survivalSeconds < 0)
                continue;

            string nickname = CleanNickname(entry.nickname);
            if (nickname.Length == 0)
                continue;

            InsertSorted(scores, new ScoreEntry(nickname, entry.scorePoints, entry.survivalSeconds));
            if (scores.Count > MaxEntries)
                scores.RemoveAt(scores.Count - 1);
        }

        return scores;
    }

    private static List<ScoreEntry> MigratePreviousScores()
    {
        List<ScoreEntry> scores = new List<ScoreEntry>();
        if (!PlayerPrefs.HasKey(PreviousLeaderboardKey))
            return scores;

        string json = PlayerPrefs.GetString(PreviousLeaderboardKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return scores;

        LegacySaveData data = JsonUtility.FromJson<LegacySaveData>(json);
        if (data == null || data.entries == null)
            return scores;

        for (int i = 0; i < data.entries.Length; i++)
        {
            LegacyScoreEntry entry = data.entries[i];
            if (entry == null || entry.scoreSeconds <= 0)
                continue;

            string nickname = CleanNickname(entry.nickname);
            if (nickname.Length == 0)
                continue;

            int seconds = Mathf.Max(0, entry.scoreSeconds);
            InsertSorted(scores, new ScoreEntry(nickname, seconds * PointsPerSecond, seconds));
            if (scores.Count > MaxEntries)
                scores.RemoveAt(scores.Count - 1);
        }

        return scores;
    }

    private static void InsertSorted(List<ScoreEntry> scores, ScoreEntry entry)
    {
        int index = 0;
        while (index < scores.Count && scores[index].scorePoints >= entry.scorePoints)
            index++;

        scores.Insert(index, entry);
    }

    private static string CleanNickname(string nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname))
            return string.Empty;

        string clean = nickname.Trim();
        return clean.Length > NicknameLimit ? clean.Substring(0, NicknameLimit) : clean;
    }

    private static void Save(List<ScoreEntry> scores)
    {
        SaveData data = new SaveData { entries = scores.ToArray() };
        PlayerPrefs.SetString(LeaderboardKey, JsonUtility.ToJson(data));
        int bestSurvivalSeconds = Mathf.FloorToInt(PlayerPrefs.GetFloat(LegacyBestScoreKey, 0f));
        for (int i = 0; i < scores.Count; i++)
            bestSurvivalSeconds = Mathf.Max(bestSurvivalSeconds, scores[i].survivalSeconds);
        PlayerPrefs.SetFloat(LegacyBestScoreKey, bestSurvivalSeconds);
        PlayerPrefs.Save();
    }
}

