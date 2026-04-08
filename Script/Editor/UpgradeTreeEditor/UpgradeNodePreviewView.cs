//-----------------------------------
// UpgradeNodePreviewView (Read-Only)
// - Multi-parent: Input port uses Capacity.Multi
// - Click: ping asset in Project window
//-----------------------------------
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class UpgradeNodePreviewView : Node
{
    public UpgradeNodeDataAsset Data { get; private set; }

    public Port Input { get; private set; }
    public Port Output { get; private set; }

    public UpgradeNodePreviewView(UpgradeNodeDataAsset data)
    {
        Data = data;
        title = (Data != null) ? Data.name : "UpgradeNode";

        // Multi-parents => input must allow multiple edges
        Input = Port.Create<Edge>(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(bool));
        Input.portName = "Prereq";
        inputContainer.Add(Input);

        Output = Port.Create<Edge>(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(bool));
        Output.portName = "Next";
        outputContainer.Add(Output);

        // Read-only: disable port interaction
        Input.SetEnabled(false);
        Output.SetEnabled(false);

        // Read-only: node cannot move/delete
        capabilities &= ~Capabilities.Movable;
        capabilities &= ~Capabilities.Deletable;

        // Info
        Label guid = new Label(Data != null ? Data.NodeGuid : "(null)");
        guid.style.unityFontStyleAndWeight = FontStyle.Italic;
        mainContainer.Add(guid);

        // Click node => select & ping in Project
        RegisterCallback<MouseDownEvent>(OnMouseDownLocateAsset);

        RefreshExpandedState();
        RefreshPorts();
    }

    private void OnMouseDownLocateAsset(MouseDownEvent evt)
    {
        if (evt.button != 0)
            return;

        if (Data == null)
            return;

        Selection.activeObject = Data;
        EditorUtility.FocusProjectWindow();
        EditorGUIUtility.PingObject(Data);

        evt.StopPropagation();
    }
}
