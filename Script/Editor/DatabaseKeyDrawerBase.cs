//-----------------------------------
// DatabaseKeyDrawerBase<TDatabase, TData>
//-----------------------------------
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public abstract class DatabaseKeyDrawerBase<TDatabase, TData> : PropertyDrawer
    where TDatabase : DatabaseBase<TData>
    where TData : UnityEngine.Object
{
    private TDatabase m_CachedDatabase;

    protected abstract string DefaultDatabasePath { get; }
    protected abstract string GetKey(TData data);

    protected virtual string GetDisplayName(TData data, string key)
    {
        return data.name + " [" + key + "]";
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.String)
        {
            EditorGUI.LabelField(position, label.text, "This drawer only supports string.");
            return;
        }

        TDatabase database = GetDatabase();
        if (database == null)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        List<TData> dataList = database.GetAll();

        List<string> displayOptions = new List<string>();
        List<string> valueOptions = new List<string>();

        displayOptions.Add("<None>");
        valueOptions.Add(string.Empty);

        string currentValue = property.stringValue;
        bool currentValueFound = string.IsNullOrEmpty(currentValue);

        for (int i = 0; i < dataList.Count; i++)
        {
            TData data = dataList[i];
            if (data == null)
            {
                continue;
            }

            string key = GetKey(data);
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            valueOptions.Add(key);
            displayOptions.Add(GetDisplayName(data, key));

            if (key == currentValue)
            {
                currentValueFound = true;
            }
        }

        if (!currentValueFound)
        {
            valueOptions.Add(currentValue);
            displayOptions.Add("<Missing> [" + currentValue + "]");
        }

        int currentIndex = 0;
        for (int i = 0; i < valueOptions.Count; i++)
        {
            if (valueOptions[i] == currentValue)
            {
                currentIndex = i;
                break;
            }
        }

        int newIndex = EditorGUI.Popup(position, label.text, currentIndex, displayOptions.ToArray());
        property.stringValue = valueOptions[newIndex];
    }

    private TDatabase GetDatabase()
    {
        if (m_CachedDatabase == null)
        {
            m_CachedDatabase = LoadDefaultDatabase();
        }

        return m_CachedDatabase;
    }

    protected virtual TDatabase LoadDefaultDatabase()
    {
        if (!string.IsNullOrEmpty(DefaultDatabasePath))
        {
            TDatabase database = AssetDatabase.LoadAssetAtPath<TDatabase>(DefaultDatabasePath);
            if (database != null)
            {
                return database;
            }
        }

        string filter = "t:" + typeof(TDatabase).Name;
        string[] guids = AssetDatabase.FindAssets(filter);
        if (guids == null || guids.Length == 0)
        {
            Debug.LogWarning("No database found for type: " + typeof(TDatabase).Name);
            return null;
        }

        if (guids.Length > 1)
        {
            Debug.LogWarning("Multiple databases found for type: " + typeof(TDatabase).Name + ", using first one.");
        }

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<TDatabase>(path);
    }
}
#endif