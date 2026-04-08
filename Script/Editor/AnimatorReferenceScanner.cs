//-----------------------------------
// Editor 工具：列出 AnimatorController 引用的动画资源路径
//-----------------------------------
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using System.IO;

public class AnimatorReferenceWindow : EditorWindow
{
    //-----------------------------------
    // 成员变量
    //-----------------------------------
    private AnimatorController m_Controller = null;
    private Vector2 m_ScrollPos = Vector2.zero;
    private List<string> m_ResultLines = new List<string>();

    //-----------------------------------
    // 菜单项打开窗口
    //-----------------------------------
    [MenuItem("Tools/Animator Reference Viewer")]
    public static void ShowWindow()
    {
        AnimatorReferenceWindow window = GetWindow<AnimatorReferenceWindow>("Animator Ref Viewer");
        window.minSize = new Vector2(400, 300);
    }

    //-----------------------------------
    // OnGUI 绘制界面
    //-----------------------------------
    private void OnGUI()
    {
        EditorGUILayout.LabelField("AnimatorController 引用资源路径扫描", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // 拖入一个 AnimatorController
        m_Controller = (AnimatorController)EditorGUILayout.ObjectField("AnimatorController", m_Controller, typeof(AnimatorController), false);

        EditorGUILayout.Space();
        if (GUILayout.Button("Scan References"))
        {
            DoScan();
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("结果：", EditorStyles.boldLabel);
        m_ScrollPos = EditorGUILayout.BeginScrollView(m_ScrollPos);
        foreach (string line in m_ResultLines)
        {
            EditorGUILayout.LabelField(line);
        }
        EditorGUILayout.EndScrollView();
    }

    //-----------------------------------
    // 扫描方法
    //-----------------------------------
    private void DoScan()
    {
        m_ResultLines.Clear();
        if (m_Controller == null)
        {
            m_ResultLines.Add("请先选择一个 AnimatorController。");
            return;
        }

        string controllerPath = AssetDatabase.GetAssetPath(m_Controller);
        m_ResultLines.Add($"Controller: {controllerPath}");

        AnimatorControllerLayer[] layers = m_Controller.layers;
        for (int li = 0; li < layers.Length; li++)
        {
            AnimatorControllerLayer layer = layers[li];
            string layerName = layer.name;
            ScanStateMachine(layer.stateMachine, controllerPath, layerName, "Root");
        }

        m_ResultLines.Add("扫描结束。");
    }

    //-----------------------------------
    // 递归扫描状态机
    //-----------------------------------
    private void ScanStateMachine(AnimatorStateMachine stateMachine, string controllerPath, string layerName, string stateMachinePath)
    {
        ChildAnimatorState[] states = stateMachine.states;
        for (int si = 0; si < states.Length; si++)
        {
            AnimatorState state = states[si].state;
            string stateName = state.name;
            Motion motion = state.motion;
            if (motion == null)
            {
                m_ResultLines.Add($"{controllerPath} | {layerName} | {stateMachinePath}/{stateName} → motion = null");
            }
            else
            {
                string motionPath = AssetDatabase.GetAssetPath(motion);
                if (string.IsNullOrEmpty(motionPath))
                {
                    m_ResultLines.Add($"{controllerPath} | {layerName} | {stateMachinePath}/{stateName} → motion 有引用但路径为空");
                }
                else
                {
                    m_ResultLines.Add($"{controllerPath} | {layerName} | {stateMachinePath}/{stateName} → {motionPath}");
                }

                // 如果是 BlendTree，遍历子 motions
                BlendTree blendTree = motion as BlendTree;
                if (blendTree != null)
                {
                    ProcessBlendTree(blendTree, controllerPath, layerName, $"{stateMachinePath}/{stateName}");
                }
            }
        }

        ChildAnimatorStateMachine[] childSMs = stateMachine.stateMachines;
        for (int c = 0; c < childSMs.Length; c++)
        {
            AnimatorStateMachine childSM = childSMs[c].stateMachine;
            string childName = childSM.name;
            ScanStateMachine(childSM, controllerPath, layerName, $"{stateMachinePath}/{childName}");
        }
    }

    //-----------------------------------
    // 处理 BlendTree 内部 motions
    //-----------------------------------
    private void ProcessBlendTree(BlendTree blendTree, string controllerPath, string layerName, string parentPath)
    {
        ChildMotion[] children = blendTree.children;
        for (int ci = 0; ci < children.Length; ci++)
        {
            Motion childMotion = children[ci].motion;
            if (childMotion == null)
            {
                m_ResultLines.Add($"{controllerPath} | {layerName} | {parentPath}/BlendTreeChild{ci} → motion = null");
            }
            else
            {
                string cmPath = AssetDatabase.GetAssetPath(childMotion);
                if (string.IsNullOrEmpty(cmPath))
                {
                    m_ResultLines.Add($"{controllerPath} | {layerName} | {parentPath}/BlendTreeChild{ci} → motion 路径为空");
                }
                else
                {
                    m_ResultLines.Add($"{controllerPath} | {layerName} | {parentPath}/BlendTreeChild{ci} → {cmPath}");
                }
            }
        }
    }
}
