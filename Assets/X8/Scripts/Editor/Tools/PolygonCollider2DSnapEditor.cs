
using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;

[CustomEditor(typeof(PolygonCollider2D))]
[CanEditMultipleObjects]
public class PolygonCollider2DSnapEditor : Editor
{
    private Editor defaultEditor;
    private float gridSize = 1f;

    private void OnEnable()
    {
        Type editorType = FindNativeEditor();

        if (editorType != null)
        {
            defaultEditor = CreateEditor(targets, editorType);

            Debug.Log(
                "Inspector nativo encontrado: " + editorType.FullName
            );
        }
        else
        {
            Debug.LogError(
                "Editor nativo do PolygonCollider2D não encontrado."
            );
        }
    }

    private Type FindNativeEditor()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;

            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types;
            }
            catch
            {
                continue;
            }

            foreach (Type type in types)
            {
                if (type == null)
                    continue;

                if (type == typeof(PolygonCollider2DSnapEditor))
                    continue;

                if (!typeof(Editor).IsAssignableFrom(type))
                    continue;

                if (type.Name == "PolygonCollider2DEditor")
                    return type;
            }
        }

        return null;
    }

    private void OnDisable()
    {
        if (defaultEditor != null)
        {
            DestroyImmediate(defaultEditor);
            defaultEditor = null;
        }
    }

    public override void OnInspectorGUI()
    {
        if (defaultEditor != null)
        {
            defaultEditor.OnInspectorGUI();
        }
        else
        {
            EditorGUILayout.HelpBox(
                "Inspector nativo não encontrado. " +
                "Verifique o Console.",
                MessageType.Error
            );
        }

        EditorGUILayout.Space(10);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.LabelField(
            "POLYGON COLLIDER SNAP",
            EditorStyles.boldLabel
        );

        gridSize = EditorGUILayout.FloatField(
            "Grid Size",
            gridSize
        );

        gridSize = Mathf.Max(0.0001f, gridSize);

        EditorGUILayout.Space(5);

        GUI.backgroundColor = new Color(0.35f, 0.85f, 0.45f);

        if (GUILayout.Button(
            "SNAP ALL VERTICES",
            GUILayout.Height(32)))
        {
            foreach (UnityEngine.Object obj in targets)
            {
                PolygonCollider2D polygon =
                    obj as PolygonCollider2D;

                if (polygon != null)
                    SnapAll(polygon);
            }
        }

        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();
    }

    private void OnSceneGUI()
    {
        //if (defaultEditor != null)
        //    defaultEditor.OnSceneGUI();
    }

    private void SnapAll(PolygonCollider2D polygon)
    {
        Undo.RecordObject(
            polygon,
            "Snap All Polygon Vertices"
        );

        for (int path = 0; path < polygon.pathCount; path++)
        {
            Vector2[] points = polygon.GetPath(path);

            for (int i = 0; i < points.Length; i++)
            {
                points[i].x =
                    Mathf.Round(points[i].x / gridSize) * gridSize;

                points[i].y =
                    Mathf.Round(points[i].y / gridSize) * gridSize;
            }

            polygon.SetPath(path, points);
        }

        EditorUtility.SetDirty(polygon);

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            polygon
        );
    }
}
