using System;
using UnityEngine;

[Serializable]
public struct ColorYmck
{
    public float y;
    public float m;
    public float c;
    public float k;

    public ColorYmck(float y, float m, float c, float k)
    {
        this.y = y;
        this.m = m;
        this.c = c;
        this.k = k;
    }

    public static ColorYmck FromRgb(float r, float g, float b)
    {
        r = Mathf.Clamp01(r);
        g = Mathf.Clamp01(g);
        b = Mathf.Clamp01(b);

        float k = 1f - Mathf.Max(r, g, b);

        if (k >= 1f - 0.0001f)
            return new ColorYmck(0f, 0f, 0f, 1f);

        float inv = 1f - k;

        float c = (1f - r - k) / inv;
        float m = (1f - g - k) / inv;
        float y = (1f - b - k) / inv;

        return new ColorYmck(
            Mathf.Clamp01(y),
            Mathf.Clamp01(m),
            Mathf.Clamp01(c),
            Mathf.Clamp01(k)
        );
    }

    public static ColorYmck operator +(ColorYmck a, ColorYmck b)
    {
        return new ColorYmck(a.y + b.y, a.m + b.m, a.c + b.c, a.k + b.k);
    }

    public static ColorYmck operator -(ColorYmck a, ColorYmck b)
    {
        return new ColorYmck(a.y - b.y, a.m - b.m, a.c - b.c, a.k - b.k);
    }

    public Color ToRgb()
    {
        float r = (1f - c) * (1f - k);
        float g = (1f - m) * (1f - k);
        float b = (1f - y) * (1f - k);
        return new Color(r, g, b, 1f);
    }
}
