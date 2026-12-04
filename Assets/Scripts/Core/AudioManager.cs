using System.Collections.Generic;
using UnityEngine;

// Generates retro sound effects in code, so the game needs no audio files.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Range(0f, 1f)] public float masterVolume = 0.5f;
    public int voices = 12;

    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    AudioSource[] sources;
    int nextSource;

    const int SampleRate = 22050;
    enum Wave { Sine, Square, Saw }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        sources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }

        try
        {
            clips["Shoot"] = Tone("Shoot", 1200f, 500f, 0.06f, Wave.Square, 0.10f);
            clips["EnemyShoot"] = Tone("EnemyShoot", 500f, 260f, 0.09f, Wave.Square, 0.08f);
            clips["Hit"] = Noise("Hit", 0.05f, 0.18f);
            clips["Explode"] = Noise("Explode", 0.35f, 0.35f);
            clips["BigExplode"] = Noise("BigExplode", 0.9f, 0.45f);
            clips["PlayerHit"] = Tone("PlayerHit", 320f, 70f, 0.35f, Wave.Saw, 0.30f);
            clips["PowerUp"] = Tone("PowerUp", 440f, 1400f, 0.25f, Wave.Square, 0.15f);
            clips["Wave"] = Tone("Wave", 520f, 1040f, 0.30f, Wave.Sine, 0.25f);
            clips["GameOver"] = Tone("GameOver", 440f, 55f, 1.2f, Wave.Saw, 0.25f);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[AudioManager] Could not generate sounds: " + e.Message);
        }
    }

    public void Play(string name, float volume = 1f)
    {
        if (sources == null || !clips.TryGetValue(name, out var clip)) return;
        var src = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        src.pitch = Random.Range(0.94f, 1.06f);
        src.PlayOneShot(clip, volume * masterVolume);
    }

    static AudioClip Tone(string name, float fromHz, float toHz, float duration, Wave wave, float volume)
    {
        int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        var data = new float[samples];
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float k = i / (float)samples;
            phase += Mathf.Lerp(fromHz, toHz, k) / SampleRate;
            float p = phase - Mathf.Floor(phase);
            float s = wave == Wave.Sine ? Mathf.Sin(p * Mathf.PI * 2f)
                    : wave == Wave.Square ? (p < 0.5f ? 1f : -1f)
                    : p * 2f - 1f;
            float env = (1f - k) * (1f - k);
            data[i] = s * env * volume;
        }
        var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Noise(string name, float duration, float volume)
    {
        int samples = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
        var data = new float[samples];
        var rng = new System.Random(name.GetHashCode());
        float last = 0f;
        for (int i = 0; i < samples; i++)
        {
            float k = i / (float)samples;
            float n = (float)(rng.NextDouble() * 2.0 - 1.0);
            last = Mathf.Lerp(last, n, 0.35f); // low-pass for a rumble
            float env = (1f - k) * (1f - k);
            data[i] = last * env * volume * 2f;
        }
        var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
