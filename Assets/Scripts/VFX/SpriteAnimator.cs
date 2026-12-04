using UnityEngine;

// Lightweight frame animation for pooled effects (no Animator/Controller needed).
public class SpriteAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 18f;
    public bool loop;
    public SpriteRenderer target;

    float time;

    public float Duration => frames == null || frames.Length == 0 ? 0f : frames.Length / Mathf.Max(1f, framesPerSecond);

    void Awake()
    {
        if (target == null) target = GetComponentInChildren<SpriteRenderer>();
    }

    void OnEnable()
    {
        time = 0f;
        Apply(0);
    }

    void Update()
    {
        if (frames == null || frames.Length == 0) return;
        time += Time.deltaTime;
        int frame = Mathf.FloorToInt(time * framesPerSecond);
        frame = loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
        Apply(frame);
    }

    void Apply(int index)
    {
        if (target != null && frames != null && index >= 0 && index < frames.Length)
            target.sprite = frames[index];
    }
}
