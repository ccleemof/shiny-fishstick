using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public class PieGSprite : MaskableGraphic
{
    [Header("Progress")]
    [SerializeField] private float progress = 0f;
    [SerializeField] private float maxProgress = 100f;

    [Header("Appearance")]
    [SerializeField, Min(8)] private int segments = 64;
    [SerializeField] private bool reverse = false;

    [Header("Animation")]
    [SerializeField, Min(0.001f)] private float lerpDuration = 0.35f;
    [SerializeField] private AnimationCurve lerpCurve;

#if UNITY_EDITOR
    [Header("Editor")]
    [SerializeField] private float testProgress = 100f;
#endif

    private float displayedProgress;
    private float lerpFrom;
    private float lerpTo;
    private float lerpTime;
    private bool lerping;

#if UNITY_EDITOR
    private double lastEditorTime;
#endif


    public float Progress
    {
        get => progress;
        set => Set(value, false);
    }

    public float MaxProgress
    {
        get => maxProgress;

        set
        {
            maxProgress = Mathf.Max(0.001f, value);

            progress = Mathf.Clamp(
                progress,
                0f,
                maxProgress
            );

            displayedProgress = Mathf.Clamp(
                displayedProgress,
                0f,
                maxProgress
            );

            SetVerticesDirty();
        }
    }

    public bool Reverse
    {
        get => reverse;

        set
        {
            if (reverse == value)
                return;

            reverse = value;
            SetVerticesDirty();
        }
    }

    public float DisplayedProgress => displayedProgress;

    protected override void Awake()
    {
        base.Awake();

        EnsureCurve();

        displayedProgress = progress;
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        EnsureCurve();

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            displayedProgress = progress;
            lastEditorTime = EditorApplication.timeSinceStartup;

            EditorApplication.update += EditorUpdate;
        }
#endif

        SetVerticesDirty();
    }

    protected override void OnDisable()
    {
#if UNITY_EDITOR
        EditorApplication.update -= EditorUpdate;
#endif

        base.OnDisable();
    }

    private void Update()
    {
        if (!Application.isPlaying)
            return;

        TickLerp(Time.unscaledDeltaTime);
    }

#if UNITY_EDITOR
    private void EditorUpdate()
    {
        if (Application.isPlaying)
            return;

        if (!isActiveAndEnabled)
            return;

        double now = EditorApplication.timeSinceStartup;

        float delta = Mathf.Min(
            (float)(now - lastEditorTime),
            0.1f
        );

        lastEditorTime = now;

        if (lerping)
        {
            TickLerp(delta);

            // force editor to redraw the UI
            Canvas.ForceUpdateCanvases();
            EditorApplication.QueuePlayerLoopUpdate();

            SceneView.RepaintAll();
        }
    }
#endif

    private void TickLerp(float delta)
    {
        if (!lerping)
            return;

        lerpTime += delta;

        float t = Mathf.Clamp01(
            lerpTime / lerpDuration
        );

        float eased = lerpCurve.Evaluate(t);

        displayedProgress = Mathf.Lerp(
            lerpFrom,
            lerpTo,
            eased
        );

        SetVerticesDirty();

        if (t >= 1f)
        {
            displayedProgress = lerpTo;
            lerping = false;

            SetVerticesDirty();
        }
    }

    public void Set(float value, bool lerp)
    {
        value = Mathf.Clamp(
            value,
            0f,
            maxProgress
        );

        progress = value;

        if (!lerp)
        {
            lerping = false;
            displayedProgress = value;

            SetVerticesDirty();
            return;
        }

        // already there
        if (Mathf.Approximately(
            displayedProgress,
            value))
        {
            displayedProgress = value;
            lerping = false;

            SetVerticesDirty();
            return;
        }

        lerpFrom = displayedProgress;
        lerpTo = value;
        lerpTime = 0f;
        lerping = true;

#if UNITY_EDITOR
        lastEditorTime = EditorApplication.timeSinceStartup;

        if (!Application.isPlaying)
            EditorApplication.QueuePlayerLoopUpdate();
#endif

        SetVerticesDirty();
    }

    public void SetProgress(
        float value,
        bool lerp = true)
    {
        Set(value, lerp);
    }

    public void SetMaxProgress(float value)
    {
        maxProgress = Mathf.Max(
            0.001f,
            value
        );

        progress = Mathf.Clamp(
            progress,
            0f,
            maxProgress
        );

        displayedProgress = Mathf.Clamp(
            displayedProgress,
            0f,
            maxProgress
        );

        SetVerticesDirty();
    }

    private void EnsureCurve()
    {
        if (lerpCurve == null ||
            lerpCurve.length == 0)
        {
            lerpCurve = AnimationCurve.EaseInOut(
                0f,
                0f,
                1f,
                1f
            );
        }
    }

    protected override void OnPopulateMesh(
        VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;

        Vector2 center = rect.center;

        float radius = Mathf.Min(
            rect.width,
            rect.height
        ) * 0.5f;

        float percentage = Mathf.Clamp01(
            displayedProgress / maxProgress
        );

        // background
        AddCircle(
            vh,
            center,
            radius,
            Color.white
        );

        float sweep = reverse
            ? 1f - percentage
            : percentage;

        if (sweep <= 0f)
            return;

        AddPie(
            vh,
            center,
            radius,
            sweep,
            color
        );
    }

    private void AddCircle(
        VertexHelper vh,
        Vector2 center,
        float radius,
        Color32 circleColor)
    {
        int centerIndex = vh.currentVertCount;

        UIVertex vertex = UIVertex.simpleVert;

        vertex.position = center;
        vertex.color = circleColor;

        vh.AddVert(vertex);

        for (int i = 0; i <= segments; i++)
        {
            float angle =
                i / (float)segments *
                Mathf.PI * 2f;

            vertex.position = center + new Vector2(
                Mathf.Sin(angle),
                Mathf.Cos(angle)
            ) * radius;

            vertex.color = circleColor;

            vh.AddVert(vertex);
        }

        for (int i = 0; i < segments; i++)
        {
            vh.AddTriangle(
                centerIndex,
                centerIndex + i + 1,
                centerIndex + i + 2
            );
        }
    }

    private void AddPie(
        VertexHelper vh,
        Vector2 center,
        float radius,
        float sweep,
        Color32 pieColor)
    {
        int count = Mathf.Max(
            1,
            Mathf.CeilToInt(
                segments * sweep
            )
        );

        int centerIndex = vh.currentVertCount;

        UIVertex vertex = UIVertex.simpleVert;

        vertex.position = center;
        vertex.color = pieColor;

        vh.AddVert(vertex);

        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;

            float angle =
                t *
                sweep *
                Mathf.PI * 2f;

            vertex.position = center + new Vector2(
                Mathf.Sin(angle),
                Mathf.Cos(angle)
            ) * radius;

            vertex.color = pieColor;

            vh.AddVert(vertex);
        }

        for (int i = 0; i < count; i++)
        {
            vh.AddTriangle(
                centerIndex,
                centerIndex + i + 1,
                centerIndex + i + 2
            );
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();

        maxProgress = Mathf.Max(
            0.001f,
            maxProgress
        );

        progress = Mathf.Clamp(
            progress,
            0f,
            maxProgress
        );

        displayedProgress = Mathf.Clamp(
            displayedProgress,
            0f,
            maxProgress
        );

        segments = Mathf.Clamp(
            segments,
            8,
            512
        );

        EnsureCurve();

        SetVerticesDirty();

        if (!Application.isPlaying)
            EditorApplication.QueuePlayerLoopUpdate();
    }
#endif
}

#if UNITY_EDITOR

[CustomEditor(typeof(PieGSprite))]
public class PieGSpriteEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawDefaultInspector();

        PieGSprite pie = (PieGSprite)target;

        EditorGUILayout.Space(8);

        EditorGUILayout.LabelField(
            "Preview",
            EditorStyles.boldLabel
        );

        if (GUILayout.Button(
            "Test Lerp",
            GUILayout.Height(30)))
        {
            float target = Mathf.Approximately(
                pie.Progress,
                pie.MaxProgress
            )
                ? 0f
                : pie.MaxProgress;

            pie.Set(target, true);

            EditorUtility.SetDirty(pie);
        }

        if (GUILayout.Button(
            "Stop Lerp"))
        {
            pie.Set(pie.Progress, false);
        }

        serializedObject.ApplyModifiedProperties();
    }
}

#endif