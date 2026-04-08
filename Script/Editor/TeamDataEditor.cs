#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DataAssetTeam))]
public class TeamDataEditor : Editor
{
    private string _lastParseLog = "";

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();
        if (GUILayout.Button("Parse From Asset Name"))
        {
            ParseAndFill((DataAssetTeam)target);
        }

        if (!string.IsNullOrEmpty(_lastParseLog))
        {
            EditorGUILayout.HelpBox(_lastParseLog, MessageType.Info);
        }
    }

    private void ParseAndFill(DataAssetTeam team)
    {
        var assetPath = AssetDatabase.GetAssetPath(team);
        var assetName = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        Undo.RecordObject(team, "Parse TeamData from name");

        var ok = ParseName(
            assetName,
            out var unitCounts,
            out int? minD,
            out int? minE
        );

        if (!ok)
        {
            _lastParseLog = $"No units parsed from '{assetName}'. " +
                            $"Expected like 'f1_checkpoint_ArackX2_GastaroidX3_D2_E3'.";
            return;
        }

        if (minD.HasValue) team.m_MinDefenderNum = minD.Value;
        if (minE.HasValue) team.m_MinEngagerNum = minE.Value;

        team.m_Members.Clear();

        var unresolved = new List<string>();

        foreach (var kv in unitCounts)
        {
            string unitName = kv.Key;
            int count = kv.Value;

            var data = FindAIData(unitName);
            if (data == null)
            {
                unresolved.Add($"{unitName}x{count}");
                for (int i = 0; i < count; i++) team.m_Members.Add(null);
                continue;
            }

            for (int i = 0; i < count; i++)
                team.m_Members.Add(data);
        }

        _lastParseLog = BuildLog(assetName, unitCounts, minD, minE, unresolved);

        EditorUtility.SetDirty(team);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// Parse strings like:
    /// "f1_checkpoint_ArackX2_GastaroidX3_D2_E3"
    /// Also supports ranges: "GastaridX8-12" (uses min=8).
    /// </summary>
    private static bool ParseName(
        string name,
        out Dictionary<string, int> unitCounts,
        out int? minDef,
        out int? minEng
    )
    {
        unitCounts = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase);
        minDef = null;
        minEng = null;

        // normalize
        var s = name.Replace('-', '_');

        // unit tokens: NameX12 or NameX8-12
        // captures: 1=Name, 2=min, 3=max(optional)
        var unitRegex = new Regex(@"([A-Za-z]+)X(\d+)(?:-(\d+))?", RegexOptions.IgnoreCase);
        var matches = unitRegex.Matches(s);

        foreach (Match m in matches)
        {
            string unit = m.Groups[1].Value;
            int cmin = int.Parse(m.Groups[2].Value);
            int count = cmin; // choose min if a range present
            unitCounts[unit] = unitCounts.TryGetValue(unit, out var old) ? old + count : count;
        }

        var d = Regex.Match(s, @"_D(\d+)", RegexOptions.IgnoreCase);
        if (d.Success) minDef = int.Parse(d.Groups[1].Value);

        var e = Regex.Match(s, @"_E(\d+)", RegexOptions.IgnoreCase);
        if (e.Success) minEng = int.Parse(e.Groups[1].Value);

        return unitCounts.Count > 0;
    }

    /// <summary>
    /// Try to resolve an AIData asset by name (case-insensitive).
    /// Prefers exact file-name match; otherwise takes first found.
    /// </summary>
    private static AIData FindAIData(string unitName)
    {
        // Exact-name preferred
        var guids = AssetDatabase.FindAssets($"t:AIData {unitName}");
        if (guids == null || guids.Length == 0) return null;

        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var fileName = System.IO.Path.GetFileNameWithoutExtension(path);
            if (string.Equals(fileName, unitName, System.StringComparison.OrdinalIgnoreCase))
            {
                return AssetDatabase.LoadAssetAtPath<AIData>(path);
            }
        }

        // Fallback: first hit
        var firstPath = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<AIData>(firstPath);
    }

    private static string BuildLog(
        string assetName,
        Dictionary<string, int> units,
        int? minD,
        int? minE,
        List<string> unresolved
    )
    {
        var unitList = units.Select(kv => $"{kv.Key}¡Á{kv.Value}");
        var msg = $"Parsed '{assetName}':\n- Units: {string.Join(", ", unitList)}";
        msg += $"\n- D¡Ý{(minD.HasValue ? minD.Value.ToString() : "(unchanged)")}";
        msg += $", E¡Ý{(minE.HasValue ? minE.Value.ToString() : "(unchanged)")}";
        if (unresolved.Count > 0)
            msg += $"\n- Missing AIData: {string.Join(", ", unresolved)}";
        return msg;
    }
}
#endif
