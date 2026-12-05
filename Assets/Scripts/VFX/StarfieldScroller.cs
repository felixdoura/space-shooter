using System.Collections.Generic;
using UnityEngine;

// Procedural parallax starfield plus pixel-art planets that are generated in code,
// so every planet is a complete sphere and each pass looks a little different.
public class StarfieldScroller : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        public int count = 50;
        public float speed = 1f;
        public float size = 0.06f;
        public Color color = Color.white;
    }

    public Layer[] layers =
    {
        new Layer { count = 90, speed = 0.5f, size = 0.04f, color = new Color(1f, 1f, 1f, 0.35f) },
        new Layer { count = 45, speed = 1.4f, size = 0.07f, color = new Color(0.65f, 0.85f, 1f, 0.6f) },
        new Layer { count = 18, speed = 3.2f, size = 0.1f, color = new Color(1f, 1f, 1f, 0.9f) },
    };

    [Header("Planets")]
    public bool showPlanets = true;
    public Vector2 planetSizeRange = new Vector2(1.8f, 3.2f);   // diameter in world units
    public float planetSpeed = 0.35f;
    public Vector2 planetGapRange = new Vector2(3f, 12f);      // distance above the screen before the next one appears
    public int planetPixels = 72;                               // pixel resolution of the planet body
    [Range(0f, 1f)] public float planetRingChance = 0.4f;
    [Range(0f, 1f)] public float planetBrightness = 0.6f;   // kept dim so ships always read on top

    public int baseSortingOrder = -100;
    public float idleSpeedFactor = 0.35f; // stars still drift in the menu

    class Star
    {
        public Transform transform;
        public float speed;
    }

    readonly List<Star> stars = new List<Star>();
    Transform planet;
    SpriteRenderer planetRenderer;
    float planetHalfSize;
    System.Random rng;

    // Palettes: light band, dark band, atmosphere/rim.
    static readonly Color[][] Palettes =
    {
        new[] { new Color(0.16f, 0.42f, 0.52f), new Color(0.10f, 0.30f, 0.42f), new Color(0.45f, 1.00f, 0.85f) }, // ocean
        new[] { new Color(0.45f, 0.28f, 0.62f), new Color(0.34f, 0.20f, 0.50f), new Color(0.85f, 0.55f, 1.00f) }, // gas giant
        new[] { new Color(0.62f, 0.34f, 0.20f), new Color(0.48f, 0.24f, 0.15f), new Color(1.00f, 0.70f, 0.40f) }, // desert
        new[] { new Color(0.55f, 0.70f, 0.82f), new Color(0.42f, 0.56f, 0.70f), new Color(0.80f, 0.95f, 1.00f) }, // ice
        new[] { new Color(0.30f, 0.50f, 0.25f), new Color(0.22f, 0.38f, 0.30f), new Color(0.70f, 1.00f, 0.60f) }, // jungle
    };

    static readonly int[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };
    static readonly float[] LightLevels = { 0.18f, 0.45f, 0.75f, 1f };

    void Start()
    {
        rng = new System.Random(System.Environment.TickCount);

        var tex = Texture2D.whiteTexture;
        var dot = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);

        float hw = ScreenBounds.HalfWidth + 0.5f;
        float hh = ScreenBounds.HalfHeight + 0.5f;

        for (int l = 0; l < layers.Length; l++)
        {
            var layer = layers[l];
            for (int i = 0; i < layer.count; i++)
            {
                var go = new GameObject("Star");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(Random.Range(-hw, hw), Random.Range(-hh, hh), 0f);
                float size = layer.size * Random.Range(0.7f, 1.3f);
                go.transform.localScale = new Vector3(size, size, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dot;
                sr.color = layer.color;
                sr.sortingOrder = baseSortingOrder + l * 2;
                stars.Add(new Star { transform = go.transform, speed = layer.speed * Random.Range(0.85f, 1.15f) });
            }
        }

        if (showPlanets)
        {
            var go = new GameObject("Planet");
            go.transform.SetParent(transform, false);
            planetRenderer = go.AddComponent<SpriteRenderer>();
            planetRenderer.sortingOrder = baseSortingOrder + 3; // in front of the far stars, behind the near ones
            planetRenderer.color = new Color(planetBrightness, planetBrightness, planetBrightness, 1f);
            planet = go.transform;
            // The first planet is already on screen so the menu isn't empty.
            SpawnPlanet(Random.Range(-ScreenBounds.HalfHeight * 0.2f, ScreenBounds.HalfHeight * 0.6f));
        }
    }

    void Update()
    {
        float factor = GameManager.Playing ? 1f : idleSpeedFactor;
        float dt = Time.deltaTime * factor;
        float hw = ScreenBounds.HalfWidth + 0.5f;
        float hh = ScreenBounds.HalfHeight + 0.5f;

        foreach (var star in stars)
        {
            var p = star.transform.localPosition;
            p.y -= star.speed * dt;
            if (p.y < -hh)
            {
                p.y = hh;
                p.x = Random.Range(-hw, hw);
            }
            star.transform.localPosition = p;
        }

        if (planet != null)
        {
            var p = planet.localPosition;
            p.y -= planetSpeed * dt;
            planet.localPosition = p;
            if (p.y < -hh - planetHalfSize)
                SpawnPlanet(hh + planetHalfSize + Range(planetGapRange.x, planetGapRange.y));
        }
    }

    void SpawnPlanet(float y)
    {
        var old = planetRenderer.sprite;
        planetRenderer.sprite = BuildPlanetSprite(out float diameter);
        if (old != null)
        {
            Destroy(old.texture);
            Destroy(old);
        }

        planetHalfSize = planetRenderer.sprite.bounds.extents.y;
        // Keep planets toward the sides so they don't sit behind the title or the player's lane.
        float side = rng.NextDouble() < 0.5 ? -1f : 1f;
        float x = side * Range(0.35f, 0.8f) * ScreenBounds.HalfWidth;
        planet.localPosition = new Vector3(x, y, 0f);
    }

    Sprite BuildPlanetSprite(out float diameter)
    {
        int n = Mathf.Max(16, planetPixels);
        bool ring = rng.NextDouble() < planetRingChance;
        int size = ring ? Mathf.RoundToInt(n * 1.9f) : n + 8;

        var pal = Palettes[rng.Next(Palettes.Length)];
        Color light = pal[0], dark = pal[1], atmosphere = pal[2];

        float bandFreq = Range(5f, 9f);
        float warp = Range(0.3f, 0.8f);
        float phase = Range(0f, 6.28f);
        var craters = new Vector3[rng.Next(2, 6)];
        for (int i = 0; i < craters.Length; i++)
            craters[i] = new Vector3(Range(-0.6f, 0.6f), Range(-0.6f, 0.6f), Range(0.08f, 0.18f));
        float tilt = Range(-0.35f, 0.35f);
        float ct = Mathf.Cos(tilt), st = Mathf.Sin(tilt);
        Vector3 sun = new Vector3(-0.55f, 0.55f, 0.63f).normalized;

        float c = size * 0.5f;
        float r = n * 0.5f;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - c) / r;
                float dy = (y + 0.5f - c) / r;
                float d2 = dx * dx + dy * dy;

                bool inRing = false;
                float ringY = 0f;
                if (ring)
                {
                    float rx = dx * ct - dy * st;
                    ringY = dx * st + dy * ct;
                    float e = Mathf.Sqrt((rx / 1.75f) * (rx / 1.75f) + (ringY / 0.42f) * (ringY / 0.42f));
                    inRing = e > 0.78f && e < 1f;
                }

                bool has = false;
                Color col = Color.clear;

                if (d2 <= 1f)
                {
                    float z = Mathf.Sqrt(1f - d2);
                    float lambert = Mathf.Max(0f, dx * sun.x + dy * sun.y + z * sun.z);
                    float band = Mathf.Sin(dy * bandFreq + Mathf.Sin(dx * 3f + phase) * warp * 3f);
                    Color surface = band > 0f ? light : dark;
                    foreach (var cr in craters)
                        if ((dx - cr.x) * (dx - cr.x) + (dy - cr.y) * (dy - cr.y) < cr.z * cr.z) surface *= 0.8f;

                    float dither = Bayer[y & 3, x & 3] / 16f - 0.5f;
                    int level = Mathf.Clamp((int)(lambert * 4f + dither * 0.9f), 0, 3);
                    float k = LightLevels[level];
                    float rim = Mathf.Pow(Mathf.Max(0f, 1f - z), 3f) * lambert;
                    col = new Color(
                        Mathf.Min(1f, surface.r * k + atmosphere.r * rim * 0.9f),
                        Mathf.Min(1f, surface.g * k + atmosphere.g * rim * 0.9f),
                        Mathf.Min(1f, surface.b * k + atmosphere.b * rim * 0.9f),
                        1f);
                    has = !(inRing && ringY < 0f); // the front half of the ring covers the planet
                }

                if (!has && inRing && !(d2 <= 1f && ringY >= 0f))
                {
                    float shade = d2 <= 1f ? 0.55f : 0.8f;
                    col = new Color(atmosphere.r * shade, atmosphere.g * shade, atmosphere.b * shade, 0.85f);
                    has = true;
                }

                if (!has && d2 > 1f && d2 < 1.2544f) // thin atmosphere glow around the sphere
                {
                    float dist = Mathf.Sqrt(d2);
                    float edge = (dist - 1f) / 0.12f;
                    float lit = Mathf.Max(0f, (dx * sun.x + dy * sun.y) / dist);
                    float a = (1f - edge) * (0.25f + 0.6f * lit);
                    if (a > 0.08f)
                    {
                        col = new Color(atmosphere.r, atmosphere.g, atmosphere.b, a);
                        has = true;
                    }
                }

                pixels[y * size + x] = has ? (Color32)col : new Color32(0, 0, 0, 0);
            }
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.SetPixels32(pixels);
        tex.Apply(false, true);

        diameter = Range(planetSizeRange.x, planetSizeRange.y);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), n / diameter);
    }

    float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    void OnDestroy()
    {
        if (planetRenderer != null && planetRenderer.sprite != null)
        {
            Destroy(planetRenderer.sprite.texture);
            Destroy(planetRenderer.sprite);
        }
    }
}
