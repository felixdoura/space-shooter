using System.Collections.Generic;
using UnityEngine;

// Procedural parallax starfield with an optional planet drifting by.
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

    [Header("Planet")]
    public Sprite planetSprite;
    public float planetSpeed = 0.25f;
    public float planetScale = 0.6f;
    public Color planetTint = new Color(0.7f, 0.7f, 0.8f, 0.85f);

    public int baseSortingOrder = -100;
    public float idleSpeedFactor = 0.35f; // stars still drift in the menu

    class Star
    {
        public Transform transform;
        public float speed;
    }

    readonly List<Star> stars = new List<Star>();
    Transform planet;
    float planetHalfHeight;

    void Start()
    {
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
                sr.sortingOrder = baseSortingOrder + l;
                stars.Add(new Star { transform = go.transform, speed = layer.speed * Random.Range(0.85f, 1.15f) });
            }
        }

        if (planetSprite != null)
        {
            var go = new GameObject("Planet");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * planetScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = planetSprite;
            sr.color = planetTint;
            sr.sortingOrder = baseSortingOrder - 1;
            planet = go.transform;
            planetHalfHeight = planetSprite.bounds.extents.y * planetScale;
            ResetPlanet(Random.Range(-hh, hh));
        }
    }

    void ResetPlanet(float y)
    {
        if (planet == null) return;
        float side = Random.value < 0.5f ? -1f : 1f;
        planet.localPosition = new Vector3(side * ScreenBounds.HalfWidth * 0.7f, y, 0f);
        planet.localScale = new Vector3(planetScale * -side, planetScale, 1f); // mirror so the lit edge faces the center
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
            if (p.y < -hh - planetHalfHeight - 4f) ResetPlanet(hh + planetHalfHeight + Random.Range(2f, 10f));
        }
    }
}
