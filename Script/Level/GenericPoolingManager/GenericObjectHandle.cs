using UnityEngine;
using System.Collections;
using System.IO;


#if UNITY_EDITOR
using UnityEditor;
#endif

//-----------------------------------
// PrefabIdentity
// - 仅用于在 Prefab 上记录自身的名称（在编辑器 OnValidate 自动回填）
// - 运行时不写入，仅在编辑器环境执行
//-----------------------------------
public class GenericObjectHandle : MonoBehaviour
{
    public GenericPoolingManager.GenericType m_GenericType;
    [SerializeField] private string m_PrefabName = "";

    //延迟回收
    public float m_RecycleDelay = 0.0f;
    public string GetPrefabName() { return m_PrefabName; }
    [SerializeField]
    private FeedbackPlayer m_ActiveFeedback;
    //延迟回收回调
    [SerializeField]
    private FeedbackPlayer m_RecycleDelayFeedback;
    //[SerializeField]
    //private FeedbackPlayer m_RecycleFeedback;
    //防竞态：对象复用时取消旧协程，避免“取出来又被回收”
    private Coroutine m_RecycleCoroutine;

    public void SetActive(bool v)
    {
        gameObject.SetActive(v);
        if (v)
        {
            CancelPendingRecycle();
            m_ActiveFeedback?.PlayFeedback(new FeedbackParam());
        }
        //else
        //{
        //    m_RecycleFeedback?.PlayFeedback(new FeedbackParam());
        //}
    }
    public void RequestRecycle()
    {
        // 防止重复调用导致多个协程同时回收
        if (m_RecycleCoroutine != null)
        {
            StopCoroutine(m_RecycleCoroutine);
            m_RecycleCoroutine = null;
        }

        // 回收开始就播（不等待）
        if (m_RecycleDelayFeedback != null)
        {
            m_RecycleDelayFeedback.PlayFeedback(new FeedbackParam());
        }

        if (m_RecycleDelay <= 0.0f)
        {
            // 注意：这里建议调用 Pool 的“立即入池”接口，避免 RecycleItem 再次走 RequestRecycle 递归
            GenericPoolingManager.Instance.InternalRecycleNow(this);
            return;
        }
        m_RecycleCoroutine = StartCoroutine(CoRecycleAfterDelay());
    }
    //-----------------------------------
    // CancelPendingRecycle
    // - 对象被取出复用 / SetActive(true) 时调用
    //-----------------------------------
    public void CancelPendingRecycle()
    {
        if (m_RecycleCoroutine != null)
        {
            StopCoroutine(m_RecycleCoroutine);
            m_RecycleCoroutine = null;
        }
        // 可选：复用时停掉回收反馈残留
        if (m_RecycleDelayFeedback != null && m_RecycleDelayFeedback.IsPlaying())
        {
            m_RecycleDelayFeedback.Stop();
        }
    }

    private IEnumerator CoRecycleAfterDelay()
    {
        yield return new WaitForSeconds(m_RecycleDelay);
        m_RecycleCoroutine = null;
        GenericPoolingManager.Instance.InternalRecycleNow(this);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!string.IsNullOrEmpty(m_PrefabName))
        {
            return;
        }

        if (!PrefabUtility.IsPartOfPrefabAsset(gameObject))
        {
            return;
        }

        string assetPath = AssetDatabase.GetAssetPath(gameObject);
        if (string.IsNullOrEmpty(assetPath))
        {
            return;
        }

        string assetName = Path.GetFileNameWithoutExtension(assetPath);
        if (string.IsNullOrEmpty(assetName))
        {
            return;
        }

        m_PrefabName = assetName;
        EditorUtility.SetDirty(this);
    }
#endif
}
