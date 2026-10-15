using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(100)]
public class CameraImpactJuice : MonoBehaviour
{
    private Vector3 basePosition;
    private bool shaking;
    private float elapsed;
    private float duration;
    private float amplitude;
    private float frequency;
    private struct Impact
    {
        public float strength;
        public float time;
        public float speed;
    }
    private readonly Queue<Impact> pending = new Queue<Impact>();

    public void Play(float strength, float time, float speed)
    {
        if (strength <= 0f || time <= 0f || speed <= 0f) return;
        pending.Enqueue(new Impact { strength = strength, time = time, speed = speed });
        if (!shaking)
        {
            basePosition = transform.localPosition;
            BeginNextImpact();
        }
    }

    private void BeginNextImpact()
    {
        if (pending.Count == 0) { shaking = false; return; }
        Impact impact = pending.Dequeue();
        amplitude = impact.strength;
        duration = impact.time;
        frequency = impact.speed;
        elapsed = 0f;
        shaking = true;
    }

    private void LateUpdate()
    {
        if (!shaking) return;
        elapsed += Time.unscaledDeltaTime;
        float t = duration <= 0f ? 1f : Mathf.Clamp01(elapsed / duration);
        Vector3 offset = new Vector3(Mathf.Sin(elapsed * frequency * Mathf.PI * 2f),
            Mathf.Sin(elapsed * frequency * Mathf.PI * 2.7f) * 0.5f, 0f) * amplitude * (1f - t);
        transform.localPosition = basePosition + offset;
        if (t >= 1f) { transform.localPosition = basePosition; BeginNextImpact(); }
    }

    private void OnDisable()
    {
        if (shaking) transform.localPosition = basePosition;
        shaking = false;
        pending.Clear();
    }
}
