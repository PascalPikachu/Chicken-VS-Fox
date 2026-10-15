using UnityEngine;

// Visual-only flight: independent of turn cleanup and game-over time scale.
[DefaultExecutionOrder(1000)]
public sealed class FoxDeathFlight : MonoBehaviour
{
    private Vector3 direction;
    private float speed, acceleration, spin, lifetime, elapsed;
    private Camera view;
    private SpriteRenderer[] sprites;
    private float[] originalAlphas;
    private float fadeDelay, fadeDuration;

    public void Initialize(Vector2 incoming, float initialSpeed, float speedIncrease, float rotationSpeed, float maxTime,
        float fadeStartDelay, float fadeTime)
    {
        direction = incoming.sqrMagnitude > 0.001f ? (Vector3)incoming.normalized : Vector3.up;
        speed = Mathf.Max(0f, initialSpeed);
        acceleration = Mathf.Max(0f, speedIncrease);
        spin = rotationSpeed * (direction.x < 0f ? 1f : -1f);
        lifetime = Mathf.Max(0.1f, maxTime);
        fadeDelay = Mathf.Max(0f, fadeStartDelay);
        fadeDuration = Mathf.Max(0f, fadeTime);
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        originalAlphas = new float[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
            originalAlphas[i] = sprites[i].color.a;
        view = Camera.main;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null) body.simulated = false;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        transform.position += direction * (speed * dt + 0.5f * acceleration * dt * dt);
        speed += acceleration * dt;
        transform.Rotate(0f, 0f, spin * dt, Space.Self);
        elapsed += dt;
        bool outside = false;
        if (view != null)
        {
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            foreach (SpriteRenderer sprite in sprites)
                if (sprite != null && sprite.enabled) bounds.Encapsulate(sprite.bounds);
            outside = !GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(view), bounds);
        }
        if ((outside && elapsed > 0.1f) || elapsed >= lifetime
            || (fadeDuration > 0f && elapsed >= fadeDelay + fadeDuration))
            Destroy(gameObject);
    }

    private void LateUpdate()
    {
        if (sprites == null || fadeDuration <= 0f) return;
        float opacity = 1f - Mathf.Clamp01((elapsed - fadeDelay) / fadeDuration);
        // Apply after CreatureIdleFloat synchronizes its artwork renderer.
        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] == null) continue;
            Color color = sprites[i].color;
            color.a = originalAlphas[i] * opacity;
            sprites[i].color = color;
        }
    }
}
