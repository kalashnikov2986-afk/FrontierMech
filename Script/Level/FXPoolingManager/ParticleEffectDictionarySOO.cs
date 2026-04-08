using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "New Particle Effect Dictionary", menuName = "ScriptableObjects/Pooling/ParticleEffectDictionarySOO")]
public class ParticleEffectDictionarySOO : ScriptableObject
{
    public List<ParticleEffect> m_Resources = new List<ParticleEffect>();

    private void OnValidate()
    {
        foreach (ParticleEffect resource in m_Resources)
        {
            if (resource.m_ResPrefab != null)
            {
                resource.m_ResName = resource.m_ResPrefab.name;
            }
        }
    }
#if UNITY_EDITOR
    public string m_FolderPath = "Assets/GameRes/VFX/Pooling"; // 默认路径，可在 Inspector 修改

    public void PopulateFromFolder()
    {
        // 清空现有列表
        m_Resources.Clear();

        // 查找指定目录下所有 ParticleEffect 类型资源
        string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { m_FolderPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
            GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (obj != null)
            {
                ParticleEffect item = new ParticleEffect();
                item.m_ResPrefab = obj;
                item.m_ResName = obj.name;
                //ParticleEffect pe = item.GetComponent<ParticleEffect>();
                m_Resources.Add(item);
            }
        }

        // 标记为已修改并保存
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
        Debug.Log($"[{nameof(ParticleEffectDictionarySOO)}] Populated {m_Resources.Count} items from folder '{m_FolderPath}'.");
    }
#endif
}
