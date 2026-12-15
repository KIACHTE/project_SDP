using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>One save slot. Stored as JSON in persistentDataPath/saves/&lt;id&gt;.json.</summary>
[Serializable]
public class SaveData
{
    public string id;
    public int caseNumber;
    public string createdAtUtc;
    public string lastPlayedAtUtc;
    public float playTimeSeconds;
    public string sceneName;

    public bool hasPlayerPose;
    public Vector3 playerPosition;
    public float playerYaw;

    public DateTime LastPlayedLocal => ParseUtc(lastPlayedAtUtc).ToLocalTime();

    private static DateTime ParseUtc(string s)
    {
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime d)
            ? d : DateTime.MinValue;
    }
}

/// <summary>
/// Minimal save system: create a fresh save, list existing saves, load one as the current session,
/// and write the current session back to disk.
/// </summary>
public static class SaveSystem
{
    /// <summary>The save the running game session belongs to (null when a scene is started directly in the editor).</summary>
    public static SaveData Current { get; private set; }

    private static string Folder => Path.Combine(Application.persistentDataPath, "saves");

    public static SaveData CreateNew(string sceneName)
    {
        string now = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        var data = new SaveData
        {
            id = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture),
            caseNumber = NextCaseNumber(),
            createdAtUtc = now,
            lastPlayedAtUtc = now,
            sceneName = sceneName,
        };
        Write(data);
        Current = data;
        return data;
    }

    public static void SetCurrent(SaveData data) => Current = data;

    /// <summary>Writes the current session to disk (no-op if there is none).</summary>
    public static void SaveCurrent()
    {
        if (Current == null) return;
        Current.lastPlayedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
        Write(Current);
    }

    /// <summary>All saves, most recently played first.</summary>
    public static List<SaveData> ListSaves()
    {
        var list = new List<SaveData>();
        if (!Directory.Exists(Folder)) return list;
        foreach (string file in Directory.GetFiles(Folder, "*.json"))
        {
            try
            {
                SaveData d = JsonUtility.FromJson<SaveData>(File.ReadAllText(file));
                if (d != null && !string.IsNullOrEmpty(d.id)) list.Add(d);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Skipping unreadable save '{file}': {e.Message}");
            }
        }
        list.Sort((a, b) => b.LastPlayedLocal.CompareTo(a.LastPlayedLocal));
        return list;
    }

    /// <summary>Removes a save from disk. Clears <see cref="Current"/> if it was that save.</summary>
    public static void Delete(SaveData data)
    {
        if (data == null || string.IsNullOrEmpty(data.id)) return;
        string path = Path.Combine(Folder, data.id + ".json");
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[SaveSystem] Could not delete save '{path}': {e.Message}");
        }
        if (Current != null && Current.id == data.id) Current = null;
    }

    public static bool HasSaves() => Directory.Exists(Folder) && Directory.GetFiles(Folder, "*.json").Length > 0;

    private static int NextCaseNumber()
    {
        int max = 0;
        foreach (SaveData d in ListSaves()) max = Mathf.Max(max, d.caseNumber);
        return max + 1;
    }

    private static void Write(SaveData data)
    {
        Directory.CreateDirectory(Folder);
        string path = Path.Combine(Folder, data.id + ".json");
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path); // write-then-swap so a crash mid-write never corrupts the slot
    }
}
