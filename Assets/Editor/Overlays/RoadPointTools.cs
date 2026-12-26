using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

[Overlay(typeof(SceneView), "Road Point Tools",defaultDockPosition = DockPosition.Bottom,defaultLayout = Layout.Panel,defaultDockZone = DockZone.RightToolbar)]
[Icon("Assets/Textures/ToolIcons/RoadPoint.png")]
public class RoadPointTools : Overlay, ITransientOverlay
{
    #region Fields
    private Vector3Field positionField;
    private Button deleteButton;
    private Button duplicateButton;
    private Button connectButton;
    private Button disconnectButton;
    #endregion

    #region Groups
    private VisualElement buttons;
    private VisualElement positionFields;
    private VisualElement handleFields;
    private RadioButtonGroup handleModes;
    #endregion
    public bool visible
    {
        get
        {
            if(Selection.activeGameObject != null)
                return Selection.activeGameObject.GetComponent<RoadElement>() != null;
            else
                return false;
        }
    }
    public override VisualElement CreatePanelContent()
    {
        #region Title
        var title = new Label("Road Point Tools");
        #endregion

        #region Position Fields
        positionField = new Vector3Field("Position");
        positionField.RegisterValueChangedCallback((e) => {RoadEditor.editorController?.ChangePosition(e.newValue); });    
        positionFields = new VisualElement();
        handleFields = new VisualElement();
        positionFields.Add(positionField);
        #endregion

        #region Handle Modes
        handleModes = new RadioButtonGroup("Handle Mode",new List<string>(Enum.GetNames(typeof(HandleMode))));
        handleModes.value = RoadEditor.isOpen ? (int)RoadEditor.editorController.selectedHandleMode : 0;
        handleModes.RegisterValueChangedCallback((e) => { RoadEditor.editorController?.ChangeHandleMode((HandleMode)e.newValue,false); });
        #endregion

        #region Buttons  
        deleteButton = CustomEditorGUIUtility.GetSingleLineButton("Delete",CustomEditorIcons.Delete);
        duplicateButton = CustomEditorGUIUtility.GetSingleLineButton("Duplicate",CustomEditorIcons.Duplicate);
        connectButton = CustomEditorGUIUtility.GetSingleLineButton("Connect",CustomEditorIcons.Connection);
        connectButton.style.display = DisplayStyle.None;
        disconnectButton = CustomEditorGUIUtility.GetSingleLineButton("Disconnect",CustomEditorIcons.Disconnection);
       
        deleteButton.RegisterCallback<ClickEvent>((e) => { RoadEditor.editorController?.DeletePoints();});
        duplicateButton.RegisterCallback<ClickEvent>((e) => { RoadEditor.editorController?.DuplicatePoint(); });
        connectButton.RegisterCallback<ClickEvent>((e) => { RoadEditor.editorController?.ConnectNodes(); });
        disconnectButton.RegisterCallback<ClickEvent>((e) => {RoadEditor.editorController?.DisconnectNodes(); });
       
        buttons = new VisualElement();
        buttons.style.flexDirection = FlexDirection.Row;
        buttons.Add(deleteButton);
        buttons.Add(duplicateButton);
        buttons.Add(connectButton);
        buttons.Add(disconnectButton);
        #endregion

        #region  root
        var root = new VisualElement();
        root.style.minWidth = 300;
        root.Add(title);
        root.Add(positionFields);
        root.Add(handleFields);
        root.Add(handleModes);
        root.Add(buttons);
        RefreshUI();
        return root;
        #endregion
    }
    public override void OnCreated()
    {
        RoadEditorController.OnSelectionChanged += RefreshUI;
    }
    public override void OnWillBeDestroyed()
    {
        RoadEditorController.OnSelectionChanged -= RefreshUI;
    }
    #region RefreshUI
    private void RefreshUI(SelectionController controller = null)
    {
        if(positionFields == null || disconnectButton == null) 
            return;
        
        if(RoadEditor.isOpen)
            handleModes.value = (int)RoadEditor.editorController.selectedHandleMode;

        if(controller != null && controller.Count > 0)
        {
            if(controller.Count == 1)
                OneSelectedPoint(controller);
            else
                MultipleSelectedPoints();
        }
        else 
            NoSelectedPoint();
    }
    private void NoSelectedPoint()
    {
        SetVisible(false);
        disconnectButton.style.display = DisplayStyle.None;
        connectButton.style.display = DisplayStyle.None;
        deleteButton.style.display = DisplayStyle.None;
        duplicateButton.style.display = DisplayStyle.None;
    }
    private void OneSelectedPoint(SelectionController controller)
    {
        SetVisible(true);
        disconnectButton.style.display = DisplayStyle.None;
        connectButton.style.display = DisplayStyle.None;
        deleteButton.style.display = DisplayStyle.Flex;
        duplicateButton.style.display = DisplayStyle.Flex;

        handleFields.Clear();
        var nodePosition = controller.GetNodeVectors(out var handles);
        positionField.SetValueWithoutNotify(nodePosition);

        if(handles == null)
            return;

        for(int i = 0; i < handles.Length; i++)
        {
            var handle = new Vector3Field($"[{i}] Handle position");
            var label = handle.Q<Label>();
            label.style.color = RoadEditor.RoadEditorSettings.NextHandleColor(i);
            int index = i;
            handle.RegisterValueChangedCallback((e) => { RoadEditor.editorController?.ChangeHandle(e.newValue,index); });
            handle.SetValueWithoutNotify(handles[i]); 
            handleFields.Add(handle);
        }
    }
    private void MultipleSelectedPoints()
    {
        SetVisible(false,true);
        handleFields.Clear();

        disconnectButton.style.display = DisplayStyle.Flex;
        connectButton.style.display = DisplayStyle.Flex;
        deleteButton.style.display = DisplayStyle.Flex;
        duplicateButton.style.display = DisplayStyle.None;
    }
    private void SetVisible(bool value,bool handleModesVisible)
    {
        positionFields.visible = value;  
        handleModes.visible = handleModesVisible;
        handleFields.visible = value;
    }
    private void SetVisible(bool value)
    {
        SetVisible(value,value);
    }
    #endregion
}