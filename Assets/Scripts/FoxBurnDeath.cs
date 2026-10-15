using System.Collections.Generic;
using UnityEngine;

// Only visible artwork pixels become blue squares; health widgets and effects are excluded.
public sealed class FoxBurnDeath : MonoBehaviour
{
    private struct Piece { public Vector3 origin, velocity; public float delay, size, alpha; }
    private readonly List<Piece> pieces = new List<Piece>();
    private Mesh mesh;
    private Material material;
    private Transform meshTransform;
    private Vector3[] vertices;
    private Color[] colors;
    private Color tint;
    private float elapsed, duration, lastDelay;

    public void Initialize(Color color, float blockSize, float life, float rise, float spread)
    {
        tint = color;
        duration = Mathf.Max(0.05f, life);
        CreatureIdleFloat idle = GetComponent<CreatureIdleFloat>();
        if (idle != null) idle.enabled = false;
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        if (body != null) body.simulated = false;
        Transform artwork = transform.Find("Creature Floating Artwork");
        SpriteRenderer[] sources = (artwork != null ? artwork : transform).GetComponentsInChildren<SpriteRenderer>();
        var copies = new Dictionary<Texture, Texture2D>();
        try
        {
            foreach (SpriteRenderer source in sources)
            {
                if (!source.enabled || source.forceRenderingOff || source.sprite == null || IsEffect(source.transform)) continue;
                Sprite sprite = source.sprite;
                if (!copies.TryGetValue(sprite.texture, out Texture2D readable))
                {
                    readable = CopyTexture(sprite.texture);
                    copies.Add(sprite.texture, readable);
                }
                Vector2[] shape = sprite.vertices;
                Vector2[] uv = sprite.uv;
                ushort[] triangles = sprite.triangles;
                Bounds bounds = source.bounds;
                float size = Mathf.Max(0.025f, blockSize, bounds.size.x / 40f, bounds.size.y / 40f);
                for (float y = bounds.min.y + size * 0.5f; y < bounds.max.y; y += size)
                    for (float x = bounds.min.x + size * 0.5f; x < bounds.max.x; x += size)
                    {
                        Vector3 point = new Vector3(x, y, bounds.center.z);
                        Vector2 local = source.transform.InverseTransformPoint(point);
                        if (source.flipX) local.x = -local.x;
                        if (source.flipY) local.y = -local.y;
                        if (!TryUV(local, shape, uv, triangles, out Vector2 sample)) continue;
                        float alpha = readable.GetPixelBilinear(sample.x, sample.y).a * source.color.a;
                        if (alpha < 0.15f) continue;
                        // Keep the combined mesh comfortably below the 16-bit index limit.
                        if (pieces.Count >= 4096) continue;
                        float delay = Random.Range(0f, duration * 0.25f);
                        lastDelay = Mathf.Max(lastDelay, delay);
                        pieces.Add(new Piece { origin = point, size = size * 0.85f, alpha = alpha, delay = delay,
                            velocity = new Vector3(Random.Range(-spread, spread), rise * Random.Range(0.7f, 1.3f), 0f) });
                    }
                source.enabled = false;
            }
        }
        finally { foreach (Texture2D copy in copies.Values) Destroy(copy); }
        GameObject visual = new GameObject("Blue Burn Blocks", typeof(MeshFilter), typeof(MeshRenderer));
        meshTransform = visual.transform;
        meshTransform.SetParent(transform, false);
        mesh = new Mesh { name = "Fox Blue Block Dissolve" };
        mesh.MarkDynamic();
        visual.GetComponent<MeshFilter>().sharedMesh = mesh;
        material = new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = Texture2D.whiteTexture;
        MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 299;
        vertices = new Vector3[pieces.Count * 4];
        colors = new Color[vertices.Length];
        int[] indices = new int[pieces.Count * 6];
        for (int i = 0; i < pieces.Count; i++)
        {
            int v = i * 4, t = i * 6;
            indices[t] = v; indices[t + 1] = v + 1; indices[t + 2] = v + 2;
            indices[t + 3] = v; indices[t + 4] = v + 2; indices[t + 5] = v + 3;
        }
        UpdateMesh();
        mesh.triangles = indices;
    }

    private bool IsEffect(Transform part)
    {
        for (Transform t = part; t != null && t != transform; t = t.parent)
            if (t.name.Contains("Health Bar") || t.name.Contains("Burning Flame") || t.name.Contains("Hit Effect")) return true;
        return false;
    }

    private static Texture2D CopyTexture(Texture source)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture buffer = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        try
        {
            Graphics.Blit(source, buffer);
            RenderTexture.active = buffer;
            Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            copy.Apply();
            return copy;
        }
        finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(buffer); }
    }

    private static bool TryUV(Vector2 p, Vector2[] shape, Vector2[] uv, ushort[] triangles, out Vector2 sample)
    {
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            Vector2 u = shape[b] - shape[a], v = shape[c] - shape[a], w = p - shape[a];
            float d = u.x * v.y - u.y * v.x;
            if (Mathf.Abs(d) < 0.000001f) continue;
            float s = (w.x * v.y - w.y * v.x) / d;
            float t = (u.x * w.y - u.y * w.x) / d;
            if (s < 0f || t < 0f || s + t > 1f) continue;
            sample = uv[a] + s * (uv[b] - uv[a]) + t * (uv[c] - uv[a]);
            return true;
        }
        sample = Vector2.zero;
        return false;
    }

    private void UpdateMesh()
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece p = pieces[i];
            float age = Mathf.Max(0f, elapsed - p.delay);
            float t = Mathf.Clamp01(age / duration);
            Vector3 center = p.origin + p.velocity * age + Vector3.up * (0.15f * age * age);
            float half = p.size * (1f - t * 0.6f) * 0.5f;
            Color c = tint; c.a *= p.alpha * (1f - t);
            int n = i * 4;
            vertices[n] = meshTransform.InverseTransformPoint(center + new Vector3(-half, -half, 0));
            vertices[n + 1] = meshTransform.InverseTransformPoint(center + new Vector3(-half, half, 0));
            vertices[n + 2] = meshTransform.InverseTransformPoint(center + new Vector3(half, half, 0));
            vertices[n + 3] = meshTransform.InverseTransformPoint(center + new Vector3(half, -half, 0));
            for (int j = 0; j < 4; j++) colors[n + j] = c;
        }
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.RecalculateBounds();
    }

    private void Update()
    {
        if (mesh == null) return;
        elapsed += Time.unscaledDeltaTime;
        UpdateMesh();
        if (elapsed >= duration + lastDelay) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }
}
