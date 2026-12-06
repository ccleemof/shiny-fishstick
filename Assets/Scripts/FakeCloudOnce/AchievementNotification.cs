using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using UnityEngine;
using UnityEngine.UI;

public class AchievementNotification : MonoBehaviour
{
    public Text title;
    public Text desc;
    public Animation anim;
    public PieGSprite pie;
    public List<Image> icon;

    public GameObject iconAchievement;
    public GameObject iconProgress;

    private readonly ConcurrentQueue<NotificationRequest> requests =
        new ConcurrentQueue<NotificationRequest>();

    private readonly Queue<Notification> queue =
        new Queue<Notification>();

    private Coroutine queueRoutine;

    private bool progressVisible;
    private string progressAchievementId;

    private struct NotificationRequest
    {
        public Notification notification;
    }

    private struct Notification
    {
        public string id;
        public string title;
        public string description;
        public Sprite icon;
        public int progress;
        public NotificationType type;
    }

    private enum NotificationType
    {
        Unlock,
        Progress,
        UnlockProgress
    }

    private RectTransform[] rects;
    private RectTransformData[] originalRects;

    private struct RectTransformData
    {
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector3 localScale;
        public Quaternion localRotation;

        public RectTransformData(RectTransform rect)
        {
            anchoredPosition = rect.anchoredPosition;
            sizeDelta = rect.sizeDelta;
            anchorMin = rect.anchorMin;
            anchorMax = rect.anchorMax;
            pivot = rect.pivot;
            localScale = rect.localScale;
            localRotation = rect.localRotation;
        }

        public void Restore(RectTransform rect)
        {
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.localScale = localScale;
            rect.localRotation = localRotation;
        }
    }

    private void Awake()
    {
        rects = GetComponentsInChildren<RectTransform>(true);

        originalRects = new RectTransformData[rects.Length];

        for (int i = 0; i < rects.Length; i++)
            originalRects[i] = new RectTransformData(rects[i]);

        Reset();
    }

    private void Update()
    {
        // worker threads only enqueue requests
        while (requests.TryDequeue(
            out NotificationRequest request))
        {
            queue.Enqueue(request.notification);
        }

        StartQueue();
    }

    public void Reset()
    {
        if (anim != null)
            anim.Stop();

        if (rects != null)
        {
            for (int i = 0; i < rects.Length; i++)
                originalRects[i].Restore(rects[i]);
        }

        if (iconAchievement != null)
            iconAchievement.SetActive(false);

        if (iconProgress != null)
            iconProgress.SetActive(false);

        progressVisible = false;
        progressAchievementId = null;
    }

    public void MoveUp()
    {
        PlayAnimationUnscaled("MoveUp");
    }

    public void MoveDown()
    {
        PlayAnimationUnscaled("MoveDown");
    }

    public void SwapAch()
    {
        PlayAnimationUnscaled("SwapAch");
    }

    public void EnlargeProgress()
    {
        PlayAnimationUnscaled("EnlargeProgress");
    }

    public void Enlarge()
    {
        PlayAnimationUnscaled("Enlarge");
    }

    public void SetIcon(Sprite icon)
    {
        foreach (Image image in this.icon)
            image.sprite = icon;
    }

    public void SetDetails(string title, string desc)
    {
        this.title.text = title;
        this.desc.text = desc;
    }

    public void Unlock(
        string id,
        string title,
        string description,
        Sprite icon)
    {
        requests.Enqueue(new NotificationRequest
        {
            notification = new Notification
            {
                id = id,
                title = title,
                description = description,
                icon = icon,
                type = NotificationType.Unlock
            }
        });
    }

    public void ProgressNub(
        string id,
        int progress,
        Sprite icon)
    {
        requests.Enqueue(new NotificationRequest
        {
            notification = new Notification
            {
                id = id,
                progress = progress,
                icon = icon,
                type = NotificationType.Progress
            }
        });
    }

    public void ProgressUpdate(
        string id,
        int progress)
    {
        // called on main thread only
        if (!progressVisible ||
            progressAchievementId != id)
        {
            return;
        }

        pie.Set(progress, true);
    }

    public void UnlockProgress(
        string id,
        string title,
        string description,
        Sprite icon)
    {
        requests.Enqueue(new NotificationRequest
        {
            notification = new Notification
            {
                id = id,
                title = title,
                description = description,
                icon = icon,
                progress = 100,
                type = NotificationType.UnlockProgress
            }
        });
    }

    private void StartQueue()
    {
        if (queueRoutine == null &&
            queue.Count > 0)
        {
            queueRoutine = StartCoroutine(ProcessQueue());
        }
    }

    private IEnumerator ProcessQueue()
    {
        while (queue.Count > 0)
        {
            Notification notification =
                queue.Dequeue();

            Reset();

            switch (notification.type)
            {
                case NotificationType.Unlock:
                    yield return PlayUnlock(notification);
                    break;

                case NotificationType.Progress:
                    yield return PlayProgress(notification);
                    break;

                case NotificationType.UnlockProgress:
                    yield return PlayUnlockProgress(notification);
                    break;
            }

            Reset();
        }

        queueRoutine = null;
    }

    private IEnumerator PlayUnlock(
        Notification notification)
    {
        yield return PlayAchievement(
            notification.title,
            notification.description,
            notification.icon
        );
    }

    private IEnumerator PlayProgress(
        Notification notification)
    {
        iconAchievement.SetActive(false);
        iconProgress.SetActive(true);

        progressVisible = true;
        progressAchievementId = notification.id;

        SetIcon(notification.icon);

        pie.Set(0f, false);

        MoveDown();
        yield return WaitForAnimation("MoveDown");

        pie.Set(notification.progress, true);

        yield return WaitRealtime(3f);

        if (!progressVisible ||
            progressAchievementId != notification.id)
        {
            yield break;
        }

        MoveUp();
        yield return WaitForAnimation("MoveUp");

        progressVisible = false;
        progressAchievementId = null;
    }

    private IEnumerator PlayUnlockProgress(
        Notification notification)
    {
        iconAchievement.SetActive(false);
        iconProgress.SetActive(true);

        progressVisible = true;
        progressAchievementId = notification.id;

        SetIcon(notification.icon);

        pie.Set(0f, false);

        MoveDown();
        yield return WaitForAnimation("MoveDown");

        pie.Set(100f, true);

        yield return WaitRealtime(0.5f);

        if (!progressVisible ||
            progressAchievementId != notification.id)
        {
            yield break;
        }

        progressVisible = false;
        progressAchievementId = null;

        iconProgress.SetActive(true);
        iconAchievement.SetActive(false);

        EnlargeProgress();
        yield return WaitForAnimation("EnlargeProgress");

        iconProgress.SetActive(false);
        iconAchievement.SetActive(true);

        yield return PlayAchievementAfterProgress(
            notification.title,
            notification.description,
            notification.icon
        );
    }

    private IEnumerator PlayAchievementAfterProgress(
        string achievementTitle,
        string achievementDescription,
        Sprite achievementIcon)
    {
        SetIcon(achievementIcon);

        SetDetails(
            achievementTitle,
            achievementDescription
        );

        yield return WaitRealtime(0.05f);

        Enlarge();
        yield return WaitForAnimation("Enlarge");

        yield return WaitRealtime(1f);

        SwapAch();
        yield return WaitForAnimation("SwapAch");

        yield return WaitRealtime(3f);

        MoveUp();
        yield return WaitForAnimation("MoveUp");
    }

    private IEnumerator PlayAchievement(
        string achievementTitle,
        string achievementDescription,
        Sprite achievementIcon)
    {
        iconProgress.SetActive(false);
        iconAchievement.SetActive(true);

        SetIcon(achievementIcon);

        SetDetails(
            achievementTitle,
            achievementDescription
        );

        MoveDown();
        yield return WaitForAnimation("MoveDown");

        yield return WaitRealtime(0.05f);

        Enlarge();
        yield return WaitForAnimation("Enlarge");

        yield return WaitRealtime(1f);

        SwapAch();
        yield return WaitForAnimation("SwapAch");

        yield return WaitRealtime(3f);

        MoveUp();
        yield return WaitForAnimation("MoveUp");
    }

    private IEnumerator WaitRealtime(float seconds)
    {
        float end =
            Time.realtimeSinceStartup + seconds;

        while (Time.realtimeSinceStartup < end)
            yield return null;
    }

    private IEnumerator WaitForAnimation(
        string animationName)
    {
        AnimationState state =
            anim[animationName];

        if (state == null)
        {
            Debug.LogWarning(
                "AchievementNotification: Animation '" +
                animationName +
                "' was not found.",
                this
            );

            yield break;
        }

        state.speed = 0f;
        state.time = 0f;

        anim.Play(animationName);

        while (state.time < state.length)
        {
            state.time += Time.unscaledDeltaTime;

            if (state.time > state.length)
                state.time = state.length;

            anim.Sample();

            yield return null;
        }

        anim.Stop(animationName);
    }

    private void PlayAnimationUnscaled(
        string animationName)
    {
        AnimationState state =
            anim[animationName];

        if (state == null)
            return;

        state.speed = 0f;
        state.time = 0f;

        anim.Play(animationName);
        anim.Sample();
    }
}