using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CloudOnce;
using UnityEngine;
using static CloudOnce.AchievementList;

public class CloudOnceManager : MonoBehaviour
{
    public static CloudOnceManager Instance { get; private set; }

    public AchievementList Achievements;

    [SerializeField]
    private AudioClip achievementUnlocked;

    [SerializeField]
    private AchievementNotification achievement;

    private readonly Dictionary<string, int> progressThresholds =
        new Dictionary<string, int>();

    private readonly HashSet<string> incrementalUnlocks =
        new HashSet<string>();

    private readonly ConcurrentQueue<Action> mainThreadQueue =
        new ConcurrentQueue<Action>();

    private readonly object stateLock =
        new object();

    private AudioSource audioSource;

    private CancellationTokenSource cancellation;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            SetupAudio();

            cancellation = new CancellationTokenSource();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        Manager.OnAchievementUnlocked += AchievementComplete;
        Manager.OnIncrementalAchievementUpdated +=
            IncrementalAchievementUpdated;
    }

    private void OnDisable()
    {
        Manager.OnAchievementUnlocked -= AchievementComplete;
        Manager.OnIncrementalAchievementUpdated -=
            IncrementalAchievementUpdated;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            cancellation?.Cancel();
            cancellation?.Dispose();
            cancellation = null;

            Instance = null;
        }
    }

    private void Update()
    {
        // execute Unity work on the main thread
        while (mainThreadQueue.TryDequeue(out Action action))
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }
    }

    private void AchievementComplete(string id)
    {
        // CloudOnce may invoke this on the Unity thread.
        // immediately move the actual work away from it.
        RunBackground(() =>
        {
            lock (stateLock)
            {
                // incremental achievements use UnlockProgress
                if (incrementalUnlocks.Contains(id))
                {
                    incrementalUnlocks.Remove(id);
                    progressThresholds.Remove(id);
                    return;
                }
            }

            AchievementEntry entry = GetEntryFromId(id);

            if (entry == null)
                return;

            QueueMainThread(() =>
            {
                PlayAchievementSound();

                if (achievement == null)
                    return;

                achievement.Unlock(
                    entry.ID,
                    entry.Title,
                    entry.Description,
                    entry.Icon
                );
            });
        });
    }

    private void IncrementalAchievementUpdated(
        string id,
        float progress)
    {
        RunBackground(() =>
        {
            AchievementEntry entry = GetEntryFromId(id);

            if (entry == null)
                return;

            // full unlock
            if (progress >= 100f)
            {
                lock (stateLock)
                {
                    if (incrementalUnlocks.Contains(id))
                        return;

                    incrementalUnlocks.Add(id);
                    progressThresholds.Remove(id);
                }

                QueueMainThread(() =>
                {
                    PlayAchievementSound();

                    if (achievement == null)
                        return;

                    achievement.UnlockProgress(
                        entry.ID,
                        entry.Title,
                        entry.Description,
                        entry.Icon
                    );
                });

                return;
            }

            int threshold = GetThreshold(progress);

            if (threshold <= 0)
                return;

            lock (stateLock)
            {
                int lastThreshold = 0;

                if (progressThresholds.TryGetValue(
                    id,
                    out int previousThreshold))
                {
                    lastThreshold = previousThreshold;
                }

                if (threshold <= lastThreshold)
                    return;

                progressThresholds[id] = threshold;
            }

            QueueMainThread(() =>
            {
                if (achievement == null)
                    return;

                achievement.ProgressNub(
                    entry.ID,
                    threshold,
                    entry.Icon
                );
            });
        });
    }

    private void RunBackground(Action action)
    {
        if (cancellation == null ||
            cancellation.IsCancellationRequested)
        {
            return;
        }

        Task.Run(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                QueueMainThread(() =>
                {
                    Debug.LogException(exception, this);
                });
            }
        }, cancellation.Token);
    }

    private void QueueMainThread(Action action)
    {
        mainThreadQueue.Enqueue(action);
    }

    private int GetThreshold(float progress)
    {
        if (progress >= 75f)
            return 75;

        if (progress >= 50f)
            return 50;

        if (progress >= 25f)
            return 25;

        if (progress >= 1f)
            return 1;

        return 0;
    }

    private void SetupAudio()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.ignoreListenerPause = true;
    }

    private void PlayAchievementSound()
    {
        if (achievementUnlocked == null)
            return;

        if (audioSource == null)
            SetupAudio();

        audioSource.PlayOneShot(achievementUnlocked);
    }

    public Achievement GetAchievementFromId(string id)
    {
        if (Achievements == null ||
            Achievements.Entries == null)
        {
            return null;
        }

        foreach (AchievementEntry entry in Achievements.Entries)
        {
            if (entry.ID == id)
            {
                return new Achievement(
                    entry.ID,
                    entry.Type
                );
            }
        }

        return null;
    }

    private AchievementEntry GetEntryFromId(string id)
    {
        if (Achievements == null ||
            Achievements.Entries == null)
        {
            return null;
        }

        foreach (AchievementEntry entry in Achievements.Entries)
        {
            if (entry.ID == id)
                return entry;
        }

        return null;
    }
}