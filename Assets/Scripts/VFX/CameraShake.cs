using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    Vector3 originalPos;
    float currentMagnitude;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        originalPos = transform.localPosition;
    }

    public void Shake(float duration, float magnitude)
    {
        if (magnitude < currentMagnitude) return; // don't let a small shake cut a big one
        StopAllCoroutines();
        StartCoroutine(ShakeRoutine(duration, magnitude));
    }

    IEnumerator ShakeRoutine(float duration, float magnitude)
    {
        currentMagnitude = magnitude;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float damping = 1f - elapsed / duration;
            transform.localPosition = originalPos + (Vector3)(Random.insideUnitCircle * magnitude * damping);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        transform.localPosition = originalPos;
        currentMagnitude = 0f;
    }
}
