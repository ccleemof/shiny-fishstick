using UnityEditor;
using UnityEngine;
using CloudOnce;

[InitializeOnLoad]
public static class ClearAchievements
{
    static ClearAchievements()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
            Clear();
    }

    [MenuItem("Tools/FakeCloudOnce/Clear Achievements")]
    private static void Clear()
    {
        var list = AssetDatabase.LoadAssetAtPath<AchievementList>(
            "Assets/Achievements.asset"
        );

        if (list == null)
        {
            Debug.LogError("[ClearAchievements] Could not load Assets/Achievements.asset");
            return;
        }

        int count = 0;

        foreach (var entry in list.Entries)
        {
            if (string.IsNullOrEmpty(entry.ID))
                continue;

            PlayerPrefs.DeleteKey($"ach_{entry.ID}_progress");
            PlayerPrefs.DeleteKey($"ach_{entry.ID}_earned");
            PlayerPrefs.DeleteKey($"ach_{entry.ID}_earnedAt");

            count++;
        }

        PlayerPrefs.Save();

        Debug.Log($"[ClearAchievements] Cleared {count} achievements.");
    }
}