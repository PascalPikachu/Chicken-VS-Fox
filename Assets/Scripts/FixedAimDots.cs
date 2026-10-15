using System.Collections.Generic;
using UnityEngine;

// Each dash is an independent, rigid world-space quad, never a stretched line join.
public sealed class FixedAimDots : MonoBehaviour
{
    private Mesh mesh;
    private MeshRenderer display;

    public void Initialize(Material material)
    {
        mesh = new Mesh { name = "Fixed Size Aim Ellipses" };
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        display = gameObject.AddComponent<MeshRenderer>();
        display.sharedMaterial = material;
        display.sortingOrder = 100;
        display.enabled = false;
    }

    public void SetVisible(bool visible) { if (display != null) display.enabled = visible; }

    public void Draw(List<Vector3> points, float length, float gap, float width, float flow,
        float time, Color startColor, Color endColor)
    {
        mesh.Clear();
        if (points.Count < 2) return;
        length = Mathf.Max(0.01f, length);
        width = Mathf.Max(0.001f, width);
        float period = length + Mathf.Max(0.01f, gap);
        float total = 0f;
        for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var colors = new List<Color>();
        var triangles = new List<int>();
        float offset = Mathf.Repeat(time * flow, period);
        int segment = 1;
        float before = 0f;
        float segmentLength = Vector3.Distance(points[0], points[1]);
        for (float distance = length * 0.5f + offset; distance + length * 0.5f <= total && vertices.Count < 16384; distance += period)
        {
            while (segment < points.Count - 1 && before + segmentLength < distance)
            {
                before += segmentLength;
                segment++;
                segmentLength = Vector3.Distance(points[segment - 1], points[segment]);
            }
            if (segmentLength < 0.0001f) continue;
            Vector3 direction = (points[segment] - points[segment - 1]) / segmentLength;
            Vector3 center = points[segment - 1] + direction * (distance - before);
            Vector3 forward = direction * (length * 0.5f);
            Vector3 side = new Vector3(-direction.y, direction.x, 0f) * (width * 0.5f);
            int n = vertices.Count;
            vertices.Add(transform.InverseTransformPoint(center - forward - side));
            vertices.Add(transform.InverseTransformPoint(center - forward + side));
            vertices.Add(transform.InverseTransformPoint(center + forward + side));
            vertices.Add(transform.InverseTransformPoint(center + forward - side));
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
            Color color = Color.Lerp(startColor, endColor, distance / Mathf.Max(total, 0.001f));
            for (int i = 0; i < 4; i++) colors.Add(color);
            triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
            triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
        }
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }

    private void OnDestroy() { if (mesh != null) Destroy(mesh); }
}
