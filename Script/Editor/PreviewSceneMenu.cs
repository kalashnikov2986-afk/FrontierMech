#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PreviewSceneMenu
{
    private const string k_MenuRoot = "Tools/Preview Scenes/";
    //private const string k_MenuItem_ToggleCommonLighting = k_MenuRoot + "Common Lighting (Load/Unload) %#L"; // Ctrl/Cmd + Shift + /
    //private const string k_CommonLightingScenePath = "Assets/Scenes/Dev/LightScene/LightingPreview_Common_Editor.unity";

    private const string k_MenuItem_OpenSandboxTrain = k_MenuRoot + "Open SandBox Train (Single) %#K";
    private const string k_MenuItem_OpenSandboxMonster = k_MenuRoot + "Open SandBox Monster (Single) %#L";
    private const string k_MenuItem_OpenGameSystem = k_MenuRoot + "Open GameSystem (Single) %#J";
    private const string k_SandboxTrainScenePath = "Assets/Scenes/Dev/SandBoxTrain/SandBoxTrain.unity";
    private const string k_SandboxMonsterScenePath = "Assets/Scenes/Dev/SandBoxMonster_New/SandBoxMonster_New.unity";
    private const string k_GameSystemScenePath = "Assets/Scenes/Dev/GameSystem/GameSystem.unity";
    //-----------------------------------
    // 菜单：如果没加载则 Additive 打开；如果已加载则关闭
    //-----------------------------------
    /*
    [MenuItem(k_MenuItem_ToggleCommonLighting)]
    private static void ToggleCommonLighting_LoadOrUnload()
    {
        if (Application.isPlaying)
        {
            return;
        }

        if (!IsSceneAssetPathValid(k_CommonLightingScenePath))
        {
            Debug.LogError("PreviewSceneMenu: Scene path not found: " + k_CommonLightingScenePath);
            return;
        }

        ToggleSceneByPathLoadOrUnload(k_CommonLightingScenePath);
    }
    
    //-----------------------------------
    // Validate：仅用于在 Play Mode 禁用菜单（不再设置勾选）
    //-----------------------------------
    [MenuItem(k_MenuItem_ToggleCommonLighting, true)]
    private static bool ToggleCommonLighting_Validate()
    {
        return !Application.isPlaying;
    }
    
    //-----------------------------------
    // 内部工具
    //-----------------------------------
    private static void ToggleSceneByPathLoadOrUnload(string scenePath)
    {
        Scene sc = SceneManager.GetSceneByPath(scenePath);

        if (sc.IsValid() && sc.isLoaded)
        {
            EditorSceneManager.CloseScene(sc, true);
        }
        else
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        }
    }
    */
    private static bool IsSceneAssetPathValid(string scenePath)
    {
        SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        return sceneAsset != null;
    }
    //-----------------------------------
    // 菜单：全新打开 SandBoxTrain 场景（Single）
    //-----------------------------------
    [MenuItem(k_MenuItem_OpenSandboxTrain)]
    private static void OpenSandboxTrain_Single()
    {
        if (Application.isPlaying)
        {
            return;
        }

        if (!IsSceneAssetPathValid(k_SandboxTrainScenePath))
        {
            Debug.LogError(
                "PreviewSceneMenu: Scene path not found: " + k_SandboxTrainScenePath);
            return;
        }

        // 可选：提示保存当前场景
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EditorSceneManager.OpenScene(
            k_SandboxTrainScenePath,
            OpenSceneMode.Single);
    }
    [MenuItem(k_MenuItem_OpenSandboxMonster)]
    private static void OpenSandboxMonster_Single()
    {
        if (Application.isPlaying)
        {
            return;
        }

        if (!IsSceneAssetPathValid(k_SandboxMonsterScenePath))
        {
            Debug.LogError(
                "PreviewSceneMenu: Scene path not found: " + k_SandboxMonsterScenePath);
            return;
        }

        // 可选：提示保存当前场景
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EditorSceneManager.OpenScene(
            k_SandboxMonsterScenePath,
            OpenSceneMode.Single);
    }

    [MenuItem(k_MenuItem_OpenGameSystem)]
    private static void OpenGameSystem_Single()
    {
        if (Application.isPlaying)
        {
            return;
        }

        if (!IsSceneAssetPathValid(k_GameSystemScenePath))
        {
            Debug.LogError(
                "PreviewSceneMenu: Scene path not found: " + k_GameSystemScenePath);
            return;
        }

        // 可选：提示保存当前场景
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EditorSceneManager.OpenScene(
            k_GameSystemScenePath,
            OpenSceneMode.Single);
    }
}
#endif
