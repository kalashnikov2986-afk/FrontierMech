using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

//-----------------------------------
/*
// SceneChunkUtility
// - 全局静态工具：异步加载 / 卸载 Addressables 子场景
// - 返回 IEnumerator，由调用者 StartCoroutine
//-----------------------------------
public static class SceneChunkUtility
{
    //-----------------------------------
    // 按 key 异步加载一个 Addressables 场景（Additive）
    // keyOrAddress: Addressables 的 key / 地址
    // onLoaded: 加载完成回调 (SceneInstance, SceneChunk)
    //-----------------------------------
    public static IEnumerator LoadSceneChunkAsync(
        string keyOrAddress,
        Action<SceneInstance, SceneChunk> onLoaded)
    {
        if (string.IsNullOrEmpty(keyOrAddress))
        {
            Debug.LogError("[SceneChunkUtility] Invalid key/address.");
            yield break;
        }

        AsyncOperationHandle<SceneInstance> handle =
            Addressables.LoadSceneAsync(keyOrAddress, LoadSceneMode.Additive, true);

        // 等待场景加载完成（内部也是 SceneManager.LoadSceneAsync）:contentReference[oaicite:2]{index=2}
        yield return handle;

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            Debug.LogError("[SceneChunkUtility] LoadSceneAsync failed: " + keyOrAddress);
            Addressables.Release(handle);
            yield break;
        }

        SceneInstance sceneInstance = handle.Result;
        Scene scene = sceneInstance.Scene;

        // 在该 scene 的 root 中找 SceneChunk
        SceneChunk sceneChunk = FindSceneChunkInScene(scene);
        if (sceneChunk == null)
        {
            Debug.LogWarning("[SceneChunkUtility] No SceneChunk found in scene: " + scene.name);
        }
        else
        {
            // 把 handle 塞回 SceneChunk，卸载时会用到
            sceneChunk.SetSceneHandle(handle);
        }

        if (onLoaded != null)
        {
            onLoaded(sceneInstance, sceneChunk);
        }
    }

    //-----------------------------------
    // 按 SceneChunk 卸载（优先使用 Addressables.UnloadSceneAsync）
    //-----------------------------------
    public static IEnumerator UnloadSceneChunkAsync(
        SceneChunk sceneChunk,
        Action onUnloaded)
    {
        if (sceneChunk == null)
        {
            yield break;
        }

        AsyncOperationHandle<SceneInstance> handle;
        if (sceneChunk.TryGetSceneHandle(out handle) && handle.IsValid())
        {
            AsyncOperationHandle<SceneInstance> unloadHandle =
                Addressables.UnloadSceneAsync(handle, true);

            yield return unloadHandle;
        }
        else
        {
            // 非 Addressables 或 handle 丢失的兜底：直接卸载该 chunk 所在场景
            Scene scene = sceneChunk.gameObject.scene;
            AsyncOperation op = SceneManager.UnloadSceneAsync(scene);
            if (op != null)
            {
                yield return op;
            }
        }

        if (onUnloaded != null)
        {
            onUnloaded();
        }
    }

    //-----------------------------------
    // 在一个 Scene 中寻找第一个 SceneChunk
    //-----------------------------------
    private static SceneChunk FindSceneChunkInScene(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();  // 只返回该 Scene 的根物体:contentReference[oaicite:3]{index=3}

        for (int i = 0; i < roots.Length; i++)
        {
            SceneChunk chunk = roots[i].GetComponentInChildren<SceneChunk>();
            if (chunk != null)
            {
                return chunk;
            }
        }

        return null;
    }
}
*/