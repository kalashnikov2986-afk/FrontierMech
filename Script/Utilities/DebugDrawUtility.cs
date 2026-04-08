using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

public static class DebugDrawUtility
{
    private static DebugDrawUtilityMono _instance;
    private static DebugDrawUtilityMono Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject utilityObject = new GameObject("DebugDrawUtility");
                _instance = utilityObject.AddComponent<DebugDrawUtilityMono>();
            }
            return _instance;
        }
    }

    public static void DrawLabel(Vector3 position, string text, Color color, float duration = 1.0f)
    {
        Instance.AddLabel(position, text, color, duration);
    }

    public static void DrawLine(Vector3 start, Vector3 end, Color color, float duration = 1.0f)
    {
        Instance.AddLine(start, end, color, duration);
    }
    public static void RemoveAllLabels()
    {
        Instance.RemoveAllLabels();
    }

    private class DebugDrawUtilityMono : MonoBehaviour
    {
        private struct DebugLabel
        {
            public Vector3 Position;
            public string Text;
            public Color Color;
            public float EndTime;
        }

        private struct DebugLine
        {
            public Vector3 Start;
            public Vector3 End;
            public Color Color;
            public float EndTime;
        }

        private readonly List<DebugLabel> labels = new List<DebugLabel>();
        private readonly List<DebugLine> lines = new List<DebugLine>();

        public void AddLabel(Vector3 position, string text, Color color, float duration)
        {
            labels.Add(new DebugLabel
            {
                Position = position,
                Text = text,
                Color = color,
                EndTime = Time.time + duration
            });
        }

        public void AddLine(Vector3 start, Vector3 end, Color color, float duration)
        {
            lines.Add(new DebugLine
            {
                Start = start,
                End = end,
                Color = color,
                EndTime = Time.time + duration
            });
        }

        private void Update()
        {
            labels.RemoveAll(label => label.EndTime < Time.time);
            lines.RemoveAll(line => line.EndTime < Time.time);
        }

        public void RemoveAllLabels()
        {
            labels.Clear();
        }
#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            foreach (var label in labels)
            {
                Handles.color = label.Color;
                GUIStyle style = new GUIStyle();
                style.normal.textColor = label.Color;
                style.fontSize = 12;
                Handles.Label(label.Position, label.Text, style);
            }

            foreach (var line in lines)
            {
                Gizmos.color = line.Color;
                Gizmos.DrawLine(line.Start, line.End);
            }
        }
#endif
    }
}
