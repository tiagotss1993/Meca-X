
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[InitializeOnLoad]
public static class PolygonCollider2DDraw
{
    private static Color fillColor =
        new Color(0f, 1f, 0f, 0.20f);

    private static Color outlineColor = Color.green;
    private static Color vertexColor = Color.yellow;

    static PolygonCollider2DDraw()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private static void OnSceneGUI(SceneView sceneView)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        PolygonCollider2D[] polygons =
            Object.FindObjectsByType<PolygonCollider2D>(
                FindObjectsSortMode.None
            );

        foreach (PolygonCollider2D polygon in polygons)
        {
            if (polygon == null ||
                !polygon.enabled ||
                !polygon.gameObject.activeInHierarchy)
                continue;

            DrawPolygon(polygon);
        }
    }

    private static void DrawPolygon(PolygonCollider2D polygon)
    {
        for (int path = 0; path < polygon.pathCount; path++)
        {
            Vector2[] points = polygon.GetPath(path);

            if (points.Length < 3)
                continue;

            Vector3[] worldPoints = new Vector3[points.Length];

            for (int i = 0; i < points.Length; i++)
            {
                worldPoints[i] =
                    polygon.transform.TransformPoint(points[i]);
            }

            DrawFill(worldPoints);

            Handles.color = outlineColor;

            for (int i = 0; i < worldPoints.Length; i++)
            {
                Handles.DrawAAPolyLine(
                    3f,
                    worldPoints[i],
                    worldPoints[(i + 1) % worldPoints.Length]
                );
            }

            for (int i = 0; i < worldPoints.Length; i++)
            {
                Handles.color = vertexColor;

                Handles.DrawSolidDisc(
                    worldPoints[i],
                    polygon.transform.forward,
                    HandleUtility.GetHandleSize(worldPoints[i]) * 0.035f
                );

                Handles.Label(
                    worldPoints[i],
                    "P" + i
                );
            }
        }
    }

    private static void DrawFill(Vector3[] points)
    {
        List<int> triangles = Triangulate(points);

        Handles.color = fillColor;

        for (int i = 0; i + 2 < triangles.Count; i += 3)
        {
            Handles.DrawAAConvexPolygon(
                points[triangles[i]],
                points[triangles[i + 1]],
                points[triangles[i + 2]]
            );
        }
    }

    private static List<int> Triangulate(Vector3[] points)
    {
        List<int> result = new List<int>();
        List<int> indices = new List<int>();

        for (int i = 0; i < points.Length; i++)
            indices.Add(i);

        float area = 0f;

        for (int i = 0; i < points.Length; i++)
        {
            Vector3 a = points[i];
            Vector3 b = points[(i + 1) % points.Length];

            area += a.x * b.y - b.x * a.y;
        }

        if (Mathf.Abs(area) < 0.000001f)
            return result;

        if (area < 0f)
            indices.Reverse();

        int guard = points.Length * points.Length;

        while (indices.Count > 3 && guard-- > 0)
        {
            bool found = false;

            for (int i = 0; i < indices.Count; i++)
            {
                int prev =
                    indices[(i - 1 + indices.Count) % indices.Count];

                int curr = indices[i];

                int next =
                    indices[(i + 1) % indices.Count];

                if (Cross(
                    points[prev],
                    points[curr],
                    points[next]) <= 0.00001f)
                    continue;

                bool contains = false;

                foreach (int p in indices)
                {
                    if (p == prev || p == curr || p == next)
                        continue;

                    if (InsideTriangle(
                        points[p],
                        points[prev],
                        points[curr],
                        points[next]))
                    {
                        contains = true;
                        break;
                    }
                }

                if (contains)
                    continue;

                result.Add(prev);
                result.Add(curr);
                result.Add(next);

                indices.RemoveAt(i);

                found = true;
                break;
            }

            if (!found)
            {
                result.Clear();
                return result;
            }
        }

        if (indices.Count == 3)
        {
            result.Add(indices[0]);
            result.Add(indices[1]);
            result.Add(indices[2]);
        }

        return result;
    }

    private static float Cross(Vector3 a, Vector3 b, Vector3 c)
    {
        return (b.x - a.x) * (c.y - a.y) -
               (b.y - a.y) * (c.x - a.x);
    }

    private static bool InsideTriangle(
        Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        float d1 = Cross(p, a, b);
        float d2 = Cross(p, b, c);
        float d3 = Cross(p, c, a);

        bool negative = d1 < -0.00001f ||
                        d2 < -0.00001f ||
                        d3 < -0.00001f;

        bool positive = d1 > 0.00001f ||
                        d2 > 0.00001f ||
                        d3 > 0.00001f;

        return !(negative && positive);
    }
}
