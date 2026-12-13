using System.Collections.Generic;
using UnityEngine;

// Placeholder sprites generated in code, used until real art is assigned.
public static class SpriteUtil
{
    private static Sprite circle;
    private static Sprite square;

    // A soft-edged white circle, 1 world unit wide.
    public static Sprite Circle
    {
        get
        {
            if (circle == null)
            {
                circle = CreateCircle(64);
            }

            return circle;
        }
    }

    // A plain white square, used for UI backgrounds.
    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[16];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = new Color32(255, 255, 255, 255);
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            }

            return square;
        }
    }

    private static Sprite exclamation;

    // A red "!" with a white outline (colors baked in; leave the SpriteRenderer white).
    public static Sprite Exclamation
    {
        get
        {
            if (exclamation == null)
            {
                exclamation = CreateExclamation(48, 128);
            }

            return exclamation;
        }
    }

    private static Sprite CreateExclamation(int width, int height)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[width * height];
        Color red = new Color(0.9f, 0.1f, 0.1f);
        float cx = width * 0.5f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                // Bar: thick at the top, thinner lower down. Dot underneath.
                float t = Mathf.InverseLerp(height * 0.38f, height * 0.9f, p.y);
                float barRadius = Mathf.Lerp(7f, 12f, t);
                float bar = DistanceToSegment(p, new Vector2(cx, height * 0.38f), new Vector2(cx, height * 0.9f)) - barRadius;
                float dot = Vector2.Distance(p, new Vector2(cx, height * 0.15f)) - 10f;
                float d = Mathf.Min(bar, dot);

                float inner = Mathf.Clamp01(0.5f - d);          // red fill
                float outer = Mathf.Clamp01(0.5f - (d - 5f));   // white outline 5px
                Color c = Color.Lerp(Color.white, red, inner);
                c.a = outer;
                pixels[y * width + x] = c;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), height);
    }

    private static Sprite ornament;

    // A red Christmas bauble with a gold cap and a shine, 1 world unit tall (colors baked in).
    public static Sprite Ornament
    {
        get
        {
            if (ornament == null)
            {
                ornament = CreateOrnament(96);
            }

            return ornament;
        }
    }

    private static Sprite CreateOrnament(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        Color red = new Color(0.85f, 0.08f, 0.12f);
        Color darkRed = new Color(0.45f, 0.02f, 0.05f);
        Color gold = new Color(0.98f, 0.78f, 0.2f);
        Color outline = new Color(0.1f, 0.02f, 0.02f);
        Vector2 ballCenter = new Vector2(size * 0.5f, size * 0.42f);
        float ballRadius = size * 0.38f;
        Vector2 shine = ballCenter + new Vector2(-ballRadius * 0.38f, ballRadius * 0.38f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float ball = Vector2.Distance(p, ballCenter) - ballRadius;
                // Cap: a small box on top, plus a hanging loop.
                Vector2 capHalf = new Vector2(size * 0.1f, size * 0.06f);
                Vector2 capCenter = new Vector2(size * 0.5f, ballCenter.y + ballRadius + capHalf.y * 0.6f);
                Vector2 q = new Vector2(Mathf.Abs(p.x - capCenter.x), Mathf.Abs(p.y - capCenter.y)) - capHalf;
                float cap = Mathf.Max(q.x, q.y);
                float loop = Mathf.Abs(Vector2.Distance(p, capCenter + new Vector2(0f, capHalf.y + size * 0.05f)) - size * 0.05f) - size * 0.015f;
                float shape = Mathf.Min(ball, Mathf.Min(cap, loop));

                float shade = Mathf.Clamp01((p.y - (ballCenter.y - ballRadius)) / (ballRadius * 2f));
                Color c = ball <= Mathf.Min(cap, loop) ? Color.Lerp(darkRed, red, shade) : gold;
                float shineAmount = Mathf.Clamp01(1f - Vector2.Distance(p, shine) / (ballRadius * 0.28f));
                if (ball <= 0f)
                {
                    c = Color.Lerp(c, Color.white, shineAmount * 0.85f);
                }

                c = Color.Lerp(outline, c, Mathf.Clamp01(-shape - 1.5f));
                c.a = Mathf.Clamp01(0.5f - shape);
                pixels[y * size + x] = c;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite snowflake;

    // A white six-armed snowflake, 1 world unit wide. Tint it with the SpriteRenderer color.
    public static Sprite Snowflake
    {
        get
        {
            if (snowflake == null)
            {
                snowflake = CreateSnowflake(128);
            }

            return snowflake;
        }
    }

    private static Sprite CreateSnowflake(int size)
    {
        // Line segments in -1..1 space: six arms, each with two pairs of side branches.
        List<Vector4> segments = new List<Vector4>();
        for (int arm = 0; arm < 6; arm++)
        {
            float angle = arm * Mathf.PI / 3f + Mathf.PI / 2f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            segments.Add(new Vector4(0f, 0f, dir.x * 0.9f, dir.y * 0.9f));

            foreach ((float along, float length) in new[] { (0.45f, 0.3f), (0.68f, 0.22f) })
            {
                Vector2 start = dir * along;
                foreach (float side in new[] { -1f, 1f })
                {
                    float branchAngle = angle + side * Mathf.PI / 4f;
                    Vector2 end = start + new Vector2(Mathf.Cos(branchAngle), Mathf.Sin(branchAngle)) * length;
                    segments.Add(new Vector4(start.x, start.y, end.x, end.y));
                }
            }
        }

        float thickness = 0.075f;
        float pixel = 2f / size;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float distance = p.magnitude - 0.14f; // small solid center
                foreach (Vector4 s in segments)
                {
                    distance = Mathf.Min(distance, DistanceToSegment(p, new Vector2(s.x, s.y), new Vector2(s.z, s.w)));
                }

                float alpha = Mathf.Clamp01((thickness - distance) / pixel + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.00001f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }

    private static Sprite CreateCircle(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        float radius = size * 0.5f;
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
