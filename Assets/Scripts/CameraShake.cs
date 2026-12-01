using UnityEngine;

// Screen shake as a small offset ON TOP of where the camera already is.
// CameraFollow moves the camera in LateUpdate; this script runs after it
// (execution order 100) and adds the offset. Next frame, Update takes the
// offset away again, so CameraFollow never sees it and does not drift.
[DefaultExecutionOrder(100)]
public class CameraShake : MonoBehaviour
{
    private float time, duration, strength;
    private Vector3 offset;

    public void Shake(float shakeTime, float shakeStrength)
    {
        // A stronger shake replaces a weaker one that is still running
        if (time > 0f && shakeStrength < strength * (time / duration)) return;
        duration = shakeTime;
        time = shakeTime;
        strength = shakeStrength;
    }

    void Update()
    {
        transform.position -= offset;   // remove last frame's shake
        offset = Vector3.zero;
    }

    void LateUpdate()
    {
        if (time <= 0f) return;

        // Scaled time: the shake stops during pause and hit stop
        time -= Time.deltaTime;
        float k = Mathf.Clamp01(time / duration);   // 1 -> 0: the shake decays
        offset = (Vector3)(Random.insideUnitCircle * strength * k * k);
        transform.position += offset;
    }
}
