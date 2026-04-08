using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "New Generic Object Dictionary", menuName = "ScriptableObjects/Pooling/GenericObjectDictionarySO")]
public class GenericObjectDictionarySO : ScriptableObject
{
    public List<GenericObject> m_Resources = new List<GenericObject>();

    //-----------------------------------
    // 编辑器方法：从指定目录填充列表
    //-----------------------------------
#if UNITY_EDITOR
    public string m_FolderPath = "Assets/GameRes/Projectiles/Poolings"; // 默认路径，可在 Inspector 修改

    public void PopulateFromFolder()
    {
        // 清空旧列表
        m_Resources.Clear();

        // 查找指定目录下的所有资源（假设 GenericObject 是一个 ScriptableObject 类型或你要用的类型）
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { m_FolderPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (obj != null)
            {
                GenericObjectHandle entry = obj.GetComponent<GenericObjectHandle>();
                GenericObject item = new GenericObject();
                item.m_ResPrefab = entry;
                item.m_ResName = obj.name;
                //ParticleEffect pe = item.GetComponent<ParticleEffect>();
                m_Resources.Add(item);
            }
        }

        // 标记脏并保存资产
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
        Debug.Log($"[{nameof(GenericObjectDictionarySO)}] Populated {m_Resources.Count} items from folder '{m_FolderPath}'.");
    }
#endif

    private void OnValidate()
    {
        foreach (GenericObject resource in m_Resources)
        {
            if (resource.m_ResPrefab != null)
            {
                resource.m_ResName = resource.m_ResPrefab.name;
            }
        }
    }
}
