using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoadingScene : MonoBehaviour
{
    [SerializeField]
    private Slider m_ProgressUI;
    private string m_SceneName;
    // Start is called before the first frame update
    void Start()
    {
        m_SceneName = GameMain.Instance.GetSceneToLoad();
        if (m_SceneName == "" || m_SceneName == null)
            m_SceneName = "GameRes/Level/OperationDesert/OperationDesert";
            //m_SceneName = "GameRes/Scene/PrototypeDemo2";
        StartCoroutine(LoadSceneAsync(m_SceneName));
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private IEnumerator LoadSceneAsync(string sceneName)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            // Update the progress bar based on the loading progress
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            if (m_ProgressUI != null)
            {
                m_ProgressUI.value = progress;
            }
            
            // Debug log for testing progress
            //Debug.Log($"Loading progress: {progress * 100}%");

            // Allow scene activation once loading is complete
            if (operation.progress >= 0.9f)
            {
                yield return new WaitForSeconds(1f); // Optional delay for polish
                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}
