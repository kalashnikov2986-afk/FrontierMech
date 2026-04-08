using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

public static class EditorCompileTools
{
    //-----------------------------------
    // 在菜单里添加“强制编译脚本”选项
    //-----------------------------------
    [MenuItem("Tools/Force Script Compile %#r")] // Ctrl+Shift+R（Win）／Cmd+Shift+R（Mac） 快捷
    public static void ForceScriptCompile()
    {
        //-----------------------------------
        // 保存所有未保存的资产
        //-----------------------------------
        AssetDatabase.SaveAssets();

        //-----------------------------------
        // 刷新资产数据库
        //-----------------------------------
        AssetDatabase.Refresh();

        //-----------------------------------
        // 请求脚本重新编译
        //-----------------------------------
        CompilationPipeline.RequestScriptCompilation(RequestScriptCompilationOptions.CleanBuildCache);
        //UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();

        Debug.Log("Requested script compilation via menu.");
    }
}
