using UnityEngine;
using UnityEditor;

public static class MaterialSaver
{
    //-----------------------------------
    // 把选中物体的当前材质保存为 .mat 资源
    //-----------------------------------
    [MenuItem("Tools/Save Selected Renderer Material")]
    public static void SaveSelectedRendererMaterial()
    {
        GameObject go = Selection.activeGameObject;
        if (go == null)
        {
            Debug.LogWarning("请选择一个带 Renderer 的 GameObject。");
            return;
        }

        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer == null)
        {
            Debug.LogWarning("选中的物体没有 Renderer 组件。");
            return;
        }

        // 注意：renderer.material 会在运行时自动实例化一个“独立副本”
        // 如果你想把“每个物体单独改过的材质”导出，就用 material
        // 如果是改的原始资产，用 sharedMaterial
        Material runtimeMat = renderer.material;

        // 复制一份，避免直接把场景里的实例对象拿去当资源
        Material newMat = Object.Instantiate(runtimeMat);
        newMat.name = runtimeMat.name + "_Baked";

        string path = EditorUtility.SaveFilePanelInProject(
            "保存材质为 .mat 资源",
            newMat.name,
            "mat",
            "选择一个保存材质的路径（在 Assets 下）"
        );

        if (string.IsNullOrEmpty(path))
            return;

        AssetDatabase.CreateAsset(newMat, path);   // 创建 .mat 资源
        AssetDatabase.SaveAssets();                // 写入磁盘
        AssetDatabase.Refresh();

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = newMat;

        Debug.Log($"材质已保存到: {path}");
    }
}
