//-----------------------------------
// GlobalAudioSourcePoolingManager
// - 全局音频池：复用 AudioSource 以避免频繁创建销毁
// - 用法：PlayAudio(clip,pos,duration) → 自动回收
//-----------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GlobalAudioSourcePoolingManager : MonoBehaviour
{
    public static GlobalAudioSourcePoolingManager Instance { get; private set; }

    public int m_InitPoolSize = 20;
    [SerializeField] private GameObject m_Prefab;       // 必须带 AudioSource
    private Queue<AudioSource> m_AudioSourcePool = new Queue<AudioSource>();
    private GameObject m_AudioRoot;

    //-----------------------------------
    // Awake：单例；重复创建时仅初始化已有实例
    //-----------------------------------
    void Awake()
    {
        if (Instance != null)
        {
            Instance.Initialize();
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Initialize();
    }

    //-----------------------------------
    // Initialize：建立池
    //-----------------------------------
    protected void Initialize()
    {
        InitializePool();
    }

    //-----------------------------------
    // CreateItem：实例化带 AudioSource 的对象并放回池
    //-----------------------------------
    private AudioSource CreateItem()
    {
        GameObject obj = GameObject.Instantiate(m_Prefab);
        obj.name = "PooledAudioSource";
        obj.transform.SetParent(m_AudioRoot.transform);

        AudioSource audioSource = obj.GetComponent<AudioSource>();

        // 修正2：AudioSource 不能处于 Inactive 时 PlayOneShot 立即结束，所以等回收后再关active
        obj.SetActive(false);

        m_AudioSourcePool.Enqueue(audioSource);
        return audioSource;
    }

    //-----------------------------------
    // InitializePool：预建对象池
    //-----------------------------------
    private void InitializePool()
    {
        m_AudioSourcePool.Clear();

        if (!m_AudioRoot)
            m_AudioRoot = new GameObject("AudioRoot");

        for (int i = 0; i < m_InitPoolSize; i++)
            CreateItem();
    }

    //-----------------------------------
    // PlayAudio：拉取源、播放一次、延迟回收
    //-----------------------------------
    public AudioSource PlayAudio(AudioClip audioClip, Vector3 position, float duration, float volume = 1.0f)
    {
        AudioSource audioSource;

        if (m_AudioSourcePool.Count > 0)
            audioSource = m_AudioSourcePool.Dequeue();
        else
            audioSource = CreateItem();

        audioSource.transform.position = position;
        audioSource.gameObject.SetActive(true);
        audioSource.Stop();
        audioSource.PlayOneShot(audioClip, volume);

        StartCoroutine(RecycleAudioSource(audioSource, duration));

        return audioSource;
    }

    public void StopAudio(AudioSource source)
    {
        source.Stop();
    }

    //-----------------------------------
    // RecycleAudioSource：等待后回收
    //-----------------------------------
    private IEnumerator RecycleAudioSource(AudioSource audioSource, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (audioSource != null)
        {
            audioSource.gameObject.SetActive(false);
            m_AudioSourcePool.Enqueue(audioSource);
        }
    }
}
