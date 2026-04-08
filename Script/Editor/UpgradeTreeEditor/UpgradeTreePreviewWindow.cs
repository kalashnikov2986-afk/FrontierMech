//-----------------------------------
// UpgradeTreePreviewWindow (Read-Only)
// - Drag & drop UpgradeTreeDataAsset to open
// - Refresh Tree: rebuild preview from data
//-----------------------------------
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

public class UpgradeTreePreviewWindow : EditorWindow
{
    private DataAssetUpgradeTree m_Tree;
    private UpgradeTreePreviewGraphView m_GraphView;

    private ObjectField m_TreeField;

    [MenuItem("Tools/Upgrade Tree Preview")]
    public static void Open()
    {
        UpgradeTreePreviewWindow window = GetWindow<UpgradeTreePreviewWindow>();
        window.titleContent = new GUIContent("Upgrade Tree Preview");
        window.minSize = new Vector2(900f, 600f);
        window.Show();
    }

    private void OnEnable()
    {
        Object active = Selection.activeObject;
        if (active is DataAssetUpgradeTree)
            m_Tree = (DataAssetUpgradeTree)active;
    }

    public void CreateGUI()
    {
        rootVisualElement.Clear();
        rootVisualElement.style.flexDirection = FlexDirection.Column;

        Toolbar toolbar = new Toolbar();

        m_TreeField = new ObjectField("Tree")
        {
            objectType = typeof(DataAssetUpgradeTree),
            allowSceneObjects = false,
            value = m_Tree
        };
        m_TreeField.RegisterValueChangedCallback(evt =>
        {
            m_Tree = evt.newValue as DataAssetUpgradeTree;
            Rebuild();
        });
        toolbar.Add(m_TreeField);

        Button refreshButton = new Button(() => Rebuild())
        {
            text = "Refresh Tree"
        };
        toolbar.Add(refreshButton);

        Button frameAllButton = new Button(() =>
        {
            if (m_GraphView != null)
                m_GraphView.FrameAll();
        })
        { text = "Frame All" };
        toolbar.Add(frameAllButton);

        rootVisualElement.Add(toolbar);

        m_GraphView = new UpgradeTreePreviewGraphView(this);
        m_GraphView.style.flexGrow = 1f;                // 不要 StretchToParentSize，否则会盖住 toolbar
        m_GraphView.style.position = Position.Relative;
        rootVisualElement.Add(m_GraphView);

        // Drag & Drop: 将 UpgradeTreeDataAsset 从 Project 拖进窗口即可打开
        rootVisualElement.RegisterCallback<DragUpdatedEvent>(evt =>
        {
            Object[] refs = DragAndDrop.objectReferences;
            if (refs != null && refs.Length > 0 && refs[0] is DataAssetUpgradeTree)
                DragAndDrop.visualMode = DragAndDropVisualMode.Link;
        });

        rootVisualElement.RegisterCallback<DragPerformEvent>(evt =>
        {
            Object[] refs = DragAndDrop.objectReferences;
            if (refs == null || refs.Length == 0)
                return;

            DataAssetUpgradeTree tree = refs[0] as DataAssetUpgradeTree;
            if (tree == null)
                return;

            DragAndDrop.AcceptDrag();

            m_Tree = tree;
            if (m_TreeField != null)
                m_TreeField.value = m_Tree;

            Rebuild();
        });

        Rebuild();
    }

    private void Rebuild()
    {
        if (m_GraphView == null)
            return;

        m_GraphView.Populate(m_Tree);
    }
}
