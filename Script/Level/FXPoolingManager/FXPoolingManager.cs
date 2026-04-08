using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ParticleEffect
{
    public string m_ResName;
    public GameObject m_ResPrefab;
    public int m_InitPoolSize;
    public float m_RecycleTime;
}

public class FXPoolingManager : MonoBehaviour
{
    public static FXPoolingManager Instance { get; private set; }
    public Dictionary<string, ParticleEffect> m_AssetList = new Dictionary<string, ParticleEffect>();

    public bool m_bUsePooling = true;
    public ParticleEffectDictionarySOO m_AssetDictionaryO;
    private Dictionary<string, Queue<GameObject>> m_InstancePool = new Dictionary<string, Queue<GameObject>>();
    private GameObject m_Root;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            Initialize();
        }
        else
        {
            Instance.Initialize();
        }
    }
    protected void Initialize()
    {
        m_InstancePool.Clear();
        if (!m_Root)
        {
            m_Root = new GameObject(this.GetType().ToString());
            m_Root.transform.parent = null;
        }
        m_AssetList.Clear();
        if (m_AssetDictionaryO == null)
            Debug.LogError("FXPoolingManager m_AssetDictionaryO is null");
        else
        {
            //Debug.LogError($"FXPoolingManager count {m_AssetDictionaryO.m_Resources.Count}");
        }
        for (int i = 0; i < m_AssetDictionaryO.m_Resources.Count; i++)
        {
            //Debug.LogError($"FXPoolingManager add {m_AssetDictionaryO.m_Resources[i].m_ResName}");
            m_AssetList.Add(m_AssetDictionaryO.m_Resources[i].m_ResName, m_AssetDictionaryO.m_Resources[i]);
        }

        if (m_bUsePooling)
        {
            InitializePools();
        }
    }
    private void InitializePools()
    {
        foreach (KeyValuePair<string, ParticleEffect> kv in m_AssetList)
        {
            Queue<GameObject> pool = new Queue<GameObject>();
            for (int i = 0; i < kv.Value.m_InitPoolSize; i++)
            {
                GameObject obj = Instantiate(kv.Value.m_ResPrefab);
                obj.transform.parent = m_Root.transform;
                obj.SetActive(false);
                pool.Enqueue(obj);
            }
            m_InstancePool[kv.Value.m_ResName] = pool;
        }
    }
    public GameObject PlayEffect(string resName, Vector3 position, Quaternion rot, float recycleTime = 0, Transform parent = null, float scale = 1.0f)
    {
        if (resName == "None")
            return null;
        if (m_bUsePooling)
        {
            return PlayEffectWithPooling(resName, position, rot, recycleTime, parent, scale);
        }
        else
        {
            return PlayEffectWithoutPooling(resName, position, rot, recycleTime, parent, scale);
        }
    }
    private GameObject PlayEffectWithPooling(string resName, Vector3 position, Quaternion rot, float recycleTime = 0, Transform parent = null, float scale = 1.0f)
    {
        //Debug.LogError($"PlayEffectWithPooling1 {resName}");
        if (m_InstancePool.TryGetValue(resName, out Queue<GameObject> queue))
        {
           // Debug.LogError($"PlayEffectWithPooling2 {resName}");
            GameObject effect;

            // If the pool is empty, instantiate a new object and add it to the pool
            if (queue.Count > 0)
            {
                effect = queue.Dequeue();
            }
            else
            {
                effect = Instantiate(m_AssetList[resName].m_ResPrefab);
                effect.transform.parent = m_Root.transform; // Set the parent to the root object
            }

            // Setup the effect and return it
            if (parent != null)
                effect.transform.parent = parent;
            effect.transform.position = position;
            effect.transform.rotation = rot;
            effect.SetActive(true);
            effect.transform.localScale = Vector3.one * scale;
            PlayParticleEffect(effect);

            if (recycleTime <= 0)
            {
                recycleTime = m_AssetList[resName].m_RecycleTime;
            }
            //Debug.LogError($"PlayEffectWithPooling3 {resName}");
            StartCoroutine(RecycleEffect(resName, effect, recycleTime));
            return effect;
        }
        else
        {
            Debug.LogError("FXPoolingManager item not found: " + resName);
            return null;
        }
    } 
    private GameObject PlayEffectWithoutPooling(string resName, Vector3 position, Quaternion rot, float recycleTime = 0, Transform parent = null, float scale = 1.0f)
    {
        if (m_AssetList.TryGetValue(resName, out ParticleEffect particleEffect))
        {
            GameObject effect = Instantiate(particleEffect.m_ResPrefab, position, rot);
            if (parent != null)
                effect.transform.parent = parent;
            effect.transform.position = position;
            effect.transform.rotation = rot;
            effect.transform.localScale = Vector3.one * scale;
            PlayParticleEffect(effect);
            if (recycleTime <= 0)
            {
                recycleTime = particleEffect.m_RecycleTime;
            }
            StartCoroutine(RecycleEffect(resName, effect, recycleTime));
            return effect;
        }
        else
        {
            Debug.LogError("FXPoolingManager item not found: " + resName);
            return null;
        }
    }
    /*
    public GameObject GetEffect(string effectName, Vector3 position, Quaternion rot, float scale = 1.0f)
    {
        if (m_bUsePooling)
        {
            return GetEffectWithPooling(effectName, position, rot, scale);
        }
        else
        {
            return GetEffectWithoutPooling(effectName, position, rot, scale);
        }
    }

    private GameObject GetEffectWithPooling(string resName, Vector3 position, Quaternion rot, float scale = 1.0f)
    {
        if (m_InstancePool.TryGetValue(resName, out Queue<GameObject> queue))
        {
            GameObject effect;
            // If the pool is empty, instantiate a new object and add it to the pool
            if (queue.Count > 0)
            {
                effect = queue.Dequeue();
            }
            else
            {
                // Instantiate new object since pool is empty
                effect = Instantiate(m_AssetList[resName].m_ResPrefab);
                effect.transform.parent = m_Root.transform; // Set the parent to the root object
            }

            // Setup the effect
            effect.transform.position = position;
            effect.transform.rotation = rot;
            effect.transform.localScale = Vector3.one * scale;
            return effect;
        }
        else
        {
            Debug.LogError("FXPoolingManager item not found: " + resName);
            return null;
        }
    }

    private GameObject GetEffectWithoutPooling(string resName, Vector3 position, Quaternion rot, float scale = 1.0f)
    {
        if (m_AssetList.TryGetValue(resName, out ParticleEffect particleEffect))
        {
            GameObject effect = Instantiate(particleEffect.m_ResPrefab, position, rot);
            effect.transform.position = position;
            effect.transform.rotation = rot;
            effect.transform.localScale = Vector3.one * scale;
            return effect;
        }
        else
        {
            Debug.LogError("FXPoolingManager item not found: " + resName);
            return null;
        }
    }
    */
    private void PlayParticleEffect(GameObject effect)
    {
        AudioSource ass = effect.GetComponentInChildren<AudioSource>();
        if (ass)
        {
            ass.Stop();
            ass.Play();
        }

        ParticleSystem par = effect.GetComponentInChildren<ParticleSystem>();
        if (par)
        {
            par.Play(true);
        }
    }

    private IEnumerator RecycleEffect(string resName, GameObject effect, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (m_bUsePooling)
        {
            if(effect == null)
            {
                Debug.LogError("RecycleEffect Error" + resName);
            }
            if (m_Root != null)
                effect.transform.parent = m_Root.transform;
            effect.SetActive(false);
            m_InstancePool[resName].Enqueue(effect);
        }
        else
        {
            Destroy(effect);
        }
    }
}
